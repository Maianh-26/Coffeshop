using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoffeeShop.Admin.Models;

// ==========================================================
// Thực đơn — api/v1/danh-muc, kich-thuoc, mon, topping, chi-tiet-mon/{id}/cong-thuc
// ==========================================================

public class DanhMuc
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";

    /// <summary>Cách bán các món của danh mục — một trong <see cref="KieuMons"/>.</summary>
    public string KieuMon { get; set; } = KieuMons.TheoSize;

    /// <summary>Số món đang bán thuộc danh mục.</summary>
    public int SoMon { get; set; }

    /// <summary>Mức đá khách chọn trên tablet (vd 50%, 100%); rỗng = tablet ẩn "Lượng đá".</summary>
    public List<string> MucDa { get; set; } = [];

    /// <summary>Mức đường khách chọn trên tablet; rỗng = tablet ẩn "Lượng đường".</summary>
    public List<string> MucDuong { get; set; } = [];
}

public class DanhMucRequest
{
    public string TenDanhMuc { get; set; } = "";
    public string KieuMon { get; set; } = "";
    public List<string> MucDa { get; set; } = [];
    public List<string> MucDuong { get; set; } = [];
}

/// <summary>Ô nhập mức đá / đường: "50%, 100%" ↔ ["50%", "100%"] (bỏ trống, bỏ trùng).</summary>
public static class MucTuyChons
{
    public const int ToiDa = 10;
    public const int DoDaiToiDa = 20;

    public static List<string> Tach(string? text) =>
        (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static string Gop(IEnumerable<string>? muc) => string.Join(", ", muc ?? []);

    /// <summary>Lỗi của ô nhập (null = hợp lệ).</summary>
    public static string? Loi(string? text, string ten)
    {
        var muc = Tach(text);
        if (muc.Count > ToiDa) return $"Tối đa {ToiDa} mức {ten}.";
        if (muc.Any(m => m.Length > DoDaiToiDa)) return $"Mỗi mức {ten} tối đa {DoDaiToiDa} ký tự.";
        return null;
    }
}

/// <summary>
/// Kiểu món theo danh mục (DanhMuc.KieuMon, chủ quán chốt 03/12/2026). Món một giá vẫn có đúng một dòng giá
/// (size M ở máy chủ) nhưng web không hiện size cho các món này.
/// </summary>
public static class KieuMons
{
    /// <summary>Trà sữa: Size M bắt buộc + Size L tùy món, công thức theo size, được chọn topping.</summary>
    public const string TheoSize = "THEO_SIZE";
    /// <summary>Cà phê, trà: một giá, một công thức cố định, không size, không topping.</summary>
    public const string CongThucCoDinh = "CONG_THUC_CO_DINH";
    /// <summary>Bánh nhập sẵn: một giá, không công thức (máy chủ tự tạo hàng kho cùng tên — quy trình 08/12/2026), không size, không topping.</summary>
    public const string BanSan = "BAN_SAN";

    public static readonly string[] All = [TheoSize, CongThucCoDinh, BanSan];

    public static string Label(string? kieuMon) => kieuMon switch
    {
        TheoSize => "Pha chế theo size",
        CongThucCoDinh => "Pha chế một công thức",
        BanSan => "Bán sẵn",
        _ => kieuMon ?? ""
    };

    /// <summary>Món một giá (không chọn size).</summary>
    public static bool MotGia(string? kieuMon) => kieuMon != TheoSize;

    /// <summary>Chỉ món theo size (trà sữa) được thêm topping — backend trả 422 TOPPING_KHONG_AP_DUNG.</summary>
    public static bool ChoTopping(string? kieuMon) => kieuMon == TheoSize;

