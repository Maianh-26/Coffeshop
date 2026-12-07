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
}

public class DanhMucRequest
{
    public string TenDanhMuc { get; set; } = "";
    public string KieuMon { get; set; } = "";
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
    /// <summary>Bánh nhập sẵn: một giá, gắn 1 nguyên liệu kho định lượng 1 (1 món = 1 cái — chủ quán 07/12/2026), không size, không topping.</summary>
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

    /// <summary>Món pha chế có công thức nhiều nguyên liệu (bán sẵn thì chỉ gắn 1 nguyên liệu kho — <see cref="GanMotNguyenLieu"/>).</summary>
    public static bool CoCongThuc(string? kieuMon) => kieuMon != BanSan;

    /// <summary>Món bán sẵn: gắn đúng 1 nguyên liệu kho, định lượng <see cref="DinhLuongBanSan"/> — backend chặn nếu khác.</summary>
    public static bool GanMotNguyenLieu(string? kieuMon) => kieuMon == BanSan;

    public const decimal DinhLuongBanSan = 1;

    /// <summary>Đơn vị đếm được — ô "Nguyên liệu kho" của bánh chỉ liệt kê nguyên liệu tính theo các đơn vị này (chủ quán 07/12/2026).</summary>
    private static readonly HashSet<string> DonViDem = new(["cái", "chiếc", "miếng", "phần", "hộp", "gói"], StringComparer.OrdinalIgnoreCase);

    public static bool LaDonViDem(string? donViTinh) => donViTinh is not null && DonViDem.Contains(donViTinh.Trim().Normalize());
}

/// <summary>Kích thước ly (Size M / Size L). Mã là khóa chính dạng chuỗi.</summary>
public class KichThuoc
{
    /// <summary>Size cố định của quán (chủ quán chốt 03/12/2026): mọi món phải có giá size M, size L thêm nếu món có — backend cũng chặn.</summary>
    public const string MacDinh = "M";

    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
}

public class KichThuocRequest
{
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

    /// <summary>Xóa mềm / ngừng kinh doanh.</summary>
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
/// Trạng thái hiển thị của món / topping (tính từ các cờ của backend).
/// </summary>
public static class TrangThaiMon
{
    public const string DangBan = "Đang bán";
    public const string TamHet = "Tạm hết";
    public const string HetNguyenLieu = "Hết nguyên liệu";
    public const string NgungBan = "Ngừng bán";

    /// <summary>Nhãn phụ (cạnh trạng thái): món còn size đang bán chưa có công thức / topping chưa có định lượng.</summary>
    public const string ChuaCoCongThuc = "Chưa có công thức";
    public const string ChuaCoDinhLuong = "Chưa có định lượng";

    /// <summary>Các size đang bán chưa có công thức / chưa gắn kho (chưa bán được — chủ quán 07/12/2026); món ngừng bán thì không nhắc.</summary>
    public static List<GiaTheoSize> SizesWithoutRecipe(Mon m) =>
        m.NgungBan ? [] : m.KichThuoc.Where(s => s.DangApDung && !s.CoCongThuc).ToList();

    /// <summary>Topping đang dùng nhưng chưa có định lượng.</summary>
    public static bool MissingRecipe(Topping t) => !t.NgungBan && !t.CoCongThuc;

    /// <summary>Lựa chọn của ô lọc trạng thái (sau "Tất cả trạng thái").</summary>
    public static readonly string[] Options = [DangBan, TamHet, HetNguyenLieu, NgungBan];

    /// <summary>Trạng thái chọn được trong form Sửa ("Hết nguyên liệu" do hệ thống tự tính theo kho).</summary>
    public static readonly string[] Editable = [DangBan, TamHet, NgungBan];

    public static string Of(Mon m) =>
        m.NgungBan ? NgungBan
        : !m.ConHang ? TamHet
        : !m.CoTheBan ? HetNguyenLieu
        : DangBan;

    public static string Of(Topping t) =>
        t.NgungBan ? NgungBan
        : !t.ConHang ? TamHet
        : !t.DuNguyenLieu ? HetNguyenLieu
        : DangBan;

    public static string Color(string status) => status switch
    {
        DangBan => "green",
        TamHet or HetNguyenLieu => "yellow",
        _ => "red"
    };
}
