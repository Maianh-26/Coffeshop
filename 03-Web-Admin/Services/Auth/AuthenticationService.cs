using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services.Auth;

/// <summary>
/// Đăng nhập (api/v1/auth/dang-nhap) và đăng xuất. Tài khoản đang đăng nhập: AccountService.GetMeAsync.
/// Không có quên mật khẩu: quán chỉ vài tài khoản, chủ quán đặt lại mật khẩu ở trang Tài khoản (Sửa → Mật khẩu mới).
/// </summary>
public class AuthenticationService
{
    private readonly ApiClient _api;
    private readonly TokenAuthenticationStateProvider _authState;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        ApiClient api,
        TokenAuthenticationStateProvider authState,
        ILogger<AuthenticationService> logger)
    {
        _api = api;
        _authState = authState;
        _logger = logger;
    }

    /// <summary>
    /// Đăng nhập: POST api/v1/auth/dang-nhap → { token, hetHan, nguoiDung }.
    /// Sai thông tin → 401, tài khoản bị khóa → 403 (backend trả error.message tiếng Việt).
    /// </summary>
    public async Task<LoginResult> LoginAsync(LoginForm form, CancellationToken ct = default)
    {
        DangNhapResponse result;

        try
        {
            result = await _api.PostAsync<DangNhapResponse>("api/v1/auth/dang-nhap",
                new DangNhapRequest { TenDangNhap = form.Username.Trim(), MatKhau = form.Password }, ct);
        }
        catch (ApiException ex)
        {
            // Ba mã có câu riêng ở trang Đăng nhập; còn lại (mất mạng, máy chủ lỗi…) dùng câu chung của ApiClient
            return Failure(ex.Status switch
            {
                401 => ServerMessageOr(ex, "Sai tên đăng nhập hoặc mật khẩu."),
                403 => ServerMessageOr(ex, "Tài khoản đã bị khóa, liên hệ quản lý."),
                400 => "Vui lòng nhập đủ tên đăng nhập và mật khẩu.",
                _ => ex.Message
            });
        }

        // Thành công mà không có token → coi là phản hồi lỗi (không thì mọi request sau đều 401)
        if (string.IsNullOrWhiteSpace(result.Token))
        {
            _logger.LogWarning("Đăng nhập trả 200 nhưng không có token.");
            return Failure("Không đọc được phản hồi từ máy chủ.");
        }

        string fullName = string.IsNullOrWhiteSpace(result.NguoiDung.HoTen)
            ? result.NguoiDung.TenDangNhap
            : result.NguoiDung.HoTen;

        await _authState.SignInAsync(result.Token, fullName, result.NguoiDung.VaiTro);

        return new LoginResult(true, result.NguoiDung.VaiTro, null);
    }

    public Task LogoutAsync() => _authState.SignOutAsync();

    /// <summary>Đổi tên hiển thị của tài khoản đang đăng nhập (sau khi máy chủ đã lưu tên mới).</summary>
    public Task UpdateNameAsync(string fullName) => _authState.UpdateNameAsync(fullName);

    private static LoginResult Failure(string message) => new(false, null, message);

    private static string ServerMessageOr(ApiException ex, string fallback) =>
        string.IsNullOrWhiteSpace(ex.ServerMessage) ? fallback : ex.ServerMessage;
}
