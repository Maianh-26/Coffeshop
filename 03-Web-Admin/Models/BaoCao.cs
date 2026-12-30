namespace CoffeeShop.Admin.Models;

// Báo cáo — api/v1/bao-cao/*. Tiền thu tính theo giờ thu, tiền hoàn trừ vào ngày hoàn.

public class BaoCaoDoanhThu
{
    public int SoDonDaThanhToan { get; set; }

    // Hai số này đếm theo giờ tạo đơn; đơn hoàn tiền đếm theo giờ hoàn
    public int SoDonChoThanhToan { get; set; }
    public int SoDonHuy { get; set; }
    public int SoDonHoanTien { get; set; }

    /// <summary>Doanh thu thuần = tiền đã thu − tiền hoàn.</summary>
    public decimal DoanhThu { get; set; }

    public decimal TienHoan { get; set; }

    public decimal TienDaThu => DoanhThu + TienHoan;

    public decimal GiaTriDonTrungBinh { get; set; }

    /// <summary>Tiền đã thu theo hình thức: "CASH" / "QR_TRANSFER" → tiền.</summary>
    public Dictionary<string, decimal> TheoPhuongThuc { get; set; } = [];

    public List<DoanhThuNgay> TheoNgay { get; set; } = [];

    // Tiền kho: null khi có dòng lịch sử kho chưa có giá → hiện "Thiếu giá nhập"
    public decimal? TienNguyenLieu { get; set; }
    public decimal? TienXuatHuy { get; set; }

    /// <summary>Nguyên liệu đã dùng + hàng xuất hủy.</summary>
    public decimal? GiaVon { get; set; }

    /// <summary>Doanh thu thuần − giá vốn (chưa trừ lương, mặt bằng, điện nước).</summary>
    public decimal? LoiNhuanGop { get; set; }

    /// <summary>Tiền đã chi nhập hàng, chưa phải giá vốn.</summary>
    public decimal? TienNhapHang { get; set; }

    public const string ThieuGiaNhap = "Thiếu giá nhập";
}

public class DoanhThuNgay
{
    public DateOnly Ngay { get; set; }
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

public class GioCaoDiem
{
    public int Gio { get; set; }
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

public class MonBanChay
{
    public string TenMon { get; set; } = "";
    public int SoLuong { get; set; }

    /// <summary>Tiền món, không gồm topping.</summary>
    public decimal DoanhThu { get; set; }

    public decimal DoanhThuTopping { get; set; }

    /// <summary>Tiền món + tiền topping gọi kèm.</summary>
    public decimal TongDoanhThu { get; set; }
}

/// <summary>Khoảng thời gian gửi lên api/v1/bao-cao/* (null = không giới hạn đầu đó).</summary>
public sealed record DashboardFilter(DateTime? From, DateTime? To);

/// <summary>Đơn vị thời gian của một cột biểu đồ.</summary>
public enum DonViMoc { Gio, Ngay, Thang }

/// <summary>Một cột của biểu đồ, cũng là một dòng trong bảng doanh thu của file Excel.</summary>
/// <param name="Moc">Nhãn dưới cột: "15h", "05/11", "11/2026".</param>
/// <param name="MocDayDu">Nhãn đầy đủ khi rê chuột và cho trình đọc màn hình.</param>
/// <param name="BatDau">Thời điểm bắt đầu của cột.</param>
/// <param name="MocPhu">Dòng thứ hai của nhãn: ngày, ở cột 0 giờ khi biểu đồ qua nửa đêm.</param>
public sealed record DongBaoCao(string Moc, string MocDayDu, int SoDon, decimal DoanhThu, DateTime BatDau, string? MocPhu = null);

/// <summary>Dữ liệu của một file Excel xuất từ trang Tổng quan.</summary>
public sealed record BaoCaoXuat(
    DateTime TuLuc,
    DateTime DenLuc,
    DateTime XuatLuc,
    BaoCaoDoanhThu TongQuan,
    DonViMoc DonVi,
    IReadOnlyList<DongBaoCao> TheoMoc,
    IReadOnlyList<MonBanChay> Mon);
