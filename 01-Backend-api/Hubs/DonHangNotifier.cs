using CoffeeShop.Api.Data;
using Microsoft.AspNetCore.SignalR;

namespace CoffeeShop.Api.Hubs;

/// <summary>
/// Rung chuông qua <see cref="DonHangHub"/> sau khi một thao tác trên đơn đã lưu xong.
/// Gửi lỗi chỉ ghi log, không làm hỏng request: dữ liệu đã lưu, client tự bù bằng lần tải định kỳ.
/// </summary>
public class DonHangNotifier(IHubContext<DonHangHub> hub, ILogger<DonHangNotifier> logger)
{
    /// <summary>Sự kiện "ReceiveNewOrder": có đơn mới (tuTablet = khách tự đặt, không có nhân viên tạo hộ)</summary>
    public Task DonMoi(DonHang d) =>
        Gui("ReceiveNewOrder", new { d.MaDonHang, TuTablet = d.MaNguoiDung is null }, DonHangHub.NhomQuay);

    /// <summary>Sự kiện "OrderPaymentConfirmed": đơn vừa được thu tiền — tới web admin và tablet đang theo dõi đơn đó</summary>
    public Task DaThanhToan(int maDonHang, string? phuongThucThanhToan) =>
        Gui("OrderPaymentConfirmed", new { MaDonHang = maDonHang, PhuongThucThanhToan = phuongThucThanhToan },
            DonHangHub.NhomQuay, DonHangHub.NhomDon(maDonHang));

    /// <summary>Sự kiện "OrderUpdated": đơn đổi vì thao tác khác (sửa món, hủy, số nhận món, phục vụ, đổi hình thức)</summary>
    public Task DaDoi(int maDonHang) =>
        Gui("OrderUpdated", new { MaDonHang = maDonHang }, DonHangHub.NhomQuay, DonHangHub.NhomDon(maDonHang));

    private async Task Gui(string suKien, object noiDung, params string[] nhom)
    {
        try
        {
            await hub.Clients.Groups(nhom).SendAsync(suKien, noiDung);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không gửi được sự kiện {SuKien} qua SignalR", suKien);
        }
    }
}
