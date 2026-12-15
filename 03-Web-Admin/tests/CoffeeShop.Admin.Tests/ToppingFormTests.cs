using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Pages.Products;
using Xunit;

namespace CoffeeShop.Admin.Tests;

/// <summary>Giá thêm của topping: âm và quá lớn báo câu riêng, đúng nghĩa (TP-07).</summary>
public class ToppingFormTests
{
    [Theory]
    [InlineData("-1", "Giá thêm không được âm.")]
    [InlineData("1000000001", "Giá thêm tối đa 1.000.000.000 đ.")]
    [InlineData("1000000000", null)]
    [InlineData("0", null)]
    [InlineData(null, "Nhập giá thêm.")]
    public void GiaThem_MotCauBaoDungNghia(string? gia, string? cauBao)
    {
        var form = new Products.ToppingForm
        {
            TenTopping = "Trân châu",
            GiaThem = gia is null ? null : decimal.Parse(gia, System.Globalization.CultureInfo.InvariantCulture),
        };
        var loi = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), loi, validateAllProperties: true);
        Assert.Equal(cauBao, loi.SingleOrDefault()?.ErrorMessage);
    }
}
