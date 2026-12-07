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

    [Theory]
    [InlineData(KieuMons.TheoSize, false)]
    [InlineData(KieuMons.CongThucCoDinh, false)]
    [InlineData(KieuMons.BanSan, true)]
    public void GanMotNguyenLieu_OnlyBanSan(string kind, bool expected) =>
        Assert.Equal(expected, KieuMons.GanMotNguyenLieu(kind));

    [Theory]
    [InlineData("cái", true)]
    [InlineData(" Phần ", true)]
    [InlineData("hộp", true)]
    [InlineData("gam", false)]
    [InlineData("ml", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void LaDonViDem_OnlyCountUnits(string? donVi, bool expected) =>
        Assert.Equal(expected, KieuMons.LaDonViDem(donVi));

    [Fact]
    public void SizesWithoutRecipe_BanSanChuaGanKho_StillWarns()
    {
        // Chủ quán 07/12/2026: bánh chưa gắn nguyên liệu kho thì chưa bán được → vẫn nhắc như món pha chế
        var banh = new Mon
        {
            KieuMon = KieuMons.BanSan,
            KichThuoc = [new() { MaKichThuoc = "M", DangApDung = true, CoCongThuc = false }]
        };
        Assert.Single(TrangThaiMon.SizesWithoutRecipe(banh));

        banh.KichThuoc[0].CoCongThuc = true;
        Assert.Empty(TrangThaiMon.SizesWithoutRecipe(banh));
    }
}
