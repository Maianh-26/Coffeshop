using System.Globalization;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Dashboard;

/// <summary>
/// Trang Tổng quan, phần chức năng (giao diện ở Dashboard.razor). Thứ tự các mục: tải báo cáo → khoảng thời gian →
/// các cột của biểu đồ → xuất Excel → chữ trên biểu đồ.
/// </summary>
public partial class Dashboard : IDisposable
{
    [Inject] private DashboardService Reports { get; set; } = default!;
    [Inject] private ReportExporter Exporter { get; set; } = default!;
    [Inject] private ILogger<Dashboard> Logger { get; set; } = default!;

    /// <summary>Màn hình điện thoại: bảng Món bán chạy ẩn cột "#".</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    private const int PageTop = 5;           // số món bán chạy trên trang
    private const int ExportTop = 50;        // số món trong file Excel, tối đa backend cho phép
    private const int MaxDailyPoints = 62;   // khoảng dài hơn số ngày này thì biểu đồ gom theo tháng

    // =========================================================================
    // TẢI BÁO CÁO
    // =========================================================================

    private readonly CancellationTokenSource pageCts = new();   // hủy mọi lệnh gọi API khi rời trang
    private CancellationTokenSource? loadCts;                   // lượt tải đang chạy

    private readonly DateRange dates = new();
    private DashboardFilter? loaded;                     // khoảng đang hiện trên trang, file Excel xuất đúng khoảng này
    private string loadedPreset = DatePresets.Default;   // lựa chọn ứng với khoảng đó
    private string range = "";

    private BaoCaoDoanhThu? report;
    private List<MonBanChay> bestSellers = [];
    private List<DongBaoCao> points = [];
    private AxisScale axis = AxisScale.For(0);

    private bool loading;
    private string? error;

    /// <summary>Một thẻ số liệu, "—" khi chưa có báo cáo.</summary>
    private string Figure(Func<BaoCaoDoanhThu, string> value) => report is null ? "—" : value(report);

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task RefreshAll()
    {
        dates.Reset();
        return LoadAsync();
    }

