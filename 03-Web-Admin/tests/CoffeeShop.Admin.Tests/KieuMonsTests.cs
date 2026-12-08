using CoffeeShop.Admin.Models;
using Xunit;

namespace CoffeeShop.Admin.Tests;

/// <summary>Luật kiểu món theo danh mục (chủ quán chốt 03/12/2026).</summary>
public class KieuMonsTests
{
    [Theory]
    [InlineData(KieuMons.TheoSize, false, true, true)]
    [InlineData(KieuMons.CongThucCoDinh, true, false, true)]
    [InlineData(KieuMons.BanSan, true, false, false)]
    public void Rules_PerKind(string kind, bool motGia, bool choTopping, bool coCongThuc)
    {
        Assert.Equal(motGia, KieuMons.MotGia(kind));
        Assert.Equal(choTopping, KieuMons.ChoTopping(kind));
        Assert.Equal(coCongThuc, KieuMons.CoCongThuc(kind));
        Assert.NotEqual("", KieuMons.Label(kind));
    }

    [Fact]
    public void All_HasThreeKinds() =>
        Assert.Equal([KieuMons.TheoSize, KieuMons.CongThucCoDinh, KieuMons.BanSan], KieuMons.All);
}
