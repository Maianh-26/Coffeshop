using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Models;
using Xunit;

namespace CoffeeShop.Admin.Tests;

/// <summary>Quản lý kho theo lô (chủ quán chốt 06/12/2026): kiểm tra phiếu nhập / xuất hủy và nhãn hạn sử dụng.</summary>
public class LoHangTests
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
        phieu.HanSuDung = DateTime.Today.AddDays(-1);
        Assert.Equal("Hết hạn ngày không được trước hôm nay.", Assert.Single(Validate(phieu)).ErrorMessage);
    }

    [Fact]
    public void NhapKho_HanHomNay_HopLe()
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = DateTime.Today;
        Assert.Empty(Validate(phieu));
    }

    [Fact]
    public void XuatHuy_ThieuLyDo_BaoLoi()
    {
        var loi = Validate(Phieu(LoaiGiaoDichKho.XuatHuy)).Select(r => r.ErrorMessage).ToList();
        Assert.Equal(["Nhập lý do xuất hủy."], loi);
    }

    [Fact]
    public void XuatHuy_KhongCanHanVaLo()
    {
        var phieu = Phieu(LoaiGiaoDichKho.XuatHuy);
        phieu.GhiChu = "Sữa hỏng";
        Assert.Empty(Validate(phieu));
    }

    [Theory]
    [InlineData(null, null, true)]     // lô tồn đầu kỳ chưa có hạn: để trống được
    [InlineData(5, null, false)]       // lô đã có hạn: không bỏ trống
    [InlineData(5, -1, false)]         // trước ngày nhập
    [InlineData(5, 0, true)]
    public void SuaLo_HanSuDung(int? hanCu, int? hanMoi, bool hopLe)
    {
        var ngayNhap = new DateTime(2026, 12, 1);
        var lo = new LoSua
        {
            NgayNhap = ngayNhap,
            HanCu = hanCu is { } c ? ngayNhap.AddDays(c) : null,
            HanSuDung = hanMoi is { } m ? ngayNhap.AddDays(m) : null,
        };
        Assert.Equal(hopLe, lo.Loi is null);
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
    [InlineData(TinhTrangHan.HetHan, "Có hàng quá hạn", "Quá hạn", "red")]
    [InlineData(TinhTrangHan.SapHetHan, "Sắp hết hạn", "Sắp hết hạn", "yellow")]
    public void NhanHan(string tinhTrang, string nhanNguyenLieu, string nhanLo, string mau)
    {
        Assert.Equal(nhanNguyenLieu, TinhTrangHan.LabelNguyenLieu(tinhTrang));
        Assert.Equal(nhanLo, TinhTrangHan.LabelLo(tinhTrang));
        Assert.Equal(mau, TinhTrangHan.Color(tinhTrang));
    }

    [Fact]
    public void ConHan_KhongCoNhan()
    {
        Assert.Null(TinhTrangHan.LabelNguyenLieu(null));
        Assert.Null(TinhTrangHan.LabelLo(null));
        Assert.Equal("—", TinhTrangHan.Ngay(null));
        Assert.Equal("08/12/2026", TinhTrangHan.Ngay(new DateTime(2026, 12, 8)));
    }
}
