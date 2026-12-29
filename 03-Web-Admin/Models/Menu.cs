using System.ComponentModel.DataAnnotations;

namespace CoffeeShop.Admin.Models;

// Thực đơn — api/v1/danh-muc, kich-thuoc, mon, topping, chi-tiet-mon/{id}/cong-thuc

public class DanhMuc
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";

    /// <summary>Cách bán các món của danh mục, một trong <see cref="KieuMons"/>.</summary>
    public string KieuMon { get; set; } = KieuMons.TheoSize;

    public int SoMon { get; set; }
}

public class DanhMucRequest
{
    public string TenDanhMuc { get; set; } = "";
    public string KieuMon { get; set; } = "";
}

/// <summary>Kiểu món, đặt theo danh mục. Món một giá vẫn có một dòng giá (size M) nhưng web không hiện size.</summary>
public static class KieuMons
{
    /// <summary>Trà sữa: size M bắt buộc, size L tùy món, công thức theo size, được chọn topping.</summary>
    public const string TheoSize = "THEO_SIZE";

    /// <summary>Cà phê, trà: một giá, một công thức.</summary>
    public const string CongThucCoDinh = "CONG_THUC_CO_DINH";

    /// <summary>Bánh nhập sẵn: một giá, không công thức (backend tự tạo hàng kho cùng tên).</summary>
    public const string BanSan = "BAN_SAN";

    public static readonly string[] All = [TheoSize, CongThucCoDinh, BanSan];

    public static string Label(string? kieuMon) => kieuMon switch
    {
        TheoSize => "Pha chế theo size",
        CongThucCoDinh => "Pha chế một công thức",
        BanSan => "Bán sẵn",
        _ => kieuMon ?? ""
    };

    public static bool MotGia(string? kieuMon) => kieuMon != TheoSize;

    public static bool ChoTopping(string? kieuMon) => kieuMon == TheoSize;

    public static bool CoCongThuc(string? kieuMon) => kieuMon != BanSan;
}

/// <summary>Kích thước ly: size M / size L, có sẵn trong CSDL.</summary>
public class KichThuoc
{
    /// <summary>Mã size mọi món đều phải có giá.</summary>
    public const string MacDinh = "M";

    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
}

/// <summary>Món kèm giá theo từng size.</summary>
public class Mon
{
    public int MaTenMon { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";

    /// <summary>Kiểu món của danh mục, một trong <see cref="KieuMons"/>.</summary>
    public string KieuMon { get; set; } = KieuMons.TheoSize;

    public string TenMon { get; set; } = "";
    public string? HinhAnh { get; set; }

    /// <summary>false = báo tạm hết.</summary>
    public bool ConHang { get; set; } = true;

    public bool NgungBan { get; set; }

    /// <summary>Đang bán, còn hàng và có ít nhất một size đủ nguyên liệu.</summary>
    public bool CoTheBan { get; set; }

    public List<GiaTheoSize> KichThuoc { get; set; } = [];

    public IEnumerable<GiaTheoSize> SizeDangBan => KichThuoc.Where(s => s.DangApDung);

    /// <summary>Dùng để sắp xếp cột giá, 0 khi chưa có giá.</summary>
    public decimal GiaThapNhat => SizeDangBan.Select(s => s.GiaBan).DefaultIfEmpty(0).Min();
}

public class GiaTheoSize
{
    /// <summary>Mã "món theo size", dùng khi đặt món và khi đọc công thức.</summary>
    public int MaChiTietMon { get; set; }
    public string MaKichThuoc { get; set; } = "";
    public string TenKichThuoc { get; set; } = "";
    public decimal GiaBan { get; set; }
    public decimal GiaSauGiam { get; set; }
    public bool DangApDung { get; set; } = true;
    public bool DuNguyenLieu { get; set; } = true;
}

/// <summary>Giá + công thức của một size.</summary>
public class GiaSizeRequest
{
    public string MaKichThuoc { get; set; } = "";
    public decimal? GiaBan { get; set; }
    public bool DangApDung { get; set; } = true;
    public List<CongThucDongRequest> CongThuc { get; set; } = [];
}

/// <summary>POST api/v1/mon/anh: đường dẫn ảnh vừa lưu trên máy chủ API.</summary>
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

/// <summary>PATCH api/v1/mon/{id}: trường null thì giữ nguyên; size không có trong KichThuoc bị tắt.</summary>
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
}

