using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Tests;

public class SoGonTests
{
    [Theory]
    [InlineData("500.00", "500")]
    [InlineData("12.50", "12.5")]
    [InlineData("0.01", "0.01")]
    [InlineData("1942.40", "1942.4")]
    public void Gon_BoSo0Thua_GiuNguyenGiaTri(string vao, string ra)
    {
        decimal so = decimal.Parse(vao, System.Globalization.CultureInfo.InvariantCulture);

        decimal gon = SoGon.Gon(so);

        Assert.Equal(so, gon);
        Assert.Equal(ra, gon.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
