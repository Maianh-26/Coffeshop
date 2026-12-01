using CoffeeShop.Api.Data;
using Microsoft.AspNetCore.SignalR;

namespace CoffeeShop.Api.Hubs;

/// <summary>
/// Kênh đẩy SignalR <c>/hubs/don-hang</c>: máy chủ báo "đơn vừa đổi" ngay sau khi lưu, client đọc lại dữ liệu qua REST.
/// Tin đẩy chỉ là chuông, không thay REST: chuông rơi thì lần tải định kỳ của client vẫn lấy đủ.
/// </summary>
/// <remarks>
/// Không đặt [Authorize] cho cả hub vì tablet (không đăng nhập) cũng nghe tin "đã thanh toán" của đơn mình.
/// Chỉ kết nối có token NhanVien / QuanLy mới vào nhóm <see cref="NhomQuay"/> (nhận mọi đơn);
/// kết nối ẩn danh chỉ theo dõi được đúng một đơn qua <see cref="TheoDoiDon"/>, như GET don-hang/{id}/trang-thai đang công khai.
/// </remarks>
public class DonHangHub : Hub
{
    /// <summary>Nhóm các máy web admin (nhân viên, quản lý)</summary>
    public const string NhomQuay = "quay";

    /// <summary>Nhóm các kết nối đang theo dõi một đơn (tablet chờ thanh toán)</summary>
    public static string NhomDon(int maDonHang) => $"don-{maDonHang}";

    public override async Task OnConnectedAsync()
    {
        // Có gửi token mà token bị từ chối (hết hạn, tài khoản bị xóa / khóa / đổi vai trò / đổi mật khẩu): hub không có
        // [Authorize] nên kết nối sẽ thành ẩn danh, không nhận chuông mà web vẫn tưởng đã nối → cắt để web biết là mất kết nối.
        bool coGuiToken = Context.GetHttpContext()?.Request.Query.ContainsKey("access_token") == true;
        if (coGuiToken && Context.User?.Identity?.IsAuthenticated != true)
        {
            Context.Abort();
            return;
        }

        if (Context.User?.IsInRole(VaiTros.QuanLy) == true || Context.User?.IsInRole(VaiTros.NhanVien) == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, NhomQuay);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Tablet gọi sau khi đặt đơn để nhận <c>OrderPaymentConfirmed</c> của đơn đó.
    /// Mỗi kết nối chỉ theo dõi một đơn (gọi lại với đơn khác thì rời nhóm cũ) để không ai giữ được vô số nhóm.
    /// </summary>
    public async Task TheoDoiDon(int maDonHang)
    {
        if (Context.Items.TryGetValue(KhoaDonDangTheoDoi, out var cu) && cu is int maCu && maCu != maDonHang)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, NhomDon(maCu));
        Context.Items[KhoaDonDangTheoDoi] = maDonHang;
        await Groups.AddToGroupAsync(Context.ConnectionId, NhomDon(maDonHang));
    }

    private const string KhoaDonDangTheoDoi = "DonDangTheoDoi";
}
