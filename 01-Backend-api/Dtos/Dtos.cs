using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CoffeeShop.Api.Data;

// DTO = hình dạng JSON vào/ra. Khớp 1-1 với components/schemas trong openapi/openapi.yaml.
// Tên trường = tên cột trong QuanCaPheDB ở dạng camelCase (MaTenMon → maTenMon).
// Kiểu "int?" + [Required] để phân biệt "không gửi" với "gửi 0".
// Trường decimal: [Range] viết cận dạng double (0d) — cận int thì giá trị gửi lên bị ép về int, từ 2.147.483.648 là lỗi 500.
namespace CoffeeShop.Api.Dtos;

// ================================================================== CHUNG
public record ErrorBody(ErrorInfo Error);
public record ErrorInfo(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Details = null);

public record PhanTrang(int Page, int Limit, int Total, int TotalPages)
{
    public static PhanTrang Of(int page, int limit, int total) => new(page, limit, total, (int)Math.Ceiling(total / (double)limit));
}
public record Paged<T>(IReadOnlyList<T> Data, PhanTrang Meta);

public class PageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int Limit { get; set; } = 20;
    public int Skip => (int)Math.Min((Page - 1L) * Limit, int.MaxValue);
}

public class KhoangThoiGian
{
    /// <summary>Từ thời điểm (giờ địa phương), ví dụ 2026-11-01T00:00:00</summary>
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}

// ================================================================== AUTH & NGƯỜI DÙNG
public class DangNhapRequest
{
    [Required, StringLength(50, MinimumLength = 1)] public string TenDangNhap { get; set; } = "";
    [Required, MinLength(1)] public string MatKhau { get; set; } = "";
}

public record NguoiDungDto(int MaNguoiDung, string TenDangNhap, string HoTen, string? Email, string VaiTro, bool TrangThai);

/// <summary>
/// Email không bắt buộc: null, chuỗi rỗng hoặc toàn khoảng trắng đều hợp lệ (= không có email);
/// có giá trị thì phải đúng định dạng email.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class EmailHoacTrongAttribute : ValidationAttribute
{
    private static readonly EmailAddressAttribute Email = new();
    public EmailHoacTrongAttribute() : base("Email không hợp lệ") { }
    public override bool IsValid(object? value) =>
        value is null || value is string s && (string.IsNullOrWhiteSpace(s) || Email.IsValid(s.Trim()));
}

/// <summary>
/// Tên, mật khẩu trong lệnh PATCH: null = giữ nguyên, có gửi thì không được toàn khoảng trắng
/// (MinimumLength vẫn nhận "   ", còn [Required] thì chặn luôn cả null).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class KhongDeTrongAttribute : ValidationAttribute
{
    public KhongDeTrongAttribute() : base("Tên không được để trống") { }
    public override bool IsValid(object? value) => value is not string s || !string.IsNullOrWhiteSpace(s);
}

/// <summary>Danh sách gửi lên không được có dòng null (<c>"chiTiet": [null]</c>): [Required] trên từng trường không bắt được dòng null.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class KhongDongRongAttribute : ValidationAttribute
{
    public KhongDongRongAttribute() : base("Danh sách có dòng trống") { }
    public override bool IsValid(object? value) =>
        value is not System.Collections.IEnumerable dongs || dongs.Cast<object?>().All(d => d is not null);
}

public record DangNhapResponse(string Token, DateTime HetHan, NguoiDungDto NguoiDung);

public class NguoiDungTaoRequest
{
    [Required, RegularExpression("^[a-zA-Z0-9_.]{3,50}$")] public string TenDangNhap { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 6)] public string MatKhau { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string HoTen { get; set; } = "";
    /// <summary>Không bắt buộc (null / "" = không có email)</summary>
    [EmailHoacTrong, StringLength(100)] public string? Email { get; set; }
    [Required, AllowedValues("QuanLy", "NhanVien")] public string VaiTro { get; set; } = "NhanVien";
}

