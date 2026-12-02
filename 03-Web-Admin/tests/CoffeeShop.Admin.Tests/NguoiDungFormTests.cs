using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Tests;

/// <summary>Ô "Nhập lại mật khẩu" của form tài khoản (T1).</summary>
public class NguoiDungFormTests
{
    private static List<string> LoiNhapLai(NguoiDungForm form)
    {
        var ketQua = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), ketQua, validateAllProperties: true);
        return ketQua.Where(r => r.MemberNames.Contains(nameof(NguoiDungForm.NhapLaiMatKhau)))
            .Select(r => r.ErrorMessage ?? "").ToList();
    }

    private static NguoiDungForm Form(string? matKhau, string? nhapLai, bool moi = true) => new()
    {
        TenDangNhap = "nhanvien2",
        HoTen = "Nhân viên",
        IsNew = moi,
        MatKhau = matKhau,
        NhapLaiMatKhau = nhapLai,
    };

    [Fact]
    public void Khop_KhongLoi() => Assert.Empty(LoiNhapLai(Form("abc123", "abc123")));

    [Theory]
    [InlineData("abc123", "abc124")]
    [InlineData("abc123", null)]
    [InlineData("abc123", "ABC123")]   // phân biệt hoa / thường như lúc đăng nhập
    public void KhongKhop_BaoLoi(string matKhau, string? nhapLai) => Assert.Single(LoiNhapLai(Form(matKhau, nhapLai)));

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(null, "")]
    public void SuaDeTrongCaHai_GiuMatKhauCu_KhongLoi(string? matKhau, string? nhapLai) =>
        Assert.Empty(LoiNhapLai(Form(matKhau, nhapLai, moi: false)));
}
