using System.Globalization;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Định dạng tiền / số kiểu Việt Nam dùng chung cho mọi trang (gọi thẳng <c>Money(…)</c> nhờ using static).</summary>
public static class DinhDang
{
    public static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>"29.000 đ"</summary>
    public static string Money(decimal value) => value.ToString("N0", Vi) + " đ";
}
