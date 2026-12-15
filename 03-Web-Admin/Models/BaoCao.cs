namespace CoffeeShop.Admin.Models;

// ==========================================================
// Báo cáo — api/v1/bao-cao/* (chỉ QuanLy). Chủ quán Q7, P16–P18: tiền đã thu tính theo giờ thu (kể cả đơn sau đó
// hoàn tiền), tiền hoàn trừ vào ngày hoàn → số của ngày đã qua không đổi về sau.
// ==========================================================

public class BaoCaoDoanhThu
{
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public int TongSoDon { get; set; }
    public int SoDonDaThanhToan { get; set; }
    public int SoDonChoThanhToan { get; set; }
    public int SoDonHuy { get; set; }
    /// <summary>Số đơn hoàn tiền theo giờ hoàn (SoDonChoThanhToan, SoDonHuy đếm theo giờ tạo đơn — P18).</summary>
    public int SoDonHoanTien { get; set; }

    /// <summary>Doanh thu thuần = <see cref="TienDaThu"/> − <see cref="TienHoan"/>.</summary>
    public decimal DoanhThu { get; set; }

    /// <summary>Tổng tiền các đơn hoàn tiền có giờ hoàn trong khoảng.</summary>
    public decimal TienHoan { get; set; }

    /// <summary>Tiền đã thu theo giờ thu (= tổng <see cref="TheoPhuongThuc"/> = tổng <see cref="TheoNgay"/>).</summary>
    public decimal TienDaThu => DoanhThu + TienHoan;

    public decimal GiaTriDonTrungBinh { get; set; }

    /// <summary>Tiền đã thu theo phương thức: "CASH" / "QR_TRANSFER" → tiền.</summary>
    public Dictionary<string, decimal> TheoPhuongThuc { get; set; } = [];

    public List<DoanhThuNgay> TheoNgay { get; set; } = [];

    // Tiền kho trong khoảng (quy trình kho 3.8, 10/12/2026) — null: có dòng lịch sử kho chưa có giá ("Chưa đủ giá").

    /// <summary>Tiền nguyên liệu đã dùng = tiêu hao theo đơn − hoàn kho.</summary>
    public decimal? TienNguyenLieu { get; set; }

    /// <summary>Tiền hàng xuất hủy.</summary>
    public decimal? TienXuatHuy { get; set; }

    /// <summary>Lãi gộp = <see cref="DoanhThu"/> − <see cref="TienNguyenLieu"/> − <see cref="TienXuatHuy"/>.</summary>
    public decimal? LaiGop { get; set; }

    /// <summary>Tiền đã chi nhập hàng (tổng giá nhập các phiếu nhập) — không dùng để tính lãi.</summary>
    public decimal? TienNhapHang { get; set; }

    /// <summary>Chữ thay cho số tiền kho khi thiếu giá.</summary>
    public const string ChuaDuGia = "Chưa đủ giá";
}

public class DoanhThuNgay
{
    public DateOnly Ngay { get; set; }
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

public class MonBanChay
{
    public int MaTenMon { get; set; }
    public string TenMon { get; set; } = "";
    public int SoLuong { get; set; }

    /// <summary>Tiền món (không gồm topping).</summary>
    public decimal DoanhThu { get; set; }

    /// <summary>Tiền topping gọi kèm món này.</summary>
    public decimal DoanhThuTopping { get; set; }

    /// <summary>DoanhThu + DoanhThuTopping — doanh thu hiển thị của món.</summary>
    public decimal TongDoanhThu { get; set; }
}

public class GioCaoDiem
{
    public int Gio { get; set; }
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

/// <summary>
/// Một mốc trên biểu đồ / một dòng bảng báo cáo của trang Tổng quan (một giờ, một ngày hoặc một tháng).
/// Moc: nhãn ngắn dưới cột ("15h", "05/11", "11/2026"); MocDayDu: nhãn đầy đủ cho thẻ số liệu (tooltip) và trình đọc màn hình.
/// BatDau: thời điểm bắt đầu của mốc (đầu giờ / 00:00 của ngày / ngày 1 của tháng) — file Excel ghi thành ô ngày thật.
/// MocPhu: dòng phụ dưới nhãn (ngày, ở cột 00:00 khi biểu đồ theo giờ qua nửa đêm) — vẽ thành dòng thứ hai của nhãn trục (RadzenTicks Template trên trang Tổng quan).
/// </summary>
public sealed record DongBaoCao(string Moc, string MocDayDu, int SoDon, decimal DoanhThu, DateTime BatDau, string? MocPhu = null);

/// <summary>Đơn vị thời gian của bảng doanh thu theo mốc (biểu đồ và file Excel).</summary>
public enum DonViMoc { Gio, Ngay, Thang }

/// <summary>
/// Dữ liệu một lần xuất file Excel của trang Tổng quan.
/// TuLuc / DenLuc: kỳ báo cáo chính xác (DenLuc không vượt quá lúc xuất); DonVi + TheoMoc: đủ mọi mốc như biểu đồ
/// (kể cả mốc 0 đ); Mon: top món bán chạy của kỳ.
/// </summary>
public sealed record BaoCaoXuat(
    DateTime TuLuc,
    DateTime DenLuc,
    DateTime XuatLuc,
    BaoCaoDoanhThu TongQuan,
    DonViMoc DonVi,
    IReadOnlyList<DongBaoCao> TheoMoc,
    IReadOnlyList<MonBanChay> Mon);

/// <summary>
/// Khoảng thời gian gửi lên api/v1/bao-cao/*: mốc chính xác tới từng giây.
/// From = null → không giới hạn đầu; To = null → đến hiện tại.
/// </summary>
public class DashboardFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
