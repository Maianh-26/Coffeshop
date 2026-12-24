using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Services;

/// <summary>Báo cáo — api/v1/bao-cao/* (chỉ Quản lý).</summary>
public class DashboardService(ApiClient api)
{
    public Task<BaoCaoDoanhThu> GetRevenueAsync(DashboardFilter filter, CancellationToken ct = default) =>
        api.GetAsync<BaoCaoDoanhThu>(Url("doanh-thu", filter), ct);

    public Task<List<MonBanChay>> GetBestSellersAsync(DashboardFilter filter, int top = 5, CancellationToken ct = default) =>
        api.GetAsync<List<MonBanChay>>(Url("mon-ban-chay", filter, top), ct);

    public Task<List<GioCaoDiem>> GetPeakHoursAsync(DashboardFilter filter, CancellationToken ct = default) =>
        api.GetAsync<List<GioCaoDiem>>(Url("gio-cao-diem", filter), ct);

    private static string Url(string report, DashboardFilter filter, int? top = null) =>
        Query.Build($"api/v1/bao-cao/{report}", ("tuNgay", filter.From), ("denNgay", filter.To), ("soLuong", top));
}
