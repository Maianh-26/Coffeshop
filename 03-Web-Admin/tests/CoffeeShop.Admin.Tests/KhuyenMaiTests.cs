using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Tests;

/// <summary>Trạng thái hiển thị của khuyến mãi và kiểm tra form Thêm / Sửa khuyến mãi.</summary>
public class KhuyenMaiTests
{
    private static readonly DateTime Bat = new(2026, 12, 10);
    private static readonly DateTime Ket = new(2026, 12, 12, 23, 59, 59);

    private static KhuyenMai Km(bool dangApDung) =>
        new() { NgayBatDau = Bat, NgayKetThuc = Ket, DangApDung = dangApDung };

    [Fact]
    public void Of_BackendBaoDangApDung_LuonLaDangApDung()
    {
        // Máy khách lệch giờ (đã qua ngày kết thúc) vẫn tin backend
        Assert.Equal(TrangThaiKhuyenMai.DangApDung, TrangThaiKhuyenMai.Of(Km(true), Ket.AddHours(2)));
    }

    [Theory]
    [InlineData("2026-12-01", TrangThaiKhuyenMai.ChuaBatDau)]
    [InlineData("2026-12-10 00:05", TrangThaiKhuyenMai.ChuaBatDau)]   // máy khách nhanh vài phút so với backend
    [InlineData("2026-12-12 23:58", TrangThaiKhuyenMai.DaKetThuc)]    // máy khách chậm vài phút so với backend
    [InlineData("2026-12-20", TrangThaiKhuyenMai.DaKetThuc)]
    public void Of_BackendBaoKhongApDung_ChiConChuaBatDauHoacDaKetThuc(string now, string expected)
    {
        Assert.Equal(expected, TrangThaiKhuyenMai.Of(Km(false), DateTime.Parse(now)));
    }

    [Fact]
    public void Of_KhuyenMaiMotNgay_CuoiNgayBackendBaoHet_LaDaKetThuc()
    {
        var motNgay = new KhuyenMai { NgayBatDau = Bat, NgayKetThuc = Bat.AddDays(1).AddSeconds(-1), DangApDung = false };

        Assert.Equal(TrangThaiKhuyenMai.DaKetThuc, TrangThaiKhuyenMai.Of(motNgay, Bat.AddHours(23).AddMinutes(58)));
    }

    [Theory]
    [InlineData(TrangThaiKhuyenMai.DangApDung, "green")]
    [InlineData(TrangThaiKhuyenMai.DaKetThuc, "gray")]
    [InlineData(TrangThaiKhuyenMai.ChuaBatDau, "yellow")]
    public void Color_MoiTrangThaiMotMau(string status, string expected)
    {
        Assert.Equal(expected, TrangThaiKhuyenMai.Color(status));
    }

    private static List<ValidationResult> Validate(KhuyenMaiForm form)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);
        return results;
    }

    private static KhuyenMaiForm Form(string start, string end, decimal pct = 20) => new()
    {
        Code = "SALE2010",
        PhanTramGiam = pct,
        NgayBatDau = DateTime.Parse(start),
        NgayKetThuc = DateTime.Parse(end),
    };

    [Fact]
    public void Validate_NgayKetThucTruocNgayBatDau_BaoLoiTaiNgayKetThuc()
    {
        var error = Assert.Single(Validate(Form("2026-10-21", "2026-10-20")));

        Assert.Equal([nameof(KhuyenMaiForm.NgayKetThuc)], error.MemberNames);
    }

    [Theory]
    [InlineData("2026-10-20", "2026-10-20")]   // khuyến mãi một ngày
    [InlineData("2026-10-20", "2026-10-22")]
    public void Validate_KhoangNgayHopLe_KhongLoi(string start, string end)
    {
        Assert.Empty(Validate(Form(start, end)));
    }

    [Fact]
    public void Validate_BoTrongPhanTramVaNgay_BaoLoiTungO()
    {
        var form = new KhuyenMaiForm { Code = "SALE2010" };
        var members = Validate(form).SelectMany(r => r.MemberNames).ToList();

        Assert.Contains(nameof(KhuyenMaiForm.PhanTramGiam), members);
        Assert.Contains(nameof(KhuyenMaiForm.NgayBatDau), members);
        Assert.Contains(nameof(KhuyenMaiForm.NgayKetThuc), members);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100.5)]
    public void Validate_PhanTramNgoai001Den100_BaoLoi(double pct)
    {
        Assert.Contains(Validate(Form("2026-10-20", "2026-10-20", (decimal)pct)),
            r => r.MemberNames.Contains(nameof(KhuyenMaiForm.PhanTramGiam)));
    }
}
