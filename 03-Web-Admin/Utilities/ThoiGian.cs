namespace CoffeeShop.Admin.Utilities;

/// <summary>Đồng hồ của web admin: luôn là giờ Việt Nam (UTC+7) như backend, dù máy khách đặt sai múi giờ.</summary>
public static class GioViet
{
    public static DateTime Now => TuUtc(DateTime.UtcNow);

    public static DateTime Today => Now.Date;

    public static DateTime TuUtc(DateTime utc) => DateTime.SpecifyKind(utc.AddHours(7), DateTimeKind.Unspecified);

    /// <summary>Mốc ngay trước <paramref name="moc"/>: lùi 3 mili giây, bước nhỏ nhất của kiểu DATETIME trong SQL Server.</summary>
    public static DateTime LienTruoc(DateTime moc) => moc.AddMilliseconds(-3);

    /// <summary>Hết ngày cho bộ lọc "đến ngày": 23:59:59.997.</summary>
    public static DateTime? HetNgay(DateTime? ngay) => ngay is { } d ? LienTruoc(d.Date.AddDays(1)) : null;

    /// <summary>Hết ngày tròn giây (23:59:59): ngày kết thúc khuyến mãi.</summary>
    public static DateTime HetNgayTronGiay(DateTime ngay) => ngay.Date.AddDays(1).AddSeconds(-1);
}

/// <summary>Các mốc lọc thời gian dùng chung cho Tổng quan, Đơn hàng, Lịch sử kho.</summary>
public static class DatePresets
{
    public const string Today = "today";
    public const string Last24h = "24h";
    public const string Last7 = "7d";
    public const string Last30 = "30d";
    public const string Custom = "custom";

    public const string Default = Today;

    public static readonly string[] Options = [Today, Last24h, Last7, Last30, Custom];

    public static string Label(string preset) => preset switch
    {
        Today => "Hôm nay",
        Last24h => "Trong 24 giờ qua",
        Last7 => "Trong 7 ngày qua",
        Last30 => "Trong 30 ngày qua",
        _ => "Chọn khoảng ngày…"
    };

    /// <summary>Mốc bắt đầu (7 / 30 ngày tính cả hôm nay), null với khoảng tự chọn.</summary>
    public static DateTime? From(string preset, DateTime now) => preset switch
    {
        Today => now.Date,
        Last24h => now.AddHours(-24),
        Last7 => now.Date.AddDays(-6),
        Last30 => now.Date.AddDays(-29),
        _ => null
    };

    /// <summary>Kiểm tra khoảng tự chọn: trả câu lỗi, hoặc null kèm khoảng đã đưa về 00:00.</summary>
    public static string? ValidateCustom(DateTime? from, DateTime? to, out DateTime start, out DateTime end)
    {
        start = from?.Date ?? default;
        end = to?.Date ?? default;

        if (from is null || to is null) return "Hãy chọn đủ Từ ngày và Đến ngày.";
        if (end < start) return "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.";
        if (end > GioViet.Today) return "Không chọn ngày trong tương lai.";

        return null;
    }
}

/// <summary>Khoảng thời gian đang lọc của một trang, hiện bằng Components/DateRangeFilter.</summary>
public sealed class DateRange
{
    /// <summary>Lựa chọn đang hiện trong ô chọn.</summary>
    public string Preset { get; set; } = DatePresets.Default;

    /// <summary>Lựa chọn đang áp dụng ("Chọn khoảng ngày…" chỉ áp dụng khi bấm nút).</summary>
    public string Applied { get; set; } = DatePresets.Default;

    /// <summary>Khoảng đang lọc; To = null là tới hiện tại.</summary>
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Hai ô Từ ngày / Đến ngày đang nhập, và câu lỗi của chúng.</summary>
    public DateTime? CustomFrom { get; set; }
    public DateTime? CustomTo { get; set; }
    public string? Error { get; set; }

    public bool IsCustom => Applied == DatePresets.Custom;

    /// <summary>Đang lọc khác mặc định.</summary>
    public bool Active => Applied != DatePresets.Default;

    public void Reset()
    {
        Preset = Applied = DatePresets.Default;
        From = To = CustomFrom = CustomTo = null;
        Error = null;
    }

    public void SetCustom(DateTime from, DateTime to)
    {
        Preset = Applied = DatePresets.Custom;
        From = CustomFrom = from;
        To = CustomTo = to;
        Error = null;
    }

    /// <summary>Tính lại mốc đầu theo thời điểm hiện tại (gọi trước mỗi lần tải).</summary>
    public void RefreshPreset()
    {
        if (IsCustom) return;

        From = DatePresets.From(Applied, GioViet.Now);
        To = null;
    }

    /// <summary>Ví dụ "Đang xem đơn tạo hôm nay (22/12/2026)"; null khi chưa tải lần nào.</summary>
    public string? Describe(string noun) => (From, To, Applied) switch
    {
        (null, _, _) => null,
        ({ } from, { } to, _) when from.Date == to.Date => $"Đang xem {noun} ngày {from:dd/MM/yyyy}",
        ({ } from, { } to, _) => $"Đang xem {noun} từ {from:dd/MM/yyyy} đến hết {to:dd/MM/yyyy}",
        ({ } from, _, DatePresets.Last24h) => $"Đang xem {noun} từ {from:HH:mm dd/MM/yyyy} đến nay (trong 24 giờ qua)",
        ({ } from, _, DatePresets.Today) => $"Đang xem {noun} hôm nay ({from:dd/MM/yyyy})",
        ({ } from, _, _) => $"Đang xem {noun} từ {from:dd/MM/yyyy} đến nay ({DatePresets.Label(Applied).ToLowerInvariant()})"
    };
}
