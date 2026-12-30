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

        var homNay = GioViet.Today;

        var list = (await q.OrderBy(n => n.TenNguyenLieu).ToListAsync()).Select(n =>
        {
            var tbNgay = Math.Round(tieuHao.GetValueOrDefault(n.MaNguyenLieu) / SoNgayThongKe, 2);
            decimal? conLai = tbNgay > 0 ? Math.Round(n.SoLuongTon / tbNgay, 1) : null;
            var sap = n.SoLuongTon <= n.MucCanhBaoToiThieu || conLai <= NguongNgayConLai;
            // Không lô: một ngày hết hạn cho cả số Trong kho; hết hàng thì không có hạn để báo
            var han = n.SoLuongTon > 0 ? n.HanSuDung : null;
            var tinhTrangHan = TinhTrangHans.Cua(han, homNay);
            var hetHan = tinhTrangHan == TinhTrangHans.HetHan ? n.SoLuongTon : 0;
            return new NguyenLieuDto(n.MaNguyenLieu, n.TenNguyenLieu, n.DonViTinh, n.SoLuongTon,
                n.MucCanhBaoToiThieu, n.DangSuDung, sap, tbNgay, conLai, han, hetHan, tinhTrangHan, n.LoaiHang,
                n.DonViCongThuc, n.DonGiaNhap);
        });
        if (sapHet is { } s) list = list.Where(n => n.SapHet == s);
        return list.ToList();
    }

    public async Task<NguyenLieuDto> Mot(int id) =>
        (await DanhSach(null, null, id)).SingleOrDefault() ?? throw ApiException.NotFound("Nguyên liệu");

    /// <summary>
    /// Chủ quán chốt P7: không cho ngừng sử dụng nguyên liệu còn nằm trong công thức của món-size đang bán
    /// hoặc topping chưa ngừng bán (kho vẫn bị trừ theo dòng đó) → 409, câu báo nêu tên để sửa công thức trước
    /// (hàng của bánh: ngừng bán món, vì bánh không có công thức để sửa).
    /// </summary>
    public async Task KiemTraCoTheNgungDung(NguyenLieu nl)
    {
        var id = nl.MaNguyenLieu;
        var monSize = await (
            from ct in db.CongThucMons
            join c in db.ChiTietMons on ct.MaChiTietMon equals c.MaChiTietMon
            join m in db.Mons on c.MaTenMon equals m.MaTenMon
            where ct.MaNguyenLieu == id && c.DangApDung && !m.NgungBan
            orderby m.TenMon, c.GiaBan   // size nhỏ (rẻ) trước: M rồi L
            select new { m.TenMon, c.MaKichThuoc }).ToListAsync();
        if (nl.LoaiHang == LoaiHangKhos.BanSan && monSize.Count > 0)
            throw ApiException.Conflict(
                $"Hàng của món đang bán: {string.Join(", ", monSize.Select(x => x.TenMon).Distinct())}. Ngừng bán món đó trước khi ngừng sử dụng.");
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
                (toppings.Count == 0 ? "Sửa công thức (thay hoặc bỏ nguyên liệu này)"
                    : monSize.Count == 0 ? "Ngừng bán topping đó"
                    : "Sửa công thức món và ngừng bán topping đó") + " trước khi ngừng sử dụng.");
    }

    /// <summary>
    /// Nhập kho (quy trình kho 3.2, không lô): cộng Trong kho + ghi LichSuKho 'NhapHang' (ThanhTien = giaNhap = tổng tiền nhập của phiếu).
    /// Hạn: kho đang hết → hạn của phiếu; còn hàng → giữ ngày sớm hơn. Giá 1 đơn vị: bình quân (GiaBinhQuan).
    /// Hàng tính theo cái: số lượng phải nguyên (400). Còn hàng quá hạn → 409 (xuất hủy trước, không thì hàng mới cũng bị tính quá hạn).
    /// Gọi trong transaction của người gọi khi cần (tạo nguyên liệu kèm tồn ban đầu) — tự mở transaction nếu chưa có.
    /// </summary>
    public async Task<NguyenLieuDto> NhapKho(int id, decimal soLuong, DateTime hanSuDung, decimal giaNhap, string? ghiChu, int? maNguoiDung)
    {
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        if (giaNhap != decimal.Truncate(giaNhap)) throw ApiException.BadRequest("Tổng tiền nhập là số tiền nguyên (đồng)");
        hanSuDung = GioViet.TuClient(hanSuDung).Date;
        var homNay = GioViet.Today;
        if (hanSuDung < homNay) throw ApiException.BadRequest("Hạn sử dụng không được trước hôm nay");
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync() : null;
        var nl = await KhoaNguyenLieu(id);
        if (DonViKhos.LeCai(nl.DonViTinh, soLuong)) throw ApiException.BadRequest($"Số lượng {nl.TenNguyenLieu} (cái) phải là số nguyên");
        if (!nl.DangSuDung)
            throw ApiException.Conflict($"{nl.TenNguyenLieu} đã ngừng sử dụng — chọn Sửa → Trạng thái \"Đang sử dụng\" trước khi nhập kho");
        if (nl.SoLuongTon > 0 && nl.HanSuDung < homNay)
            throw ApiException.Conflict(
                $"Còn {SoVn(nl.SoLuongTon)} {nl.DonViTinh} {nl.TenNguyenLieu} đã quá hạn — xuất hủy trước khi nhập hàng mới");
        if (nl.SoLuongTon + soLuong > DonViKhos.TonToiDa)
        {
            var conNhapDuoc = DonViKhos.TonToiDa - nl.SoLuongTon;
            throw ApiException.BadRequest(
                $"Trong kho tối đa {SoVn(DonViKhos.TonToiDa)} {nl.DonViTinh} — {nl.TenNguyenLieu} đang có {SoVn(nl.SoLuongTon)} {nl.DonViTinh}, "
                + (conNhapDuoc > 0 ? $"chỉ nhập thêm được tối đa {SoVn(conNhapDuoc)} {nl.DonViTinh}" : "không nhập thêm được"));
        }

        var donGia = GiaBinhQuan(nl.SoLuongTon, nl.DonGiaNhap, soLuong, giaNhap);
        if (donGia > GiaToiDa) throw ApiException.BadRequest("Tổng tiền nhập quá lớn so với số lượng nhập");
        nl.HanSuDung = nl.SoLuongTon > 0 && nl.HanSuDung is { } cu && cu < hanSuDung ? cu : hanSuDung;
        nl.DonGiaNhap = donGia;
        nl.SoLuongTon += soLuong;
        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.NhapHang,
            SoLuongThayDoi = soLuong, ThoiGian = GioViet.Now, GhiChu = ghiChu, ThanhTien = giaNhap,
        });
        await db.SaveChangesAsync();
        // Đọc lại trước khi commit: đọc lỗi thì chưa lưu gì, gửi lại không thành hai phiếu
        var kq = await Mot(id);
        if (tx is not null) await tx.CommitAsync();
        return kq;
    }

    /// <summary>
    /// Giá 1 đơn vị sau khi thêm <paramref name="soLuongThem"/> trị giá <paramref name="tienThem"/> vào kho đang còn
    /// <paramref name="ton"/> giá <paramref name="giaCu"/> (quy trình kho 3.2): kho hết → tiền ÷ số lượng; còn hàng → bình quân.
    /// Hàng đang còn chưa có giá → cả kho lấy giá của phần thêm (chủ quán chốt 28/12/2026).
    /// <paramref name="tienThem"/> null (hoàn kho của đơn bị trừ lúc chưa có giá) → giữ giá cũ.
    /// null chỉ khi chưa từng có giá nào.
    /// </summary>
    public static decimal? GiaBinhQuan(decimal ton, decimal? giaCu, decimal soLuongThem, decimal? tienThem) =>
        tienThem is not { } tien ? giaCu
        : ton > 0 && giaCu is { } gia ? Tron((ton * gia + tien) / (ton + soLuongThem))
        : Tron(tien / soLuongThem);

    /// <summary>Lớn nhất của NguyenLieu.DonGiaNhap DECIMAL(14,2).</summary>
    private const decimal GiaToiDa = 999_999_999_999.99m;

    /// <summary>Làm tròn 2 chữ số kiểu ROUND của SQL Server (xa số 0) — cùng cách sp_BatDauPhaVaTruKho tính tiền.</summary>
    private static decimal Tron(decimal so) => Math.Round(so, 2, MidpointRounding.AwayFromZero);

    /// <summary>Tiền của một lượng theo giá 1 đơn vị (null: chưa có giá).</summary>
    public static decimal? TienCua(decimal soLuong, decimal? donGia) => donGia is { } g ? Tron(soLuong * g) : null;

    /// <summary>
    /// Xuất hủy (hỏng, đổ vỡ, quá hạn, nhập dư…), bắt buộc lý do: trừ Trong kho, ghi một dòng 'XuatHuy' kèm tiền.
    /// Được cả khi nguyên liệu đã ngừng sử dụng (Đ1-2): hàng quá hạn của nó vẫn phải đem bỏ được.
    /// Hàng tính theo cái: số lượng phải nguyên (400), trừ khi hủy hết số đang có (tồn lẻ nhập từ trước 29/12/2026).
    /// </summary>
    public async Task<NguyenLieuDto> XuatHuy(int id, decimal soLuong, string ghiChu, int? maNguoiDung)
    {
        if (string.IsNullOrWhiteSpace(ghiChu)) throw ApiException.BadRequest("Ghi lý do xuất hủy");
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        await using var tx = await db.Database.BeginTransactionAsync();
        var nl = await KhoaNguyenLieu(id);
        if (nl.SoLuongTon < soLuong)
            throw ApiException.Unprocessable("KHONG_DU_TON",
                $"Trong kho chỉ còn {SoVn(nl.SoLuongTon)} {nl.DonViTinh} {nl.TenNguyenLieu}, không thể xuất hủy {SoVn(soLuong)} {nl.DonViTinh}");
        if (DonViKhos.LeCai(nl.DonViTinh, soLuong) && soLuong != nl.SoLuongTon)
            throw ApiException.BadRequest($"Số lượng {nl.TenNguyenLieu} (cái) phải là số nguyên");

        nl.SoLuongTon -= soLuong;
        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.XuatHuy,
            SoLuongThayDoi = -soLuong, ThoiGian = GioViet.Now, GhiChu = ghiChu.Trim(), ThanhTien = TienCua(soLuong, nl.DonGiaNhap),
        });
        await db.SaveChangesAsync();
        var kq = await Mot(id);   // trước khi commit, như NhapKho
        await tx.CommitAsync();
        return kq;
    }

    /// <summary>
    /// Đọc nguyên liệu và khóa dòng tới hết transaction (UPDLOCK, HOLDLOCK — cùng cách sp_BatDauPhaVaTruKho khóa): máy khác
    /// nhập / hủy / pha cùng nguyên liệu phải chờ, không đọc số cũ rồi ghi đè.
    /// </summary>
    private async Task<NguyenLieu> KhoaNguyenLieu(int id) =>
        await db.NguyenLieus
            .FromSqlInterpolated($"SELECT * FROM NguyenLieu WITH (UPDLOCK, HOLDLOCK) WHERE MaNguyenLieu = {id}")
            .FirstOrDefaultAsync() ?? throw ApiException.NotFound("Nguyên liệu");
}
