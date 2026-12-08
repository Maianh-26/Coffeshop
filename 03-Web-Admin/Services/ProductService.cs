using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Món và giá theo size — api/v1/mon, api/v1/chi-tiet-mon/{id}/cong-thuc.
/// </summary>
public class ProductService
{
    private readonly ApiClient _api;

    public ProductService(ApiClient api)
    {
        _api = api;
    }

    /// <summary>Toàn bộ món (kể cả ngừng bán) cho trang quản lý.</summary>
    public Task<List<Mon>> GetAllAsync(CancellationToken ct = default) =>
        _api.GetAllPagesAsync<Mon>("api/v1/mon?baoGomNgungBan=true", ct);

    /// <summary>Món đang bán được (còn hàng, đủ nguyên liệu) — dùng khi tạo đơn tại quầy.</summary>
    public Task<List<Mon>> GetSellableAsync(CancellationToken ct = default) =>
        _api.GetAllPagesAsync<Mon>("api/v1/mon?coTheBan=true", ct);

    public Task<Mon> CreateAsync(MonTaoRequest request, CancellationToken ct = default) =>
        _api.PostAsync<Mon>("api/v1/mon", request, ct);

    /// <summary>Sửa món — thông tin, trạng thái, giá + công thức từng size — trong một lần lưu.</summary>
    public Task<Mon> UpdateAsync(int id, MonCapNhatRequest request, CancellationToken ct = default) =>
        _api.PatchAsync<Mon>($"api/v1/mon/{id}", request, ct);

    /// <summary>
    /// Tải ảnh món từ máy lên (POST api/v1/mon/anh, multipart trường "file").
    /// Trả đường dẫn ảnh của backend (vd "/images/mon/….jpg") để gửi vào HinhAnh khi lưu món.
    /// </summary>
    public async Task<string> UploadImageAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
    {
        var file = new StreamContent(content);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };

        return (await _api.PostAsync<AnhMonResponse>("api/v1/mon/anh", form, ct)).HinhAnh;
    }

    /// <summary>Đường dẫn hiển thị của ảnh món (đường dẫn tương đối của backend → ghép gốc máy chủ API).</summary>
    public string? ImageUrl(string? hinhAnh) => AnhMon.Url(hinhAnh, _api.BaseAddress);

    /// <summary>Xóa món: biến khỏi mọi danh sách (đơn cũ giữ tên, bánh xóa luôn hàng kho của nó); đang có trong đơn chưa xong → 409.</summary>
    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        _api.DeleteAsync($"api/v1/mon/{id}", ct);

    /// <summary>Định mức nguyên liệu của một món-size (chỉ đọc — công thức món được lưu cùng form Thêm / Sửa món).</summary>
    public Task<List<CongThucDong>> GetRecipeAsync(int maChiTietMon, CancellationToken ct = default) =>
        _api.GetAsync<List<CongThucDong>>($"api/v1/chi-tiet-mon/{maChiTietMon}/cong-thuc", ct);
}
