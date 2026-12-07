using System.ComponentModel.DataAnnotations;

namespace CoffeeShop.Admin.Models;

// ==========================================================
// Kho nguyên liệu — api/v1/nguyen-lieu, lich-su-kho (chỉ QuanLy)
// ==========================================================

public class NguyenLieu
{
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal SoLuongTon { get; set; }
    public decimal MucCanhBaoToiThieu { get; set; }

    /// <summary>false = đã ngừng sử dụng (xóa mềm).</summary>
    public bool DangSuDung { get; set; } = true;

    /// <summary><see cref="LoaiHangKho"/>: PHA_CHE | BAN_SAN.</summary>
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;

    // Ba trường dự báo dưới đây backend vẫn trả về (giữ để khớp DTO) nhưng giao diện KHÔNG dùng nữa:
    // dự báo theo trung bình 7 ngày không đáng tin khi quán đông bất thường, và quy tắc "còn ≤ 2 ngày" bị ẩn.
    // Tình trạng hiển thị dùng một quy tắc rõ ràng: TinhTrangKho.Of (tồn so với mức cảnh báo).

    /// <summary>[Không dùng trên giao diện] Backend: tồn ≤ mức cảnh báo hoặc dự báo còn ≤ 2 ngày.</summary>
    public bool SapHet { get; set; }

    /// <summary>[Không dùng trên giao diện] Tiêu hao trung bình/ngày trong 7 ngày gần nhất.</summary>
    public decimal TieuHaoTrungBinhNgay { get; set; }

    /// <summary>[Không dùng trên giao diện] Dự báo số ngày còn dùng được.</summary>
    public decimal? SoNgayConLai { get; set; }

    /// <summary>Hạn sớm nhất của các lô còn hàng chưa hết hạn (null: không có lô nào có hạn).</summary>
    public DateTime? HanSuDungGanNhat { get; set; }

    /// <summary>Còn lại của các lô đã hết hạn — vẫn nằm trong tồn kho nhưng không dùng để pha, cần xuất hủy.</summary>
    public decimal SoLuongHetHan { get; set; }

    /// <summary><see cref="TinhTrangHan"/>: HET_HAN | SAP_HET_HAN | null.</summary>
    public string? TinhTrangHan { get; set; }

    /// <summary>Tình trạng hiển thị, xem <see cref="TinhTrangKho"/>.</summary>
    public string TinhTrang => TinhTrangKho.Of(this);
}

/// <summary>
/// Loại hàng trong kho (07/12/2026): nguyên liệu pha chế (gam, ml…) chỉ dùng trong công thức đồ uống và định lượng topping;
/// hàng bán sẵn (bánh — đếm theo cái) chỉ gắn cho món bán sẵn. Backend chặn lẫn loại (422 NGUYEN_LIEU_SAI_LOAI).
/// </summary>
public static class LoaiHangKho
{
    public const string PhaChe = "PHA_CHE";
    public const string BanSan = "BAN_SAN";

    public static readonly string[] All = [PhaChe, BanSan];

    public static string Label(string? loai) => loai switch
    {
        PhaChe => "Nguyên liệu pha chế",
        BanSan => "Hàng bán sẵn",
        _ => loai ?? ""
    };

    /// <summary>Loại hàng mà công thức của món thuộc kiểu món <paramref name="kieuMon"/> phải dùng.</summary>
    public static string ChoKieuMon(string? kieuMon) => kieuMon == KieuMons.BanSan ? BanSan : PhaChe;

