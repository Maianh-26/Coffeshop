using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;

namespace CoffeeShop.Admin.Tests;

/// <summary>Logic thuần của trang Đơn hàng: số nhận món, khi nào sửa được đơn, chuỗi lọc danh sách đơn (việc 5A.2).</summary>
public class DonHangTests
{
    private static DonHang Don(string thanhToan, string? phucVu) => new()
    {
        TrangThaiThanhToan = thanhToan,
        TrangThaiPhucVu = phucVu
    };

    [Theory]
    [InlineData(null)]   // bỏ số
    [InlineData(1)]
    [InlineData(25)]
    [InlineData(50)]
    public void SoNhanMon_HopLe(int? so) => Assert.Null(SoNhanMons.KiemTra(so));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    public void SoNhanMon_NgoaiBangGo_BaoLoi(int so) =>
        Assert.Equal("Số nhận món phải từ 1 đến 50.", SoNhanMons.KiemTra(so));

    [Fact]
    public void PhucVu_BackendKhongTra_CoiLaChoPhucVu() =>
        Assert.Equal(TrangThaiPhucVus.Waiting, Don(TrangThaiDon.Pending, null).PhucVu);

    [Theory]
    [InlineData(TrangThaiDon.Pending, TrangThaiPhucVus.Waiting, true)]
    [InlineData(TrangThaiDon.Pending, TrangThaiPhucVus.Preparing, false)]  // đang pha đã bị trừ kho theo món cũ → không sửa (P15)
    [InlineData(TrangThaiDon.Pending, TrangThaiPhucVus.Served, false)]
    [InlineData(TrangThaiDon.Paid, TrangThaiPhucVus.Waiting, false)]
    [InlineData(TrangThaiDon.Cancelled, TrangThaiPhucVus.Waiting, false)]
    public void CoTheSua_ChiDonChuaThuChuaPha(string thanhToan, string phucVu, bool expected) =>
        Assert.Equal(expected, Don(thanhToan, phucVu).CoTheSua);

    [Theory]
    [InlineData(TrangThaiDon.Pending, TrangThaiPhucVus.Waiting, true)]
    [InlineData(TrangThaiDon.Paid, TrangThaiPhucVus.Preparing, true)]
    [InlineData(TrangThaiDon.Paid, TrangThaiPhucVus.Served, false)]       // đã phục vụ → số được giải phóng
    [InlineData(TrangThaiDon.Cancelled, TrangThaiPhucVus.Preparing, false)] // đã hủy → số được giải phóng
    public void DangPhucVu_QuyetDinhSoNhanMonConBiKhoa(string thanhToan, string phucVu, bool expected) =>
        Assert.Equal(expected, Don(thanhToan, phucVu).DangPhucVu);

    [Fact]
    public void SoPhan_CongSoLuongMoiDong()
    {
        var don = Don(TrangThaiDon.Pending, null);
        Assert.Equal(0, don.SoPhan);   // backend không trả chi tiết

        don.ChiTiet = [new ChiTietDon { SoLuong = 2 }, new ChiTietDon { SoLuong = 3 }];
        Assert.Equal(5, don.SoPhan);
    }

    [Fact]
    public void QueryDanhSachDon_BoThamSoRong_NgayTheoIso_DenHetNgay()
    {
        var url = Query.Build("api/v1/don-hang",
            ("page", 2),
            ("limit", 20),
            ("trangThai", null),
            ("trangThaiPhucVu", TrangThaiPhucVus.Preparing),
            ("tuNgay", new DateTime(2026, 11, 30, 7, 5, 0)),
            ("denNgay", Query.EndOfDay(new DateTime(2026, 11, 30, 15, 0, 0))),
            ("sapXep", "-tongTien"),
            ("timKiem", ""));

        Assert.Equal("api/v1/don-hang?page=2&limit=20&trangThaiPhucVu=PREPARING"
            + "&tuNgay=2026-11-30T07%3A05%3A00.000&denNgay=2026-11-30T23%3A59%3A59.997&sapXep=-tongTien", url);
    }
}
