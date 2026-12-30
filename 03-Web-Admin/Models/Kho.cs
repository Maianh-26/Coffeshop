using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Models;

// Kho nguyên liệu — api/v1/nguyen-lieu, api/v1/lich-su-kho

public class NguyenLieu
{
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal SoLuongTon { get; set; }
    public decimal MucCanhBaoToiThieu { get; set; }

    /// <summary>false = ngừng sử dụng.</summary>
    public bool DangSuDung { get; set; } = true;

    /// <summary>Một trong <see cref="LoaiHangKho"/>.</summary>
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;

    /// <summary>Đơn vị ghi trong công thức: kg → gam, lít → ml, còn lại giống đơn vị kho.</summary>
    public string DonViCongThuc { get; set; } = "";

    /// <summary>null = hết hàng hoặc chưa có hạn.</summary>
    public DateTime? HanSuDung { get; set; }

    /// <summary>Giá vốn 1 đơn vị kho, bình quân sau mỗi lần nhập. null = thiếu giá nhập.</summary>
    public decimal? DonGiaNhap { get; set; }

    /// <summary>Phần đã quá hạn: còn trong kho nhưng không dùng được, cần xuất hủy.</summary>
    public decimal SoLuongHetHan { get; set; }

    /// <summary>Một trong <see cref="TinhTrangHan"/>, null = còn hạn.</summary>
    public string? TinhTrangHan { get; set; }

    public decimal DungDuoc => SoLuongTon - SoLuongHetHan;

    public string TinhTrang => TinhTrangKho.Of(this);
}

/// <summary>Loại hàng trong kho: nguyên liệu dùng trong công thức, hoặc hàng bán sẵn (bánh) đếm theo cái.</summary>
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
}

/// <summary>Đơn vị kho và giới hạn số lượng (giống backend).</summary>
public static class DonViKho
{
    public static readonly string[] TatCa = ["kg", "lít", "cái", "quả"];

    /// <summary>Đơn vị của lượng cho 1 phần topping: gam (kho tính kg), ml (kho tính lít).</summary>
    public static readonly string[] Topping = ["gam", "ml"];

    /// <summary>Lượng lớn nhất của một dòng công thức / một phần topping (gam, ml).</summary>
    public const decimal LuongToiDa = 99_999_999m;

    public const string LoiBaSoLe = "Chỉ nhập tối đa 3 chữ số sau dấu phẩy.";
    public const decimal SoToiDa = 999_999_999m;
    public const string SoToiDaHienThi = "999.999.999";

    public static bool QuaBaSoLe(decimal? soLuong) => soLuong is { } s && decimal.Round(s, 3) != s;

    public const string LoiSoNguyen = "Chỉ nhập số nguyên.";

    /// <summary>Hàng tính theo cái (bánh) chỉ có số nguyên.</summary>
    public static bool LeCai(string? donViTinh, decimal? soLuong) => donViTinh == "cái" && soLuong is { } s && s % 1 != 0;

    /// <summary>Bước tăng giảm của ô nhập số lượng.</summary>
    public static string BuocNhap(string? donViTinh) => donViTinh == "cái" ? "1" : "0.001";
}

/// <summary>Tình trạng hạn sử dụng (backend tính, sắp hết hạn = còn ≤ 3 ngày).</summary>
public static class TinhTrangHan
{
    public const string HetHan = "HET_HAN";
    public const string SapHetHan = "SAP_HET_HAN";

    public static readonly string[] FilterOptions = [SapHetHan, HetHan];

    /// <summary>null khi còn hạn.</summary>
    public static string? LabelNguyenLieu(string? tinhTrang) => tinhTrang switch
    {
        HetHan => "Có hàng quá hạn",
        SapHetHan => "Sắp hết hạn",
        _ => null
    };

    public static string Color(string? tinhTrang) => tinhTrang == HetHan ? "red" : "yellow";

    public static string Ngay(DateTime? han) => han?.ToString("dd/MM/yyyy") ?? "—";
}

/// <summary>Tình trạng tồn kho, tính trên phần còn dùng được so với mức cảnh báo.</summary>
public static class TinhTrangKho
{
    public const string DuDung = "DU_DUNG";
    public const string SapHet = "SAP_HET";
    public const string HetHang = "HET_HANG";
    public const string NgungSuDung = "NGUNG_SU_DUNG";

    public static readonly string[] FilterOptions = [DuDung, SapHet, HetHang];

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

    public static string Color(string tinhTrang) => tinhTrang switch
    {
        DuDung => "green",
        SapHet => "yellow",
        HetHang => "red",
        _ => "gray"
    };
}

