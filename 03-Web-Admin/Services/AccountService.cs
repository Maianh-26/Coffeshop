using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Quản lý tài khoản (chỉ Quản lý) — api/v1/nguoi-dung. Web không có nút khóa, chỉ có Xóa
/// (xem <see cref="DeleteAsync"/>); tài khoản đã bị khóa từ trước (TrangThai = false) hiện nhãn "Bị khóa", mở khóa trong form Sửa.
/// Tài khoản đã xóa backend không trả về.
/// </summary>
public class AccountService
{
    private readonly ApiClient _api;

    public AccountService(ApiClient api)
    {
        _api = api;
    }

    /// <summary>Tài khoản đang đăng nhập (GET api/v1/auth/toi) — trang Tài khoản dùng để không cho tự xóa / tự đổi vai trò.</summary>
    public Task<NguoiDung> GetMeAsync(CancellationToken ct = default) =>
        _api.GetAsync<NguoiDung>("api/v1/auth/toi", ct);

    public Task<List<NguoiDung>> GetAllAsync(CancellationToken ct = default) =>
        _api.GetAsync<List<NguoiDung>>("api/v1/nguoi-dung", ct);

    public Task<NguoiDung> CreateAsync(NguoiDungTaoRequest request, CancellationToken ct = default) =>
        _api.PostAsync<NguoiDung>("api/v1/nguoi-dung", request, ct);

    /// <summary>Sửa thông tin, đổi vai trò, đặt lại mật khẩu (trường null = giữ nguyên).</summary>
    public Task<NguoiDung> UpdateAsync(int id, NguoiDungCapNhatRequest request, CancellationToken ct = default) =>
        _api.PatchAsync<NguoiDung>($"api/v1/nguoi-dung/{id}", request, ct);

    /// <summary>
    /// Xóa tài khoản (204). Backend xóa mềm: giải phóng tên đăng nhập (tạo lại được tài khoản cùng tên),
    /// token đang dùng của tài khoản đó bị 401 ngay, đơn hàng / lịch sử kho cũ vẫn giữ.
    /// 409 khi xóa chính mình hoặc quản lý cuối cùng; 404 khi tài khoản không còn.
    /// </summary>
    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        _api.DeleteAsync($"api/v1/nguoi-dung/{id}", ct);
}
