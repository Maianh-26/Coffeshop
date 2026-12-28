using System.Text.Json.Serialization;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Hubs;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------------------------------------------------------------- Cấu hình JWT
var jwt = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Secret.Length < 32) throw new InvalidOperationException("Jwt:Secret phải dài tối thiểu 32 ký tự (appsettings.json)");
builder.Services.AddSingleton(jwt);
// Đánh dấu trong HttpContext.Items: token bị từ chối vì tài khoản không còn hiệu lực (để trả message rõ ràng)
const string PhienHetHieuLuc = "CoffeeShop.PhienHetHieuLuc";
const string DuongDanHub = "/hubs/don-hang";

// ---------------------------------------------------------------- Database: SQL Server — QuanCaPheDB
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(config.GetConnectionString("QuanCaPheDB"),
            sql => sql.ExecutionStrategy(d => new ThuLaiKhiKhoaCheo(d)))   // tự chạy lại câu đọc bị khóa chéo
     .AddInterceptors(new RecompileInterceptor()));   // OPTION (RECOMPILE) cho truy vấn đánh dấu TagWith

// ---------------------------------------------------------------- Services
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<DonHangService>();
builder.Services.AddScoped<KhoService>();
builder.Services.AddScoped<AnhMonService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ChongGuiLap>();   // [ServiceFilter] trên các lệnh tạo đơn, nhập kho, xuất hủy

// ---------------------------------------------------------------- Kênh đẩy SignalR (chuông "đơn vừa đổi", Hubs/DonHangHub.cs)
builder.Services.AddSignalR();
builder.Services.AddSingleton<DonHangNotifier>();

// ---------------------------------------------------------------- Controllers + JSON theo hợp đồng
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        // Trường lạ trong body → 400 (tương đương additionalProperties: false trong OpenAPI)
        o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ErrorHandlingMiddleware.InvalidModel);

// ---------------------------------------------------------------- Xác thực JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Issuer,
            IssuerSigningKey = jwt.Key,
            RoleClaimType = "role",
            NameClaimType = "name",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        // 401/403 cũng trả JSON đúng định dạng lỗi chung
        o.Events = new JwtBearerEvents
        {
            // Trình duyệt không gắn được header Authorization khi mở WebSocket → client SignalR gửi token
            // qua query ?access_token=…; chỉ nhận cách này cho đường dẫn hub, REST vẫn bắt buộc header.
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments(DuongDanHub))
                    ctx.Token = token;
                return Task.CompletedTask;
            },
            // Token hợp lệ về chữ ký vẫn bị từ chối nếu tài khoản đã bị xóa / khóa, hoặc vai trò trong token
            // khác vai trò hiện tại (bị hạ / nâng quyền) → 401, client đăng nhập lại để nhận quyền mới.
            // Một truy vấn khóa chính mỗi request có token; endpoint ẩn danh (tablet đặt món) không bị chặn.
            OnTokenValidated = async ctx =>
            {
                // Token chỉ còn hiệu lực khi tài khoản chưa xóa, chưa khóa, giữ nguyên vai trò và chưa đổi mật khẩu
                var maNguoiDung = ctx.Principal?.MaNguoiDung();
                var vaiTro = ctx.Principal?.FindFirst("role")?.Value;
                var dauVan = ctx.Principal?.FindFirst(Passwords.ClaimDauVan)?.Value;
                var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var matKhau = maNguoiDung is { } id && vaiTro is not null && dauVan is not null
                    ? await db.NguoiDungs.AsNoTracking()
                        .Where(u => u.MaNguoiDung == id && u.TrangThai && !u.DaXoa && u.VaiTro == vaiTro)
                        .Select(u => u.MatKhau).FirstOrDefaultAsync()
                    : null;
                var conHieuLuc = matKhau is not null && Passwords.DauVan(matKhau) == dauVan;
                if (!conHieuLuc)
                {
                    ctx.HttpContext.Items[PhienHetHieuLuc] = true;
                    ctx.Fail("Tài khoản đã bị xóa, bị khóa, đổi vai trò hoặc đổi mật khẩu");
                }
            },
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                return ErrorHandlingMiddleware.Write(ctx.HttpContext, 401, "UNAUTHORIZED",
                    ctx.HttpContext.Items.ContainsKey(PhienHetHieuLuc)
                        ? "Phiên đăng nhập không còn hiệu lực (tài khoản đã bị xóa, bị khóa, đổi vai trò hoặc đổi mật khẩu). Vui lòng đăng nhập lại."
                        : "Chưa đăng nhập hoặc token không hợp lệ");
            },
            OnForbidden = ctx =>
                ErrorHandlingMiddleware.Write(ctx.HttpContext, 403, "FORBIDDEN", "Bạn không có quyền thực hiện thao tác này"),
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------------------------------------------------------------- Dữ liệu mẫu (DB phải được tạo trước bằng database/CoffeeShopDB_Final.sql)
if (config.GetValue("SeedSampleData", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        SeedData.Run(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Không kết nối/ghi được QuanCaPheDB. Đã chạy database/CoffeeShopDB_Final.sql và kiểm tra ConnectionStrings chưa?");
        throw;
    }
}


// ---------------------------------------------------------------- Pipeline
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
    }
});

app.UseCors();

// Ảnh món tải lên (POST /mon/anh) → GET /images/mon/<guid>.jpg; tên GUID không đổi nội dung nên cho trình duyệt giữ lâu
var thuMucAnh = Directory.CreateDirectory(AnhMonService.ThuMuc(app.Environment)).FullName;
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(thuMucAnh),
    RequestPath = AnhMonService.DuongDanUrl,
    OnPrepareResponse = f =>
    {
        var h = f.Context.Response.Headers;
        h.CacheControl = "public,max-age=31536000,immutable";
        // File do người dùng tải lên: cấm trình duyệt đoán kiểu / chạy nội dung lạ trong file
        h.XContentTypeOptions = "nosniff";
        h.ContentSecurityPolicy = "default-src 'none'; sandbox";
    },
});
app.UseAuthentication();
app.UseAuthorization();

// API-first: Swagger UI hiển thị CHÍNH FILE HỢP ĐỒNG openapi.yaml (không sinh từ code)
var specPath = Path.Combine(AppContext.BaseDirectory, "openapi", "openapi.yaml");
app.MapGet("/openapi.yaml", () => Results.File(specPath, "application/yaml")).AllowAnonymous();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/openapi.yaml", "API Quán Cà Phê v1");
    o.RoutePrefix = "docs";
    o.DocumentTitle = "API Quán Cà Phê";
});
app.MapGet("/", () => Results.Redirect("/docs"));

app.MapControllers();
app.MapHub<DonHangHub>(DuongDanHub);
app.MapFallback(ctx => ErrorHandlingMiddleware.Write(ctx, 404, "NOT_FOUND", $"Không có endpoint {ctx.Request.Method} {ctx.Request.Path}"));

app.Run();

public partial class Program;
