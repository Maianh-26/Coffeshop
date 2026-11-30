using System.ComponentModel.DataAnnotations;

namespace CoffeeShop.Admin.Models;

// ==========================================================
// Khuyến mãi — api/v1/khuyen-mai (giảm % cho các món đã chọn, theo khoảng ngày, áp cả ngày)
// ==========================================================

public class KhuyenMai
{
    public int MaKhuyenMai { get; set; }
    public string Code { get; set; } = "";
    public decimal PhanTramGiam { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }

    /// <summary>Hôm nay nằm trong khoảng ngày (backend tính theo giờ Việt Nam).</summary>
    public bool DangApDung { get; set; }

    public int SoMonApDung { get; set; }

    /// <summary>Mã các món đã chọn vào khuyến mãi (kể cả món đã ngừng bán).</summary>
    public List<int> MaTenMons { get; set; } = [];
}

/// <summary>
/// Trạng thái hiển thị của khuyến mãi (một chỗ duy nhất cho chữ và màu), tính theo khoảng ngày:
/// Chưa bắt đầu → Đang áp dụng (trong khoảng ngày) → Đã kết thúc.
/// </summary>
public static class TrangThaiKhuyenMai
{
    public const string DangApDung = "Đang áp dụng";
    public const string ChuaBatDau = "Chưa bắt đầu";
    public const string DaKetThuc = "Đã kết thúc";

    public static readonly string[] Options = [DangApDung, ChuaBatDau, DaKetThuc];

    // "Đang áp dụng" lấy đúng dangApDung của backend (giờ máy chủ — cùng chỗ tính giá đơn), web không tự tính lại.
    // Không áp dụng thì chỉ còn chưa bắt đầu / đã kết thúc: so với điểm giữa khoảng ngày để máy khách lệch giờ
    // vài phút quanh mốc bắt đầu / kết thúc vẫn ra đúng.
    public static string Of(KhuyenMai p, DateTime now) =>
        p.DangApDung ? DangApDung
        : now < p.NgayBatDau + (p.NgayKetThuc - p.NgayBatDau) / 2 ? ChuaBatDau
        : DaKetThuc;

    public static string Color(string status) => status switch
    {
        DangApDung => "green",
        DaKetThuc => "gray",
        _ => "yellow"
    };
}

/// <summary>
/// POST / PUT api/v1/khuyen-mai. MaTenMons = null → giữ nguyên danh sách món áp dụng.
/// </summary>
public class KhuyenMaiRequest
{
    public string Code { get; set; } = "";
    public decimal? PhanTramGiam { get; set; }
    public DateTime? NgayBatDau { get; set; }
    public DateTime? NgayKetThuc { get; set; }
    public List<int>? MaTenMons { get; set; }
}

/// <summary>
/// Form thêm/sửa khuyến mãi (kiểm tra giống ràng buộc của backend).
/// </summary>
public class KhuyenMaiForm : IValidatableObject
{
    public int MaKhuyenMai { get; set; }

    [Required(ErrorMessage = "Nhập mã khuyến mãi.")]
    [RegularExpression("^[A-Za-z0-9_-]{3,20}$",
        ErrorMessage = "Mã 3–20 ký tự, chỉ gồm chữ không dấu, số, gạch ngang, gạch dưới.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Nhập phần trăm giảm.")]
    [Range(0.01, 100, ErrorMessage = "Giảm giá từ 0,01 đến 100%.")]
    public decimal? PhanTramGiam { get; set; }

    [Required(ErrorMessage = "Chọn ngày bắt đầu.")]
    public DateTime? NgayBatDau { get; set; }

    [Required(ErrorMessage = "Chọn ngày kết thúc.")]
    public DateTime? NgayKetThuc { get; set; }

    public HashSet<int> MaTenMons { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Gửi lên backend: bắt đầu 00:00 ngày đầu, kết thúc 23:59:59 ngày cuối → cùng một ngày vẫn hợp lệ
        if (NgayBatDau.HasValue && NgayKetThuc.HasValue && NgayKetThuc.Value.Date < NgayBatDau.Value.Date)
        {
            yield return new ValidationResult(
                "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.", [nameof(NgayKetThuc)]);
        }
    }
}
