namespace CoffeeShop.Admin.Models;

/// <summary>Thông tin quán trên hóa đơn và file Excel — mục "Receipt" trong wwwroot/appsettings.json.</summary>
public sealed class ThongTinQuan(IConfiguration config)
{
    public string Ten => config["Receipt:ShopName"] is { Length: > 0 } ten ? ten : "COFFEE SHOP";
    public string? DiaChi => config["Receipt:Address"];
    public string? DienThoai => config["Receipt:Phone"];
    public string? LoiCamOn => config["Receipt:FooterNote"];

    /// <summary>Khổ giấy hóa đơn: 58 hoặc 80 (mặc định).</summary>
    public int KhoGiayMm => config.GetValue("Receipt:PaperWidthMm", 80) == 58 ? 58 : 80;
}
