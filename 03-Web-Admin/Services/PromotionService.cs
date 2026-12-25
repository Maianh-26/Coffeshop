using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>Khuyến mãi — api/v1/khuyen-mai (chỉ Quản lý).</summary>
public class PromotionService(ApiClient api)
{
    public Task<List<KhuyenMai>> GetAllAsync(CancellationToken ct = default) =>
        api.GetAsync<List<KhuyenMai>>("api/v1/khuyen-mai", ct);

    public Task<KhuyenMai> CreateAsync(KhuyenMaiRequest request, CancellationToken ct = default) =>
        api.PostAsync<KhuyenMai>("api/v1/khuyen-mai", request, ct);

    public Task<KhuyenMai> UpdateAsync(int id, KhuyenMaiRequest request, CancellationToken ct = default) =>
        api.PutAsync<KhuyenMai>($"api/v1/khuyen-mai/{id}", request, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/khuyen-mai/{id}", ct);
}
