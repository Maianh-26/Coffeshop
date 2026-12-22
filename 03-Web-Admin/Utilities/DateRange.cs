namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Khoảng thời gian đang lọc của một trang (Tổng quan, Đơn hàng, Lịch sử kho), hiện bằng Components/DateRangeFilter.
/// Mốc nhanh (<see cref="DatePresets"/>) áp dụng ngay và tính lại mỗi lần tải; "Chọn khoảng ngày…" chỉ có hiệu lực
/// sau khi bấm Áp dụng.
/// </summary>
public sealed class DateRange
{
    /// <summary>Lựa chọn đang hiện trong ô chọn.</summary>
    public string Preset { get; set; } = DatePresets.Default;

    /// <summary>Lựa chọn ĐANG ÁP DỤNG.</summary>
    public string Applied { get; set; } = DatePresets.Default;

    /// <summary>
    /// Mốc đang lọc. Khoảng tự chọn: 00:00 của ngày bắt đầu / ngày kết thúc. Mốc nhanh: To = null (tới hiện tại);
    /// riêng trang Tổng quan tự tính mốc theo cột biểu đồ nên có thể có To.
    /// </summary>
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Bản nháp trong 2 ô Từ ngày / Đến ngày.</summary>
    public DateTime? CustomFrom { get; set; }
    public DateTime? CustomTo { get; set; }

    /// <summary>Lỗi của khoảng tự chọn, hiện dưới 2 ô ngày.</summary>
    public string? Error { get; set; }

    public bool IsCustom => Applied == DatePresets.Custom;

    /// <summary>Đang lọc khác mặc định (Hôm nay).</summary>
    public bool Active => Applied != DatePresets.Default;

    /// <summary>Về mặc định (nút Làm mới).</summary>
    public void Reset()
    {
        Preset = Applied = DatePresets.Default;
        From = To = CustomFrom = CustomTo = null;
        Error = null;
    }

    /// <summary>Áp dụng khoảng ngày tự chọn.</summary>
    public void SetCustom(DateTime from, DateTime to)
    {
        Preset = Applied = DatePresets.Custom;
        From = CustomFrom = from;
        To = CustomTo = to;
        Error = null;
    }

    /// <summary>Mốc nhanh: tính lại mốc đầu theo thời điểm hiện tại, để "24 giờ qua" luôn tính tới lúc này.</summary>
    public void RefreshPreset()
    {
        if (IsCustom) return;

        From = DatePresets.From(Applied, GioViet.Now);
        To = null;
    }

    /// <summary>Câu ghi rõ khoảng đang xem, ví dụ "Đang xem đơn tạo hôm nay (22/12/2026)"; null khi chưa tải lần nào.</summary>
    public string? Describe(string noun)
    {
        if (From is not { } from) return null;

        if (To is { } to)
        {
            return from.Date == to.Date
                ? $"Đang xem {noun} ngày {from:dd/MM/yyyy}"
                : $"Đang xem {noun} từ {from:dd/MM/yyyy} đến hết {to:dd/MM/yyyy}";
        }

        return Applied switch
        {
            DatePresets.Last24h => $"Đang xem {noun} từ {from:HH:mm dd/MM/yyyy} đến nay (trong 24 giờ qua)",
            DatePresets.Today => $"Đang xem {noun} hôm nay ({from:dd/MM/yyyy})",
            _ => $"Đang xem {noun} từ {from:dd/MM/yyyy} đến nay ({DatePresets.Label(Applied).ToLowerInvariant()})"
        };
    }
}
