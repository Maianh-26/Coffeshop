using System.Security.Claims;
using Microsoft.AspNetCore.Components;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Vai trò người dùng — MỘT nơi duy nhất cho chuỗi vai trò, nhãn hiển thị và trang chính,
/// để không lệch chữ giữa các trang. Chuỗi phải khớp từng ký tự với backend
/// (trường "vaiTro" của api/v1/auth/dang-nhap, auth/toi, nguoi-dung).
/// </summary>
public static class Roles
{
    /// <summary>Chủ quán — toàn quyền (hiển thị "Quản lý").</summary>
    public const string Admin = "QuanLy";

    /// <summary>Nhân viên — trang Đơn hàng, trang Món (chỉ xem).</summary>
    public const string Staff = "NhanVien";

    /// <summary>Nhãn tiếng Việt hiển thị cho vai trò.</summary>
    public static string Label(string? role) => role switch
    {
        Admin => "Quản lý",
        Staff => "Nhân viên",
        _ => role ?? ""
    };

    public static string Label(ClaimsPrincipal user) => user.IsInRole(Admin) ? Label(Admin) : Label(Staff);

    /// <summary>Trang chính theo vai trò: chủ quán → Tổng quan, nhân viên → Đơn hàng.</summary>
    public static string HomeUrl(ClaimsPrincipal user) => user.IsInRole(Admin) ? "" : TrangQuanTri.DonHang;

    /// <summary>
    /// Trang mở sau khi đăng nhập. <paramref name="safeReturnUrl"/> là đường dẫn nội bộ đã kiểm tra an toàn ("" = không có).
    /// Chủ quán: về đúng trang định mở (hoặc Tổng quan). Nhân viên: chỉ về trang được phép, không thì Đơn hàng.
    /// </summary>
    public static string AfterLogin(string safeReturnUrl, bool isAdmin)
    {
        if (isAdmin) return safeReturnUrl;

        string page = TrangQuanTri.BoQuery(safeReturnUrl);
        return TrangQuanTri.TatCa.Any(t => t.NhanVien && page.Equals(t.Url, StringComparison.OrdinalIgnoreCase))
            ? safeReturnUrl
            : TrangQuanTri.DonHang;
    }
}

/// <summary>
/// Các trang quản trị, theo thứ tự trên menu — MỘT nơi cho đường dẫn, tên (menu và tiêu đề), biểu tượng và quyền xem.
/// Thêm trang: thêm một dòng ở <see cref="TatCa"/> và đặt [Authorize(Roles = …)] ở trang cho khớp cột NhanVien.
/// </summary>
/// <param name="Url">Đường dẫn sau tên miền ("" = Tổng quan).</param>
/// <param name="Icon">Bootstrap Icons.</param>
/// <param name="NhanVien">true = nhân viên cũng mở được.</param>
public sealed record TrangQuanTri(string Url, string Ten, string Icon, bool NhanVien = false)
{
    public const string DonHang = "orders";

    public static readonly TrangQuanTri[] TatCa =
    [
        new("", "Tổng quan", "bi-house"),
        new(DonHang, "Đơn hàng", "bi-receipt", NhanVien: true),
        new("products", "Món", "bi-cup-hot", NhanVien: true),   // nhân viên chỉ xem món và công thức lúc pha chế
        new("inventory", "Kho nguyên liệu", "bi-box-seam"),
        new("promotions", "Khuyến mãi", "bi-tag"),
        new("accounts", "Tài khoản", "bi-person")
    ];

    /// <summary>Người này được mở trang không: chủ quán mở mọi trang.</summary>
    public bool ChoPhep(ClaimsPrincipal user) => NhanVien || user.IsInRole(Roles.Admin);

    /// <summary>Đường dẫn của trang đang mở, không kèm query ("orders", "" = Tổng quan).</summary>
    public static string DangMo(NavigationManager navigation) =>
        BoQuery(navigation.ToBaseRelativePath(navigation.Uri));

    /// <summary>Bỏ ?query, #neo và dấu / hai đầu.</summary>
    public static string BoQuery(string duongDan) => duongDan.Split('?', '#')[0].Trim('/');
}
