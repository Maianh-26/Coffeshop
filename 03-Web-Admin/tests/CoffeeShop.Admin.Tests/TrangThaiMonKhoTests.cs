using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Tests;

/// <summary>Trạng thái hiển thị của món, topping và tình trạng tồn kho nguyên liệu.</summary>
public class TrangThaiMonKhoTests
{
    [Theory]
    [InlineData(true, true, true, TrangThaiMon.NgungBan)]        // ngừng bán thắng mọi trạng thái khác
    [InlineData(false, false, true, TrangThaiMon.TamHet)]
    [InlineData(false, true, false, TrangThaiMon.TamHet)]      // kho không đủ cũng là Tạm hết (quy trình 08/12/2026)
    [InlineData(false, true, true, TrangThaiMon.DangBan)]
    public void Mon_ThuTuUuTienTrangThai(bool ngungBan, bool conHang, bool coTheBan, string expected)
    {
        var mon = new Mon { NgungBan = ngungBan, ConHang = conHang, CoTheBan = coTheBan };

        Assert.Equal(expected, TrangThaiMon.Of(mon));
    }

    [Theory]
    [InlineData(true, true, true, TrangThaiMon.NgungBan)]
    [InlineData(false, false, true, TrangThaiMon.TamHet)]
    [InlineData(false, true, false, TrangThaiMon.TamHet)]      // kho không đủ cũng là Tạm hết (quy trình 08/12/2026)
    [InlineData(false, true, true, TrangThaiMon.DangBan)]
    public void Topping_DungDuNguyenLieu(bool ngungBan, bool conHang, bool duNguyenLieu, string expected)
    {
        var topping = new Topping { NgungBan = ngungBan, ConHang = conHang, DuNguyenLieu = duNguyenLieu };

        Assert.Equal(expected, TrangThaiMon.Of(topping));
    }

    [Theory]
    [InlineData(false, 100, 10, TinhTrangKho.NgungSuDung)]
    [InlineData(true, 0, 10, TinhTrangKho.HetHang)]
    [InlineData(true, -5, 10, TinhTrangKho.HetHang)]   // tồn âm vẫn là hết hàng
    [InlineData(true, 10, 10, TinhTrangKho.SapHet)]    // bằng mức cảnh báo → sắp hết
    [InlineData(true, 11, 10, TinhTrangKho.DuDung)]
    public void Kho_TinhTrangTheoTonVaMucCanhBao(bool dangSuDung, decimal ton, decimal mucCanhBao, string expected)
    {
        var nl = new NguyenLieu { DangSuDung = dangSuDung, SoLuongTon = ton, MucCanhBaoToiThieu = mucCanhBao };

        Assert.Equal(expected, TinhTrangKho.Of(nl));
    }

    // Quy trình kho N5: tình trạng tính theo phần dùng được (Trong kho − Quá hạn), không tính hàng quá hạn chưa hủy
    [Theory]
    [InlineData(2000, 1800, 500, TinhTrangKho.SapHet)]   // 2 l sữa, 1,8 l quá hạn → còn dùng 0,2 l ≤ 0,5 l
    [InlineData(2000, 2000, 500, TinhTrangKho.HetHang)]  // toàn bộ quá hạn → hết hàng dù kệ còn 2 l
    [InlineData(2000, 0, 500, TinhTrangKho.DuDung)]      // không có hàng quá hạn → như cũ
    [InlineData(2000, 1500, 500, TinhTrangKho.SapHet)]   // dùng được đúng bằng mức cảnh báo
    public void Kho_TinhTrangTheoPhanDungDuoc(decimal trongKho, decimal quaHan, decimal mucCanhBao, string expected)
    {
        var nl = new NguyenLieu { DangSuDung = true, SoLuongTon = trongKho, SoLuongHetHan = quaHan, MucCanhBaoToiThieu = mucCanhBao };

        Assert.Equal(trongKho - quaHan, nl.DungDuoc);
        Assert.Equal(expected, TinhTrangKho.Of(nl));
    }

    [Theory]
    [InlineData(LoaiGiaoDichKho.NhapHang, "Nhập hàng", "green")]
    [InlineData(LoaiGiaoDichKho.XuatHuy, "Xuất hủy", "red")]
    [InlineData(LoaiGiaoDichKho.TieuHaoTheoDon, "Tiêu hao theo đơn", "yellow")]
    [InlineData(LoaiGiaoDichKho.HoanKhoHuyDon, "Hoàn kho do hủy đơn", "blue")]   // trả kho khi hủy đơn chưa pha (P14)
    public void LoaiGiaoDich_NhanVaMau(string loai, string nhan, string mau)
    {
        Assert.Equal(nhan, LoaiGiaoDichKho.Label(loai));
        Assert.Equal(mau, LoaiGiaoDichKho.Color(loai));
    }
}