    /// <summary>Món pha chế có công thức. Món bán sẵn (bánh) không có công thức: máy chủ tự tạo hàng kho cùng tên và gắn vào món.</summary>
    public static bool CoCongThuc(string? kieuMon) => kieuMon != BanSan;
}

/// <summary>Kích thước ly (Size M / Size L). Mã là khóa chính dạng chuỗi.</summary>
public class KichThuoc
{
    /// <summary>Size cố định của quán (chủ quán chốt 03/12/2026): mọi món phải có giá size M, size L thêm nếu món có — backend cũng chặn.</summary>
    public const string MacDinh = "M";

    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
}

/// <summary>Món (MonDto) kèm giá theo từng size.</summary>
public class Mon
{
    public int MaTenMon { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";

    /// <summary>Kiểu món của danh mục (<see cref="KieuMons"/>): món một giá chỉ có 1 dòng giá, chỉ món theo size được thêm topping.</summary>
    public string KieuMon { get; set; } = KieuMons.TheoSize;

    public string TenMon { get; set; } = "";
    public string? HinhAnh { get; set; }

    /// <summary>Nhân viên báo tạm hết trong ngày = false.</summary>
    public bool ConHang { get; set; } = true;

    /// <summary>Ngừng kinh doanh (vẫn hiện trong bảng, Sửa để bán lại).</summary>
    public bool NgungBan { get; set; }

    /// <summary>Backend tự tính: đang bán + còn hàng + có ít nhất 1 size đủ nguyên liệu.</summary>
    public bool CoTheBan { get; set; }

    public KhuyenMaiNgan? KhuyenMai { get; set; }
    public List<GiaTheoSize> KichThuoc { get; set; } = [];

    /// <summary>Giá thấp nhất trong các size đang bán (0 khi chưa có) — chỉ để sắp xếp cột giá; không gửi lên máy chủ.</summary>
    [JsonIgnore]
    public decimal GiaThapNhat => KichThuoc.Where(s => s.DangApDung).Select(s => s.GiaBan).DefaultIfEmpty(0).Min();
}

public class GiaTheoSize
{
    /// <summary>Mã "món theo size" — dùng khi đặt món và khi lưu công thức.</summary>
    public int MaChiTietMon { get; set; }
    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
    public decimal GiaBan { get; set; }
    public decimal GiaSauGiam { get; set; }
    public bool DangApDung { get; set; } = true;
    public bool DuNguyenLieu { get; set; } = true;

    /// <summary>Size đã có công thức (≥ 1 dòng). false = món cũ chưa nhập, bán ra không trừ kho.</summary>
    public bool CoCongThuc { get; set; } = true;
}

public class KhuyenMaiNgan
{
    public int MaKhuyenMai { get; set; }
    public string Code { get; set; } = "";
    public decimal PhanTramGiam { get; set; }
    public bool DangApDung { get; set; }
}

/// <summary>Giá + công thức của một size (backend bắt buộc công thức ≥ 1 dòng).</summary>
public class GiaSizeRequest
{
    public string MaKichThuoc { get; set; } = "";
    public decimal? GiaBan { get; set; }
    public bool DangApDung { get; set; } = true;
    public List<CongThucDongRequest> CongThuc { get; set; } = [];
}

/// <summary>Kết quả POST api/v1/mon/anh: đường dẫn ảnh vừa lưu trên máy chủ API.</summary>
public class AnhMonResponse
{
    public string HinhAnh { get; set; } = "";
}

/// <summary>POST api/v1/mon</summary>
public class MonTaoRequest
{
    public int? MaDanhMuc { get; set; }
    public string TenMon { get; set; } = "";
    public string? HinhAnh { get; set; }
    public List<GiaSizeRequest> KichThuoc { get; set; } = [];
}

/// <summary>
/// PATCH api/v1/mon/{id}: trường null = giữ nguyên (món được chọn vào khuyến mãi ở trang Khuyến mãi).
/// Gửi KichThuoc → lưu giá + công thức từng size cùng các trường khác trong một lần (size không gửi bị tắt).
/// </summary>
public class MonCapNhatRequest
{
    public int? MaDanhMuc { get; set; }
    public string? TenMon { get; set; }
    public string? HinhAnh { get; set; }
    public bool? NgungBan { get; set; }
    public bool? ConHang { get; set; }
    public List<GiaSizeRequest>? KichThuoc { get; set; }
}

public class Topping
{
    public int MaTopping { get; set; }
    public string TenTopping { get; set; } = "";
    public decimal GiaThem { get; set; }
    public bool ConHang { get; set; } = true;
    public bool NgungBan { get; set; }
    public bool DuNguyenLieu { get; set; } = true;

    /// <summary>Đã có định lượng nguyên liệu (không bắt buộc với topping).</summary>
    public bool CoCongThuc { get; set; } = true;
}

public class ToppingRequest
{
    public string TenTopping { get; set; } = "";
    public decimal? GiaThem { get; set; }
    public bool ConHang { get; set; } = true;
    public bool NgungBan { get; set; }

    /// <summary>Định lượng: đúng 1 dòng (nguyên liệu pha chế + lượng cho 1 phần); null = giữ nguyên.</summary>
    public List<CongThucDongRequest>? CongThuc { get; set; }
}

/// <summary>Một dòng định mức nguyên liệu (của món-size hoặc topping).</summary>
public class CongThucDong
{
    public int MaCongThuc { get; set; }
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal LuongSuDung { get; set; }
}

public class CongThucDongRequest
{
    public int? MaNguyenLieu { get; set; }
    public decimal? LuongSuDung { get; set; }
}

/// <summary>Một dòng nguyên liệu đang nhập trong form (MaNguyenLieu = 0: chưa chọn).</summary>
public class RecipeRow
{
    public int MaNguyenLieu { get; set; }
    public decimal? LuongSuDung { get; set; }
}

/// <summary>
/// Trạng thái hiển thị của món / topping (tính từ các cờ của backend). "Tạm hết" gồm cả báo tay lẫn kho không đủ để làm
/// (quy trình 08/12/2026 — bỏ nhãn "Hết nguyên liệu").
/// </summary>
public static class TrangThaiMon
{
    public const string DangBan = "Đang bán";
    public const string TamHet = "Tạm hết";
    public const string NgungBan = "Ngừng bán";

