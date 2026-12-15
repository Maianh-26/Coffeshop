using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;
using Xunit;

namespace CoffeeShop.Admin.Tests;

/// <summary>Kho không lô (chủ quán 10/12/2026): kiểm tra phiếu nhập / xuất hủy, ô hạn của form Sửa và nhãn hạn sử dụng.</summary>
public class KhoHangTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static GiaoDichKhoForm Phieu(string loai) => new() { Loai = loai, MaNguyenLieu = 1, SoLuong = 10 };

    [Fact]
    public void NhapKho_ThieuHan_BaoLoi()
    {
        var loi = Assert.Single(Validate(Phieu(LoaiGiaoDichKho.NhapHang)));
        Assert.Equal("Nhập hết hạn ngày.", loi.ErrorMessage);
        Assert.Contains(nameof(GiaoDichKhoForm.HanSuDung), loi.MemberNames);
    }

    [Fact]
    public void NhapKho_HanTruocHomNay_BaoLoi()
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = GioViet.Today.AddDays(-1);
        Assert.Equal("Hết hạn ngày không được trước hôm nay.", Assert.Single(Validate(phieu)).ErrorMessage);
    }

    [Fact]
    public void NhapKho_HanHomNay_HopLe()
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = GioViet.Today;
        Assert.Empty(Validate(phieu));
    }

    [Fact]
    public void XuatHuy_ThieuLyDo_BaoLoi()
    {
        var loi = Validate(Phieu(LoaiGiaoDichKho.XuatHuy)).Select(r => r.ErrorMessage).ToList();
        Assert.Equal(["Nhập lý do xuất hủy."], loi);
    }

    [Fact]
    public void XuatHuy_KhongCanHanVaGia()
    {
        var phieu = Phieu(LoaiGiaoDichKho.XuatHuy);
        phieu.GhiChu = "Sữa hỏng";
        Assert.Empty(Validate(phieu));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("0", true)]
    [InlineData("300000", true)]
    [InlineData("-1", false)]
    [InlineData("1500.5", false)]
    public void NhapKho_GiaNhap(string? gia, bool hopLe)
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = GioViet.Today;
        phieu.GiaNhap = gia is null ? null : decimal.Parse(gia, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(hopLe, Validate(phieu).Count == 0);
    }

    [Theory]
    [InlineData(true, null, null, true)]    // hàng cũ chưa có hạn: để trống được
    [InlineData(true, 5, null, false)]      // đã có hạn: không bỏ trống
    [InlineData(true, 5, -3, true)]         // sửa về ngày đã qua được (hàng thật đã quá hạn)
    [InlineData(false, 5, null, true)]      // hết hàng: không có ô hạn
    public void SuaNguyenLieu_HanSuDung(bool coHang, int? hanCu, int? hanMoi, bool hopLe)
    {
        var form = new NguyenLieuForm
        {
            TenNguyenLieu = "Sữa", DonViTinh = "lít", CoHang = coHang,
            HanCu = hanCu is { } c ? GioViet.Today.AddDays(c) : null,
            HanSuDung = hanMoi is { } m ? GioViet.Today.AddDays(m) : null,
        };
        Assert.Equal(hopLe, Validate(form).Count == 0);
    }

    [Fact]
    public void SuaNguyenLieu_ChiGuiHanKhiDoi()
    {
        var form = new NguyenLieuForm { CoHang = true, HanCu = new DateTime(2026, 12, 20), HanSuDung = new DateTime(2026, 12, 20) };
        Assert.Null(form.HanSuDungDaDoi);
        form.HanSuDung = new DateTime(2026, 12, 18);
        Assert.Equal(new DateTime(2026, 12, 18), form.HanSuDungDaDoi);
        form.CoHang = false;
        Assert.Null(form.HanSuDungDaDoi);
    }

    [Theory]
    [InlineData("kg", true)]
    [InlineData("lít", true)]
    [InlineData("cái", true)]
    [InlineData("quả", true)]
    [InlineData("gam", false)]
    [InlineData("phần", false)]
    [InlineData("", false)]
    public void NguyenLieu_DonViChiTrongDanhSach(string donVi, bool hopLe) =>
        Assert.Equal(hopLe, Validate(new NguyenLieuForm { IsNew = true, TenNguyenLieu = "Thạch", DonViTinh = donVi }).Count == 0);

    [Theory]
    [InlineData("0.025", true)]
    [InlineData("1.5", true)]
    [InlineData("0.0005", false)]
    public void SoLuongKho_ToiDaBaSoLe(string soLuong, bool hopLe)
    {
        var so = decimal.Parse(soLuong, System.Globalization.CultureInfo.InvariantCulture);
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.SoLuong = so;
        Assert.Equal(hopLe, Validate(phieu).All(r => r.ErrorMessage != DonViKho.LoiBaSoLe));
        Assert.Equal(hopLe, Validate(new NguyenLieuForm { IsNew = true, TenNguyenLieu = "Thạch", DonViTinh = "kg", MucCanhBaoToiThieu = so }).Count == 0);
    }

    [Theory]
    [InlineData(TinhTrangHan.HetHan, "Có hàng quá hạn", "red")]
    [InlineData(TinhTrangHan.SapHetHan, "Sắp hết hạn", "yellow")]
    public void NhanHan(string tinhTrang, string nhanNguyenLieu, string mau)
    {
        Assert.Equal(nhanNguyenLieu, TinhTrangHan.LabelNguyenLieu(tinhTrang));
        Assert.Equal(mau, TinhTrangHan.Color(tinhTrang));
    }

    [Fact]
    public void ConHan_KhongCoNhan()
    {
        Assert.Null(TinhTrangHan.LabelNguyenLieu(null));
        Assert.Equal("—", TinhTrangHan.Ngay(null));
        Assert.Equal("08/12/2026", TinhTrangHan.Ngay(new DateTime(2026, 12, 8)));
    }
}
