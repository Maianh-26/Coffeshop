using Microsoft.Extensions.Configuration;

namespace CoffeeShop.Admin.Models;

/// <summary>
/// Thông tin quán in trên hóa đơn (trang Đơn hàng) và đầu file Excel (Services/ReportExporter) —
/// chỉnh trong wwwroot/appsettings.json, mục "Receipt".
/// </summary>
public sealed class ThongTinQuan(IConfiguration config)
{
    public string Ten => config["Receipt:ShopName"] is { Length: > 0 } ten ? ten : "COFFEE SHOP";
    public string? DiaChi => config["Receipt:Address"];
    public string? DienThoai => config["Receipt:Phone"];

    /// <summary>Dòng cuối hóa đơn.</summary>
    public string? LoiCamOn => config["Receipt:FooterNote"];

    /// <summary>Khổ giấy hóa đơn: 80 (K80, mặc định) hoặc 58 (K58). Giá trị khác → 80.</summary>
    public int KhoGiayMm => config.GetValue("Receipt:PaperWidthMm", 80) == 58 ? 58 : 80;
}
