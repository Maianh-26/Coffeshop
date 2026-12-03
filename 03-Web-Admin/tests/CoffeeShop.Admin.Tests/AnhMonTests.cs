using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Tests;

public class AnhMonTests
{
    private static readonly Uri Goc = new("http://localhost:3000/");

    [Theory]
    [InlineData("/images/mon/a.jpg", "http://localhost:3000/images/mon/a.jpg")]
    [InlineData("images/mon/a.jpg", "http://localhost:3000/images/mon/a.jpg")]
    [InlineData("https://cdn.vd/a.png", "https://cdn.vd/a.png")]
    [InlineData("HTTP://cdn.vd/a.png", "HTTP://cdn.vd/a.png")]
    public void Url_GhepGocMayChuApi(string hinhAnh, string mongDoi) =>
        Assert.Equal(mongDoi, AnhMon.Url(hinhAnh, Goc));

    [Fact]
    public void Url_BoPhanDuongDanCuaGoc() =>
        Assert.Equal("http://may-chu:3000/images/mon/a.jpg", AnhMon.Url("/images/mon/a.jpg", new Uri("http://may-chu:3000/api/v1/")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Url_Rong_TraNull(string? hinhAnh) => Assert.Null(AnhMon.Url(hinhAnh, Goc));

    [Theory]
    [InlineData(1000, "image/jpeg")]
    [InlineData(1000, "image/PNG")]
    [InlineData(AnhMon.KichThuocToiDa, "image/webp")]
    public void KiemTra_HopLe(long size, string loai) => Assert.Null(AnhMon.KiemTra(size, loai));

    [Theory]
    [InlineData(1000, "image/gif")]
    [InlineData(1000, "application/pdf")]
    [InlineData(1000, null)]
    public void KiemTra_SaiLoai(long size, string? loai) =>
        Assert.Equal("Chỉ chọn được ảnh JPG, PNG hoặc WEBP.", AnhMon.KiemTra(size, loai));

    [Fact]
    public void KiemTra_QuaCo() =>
        Assert.Equal("Ảnh tối đa 2 MB — chọn ảnh nhỏ hơn.", AnhMon.KiemTra(AnhMon.KichThuocToiDa + 1, "image/jpeg"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/images/mon/3f2a.jpg")]
    [InlineData("https://cdn.vd/a.png")]
    [InlineData("http://cdn.vd/a.png")]
    [InlineData("  https://cdn.vd/a.png  ")]
    public void MauLink_HopLe(string? link) => Assert.True(KhopMauLink(link));

    [Theory]
    [InlineData("abc")]
    [InlineData("cdn.vd/a.png")]
    [InlineData("ftp://cdn.vd/a.png")]
    [InlineData("/anh/a.png")]
    [InlineData("https://")]
    [InlineData("https://cdn.vd/a b.png")]
    public void MauLink_SaiDang(string link) => Assert.False(KhopMauLink(link));

    // Kiểm theo cả hai đường: thuộc tính [RegularExpression] của form và LinkHopLe dùng để vẽ giao diện — phải luôn khớp nhau
    private static bool KhopMauLink(string? link)
    {
        bool theoThuocTinh = new System.ComponentModel.DataAnnotations.RegularExpressionAttribute(AnhMon.MauLink).IsValid(link);
        Assert.Equal(theoThuocTinh, AnhMon.LinkHopLe(link));
        return theoThuocTinh;
    }
}
