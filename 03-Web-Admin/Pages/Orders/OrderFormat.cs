using System.Globalization;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>Định dạng tiền / số kiểu Việt Nam dùng chung cho các phần của trang Đơn hàng.</summary>
public static class OrderFormat
{
    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>"29.000 đ"</summary>
    public static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    /// <summary>"29.000" / "0,5" — số trên hóa đơn và cảnh báo kho.</summary>
    public static string Number(decimal value) => value.ToString("#,##0.##", Vi);
}
