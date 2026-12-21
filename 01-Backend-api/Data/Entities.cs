// Entity ánh xạ 1-1 với các bảng trong database/CoffeeShopDB_Final.sql (giữ nguyên tên bảng & tên cột).
namespace CoffeeShop.Api.Data;

// ============================================================ KHỐI 1: NGƯỜI DÙNG
public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";          // BCrypt hash
    public string HoTen { get; set; } = "";
    public string? Email { get; set; }                   // Không bắt buộc; duy nhất khi có giá trị
    public string VaiTro { get; set; } = VaiTros.NhanVien;
    public bool TrangThai { get; set; } = true;          // true: hoạt động, false: bị khóa
    /// <summary>Xóa mềm: không hiện, không đăng nhập; TenDangNhap đã đổi thành "&lt;cũ&gt;#xoa&lt;id&gt;", Email = null.</summary>
    public bool DaXoa { get; set; }
}

// ============================================================ KHỐI 2: MENU
public class DanhMuc
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = "";
    /// <summary>Cách bán các món của danh mục — một trong <see cref="KieuMons"/> (chủ quán chốt 03/12/2026).</summary>
    public string KieuMon { get; set; } = KieuMons.TheoSize;
    /// <summary>Mức đá khách chọn trên tablet, cách nhau dấu phẩy (vd "50%,100%"); rỗng = không cho chọn đá (18/12/2026).</summary>
    public string MucDa { get; set; } = "";
    /// <summary>Mức đường khách chọn trên tablet, cách nhau dấu phẩy (vd "30%,50%,100%"); rỗng = không cho chọn đường.</summary>
    public string MucDuong { get; set; } = "";
    /// <summary>Đã xóa (08/12/2026): ẩn khỏi mọi danh sách; dòng giữ lại vì đơn cũ / lịch sử kho còn tham chiếu.</summary>
    public bool DaXoa { get; set; }
    public List<Mon> Mons { get; set; } = new();
}

public class KhuyenMai
{
    public int MaKhuyenMai { get; set; }
    public string Code { get; set; } = "";
    public decimal PhanTramGiam { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }

    /// <summary>Các món được giảm (bảng nối KhuyenMai_Mon).</summary>
    public List<Mon> Mons { get; set; } = new();

    /// <summary>Khuyến mãi có hiệu lực tại <paramref name="now"/> không — chỉ theo khoảng ngày, áp cả ngày (đã bỏ giờ vàng).</summary>
    public bool DangApDung(DateTime now) => now >= NgayBatDau && now <= NgayKetThuc;
}

/// <summary>Bảng TenMon (C# không cho class trùng tên thuộc tính nên đặt tên class là Mon).</summary>
public class Mon
{
    public int MaTenMon { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenMon { get; set; } = "";
    public string? HinhAnh { get; set; }
    public bool ConHang { get; set; } = true;            // Tạm hết hàng trong ngày → false
    public bool NgungBan { get; set; }                   // Ngừng kinh doanh vĩnh viễn → true
    /// <summary>Đã xóa (08/12/2026): ẩn khỏi mọi danh sách; dòng giữ lại vì đơn cũ / lịch sử kho còn tham chiếu.</summary>
    public bool DaXoa { get; set; }

    public DanhMuc? DanhMuc { get; set; }
    /// <summary>Mọi khuyến mãi có chọn món này (bảng nối KhuyenMai_Mon), mỗi ngày tối đa 1 khuyến mãi.</summary>
    public List<KhuyenMai> KhuyenMais { get; set; } = new();
    public List<ChiTietMon> ChiTietMons { get; set; } = new();

    /// <summary>Khuyến mãi của món có khoảng ngày chứa <paramref name="now"/> (cần Include KhuyenMais).
    /// Mỗi ngày tối đa 1 khuyến mãi; sắp xếp để dữ liệu cũ lỡ trùng ngày vẫn luôn ra cùng một khuyến mãi.</summary>
    public KhuyenMai? KhuyenMaiTai(DateTime now) => KhuyenMais
        .Where(k => k.DangApDung(now))
        .OrderByDescending(k => k.NgayBatDau).ThenByDescending(k => k.MaKhuyenMai)
        .FirstOrDefault();
}

public class KichThuoc
{
    public string MaKichThuoc { get; set; } = "";        // M (cố định), L (tùy món)
    public string TenKichThuoc { get; set; } = "";
}

/// <summary>Một món ở một size cụ thể, có giá riêng và công thức riêng.</summary>
public class ChiTietMon
{
    public int MaChiTietMon { get; set; }
    public int MaTenMon { get; set; }
    public string MaKichThuoc { get; set; } = "";
    public decimal GiaBan { get; set; }
    public bool DangApDung { get; set; } = true;

