using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services.Auth;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace CoffeeShop.Admin.Pages.Authentication;

public partial class Login
{
    [Inject]
    private AuthenticationService AuthService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ILogger<Login> Logger { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthState { get; set; }

    /// <summary>
    /// Trang người dùng định mở trước khi bị chuyển về đăng nhập.
    /// </summary>
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    private LoginForm model = new();

    private bool showPassword;
    private bool loading;
    private string? error;

    // Form không hợp lệ ở trình duyệt → bỏ lỗi đăng nhập lần trước, chỉ còn lỗi dưới từng ô (CN-06)
    private void ClearError() => error = null;

    protected override async Task OnInitializedAsync()
    {
        // Đã đăng nhập rồi (ví dụ F5 ở /login) thì vào thẳng trang quản lý
        if (AuthState is not null)
        {
            var state = await AuthState;

            if (state.User.Identity?.IsAuthenticated == true)
            {
                Navigation.NavigateTo(TargetAfterLogin(state.User.IsInRole(Roles.Admin)), replace: true);
            }
        }
    }

    private async Task HandleLogin()
    {
        if (loading) return;

        try
        {
            loading = true;
            error = null;

            var result = await AuthService.LoginAsync(model);

            if (result.Success)
            {
                Navigation.NavigateTo(TargetAfterLogin(result.Role == Roles.Admin), replace: true);
            }
            else
            {
                error = result.Message ?? "Đăng nhập thất bại. Vui lòng kiểm tra lại.";

                // Xóa mật khẩu sai để gõ lại ngay
                model.Password = "";
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Lỗi không mong muốn khi đăng nhập.");
            error = "Đã có lỗi xảy ra. Vui lòng thử lại.";
        }
        finally
        {
            loading = false;
        }
    }

    /// <summary>Trang mở sau khi đăng nhập (đã lọc returnUrl an toàn, rồi lọc theo quyền — xem <see cref="Roles.AfterLogin"/>).</summary>
    private string TargetAfterLogin(bool isAdmin) => Roles.AfterLogin(SafeReturnUrl(), isAdmin);

    /// <summary>
    /// Chỉ cho quay về đường dẫn NỘI BỘ của ứng dụng — dùng danh sách CHO PHÉP, không dùng danh sách chặn,
    /// để chặn mọi dạng chuyển hướng ra ngoài / chạy script
    /// (javascript:..., //evil.com, /\evil.com, ký tự tab/điều khiển ở đầu…).
    /// </summary>
    private string SafeReturnUrl()
    {
        string raw = ReturnUrl ?? "";

        // "//evil.com", "/\evil.com": trình duyệt hiểu là trang của máy khác — coi như không có returnUrl, về trang chủ.
        // Chỉ bỏ MỘT dấu '/' đầu, không TrimStart: cắt hết thì "//evil.com" thành "evil.com" hợp lệ và mở trang lạ (DN-30).
        if (raw.StartsWith("//", StringComparison.Ordinal) || raw.StartsWith("/\\", StringComparison.Ordinal))
        {
            return "";
        }

        string candidate = raw.StartsWith('/') ? raw[1..] : raw;

        // Chữ/số ở đầu; sau đó chỉ các ký tự an toàn của đường dẫn + query.
        // Không có ':' (scheme), '\', khoảng trắng hay ký tự điều khiển.
        if (candidate.Length == 0
            || !SafeRelativePath().IsMatch(candidate)
            || candidate.StartsWith("login", StringComparison.OrdinalIgnoreCase))
        {
            return "";
        }

        // Lớp kiểm tra thứ hai: đường dẫn tuyệt đối phải nằm trong ứng dụng này
        Uri absolute = Navigation.ToAbsoluteUri(candidate);

        return absolute.ToString().StartsWith(Navigation.BaseUri, StringComparison.OrdinalIgnoreCase)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            ? candidate
            : "";
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9\-._~/?=&%]*$")]
    private static partial System.Text.RegularExpressions.Regex SafeRelativePath();
}
