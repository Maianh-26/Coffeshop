using CoffeeShop.Admin;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Services.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Radzen;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API: địa chỉ ở wwwroot/appsettings.json; phải kết thúc bằng "/" thì đường dẫn "api/v1/…" mới ghép đúng
string baseUrl = builder.Configuration["Api:BaseUrl"] is { Length: > 0 } url ? url : builder.HostEnvironment.BaseAddress;
builder.Services.AddScoped(sp => new HttpClient(
    new AuthHeaderHandler(sp.GetRequiredService<AppState>(), sp) { InnerHandler = new HttpClientHandler() })
{
    BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/")
});
builder.Services.AddScoped<ApiClient>();

// Đăng nhập và phân quyền
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<AppState>();
builder.Services.AddScoped<TokenAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<TokenAuthenticationStateProvider>());
builder.Services.AddScoped<AuthenticationService>();

// Nghiệp vụ
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<UnseenTabletOrders>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<PromotionService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ReportExporter>();
builder.Services.AddSingleton<ThongTinQuan>();

// Giao diện
builder.Services.AddRadzenComponents();
builder.Logging.AddFilter("Microsoft.AspNetCore.Authorization", LogLevel.Warning);

var host = builder.Build();

// Đọc phiên đăng nhập trước khi vẽ để F5 không chớp trang Đăng nhập
await host.Services.GetRequiredService<TokenAuthenticationStateProvider>().InitializeAsync();
await host.RunAsync();