public class NguoiDungCapNhatRequest
{
    [KhongDeTrong, StringLength(100)] public string? HoTen { get; set; }
    [EmailAddress, StringLength(100)] public string? Email { get; set; }
    [AllowedValues("QuanLy", "NhanVien", null)] public string? VaiTro { get; set; }
    /// <summary>false = khóa tài khoản</summary>
    public bool? TrangThai { get; set; }
    /// <summary>Quản lý đặt lại mật khẩu cho nhân viên</summary>
    [KhongDeTrong(ErrorMessage = "Mật khẩu không được toàn khoảng trắng"), StringLength(100, MinimumLength = 6)] public string? MatKhauMoi { get; set; }
}

// ================================================================== DANH MỤC, KÍCH THƯỚC
public record DanhMucDto(int MaDanhMuc, string TenDanhMuc, string KieuMon, int SoMon);

public class DanhMucRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string TenDanhMuc { get; set; } = "";
    /// <summary>THEO_SIZE · CONG_THUC_CO_DINH · BAN_SAN (KieuMons)</summary>
    [Required, AllowedValues(KieuMons.TheoSize, KieuMons.CongThucCoDinh, KieuMons.BanSan)] public string? KieuMon { get; set; }
}

public record KichThuocDto(string MaKichThuoc, string TenKichThuoc);

public class KichThuocRequest
{
    [Required, RegularExpression("^[A-Za-z0-9]{1,10}$")] public string MaKichThuoc { get; set; } = "";
    [Required, StringLength(50, MinimumLength = 1)] public string TenKichThuoc { get; set; } = "";
}

// ================================================================== KHUYẾN MÃI
public record KhuyenMaiDto(
    int MaKhuyenMai, string Code, decimal PhanTramGiam, DateTime NgayBatDau, DateTime NgayKetThuc,
    bool DangApDung, int SoMonApDung,
    /// Mã các món đã chọn vào khuyến mãi (bảng nối KhuyenMai_Mon), tăng dần
    IReadOnlyList<int> MaTenMons);

public class KhuyenMaiRequest
{
    [Required, RegularExpression("^[A-Za-z0-9_-]{3,20}$")] public string Code { get; set; } = "";
    [Required, Range(0.01, 100)] public decimal? PhanTramGiam { get; set; }
    [Required] public DateTime? NgayBatDau { get; set; }
    [Required] public DateTime? NgayKetThuc { get; set; }
    /// <summary>Danh sách món áp dụng (bảng nối KhuyenMai_Mon), ít nhất 1 món đang bán; null khi sửa = giữ nguyên</summary>
    public List<int>? MaTenMons { get; set; }
}

// ================================================================== MÓN
public record KhuyenMaiNgan(int MaKhuyenMai, string Code, decimal PhanTramGiam, bool DangApDung);

/// CoCongThuc = size đã có ít nhất 1 dòng định mức (chưa có thì bán ra không trừ kho)
public record GiaTheoSizeDto(
    int MaChiTietMon, string MaKichThuoc, string TenKichThuoc, decimal GiaBan, decimal GiaSauGiam,
    bool DangApDung, bool DuNguyenLieu, bool CoCongThuc);

public record MonDto(
    int MaTenMon, int MaDanhMuc, string TenDanhMuc,
    /// Kiểu món của danh mục (KieuMons): món một giá chỉ có 1 size (M), chỉ THEO_SIZE được chọn topping
    string KieuMon,
    string TenMon, string? HinhAnh,
    bool ConHang, bool NgungBan,
    /// Tính tự động: đang bán + còn hàng + có ít nhất 1 size đủ nguyên liệu
    bool CoTheBan,
    KhuyenMaiNgan? KhuyenMai, IReadOnlyList<GiaTheoSizeDto> KichThuoc);

/// Kết quả POST /mon/anh: đường dẫn ảnh vừa lưu (vd "/images/mon/3f2a….jpg") — gửi vào hinhAnh khi thêm / sửa món
public record AnhMonDto(string HinhAnh);