    /// <summary>Lựa chọn của ô lọc trạng thái (sau "Tất cả trạng thái") và của ô Trạng thái trong form Sửa.</summary>
    public static readonly string[] Options = [DangBan, TamHet, NgungBan];

    public static string Of(Mon m) =>
        m.NgungBan ? NgungBan
        : !m.ConHang || !m.CoTheBan ? TamHet
        : DangBan;

    public static string Of(Topping t) =>
        t.NgungBan ? NgungBan
        : !t.ConHang || !t.DuNguyenLieu ? TamHet
        : DangBan;

    public static string Color(string status) => status switch
    {
        DangBan => "green",
        TamHet => "yellow",
        _ => "red"
    };
}

/// <summary>Form thêm / sửa món.</summary>
public class ProductForm
{
    public int MaTenMon { get; set; }

    [Required(ErrorMessage = "Nhập tên món.")]
    [StringLength(150, ErrorMessage = "Tên món tối đa 150 ký tự.")]
    public string TenMon { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục.")]
    public int MaDanhMuc { get; set; }

    /// <summary>Đường dẫn ảnh: chỉ đặt bằng ô chọn file (máy chủ trả "/images/mon/…") hoặc giữ ảnh cũ của món.</summary>
    public string? HinhAnh { get; set; }

    /// <summary>Chỉ chọn khi sửa: Đang bán / Tạm hết / Ngừng bán. Món mới luôn Đang bán.</summary>
    public string TrangThai { get; set; } = TrangThaiMon.DangBan;

    public List<SizePrice> Prices { get; set; } = [];
}

/// <summary>Giá + công thức của một size trong form món.</summary>
public class SizePrice
{
    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
    public bool Ban { get; set; }
    public decimal? GiaBan { get; set; }

    /// <summary>Size M: luôn bán, không bỏ tick được.</summary>
    public bool BatBuoc => MaKichThuoc == KichThuoc.MacDinh;

    /// <summary>Công thức của size (bắt buộc ≥ 1 dòng khi size được bán).</summary>
    public List<RecipeRow> Recipe { get; set; } = [];
}

/// <summary>Form thêm / sửa danh mục.</summary>
public class DanhMucForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nhập tên danh mục.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string Ten { get; set; } = "";

    /// <summary>Kiểu món của danh mục (KieuMons) — danh mục mới phải tự chọn.</summary>
    [Required(ErrorMessage = "Chọn kiểu món.")]
    public string KieuMon { get; set; } = "";

    /// <summary>Mức đá cho khách chọn trên tablet, cách nhau dấu phẩy; trống = không cho chọn đá.</summary>
    public string MucDa { get; set; } = "";

    /// <summary>Mức đường cho khách chọn trên tablet, cách nhau dấu phẩy; trống = không cho chọn đường.</summary>
    public string MucDuong { get; set; } = "";
}

/// <summary>Form thêm / sửa topping.</summary>
public class ToppingForm : IKiemTraTruong
{
    public int MaTopping { get; set; }

    [Required(ErrorMessage = "Nhập tên topping.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string TenTopping { get; set; } = "";

    [Required(ErrorMessage = "Nhập giá thêm.")]
    [KiemTraTruong]
    public decimal? GiaThem { get; set; }

    /// <summary>Chỉ chọn khi sửa: Đang bán / Tạm hết / Ngừng bán. Topping mới luôn Đang bán.</summary>
    public string TrangThai { get; set; } = TrangThaiMon.DangBan;

    /// <summary>Định lượng: đúng 1 dòng nguyên liệu pha chế + lượng cho 1 phần.</summary>
    public List<RecipeRow> Recipe { get; set; } = [];

    // Âm và quá lớn báo câu riêng (một [Range] chỉ có một câu: quá lớn cũng báo "không được âm" — TP-07); giới hạn = backend
    public string? Loi(string truong) => truong switch
    {
        nameof(GiaThem) when GiaThem < 0 => "Giá thêm không được âm.",
        nameof(GiaThem) when GiaThem > 1_000_000_000 => "Giá thêm tối đa 1.000.000.000 đ.",
        _ => null,
    };
}
