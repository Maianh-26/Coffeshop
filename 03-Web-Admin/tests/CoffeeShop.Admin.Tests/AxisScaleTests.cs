using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Tests;

public class AxisScaleTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5000)]
    public void For_KhongCoDoanhThu_ChiConMoc0(decimal max)
    {
        var axis = AxisScale.For(max);

        Assert.Equal(0m, axis.Step);
        Assert.Equal(0, axis.Steps);
        Assert.Equal(0m, axis.Top);
    }

    [Theory]
    [InlineData(600_000, 200_000, 3)]        // bước 2 × 10ⁿ, đỉnh rơi đúng mốc
    [InlineData(3_450_000, 1_000_000, 4)]    // bước 10 × 10ⁿ, đỉnh nằm giữa 2 mốc → làm tròn lên
    [InlineData(1_200_000, 250_000, 5)]      // bước 2,5 × 10ⁿ
    [InlineData(125_000, 25_000, 5)]         // đúng biên 2,5 vẫn lấy 2,5
    [InlineData(126_000, 50_000, 3)]         // vừa vượt biên 2,5 → 5
    [InlineData(1_000_000, 200_000, 5)]      // đỉnh = đúng 5 khoảng
    [InlineData(5_000_000, 1_000_000, 5)]    // bước 1 × 10ⁿ
    [InlineData(500, 1_000, 1)]              // bước tối thiểu 1.000 đ
    public void For_ChiaMocTron(decimal max, decimal step, int steps)
    {
        var axis = AxisScale.For(max);

        Assert.Equal(step, axis.Step);
        Assert.Equal(steps, axis.Steps);
        Assert.True(axis.Top >= max);
        Assert.InRange(axis.Steps, 1, 5);
    }

    [Theory]
    [InlineData(999, "999")]
    [InlineData(999.6, "1k")]               // làm tròn tới 1.000 đ trước khi xét ngưỡng
    [InlineData(1_500, "1,5k")]
    [InlineData(200_000, "200k")]
    [InlineData(999_950, "1tr")]            // không hiện "1000k"
    [InlineData(1_500_000, "1,5tr")]
    [InlineData(1_234_567, "1,23tr")]
    public void Compact_RutGonTheoNgan_Trieu(decimal value, string expected)
    {
        Assert.Equal(expected, AxisScale.Compact(value));
    }

    [Theory]
    [InlineData(0, "0 đ")]
    [InlineData(-1, "0 đ")]
    [InlineData(200_000, "200k đ")]
    [InlineData(2_500_000, "2,5tr đ")]
    public void Label_ThemDonViDong(decimal value, string expected)
    {
        Assert.Equal(expected, AxisScale.Label(value));
    }
}
