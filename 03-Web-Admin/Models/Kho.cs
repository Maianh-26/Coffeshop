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

    /// <summary>false = ngừng sử dụng (vẫn hiện trong bảng, Sửa để dùng lại).</summary>
    public bool DangSuDung { get; set; } = true;

    /// <summary><see cref="LoaiHangKho"/>: PHA_CHE | BAN_SAN.</summary>
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;

    /// <summary>Đơn vị của lượng trong công thức món / topping: kg → gam, lít → ml, còn lại = DonViTinh (backend tính).</summary>
    public string DonViCongThuc { get; set; } = "";

    // Ba trường dự báo dưới đây backend vẫn trả về (giữ để khớp DTO) nhưng giao diện KHÔNG dùng nữa:
    // dự báo theo trung bình 7 ngày không đáng tin khi quán đông bất thường, và quy tắc "còn ≤ 2 ngày" bị ẩn.
    // Tình trạng hiển thị dùng một quy tắc rõ ràng: TinhTrangKho.Of (phần dùng được so với mức cảnh báo).

    /// <summary>[Không dùng trên giao diện] Backend: tồn ≤ mức cảnh báo hoặc dự báo còn ≤ 2 ngày.</summary>
    public bool SapHet { get; set; }

    /// <summary>[Không dùng trên giao diện] Tiêu hao trung bình/ngày trong 7 ngày gần nhất.</summary>
    public decimal TieuHaoTrungBinhNgay { get; set; }

    /// <summary>[Không dùng trên giao diện] Dự báo số ngày còn dùng được.</summary>
    public decimal? SoNgayConLai { get; set; }

    /// <summary>Hạn sớm nhất của các lô còn hàng chưa hết hạn (null: không có lô nào có hạn).</summary>
    public DateTime? HanSuDungGanNhat { get; set; }

    /// <summary>Quá hạn: còn lại của các lô đã quá hạn — vẫn nằm trong kho nhưng không dùng để pha, cần xuất hủy.</summary>
    public decimal SoLuongHetHan { get; set; }

    /// <summary>
    /// Dùng được = Trong kho (<see cref="SoLuongTon"/>, tổng mọi lô) − Quá hạn: phần được pha / bán (quy trình kho N5).
    /// Lô chưa có hạn tính là dùng được, giống thủ tục trừ kho khi pha.
    /// </summary>
    public decimal DungDuoc => SoLuongTon - SoLuongHetHan;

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

}

/// <summary>
/// Đơn vị kho (quy trình kho 3.10, 10/12/2026): kho lưu và hiện cùng một đơn vị ở mọi nơi, tối đa 3 chữ số lẻ
/// (1 gam = 0,001 kg). Công thức món / topping ghi số nguyên theo đơn vị công thức (gam, ml) — NguyenLieu.DonViCongThuc.
/// </summary>
public static class DonViKho
{
    public static readonly string[] TatCa = ["kg", "lít", "cái", "quả"];

    public static bool QuaBaSoLe(decimal? soLuong) => soLuong is { } s && decimal.Round(s, 3) != s;

    public const string LoiBaSoLe = "Chỉ nhập tối đa 3 chữ số sau dấu phẩy.";
}

/// <summary>
/// Lô hàng (GET api/v1/nguyen-lieu/{id}/lo, chủ quán chốt 06/12/2026): mỗi lần nhập kho = một lô có hạn sử dụng.
/// Backend trả lô còn hàng theo thứ tự trừ kho khi pha (lô chưa có hạn trước, rồi hạn sớm nhất). HanSuDung null: lô cũ chưa có hạn.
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
/// Lô quá hạn vẫn nằm trong kho nhưng không được trừ khi pha — cần xuất hủy.
/// </summary>
public static class TinhTrangHan
{
    public const string HetHan = "HET_HAN";
    public const string SapHetHan = "SAP_HET_HAN";

    /// <summary>Nhãn ở bảng nguyên liệu (cả nguyên liệu) — null khi còn hạn.</summary>
    public static string? LabelNguyenLieu(string? tinhTrang) => tinhTrang switch
    {
        HetHan => "Có hàng quá hạn",
        SapHetHan => "Sắp hết hạn",
        _ => null
    };

