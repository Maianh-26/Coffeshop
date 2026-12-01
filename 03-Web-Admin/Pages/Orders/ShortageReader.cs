using System.Text.Json;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>Đọc danh sách nguyên liệu thiếu từ lỗi 422 HET_NGUYEN_LIEU (khi tạo / sửa đơn và khi bắt đầu pha).</summary>
public static class ShortageReader
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    /// <summary>Từng nguyên liệu thiếu; rỗng nếu không phải lỗi thiếu nguyên liệu hoặc <c>details</c> không đọc được.</summary>
    public static List<ThieuNguyenLieu> Read(ApiException ex, ILogger logger)
    {
        if (ex.Code != ApiErrorCodes.OutOfIngredients || ex.Details is not { ValueKind: JsonValueKind.Array } details)
        {
            return [];
        }

        try
        {
            return details.Deserialize<List<ThieuNguyenLieu>>(Web) ?? [];
        }
        catch (JsonException jsonEx)
        {
            logger.LogWarning(jsonEx, "Không đọc được chi tiết thiếu nguyên liệu.");
            return [];
        }
    }
}
