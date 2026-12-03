using System.Text.Json.Serialization;

namespace CoffeeShop.Admin.Models;

// ==========================================================
// Thực đơn — api/v1/danh-muc, kich-thuoc, mon, topping, chi-tiet-mon/{id}/cong-thuc
// ==========================================================

public class DanhMuc
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";

    /// <summary>Số món đang bán thuộc danh mục.</summary>
    public int SoMon { get; set; }
}

public class DanhMucRequest
{
    public string TenDanhMuc { get; set; } = "";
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

    /// <summary>Các size đang bán chưa có công thức (món ngừng bán thì không nhắc).</summary>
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