    /// <summary>Nhãn của một lô — null khi còn hạn.</summary>
    public static string? LabelLo(string? tinhTrang) => tinhTrang switch
    {
        HetHan => "Quá hạn",
        SapHetHan => "Sắp hết hạn",
        _ => null
    };

    public static string Color(string? tinhTrang) => tinhTrang == HetHan ? "red" : "yellow";

    /// <summary>Lựa chọn của bộ lọc hạn sử dụng (sau "Tất cả hạn sử dụng").</summary>
    public static readonly string[] FilterOptions = [SapHetHan, HetHan];

    /// <summary>Hạn hiển thị: dd/MM/yyyy; lô chưa có hạn → "—".</summary>
    public static string Ngay(DateTime? han) => han?.ToString("dd/MM/yyyy") ?? "—";
}

/// <summary>
/// Tình trạng tồn kho hiển thị — MỘT nơi duy nhất cho quy tắc và chuỗi.
/// Quy tắc (giống các phần mềm bán hàng phổ biến: ngưỡng cố định do chủ quán đặt):
/// tính theo phần DÙNG ĐƯỢC (không tính hàng quá hạn — quy trình kho N5): ngừng sử dụng → "Ngừng sử dụng";
/// dùng được ≤ 0 → "Hết hàng"; ≤ mức cảnh báo → "Sắp hết"; còn lại → "Đủ dùng".
/// </summary>
public static class TinhTrangKho
{
    public const string DuDung = "DU_DUNG";
    public const string SapHet = "SAP_HET";
    public const string HetHang = "HET_HANG";
    public const string NgungSuDung = "NGUNG_SU_DUNG";

    /// <summary>Các lựa chọn của bộ lọc tình trạng tồn (nguyên liệu đang sử dụng) — quy trình 08/12/2026 bỏ "Cần nhập thêm".</summary>
    public static readonly string[] FilterOptions = [DuDung, SapHet, HetHang];

    /// <summary>Nguyên liệu có khớp lựa chọn của bộ lọc tình trạng không ("" = tất cả).</summary>
    public static bool Matches(NguyenLieu n, string filter) => filter == "" || Of(n) == filter;

    public static string Of(NguyenLieu n) =>
        !n.DangSuDung ? NgungSuDung
        : n.DungDuoc <= 0 ? HetHang
        : n.DungDuoc <= n.MucCanhBaoToiThieu ? SapHet
        : DuDung;