    /// <summary>"phần" không cho biết bao nhiêu gam / ml — nguyên liệu pha chế phải tính theo đơn vị đo được (cùng luật backend).</summary>
    public static bool DonViMoHo(string? donViTinh) =>
        string.Equals(donViTinh?.Trim(), "phần", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Lô hàng (GET api/v1/nguyen-lieu/{id}/lo, chủ quán chốt 06/12/2026): mỗi lần nhập kho = một lô có hạn sử dụng.
/// Backend trả lô còn hàng theo thứ tự trừ kho khi pha (lô không hạn trước, rồi hạn sớm nhất). HanSuDung null: "Tồn đầu kỳ".
/// </summary>
public class LoNguyenLieu
{
    public int MaLo { get; set; }
    public int MaNguyenLieu { get; set; }
    public DateTime NgayNhap { get; set; }
    public DateTime? HanSuDung { get; set; }
    public decimal SoLuongNhap { get; set; }
    public decimal SoLuongCon { get; set; }
    public string? GhiChu { get; set; }
    public string? TinhTrangHan { get; set; }
}

/// <summary>
/// Tình trạng hạn (backend tính, ngưỡng "sắp hết hạn" = còn ≤ 3 ngày — chủ quán chốt 06/12/2026).
/// Lô hết hạn vẫn nằm trong tồn kho nhưng không được trừ khi pha — cần xuất hủy.
/// </summary>
public static class TinhTrangHan
{
    public const string HetHan = "HET_HAN";
    public const string SapHetHan = "SAP_HET_HAN";

    /// <summary>Nhãn ở bảng nguyên liệu (cả nguyên liệu) — null khi còn hạn.</summary>
    public static string? LabelNguyenLieu(string? tinhTrang) => tinhTrang switch
    {
        HetHan => "Có hàng hết hạn",
        SapHetHan => "Sắp hết hạn",
        _ => null
    };

    /// <summary>Nhãn của một lô — null khi còn hạn.</summary>
    public static string? LabelLo(string? tinhTrang) => tinhTrang switch
    {
        HetHan => "Hết hạn",
        SapHetHan => "Sắp hết hạn",
        _ => null
    };

    public static string Color(string? tinhTrang) => tinhTrang == HetHan ? "red" : "yellow";

    /// <summary>Hạn hiển thị: dd/MM/yyyy; lô không hạn (tồn đầu kỳ) → "—".</summary>
    public static string Ngay(DateTime? han) => han?.ToString("dd/MM/yyyy") ?? "—";
}

/// <summary>
/// Tình trạng tồn kho hiển thị — MỘT nơi duy nhất cho quy tắc và chuỗi.
/// Quy tắc (giống các phần mềm bán hàng phổ biến: ngưỡng cố định do chủ quán đặt):
/// ngừng sử dụng → "Ngừng sử dụng"; tồn ≤ 0 → "Hết hàng"; tồn ≤ mức cảnh báo → "Sắp hết"; còn lại → "Đủ dùng".
/// </summary>
public static class TinhTrangKho
{
    public const string DuDung = "DU_DUNG";
    public const string SapHet = "SAP_HET";
    public const string HetHang = "HET_HANG";
    public const string NgungSuDung = "NGUNG_SU_DUNG";

    /// <summary>Giá trị bộ lọc gộp: sắp hết + hết hàng (nút "Xem" trên cảnh báo cần nhập thêm).</summary>
    public const string CanNhapFilter = "CAN_NHAP";

    /// <summary>Các lựa chọn của bộ lọc tình trạng (nguyên liệu đang sử dụng).</summary>
    public static readonly string[] FilterOptions = [DuDung, CanNhapFilter, SapHet, HetHang];

    /// <summary>Nguyên liệu có khớp lựa chọn của bộ lọc tình trạng không ("" = tất cả).</summary>
    public static bool Matches(NguyenLieu n, string filter) =>
        filter == "" || (filter == CanNhapFilter ? CanNhap(n) : Of(n) == filter);

    public static string Of(NguyenLieu n) =>
        !n.DangSuDung ? NgungSuDung
        : n.SoLuongTon <= 0 ? HetHang
        : n.SoLuongTon <= n.MucCanhBaoToiThieu ? SapHet
        : DuDung;

    /// <summary>
    /// Tồn âm: từ 30/11/2026 kho trừ có điều kiện lúc bắt đầu pha và CSDL có CHECK (SoLuongTon >= 0) nên không còn phát sinh;
    /// chỉ còn ở dữ liệu cũ trước khi chạy script vá (TruKhoLucPha_20261130.sql). Vẫn hiển thị là "Hết hàng", kèm nhắc kiểm kê lại.
    /// </summary>
    public static bool Am(NguyenLieu n) => n.SoLuongTon < 0;

    /// <summary>Cần nhập thêm: sắp hết hoặc đã hết (chỉ tính nguyên liệu đang sử dụng).</summary>
    public static bool CanNhap(NguyenLieu n) => Of(n) is SapHet or HetHang;

    public static string Label(string tinhTrang) => tinhTrang switch
    {
        DuDung => "Đủ dùng",
        SapHet => "Sắp hết",
        HetHang => "Hết hàng",
        NgungSuDung => "Ngừng sử dụng",
        CanNhapFilter => "Cần nhập thêm",   // = Sắp hết + Hết hàng
        _ => tinhTrang
    };

    /// <summary>Lớp màu huy hiệu: xanh lá đủ dùng, vàng sắp hết, đỏ hết hàng, xám ngừng sử dụng.</summary>
    public static string Color(string tinhTrang) => tinhTrang switch
    {
        DuDung => "green",
        SapHet => "yellow",
        HetHang => "red",
        _ => "gray"
    };
}

/// <summary>
/// Bộ lọc trạng thái sử dụng của nguyên liệu — chuỗi dùng trong trang Kho.
/// Mặc định hiện tất cả (kể cả ngừng sử dụng) để kiểm tra dữ liệu dễ hơn — giống trang Món.
/// </summary>
public static class LocSuDung
{
    public const string TatCa = "";               // mặc định
    public const string DangSuDung = "active";
    public const string NgungSuDung = "stopped";

    /// <summary>Lựa chọn của ô lọc (sau ô "Tất cả trạng thái").</summary>
    public static readonly string[] Options = [DangSuDung, NgungSuDung];

    public static string Label(string loc) => loc switch
    {
        DangSuDung => "Đang sử dụng",
        NgungSuDung => "Ngừng sử dụng",
        _ => "Tất cả trạng thái"
    };
}

/// <summary>POST api/v1/nguyen-lieu</summary>
public class NguyenLieuRequest
{
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;
    public decimal SoLuongTon { get; set; }

    /// <summary>Hạn của tồn ban đầu (thành lô đầu tiên) — bắt buộc khi SoLuongTon &gt; 0.</summary>
    public DateTime? HanSuDung { get; set; }

    public decimal MucCanhBaoToiThieu { get; set; } = 10;
    public bool DangSuDung { get; set; } = true;
}

/// <summary>PATCH api/v1/nguyen-lieu/{id}: không sửa trực tiếp tồn kho (dùng nhập kho / xuất hủy).</summary>
public class NguyenLieuCapNhatRequest
{
    public string? TenNguyenLieu { get; set; }
    public string? DonViTinh { get; set; }

    /// <summary>Backend 409 nếu nguyên liệu đang nằm trong công thức món / định lượng topping.</summary>
    public string? LoaiHang { get; set; }
    public decimal? MucCanhBaoToiThieu { get; set; }
    public bool? DangSuDung { get; set; }
}

/// <summary>POST api/v1/nguyen-lieu/{id}/nhap-kho — tạo một lô mới, hạn sử dụng bắt buộc (không trước hôm nay).</summary>
public class NhapKhoRequest
{
    public decimal? SoLuong { get; set; }
    public DateTime? HanSuDung { get; set; }
    public string? GhiChu { get; set; }
}

/// <summary>POST api/v1/nguyen-lieu/{id}/xuat-huy — trừ một lô, bắt buộc lý do (ghiChu).</summary>
public class XuatHuyRequest
{
    public int MaLo { get; set; }
    public decimal? SoLuong { get; set; }
    public string GhiChu { get; set; } = "";
}

public class LichSuKho
{
    public int MaLichSu { get; set; }
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public int? MaDonHang { get; set; }
    public int? MaNguoiDung { get; set; }

    /// <summary>"NhapHang" | "XuatHuy" | "TieuHaoTheoDon" | "HoanKhoHuyDon"</summary>
    public string LoaiGiaoDich { get; set; } = "";

    /// <summary>Dương khi nhập, âm khi xuất / tiêu hao.</summary>
    public decimal SoLuongThayDoi { get; set; }

    public DateTime ThoiGian { get; set; }
    public string? GhiChu { get; set; }

    /// <summary>Lô bị cộng / trừ và hạn của lô (null: dòng ghi trước khi quản lý theo lô).</summary>
    public int? MaLo { get; set; }
    public DateTime? HanSuDungLo { get; set; }
}

public static class LoaiGiaoDichKho
{
    public const string NhapHang = "NhapHang";
    public const string XuatHuy = "XuatHuy";
    public const string TieuHaoTheoDon = "TieuHaoTheoDon";

    /// <summary>Trả lại kho khi hủy đơn đã bị trừ kho mà chưa pha (chủ quán Q4, P14).</summary>
    public const string HoanKhoHuyDon = "HoanKhoHuyDon";

    public static string Label(string? loai) => loai switch
    {
        NhapHang => "Nhập hàng",
        XuatHuy => "Xuất hủy",
        TieuHaoTheoDon => "Tiêu hao theo đơn",
        HoanKhoHuyDon => "Hoàn kho do hủy đơn",
        _ => loai ?? ""
    };

    public static string Color(string? loai) => loai switch
    {
        NhapHang => "green",
        XuatHuy => "red",
        HoanKhoHuyDon => "blue",
        _ => "yellow"
    };
}

/// <summary>Form thêm/sửa nguyên liệu.</summary>
public class NguyenLieuForm : IKiemTraTruong
{
    public int MaNguyenLieu { get; set; }

    [Required(ErrorMessage = "Nhập tên nguyên liệu.")]
    [StringLength(100, ErrorMessage = "Tên không được vượt quá 100 ký tự.")]
    public string TenNguyenLieu { get; set; } = "";

    [Required(ErrorMessage = "Nhập đơn vị tính.")]
    [StringLength(20, ErrorMessage = "Đơn vị không được vượt quá 20 ký tự.")]
    [KiemTraTruong]
    public string DonViTinh { get; set; } = "";

    /// <summary>LoaiHangKho — form Thêm phải tự chọn ("" = chưa chọn).</summary>
    [Required(ErrorMessage = "Chọn loại hàng.")]
    public string LoaiHang { get; set; } = "";

    /// <summary>Chỉ dùng khi thêm mới (tồn kho ban đầu).</summary>
    [Range(0, 9_999_999_999, ErrorMessage = "Tồn kho ban đầu không được âm.")]
    public decimal SoLuongTon { get; set; }

    /// <summary>Chỉ dùng khi thêm mới: hạn của tồn ban đầu, bắt buộc khi tồn ban đầu &gt; 0.</summary>
    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    [Range(0, 9_999_999_999, ErrorMessage = "Mức cảnh báo không được âm.")]
    public decimal MucCanhBaoToiThieu { get; set; } = 10;

    public bool DangSuDung { get; set; } = true;

    /// <summary>Đang thêm mới (form sửa không có ô tồn ban đầu / hạn).</summary>
    public bool IsNew { get; set; }

    /// <summary>Form Sửa: loại hàng + đơn vị lúc mở form — luật "phần" chỉ kiểm khi hai ô này đổi (cùng luật backend).</summary>
    public string? LoaiHangCu { get; set; }
    public string? DonViTinhCu { get; set; }

    public string? Loi(string truong) => truong switch
    {
        nameof(HanSuDung) when IsNew && SoLuongTon > 0 => HanSuDungKho.Loi(HanSuDung),
        // Tồn ban đầu = 0 thì không tạo lô nào — hạn sử dụng nhập ở lần Nhập kho đầu tiên
        nameof(HanSuDung) when IsNew && HanSuDung is not null => "Tồn kho ban đầu bằng 0 thì để trống hạn sử dụng (nhập hạn khi nhập kho).",
        nameof(DonViTinh) when LoaiHang == LoaiHangKho.PhaChe && LoaiHangKho.DonViMoHo(DonViTinh)
                               && (IsNew || LoaiHang != LoaiHangCu || DonViTinh.Trim() != DonViTinhCu) =>
            "Nguyên liệu pha chế phải tính theo đơn vị đo được (gam, ml, quả…), không dùng \"phần\".",
        _ => null,
    };
}

/// <summary>Kiểm tra ô hạn sử dụng (nhập kho / tồn ban đầu) — cùng luật backend: bắt buộc, không trước hôm nay.</summary>
public static class HanSuDungKho
{
    public static string? Loi(DateTime? han) =>
        han is null ? "Nhập hạn sử dụng."
        : han.Value.Date < DateTime.Today ? "Hạn sử dụng không được trước hôm nay."
        : null;
}

/// <summary>Form có ô bắt buộc / kiểm tra theo điều kiện của chính form (xem <see cref="KiemTraTruongAttribute"/>).</summary>
public interface IKiemTraTruong
{
    /// <summary>Lỗi của ô <paramref name="truong"/> (tên thuộc tính), null = hợp lệ.</summary>
    string? Loi(string truong);
}

/// <summary>
/// Kiểm tra ô theo điều kiện của form (<see cref="IKiemTraTruong.Loi"/>) ở mức ô, không phải IValidatableObject —
/// để lỗi hiện cùng lúc với lỗi [Required] của các ô khác ngay lần bấm Lưu đầu (kiểm tra mức form chỉ chạy khi mọi ô đã hợp lệ).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class KiemTraTruongAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        validationContext.ObjectInstance is IKiemTraTruong form && validationContext.MemberName is { } member
        && form.Loi(member) is { } loi
            ? new ValidationResult(loi, [member])
            : ValidationResult.Success;
}

/// <summary>Form tạo phiếu nhập kho (một lô mới, có hạn) / xuất hủy (từ một lô, có lý do).</summary>
public class GiaoDichKhoForm : IKiemTraTruong
{
    /// <summary>LoaiGiaoDichKho.NhapHang hoặc XuatHuy.</summary>
    public string Loai { get; set; } = LoaiGiaoDichKho.NhapHang;

