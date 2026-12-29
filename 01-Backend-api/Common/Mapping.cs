using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;

namespace CoffeeShop.Api.Common;

/// <summary>Entity → DTO (JSON trả về).</summary>
public static class Mapping
{
    public static NguoiDungDto ToDto(this NguoiDung u) =>
        new(u.MaNguoiDung, u.TenDangNhap, u.HoTen, u.Email, u.VaiTro, u.TrangThai);

    public static KichThuocDto ToDto(this KichThuoc k) => new(k.MaKichThuoc, k.TenKichThuoc);

    /// <summary>Cần Include: Mons.</summary>
    public static KhuyenMaiDto ToDto(this KhuyenMai k, DateTime now) =>
        new(k.MaKhuyenMai, k.Code, k.PhanTramGiam, k.NgayBatDau, k.NgayKetThuc,
            k.DangApDung(now), k.Mons.Count,
            k.Mons.Select(m => m.MaTenMon).Order().ToList());

    /// <summary>Giá sau khuyến mãi (làm tròn đến đồng).</summary>
    public static decimal GiaSauGiam(decimal giaBan, KhuyenMai? km, DateTime now) =>
        km is not null && km.DangApDung(now) ? Math.Round(giaBan * (100 - km.PhanTramGiam) / 100, 0) : giaBan;

    /// <summary>
    /// Đủ hàng cho 1 phần không: phải gắn kho (có công thức — món pha chế, bánh, topping đều gắn; chưa gắn = không bán được,
    /// chủ quán 07/12/2026) và mọi nguyên liệu có tồn dùng được ≥ định mức. <paramref name="tonDungDuoc"/> từ
    /// <see cref="Services.TonDungDuoc.TinhTonDungDuoc"/> (hàng còn hạn trừ phần giữ cho đơn chờ).
    /// </summary>
    public static bool DuNguyenLieu(ICollection<CongThucMon> congThuc, IReadOnlyDictionary<int, decimal> tonDungDuoc) =>
        congThuc.Count > 0 && congThuc.All(c => DuCho1Phan(c, tonDungDuoc));

    private static bool DuCho1Phan(CongThucMon c, IReadOnlyDictionary<int, decimal> tonDungDuoc) =>
        tonDungDuoc.GetValueOrDefault(c.MaNguyenLieu) >= c.LuongSuDung;

    /// <summary>Cần Include: DanhMuc, KhuyenMais, ChiTietMons.KichThuoc, ChiTietMons.CongThucs.</summary>
    public static MonDto ToDto(this Mon m, DateTime now, IReadOnlyDictionary<int, decimal> tonDungDuoc)
    {
        var khuyenMai = m.KhuyenMaiTai(now);
        var kieuMon = m.DanhMuc?.KieuMon ?? KieuMons.TheoSize;
        var sizes = m.ChiTietMons
            // Món một giá (cà phê, trà, bánh): chỉ dòng giá size M — size cũ đã tắt không hiện ra để chọn
            .Where(c => !KieuMons.MotGia(kieuMon) || c.MaKichThuoc == KieuMons.KichThuocMacDinh)
            .OrderBy(c => c.GiaBan)
            .Select(c => new GiaTheoSizeDto(
                c.MaChiTietMon, c.MaKichThuoc, c.KichThuoc?.TenKichThuoc ?? c.MaKichThuoc,
                c.GiaBan, GiaSauGiam(c.GiaBan, khuyenMai, now), c.DangApDung, DuNguyenLieu(c.CongThucs, tonDungDuoc), c.CongThucs.Count > 0))
            .ToList();
        var coTheBan = m.ConHang && !m.NgungBan && sizes.Any(s => s.DangApDung && s.DuNguyenLieu);
        var km = khuyenMai is { } k
            ? new KhuyenMaiNgan(k.MaKhuyenMai, k.Code, k.PhanTramGiam, k.DangApDung(now))
            : null;
        return new MonDto(m.MaTenMon, m.MaDanhMuc, m.DanhMuc?.TenDanhMuc ?? "", kieuMon, m.TenMon, m.HinhAnh,
            m.ConHang, m.NgungBan, coTheBan, km, sizes);
    }

    /// <summary>Cần Include: CongThucs. <paramref name="tonDungDuoc"/> như <see cref="DuNguyenLieu"/>.</summary>
    public static ToppingDto ToDto(this Topping t, IReadOnlyDictionary<int, decimal> tonDungDuoc) =>
        new(t.MaTopping, t.TenTopping, t.GiaThem, t.ConHang, t.NgungBan, DuNguyenLieu(t.CongThucs, tonDungDuoc), t.CongThucs.Count > 0);

    /// <summary>Cần Include: NguyenLieu. <paramref name="tonDungDuoc"/> như <see cref="DuNguyenLieu"/>.</summary>
    public static List<CongThucDongDto> ToDto(this IEnumerable<CongThucMon> congThuc, IReadOnlyDictionary<int, decimal> tonDungDuoc) =>
        congThuc.Select(c => new CongThucDongDto(c.MaCongThuc, c.MaNguyenLieu, c.NguyenLieu?.TenNguyenLieu ?? "",
            c.NguyenLieu?.DonViCongThuc ?? "", c.LuongSuDung, DuCho1Phan(c, tonDungDuoc))).ToList();

    /// <summary>Cần Include: NguyenLieu, NguoiDung.</summary>
    public static LichSuKhoDto ToDto(this LichSuKho l) =>
        new(l.MaLichSu, l.MaNguyenLieu, l.NguyenLieu?.TenNguyenLieu ?? "", l.NguyenLieu?.DonViTinh ?? "", l.MaDonHang, l.MaNguoiDung,
            l.NguoiDung?.HoTen,
            l.LoaiGiaoDich, l.SoLuongThayDoi, l.ThoiGian, l.GhiChu, l.ThanhTien);

    /// <summary>Cần Include: NguoiDung, NguoiThu, ChiTiets.Toppings (dùng DonHangService.Query()).</summary>
    public static DonHangDto ToDto(this DonHang d, bool kemChiTiet = true) =>
        new(d.MaDonHang, d.MaNguoiDung, d.NguoiDung?.HoTen, d.TongTien, d.PhuongThucThanhToan,
            d.TrangThaiThanhToan, d.ThoiGianTao, d.LyDoHuy, d.DaHoanTien, d.GioHoanTien,
            d.SoNhanMon, d.TrangThaiPhucVu,
            d.ThoiGianThanhToan, d.MaNguoiThu, d.NguoiThu?.HoTen,
            kemChiTiet
                ? d.ChiTiets.OrderBy(c => c.MaChiTietDon).Select(c => new ChiTietDonDto(
                    c.MaChiTietDon, c.MaChiTietMon, c.TenMonLuu, c.DonGiaBan, c.SoLuong, c.GhiChu,
                    c.Toppings.OrderBy(t => t.MaChiTietTopping)
                        .Select(t => new ToppingDaChonDto(t.MaTopping, t.TenToppingLuu, t.DonGiaTopping)).ToList(),
                    (c.DonGiaBan + c.Toppings.Sum(t => t.DonGiaTopping)) * c.SoLuong)).ToList()
                : null);
}