    public static string Label(string tinhTrang) => tinhTrang switch
    {
        DuDung => "Đủ dùng",
        SapHet => "Sắp hết",
        HetHang => "Hết hàng",
        NgungSuDung => "Ngừng sử dụng",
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

/// <summary>POST api/v1/nguyen-lieu — web luôn tạo nguyên liệu pha chế, tồn 0 (hàng vào kho bằng phiếu Nhập hàng).</summary>
public class NguyenLieuRequest
{
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;
    /// <summary>Web luôn gửi 0 / null (khớp DTO backend).</summary>
    public decimal SoLuongTon { get; set; }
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

/// <summary>POST api/v1/nguyen-lieu/{id}/xuat-huy — không chọn lô (trừ phần quá hạn trước, rồi hạn gần trước), bắt buộc lý do (ghiChu).</summary>
public class XuatHuyRequest
{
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

    [Required(ErrorMessage = "Chọn đơn vị tính.")]
    [KiemTraTruong]
    public string DonViTinh { get; set; } = "";

    /// <summary>LoaiHangKho: Thêm luôn là nguyên liệu pha chế (hàng bán sẵn tự tạo theo món bánh); Sửa giữ nguyên loại.</summary>
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;

    [Range(0, 999_999_999, ErrorMessage = "Mức cảnh báo không được âm.")]
    [KiemTraTruong]
    public decimal MucCanhBaoToiThieu { get; set; }

    public bool DangSuDung { get; set; } = true;

    /// <summary>Đang thêm mới (hàng vào kho chỉ bằng phiếu Nhập hàng — form không có ô tồn / hạn).</summary>
    public bool IsNew { get; set; }

    /// <summary>
    /// Form Sửa: khóa ô Đơn vị tính khi còn hàng trong kho (quy trình kho N6). Đã hết hàng nhưng có lịch sử kho thì web
    /// không biết — backend trả 409 khi lưu.
    /// </summary>
    public bool KhoaDonVi { get; set; }

    /// <summary>Form Sửa: các lô còn hàng, sửa được "Hết hạn ngày".</summary>
    public List<LoSua> Lots { get; set; } = [];

    public string? Loi(string truong) => truong switch
    {
        nameof(DonViTinh) when DonViTinh.Length > 0 && !DonViKho.TatCa.Contains(DonViTinh) => "Chọn đơn vị tính.",
        nameof(MucCanhBaoToiThieu) when DonViKho.QuaBaSoLe(MucCanhBaoToiThieu) => DonViKho.LoiBaSoLe,
        _ => null,
    };
}

/// <summary>Một lô trong form Sửa nguyên liệu: chỉ "Hết hạn ngày" sửa được (gửi PATCH nguyen-lieu/{id}/lo/{maLo} khi đổi).</summary>
public class LoSua
{
    public int MaLo { get; set; }
    public DateTime NgayNhap { get; set; }
    public DateTime? HanCu { get; set; }
    public DateTime? HanSuDung { get; set; }
    public decimal SoLuongCon { get; set; }
    public string? TinhTrangHan { get; set; }

    public bool DaDoi => HanSuDung?.Date != HanCu?.Date && HanSuDung is not null;

    /// <summary>Lỗi của ô hạn (null = hợp lệ): không bỏ trống lô đã có hạn, không trước ngày nhập (cùng luật backend).</summary>
    public string? Loi =>
        HanSuDung is null ? (HanCu is null ? null : $"Nhập hết hạn ngày của hàng nhập {NgayNhap:dd/MM/yyyy}.")
        : HanSuDung.Value.Date < NgayNhap.Date ? $"Hết hạn ngày của hàng nhập {NgayNhap:dd/MM/yyyy} không được trước ngày nhập."
        : null;
}

/// <summary>PATCH api/v1/nguyen-lieu/{id}/lo/{maLo}: sửa hạn sử dụng của một lô.</summary>
public class LoCapNhatRequest
{
    public DateTime? HanSuDung { get; set; }
}

/// <summary>Kiểm tra ô hạn sử dụng (phiếu nhập kho) — cùng luật backend: bắt buộc, không trước hôm nay.</summary>
public static class HanSuDungKho
{
    public static string? Loi(DateTime? han) =>
        han is null ? "Nhập hết hạn ngày."
        : han.Value.Date < DateTime.Today ? "Hết hạn ngày không được trước hôm nay."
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

/// <summary>Form tạo phiếu nhập kho (một lô mới, có hạn) / xuất hủy (không chọn lô, có lý do).</summary>
public class GiaoDichKhoForm : IKiemTraTruong
{
    /// <summary>LoaiGiaoDichKho.NhapHang hoặc XuatHuy.</summary>
    public string Loai { get; set; } = LoaiGiaoDichKho.NhapHang;

    [Range(1, int.MaxValue, ErrorMessage = "Chọn nguyên liệu.")]
    public int MaNguyenLieu { get; set; }

    [Required(ErrorMessage = "Nhập số lượng.")]
    [Range(0.001, 999_999_999, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    [KiemTraTruong]
    public decimal? SoLuong { get; set; }

    /// <summary>Nhập kho: hạn sử dụng của lô mới.</summary>
    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    /// <summary>Nhập kho: ghi chú tùy chọn. Xuất hủy: lý do, bắt buộc.</summary>
    [StringLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    [KiemTraTruong]
    public string? GhiChu { get; set; }

    public bool XuatHuy => Loai == LoaiGiaoDichKho.XuatHuy;

    public string? Loi(string truong) => truong switch
    {
        nameof(HanSuDung) when !XuatHuy => HanSuDungKho.Loi(HanSuDung),
        nameof(SoLuong) when DonViKho.QuaBaSoLe(SoLuong) => DonViKho.LoiBaSoLe,
        nameof(GhiChu) when XuatHuy && string.IsNullOrWhiteSpace(GhiChu) => "Nhập lý do xuất hủy.",
        _ => null,
    };
}
