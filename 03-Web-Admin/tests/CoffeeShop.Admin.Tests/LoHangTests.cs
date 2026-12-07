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
        Assert.Equal("Nhập hạn sử dụng.", loi.ErrorMessage);
        Assert.Contains(nameof(GiaoDichKhoForm.HanSuDung), loi.MemberNames);
    }

    [Fact]
    public void NhapKho_HanTruocHomNay_BaoLoi()
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = DateTime.Today.AddDays(-1);
        Assert.Equal("Hạn sử dụng không được trước hôm nay.", Assert.Single(Validate(phieu)).ErrorMessage);
    }

    [Fact]
    public void NhapKho_HanHomNay_HopLe()
    {
        var phieu = Phieu(LoaiGiaoDichKho.NhapHang);
        phieu.HanSuDung = DateTime.Today;
        Assert.Empty(Validate(phieu));
    }

    [Fact]
    public void XuatHuy_ThieuLoVaLyDo_BaoHaiLoi()
    {
        var loi = Validate(Phieu(LoaiGiaoDichKho.XuatHuy)).Select(r => r.ErrorMessage).ToList();
        Assert.Equal(["Chọn lô.", "Nhập lý do xuất hủy."], loi);
    }

    [Fact]
    public void XuatHuy_KhongCanHan()
    {
        var phieu = Phieu(LoaiGiaoDichKho.XuatHuy);
        phieu.MaLo = 3;
        phieu.GhiChu = "Sữa hỏng";
        Assert.Empty(Validate(phieu));
    }

    [Theory]
    [InlineData(0, null, true)]      // không có tồn ban đầu → không cần hạn
    [InlineData(100, null, false)]   // có tồn ban đầu → bắt buộc hạn
    [InlineData(100, 1, true)]
    public void ThemNguyenLieu_TonBanDau_CanHan(decimal ton, int? sauSoNgay, bool hopLe)
    {
        var form = new NguyenLieuForm
        {
            IsNew = true, TenNguyenLieu = "Sữa", DonViTinh = "ml", LoaiHang = LoaiHangKho.PhaChe, SoLuongTon = ton,
            HanSuDung = sauSoNgay is { } n ? DateTime.Today.AddDays(n) : null,
        };
        Assert.Equal(hopLe, Validate(form).Count == 0);
    }

    [Fact]
    public void SuaNguyenLieu_KhongKiemHan() =>
        Assert.Empty(Validate(new NguyenLieuForm { TenNguyenLieu = "Sữa", DonViTinh = "ml", LoaiHang = LoaiHangKho.PhaChe, SoLuongTon = 100 }));

    [Fact]
    public void ThemNguyenLieu_TonBanDauBang0_KhongNhanHan() =>
        Assert.Contains(Validate(new NguyenLieuForm
        {
            IsNew = true, TenNguyenLieu = "Sữa", DonViTinh = "ml", LoaiHang = LoaiHangKho.PhaChe, SoLuongTon = 0,
            HanSuDung = DateTime.Today.AddDays(5),
        }), r => r.ErrorMessage!.StartsWith("Tồn kho ban đầu bằng 0", StringComparison.Ordinal));

    [Fact]
    public void ThemNguyenLieu_BatBuocChonLoaiHang() =>
        Assert.Contains(Validate(new NguyenLieuForm { IsNew = true, TenNguyenLieu = "Sữa", DonViTinh = "ml" }), r => r.ErrorMessage == "Chọn loại hàng.");

    [Theory]
    [InlineData(LoaiHangKho.PhaChe, "phần", false)]
    [InlineData(LoaiHangKho.PhaChe, " Phần ", false)]
    [InlineData(LoaiHangKho.PhaChe, "gam", true)]
    [InlineData(LoaiHangKho.BanSan, "phần", true)]
    public void NguyenLieuPhaChe_KhongTinhTheoPhan(string loai, string donVi, bool hopLe) =>
        Assert.Equal(hopLe, Validate(new NguyenLieuForm { IsNew = true, TenNguyenLieu = "Thạch", DonViTinh = donVi, LoaiHang = loai }).Count == 0);

    [Theory]
    [InlineData(TinhTrangHan.HetHan, "Có hàng hết hạn", "Hết hạn", "red")]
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
