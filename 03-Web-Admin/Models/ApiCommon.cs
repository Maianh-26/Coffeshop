using System.Text.Json;

namespace CoffeeShop.Admin.Models;

// Kiểu dùng chung của API. Tên thuộc tính trong Models = tên trường JSON của backend → giữ đúng chính tả.

/// <summary>Danh sách có phân trang (mon, don-hang, lich-su-kho).</summary>
public class PagedResult<T>
{
    public List<T> Data { get; set; } = [];
    public PageMeta Meta { get; set; } = new();
}

public class PageMeta
{
    public int Total { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>Nội dung lỗi: { error: { code, message, details } }.</summary>
public class ApiErrorBody
{
    public ApiErrorInfo? Error { get; set; }
}

public class ApiErrorInfo
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public JsonElement? Details { get; set; }
}

/// <summary>Các mã lỗi (error.code) web xử lý riêng; mã khác chỉ hiện error.message.</summary>
public static class ApiErrorCodes
{
    /// <summary>422: không đủ nguyên liệu để đặt món / bắt đầu pha / thu tiền đơn từ ngày trước.</summary>
    public const string OutOfIngredients = "HET_NGUYEN_LIEU";

    /// <summary>422: công thức có nguyên liệu vừa ngừng dùng / vừa đổi loại.</summary>
    public const string IngredientStopped = "NGUYEN_LIEU_NGUNG_DUNG";
    public const string IngredientWrongType = "NGUYEN_LIEU_SAI_LOAI";

    /// <summary>409: trùng ngày với khuyến mãi khác.</summary>
    public const string PromotionDateOverlap = "KHUYEN_MAI_TRUNG_NGAY";

    /// <summary>400: khuyến mãi mới / đổi ngày có ngày kết thúc trước hôm nay.</summary>
    public const string PromotionDatePassed = "KHUYEN_MAI_NGAY_DA_QUA";

    /// <summary>409: số nhận món đang thuộc một đơn chưa phục vụ xong.</summary>
    public const string PickupNumberInUse = "SO_NHAN_MON_DANG_DUNG";
}
