using System.Net;
using System.Net.Http.Headers;

namespace CoffeeShop.Admin.Services.Auth;

/// <summary>Gắn token vào mọi request API; máy chủ trả 401 (token hết hạn) thì tự đăng xuất.</summary>
public class AuthHeaderHandler(AppState appState, IServiceProvider services) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? token = appState.Session?.Token;
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);

        // 401 của request gửi bằng token cũ không được đăng xuất phiên vừa đăng nhập lại
        if (response.StatusCode == HttpStatusCode.Unauthorized && token is not null && token == appState.Session?.Token)
        {
            // Lấy lúc cần: provider và HttpClient phụ thuộc vòng nếu nhận qua hàm tạo
            await services.GetRequiredService<TokenAuthenticationStateProvider>().SignOutAsync(byUser: false);
        }

        return response;
    }
}