    public Mon? Mon { get; set; }
    public KichThuoc? KichThuoc { get; set; }
    public List<CongThucMon> CongThucs { get; set; } = new();
}

public class Topping
{
    public int MaTopping { get; set; }
    public string TenTopping { get; set; } = "";
    public decimal GiaThem { get; set; }
    public bool ConHang { get; set; } = true;
    public bool NgungBan { get; set; }
    /// <summary>Đã xóa (08/12/2026): ẩn khỏi mọi danh sách; dòng giữ lại vì đơn cũ / lịch sử kho còn tham chiếu.</summary>
    public bool DaXoa { get; set; }
    public List<CongThucMon> CongThucs { get; set; } = new();
}

// ============================================================ KHỐI 3: ĐƠN HÀNG
public class DonHang
{
    public int MaDonHang { get; set; }
    public int? MaNguoiDung { get; set; }                // null: khách tự order trên tablet
    public decimal TongTien { get; set; }
    public string? PhuongThucThanhToan { get; set; }                // CASH | QR_TRANSFER; null = khách chưa chọn (đơn chưa thu)
    public string TrangThaiThanhToan { get; set; } = TrangThais.Pending; // PENDING | PAID | CANCELLED
    public DateTime ThoiGianTao { get; set; }
    public string? LyDoHuy { get; set; }
    public bool DaHoanTien { get; set; }
    public DateTime? GioHoanTien { get; set; }
    public int? SoNhanMon { get; set; }                  // Số trên bảng gỗ đưa khách (1–50), null = chưa nhập
    public string TrangThaiPhucVu { get; set; } = TrangThaiPhucVus.Waiting; // WAITING → PREPARING → SERVED
    public DateTime? ThoiGianThanhToan { get; set; }    // Lúc chuyển PAID — do sp_ThanhToan ghi
    public int? MaNguoiThu { get; set; }                 // Người bấm thu tiền (null: đơn cũ / thu tự động)

    public NguoiDung? NguoiDung { get; set; }            // Người tạo đơn (MaNguoiDung)
    public NguoiDung? NguoiThu { get; set; }             // Người thu tiền (MaNguoiThu)
    public List<ChiTietDonHang> ChiTiets { get; set; } = new();
}

public class ChiTietDonHang
{
    public int MaChiTietDon { get; set; }
    public int MaDonHang { get; set; }
    public int MaChiTietMon { get; set; }
    public string TenMonLuu { get; set; } = "";          // Snapshot "Tên món - Size"
    public decimal DonGiaBan { get; set; }               // Snapshot đơn giá (đã trừ khuyến mãi)
    public int SoLuong { get; set; }
    public string? GhiChu { get; set; }

