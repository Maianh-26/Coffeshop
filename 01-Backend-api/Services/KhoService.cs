using System.Globalization;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Services;

public class KhoService(AppDbContext db)
{
    private const int SoNgayThongKe = 7;

    /// <summary>Số theo kiểu Việt Nam như web hiện (1.942,4) — không phụ thuộc ngôn ngữ của máy chủ.</summary>
    private static string SoVn(decimal so) => so.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN"));
    private const decimal NguongNgayConLai = 2; // còn ≤ 2 ngày dùng → coi như sắp hết

    /// <summary>
    /// Danh sách nguyên liệu kèm dự báo số ngày còn dùng được (dựa trên LichSuKho 7 ngày gần nhất).
    /// <paramref name="maNguyenLieu"/> = chỉ tính cho một nguyên liệu (<see cref="Mot"/>).
    /// </summary>
    public async Task<List<NguyenLieuDto>> DanhSach(bool? sapHet, bool? dangSuDung, int? maNguyenLieu = null)
    {
        var tu = GioViet.Now.AddDays(-SoNgayThongKe);
        var lichSu = db.LichSuKhos
            // Hoàn kho do hủy đơn (số dương) bù lại phần đã trừ của đơn đó → không tính là đã tiêu hao.
            // Hai loại là hằng → SQL nhận IN (N'…', N'…'); danh sách cả kho nhờ vậy tìm thẳng trên IX_LichSuKho_Loai_ThoiGian.
            // Đổi thành tham số thì SQL không còn tìm theo thời gian được và quét cả index (~40 nghìn trang / năm dữ liệu).
            .Where(l => (l.LoaiGiaoDich == LoaiGiaoDichs.TieuHaoTheoDon || l.LoaiGiaoDich == LoaiGiaoDichs.HoanKhoHuyDon) && l.ThoiGian >= tu);
        var q = db.NguyenLieus.AsQueryable();
        if (maNguyenLieu is { } id)
        {
            lichSu = lichSu.Where(l => l.MaNguyenLieu == id);
            q = q.Where(n => n.MaNguyenLieu == id);
        }
        if (dangSuDung is { } d) q = q.Where(n => n.DangSuDung == d);

        var tieuHao = await lichSu
            .GroupBy(l => l.MaNguyenLieu)
            .Select(g => new { g.Key, Tong = -g.Sum(l => l.SoLuongThayDoi) })
            .ToDictionaryAsync(x => x.Key, x => x.Tong);

        var list = (await q.OrderBy(n => n.TenNguyenLieu).ToListAsync()).Select(n =>
        {
            var tbNgay = Math.Round(tieuHao.GetValueOrDefault(n.MaNguyenLieu) / SoNgayThongKe, 2);
            decimal? conLai = tbNgay > 0 ? Math.Round(n.SoLuongTon / tbNgay, 1) : null;
            var sap = n.SoLuongTon <= n.MucCanhBaoToiThieu || conLai <= NguongNgayConLai;
            return new NguyenLieuDto(n.MaNguyenLieu, n.TenNguyenLieu, n.DonViTinh, n.SoLuongTon,
                n.MucCanhBaoToiThieu, n.DangSuDung, sap, tbNgay, conLai);
        });
        if (sapHet is { } s) list = list.Where(n => n.SapHet == s);
        return list.ToList();
    }

    public async Task<NguyenLieuDto> Mot(int id) =>
        (await DanhSach(null, null, id)).SingleOrDefault() ?? throw ApiException.NotFound("Nguyên liệu");

    /// <summary>
    /// Chủ quán chốt P7: không cho ngừng sử dụng nguyên liệu còn nằm trong công thức của món-size đang bán
    /// hoặc topping chưa ngừng bán (kho vẫn bị trừ theo dòng đó) → 409, câu báo nêu tên để sửa công thức trước.
    /// </summary>
    public async Task KiemTraCoTheNgungDung(int id)
    {
        var monSize = await (
            from ct in db.CongThucMons
            join c in db.ChiTietMons on ct.MaChiTietMon equals c.MaChiTietMon
            join m in db.Mons on c.MaTenMon equals m.MaTenMon
            where ct.MaNguyenLieu == id && c.DangApDung && !m.NgungBan
            orderby m.TenMon, c.GiaBan   // size nhỏ (rẻ) trước: M rồi L
            select new { m.TenMon, c.MaKichThuoc }).ToListAsync();
        // Gom size theo món cho câu báo ngắn: "Bạc xỉu (M, L)"
        var mons = monSize.GroupBy(x => x.TenMon)
            .Select(g => $"{g.Key} ({string.Join(", ", g.Select(x => x.MaKichThuoc))})");
        var toppings = await (
            from ct in db.CongThucMons
            join t in db.Toppings on ct.MaTopping equals t.MaTopping
            where ct.MaNguyenLieu == id && !t.NgungBan
            orderby t.TenTopping
            select "topping " + t.TenTopping).ToListAsync();

        var dangDung = mons.Concat(toppings).ToList();
        if (dangDung.Count > 0)
            throw ApiException.Conflict(
                $"Nguyên liệu đang có trong công thức: {string.Join(", ", dangDung)}. " +
                "Sửa công thức (thay hoặc bỏ nguyên liệu này) trước khi ngừng sử dụng.");
    }

    /// <summary>
    /// Nhập hàng (+) hoặc xuất hủy (-), luôn ghi LichSuKho. Cộng / trừ tồn bằng MỘT câu UPDATE có điều kiện
    /// "tồn sau khi đổi ≥ 0": hai máy xuất hủy cùng lúc thì câu thứ hai thấy tồn đã giảm và không khớp điều kiện,
    /// nên tồn không bao giờ âm (trước đây đọc tồn rồi mới ghi → cả hai cùng qua kiểm tra).
    /// Không đủ tồn → 422 KHONG_DU_TON.
    /// </summary>
    public async Task<NguyenLieuDto> GiaoDich(int id, string loai, decimal soLuong, string? ghiChu, int? maNguoiDung)
    {
        var thayDoi = loai == LoaiGiaoDichs.NhapHang ? soLuong : -soLuong;

        await using var tx = await db.Database.BeginTransactionAsync();
        var soDong = await db.NguyenLieus
            .Where(n => n.MaNguyenLieu == id && n.SoLuongTon + thayDoi >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.SoLuongTon, n => n.SoLuongTon + thayDoi));
        if (soDong == 0)
        {
            var nl = await db.NguyenLieus.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguyenLieu == id)
                     ?? throw ApiException.NotFound("Nguyên liệu");
            throw ApiException.Unprocessable("KHONG_DU_TON",
                $"Chỉ còn {SoVn(nl.SoLuongTon)} {nl.DonViTinh} {nl.TenNguyenLieu}, không thể xuất hủy {SoVn(soLuong)} {nl.DonViTinh}");
        }

        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = loai,
            SoLuongThayDoi = thayDoi, ThoiGian = GioViet.Now, GhiChu = ghiChu,
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Mot(id);
    }
}
