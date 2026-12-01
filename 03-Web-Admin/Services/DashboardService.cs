using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Báo cáo cho chủ quán — api/v1/bao-cao/*. Tiền đã thu tính theo giờ thu (kể cả đơn sau đó hoàn tiền), tiền hoàn trừ vào ngày hoàn (chủ quán Q7, P16–P18).
/// </summary>
public class DashboardService
{
    private readonly ApiClient _api;

    public DashboardService(ApiClient api)
    {
        _api = api;
    }

    // Mốc gửi đúng như trang tính (24 giờ qua cần cả giờ phút); trang tự đưa "đến ngày" về 23:59:59.997
    private static string Range(string path, DashboardFilter filter, int? top = null) =>
        Query.Build(path,
            ("tuNgay", filter.From),
            ("denNgay", filter.To),
            ("soLuong", top));

    public Task<BaoCaoDoanhThu> GetRevenueAsync(DashboardFilter filter, CancellationToken ct = default) =>
        _api.GetAsync<BaoCaoDoanhThu>(Range("api/v1/bao-cao/doanh-thu", filter), ct);

    public Task<List<MonBanChay>> GetBestSellersAsync(DashboardFilter filter, int top = 5, CancellationToken ct = default) =>
        _api.GetAsync<List<MonBanChay>>(Range("api/v1/bao-cao/mon-ban-chay", filter, top), ct);

    public Task<List<ToppingBanChay>> GetBestToppingsAsync(DashboardFilter filter, int top = 5, CancellationToken ct = default) =>
        _api.GetAsync<List<ToppingBanChay>>(Range("api/v1/bao-cao/topping-ban-chay", filter, top), ct);

    public Task<List<GioCaoDiem>> GetPeakHoursAsync(DashboardFilter filter, CancellationToken ct = default) =>
        _api.GetAsync<List<GioCaoDiem>>(Range("api/v1/bao-cao/gio-cao-diem", filter), ct);
}