    public List<ChiTietDonHangTopping> Toppings { get; set; } = new();
}

public class ChiTietDonHangTopping
{
    public int MaChiTietTopping { get; set; }
    public int MaChiTietDon { get; set; }
    public int MaTopping { get; set; }
    public string TenToppingLuu { get; set; } = "";
    public decimal DonGiaTopping { get; set; }
}

// ============================================================ KHỐI 4: KHO
public class NguyenLieu
{
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal SoLuongTon { get; set; }
    public decimal MucCanhBaoToiThieu { get; set; } = 10;
    public bool DangSuDung { get; set; } = true;
    /// <summary>Loại hàng trong kho — một trong <see cref="LoaiHangKhos"/>.</summary>
    public string LoaiHang { get; set; } = LoaiHangKhos.PhaChe;
    /// <summary>Đã xóa (08/12/2026): ẩn khỏi mọi danh sách; dòng giữ lại vì đơn cũ / lịch sử kho còn tham chiếu.</summary>
    public bool DaXoa { get; set; }
    /// <summary>Cột tính (KhoKgLit_20261210): lượng công thức ÷ hệ số = lượng trừ kho (kg, lít → 1000; còn lại → 1). Chỉ đọc.</summary>
    public int HeSoCongThuc { get; set; }
    /// <summary>Cột tính: đơn vị của lượng trong công thức món / topping (kg → gam, lít → ml, còn lại = DonViTinh). Chỉ đọc.</summary>
    public string DonViCongThuc { get; set; } = "";
    /// <summary>
    /// Ngày hết hạn của hàng đang có (BoLoGiaNhap_20261210 — không lô): qua ngày này cả SoLuongTon là hàng quá hạn.
    /// Nhập thêm khi còn hàng giữ ngày sớm hơn. null: hàng có từ trước khi quản lý hạn (coi là dùng được).
    /// </summary>
    public DateTime? HanSuDung { get; set; }
    /// <summary>Giá 1 đơn vị kho (đ / kg, lít, cái…) của hàng đang có — bình quân khi nhập thêm. null: chưa đủ giá.</summary>
    public decimal? DonGiaNhap { get; set; }
}

/// <summary>
/// Đơn vị kho (quy trình kho 3.10, 10/12/2026; CHECK CK_NguyenLieu_DonViTinh): kho lưu và hiện cùng một đơn vị ở mọi nơi.
/// Công thức món / topping ghi theo đơn vị công thức (gam, ml) — NguyenLieu.HeSoCongThuc / DonViCongThuc.
/// </summary>
public static class DonViKhos
{
    public static readonly string[] TatCa = ["kg", "lít", "cái", "quả"];

