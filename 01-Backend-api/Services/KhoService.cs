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
    private static string SoVn(decimal so) => so.ToString("#,##0.###", CultureInfo.GetCultureInfo("vi-VN"));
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
        var q = db.NguyenLieus.AsNoTracking();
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

        // Hạn của các lô còn hàng: phần đã hết hạn, hạn sớm nhất còn dùng được, có lô sắp hết hạn không
        var homNay = GioViet.Today;
        var baoTruoc = homNay.AddDays(TinhTrangHans.SoNgayBaoTruoc);
        var loConHang = db.LoNguyenLieus.Where(l => l.SoLuongCon > 0);
        if (maNguyenLieu is { } maLoc) loConHang = loConHang.Where(l => l.MaNguyenLieu == maLoc);
        var han = await loConHang
            .GroupBy(l => l.MaNguyenLieu)
            .Select(g => new
            {
                g.Key,
                HetHan = g.Where(l => l.HanSuDung < homNay).Sum(l => (decimal?)l.SoLuongCon) ?? 0,
                GanNhat = g.Where(l => l.HanSuDung >= homNay).Min(l => l.HanSuDung),
                SapHet = g.Any(l => l.HanSuDung >= homNay && l.HanSuDung <= baoTruoc),
            })
            .ToDictionaryAsync(x => x.Key);

        var list = (await q.OrderBy(n => n.TenNguyenLieu).ToListAsync()).Select(n =>
        {
            var tbNgay = Math.Round(tieuHao.GetValueOrDefault(n.MaNguyenLieu) / SoNgayThongKe, 2);
            decimal? conLai = tbNgay > 0 ? Math.Round(n.SoLuongTon / tbNgay, 1) : null;
            var sap = n.SoLuongTon <= n.MucCanhBaoToiThieu || conLai <= NguongNgayConLai;
            var h = han.GetValueOrDefault(n.MaNguyenLieu);
            var tinhTrangHan = h is null ? null
                : h.HetHan > 0 ? TinhTrangHans.HetHan
                : h.SapHet ? TinhTrangHans.SapHetHan
                : null;
            return new NguyenLieuDto(n.MaNguyenLieu, n.TenNguyenLieu, n.DonViTinh, n.SoLuongTon,
                n.MucCanhBaoToiThieu, n.DangSuDung, sap, tbNgay, conLai, h?.GanNhat, h?.HetHan ?? 0, tinhTrangHan, n.LoaiHang,
                n.DonViCongThuc);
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

    /// <summary>Lô còn hàng của một nguyên liệu, theo đúng thứ tự trừ kho (không hạn trước, rồi hạn sớm nhất, rồi nhập trước).</summary>
    public async Task<List<LoNguyenLieuDto>> DanhSachLo(int id)
    {
        if (!await db.NguyenLieus.AnyAsync(n => n.MaNguyenLieu == id)) throw ApiException.NotFound("Nguyên liệu");
        var homNay = GioViet.Today;
        return (await db.LoNguyenLieus.AsNoTracking()
                .Where(l => l.MaNguyenLieu == id && l.SoLuongCon > 0)
                .OrderBy(l => l.HanSuDung == null ? 0 : 1).ThenBy(l => l.HanSuDung).ThenBy(l => l.MaLo)
                .ToListAsync())
            .Select(l => new LoNguyenLieuDto(l.MaLo, l.MaNguyenLieu, l.NgayNhap, l.HanSuDung, l.SoLuongNhap, l.SoLuongCon,
                l.GhiChu, TinhTrangHans.Cua(l.HanSuDung, homNay)))
            .ToList();
    }

    /// <summary>
    /// Nhập kho = một lô mới (hạn sử dụng bắt buộc, không trước hôm nay): cộng tồn + ghi LichSuKho 'NhapHang' gắn lô.
    /// Gọi trong transaction của người gọi khi cần (tạo nguyên liệu kèm tồn ban đầu) — tự mở transaction nếu chưa có.
    /// </summary>
    public async Task<NguyenLieuDto> NhapKho(int id, decimal soLuong, DateTime hanSuDung, string? ghiChu, int? maNguoiDung)
    {
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        hanSuDung = GioViet.TuClient(hanSuDung).Date;
        if (hanSuDung < GioViet.Today) throw ApiException.BadRequest("Hạn sử dụng không được trước hôm nay");
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync() : null;
        await DangSuDungHoac409(id, "nhập kho");

        var lo = new LoNguyenLieu
        {
            MaNguyenLieu = id, NgayNhap = GioViet.Now, HanSuDung = hanSuDung,
            SoLuongNhap = soLuong, SoLuongCon = soLuong, GhiChu = ghiChu,
        };
        db.LoNguyenLieus.Add(lo);
        await db.SaveChangesAsync();   // cần MaLo cho dòng lịch sử

        await db.NguyenLieus.Where(n => n.MaNguyenLieu == id)
            .ExecuteUpdateAsync(u => u.SetProperty(n => n.SoLuongTon, n => n.SoLuongTon + soLuong));
        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.NhapHang, MaLo = lo.MaLo,
            SoLuongThayDoi = soLuong, ThoiGian = lo.NgayNhap, GhiChu = ghiChu,
        });
        await db.SaveChangesAsync();
        if (tx is not null) await tx.CommitAsync();
        return await Mot(id);
    }

    /// <summary>
    /// Xuất hủy (hỏng, đổ vỡ, quá hạn, nhập dư…), bắt buộc lý do; không chọn lô (quy trình kho 3.5, Đ2-1).
    /// Trừ phần quá hạn trước, rồi tới phần còn hạn theo đúng thứ tự trừ kho khi pha; mỗi lô bị trừ một dòng 'XuatHuy'.
    /// Mỗi lô trừ bằng câu UPDATE có điều kiện "lô còn đủ": máy khác vừa trừ cùng lô → hủy cả giao dịch, không bao giờ âm.
    /// Được cả khi nguyên liệu đã ngừng sử dụng (Đ1-2): hàng quá hạn của nó vẫn phải đem bỏ được.
    /// </summary>
    public async Task<NguyenLieuDto> XuatHuy(int id, decimal soLuong, string ghiChu, int? maNguoiDung)
    {
        if (string.IsNullOrWhiteSpace(ghiChu)) throw ApiException.BadRequest("Ghi lý do xuất hủy");
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        await using var tx = await db.Database.BeginTransactionAsync();
        var nl = await db.NguyenLieus.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguyenLieu == id) ?? throw ApiException.NotFound("Nguyên liệu");

        // Khóa các lô còn hàng ngay lúc đọc (giống sp_BatDauPhaVaTruKho: khóa trước rồi mới trừ) → không bị máy khác
        // chen giữa lúc đọc và lúc trừ, không khóa chéo thứ tự với thủ tục pha. Sắp xếp trong bộ nhớ.
        var homNay = GioViet.Today;
        var los = (await db.LoNguyenLieus
                .FromSqlInterpolated($"SELECT * FROM LoNguyenLieu WITH (UPDLOCK, HOLDLOCK) WHERE MaNguyenLieu = {id} AND SoLuongCon > 0")
                .AsNoTracking()
                .ToListAsync())
            .OrderBy(l => l.HanSuDung is { } h && h < homNay ? 0 : 1)
            .ThenBy(l => l.HanSuDung is null ? 0 : 1).ThenBy(l => l.HanSuDung).ThenBy(l => l.MaLo)
            .ToList();
        var conLai = los.Sum(l => l.SoLuongCon);
        if (conLai < soLuong)
            throw ApiException.Unprocessable("KHONG_DU_TON",
                $"Trong kho chỉ còn {SoVn(conLai)} {nl.DonViTinh} {nl.TenNguyenLieu}, không thể xuất hủy {SoVn(soLuong)} {nl.DonViTinh}");

        var thoiGian = GioViet.Now;
        var canTru = soLuong;
        foreach (var lo in los)
        {
            if (canTru <= 0) break;
            var tru = Math.Min(canTru, lo.SoLuongCon);
            var soDong = await db.LoNguyenLieus
                .Where(l => l.MaLo == lo.MaLo && l.SoLuongCon >= tru)
                .ExecuteUpdateAsync(u => u.SetProperty(l => l.SoLuongCon, l => l.SoLuongCon - tru));
            if (soDong == 0)
                throw ApiException.Conflict($"Số lượng {nl.TenNguyenLieu} trong kho vừa thay đổi — bấm Lưu phiếu lại");
            db.LichSuKhos.Add(new LichSuKho
            {
                MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.XuatHuy, MaLo = lo.MaLo,
                SoLuongThayDoi = -tru, ThoiGian = thoiGian, GhiChu = ghiChu.Trim(),
            });
            canTru -= tru;
        }

        await db.NguyenLieus.Where(n => n.MaNguyenLieu == id)
            .ExecuteUpdateAsync(u => u.SetProperty(n => n.SoLuongTon, n => n.SoLuongTon - soLuong));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Mot(id);
    }

    /// <summary>Nguyên liệu tồn tại và đang sử dụng; ngừng sử dụng → 409 (trước đây chỉ web chặn).</summary>
    private async Task<NguyenLieu> DangSuDungHoac409(int id, string viec)
    {
        var nl = await db.NguyenLieus.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguyenLieu == id) ?? throw ApiException.NotFound("Nguyên liệu");
        if (!nl.DangSuDung)
            throw ApiException.Conflict($"{nl.TenNguyenLieu} đã ngừng sử dụng — chọn Sửa → Trạng thái \"Đang sử dụng\" trước khi {viec}");
        return nl;
    }
}
