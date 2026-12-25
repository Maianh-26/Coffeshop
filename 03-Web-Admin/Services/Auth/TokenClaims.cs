using System.Text.Json;

namespace CoffeeShop.Admin.Services.Auth;

/// <summary>
/// Vai trò và giờ hết hạn đọc từ chính token (JWT) do backend cấp. Không kiểm tra chữ ký: việc đó của máy chủ.
/// </summary>
/// <param name="Role">null = token không ghi vai trò.</param>
public sealed record TokenClaims(string? Role, DateTime? ExpiresUtc)
{
    /// <summary>Token của backend dài 12 giờ, cộng 1 giờ dự phòng.</summary>
    private static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(13);

    /// <summary>
    /// Giờ hết hạn, chỉ khi thời gian còn lại hợp lý (0–13 giờ). Máy khách chạy sai giờ → null: không tự đăng xuất theo
    /// đồng hồ máy khách, chờ máy chủ trả 401.
    /// </summary>
    public DateTime? ReliableExpiresUtc(DateTime nowUtc) =>
        ExpiresUtc > nowUtc && ExpiresUtc - nowUtc <= MaxLifetime ? ExpiresUtc : null;

    /// <summary>null = không phải JWT đọc được.</summary>
    public static TokenClaims? TryRead(string token)
    {
        string[] parts = token.Split('.');
        if (parts.Length != 3) return null;

        try
        {
            using var payload = JsonDocument.Parse(DecodeBase64Url(parts[1]));
            var root = payload.RootElement;

            string? role = root.TryGetProperty("role", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() : null;
            DateTime? expires = root.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out long seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
                : null;

            return new TokenClaims(string.IsNullOrEmpty(role) ? null : role, expires);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private static byte[] DecodeBase64Url(string value)
    {
        string base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
    }
}