/// <summary>Lựa chọn của ô lọc trạng thái sử dụng ở trang Kho ("" = tất cả).</summary>
public static class LocSuDung
{
    public const string TatCa = "";
    public const string DangSuDung = "active";
    public const string NgungSuDung = "stopped";

    public static readonly string[] Options = [TatCa, DangSuDung, NgungSuDung];

    public static string Label(string loc) => loc switch
    {
        DangSuDung => "Đang sử dụng",
        NgungSuDung => "Ngừng sử dụng",
        _ => "Tất cả trạng thái"
    };
}

/// <summary>POST api/v1/nguyen-lieu. Nguyên liệu mới luôn có tồn 0, hàng vào kho bằng phiếu Nhập hàng.</summary>
public class NguyenLieuRequest
{
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public string LoaiHang { get; set; } = LoaiHangKho.PhaChe;
    public decimal SoLuongTon { get; set; }
    public DateTime? HanSuDung { get; set; }
    public decimal MucCanhBaoToiThieu { get; set; } = 10;
    public bool DangSuDung { get; set; } = true;
}

/// <summary>PATCH api/v1/nguyen-lieu/{id}: trường null thì backend giữ nguyên.</summary>
public class NguyenLieuCapNhatRequest
{
    public string? TenNguyenLieu { get; set; }
    public string? DonViTinh { get; set; }
    public string? LoaiHang { get; set; }
    public decimal? MucCanhBaoToiThieu { get; set; }
    public bool? DangSuDung { get; set; }
    public DateTime? HanSuDung { get; set; }
    public string? LyDoSuaHan { get; set; }
}

/// <summary>POST api/v1/nguyen-lieu/{id}/nhap-kho. GiaNhap = tổng tiền của cả phiếu.</summary>
public class NhapKhoRequest
{
    public decimal? SoLuong { get; set; }
    public decimal? GiaNhap { get; set; }
    public DateTime? HanSuDung { get; set; }
    public string? GhiChu { get; set; }
}

/// <summary>POST api/v1/nguyen-lieu/{id}/xuat-huy. GhiChu = lý do, bắt buộc.</summary>
public class XuatHuyRequest
{
    public decimal? SoLuong { get; set; }
    public string GhiChu { get; set; } = "";
}

/// <summary>PUT api/v1/lich-su-kho/{id}: số đúng của phiếu. GiaNhap chỉ có ở phiếu nhập, HanSuDung chỉ khi đổi nguyên liệu.</summary>
public class SuaPhieuKhoRequest
{
    public int MaNguyenLieu { get; set; }
    public decimal? SoLuong { get; set; }
    public decimal? GiaNhap { get; set; }
    public DateTime? HanSuDung { get; set; }
    public string LyDo { get; set; } = "";
}

public class LichSuKho
{
    public int MaLichSu { get; set; }
    public int MaNguyenLieu { get; set; }
    public string TenNguyenLieu { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public int? MaDonHang { get; set; }

    /// <summary>Một trong <see cref="LoaiGiaoDichKho"/>.</summary>
    public string LoaiGiaoDich { get; set; } = "";

    /// <summary>Dương khi nhập, âm khi xuất / tiêu hao.</summary>
    public decimal SoLuongThayDoi { get; set; }

    /// <summary>Tiền của giao dịch. null = thiếu giá nhập.</summary>
    public decimal? ThanhTien { get; set; }

    public DateTime ThoiGian { get; set; }
    public string? GhiChu { get; set; }
}

/// <summary>Loại giao dịch kho: chữ và màu.</summary>
public static class LoaiGiaoDichKho
{
    public const string NhapHang = "NhapHang";
    public const string XuatHuy = "XuatHuy";
    public const string TieuHaoTheoDon = "TieuHaoTheoDon";
    public const string HoanKhoHuyDon = "HoanKhoHuyDon";
    public const string SuaPhieu = "SuaPhieu";
    public const string SuaHan = "SuaHan";

    /// <summary>Dòng lưu vết: không có lượng và tiền, nội dung ở ghi chú.</summary>
    public static bool LuuVet(string? loai) => loai is SuaPhieu or SuaHan;

    public static string Label(string? loai) => loai switch
    {
        NhapHang => "Nhập hàng",
        XuatHuy => "Xuất hủy",
        TieuHaoTheoDon => "Tiêu hao theo đơn",
        HoanKhoHuyDon => "Hoàn kho do hủy đơn",
        SuaPhieu => "Sửa phiếu",
        SuaHan => "Sửa hạn sử dụng",
        _ => loai ?? ""
    };

