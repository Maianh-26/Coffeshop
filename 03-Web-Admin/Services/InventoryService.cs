using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>Kho nguyên liệu — api/v1/nguyen-lieu, api/v1/lich-su-kho (chỉ Quản lý).</summary>
public class InventoryService(ApiClient api)
{
    public Task<List<NguyenLieu>> GetIngredientsAsync(CancellationToken ct = default) =>
        api.GetAsync<List<NguyenLieu>>("api/v1/nguyen-lieu", ct);

    public Task<NguyenLieu> CreateAsync(NguyenLieuRequest request, CancellationToken ct = default) =>
        api.PostAsync<NguyenLieu>("api/v1/nguyen-lieu", request, ct);

    public Task<NguyenLieu> UpdateAsync(int id, NguyenLieuCapNhatRequest request, CancellationToken ct = default) =>
        api.PatchAsync<NguyenLieu>($"api/v1/nguyen-lieu/{id}", request, ct);

    /// <summary>409 khi nguyên liệu còn trong công thức.</summary>
    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/v1/nguyen-lieu/{id}", ct);

    /// <summary>Nhập hàng. Cùng <paramref name="maGui"/> đã lưu → trả lại kết quả cũ, không nhập thêm.</summary>
    public Task<NguyenLieu> ImportAsync(int id, NhapKhoRequest request, string maGui, CancellationToken ct = default) =>
        api.PostAsync<NguyenLieu>($"api/v1/nguyen-lieu/{id}/nhap-kho", request, ct, maGui);

    /// <summary>Xuất hủy. Cùng <paramref name="maGui"/> đã lưu → trả lại kết quả cũ, không trừ thêm.</summary>
    public Task<NguyenLieu> DisposeAsync(int id, XuatHuyRequest request, string maGui, CancellationToken ct = default) =>
        api.PostAsync<NguyenLieu>($"api/v1/nguyen-lieu/{id}/xuat-huy", request, ct, maGui);

    /// <summary>Lịch sử kho, mới nhất trước. <paramref name="denNgay"/> tính trọn ngày.</summary>
    public Task<PagedResult<LichSuKho>> GetHistoryAsync(
        int page,
        int limit,
        int? maNguyenLieu = null,
        string? loaiGiaoDich = null,
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        CancellationToken ct = default) =>
        api.GetAsync<PagedResult<LichSuKho>>(Query.Build("api/v1/lich-su-kho",
            ("page", page),
            ("limit", limit),
            ("maNguyenLieu", maNguyenLieu),
            ("loaiGiaoDich", loaiGiaoDich),
            ("tuNgay", tuNgay),
            ("denNgay", GioViet.HetNgay(denNgay))), ct);
}
