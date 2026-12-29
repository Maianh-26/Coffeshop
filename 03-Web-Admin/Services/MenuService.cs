using System.Net.Http.Headers;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>Thực đơn — api/v1/mon, danh-muc, kich-thuoc, topping, chi-tiet-mon/{id}/cong-thuc.</summary>
public class MenuService(ApiClient api)
{
    // ---- Món ----

    /// <summary>Mọi món, kể cả ngừng bán.</summary>
    public Task<List<Mon>> GetProductsAsync(CancellationToken ct = default) =>
        api.GetAllPagesAsync<Mon>("api/v1/mon?baoGomNgungBan=true", ct);

    /// <summary>Các món đang bán được, dùng khi tạo đơn tại quầy.</summary>
    public Task<List<Mon>> GetSellableProductsAsync(CancellationToken ct = default) =>
        api.GetAllPagesAsync<Mon>("api/v1/mon?coTheBan=true", ct);

    public Task<Mon> CreateProductAsync(MonTaoRequest request, CancellationToken ct = default) =>
        api.PostAsync<Mon>("api/v1/mon", request, ct);

    public Task<Mon> UpdateProductAsync(int id, MonCapNhatRequest request, CancellationToken ct = default) =>
        api.PatchAsync<Mon>($"api/v1/mon/{id}", request, ct);

    /// <summary>409 khi món đang có trong đơn chưa xong, hoặc bánh còn hàng trong kho.</summary>
    public Task DeleteProductAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/mon/{id}", ct);

    /// <summary>Công thức của một món theo size (chỉ đọc: công thức được lưu cùng form món).</summary>
    public Task<List<CongThucDong>> GetProductRecipeAsync(int maChiTietMon, CancellationToken ct = default) =>
        api.GetAsync<List<CongThucDong>>($"api/v1/chi-tiet-mon/{maChiTietMon}/cong-thuc", ct);

    /// <summary>Tải ảnh lên máy chủ API, trả đường dẫn ("/images/mon/….jpg") để lưu vào món.</summary>
    public async Task<string> UploadImageAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
    {
        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return (await api.PostAsync<AnhMonResponse>("api/v1/mon/anh", form, ct)).HinhAnh;
    }

    public string? ImageUrl(string? hinhAnh) => AnhMon.Url(hinhAnh, api.BaseAddress);

    // ---- Danh mục, kích thước ly ----

    public Task<List<DanhMuc>> GetCategoriesAsync(CancellationToken ct = default) =>
        api.GetAsync<List<DanhMuc>>("api/v1/danh-muc", ct);

    public Task<DanhMuc> CreateCategoryAsync(DanhMucRequest request, CancellationToken ct = default) =>
        api.PostAsync<DanhMuc>("api/v1/danh-muc", request, ct);

    /// <summary>Đổi kiểu món: sang một giá thì backend tắt size L của các món, sang bán sẵn thì xóa công thức.</summary>
    public Task<DanhMuc> UpdateCategoryAsync(int id, DanhMucRequest request, CancellationToken ct = default) =>
        api.PutAsync<DanhMuc>($"api/v1/danh-muc/{id}", request, ct);

    /// <summary>409 khi danh mục còn món.</summary>
    public Task DeleteCategoryAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/danh-muc/{id}", ct);

    public Task<List<KichThuoc>> GetSizesAsync(CancellationToken ct = default) =>
        api.GetAsync<List<KichThuoc>>("api/v1/kich-thuoc", ct);

    // ---- Topping ----

    public Task<List<Topping>> GetToppingsAsync(bool includeStopped = false, CancellationToken ct = default) =>
        api.GetAsync<List<Topping>>("api/v1/topping" + (includeStopped ? "?baoGomNgungBan=true" : ""), ct);

    public Task<Topping> CreateToppingAsync(ToppingRequest request, CancellationToken ct = default) =>
        api.PostAsync<Topping>("api/v1/topping", request, ct);

    public Task<Topping> UpdateToppingAsync(int id, ToppingRequest request, CancellationToken ct = default) =>
        api.PutAsync<Topping>($"api/v1/topping/{id}", request, ct);

    /// <summary>409 khi topping đang có trong đơn chưa xong, hoặc còn hàng trong kho.</summary>
    public Task DeleteToppingAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/topping/{id}", ct);

    public Task<List<CongThucDong>> GetToppingRecipeAsync(int id, CancellationToken ct = default) =>
        api.GetAsync<List<CongThucDong>>($"api/v1/topping/{id}/cong-thuc", ct);
}