/// <summary>POST / PUT api/v1/topping. Hàng kho cùng tên do backend tự gắn.</summary>
public class ToppingRequest
{
    public string TenTopping { get; set; } = "";
    public decimal? GiaThem { get; set; }
    public bool ConHang { get; set; } = true;
    public bool NgungBan { get; set; }
    public decimal? LuongMotPhan { get; set; }
    public string DonViCongThuc { get; set; } = "";
}

/// <summary>Một dòng công thức của món theo size, hoặc định lượng của topping.</summary>
public class CongThucDong
{
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal LuongSuDung { get; set; }

    /// <summary>Kho còn đủ nguyên liệu này cho 1 phần.</summary>
    public bool DuNguyenLieu { get; set; } = true;
}

public class CongThucDongRequest
{
    public int? MaNguyenLieu { get; set; }
    public decimal? LuongSuDung { get; set; }
}

/// <summary>Trạng thái hiển thị của món / topping: chữ và màu. "Tạm hết" = báo hết, hoặc kho không đủ để làm.</summary>
public static class TrangThaiMon
{
    public const string DangBan = "Đang bán";
    public const string TamHet = "Tạm hết";
    public const string NgungBan = "Ngừng bán";

    public static readonly string[] Options = [DangBan, TamHet, NgungBan];

    public static string Of(Mon m) => Of(m.NgungBan, m.ConHang && m.CoTheBan);

    public static string Of(Topping t) => Of(t.NgungBan, t.ConHang && t.DuNguyenLieu);

    public static string Of(bool ngungBan, bool banDuoc) => ngungBan ? NgungBan : banDuoc ? DangBan : TamHet;

    /// <summary>Cờ "còn hàng" ứng với trạng thái chọn trong form; Ngừng bán không đổi cờ này (null).</summary>
    public static bool? ConHang(string status) => status switch
    {
        DangBan => true,
        TamHet => false,
        _ => null
    };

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

    public string? HinhAnh { get; set; }

    /// <summary>Ảnh đang lưu của món: chỉ gửi ảnh khi đã đổi.</summary>
    public string? HinhAnhCu { get; set; }

    /// <summary>Chỉ chọn được khi sửa.</summary>
    public string TrangThai { get; set; } = TrangThaiMon.DangBan;

    public List<SizePrice> Prices { get; set; } = [];
}

/// <summary>Luật giá món và topping, như backend: từ 0 (món: lớn hơn 0) đến 1 tỷ, số tiền nguyên.</summary>
public static class GiaTien
{
    /// <summary>Câu lỗi của giá đang nhập; null = hợp lệ (hoặc chưa nhập).</summary>
    public static string? Loi(string ten, decimal? gia) => gia switch
    {
        < 0 => $"{ten} không được âm.",
        > 1_000_000_000 => $"{ten} tối đa 1.000.000.000 đ.",
        { } g when g % 1 != 0 => $"{ten} là số tiền nguyên (đồng).",
        _ => null
    };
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

    public List<RecipeRow> Recipe { get; set; } = [];
}

/// <summary>Một dòng nguyên liệu đang nhập (MaNguyenLieu = 0: chưa chọn).</summary>
public class RecipeRow
{
    public int MaNguyenLieu { get; set; }
    public decimal? LuongSuDung { get; set; }
}

/// <summary>Form thêm / sửa danh mục.</summary>
public class DanhMucForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nhập tên danh mục.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string Ten { get; set; } = "";

    [Required(ErrorMessage = "Chọn kiểu món.")]
    public string KieuMon { get; set; } = "";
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

    /// <summary>Chỉ chọn được khi sửa.</summary>
    public string TrangThai { get; set; } = TrangThaiMon.DangBan;

    /// <summary>Lượng dùng cho 1 phần khách thêm.</summary>
    [Required(ErrorMessage = "Nhập lượng cho 1 phần.")]
    [KiemTraTruong]
    public decimal? LuongMotPhan { get; set; }

    /// <summary>Một trong <see cref="DonViKho.Topping"/>.</summary>
    [Required(ErrorMessage = "Chọn đơn vị.")]
    public string DonViCongThuc { get; set; } = "";

    public string? Loi(string truong) => truong switch
    {
        nameof(GiaThem) => GiaTien.Loi("Giá thêm", GiaThem),
        nameof(LuongMotPhan) when LuongMotPhan <= 0 => "Lượng cho 1 phần phải lớn hơn 0.",
        nameof(LuongMotPhan) when LuongMotPhan % 1 != 0 => "Lượng cho 1 phần nhập số nguyên.",
        nameof(LuongMotPhan) when LuongMotPhan > DonViKho.LuongToiDa => "Lượng cho 1 phần quá lớn.",
        _ => null
    };
}
