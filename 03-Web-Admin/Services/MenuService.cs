using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Thực đơn: món (kèm giá theo size, công thức, ảnh) → danh mục và kích thước ly → topping.
/// API: api/v1/mon, chi-tiet-mon/{id}/cong-thuc, danh-muc, kich-thuoc, topping.
/// </summary>
public class MenuService
{
    private readonly ApiClient _api;

    public MenuService(ApiClient api)
    {
        _api = api;
    }

    // =========================================================================
    // MÓN
    // =========================================================================

    /// <summary>Toàn bộ món (kể cả ngừng bán) cho trang quản lý.</summary>
    public Task<List<Mon>> GetProductsAsync(CancellationToken ct = default) =>
        _api.GetAllPagesAsync<Mon>("api/v1/mon?baoGomNgungBan=true", ct);

    /// <summary>Món đang bán được (còn hàng, đủ nguyên liệu) — dùng khi tạo đơn tại quầy.</summary>
    public Task<List<Mon>> GetSellableProductsAsync(CancellationToken ct = default) =>
        _api.GetAllPagesAsync<Mon>("api/v1/mon?coTheBan=true", ct);

    public Task<Mon> CreateProductAsync(MonTaoRequest request, CancellationToken ct = default) =>
        _api.PostAsync<Mon>("api/v1/mon", request, ct);

    /// <summary>Sửa món — thông tin, trạng thái, giá + công thức từng size — trong một lần lưu.</summary>
    public Task<Mon> UpdateProductAsync(int id, MonCapNhatRequest request, CancellationToken ct = default) =>
        _api.PatchAsync<Mon>($"api/v1/mon/{id}", request, ct);

    /// <summary>Xóa món: biến khỏi mọi danh sách (đơn cũ giữ tên, bánh xóa luôn hàng kho của nó); đang có trong đơn chưa xong → 409.</summary>
    public Task DeleteProductAsync(int id, CancellationToken ct = default) =>
        _api.DeleteAsync($"api/v1/mon/{id}", ct);

    /// <summary>Định mức nguyên liệu của một món-size (chỉ đọc — công thức món được lưu cùng form Thêm / Sửa món).</summary>
    public Task<List<CongThucDong>> GetProductRecipeAsync(int maChiTietMon, CancellationToken ct = default) =>
        _api.GetAsync<List<CongThucDong>>($"api/v1/chi-tiet-mon/{maChiTietMon}/cong-thuc", ct);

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

    // =========================================================================
    // DANH MỤC, KÍCH THƯỚC LY
    // =========================================================================

    public Task<List<DanhMuc>> GetCategoriesAsync(CancellationToken ct = default) =>
        _api.GetAsync<List<DanhMuc>>("api/v1/danh-muc", ct);

    public Task<DanhMuc> CreateCategoryAsync(DanhMucRequest request, CancellationToken ct = default) =>
        _api.PostAsync<DanhMuc>("api/v1/danh-muc", request, ct);

    /// <summary>Đổi kiểu món sang một giá → máy chủ tắt Size L các món của danh mục; sang bán sẵn → xóa công thức.</summary>
    public Task<DanhMuc> UpdateCategoryAsync(int id, DanhMucRequest request, CancellationToken ct = default) =>
        _api.PutAsync<DanhMuc>($"api/v1/danh-muc/{id}", request, ct);

    /// <summary>409 nếu danh mục còn món.</summary>
    public Task DeleteCategoryAsync(int id, CancellationToken ct = default) =>
        _api.DeleteAsync($"api/v1/danh-muc/{id}", ct);

    /// <summary>Size M / Size L có sẵn trong CSDL, chỉ đọc: dùng cho ô giá theo size trong form món (web không thêm / sửa / xóa size).</summary>
    public Task<List<KichThuoc>> GetSizesAsync(CancellationToken ct = default) =>
        _api.GetAsync<List<KichThuoc>>("api/v1/kich-thuoc", ct);

    // =========================================================================
    // TOPPING
    // =========================================================================

    /// <param name="includeStopped">true = lấy cả topping đã ngừng bán (trang quản lý).</param>
    /// <param name="ct">Hủy khi rời trang.</param>
    public Task<List<Topping>> GetToppingsAsync(bool includeStopped = false, CancellationToken ct = default) =>
        _api.GetAsync<List<Topping>>(Query.Build("api/v1/topping", ("baoGomNgungBan", includeStopped ? true : null)), ct);

    public Task<Topping> CreateToppingAsync(ToppingRequest request, CancellationToken ct = default) =>
        _api.PostAsync<Topping>("api/v1/topping", request, ct);

    public Task<Topping> UpdateToppingAsync(int id, ToppingRequest request, CancellationToken ct = default) =>
        _api.PutAsync<Topping>($"api/v1/topping/{id}", request, ct);

    /// <summary>Xóa topping: biến khỏi mọi danh sách (đơn cũ giữ tên); đang có trong đơn chưa xong → 409.</summary>
    public Task DeleteToppingAsync(int id, CancellationToken ct = default) =>
        _api.DeleteAsync($"api/v1/topping/{id}", ct);

    public Task<List<CongThucDong>> GetToppingRecipeAsync(int id, CancellationToken ct = default) =>
        _api.GetAsync<List<CongThucDong>>($"api/v1/topping/{id}/cong-thuc", ct);
}
