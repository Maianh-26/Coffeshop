using System.Globalization;
using System.Text.Json.Serialization;

namespace CoffeeShop.Admin.Models;

// Đơn hàng — api/v1/don-hang. Hai trạng thái độc lập:
//   thanh toán: PENDING → PAID, hoặc CANCELLED
//   phục vụ:    WAITING → PREPARING → SERVED

public class DonHang
{
    public int MaDonHang { get; set; }

    /// <summary>null = khách tự đặt trên Tablet.</summary>
    public int? MaNguoiDung { get; set; }

    public decimal TongTien { get; set; }

    /// <summary>"CASH" | "QR_TRANSFER". Đơn chưa thu: lựa chọn của khách lúc đặt, null = chưa chọn.</summary>
    public string? PhuongThucThanhToan { get; set; }

    public string TrangThaiThanhToan { get; set; } = TrangThaiDon.Pending;
    public DateTime ThoiGianTao { get; set; }
    public string? LyDoHuy { get; set; }
    public bool DaHoanTien { get; set; }
    public DateTime? GioHoanTien { get; set; }

    /// <summary>Giờ thu tiền, null khi chưa thu.</summary>
    public DateTime? ThoiGianThanhToan { get; set; }

    public List<ChiTietDon>? ChiTiet { get; set; }

    /// <summary>Số trên bảng gỗ đưa cho khách, null = chưa nhập.</summary>
    public int? SoNhanMon { get; set; }

    public string? TrangThaiPhucVu { get; set; }

    public int SoPhan => ChiTiet?.Sum(c => c.SoLuong) ?? 0;

    public bool DaHuy => TrangThaiThanhToan == TrangThaiDon.Cancelled;

    public string PhucVu => TrangThaiPhucVu ?? TrangThaiPhucVus.Waiting;

    /// <summary>Chưa phục vụ xong và chưa hủy → số nhận món đang bị giữ.</summary>
    public bool DangPhucVu => !DaHuy && PhucVu != TrangThaiPhucVus.Served;

    /// <summary>Chỉ sửa được món khi đơn chưa thu tiền và chưa bắt đầu pha.</summary>
    public bool CoTheSua => TrangThaiThanhToan == TrangThaiDon.Pending && PhucVu == TrangThaiPhucVus.Waiting;
}

public class ChiTietDon
{
    /// <summary>Mã dòng món, đổi sau mỗi lần sửa đơn.</summary>
    public int MaChiTietDon { get; set; }

    public int MaChiTietMon { get; set; }

    /// <summary>Tên món + size lưu lúc đặt, ví dụ "Trà sữa - Size L".</summary>
    public string TenMonLuu { get; set; } = "";

    /// <summary>Đơn giá đã trừ khuyến mãi, chưa gồm topping.</summary>
    public decimal DonGiaBan { get; set; }

    public int SoLuong { get; set; }
    public string? GhiChu { get; set; }
    public List<ToppingDaChon> Toppings { get; set; } = [];
}

public class ToppingDaChon
{
    public int MaTopping { get; set; }
    public string TenToppingLuu { get; set; } = "";
    public decimal DonGiaTopping { get; set; }
}

/// <summary>Bộ lọc của GET api/v1/don-hang; để trống = không lọc theo mục đó.</summary>
public sealed record LocDonHang
{
    // Cột sắp xếp; thêm "-" ở đầu là giảm dần
    public const string TheoMa = "maDonHang";
    public const string TheoTongTien = "tongTien";

    public string? TrangThai { get; init; }
    public string? TrangThaiPhucVu { get; init; }

    /// <summary>Mốc bắt đầu, chính xác tới giờ phút.</summary>
    public DateTime? TuNgay { get; init; }

    /// <summary>Ngày kết thúc, tính trọn ngày.</summary>
    public DateTime? DenNgay { get; init; }

    /// <summary>Để trống = mới nhất trước.</summary>
    public string? SapXep { get; init; }

    /// <summary>Chữ số: mã đơn bắt đầu bằng, hoặc số nhận món đúng bằng chuỗi này.</summary>
    public string? TimKiem { get; init; }
}

/// <summary>POST api/v1/don-hang (tạo đơn), PUT api/v1/don-hang/{id} (sửa đơn).</summary>
public class DatMonRequest
{
    public string? PhuongThucThanhToan { get; set; }
    public List<DongDatMonRequest> ChiTiet { get; set; } = [];

    /// <summary>Sửa đơn: mã các dòng món lúc mở hộp. Máy khác vừa sửa đơn thì backend trả 409, không ghi đè.
    /// Tạo đơn: null và không được gửi, vì backend từ chối trường lạ (400).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? ChiTietDaXem { get; set; }
}

public class DongDatMonRequest
{
    public int? MaChiTietMon { get; set; }
    public int? SoLuong { get; set; }
    public string? GhiChu { get; set; }

    /// <summary>Mã các topping gọi thêm, mỗi loại một phần.</summary>
    public List<int>? Toppings { get; set; }
}

/// <summary>PUT api/v1/don-hang/{id}/so-nhan-mon — null = bỏ số.</summary>
public class SoNhanMonRequest
{
    public int? SoNhanMon { get; set; }
}

