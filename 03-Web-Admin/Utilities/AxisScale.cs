using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Trục tiền của biểu đồ Tổng quan: chia mốc tròn theo cột cao nhất, tối đa 5 khoảng.
/// Ví dụ cao nhất 600.000 đ → 0 · 200k · 400k · 600k.
/// </summary>
public readonly record struct AxisScale(decimal Step, int Steps)
{
    /// <summary>Mốc cao nhất của trục.</summary>
    public decimal Top => Step * Steps;

    public static AxisScale For(decimal max)
    {
        if (max <= 0) return new AxisScale(0, 0);

        // Bước = 1 / 2 / 2,5 / 5 / 10 × lũy thừa của 10, không nhỏ hơn 1.000 đ
        double raw = (double)max / 5;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double nice = (raw / magnitude) switch { <= 1 => 1, <= 2 => 2, <= 2.5 => 2.5, <= 5 => 5, _ => 10 };

        decimal step = Math.Max(1_000m, (decimal)(nice * magnitude));
        return new AxisScale(step, Math.Max(1, (int)Math.Ceiling(max / step)));
    }

    /// <summary>Nhãn trục: "0 đ", "200k đ", "1,5tr đ".</summary>
    public static string Label(decimal value) => value <= 0 ? "0 đ" : Compact(value) + " đ";

    private static string Compact(decimal value)
    {
        // Làm tròn trước rồi mới xét ngưỡng: 999.950 đ là "1tr", không phải "1000k"
        decimal thousands = Math.Round(value / 1_000m, 1);

        if (thousands >= 1_000m) return Math.Round(value / 1_000_000m, 2).ToString("0.##", Vi) + "tr";
        if (Math.Round(value) >= 1_000m) return thousands.ToString("0.#", Vi) + "k";

        return value.ToString("N0", Vi);
    }
}