    public static string Color(string? loai) => loai switch
    {
        NhapHang => "green",
        XuatHuy => "red",
        HoanKhoHuyDon => "blue",
        SuaPhieu or SuaHan => "gray",
        _ => "yellow"
    };
}

/// <summary>Form thêm / sửa nguyên liệu.</summary>
public class NguyenLieuForm : IKiemTraTruong
{
    public int MaNguyenLieu { get; set; }

    [Required(ErrorMessage = "Nhập tên nguyên liệu.")]
    [StringLength(100, ErrorMessage = "Tên không được vượt quá 100 ký tự.")]
    public string TenNguyenLieu { get; set; } = "";

    [Required(ErrorMessage = "Chọn đơn vị tính.")]
    [KiemTraTruong]
    public string DonViTinh { get; set; } = "";

    [KiemTraTruong]
    public decimal MucCanhBaoToiThieu { get; set; }

    public bool DangSuDung { get; set; } = true;

    /// <summary>Form Sửa: còn hàng thì khóa đơn vị tính và hiện ô "Hết hạn ngày".</summary>
    public bool CoHang { get; set; }

    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    /// <summary>Ngày hết hạn đang lưu.</summary>
    public DateTime? HanCu { get; set; }

    /// <summary>Hạn gửi đi: null = không đổi.</summary>
    public DateTime? HanSuDungDaDoi => CoHang && HanSuDung?.Date != HanCu?.Date ? HanSuDung?.Date : null;

    /// <summary>Đổi một ngày hết hạn đã có → phải ghi lý do; điền ngày lần đầu thì không.</summary>
    public bool CanLyDo => HanCu is not null && HanSuDungDaDoi is not null;

    [StringLength(100, ErrorMessage = "Lý do không được vượt quá 100 ký tự.")]
    [KiemTraTruong]
    public string? LyDoSuaHan { get; set; }

    public string? Loi(string truong) => truong switch
    {
        nameof(HanSuDung) when CoHang && HanCu is not null && HanSuDung is null => "Nhập hết hạn ngày.",
        nameof(LyDoSuaHan) when CanLyDo && string.IsNullOrWhiteSpace(LyDoSuaHan) => "Nhập lý do sửa ngày hết hạn.",
        nameof(DonViTinh) when DonViTinh.Length > 0 && !DonViKho.TatCa.Contains(DonViTinh) => "Chọn đơn vị tính.",
        nameof(MucCanhBaoToiThieu) when MucCanhBaoToiThieu < 0 => "Mức cảnh báo không được âm.",
        nameof(MucCanhBaoToiThieu) when DonViKho.LeCai(DonViTinh, MucCanhBaoToiThieu) => DonViKho.LoiSoNguyen,
        nameof(MucCanhBaoToiThieu) when DonViKho.QuaBaSoLe(MucCanhBaoToiThieu) => DonViKho.LoiBaSoLe,
        nameof(MucCanhBaoToiThieu) when MucCanhBaoToiThieu > DonViKho.SoToiDa => $"Mức cảnh báo tối đa {DonViKho.SoToiDaHienThi}.",
        _ => null
    };
}

/// <summary>Form sửa phiếu nhập hàng / xuất hủy đã lưu.</summary>
public class SuaPhieuKhoForm : IKiemTraTruong
{
    /// <summary>Phiếu đang sửa, số đang lưu.</summary>
    [JsonIgnore]
    public LichSuKho Phieu { get; init; } = new();

    public int MaNguyenLieu { get; set; }

    /// <summary>Đơn vị tính của nguyên liệu đang chọn.</summary>
    [JsonIgnore]
    public string DonViTinh { get; set; } = "";

    /// <summary>Luôn dương, kể cả xuất hủy. 0 = phiếu gõ thừa.</summary>
    [Required(ErrorMessage = "Nhập số lượng.")]
    [KiemTraTruong]
    public decimal? SoLuong { get; set; }

    [KiemTraTruong]
    public decimal? GiaNhap { get; set; }

    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    [Required(ErrorMessage = "Nhập lý do sửa.")]
    [StringLength(100, ErrorMessage = "Lý do không được vượt quá 100 ký tự.")]
    public string LyDo { get; set; } = "";

    public bool NhapHang => Phieu.LoaiGiaoDich == LoaiGiaoDichKho.NhapHang;
    public bool DoiNguyenLieu => MaNguyenLieu != Phieu.MaNguyenLieu;
    public bool CoTien => NhapHang && SoLuong != 0;
    public bool CoHan => NhapHang && DoiNguyenLieu;

    public bool DaDoi => DoiNguyenLieu || SoLuong != Math.Abs(Phieu.SoLuongThayDoi) || (CoTien && GiaNhap != Phieu.ThanhTien);