public class MonQuery : PageQuery
{
    [Range(1, int.MaxValue)] public int? MaDanhMuc { get; set; }
    [StringLength(100)] public string? TuKhoa { get; set; }
    /// <summary>true = chỉ lấy món đang bán được</summary>
    public bool? CoTheBan { get; set; }
    public bool? DangKhuyenMai { get; set; }
    /// <summary>Quản lý xem cả món đã ngừng bán</summary>
    public bool BaoGomNgungBan { get; set; }
    [AllowedValues("ten", "gia_tang", "gia_giam", "ban_chay")] public string SapXep { get; set; } = "ten";
}

/// <summary>Giá + công thức của một size. Theo kiểu món của danh mục: THEO_SIZE / CONG_THUC_CO_DINH bắt buộc công thức (≥ 1 dòng),
/// BAN_SAN đúng 1 dòng (nguyên liệu kho của bánh, định lượng 1) — kiểm ở MonController.KiemTraKichThuoc.</summary>
public class GiaSizeRequest
{
    [Required, StringLength(10, MinimumLength = 1)] public string MaKichThuoc { get; set; } = "";
    [Required, Range(0d, 1_000_000_000d)] public decimal? GiaBan { get; set; }
    public bool DangApDung { get; set; } = true;
    /// <summary>Thay toàn bộ định mức nguyên liệu của size này</summary>
    [MaxLength(50), KhongDongRong] public List<CongThucDongRequest>? CongThuc { get; set; }
}

/// <summary>Luật đường dẫn ảnh món: URL http(s) hoặc đường dẫn tương đối trên server (/images/…); rỗng = không có ảnh.</summary>
public static class AnhMonRules
{
    public const string MauDuongDan = @"^(https?://\S+|/images/\S+)?$";
    public const string LoiDuongDan = "Link ảnh phải bắt đầu bằng http://, https:// hoặc /images/.";
}

public class MonTaoRequest
{
    [Required, Range(1, int.MaxValue)] public int? MaDanhMuc { get; set; }
    [Required, StringLength(150, MinimumLength = 1)] public string TenMon { get; set; } = "";
    [StringLength(255), RegularExpression(AnhMonRules.MauDuongDan, ErrorMessage = AnhMonRules.LoiDuongDan)] public string? HinhAnh { get; set; }
    [Required, MinLength(1), MaxLength(10), KhongDongRong] public List<GiaSizeRequest> KichThuoc { get; set; } = new();
}

/// <summary>PATCH: trường nào không gửi thì giữ nguyên.</summary>
public class MonCapNhatRequest
{
    [Range(1, int.MaxValue)] public int? MaDanhMuc { get; set; }
    [KhongDeTrong, StringLength(150)] public string? TenMon { get; set; }
    [StringLength(255), RegularExpression(AnhMonRules.MauDuongDan, ErrorMessage = AnhMonRules.LoiDuongDan)] public string? HinhAnh { get; set; }
    public bool? NgungBan { get; set; }
    /// <summary>Báo tạm hết (false) / có hàng (true) — như PATCH mon/{id}/con-hang</summary>
    public bool? ConHang { get; set; }
    /// <summary>Giá + công thức từng size, như PUT mon/{id}/kich-thuoc; lưu cùng các trường trên trong một lần</summary>
    [MinLength(1), MaxLength(10), KhongDongRong] public List<GiaSizeRequest>? KichThuoc { get; set; }
}

public class ConHangRequest
{
    [Required] public bool? ConHang { get; set; }
}

// ================================================================== TOPPING
/// CoCongThuc = topping đã gắn hàng kho (chưa gắn thì không bán được)
public record ToppingDto(int MaTopping, string TenTopping, decimal GiaThem, bool ConHang, bool NgungBan, bool DuNguyenLieu, bool CoCongThuc);

