using System.Globalization;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Services;

/// <summary>
/// Luật nút Xóa dùng chung (quy trình 08/12/2026 — 03-Web-Admin/docs/quy-trinh-nghiep-vu-chuan.md mục 1.1):
/// xóa xong bản ghi biến khỏi mọi danh sách; chưa từng dùng → xóa hẳn dòng, đã có trong đơn cũ / lịch sử kho → DaXoa = 1.
/// Chặn khi bản ghi còn dùng ở chỗ đang hoạt động.
/// </summary>
public static class XoaDuLieu
{
    /// <summary>Đơn chưa xong: chưa thu tiền (chưa hủy), hoặc đã thu mà chưa phục vụ.</summary>
    public static IQueryable<DonHang> DonChuaXong(this AppDbContext db) =>
        db.DonHangs.Where(d => d.TrangThaiThanhToan == TrangThais.Pending
                               || (d.TrangThaiThanhToan == TrangThais.Paid && d.TrangThaiPhucVu != TrangThaiPhucVus.Served));

    /// <summary>409 khi còn đơn chưa xong (liệt kê tối đa 5 mã đơn).</summary>
    public static async Task ChanNeuCoDonChuaXong(IQueryable<DonHang> don, string ten)
    {
        var ma = await don.OrderBy(d => d.MaDonHang).Select(d => d.MaDonHang).Take(5).ToListAsync();
        if (ma.Count > 0)
            throw ApiException.Conflict($"{ten} đang có trong đơn chưa xong: DH{string.Join(", DH", ma)}. Thu tiền và phục vụ, hoặc hủy các đơn đó trước khi xóa.");
    }

    /// <summary>
    /// Xóa một hàng trong kho (đã kiểm không còn trong công thức đang dùng): bỏ các dòng công thức cũ còn trỏ tới
    /// (của món / topping đã xóa, và cả công thức của size đã tắt có dùng hàng này: chỉ bỏ một dòng thì bật lại size sẽ pha thiếu mà
    /// không ai báo; bỏ hết thì phải nhập lại công thức), rồi xóa hẳn nếu chưa có lịch sử kho, không thì DaXoa = 1. Chưa SaveChanges.
    /// Còn hàng → 409, kể cả khi hàng xóa theo bánh / topping (chủ quán 29/12/2026): phải xuất hủy hết trước, để mọi lượng
    /// hàng rời kho đều có dòng lịch sử (quy trình kho N2, Đ1-3). Gọi trong transaction: khóa dòng rồi mới đọc số còn, để lần nhập
    /// kho cùng lúc phải chờ và báo hàng không tồn tại.
    /// </summary>
    public static async Task XoaNguyenLieu(this AppDbContext db, NguyenLieu nl)
    {
        var ton = await KhoService.KhoaVaDocTon(db, nl.MaNguyenLieu);
        if (ton > 0)
            throw ApiException.Conflict(
                $"Còn {ton.ToString("#,##0.###", CultureInfo.GetCultureInfo("vi-VN"))} {nl.DonViTinh} {nl.TenNguyenLieu} trong kho — xuất hủy hết trước khi xóa");
        db.CongThucMons.RemoveRange(await db.CongThucMons.Where(c => c.MaNguyenLieu == nl.MaNguyenLieu
            || (c.MaChiTietMon != null && db.CongThucMons.Any(x => x.MaNguyenLieu == nl.MaNguyenLieu && x.MaChiTietMon == c.MaChiTietMon))).ToListAsync());
        bool coLichSu = await db.LichSuKhos.AnyAsync(l => l.MaNguyenLieu == nl.MaNguyenLieu);
        if (coLichSu) nl.DaXoa = true;
        else db.NguyenLieus.Remove(nl);
    }
}
