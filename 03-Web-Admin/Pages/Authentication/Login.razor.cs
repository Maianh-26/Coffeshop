using System.Text.RegularExpressions;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services.Auth;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace CoffeeShop.Admin.Pages.Authentication;

/// <summary>Trang Đăng nhập, phần chức năng (giao diện ở Login.razor).</summary>
public partial class Login
{
    [Inject] private AuthenticationService AuthService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ILogger<Login> Logger { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = default!;

    /// <summary>Trang người dùng định mở trước khi bị chuyển về đăng nhập.</summary>
    [SupplyParameterFromQuery] public string? ReturnUrl { get; set; }

    private readonly LoginForm model = new();
    private bool showPassword;
    private bool loading;
    private string? error;

    protected override async Task OnInitializedAsync()
    {
        // Đã đăng nhập mà mở lại /login thì vào thẳng trang quản lý
        var user = (await AuthState).User;
        if (user.Identity?.IsAuthenticated == true) OpenHome(user.IsInRole(Roles.Admin));
    }

    private void OpenHome(bool isAdmin) =>
        Navigation.NavigateTo(Roles.AfterLogin(SafeReturnUrl(), isAdmin), replace: true);

    /// <summary>Form còn thiếu ô → bỏ lỗi của lần đăng nhập trước, chỉ hiện lỗi dưới từng ô.</summary>
    private void ClearError() => error = null;

    private async Task HandleLogin()
    {
        if (loading) return;

        loading = true;
        error = null;

        try
        {
            var result = await AuthService.LoginAsync(model);

            if (result.Success)
            {
                OpenHome(result.Role == Roles.Admin);
            }
            else
            {
                error = result.Message ?? "Đăng nhập thất bại. Vui lòng kiểm tra lại.";
                model.Password = "";   // để gõ lại ngay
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

    /// <summary>
    /// ReturnUrl nếu là đường dẫn nội bộ, "" nếu không. Dùng danh sách ký tự cho phép thay vì chặn từng dạng, để không
    /// bị lợi dụng chuyển sang trang lạ hoặc chạy script (javascript:…, //evil.com, /\evil.com).
    /// </summary>
    private string SafeReturnUrl()
    {
        string raw = ReturnUrl ?? "";

        // Trình duyệt hiểu hai dạng này là trang của máy khác. Không TrimStart('/'): "//evil.com" sẽ thành đường dẫn hợp lệ
        if (raw.StartsWith("//", StringComparison.Ordinal) || raw.StartsWith("/\\", StringComparison.Ordinal)) return "";

        string path = raw.StartsWith('/') ? raw[1..] : raw;
        if (!SafeRelativePath().IsMatch(path) || path.StartsWith("login", StringComparison.OrdinalIgnoreCase)) return "";

        // Kiểm tra lần hai: địa chỉ đầy đủ phải nằm trong ứng dụng này
        Uri absolute = Navigation.ToAbsoluteUri(path);
        bool inApp = absolute.ToString().StartsWith(Navigation.BaseUri, StringComparison.OrdinalIgnoreCase)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps);

        return inApp ? path : "";
    }

    /// <summary>Bắt đầu bằng chữ / số, sau đó chỉ các ký tự của đường dẫn và query (không có ':', '\', khoảng trắng).</summary>
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9\-._~/?=&%]*$")]
    private static partial Regex SafeRelativePath();
}
