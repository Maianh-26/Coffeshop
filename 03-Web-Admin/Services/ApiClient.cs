using System.Net.Http.Json;
using System.Text.Json;
using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>Lỗi khi gọi API. Message luôn là câu tiếng Việt cho người dùng, trang được hiển thị trực tiếp.</summary>
public sealed class ApiException(
    int status, string message, string? code = null, JsonElement? details = null, string? serverMessage = null)
    : Exception(message)
{
    /// <summary>Mã HTTP, 0 = không kết nối được máy chủ.</summary>
    public int Status => status;

    /// <summary>error.code của backend, xem <see cref="ApiErrorCodes"/>.</summary>
    public string? Code => code;

    public JsonElement? Details => details;

    /// <summary>error.message nguyên văn của backend (trang Đăng nhập dùng).</summary>
    public string? ServerMessage => serverMessage;
}

/// <summary>Gọi REST API: gửi và đọc JSON, đổi mọi lỗi thành <see cref="ApiException"/>.</summary>
public class ApiClient(HttpClient http, ILogger<ApiClient> logger)
{
    /// <summary>Địa chỉ gốc của API (Api:BaseUrl).</summary>
    public Uri? BaseAddress => http.BaseAddress;

    public Task<T> GetAsync<T>(string url, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Get, url, null, ct);

    /// <summary><paramref name="maGui"/>: mã của lần tạo (đơn, phiếu kho), giữ nguyên khi bấm lưu lại để máy chủ không lưu hai lần.</summary>
    public Task<T> PostAsync<T>(string url, object body, CancellationToken ct = default, string? maGui = null) =>
        SendAsync<T>(HttpMethod.Post, url, body, ct, maGui);

    public Task<T> PutAsync<T>(string url, object body, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Put, url, body, ct);

    public Task<T> PatchAsync<T>(string url, object body, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Patch, url, body, ct);

    public async Task DeleteAsync(string url, CancellationToken ct = default) =>
        (await SendAsync(HttpMethod.Delete, url, null, ct)).Dispose();

    /// <summary>Đọc hết mọi trang của một danh sách phân trang; <paramref name="url"/> phải có sẵn chuỗi truy vấn ("?…").</summary>
    public async Task<List<T>> GetAllPagesAsync<T>(string url, CancellationToken ct = default)
    {
        var all = new List<T>();

        for (int page = 1; ; page++)
        {
            var result = await GetAsync<PagedResult<T>>($"{url}&page={page}&limit=100", ct);
            all.AddRange(result.Data);

            if (page >= result.Meta.TotalPages || result.Data.Count == 0) return all;
        }
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct, string? maGui = null)
    {
        using var response = await SendAsync(method, url, body, ct, maGui);

        try
        {
            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException("Phản hồi rỗng.");
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Phản hồi của {Url} không đúng định dạng.", url);
            throw new ApiException((int)response.StatusCode, "Không đọc được phản hồi từ máy chủ.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, object? body, CancellationToken ct, string? maGui = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (maGui is not null) request.Headers.Add("Idempotency-Key", maGui);

        // Tải ảnh lên gửi nội dung multipart dựng sẵn, còn lại gửi JSON
        if (body is not null) request.Content = body as HttpContent ?? JsonContent.Create(body, body.GetType());

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Không kết nối được máy chủ khi gọi {Method} {Url}.", method, url);
            throw new ApiException(0, "Không thể kết nối máy chủ. Kiểm tra mạng hoặc máy chủ API.");
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "{Method} {Url}: máy chủ phản hồi quá lâu.", method, url);
            throw new ApiException(0, "Máy chủ phản hồi quá lâu. Vui lòng thử lại.");
        }

        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            int status = (int)response.StatusCode;
            var error = await ReadErrorAsync(response, ct);

            if (status >= 500)
            {
                logger.LogWarning("{Method} {Url} lỗi máy chủ {Status}: {Code} {Message}.",
                    method, url, status, error?.Code, error?.Message);
            }

            throw new ApiException(status, MessageFor(status, error?.Message), error?.Code, error?.Details, error?.Message);
        }
    }

    /// <summary>Lỗi nghiệp vụ (4xx) dùng câu của backend; hết phiên, lỗi máy chủ và lỗi không có nội dung dùng câu cố định.</summary>
    private static string MessageFor(int status, string? serverMessage) => status switch
    {
        401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
        400 or 403 or 404 or 409 or 422 or 429 when !string.IsNullOrWhiteSpace(serverMessage) => serverMessage,
        400 or 422 => "Thông tin chưa hợp lệ. Vui lòng kiểm tra lại.",
        403 => "Bạn không có quyền thực hiện thao tác này.",
        404 => "Không tìm thấy dữ liệu trên máy chủ.",
        409 => "Dữ liệu bị trùng hoặc đã thay đổi. Vui lòng tải lại.",
        429 => "Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút.",
        _ => "Máy chủ đang gặp sự cố. Vui lòng thử lại sau."
    };

    private static async Task<ApiErrorInfo?> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return (await response.Content.ReadFromJsonAsync<ApiErrorBody>(ct))?.Error;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;   // lỗi không có nội dung JSON
        }
    }
}
