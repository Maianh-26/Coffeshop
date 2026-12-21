using CoffeeShop.Admin.Models;
using Xunit;

namespace CoffeeShop.Admin.Tests;

/// <summary>Ô nhập mức đá / đường của danh mục (tùy chỉnh món trên tablet, 18/12/2026).</summary>
public class MucTuyChonsTests
{
    [Fact]
    public void Tach_BoTrongVaTrung() =>
        Assert.Equal(["50%", "100%"], MucTuyChons.Tach(" 50% ,, 100%, 50% ,"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" , ")]
    public void Tach_Trong_KhongCoMuc(string? text) => Assert.Empty(MucTuyChons.Tach(text));

    [Fact]
    public void Gop_ChoONhap() => Assert.Equal("30%, 50%, 100%", MucTuyChons.Gop(["30%", "50%", "100%"]));

    [Fact]
    public void Loi_QuaNhieuMucHoacQuaDai()
    {
        Assert.Null(MucTuyChons.Loi("50%, 100%", "đá"));
        Assert.NotNull(MucTuyChons.Loi(string.Join(",", Enumerable.Range(1, 11)), "đá"));
        Assert.NotNull(MucTuyChons.Loi(new string('x', 21), "đường"));
    }
}
