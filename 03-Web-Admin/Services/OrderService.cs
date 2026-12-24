using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Services;

/// <summary>Đơn hàng — api/v1/don-hang.</summary>
public class OrderService(ApiClient api)
{
    /// <summary>Danh sách đơn có phân trang, mặc định mới nhất trước.</summary>
    /// <param name="tuNgay">Mốc bắt đầu, chính xác tới giờ phút.</param>
    /// <param name="denNgay">Ngày kết thúc, tính trọn ngày.</param>
    /// <param name="sapXep">maDonHang, -maDonHang, tongTien, -tongTien ("-" = giảm dần).</param>
    /// <param name="timKiem">Chữ số: mã đơn bắt đầu bằng, hoặc số nhận món đúng bằng chuỗi này.</param>
    public Task<PagedResult<DonHang>> GetPageAsync(
        int page,
        int limit,
        string? trangThai = null,
        string? trangThaiPhucVu = null,
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        string? sapXep = null,
        string? timKiem = null,
        CancellationToken ct = default) =>
        api.GetAsync<PagedResult<DonHang>>(Query.Build("api/v1/don-hang",
            ("page", page),
            ("limit", limit),
            ("trangThai", trangThai),
            ("trangThaiPhucVu", trangThaiPhucVu),
            ("tuNgay", tuNgay),
            ("denNgay", GioViet.HetNgay(denNgay)),
            ("sapXep", sapXep),
            ("timKiem", timKiem)), ct);

    public Task<DonHang> GetAsync(int id, CancellationToken ct = default) =>
        api.GetAsync<DonHang>($"api/v1/don-hang/{id}", ct);

    /// <summary>422 khi hết món / nguyên liệu.</summary>
    public Task<DonHang> CreateAsync(DatMonRequest request, CancellationToken ct = default) =>
        api.PostAsync<DonHang>("api/v1/don-hang", request, ct);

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

    public async Task<DonHang> PayAsync(int id, string phuongThuc, CancellationToken ct = default) =>
        (await api.PostAsync<ThanhToanResponse>($"api/v1/don-hang/{id}/thanh-toan",
            new ThanhToanRequest { PhuongThucThanhToan = phuongThuc }, ct)).DonHang;

    /// <summary>Hủy đơn (chỉ Quản lý); đơn đã thu tiền được đánh dấu hoàn tiền.</summary>
    public Task<DonHang> CancelAsync(int id, string lyDoHuy, CancellationToken ct = default) =>
        api.PostAsync<DonHang>($"api/v1/don-hang/{id}/huy", new HuyDonRequest { LyDoHuy = lyDoHuy }, ct);
}
