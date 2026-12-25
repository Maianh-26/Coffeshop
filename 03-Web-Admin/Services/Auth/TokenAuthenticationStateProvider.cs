using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Services.Auth;

/// <summary>
/// Trạng thái đăng nhập cho Blazor ([Authorize], AuthorizeView). Phiên lưu ở sessionStorage:
/// F5 vẫn giữ đăng nhập, đóng tab thì phải đăng nhập lại.
/// </summary>
public class TokenAuthenticationStateProvider(
    IJSRuntime js, AppState appState, ILogger<TokenAuthenticationStateProvider> logger) : AuthenticationStateProvider
{
    private const string StorageKey = "coffeeshop.session";

    // Mọi lời gọi cùng chờ một lần đọc sessionStorage
    private Task? restoreTask;

    /// <summary>true = người dùng tự bấm Đăng xuất: trang Đăng nhập không cần nhớ trang đang mở.</summary>
    public bool SignedOutByUser { get; set; }

    /// <summary>Đọc phiên đã lưu. Program.cs gọi trước khi vẽ giao diện để F5 không chớp trang Đăng nhập.</summary>
    public Task InitializeAsync() => restoreTask ??= RestoreAsync();

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        await InitializeAsync();
        return CurrentState();
    }

    public Task SignInAsync(string token, string fullName, string role)
    {
        var claims = TokenClaims.TryRead(token);
        restoreTask ??= Task.CompletedTask;
        SignedOutByUser = false;

        return SetSessionAsync(new LoginSession(
            token, fullName, claims?.Role ?? role, claims?.ReliableExpiresUtc(DateTime.UtcNow)));
    }

    /// <summary>Người đang đăng nhập đổi tên của chính mình: cập nhật đầu trang và phiên đã lưu.</summary>
    public Task UpdateNameAsync(string fullName) =>
        appState.Session is { } session ? SetSessionAsync(session with { FullName = fullName }) : Task.CompletedTask;

    /// <param name="byUser">false = phiên hết hạn.</param>
    public Task SignOutAsync(bool byUser = true)
    {
        SignedOutByUser = byUser;
        return SetSessionAsync(null);
    }

    /// <summary>Đổi phiên hiện tại, lưu (hoặc xóa) trong sessionStorage rồi báo giao diện vẽ lại.</summary>
    private async Task SetSessionAsync(LoginSession? session)
    {
        appState.Session = session;

        try
        {
            if (session is null) await js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);
            else await js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, JsonSerializer.Serialize(session));
        }
        catch (JSException ex)
        {
            // Trình duyệt chặn storage: vẫn dùng được, chỉ không giữ đăng nhập khi F5
            logger.LogWarning(ex, "Không ghi được phiên đăng nhập vào sessionStorage.");
        }

        NotifyAuthenticationStateChanged(Task.FromResult(CurrentState()));
    }

    private async Task RestoreAsync()
    {
        try
        {
            string? json = await js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
            if (string.IsNullOrEmpty(json)) return;

            if (JsonSerializer.Deserialize<LoginSession>(json) is not { Token.Length: > 0 } session) return;

            // Vai trò và giờ hết hạn phải khớp với token: phần lưu trong sessionStorage người dùng sửa tay được
            var claims = TokenClaims.TryRead(session.Token);
            DateTime? expiresUtc = session.ExpiresUtc == claims?.ExpiresUtc ? session.ExpiresUtc : null;

            if (expiresUtc <= DateTime.UtcNow)
            {
                await js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);
                return;
            }

            appState.Session = session with { Role = claims?.Role ?? session.Role, ExpiresUtc = expiresUtc };
        }
        catch (Exception ex) when (ex is JSException or JsonException)
        {
            logger.LogWarning(ex, "Không khôi phục được phiên đăng nhập.");
        }
    }

    private AuthenticationState CurrentState()
    {
        var identity = appState.Session is { } session
            ? new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, session.FullName ?? ""), new Claim(ClaimTypes.Role, session.Role ?? "")], "Token")
            : new ClaimsIdentity();

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
