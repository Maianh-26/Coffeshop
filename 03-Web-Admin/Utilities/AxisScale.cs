using System.Globalization;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Trục doanh thu của biểu đồ Tổng quan, tự co giãn theo mốc có doanh thu cao nhất, chia mốc tròn:
/// bước = 1 / 2 / 2,5 / 5 × 10ⁿ đồng (tối thiểu 1.000 đ), tối đa 5 khoảng. Không có doanh thu → chỉ còn mốc 0 đ.
/// Ví dụ đỉnh 600.000 đ → 0 · 200k · 400k · 600k; đỉnh 3.450.000 đ → 0 · 1tr · 2tr · 3tr · 4tr.
/// </summary>
public readonly record struct AxisScale(decimal Step, int Steps)
{
    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>Mốc cao nhất của trục.</summary>
    public decimal Top => Step * Steps;

    /// <summary>Chia trục cho doanh thu cao nhất <paramref name="max"/>.</summary>
    public static AxisScale For(decimal max)
    {
        if (max <= 0) return new AxisScale(0, 0);

        double raw = (double)max / 5;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double normalized = raw / magnitude;
        double nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 2.5 ? 2.5 : normalized <= 5 ? 5 : 10;

        decimal step = Math.Max(1_000m, (decimal)(nice * magnitude));
        int steps = Math.Max(1, (int)Math.Ceiling(max / step));

        return new AxisScale(step, steps);
    }

    /// <summary>
    /// Số tiền gọn cho trục tiền: 200k, 1,5tr (số đầy đủ nằm trong thẻ số liệu và bảng).
    /// Làm tròn trước rồi mới xét ngưỡng, để 999.950 đ hiện "1tr" chứ không phải "1000k".
    /// </summary>
    public static string Compact(decimal value)
    {
        decimal thousands = Math.Round(value / 1_000m, 1);

        if (thousands >= 1_000m) return Math.Round(value / 1_000_000m, 2).ToString("0.##", Vi) + "tr";
        if (Math.Round(value) >= 1_000m) return thousands.ToString("0.#", Vi) + "k";

        return value.ToString("N0", Vi);
    }

    /// <summary>Nhãn trục tiền: "0 đ", "200k đ", "1,5tr đ".</summary>
    public static string Label(decimal value) => value <= 0 ? "0 đ" : Compact(value) + " đ";
}
