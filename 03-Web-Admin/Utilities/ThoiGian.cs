namespace CoffeeShop.Admin.Utilities;

// Mọi thứ về thời gian: giờ Việt Nam (GioViet) → mốc lọc dùng chung (DatePresets) → khoảng đang lọc của một trang (DateRange).

/// <summary>
/// Đồng hồ của web admin: giờ Việt Nam (UTC+7, không có giờ mùa hè), giống backend (01-Backend-api/Common/GioViet).
/// Mọi mốc "Hôm nay", "24 giờ qua", đơn treo, hạn khuyến mãi đều tính theo đồng hồ này, nên máy quầy / điện thoại
/// đặt sai múi giờ vẫn lọc đúng như máy chủ. Kind = Unspecified, giống giờ backend trả về (không kèm offset).
/// </summary>
public static class GioViet
{
    private static readonly TimeSpan LechUtc = TimeSpan.FromHours(7);

    /// <summary>Thời điểm hiện tại theo giờ Việt Nam.</summary>
    public static DateTime Now => TuUtc(DateTime.UtcNow);

    /// <summary>00:00 hôm nay theo giờ Việt Nam.</summary>
    public static DateTime Today => Now.Date;

    /// <summary>Đổi một mốc UTC (ví dụ giờ hết hạn của token) sang giờ Việt Nam để hiển thị.</summary>
    public static DateTime TuUtc(DateTime utc) => DateTime.SpecifyKind(utc + LechUtc, DateTimeKind.Unspecified);

    /// <summary>
    /// Mốc "đến" ngay trước <paramref name="moc"/>: lùi 3 mili giây (bước nhỏ nhất của kiểu SQL DATETIME), vì backend lọc bằng &lt;=.
    /// </summary>
    public static DateTime LienTruoc(DateTime moc) => moc.AddMilliseconds(-3);

    /// <summary>Hết ngày cho bộ lọc "đến ngày": 23:59:59.997, gồm cả đơn tạo trong giây cuối cùng.</summary>
    public static DateTime? HetNgay(DateTime? ngay) => ngay is { } d ? LienTruoc(d.Date.AddDays(1)) : null;

    /// <summary>Hết ngày tròn giây (23:59:59) — ngày kết thúc của khuyến mãi lưu trong CSDL.</summary>
    public static DateTime HetNgayTronGiay(DateTime ngay) => ngay.Date.AddDays(1).AddSeconds(-1);
}

/// <summary>
/// Mốc lọc thời gian dùng chung cho mọi trang có lọc theo thời gian (Tổng quan, Đơn hàng, Lịch sử kho) —
/// cùng một bộ lựa chọn, cùng mặc định "Hôm nay" (chủ quán quyết định 25/11/2026, theo thiết kế trang Tổng quan).
/// Hôm nay = từ 00:00 hôm nay; 24 giờ qua = lùi đúng 24 giờ từ lúc này; 7 / 30 ngày qua = 7 / 30 ngày lịch,
/// tính cả hôm nay (từ 00:00 của 6 / 29 ngày trước). Các mốc nhanh không có mốc kết thúc → luôn gồm cả bản ghi
/// vừa tạo. "Chọn khoảng ngày…" mở 2 ô Từ ngày / Đến ngày. Không có "Tất cả thời gian" — khoảng dài dùng "Chọn khoảng ngày…".
/// </summary>
public static class DatePresets
{
    public const string Today = "today";     // từ 00:00 hôm nay tới hiện tại — lựa chọn mặc định
    public const string Last24h = "24h";
    public const string Last7 = "7d";
    public const string Last30 = "30d";
    public const string Custom = "custom";   // tự chọn Từ ngày / Đến ngày

    /// <summary>Lựa chọn mặc định của mọi trang (và là mốc nút Làm mới đưa về).</summary>
    public const string Default = Today;

    /// <summary>Thứ tự trong ô chọn: Hôm nay · 24 giờ · 7 ngày · 30 ngày · Chọn khoảng ngày…</summary>
    public static readonly string[] Options = [Today, Last24h, Last7, Last30, Custom];

    public static string Label(string preset) => preset switch
    {
        Today => "Hôm nay",
        Last24h => "Trong 24 giờ qua",
        Last7 => "Trong 7 ngày qua",
        Last30 => "Trong 30 ngày qua",
        _ => "Chọn khoảng ngày…"
    };

    /// <summary>Mốc bắt đầu của một mốc nhanh (giống cách trang Tổng quan tính); null với "Chọn khoảng ngày…".</summary>
    public static DateTime? From(string preset, DateTime now) => preset switch
    {
        Today => now.Date,
        Last24h => now.AddHours(-24),
        Last7 => now.Date.AddDays(-6),
        Last30 => now.Date.AddDays(-29),
        _ => null
    };

    /// <summary>
    /// Kiểm tra khoảng ngày tự chọn: phải điền đủ Từ ngày và Đến ngày (chủ quán chốt 15/12/2026 — thiếu một ô thì báo,
    /// không tự hiểu thành một ngày; xem một ngày thì chọn Từ = Đến). Trả về lỗi (tiếng Việt) hoặc null kèm khoảng đã chuẩn hóa về 00:00.
    /// </summary>
    public static string? ValidateCustom(DateTime? from, DateTime? to, out DateTime start, out DateTime end)
    {
        start = end = default;

        if (from is null || to is null) return "Hãy chọn đủ Từ ngày và Đến ngày.";

        start = from.Value.Date;
        end = to.Value.Date;

        if (end < start) return "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.";

        // Ô ngày có max nhưng vẫn gõ tay được ngày vượt mốc (form dùng novalidate) → kiểm tra lại cả 2 đầu
        if (start > GioViet.Today || end > GioViet.Today) return "Không chọn ngày trong tương lai.";

        return null;
    }
}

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