    /// <summary>Tải báo cáo của khoảng đang chọn. Đổi bộ lọc giữa chừng thì lượt mới hủy lượt cũ.</summary>
    private async Task LoadAsync()
    {
        loadCts?.Cancel();
        loadCts?.Dispose();
        loadCts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        var ct = loadCts.Token;

        string preset = dates.Applied;
        var filter = ApplySelectedRange();

        loading = true;
        error = exportError = null;

        try
        {
            var data = await Fetch(preset, filter, PageTop, ct);

            report = data.TongQuan;
            bestSellers = data.Mon;
            points = data.TheoMoc;
            axis = AxisScale.For(points.Select(p => p.DoanhThu).DefaultIfEmpty().Max());
            range = Describe(preset, filter);
            loaded = filter;
            loadedPreset = preset;
        }
        catch (ApiException ex)
        {
            if (!ct.IsCancellationRequested) error = ex.Message;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        finally
        {
            if (!ct.IsCancellationRequested) loading = false;
        }
    }

    /// <summary>Số liệu của một khoảng, dùng cho cả trang và file Excel.</summary>
    private sealed record ReportData(BaoCaoDoanhThu TongQuan, List<MonBanChay> Mon, DonViMoc DonVi, List<DongBaoCao> TheoMoc);

    private async Task<ReportData> Fetch(string preset, DashboardFilter filter, int top, CancellationToken ct)
    {
        bool hourly = IsHourly(preset, filter);

        var revenueTask = Reports.GetRevenueAsync(filter, ct);
        var dishesTask = Reports.GetBestSellersAsync(filter, top, ct);
        var hoursTask = hourly ? Reports.GetPeakHoursAsync(filter, ct) : Task.FromResult<List<GioCaoDiem>>([]);

        await Task.WhenAll(revenueTask, dishesTask, hoursTask);
        ct.ThrowIfCancellationRequested();   // đã có lượt tải mới hơn

        var revenue = await revenueTask;
        var (unit, rows) = hourly
            ? (DonViMoc.Gio, HourPoints(filter.From!.Value, HourCount(preset, filter), await hoursTask))
            : DayOrMonthPoints(filter, revenue.TheoNgay);

        return new(revenue, await dishesTask, unit, rows);
    }

    // =========================================================================
    // KHOẢNG THỜI GIAN (mọi lựa chọn của trang này đều có mốc đầu)
    // =========================================================================

    /// <summary>Khoảng đang chọn. Mốc nhanh tính lại theo lúc này và điền sẵn vào hai ô ngày của "Chọn khoảng ngày…".</summary>
    private DashboardFilter ApplySelectedRange()
    {
        if (dates.IsCustom) return new(dates.From, GioViet.HetNgay(dates.To));

        var filter = PresetRange(dates.Applied, GioViet.Now);
        dates.From = filter.From;
        dates.To = filter.To;
        return filter;
    }

    /// <summary>
    /// Khoảng của một mốc nhanh, canh tròn giờ / ngày để mỗi cột biểu đồ là một giờ / một ngày trọn vẹn.
    /// "24 giờ qua" là đúng 24 khung giờ, có mốc cuối vì API gom theo giờ trong ngày: đơn tạo sau khi đồng hồ máy chủ
    /// sang giờ mới sẽ bị cộng nhầm vào khung giờ đầu.
    /// </summary>
    private static DashboardFilter PresetRange(string preset, DateTime now)
    {
        if (preset == DatePresets.Today) return new(now.Date, GioViet.HetNgay(now));
        if (preset != DatePresets.Last24h) return new(DatePresets.From(preset, now), null);

        DateTime start = now.Date.AddHours(now.Hour - 23);
        return new(start, GioViet.LienTruoc(start.AddHours(24)));
    }

    private static bool IsHourly(string preset, DashboardFilter f) =>
        preset is DatePresets.Today or DatePresets.Last24h
        || (preset == DatePresets.Custom && f.From is { } from && f.To is { } to && from.Date == to.Date);

    /// <summary>Khoảng ngày ghi cạnh tiêu đề biểu đồ.</summary>
    private static string Describe(string preset, DashboardFilter f)
    {
        DateTime from = f.From ?? GioViet.Today;
        DateTime to = (f.To ?? GioViet.Today).Date;

        if (preset == DatePresets.Today) return $"Hôm nay, {from:dd/MM/yyyy}";
        if (preset == DatePresets.Last24h) return $"Từ {from:HH:mm dd/MM/yyyy} đến nay";
        if (from.Date == to) return $"Ngày {from:dd/MM/yyyy}";

        return from.Year == to.Year
            ? $"{from:dd/MM} – {to:dd/MM/yyyy}"
            : $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";
    }

    // =========================================================================
    // CÁC CỘT CỦA BIỂU ĐỒ (kể cả mốc không có doanh thu)
    // =========================================================================

    /// <summary>Hôm nay thì chỉ vẽ tới giờ hiện tại, còn lại đủ 24 giờ.</summary>
    private static int HourCount(string preset, DashboardFilter f) =>
        preset != DatePresets.Last24h && f.From?.Date == GioViet.Today ? GioViet.Now.Hour + 1 : 24;

    /// <summary>Các khung giờ liên tiếp bắt đầu từ <paramref name="start"/>.</summary>
    private static List<DongBaoCao> HourPoints(DateTime start, int count, List<GioCaoDiem> hours)
    {
        var byHour = hours.ToDictionary(h => h.Gio);

        return Enumerable.Range(0, count).Select(i =>
        {
            DateTime slot = start.AddHours(i);
            var data = byHour.GetValueOrDefault(slot.Hour);

            // Biểu đồ qua nửa đêm → ghi thêm ngày dưới cột 00:00
            string? newDay = i > 0 && slot.Hour == 0 ? slot.ToString("dd/MM", Vi) : null;

            return new DongBaoCao(
                slot.ToString("HH:mm", Vi),
                $"{slot:HH:mm}–{slot.AddHours(1):HH:mm} {slot:dd/MM/yyyy}",
                data?.SoDon ?? 0, data?.DoanhThu ?? 0, slot, newDay);
        }).ToList();
    }

    /// <summary>Mỗi ngày một cột; khoảng dài hơn <see cref="MaxDailyPoints"/> ngày thì mỗi tháng một cột.</summary>
    private static (DonViMoc, List<DongBaoCao>) DayOrMonthPoints(DashboardFilter f, List<DoanhThuNgay> days)
    {
        DateOnly start = DateOnly.FromDateTime(f.From ?? GioViet.Today);
        DateOnly end = days.Select(d => d.Ngay).Append(DateOnly.FromDateTime(f.To ?? GioViet.Today)).Max();
        int dayCount = end.DayNumber - start.DayNumber + 1;

        if (dayCount <= MaxDailyPoints)
        {
            var byDay = days.ToDictionary(d => d.Ngay);

            return (DonViMoc.Ngay, Enumerable.Range(0, dayCount).Select(i =>
            {
                DateOnly day = start.AddDays(i);
                var data = byDay.GetValueOrDefault(day);

                return new DongBaoCao(
                    day.ToString("dd/MM", Vi), day.ToString("dd/MM/yyyy", Vi),
                    data?.SoDon ?? 0, data?.DoanhThu ?? 0, day.ToDateTime(TimeOnly.MinValue));
            }).ToList());
        }

        var byMonth = days.ToLookup(d => (d.Ngay.Year, d.Ngay.Month));
        var months = new List<DongBaoCao>();

        for (var month = new DateOnly(start.Year, start.Month, 1); month <= end; month = month.AddMonths(1))
        {
            var data = byMonth[(month.Year, month.Month)];
            string label = month.ToString("MM/yyyy", Vi);

            months.Add(new DongBaoCao(
                label, "Tháng " + label,
                data.Sum(d => d.SoDon), data.Sum(d => d.DoanhThu), month.ToDateTime(TimeOnly.MinValue)));
        }

        return (DonViMoc.Thang, months);
    }

    // =========================================================================
    // XUẤT EXCEL
    // =========================================================================

    private bool exporting;
    private string? exportError;   // tách khỏi lỗi tải trang

    /// <summary>Xuất đúng khoảng đang xem. Tải lại toàn bộ số liệu để các trang tính cùng tính tới một thời điểm.</summary>
    private async Task ExportExcel()
    {
        if (loaded is not { } filter || loading || exporting) return;

        exporting = true;
        exportError = null;

        try
        {
            var data = await Fetch(loadedPreset, filter, ExportTop, pageCts.Token);

            // Kỳ báo cáo không vượt quá lúc xuất: "Hôm nay" chỉ tới giờ hiện tại
            DateTime now = GioViet.Now;
            DateTime to = filter.To is { } end && end < now ? end : now;

            await Exporter.ExportExcelAsync(
                new(filter.From ?? now.Date, to, now, data.TongQuan, data.DonVi, data.TheoMoc, data.Mon));
        }
        catch (ApiException ex)
        {
            exportError = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        catch (JSException ex)
        {
            Logger.LogError(ex, "Tải file Excel thất bại.");
            exportError = "Không tải được file. Hãy tải lại trang (Ctrl + F5) rồi thử lại.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Dựng file Excel thất bại.");
            exportError = "Không xuất được file Excel. Vui lòng thử lại.";
        }
        finally
        {
            exporting = false;
        }
    }

    // =========================================================================
    // CHỮ TRÊN THẺ SỐ LIỆU VÀ BIỂU ĐỒ
    // =========================================================================

    /// <summary>Khác DinhDang.Money: khoảng trắng không ngắt, để "đ" không rớt xuống dòng khi thẻ hẹp.</summary>
    private static string Money(decimal value) => value.ToString("N0", Vi) + "\u00A0đ";

    /// <summary>Tiền kho, null khi có dòng lịch sử kho chưa có giá.</summary>
    private static string MoneyOrMissing(decimal? value) => value is { } v ? Money(v) : BaoCaoDoanhThu.ThieuGiaNhap;

    private static string AxisLabel(object value) => AxisScale.Label(Convert.ToDecimal(value));

    /// <summary>
    /// Nhãn trục thời gian: nhiều cột thì chỉ ghi khoảng 8 nhãn cách đều (điện thoại 4) để chữ không dính nhau,
    /// đếm ngược từ cột cuối nên giờ hiện tại / hôm nay luôn có nhãn.
    /// </summary>
    private string CategoryLabel(object value)
    {
        int every = (int)Math.Ceiling(points.Count / (Narrow ? 4.0 : 8.0));
        int index = points.FindIndex(p => p.Moc == (string)value);
        return every <= 1 || (points.Count - 1 - index) % every == 0 ? (string)value : "";
    }

    /// <summary>Dòng ngày dưới cột 00:00, null với các cột khác.</summary>
    private string? MocPhu(object? value) => points.Find(p => p.Moc == Convert.ToString(value))?.MocPhu;

    /// <summary>Tọa độ SVG phải dùng dấu chấm, còn vi-VN viết dấu phẩy.</summary>
    private static string SvgSo(double so) => so.ToString(CultureInfo.InvariantCulture);

    public void Dispose()
    {
        pageCts.Cancel();
        loadCts?.Dispose();
        pageCts.Dispose();
    }
}
