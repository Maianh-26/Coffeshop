using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>Kết quả một thao tác ở khối phục vụ: đơn máy chủ trả về, câu báo, có đưa focus về tiêu đề chi tiết không.</summary>
public sealed record ServingChange(DonHang Order, string Message, bool FocusHeading);
