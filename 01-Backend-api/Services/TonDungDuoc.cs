using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Services;

/// <summary>
/// Tồn dùng được của nguyên liệu (chủ quán chốt 07/12/2026): Trong kho của nguyên liệu CÒN HẠN (quá hạn → 0, giống
/// sp_BatDauPhaVaTruKho; không lô — BoLoGiaNhap_20261210) trừ đi phần GIỮ cho đơn đang chờ — chưa hủy, còn WAITING, chưa bị trừ kho.
/// Dùng chung cho thực đơn (coTheBan / duNguyenLieu) và kiểm tra khi đặt / sửa món, để khách sau không đặt được phần
/// hàng đã có đơn trước giữ. Đơn đã thu tiền giữ hàng tới khi pha hoặc hủy; đơn chưa thu chỉ giữ trong ngày tạo, qua ngày tự nhả
/// (chủ quán 30/12/2026).
/// Kết quả tính theo ĐƠN VỊ CÔNG THỨC (gam / ml — quy trình kho 3.10): Trong kho (kg / lít) × NguyenLieu.HeSoCongThuc, để so thẳng
/// với lượng công thức và phần đơn chờ giữ. Đổi đơn vị chỉ ở đây và trong sp_BatDauPhaVaTruKho.
/// </summary>
public static class TonDungDuoc
{
    /// <summary>
    /// MaNguyenLieu → tồn dùng được (có thể âm khi hàng hết hạn sau khi đã có đơn giữ). <paramref name="maNls"/> null = mọi
    /// nguyên liệu. <paramref name="giuChoDonCho"/> = false → chỉ tồn còn hạn (chi tiết lỗi lúc bắt đầu pha, khớp thủ tục).
    /// <paramref name="boQuaDon"/>: đơn đang sửa — không tính phần nó đang giữ (người gọi tính lại theo toàn bộ đơn mới).
    /// </summary>
    public static async Task<Dictionary<int, decimal>> TinhTonDungDuoc(
        this AppDbContext db, ICollection<int>? maNls = null, bool giuChoDonCho = true, int? boQuaDon = null)
    {
        var homNay = GioViet.Today;
        // Đọc phần đang giữ TRƯỚC, Trong kho SAU: đơn khác bắt đầu pha xen giữa (nhả phần giữ, trừ kho) thì không bị tính dư
        var dangGiu = giuChoDonCho ? await DangGiu(db, maNls, homNay, boQuaDon) : [];
        var nls = db.NguyenLieus.Where(n => n.SoLuongTon > 0 && (n.HanSuDung == null || n.HanSuDung >= homNay));
        if (maNls is not null) nls = nls.Where(n => maNls.Contains(n.MaNguyenLieu));
        var ton = await nls.Select(n => new { n.MaNguyenLieu, Tong = n.SoLuongTon * n.HeSoCongThuc })
            .ToDictionaryAsync(x => x.MaNguyenLieu, x => decimal.Round(x.Tong, 3));

        foreach (var (maNl, luong) in dangGiu)
            ton[maNl] = ton.GetValueOrDefault(maNl) - luong;
        return ton;
    }

    /// <summary>Lượng đang giữ cho đơn chờ (MaNguyenLieu → lượng): công thức món-size và topping × số lượng.</summary>
    private static async Task<List<(int MaNguyenLieu, decimal Luong)>> DangGiu(AppDbContext db, ICollection<int>? maNls, DateTime homNay, int? boQuaDon)
    {
        var ngayMai = homNay.AddDays(1);
        // Lấy mã đơn trước rồi mới đọc món và lịch sử kho theo mã: gộp một câu thì SQL Server quét cả LichSuKho (đo 1 triệu đơn)
        var donCho = await db.DonHangs
            .Where(d => d.TrangThaiPhucVu == TrangThaiPhucVus.Waiting && d.MaDonHang != boQuaDon
                        && (d.TrangThaiThanhToan == TrangThais.Paid
                            || (d.TrangThaiThanhToan == TrangThais.Pending && d.ThoiGianTao >= homNay && d.ThoiGianTao < ngayMai)))
            .Select(d => d.MaDonHang)
            .ToListAsync();
        if (donCho.Count == 0) return [];

        // Đơn đã bị trừ kho theo luật cũ (trừ lúc thu tiền) thì hàng đã ra khỏi tồn, không giữ thêm
        var daTru = await db.LichSuKhos
            .Where(l => l.MaDonHang != null && donCho.Contains(l.MaDonHang.Value) && l.LoaiGiaoDich == LoaiGiaoDichs.TieuHaoTheoDon)
            .Select(l => l.MaDonHang!.Value)
            .Distinct()
            .ToListAsync();
        var donGiu = donCho.Except(daTru).ToList();
        if (donGiu.Count == 0) return [];
        var dong = db.ChiTietDonHangs.Where(c => donGiu.Contains(c.MaDonHang));

        var congThuc = db.CongThucMons.AsQueryable();
        if (maNls is not null) congThuc = congThuc.Where(ct => maNls.Contains(ct.MaNguyenLieu));

        var theoMon = await dong
            .Join(congThuc, c => (int?)c.MaChiTietMon, ct => ct.MaChiTietMon, (c, ct) => new { ct.MaNguyenLieu, Luong = ct.LuongSuDung * c.SoLuong })
            .GroupBy(x => x.MaNguyenLieu)
            .Select(g => new { g.Key, Tong = g.Sum(x => x.Luong) })
            .ToListAsync();
        var theoTopping = await dong
            .SelectMany(c => c.Toppings, (c, t) => new { c.SoLuong, t.MaTopping })
            .Join(congThuc, x => (int?)x.MaTopping, ct => ct.MaTopping, (x, ct) => new { ct.MaNguyenLieu, Luong = ct.LuongSuDung * x.SoLuong })
            .GroupBy(x => x.MaNguyenLieu)
            .Select(g => new { g.Key, Tong = g.Sum(x => x.Luong) })
            .ToListAsync();

        return theoMon.Concat(theoTopping).Select(x => (x.Key, x.Tong)).ToList();
    }
}
