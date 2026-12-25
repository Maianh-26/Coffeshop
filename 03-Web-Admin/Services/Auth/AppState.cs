namespace CoffeeShop.Admin.Services.Auth;

/// <summary>Phiên đăng nhập đang mở, null = chưa đăng nhập.</summary>
public class AppState
{
    public LoginSession? Session { get; set; }
}

/// <summary>Một phiên đăng nhập (cũng là nội dung lưu trong sessionStorage).</summary>
/// <param name="ExpiresUtc">Giờ hết hạn của token, null = không xác định được.</param>
public sealed record LoginSession(string Token, string FullName, string Role, DateTime? ExpiresUtc = null);
