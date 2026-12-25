using System.Security.Claims;
using Microsoft.AspNetCore.Components;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Vai trò người dùng: chuỗi của backend (trường "vaiTro"), nhãn hiển thị và trang chính.</summary>
public static class Roles
{
    /// <summary>Chủ quán — toàn quyền.</summary>
    public const string Admin = "QuanLy";

    /// <summary>Nhân viên — trang Đơn hàng và trang Món (chỉ xem).</summary>
    public const string Staff = "NhanVien";

    public static string Label(string? role) => role switch
    {
        Admin => "Quản lý",
        Staff => "Nhân viên",
        _ => role ?? ""
    };

    public static string Label(ClaimsPrincipal user) => Label(user.IsInRole(Admin) ? Admin : Staff);

    /// <summary>Trang chính: chủ quán → Tổng quan, nhân viên → Đơn hàng.</summary>
    public static string HomeUrl(ClaimsPrincipal user) => user.IsInRole(Admin) ? "" : TrangQuanTri.DonHang;

    /// <summary>Trang mở sau khi đăng nhập: trang định mở nếu được phép, không thì trang chính.</summary>
    /// <param name="safeReturnUrl">Đường dẫn nội bộ đã kiểm tra an toàn, "" = không có.</param>
    public static string AfterLogin(string safeReturnUrl, bool isAdmin)
    {
        string page = TrangQuanTri.BoQuery(safeReturnUrl);
        bool choPhep = isAdmin
            || TrangQuanTri.TatCa.Any(t => t.NhanVien && page.Equals(t.Url, StringComparison.OrdinalIgnoreCase));

        return choPhep ? safeReturnUrl : TrangQuanTri.DonHang;
    }
}

/// <summary>
/// Các trang quản trị theo thứ tự trên menu — một nơi cho đường dẫn, tên, biểu tượng và quyền xem.
/// Thêm trang: thêm một dòng ở <see cref="TatCa"/> và đặt [Authorize(Roles = …)] ở trang.
/// </summary>
/// <param name="NhanVien">true = nhân viên cũng mở được.</param>
public sealed record TrangQuanTri(string Url, string Ten, string Icon, bool NhanVien = false)
{
    public const string DonHang = "orders";

    public static readonly TrangQuanTri[] TatCa =
    [
        new("", "Tổng quan", "bi-house"),
        new(DonHang, "Đơn hàng", "bi-receipt", NhanVien: true),
        new("products", "Món", "bi-cup-hot", NhanVien: true),
        new("inventory", "Kho nguyên liệu", "bi-box-seam"),
        new("promotions", "Khuyến mãi", "bi-tag"),
        new("accounts", "Tài khoản", "bi-person")
    ];

    public bool ChoPhep(ClaimsPrincipal user) => NhanVien || user.IsInRole(Roles.Admin);

    /// <summary>Đường dẫn của trang đang mở ("orders", "" = Tổng quan).</summary>
    public static string DangMo(NavigationManager navigation) =>
        BoQuery(navigation.ToBaseRelativePath(navigation.Uri));

    /// <summary>Bỏ ?query, #neo và dấu / hai đầu.</summary>
    public static string BoQuery(string duongDan) => duongDan.Split('?', '#')[0].Trim('/');
}
