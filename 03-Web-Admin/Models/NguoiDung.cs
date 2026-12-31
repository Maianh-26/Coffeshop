using System.ComponentModel.DataAnnotations;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Models;

// Đăng nhập và tài khoản — api/v1/auth/*, api/v1/nguoi-dung

public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";

    /// <summary>"QuanLy" | "NhanVien" (Utilities/Roles).</summary>
    public string VaiTro { get; set; } = "";

    /// <summary>false = bị khóa.</summary>
    public bool TrangThai { get; set; } = true;
}

/// <summary>Form trang Đăng nhập.</summary>
public class LoginForm
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = "";
}

/// <summary>Kết quả đăng nhập: vai trò khi thành công, câu lỗi khi thất bại.</summary>
public sealed record LoginResult(bool Success, string? Role, string? Message);

/// <summary>POST api/v1/auth/dang-nhap</summary>
public class DangNhapRequest
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";
}

public class DangNhapResponse
{
    public string Token { get; set; } = "";
    public NguoiDung NguoiDung { get; set; } = new();
}

/// <summary>POST api/v1/nguoi-dung</summary>
public class NguoiDungTaoRequest
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string HoTen { get; set; } = "";

    /// <summary>Web không có ô email nên luôn gửi null.</summary>
    public string? Email { get; set; }

    public string VaiTro { get; set; } = Roles.Staff;
}

/// <summary>PATCH api/v1/nguoi-dung/{id}: trường null thì backend giữ nguyên.</summary>
public class NguoiDungCapNhatRequest
{
    public string? HoTen { get; set; }
    public string? Email { get; set; }
    public string? VaiTro { get; set; }
    public bool? TrangThai { get; set; }
    public string? MatKhauMoi { get; set; }
}

/// <summary>Form thêm / sửa tài khoản.</summary>
public class NguoiDungForm : IKiemTraTruong
{
    public int MaNguoiDung { get; set; }

    /// <summary>true = đang thêm mới → bắt buộc nhập mật khẩu.</summary>
    public bool IsNew { get; set; }

    [Required(ErrorMessage = "Nhập tên đăng nhập.")]
    [RegularExpression("^[a-zA-Z0-9_.]{3,50}$",
        ErrorMessage = "Tên đăng nhập 3–50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới.")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
    public string HoTen { get; set; } = "";

    public bool TrangThai { get; set; } = true;

    /// <summary>Khi sửa, để trống = giữ mật khẩu cũ.</summary>
    [KiemTraTruong]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu từ 6 đến 100 ký tự.")]
    public string? MatKhau { get; set; }

    [KiemTraTruong]
    public string? NhapLaiMatKhau { get; set; }

    public string? Loi(string truong) => truong switch
    {
        nameof(MatKhau) when IsNew && string.IsNullOrEmpty(MatKhau) => "Nhập mật khẩu (tối thiểu 6 ký tự).",
        nameof(MatKhau) when !string.IsNullOrEmpty(MatKhau) && string.IsNullOrWhiteSpace(MatKhau) => "Mật khẩu không được toàn dấu cách.",
        nameof(NhapLaiMatKhau) when (MatKhau ?? "") != (NhapLaiMatKhau ?? "") =>
            "Hai ô mật khẩu chưa giống nhau — gõ lại cho khớp.",
        _ => null
    };
}