public class ToppingRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string TenTopping { get; set; } = "";
    [Required, Range(0d, 1_000_000_000d)] public decimal? GiaThem { get; set; }
    public bool ConHang { get; set; } = true;
    public bool NgungBan { get; set; }
    /// <summary>Lượng dùng cho 1 phần khách thêm (số nguyên), theo DonViCongThuc. Hàng kho cùng tên do hệ thống tự gắn.</summary>
    [Required, Range(1d, 99_999_999d)] public decimal? LuongMotPhan { get; set; }
    /// gam (kho tính kg) | ml (kho tính lít)
    [Required] public string? DonViCongThuc { get; set; }
}

// ================================================================== CÔNG THỨC
public class CongThucDongRequest
{
    [Required, Range(1, int.MaxValue)] public int? MaNguyenLieu { get; set; }
    [Required, Range(1d, 99_999_999d)] public decimal? LuongSuDung { get; set; }
}
/// DonViTinh: đơn vị của LuongSuDung — đơn vị công thức (gam / ml), không phải đơn vị kho.
/// DuNguyenLieu: tồn dùng được đủ cho 1 phần, cùng cách tính với duNguyenLieu của món / topping
public record CongThucDongDto(int MaCongThuc, int MaNguyenLieu, string TenNguyenLieu, string DonViTinh, decimal LuongSuDung, bool DuNguyenLieu);

// ================================================================== KHO
public record NguyenLieuDto(
    int MaNguyenLieu, string TenNguyenLieu, string DonViTinh, decimal SoLuongTon, decimal MucCanhBaoToiThieu,
    bool DangSuDung, bool SapHet,
    /// Trung bình tiêu hao/ngày trong 7 ngày gần nhất (từ LichSuKho)
    decimal TieuHaoTrungBinhNgay,
    /// Dự báo số ngày còn dùng được (null nếu chưa có dữ liệu tiêu hao)
    decimal? SoNgayConLai,
    /// Ngày hết hạn của hàng đang có (null: hết hàng hoặc chưa có hạn)
    DateTime? HanSuDung,
    /// = SoLuongTon khi đã quá hạn (vẫn nằm trong kho, không dùng để pha — cần xuất hủy), không thì 0
    decimal SoLuongHetHan,
    /// HET_HAN (còn hàng đã quá hạn) | SAP_HET_HAN (còn ≤ 3 ngày) | null
    string? TinhTrangHan,
    /// PHA_CHE (nguyên liệu pha chế — công thức đồ uống, định lượng topping) | BAN_SAN (hàng bán sẵn — gắn cho món bán sẵn)
    string LoaiHang,
    /// Đơn vị của lượng trong công thức món / topping: kg → gam, lít → ml, còn lại = donViTinh
    string DonViCongThuc,
    /// Giá vốn 1 đơn vị kho của hàng đang có (bình quân khi nhập thêm); null: thiếu giá nhập
    decimal? DonGiaNhap);

public class NguyenLieuRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string TenNguyenLieu { get; set; } = "";
    [Required, StringLength(20, MinimumLength = 1)] public string DonViTinh { get; set; } = "";
    /// PHA_CHE | BAN_SAN
    [Required] public string? LoaiHang { get; set; }
    [Range(0d, 999_999_999d)] public decimal SoLuongTon { get; set; }
    /// Hạn sử dụng của tồn ban đầu — bắt buộc khi soLuongTon &gt; 0
    public DateTime? HanSuDung { get; set; }
    /// Tổng tiền nhập của tồn ban đầu (đồng, số nguyên) — bắt buộc khi soLuongTon &gt; 0
    [Range(1, 9_999_999_999)] public decimal? GiaNhap { get; set; }
    [Range(0d, 999_999_999d)] public decimal MucCanhBaoToiThieu { get; set; } = 10;
    public bool DangSuDung { get; set; } = true;
}

