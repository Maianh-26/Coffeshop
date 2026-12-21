// Landing page: chỉ phục vụ file tĩnh trong wwwroot. Mở "/" thì trả index.html.
// Dữ liệu menu do trình duyệt gọi thẳng API của CoffeeShop.Api (địa chỉ ở wwwroot/js/cau-hinh.js), server này không gọi API.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.Run();