/// <summary>PUT api/v1/don-hang/{id}/trang-thai-phuc-vu</summary>
public class TrangThaiPhucVuRequest
{
    public string TrangThaiPhucVu { get; set; } = "";
}

/// <summary>POST api/v1/don-hang/{id}/thanh-toan</summary>
public class ThanhToanRequest
{
    public string PhuongThucThanhToan { get; set; } = PhuongThucThanhToans.Cash;
}

public class ThanhToanResponse
{
    public DonHang DonHang { get; set; } = new();
}

/// <summary>POST api/v1/don-hang/{id}/huy</summary>
public class HuyDonRequest
{
    public string LyDoHuy { get; set; } = "";
}

/// <summary>Một nguyên liệu thiếu trong lỗi 422 HET_NGUYEN_LIEU.</summary>
public class ThieuNguyenLieu
{
    public string TenNguyenLieu { get; set; } = "";
    public decimal CanDung { get; set; }
    public decimal ConTon { get; set; }
    public string DonViTinh { get; set; } = "";
}

/// <summary>Trạng thái thanh toán của đơn.</summary>
public static class TrangThaiDon
{
    public const string Pending = "PENDING";
    public const string Paid = "PAID";
    public const string Cancelled = "CANCELLED";

    public static string Label(string? status) => status switch
    {
        Pending => "Chưa thu",
        Paid => "Đã thu",
        Cancelled => "Đã hủy",
        _ => status ?? ""
    };
}

/// <summary>Hình thức thanh toán, chữ và màu cho phần tiền của một đơn.</summary>
public static class PhuongThucThanhToans
{
    public const string Cash = "CASH";
    public const string QrTransfer = "QR_TRANSFER";

    public static string Label(string? method) => method switch
    {
        Cash => "Tiền mặt",
        QrTransfer => "Chuyển khoản",
        _ => method ?? ""
    };

    /// <summary>Nhãn trên bảng: Chưa thu / Đã thu / Đã hoàn tiền / Không thu.</summary>
    public static string ShortLabel(DonHang d) =>
        !d.DaHuy ? TrangThaiDon.Label(d.TrangThaiThanhToan)
        : d.DaHoanTien ? "Đã hoàn tiền"
        : "Không thu";

    /// <summary>Màu của nhãn trên (Components/StatusBadge).</summary>
    public static string Tone(DonHang d) => d.TrangThaiThanhToan switch
    {
        TrangThaiDon.Paid => "paid",
        TrangThaiDon.Cancelled => d.DaHoanTien ? "refund" : "void",
        _ => "due"
    };

    /// <summary>Tiền đã thu (kể cả thu rồi hoàn) → hình thức là thật, không còn là lựa chọn lúc đặt.</summary>
    public static bool DaChot(DonHang d) =>
        d.TrangThaiThanhToan == TrangThaiDon.Paid || (d.DaHuy && d.DaHoanTien);

    /// <summary>Ví dụ "Đã thu tiền mặt", "Chưa thu", "Đã hoàn tiền (chuyển khoản)".</summary>
    public static string Summary(DonHang d)
    {
        if (d.TrangThaiThanhToan == TrangThaiDon.Paid)
            return d.PhuongThucThanhToan == QrTransfer ? "Đã nhận chuyển khoản" : "Đã thu tiền mặt";

        return DaChot(d) ? $"{ShortLabel(d)} ({Label(d.PhuongThucThanhToan).ToLowerInvariant()})" : ShortLabel(d);
    }
}

/// <summary>Trạng thái phục vụ của đơn: chữ và màu. Đơn đã hủy lấy theo trạng thái thanh toán.</summary>
public static class TrangThaiPhucVus
{
    public const string Waiting = "WAITING";
    public const string Preparing = "PREPARING";
    public const string Served = "SERVED";

    /// <summary>Lựa chọn "Đã hủy" của ô lọc (gửi lên bằng trangThai=CANCELLED).</summary>
    public const string CancelledFilter = "CANCELLED";

    public static string Label(string? status) => status switch
    {
        Waiting => "Chờ phục vụ",
        Preparing => "Đang chuẩn bị",
        Served => "Đã phục vụ",
        CancelledFilter => "Đã hủy",
        _ => status ?? ""
    };

    public static string Label(DonHang d) => Label(d.DaHuy ? CancelledFilter : d.PhucVu);

    public static string Tone(DonHang d) => d.DaHuy ? "cancelled" : d.PhucVu switch
    {
        Waiting => "waiting",
        Preparing => "preparing",
        Served => "served",
        _ => "void"
    };
}

/// <summary>Bảng gỗ số nhận món của quán.</summary>
public static class SoNhanMons
{
    public const int Min = 1;
    public const int Max = 50;

    /// <summary>Đọc chữ trong ô nhập, null khi trống hoặc không phải số nguyên.</summary>
    public static int? Doc(string chu) =>
        int.TryParse(chu, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out int so) ? so : null;

    /// <summary>Câu lỗi của chữ trong ô nhập, null = hợp lệ (bỏ trống cũng hợp lệ).</summary>
    public static string? KiemTra(string chu) =>
        chu == "" || Doc(chu) is >= Min and <= Max ? null : $"Số nhận món phải là số nguyên từ {Min} đến {Max}.";
}