public class NguyenLieuCapNhatRequest
{
    [KhongDeTrong, StringLength(100)] public string? TenNguyenLieu { get; set; }
    [StringLength(20, MinimumLength = 1)] public string? DonViTinh { get; set; }
    /// PHA_CHE | BAN_SAN — chỉ đổi được khi nguyên liệu chưa nằm trong công thức món / topping nào
    public string? LoaiHang { get; set; }
    [Range(0d, 999_999_999d)] public decimal? MucCanhBaoToiThieu { get; set; }
    public bool? DangSuDung { get; set; }
    /// Sửa ngày hết hạn của hàng đang có (nhập sai hạn); null = giữ nguyên
    public DateTime? HanSuDung { get; set; }
    /// Bắt buộc khi đổi một ngày hết hạn đã có
    [StringLength(100)] public string? LyDoSuaHan { get; set; }
}

/// Nhập kho, bắt buộc hạn sử dụng (không trước hôm nay) và giá nhập = tổng tiền trả cho cả phiếu
public class NhapKhoRequest
{
    [Required, Range(0.001, 999_999_999)] public decimal? SoLuong { get; set; }
    [Required, Range(1, 9_999_999_999)] public decimal? GiaNhap { get; set; }
    [Required] public DateTime? HanSuDung { get; set; }
    [StringLength(255)] public string? GhiChu { get; set; }
}

/// Xuất hủy, bắt buộc ghi lý do
public class XuatHuyRequest
{
    [Required, Range(0.001, 999_999_999)] public decimal? SoLuong { get; set; }
    [Required, StringLength(255, MinimumLength = 1)] public string? GhiChu { get; set; }
}

/// Sửa phiếu nhập hàng / xuất hủy gõ nhầm: gửi số ĐÚNG của phiếu
public class SuaPhieuKhoRequest
{
    [Required, Range(1, int.MaxValue)] public int? MaNguyenLieu { get; set; }
    /// Luôn dương, kể cả xuất hủy; 0 = phiếu gõ thừa
    [Required, Range(0d, 999_999_999d)] public decimal? SoLuong { get; set; }
    /// Tổng tiền của phiếu nhập; phiếu xuất hủy không gửi
    [Range(0, 9_999_999_999)] public decimal? GiaNhap { get; set; }
    /// Bắt buộc khi đổi phiếu nhập sang nguyên liệu khác
    public DateTime? HanSuDung { get; set; }
    [Required, StringLength(100, MinimumLength = 1)] public string? LyDo { get; set; }
}

public record LichSuKhoDto(
    int MaLichSu, int MaNguyenLieu, string TenNguyenLieu, string DonViTinh, int? MaDonHang, int? MaNguoiDung,
    string? TenNguoiDung, // Họ tên người thực hiện; null với dòng TieuHaoTheoDon do hệ thống ghi
    string LoaiGiaoDich, decimal SoLuongThayDoi, DateTime ThoiGian, string? GhiChu,
    decimal? ThanhTien); // Tiền của dòng (≥ 0); null: chưa có giá

