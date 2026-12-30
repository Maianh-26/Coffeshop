using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>Đơn hàng — api/v1/don-hang.</summary>
public class OrderService(ApiClient api)
{
    /// <summary>Một trang danh sách đơn.</summary>
    public Task<PagedResult<DonHang>> GetPageAsync(int page, int limit, LocDonHang loc, CancellationToken ct = default) =>
        api.GetAsync<PagedResult<DonHang>>(Query.Build("api/v1/don-hang",
            ("page", page),
            ("limit", limit),
            ("trangThai", loc.TrangThai),
            ("trangThaiPhucVu", loc.TrangThaiPhucVu),
            ("tuNgay", loc.TuNgay),
            ("denNgay", GioViet.HetNgay(loc.DenNgay)),
            ("sapXep", loc.SapXep),
            ("timKiem", loc.TimKiem)), ct);

    public Task<DonHang> GetAsync(int id, CancellationToken ct = default) =>
        api.GetAsync<DonHang>($"api/v1/don-hang/{id}", ct);

    /// <summary>422 khi hết món / nguyên liệu. Cùng <paramref name="maGui"/> đã tạo đơn → trả lại đơn đó.</summary>
    public Task<DonHang> CreateAsync(DatMonRequest request, string maGui, CancellationToken ct = default) =>
        api.PostAsync<DonHang>("api/v1/don-hang", request, ct, maGui);

    /// <summary>Thay toàn bộ món của đơn chưa thu tiền và chưa bắt đầu pha.</summary>
    public Task<DonHang> UpdateAsync(int id, DatMonRequest request, CancellationToken ct = default) =>
        api.PutAsync<DonHang>($"api/v1/don-hang/{id}", request, ct);

    /// <summary>null = bỏ số. 409 khi số đang thuộc đơn khác chưa phục vụ xong.</summary>
    public Task<DonHang> SetPickupNumberAsync(int id, int? soNhanMon, CancellationToken ct = default) =>
        api.PutAsync<DonHang>($"api/v1/don-hang/{id}/so-nhan-mon", new SoNhanMonRequest { SoNhanMon = soNhanMon }, ct);

    /// <summary>PREPARING trừ kho (422 khi thiếu nguyên liệu); SERVED chỉ khi đã thu tiền.</summary>
    public Task<DonHang> SetServingStatusAsync(int id, string trangThaiPhucVu, CancellationToken ct = default) =>
        api.PutAsync<DonHang>($"api/v1/don-hang/{id}/trang-thai-phuc-vu",
            new TrangThaiPhucVuRequest { TrangThaiPhucVu = trangThaiPhucVu }, ct);

    /// <summary>Thu tiền; đơn chờ từ ngày trước mà kho không còn đủ → 422.</summary>
    public async Task<DonHang> PayAsync(int id, string phuongThuc, CancellationToken ct = default) =>
        (await api.PostAsync<ThanhToanResponse>($"api/v1/don-hang/{id}/thanh-toan",
            new ThanhToanRequest { PhuongThucThanhToan = phuongThuc }, ct)).DonHang;

    /// <summary>Hủy đơn (chỉ Quản lý); đơn đã thu tiền được đánh dấu hoàn tiền.</summary>
    public Task<DonHang> CancelAsync(int id, string lyDoHuy, CancellationToken ct = default) =>
        api.PostAsync<DonHang>($"api/v1/don-hang/{id}/huy", new HuyDonRequest { LyDoHuy = lyDoHuy }, ct);
}
