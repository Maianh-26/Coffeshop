using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>Tài khoản — api/v1/nguoi-dung (chỉ Quản lý).</summary>
public class AccountService(ApiClient api)
{
    /// <summary>Tài khoản đang đăng nhập.</summary>
    public Task<NguoiDung> GetMeAsync(CancellationToken ct = default) =>
        api.GetAsync<NguoiDung>("api/v1/auth/toi", ct);

    public Task<List<NguoiDung>> GetAllAsync(CancellationToken ct = default) =>
        api.GetAsync<List<NguoiDung>>("api/v1/nguoi-dung", ct);

    public Task<NguoiDung> CreateAsync(NguoiDungTaoRequest request, CancellationToken ct = default) =>
        api.PostAsync<NguoiDung>("api/v1/nguoi-dung", request, ct);

    public Task<NguoiDung> UpdateAsync(int id, NguoiDungCapNhatRequest request, CancellationToken ct = default) =>
        api.PatchAsync<NguoiDung>($"api/v1/nguoi-dung/{id}", request, ct);

    /// <summary>Tên đăng nhập được giải phóng, đơn hàng và lịch sử kho cũ vẫn giữ.</summary>
    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/nguoi-dung/{id}", ct);
}
