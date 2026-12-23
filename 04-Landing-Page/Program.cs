// Landing page: chỉ phục vụ file tĩnh trong wwwroot. Mở "/" thì trả index.html.
// Dữ liệu menu do trình duyệt gọi thẳng API của CoffeeShop.Api (địa chỉ ở wwwroot/js/cau-hinh.js), server này không gọi API.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
// HTML: trình duyệt phải hỏi lại máy chủ mỗi lần mở (chưa đổi thì nhận 304, không tải lại), để thấy ngay bản mới và số ?v=N mới của CSS / JS.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = f =>
    {
        if (f.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            f.Context.Response.Headers.CacheControl = "no-cache";
    },
});

app.Run();