    [Range(1, int.MaxValue, ErrorMessage = "Chọn nguyên liệu.")]
    public int MaNguyenLieu { get; set; }

    [Required(ErrorMessage = "Nhập số lượng.")]
    [Range(0.01, 9_999_999_999, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    public decimal? SoLuong { get; set; }

    /// <summary>Nhập kho: hạn sử dụng của lô mới.</summary>
    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    /// <summary>Xuất hủy: lô bị trừ (0 = chưa chọn).</summary>
    [KiemTraTruong]
    public int MaLo { get; set; }

    /// <summary>Nhập kho: ghi chú tùy chọn. Xuất hủy: lý do, bắt buộc.</summary>
    [StringLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    [KiemTraTruong]
    public string? GhiChu { get; set; }

    public bool XuatHuy => Loai == LoaiGiaoDichKho.XuatHuy;

    public string? Loi(string truong) => truong switch
    {
        nameof(HanSuDung) when !XuatHuy => HanSuDungKho.Loi(HanSuDung),
        nameof(MaLo) when XuatHuy && MaLo <= 0 => "Chọn lô.",
        nameof(GhiChu) when XuatHuy && string.IsNullOrWhiteSpace(GhiChu) => "Nhập lý do xuất hủy.",
        _ => null,
    };
}