    /// <summary>Đơn vị chuẩn trong danh sách (bỏ khoảng trắng, không phân biệt hoa thường); null nếu không thuộc danh sách.</summary>
    public static string? ChuanHoa(string donViTinh) =>
        TatCa.FirstOrDefault(d => string.Equals(d, donViTinh.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Số lượng kho tối đa 3 chữ số lẻ (1 gam = 0,001 kg).</summary>
    public static bool QuaBaSoLe(decimal soLuong) => decimal.Round(soLuong, 3) != soLuong;

    /// <summary>Trong kho lớn nhất lưu được: NguyenLieu.SoLuongTon DECIMAL(12,3).</summary>
    public const decimal TonToiDa = 999_999_999.999m;
}

/// <summary>
/// Loại hàng trong kho (07/12/2026): nguyên liệu pha chế (đo bằng gam, ml…) chỉ dùng trong công thức đồ uống và định lượng
/// topping; hàng bán sẵn (bánh — đếm theo cái) chỉ gắn cho món bán sẵn. Không lẫn hai loại trong cùng một công thức.
/// </summary>
public static class LoaiHangKhos
{
    public const string PhaChe = "PHA_CHE";
    public const string BanSan = "BAN_SAN";
    public static readonly string[] TatCa = [PhaChe, BanSan];

    /// <summary>Loại hàng công thức của món thuộc kiểu món <paramref name="kieuMon"/> phải dùng.</summary>
    public static string ChoKieuMon(string kieuMon) => kieuMon == KieuMons.BanSan ? BanSan : PhaChe;

}

/// <summary>Định mức: gắn với ChiTietMon (món-size) HOẶC Topping, không đồng thời cả hai.</summary>
public class CongThucMon
{
    public int MaCongThuc { get; set; }
    public int? MaChiTietMon { get; set; }
    public int? MaTopping { get; set; }
    public int MaNguyenLieu { get; set; }
    public decimal LuongSuDung { get; set; }
    public NguyenLieu? NguyenLieu { get; set; }
}

public class LichSuKho
{
    public int MaLichSu { get; set; }
    public int MaNguyenLieu { get; set; }
    public int? MaDonHang { get; set; }
    public int? MaNguoiDung { get; set; }
    public string LoaiGiaoDich { get; set; } = "";       // NhapHang | XuatHuy | TieuHaoTheoDon | HoanKhoHuyDon
    public decimal SoLuongThayDoi { get; set; }          // (+) nhập, (-) tiêu hao / hủy
    public DateTime ThoiGian { get; set; }
    public string? GhiChu { get; set; }
    /// <summary>Số tiền của dòng (≥ 0, tính lúc ghi): NhapHang = giá nhập cả phiếu; còn lại = số lượng × giá 1 đơn vị. null: chưa có giá.</summary>
    public decimal? ThanhTien { get; set; }
    public NguyenLieu? NguyenLieu { get; set; }
    public NguoiDung? NguoiDung { get; set; }            // Người thực hiện (null: TieuHaoTheoDon do hệ thống ghi)
}

// ============================================================ BÁO CÁO: indexed view (chỉ đọc, FromSql … WITH (NOEXPAND))
// Tổng theo NGÀY THU TIỀN do SQL Server tự cập nhật — xem database/ToiUuDuLieuLon_20261201.sql (T3.1), dùng ở BaoCaoController.

/// <summary>vw_BC_DoanhThuGio: số đơn đã thu + tiền theo ngày, giờ, hình thức thanh toán.</summary>
public class BcDoanhThuGio
{
    public DateTime Ngay { get; set; }
    public int Gio { get; set; }
    public string? PhuongThucThanhToan { get; set; }
    public long SoDon { get; set; }
    public decimal TongTien { get; set; }
}

// ============================================================ HẰNG SỐ
public static class VaiTros
{
    public const string QuanLy = "QuanLy";
    public const string NhanVien = "NhanVien";
    public const string TatCa = "QuanLy,NhanVien";
}

public static class TrangThais
{
    public const string Pending = "PENDING";
    public const string Paid = "PAID";
    public const string Cancelled = "CANCELLED";
}

/// <summary>Trạng thái phục vụ — độc lập với trạng thái thanh toán. Chỉ đi tiến từng bước.</summary>
public static class TrangThaiPhucVus
{
    public const string Waiting = "WAITING";
    public const string Preparing = "PREPARING";
    public const string Served = "SERVED";
}

/// <summary>Kiểu món theo danh mục (DanhMuc.KieuMon). Món một giá vẫn lưu 1 dòng ChiTietMon size M (<see cref="KichThuocMacDinh"/>).</summary>
/// <summary>Mức đá / đường của danh mục: CSDL lưu một chuỗi "50%,100%", API trả / nhận mảng.</summary>
public static class MucTuyChons
{
    public const int ToiDa = 10;

    public static List<string> Tach(string? chuoi) =>
        (chuoi ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static string Gop(IEnumerable<string>? muc) => string.Join(",", Tach(string.Join(",", muc ?? [])));
}

public static class KieuMons
{
    /// <summary>Trà sữa: Size M bắt buộc + Size L tùy món, công thức theo size, được chọn topping.</summary>
    public const string TheoSize = "THEO_SIZE";
    /// <summary>Cà phê, trà: một giá, một công thức cố định, không size, không topping.</summary>
    public const string CongThucCoDinh = "CONG_THUC_CO_DINH";
    /// <summary>Bánh nhập về: một giá, gắn đúng 1 hàng bán sẵn trong kho (định lượng 1), không size, không topping.</summary>
    public const string BanSan = "BAN_SAN";
    public static readonly string[] TatCa = [TheoSize, CongThucCoDinh, BanSan];

    /// <summary>Size cố định của quán: mọi món có giá Size M; món một giá chỉ có dòng này.</summary>
    public const string KichThuocMacDinh = "M";

    public static bool MotGia(string kieuMon) => kieuMon != TheoSize;
    public static bool ChoTopping(string kieuMon) => kieuMon == TheoSize;
}

public static class LoaiGiaoDichs
{
    public const string NhapHang = "NhapHang";
    public const string XuatHuy = "XuatHuy";
    public const string TieuHaoTheoDon = "TieuHaoTheoDon";
    /// <summary>Trả lại kho khi hủy đơn đã bị trừ mà chưa pha (chủ quán Q4, P14).</summary>
    public const string HoanKhoHuyDon = "HoanKhoHuyDon";
}

/// <summary>Tình trạng hạn của nguyên liệu (null = còn hạn hoặc không có hạn).</summary>
public static class TinhTrangHans
{
    public const string HetHan = "HET_HAN";
    public const string SapHetHan = "SAP_HET_HAN";
    /// <summary>Còn ≤ 3 ngày (tính cả hôm nay) thì báo sắp hết hạn — chủ quán chốt 06/12/2026.</summary>
    public const int SoNgayBaoTruoc = 3;

    public static string? Cua(DateTime? hanSuDung, DateTime homNay) =>
        hanSuDung is not { } han ? null
        : han.Date < homNay ? HetHan
        : han.Date <= homNay.AddDays(SoNgayBaoTruoc) ? SapHetHan
        : null;
}