    public string? Loi(string truong) => truong switch
    {
        nameof(SoLuong) when SoLuong < 0 => "Số lượng không được âm.",
        nameof(SoLuong) when SoLuong == 0 && DoiNguyenLieu => "Đổi nguyên liệu thì số lượng phải lớn hơn 0.",
        nameof(SoLuong) when DonViKho.LeCai(DonViTinh, SoLuong) => DonViKho.LoiSoNguyen,
        nameof(SoLuong) when DonViKho.QuaBaSoLe(SoLuong) => DonViKho.LoiBaSoLe,
        nameof(SoLuong) when SoLuong > DonViKho.SoToiDa => $"Số lượng tối đa {DonViKho.SoToiDaHienThi}.",
        nameof(GiaNhap) when CoTien => GiaoDichKhoForm.LoiGiaNhap(GiaNhap),
        nameof(HanSuDung) when CoHan && HanSuDung is null => "Nhập hết hạn ngày.",
        nameof(HanSuDung) when CoHan && HanSuDung?.Date < Phieu.ThoiGian.Date => "Hết hạn ngày không được trước ngày của phiếu.",
        _ => null
    };
}

/// <summary>Form phiếu nhập hàng / xuất hủy.</summary>
public class GiaoDichKhoForm : IKiemTraTruong
{
    /// <summary>Mã của phiếu đang mở: mất mạng rồi bấm lưu lại vẫn là mã này nên kho không cộng / trừ hai lần.</summary>
    public string MaGui { get; } = Guid.NewGuid().ToString("N");

    /// <summary>LoaiGiaoDichKho.NhapHang hoặc XuatHuy.</summary>
    public string Loai { get; set; } = LoaiGiaoDichKho.NhapHang;

    [Range(1, int.MaxValue, ErrorMessage = "Chọn nguyên liệu.")]
    public int MaNguyenLieu { get; set; }

    /// <summary>Hàng đang chọn (đơn vị tính, số trong kho); không phải dữ liệu người dùng nhập.</summary>
    [JsonIgnore]
    public NguyenLieu? Hang { get; set; }

    [Required(ErrorMessage = "Nhập số lượng.")]
    [KiemTraTruong]
    public decimal? SoLuong { get; set; }

    /// <summary>Chỉ có ở phiếu nhập.</summary>
    [KiemTraTruong]
    public DateTime? HanSuDung { get; set; }

    /// <summary>Chỉ có ở phiếu nhập: tổng tiền của cả phiếu.</summary>
    [KiemTraTruong]
    public decimal? GiaNhap { get; set; }

    /// <summary>Phiếu nhập: ghi chú tùy chọn. Xuất hủy: lý do, bắt buộc.</summary>
    [StringLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    [KiemTraTruong]
    public string? GhiChu { get; set; }

    public bool XuatHuy => Loai == LoaiGiaoDichKho.XuatHuy;

    public static string? LoiGiaNhap(decimal? gia) => gia switch
    {
        null => "Nhập tổng tiền nhập.",
        <= 0 => "Tổng tiền nhập phải lớn hơn 0.",
        > 9_999_999_999 => "Tổng tiền nhập tối đa 9.999.999.999 đ.",
        _ when gia % 1 != 0 => "Tổng tiền nhập là số tiền nguyên (đồng).",
        _ => null
    };

    public string? Loi(string truong) => truong switch
    {
        nameof(HanSuDung) when !XuatHuy && HanSuDung is null => "Nhập hết hạn ngày.",
        nameof(HanSuDung) when !XuatHuy && HanSuDung?.Date < GioViet.Today => "Hết hạn ngày không được trước hôm nay.",
        nameof(GiaNhap) when !XuatHuy => LoiGiaNhap(GiaNhap),
        nameof(SoLuong) when SoLuong <= 0 => "Số lượng phải lớn hơn 0.",
        // Tồn lẻ nhập từ trước vẫn xuất hủy hết được
        nameof(SoLuong) when DonViKho.LeCai(Hang?.DonViTinh, SoLuong) && !(XuatHuy && SoLuong == Hang?.SoLuongTon) => DonViKho.LoiSoNguyen,
        nameof(SoLuong) when DonViKho.QuaBaSoLe(SoLuong) => DonViKho.LoiBaSoLe,
        nameof(SoLuong) when SoLuong > DonViKho.SoToiDa => $"Số lượng tối đa {DonViKho.SoToiDaHienThi}.",
        nameof(GhiChu) when XuatHuy && string.IsNullOrWhiteSpace(GhiChu) => "Nhập lý do xuất hủy.",
        _ => null
    };
}