public class LichSuKhoQuery : PageQuery
{
    [Range(1, int.MaxValue)] public int? MaNguyenLieu { get; set; }
    [AllowedValues("NhapHang", "XuatHuy", "TieuHaoTheoDon", "HoanKhoHuyDon", "SuaPhieu", "SuaHan", null)] public string? LoaiGiaoDich { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}

// ================================================================== ĐƠN HÀNG
public class DongDatMonRequest
{
    [Required, Range(1, int.MaxValue)] public int? MaChiTietMon { get; set; }
    [Required, Range(1, 50)] public int? SoLuong { get; set; }
    [StringLength(255)] public string? GhiChu { get; set; }
    /// <summary>Mã topping gọi thêm (mỗi topping tối đa 1 phần/ly)</summary>
    [MaxLength(10)] public List<int>? Toppings { get; set; }
}

public class DatMonRequest
{
    [AllowedValues("CASH", "QR_TRANSFER", null)] public string? PhuongThucThanhToan { get; set; }
    [Required, MinLength(1), MaxLength(50), KhongDongRong] public List<DongDatMonRequest> ChiTiet { get; set; } = new();
}

/// <summary>Body của POST /don-hang = DatMonRequest + đơn cũ cần thay (sửa món PUT không nhận trường này)</summary>
public class DatMonMoiRequest : DatMonRequest
{
    /// <summary>Khách đổi giỏ sau khi đã đặt trên tablet: mã đơn cũ chưa thu tiền → hủy cùng lúc tạo đơn mới</summary>
    [Range(1, int.MaxValue)] public int? MaDonCu { get; set; }
    /// <summary>Mã riêng của đơn cũ (maDoiDon nhận được lúc đặt đơn đó), bắt buộc khi gửi MaDonCu</summary>
    [StringLength(64)] public string? MaDoiDon { get; set; }
}

/// <summary>Body của PUT /don-hang/{id} = DatMonRequest + các dòng món người sửa đã thấy</summary>
public class SuaMonRequest : DatMonRequest
{
    /// <summary>MaChiTietDon của đơn lúc mở ra sửa; mỗi lần sửa món các dòng có mã mới nên khác nhau = máy khác vừa sửa → 409. null = không kiểm</summary>
    [MaxLength(50)] public List<int>? ChiTietDaXem { get; set; }
}

public record ToppingDaChonDto(int MaTopping, string TenToppingLuu, decimal DonGiaTopping);

public record ChiTietDonDto(
    int MaChiTietDon, int MaChiTietMon, string TenMonLuu, decimal DonGiaBan, int SoLuong, string? GhiChu,
    IReadOnlyList<ToppingDaChonDto> Toppings, decimal ThanhTien);

public record DonHangDto(
    int MaDonHang, int? MaNguoiDung, string? TenNhanVien, decimal TongTien,
    string? PhuongThucThanhToan, string TrangThaiThanhToan, DateTime ThoiGianTao,
    string? LyDoHuy, bool DaHoanTien, DateTime? GioHoanTien,
    int? SoNhanMon, string TrangThaiPhucVu,
    DateTime? ThoiGianThanhToan, int? MaNguoiThu, string? TenNguoiThu,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ChiTietDonDto>? ChiTiet)
{
    /// <summary>Mã riêng để khách thay đơn này khi đổi giỏ; chỉ có trong phản hồi của POST /don-hang khách tự đặt.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? MaDoiDon { get; init; }
}

public class DonHangQuery : PageQuery
{
    [AllowedValues("PENDING", "PAID", "CANCELLED", null)] public string? TrangThai { get; set; }
    /// <summary>Lọc theo trạng thái phục vụ (luôn loại đơn CANCELLED)</summary>
    [AllowedValues("WAITING", "PREPARING", "SERVED", null)] public string? TrangThaiPhucVu { get; set; }
    /// <summary>"-" = giảm dần; bỏ trống = mới nhất trước</summary>
    [AllowedValues("maDonHang", "-maDonHang", "tongTien", "-tongTien", null)] public string? SapXep { get; set; }
    /// <summary>Mã đơn bắt đầu bằng chuỗi này HOẶC số nhận món bằng đúng số này</summary>
    [RegularExpression("^[0-9]{1,10}$")] public string? TimKiem { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}

/// <summary>PUT /don-hang/{id}/so-nhan-mon — null = bỏ số</summary>
public class SoNhanMonRequest
{
    [Range(1, 50)] public int? SoNhanMon { get; set; }
}

/// <summary>PUT /don-hang/{id}/trang-thai-phuc-vu — chỉ bước kế tiếp</summary>
public class TrangThaiPhucVuRequest
{
    [Required, AllowedValues("PREPARING", "SERVED")] public string TrangThaiPhucVu { get; set; } = "";
}

public class ThanhToanRequest
{
    [Required, AllowedValues("CASH", "QR_TRANSFER")] public string PhuongThucThanhToan { get; set; } = "CASH";
    /// <summary>Tiền khách đưa (tiền mặt) để tính tiền thừa</summary>
    [Range(0d, 1_000_000_000d)] public decimal? TienKhachDua { get; set; }
}

public record CanhBaoKhoDto(int MaNguyenLieu, string TenNguyenLieu, decimal SoLuongTon, decimal MucCanhBaoToiThieu, string DonViTinh);
public record ThanhToanResponse(DonHangDto DonHang, decimal TienThua, IReadOnlyList<CanhBaoKhoDto> CanhBaoKho);

/// <summary>POST /don-hang/{id}/xac-nhan-tien-mat — body không bắt buộc</summary>
public class XacNhanTienMatRequest
{
    /// <summary>Tiền khách đưa để tính tiền thừa (bỏ trống nếu khách đưa vừa đủ)</summary>
    [Range(0d, 1_000_000_000d)] public decimal? TienKhachDua { get; set; }
}

/// <summary>PUT /don-hang/{id}/phuong-thuc-thanh-toan — khách đổi QR ↔ tiền mặt trên tablet khi đơn còn PENDING</summary>
public class DoiPhuongThucRequest
{
    [Required, AllowedValues("CASH", "QR_TRANSFER")] public string PhuongThucThanhToan { get; set; } = "";
}

/// <summary>GET /don-hang/{id}/trang-thai — thông tin rút gọn, công khai cho tablet hỏi định kỳ</summary>
public record TrangThaiDonDto(
    int MaDonHang, string TrangThaiThanhToan, string? PhuongThucThanhToan, decimal TongTien, int? SoNhanMon, string TrangThaiPhucVu)
{
    public static TrangThaiDonDto Of(Data.DonHang d) =>
        new(d.MaDonHang, d.TrangThaiThanhToan, d.PhuongThucThanhToan, d.TongTien, d.SoNhanMon, d.TrangThaiPhucVu);
}

public class HuyDonRequest
{
    [Required, StringLength(255, MinimumLength = 1)] public string LyDoHuy { get; set; } = "";
}

// ================================================================== BÁO CÁO
public record DoanhThuNgayDto(DateOnly Ngay, int SoDon, decimal DoanhThu);
/// <summary>DoanhThu = tiền đơn đã thu (theo giờ thu) − TienHoan (theo giờ hoàn) — chủ quán Q7, P16.</summary>
public record BaoCaoDoanhThuDto(
    DateTime? TuNgay, DateTime? DenNgay, int TongSoDon, int SoDonDaThanhToan, int SoDonChoThanhToan, int SoDonHuy,
    int SoDonHoanTien, decimal DoanhThu, decimal TienHoan, decimal GiaTriDonTrungBinh,
    Dictionary<string, decimal> TheoPhuongThuc, IReadOnlyList<DoanhThuNgayDto> TheoNgay,
    /// Tiền kho trong khoảng, theo LichSuKho.ThanhTien (quy trình kho 3.8); null = có dòng thiếu giá nhập.
    /// TienNguyenLieu = tiêu hao theo đơn − hoàn kho; GiaVon = TienNguyenLieu + TienXuatHuy; LoiNhuanGop = DoanhThu − GiaVon;
    /// TienNhapHang = tổng giá nhập các phiếu nhập (tiền đã chi, chưa phải giá vốn)
    decimal? TienNguyenLieu, decimal? TienXuatHuy, decimal? GiaVon, decimal? LoiNhuanGop, decimal? TienNhapHang);

/// <summary>DoanhThu = tiền món (không gồm topping); TongDoanhThu = DoanhThu + DoanhThuTopping.</summary>
public record MonBanChayDto(int MaTenMon, string TenMon, int SoLuong, decimal DoanhThu, decimal DoanhThuTopping, decimal TongDoanhThu);
public record GioCaoDiemDto(int Gio, int SoDon, decimal DoanhThu);
