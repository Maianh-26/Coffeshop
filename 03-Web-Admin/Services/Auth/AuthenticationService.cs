using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services.Auth;

/// <summary>Đăng nhập, đăng xuất, đổi tên của tài khoản đang đăng nhập.</summary>
public class AuthenticationService(
    ApiClient api, TokenAuthenticationStateProvider authState, ILogger<AuthenticationService> logger)
{
    public async Task<LoginResult> LoginAsync(LoginForm form, CancellationToken ct = default)
    {
        DangNhapResponse result;
        try
        {
            result = await api.PostAsync<DangNhapResponse>("api/v1/auth/dang-nhap",
                new DangNhapRequest { TenDangNhap = form.Username.Trim(), MatKhau = form.Password }, ct);
        }
        catch (ApiException ex)
        {
            return Failure(ex.Status switch
            {
                401 => ServerMessage(ex) ?? "Sai tên đăng nhập hoặc mật khẩu.",
                403 => ServerMessage(ex) ?? "Tài khoản đã bị khóa, liên hệ quản lý.",
                400 => "Vui lòng nhập đủ tên đăng nhập và mật khẩu.",
                _ => ex.Message
            });
        }

        if (string.IsNullOrWhiteSpace(result.Token))
        {
            logger.LogWarning("Đăng nhập trả 200 nhưng không có token.");
            return Failure("Không đọc được phản hồi từ máy chủ.");
        }

        var user = result.NguoiDung;
        string name = string.IsNullOrWhiteSpace(user.HoTen) ? user.TenDangNhap : user.HoTen;

        await authState.SignInAsync(result.Token, name, user.VaiTro);
        return new LoginResult(true, user.VaiTro, null);
    }

    public Task LogoutAsync() => authState.SignOutAsync();

    /// <summary>Đổi tên hiển thị sau khi máy chủ đã lưu tên mới.</summary>
    public Task UpdateNameAsync(string fullName) => authState.UpdateNameAsync(fullName);

    private static LoginResult Failure(string message) => new(false, null, message);

    private static string? ServerMessage(ApiException ex) =>
        string.IsNullOrWhiteSpace(ex.ServerMessage) ? null : ex.ServerMessage;
}
