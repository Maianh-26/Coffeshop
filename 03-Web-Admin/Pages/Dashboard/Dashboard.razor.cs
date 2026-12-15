using System.Globalization;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Pages.Dashboard;

/// <summary>
/// Tổng quan cho chủ quán: doanh thu thuần (api/v1/bao-cao/doanh-thu), món bán chạy (mon-ban-chay),
/// doanh thu theo giờ (gio-cao-diem — khi xem hôm nay, 24 giờ qua hoặc một ngày).
/// Bộ lọc thời gian: Utilities/DatePresets.Options, mặc định "Hôm nay" (dùng chung với Đơn hàng, Lịch sử kho).
/// </summary>
public partial class Dashboard : IDisposable
{
    [Inject]
    private DashboardService Reports { get; set; } = default!;

    [Inject]
    private ReportExporter Exporter { get; set; } = default!;

    [Inject]
    private ILogger<Dashboard> Logger { get; set; } = default!;

    private readonly CancellationTokenSource pageCts = new();
    private CancellationTokenSource? loadCts;   // lượt tải đang chạy; đổi bộ lọc giữa chừng thì hủy lượt cũ

    /// <summary>Mở trang / bấm Làm mới khi đang lọc → về hôm nay.</summary>
    private const string DefaultPreset = DatePresets.Default;

    /// <summary>Số món / topping lấy cho file Excel (tối đa backend cho phép); trang chỉ hiện top 5 món.</summary>
    private const int ExportTop = 50;

    /// <summary>Khoảng dài hơn số ngày này thì biểu đồ gom theo tháng.</summary>
    private const int MaxDailyPoints = 62;

    // ---- Bộ lọc: giống trang Đơn hàng — mốc nhanh áp dụng ngay, "Chọn khoảng ngày…" chỉ lọc khi bấm Áp dụng
    private string datePreset = DefaultPreset;      // lựa chọn đang hiện trong ô chọn
    private string appliedPreset = DefaultPreset;   // lựa chọn ĐANG ÁP DỤNG
    private DateTime? customFrom;                   // bản nháp 2 ô Từ ngày / Đến ngày
    private DateTime? customTo;
    private string? dateError;
    private DashboardFilter applied = new();        // khoảng đang chọn
    private DashboardFilter? loaded;                // khoảng của lần tải thành công gần nhất (file Excel xuất đúng khoảng này)
    private string loadedPreset = DefaultPreset;    // lựa chọn ứng với khoảng đó

    /// <summary>Màn hình điện thoại (MainLayout): bảng Món bán chạy ẩn cột "#" và để bảng tự chia cột.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Độ rộng cột trên màn hình rộng; điện thoại để bảng tự chia (không tràn ngang).</summary>
    private string? W(string width) => Narrow ? null : width;

    // ---- Dữ liệu
    private BaoCaoDoanhThu? report;
    private List<MonBanChay> bestSellers = [];
    private List<DongBaoCao> points = [];           // mọi mốc của biểu đồ, kể cả mốc không có doanh thu
    private AxisScale axis = AxisScale.For(0);

    private bool loading;
    private bool exporting;
    private string? error;
    private string? exportError;                    // lỗi của lần xuất Excel (tách riêng để không xóa lỗi tải trang)
    private string range = "";

    private static readonly CultureInfo Vi = new("vi-VN");


    private bool FiltersActive => appliedPreset != DefaultPreset;

    private string RefreshTitle => FiltersActive
        ? "Làm mới và về hôm nay"
        : "Làm mới báo cáo";

    // Khoảng trắng không ngắt: số tiền không bị tách khỏi "đ" khi xuống dòng
    private static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    /// <summary>Tiền kho (null = có dòng chưa có giá) → "Chưa đủ giá".</summary>
    private static string MoneyOrMissing(decimal? value) => value is { } v ? Money(v) : BaoCaoDoanhThu.ChuaDuGia;

    protected override Task OnInitializedAsync() => LoadAsync();

    // =========================================================================
    // KHOẢNG THỜI GIAN
    // =========================================================================

    /// <summary>
    /// Khoảng của một mốc nhanh, canh theo đơn vị của biểu đồ để mỗi cột là một giờ / một ngày trọn vẹn:
    /// 24 giờ qua = đúng 24 khung giờ (từ đầu giờ của 23 giờ trước tới hết giờ hiện tại — có mốc cuối để
    /// đơn tạo sau khi đồng hồ máy chủ qua giờ mới không bị gom chung với khung giờ đầu, vì API gom theo giờ trong ngày);
    /// Hôm nay = từ 00:00 tới hết hôm nay; 7 / 30 ngày qua = 7 / 30 ngày lịch, tính cả hôm nay.
    /// </summary>
    private static DashboardFilter RangeOf(string preset, DateTime now)
    {
        if (preset == DatePresets.Today)
            return new() { From = now.Date, To = Query.EndOfDay(now.Date) };

        if (preset == DatePresets.Last24h)
        {
            DateTime start = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(-23);
            return new() { From = start, To = start.AddHours(24).AddMilliseconds(-3) };
        }

        return RangeOfDays(preset, now);
    }

    private static DashboardFilter RangeOfDays(string preset, DateTime now) => preset switch
    {
        DatePresets.Last7 => new() { From = now.Date.AddDays(-6) },
        DatePresets.Last30 => new() { From = now.Date.AddDays(-29) },
        _ => new()
    };

    private static bool IsHourly(string preset, DashboardFilter f) =>
        preset is DatePresets.Today or DatePresets.Last24h
        || (preset == DatePresets.Custom && f.From is { } from && f.To is { } to && from.Date == to.Date);

    /// <summary>
    /// Khoảng ngày ngắn gọn ghi cạnh tiêu đề biểu đồ (file Excel tự ghi kỳ báo cáo chính xác từ TuLuc / DenLuc).
    /// Mọi lựa chọn của trang này đều có mốc đầu (không có "Tất cả thời gian").
    /// </summary>
    private static string Describe(string preset, DashboardFilter f)
    {
        DateTime from = f.From ?? GioViet.Today;

        if (preset == DatePresets.Today) return $"Hôm nay, {from:dd/MM/yyyy}";

        if (preset == DatePresets.Last24h) return $"Từ {from:HH:mm dd/MM/yyyy} đến nay";

        DateTime to = (f.To ?? GioViet.Today).Date;

        if (from.Date == to) return $"Ngày {from:dd/MM/yyyy}";

        return from.Year == to.Year
            ? $"{from:dd/MM} – {to:dd/MM/yyyy}"
            : $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";
    }

    private async Task OnDatePresetChanged()
    {
        dateError = null;

        if (datePreset == DatePresets.Custom)
        {
            // Mở 2 ô Từ / Đến, điền sẵn khoảng đang xem (hoặc hôm nay). Chưa tải cho tới khi bấm Áp dụng.
            customFrom = (applied.From ?? GioViet.Today).Date;
            customTo = (applied.To ?? GioViet.Today).Date;
            return;
        }

        appliedPreset = datePreset;
        await LoadAsync();
    }

    /// <summary>Xóa lỗi một nhịp rồi mới gán, để vùng live đọc lại cả khi lỗi trùng lần trước.</summary>
    private async Task ShowDateError(string message)
    {
        if (dateError == message)
        {
            dateError = null;
            StateHasChanged();
            await Task.Yield();
        }

        dateError = message;
    }

    private async Task ApplyCustomRange()
    {
        // Chỉ chọn một đầu → xem đúng ngày đó
        if (DatePresets.ValidateCustom(customFrom, customTo, out DateTime from, out DateTime to) is { } rangeError)
        {
            await ShowDateError(rangeError);
            return;
        }

        dateError = null;
        customFrom = from;
        customTo = to;
        applied = new DashboardFilter { From = from, To = Query.EndOfDay(to) };
        appliedPreset = DatePresets.Custom;

        await LoadAsync();
    }

    private async Task RefreshAll()
    {
        if (FiltersActive || datePreset != appliedPreset)
        {
            datePreset = DefaultPreset;
            appliedPreset = DefaultPreset;
            dateError = null;
        }

        await LoadAsync();
    }

    // =========================================================================
    // TẢI DỮ LIỆU
    // =========================================================================

    private async Task LoadAsync()
    {
        loadCts?.Cancel();
        loadCts?.Dispose();
        loadCts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        CancellationToken token = loadCts.Token;

        // Mốc nhanh tính lại theo thời điểm bấm, để "24 giờ qua" luôn tính tới lúc này
        if (appliedPreset != DatePresets.Custom)
            applied = RangeOf(appliedPreset, GioViet.Now);

        var current = new DashboardFilter { From = applied.From, To = applied.To };
        string preset = appliedPreset;
        bool hourly = IsHourly(preset, current);

        loading = true;
        error = null;
        exportError = null;     // lỗi xuất của khoảng trước không còn liên quan

        try
        {
            var revenueTask = Reports.GetRevenueAsync(current, token);
            var bestTask = Reports.GetBestSellersAsync(current, 5, token);
            var hoursTask = hourly ? Reports.GetPeakHoursAsync(current, token) : Task.FromResult(new List<GioCaoDiem>());

            await Task.WhenAll(revenueTask, bestTask, hoursTask);

            // Lượt này đã bị lượt mới thay thế → không ghi đè dữ liệu của lượt mới
            token.ThrowIfCancellationRequested();

            report = await revenueTask;
            bestSellers = await bestTask;

            (_, points) = hourly
                ? (DonViMoc.Gio, HourPoints(current.From!.Value, HourCount(preset, current), await hoursTask))
                : DayOrMonthPoints(current, report.TheoNgay);

            axis = AxisScale.For(points.Count == 0 ? 0 : points.Max(p => p.DoanhThu));
            range = Describe(preset, current);
            loaded = current;
            loadedPreset = preset;
        }
        catch (ApiException ex) when (!token.IsCancellationRequested)
        {
            // ApiException.Message luôn là câu tiếng Việt dành cho người dùng
            error = ex.Message;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Đổi bộ lọc khi đang tải (lượt mới đã thay) hoặc rời trang
        }
        finally
        {
            if (!token.IsCancellationRequested) loading = false;
        }
    }

    /// <summary>Hôm nay (hoặc chọn đúng ngày hôm nay): chỉ tới giờ hiện tại — không vẽ các giờ chưa tới. Còn lại 24 giờ.</summary>
    private static int HourCount(string preset, DashboardFilter f) =>
        preset != DatePresets.Last24h && f.From is { } from && from.Date == GioViet.Today
            ? GioViet.Now.Hour + 1
            : 24;

    /// <summary><paramref name="count"/> khung giờ liên tiếp bắt đầu từ <paramref name="start"/> (đầu giờ).</summary>
    private static List<DongBaoCao> HourPoints(DateTime start, int count, List<GioCaoDiem> hours)
    {
        var byHour = hours.ToDictionary(h => h.Gio);

        return Enumerable.Range(0, count)
            .Select(i =>
            {
                DateTime slot = start.AddHours(i);
                byHour.TryGetValue(slot.Hour, out var h);

                // Qua nửa đêm (không phải cột đầu): ghi thêm ngày dưới "00:00" để biết đâu là hôm qua / hôm nay
                string? newDay = i > 0 && slot.Hour == 0 ? slot.ToString("dd/MM", Vi) : null;

                return new DongBaoCao(
                    slot.ToString("HH:mm", Vi),
                    $"{slot:HH:mm}–{slot.AddHours(1):HH:mm} {slot:dd/MM/yyyy}",
                    h?.SoDon ?? 0,
                    h?.DoanhThu ?? 0,
                    slot,
                    newDay);
            })
            .ToList();
    }

    /// <summary>Theo ngày (điền đủ ngày không bán, cột 0) nếu khoảng ≤ 62 ngày, dài hơn thì gom theo tháng.</summary>
    private static (DonViMoc, List<DongBaoCao>) DayOrMonthPoints(DashboardFilter f, List<DoanhThuNgay> days)
    {
        var byDay = days.ToDictionary(d => d.Ngay);

        // Mọi lựa chọn của trang đều có mốc đầu (không có "Tất cả thời gian")
        DateOnly start = DateOnly.FromDateTime(f.From ?? GioViet.Today);

        DateOnly end = DateOnly.FromDateTime(f.To ?? GioViet.Today);
        if (days.Count > 0 && days.Max(d => d.Ngay) > end) end = days.Max(d => d.Ngay);

        int dayCount = end.DayNumber - start.DayNumber + 1;

        if (dayCount <= MaxDailyPoints)
        {
            return (DonViMoc.Ngay, Enumerable.Range(0, dayCount)
                .Select(i =>
                {
                    DateOnly day = start.AddDays(i);
                    byDay.TryGetValue(day, out var d);
                    return new DongBaoCao(day.ToString("dd/MM", Vi), day.ToString("dd/MM/yyyy", Vi), d?.SoDon ?? 0, d?.DoanhThu ?? 0, day.ToDateTime(TimeOnly.MinValue));
                })
                .ToList());
        }

        var months = new List<DongBaoCao>();

        for (var month = new DateOnly(start.Year, start.Month, 1); month <= end; month = month.AddMonths(1))
        {
            var inMonth = days.Where(d => d.Ngay.Year == month.Year && d.Ngay.Month == month.Month).ToList();
            string label = month.ToString("MM/yyyy", Vi);
            months.Add(new DongBaoCao(label, "Tháng " + label, inMonth.Sum(d => d.SoDon), inMonth.Sum(d => d.DoanhThu), month.ToDateTime(TimeOnly.MinValue)));
        }

        return (DonViMoc.Thang, months);
    }

    // =========================================================================
    // XUẤT BÁO CÁO
    // =========================================================================

    /// <summary>
    /// Xuất file Excel (.xlsx) đúng khoảng đang xem. Lúc bấm, tải lại TOÀN BỘ số liệu của khoảng đó (tổng quan,
    /// theo giờ nếu cần, top 50 món, top 50 topping) để mọi trang tính trong file tính tới cùng một thời điểm.
    /// Khoảng và lựa chọn được chốt trước lần chờ mạng đầu tiên → đổi bộ lọc giữa chừng không làm lệch file.
    /// </summary>
    private async Task ExportExcel()
    {
        if (loaded is null || loading || exporting) return;

        DashboardFilter filter = new() { From = loaded.From, To = loaded.To };
        string preset = loadedPreset;
        bool hourly = IsHourly(preset, filter);
        CancellationToken token = pageCts.Token;

        exporting = true;
        exportError = null;

        try
        {
            var revenueTask = Reports.GetRevenueAsync(filter, token);
            var hoursTask = hourly ? Reports.GetPeakHoursAsync(filter, token) : Task.FromResult(new List<GioCaoDiem>());
            var dishesTask = Reports.GetBestSellersAsync(filter, ExportTop, token);

            await Task.WhenAll(revenueTask, hoursTask, dishesTask);

            var revenue = await revenueTask;
            var (rowScale, rows) = hourly
                ? (DonViMoc.Gio, HourPoints(filter.From!.Value, HourCount(preset, filter), await hoursTask))
                : DayOrMonthPoints(filter, revenue.TheoNgay);

            // Kỳ báo cáo chính xác: từ mốc đầu tới mốc cuối, nhưng không vượt quá lúc xuất ("Hôm nay" → tới giờ hiện tại)
            DateTime now = GioViet.Now;
            DateTime to = filter.To is { } end && end < now ? end : now;
            DateTime from = filter.From ?? now.Date;   // mọi lựa chọn đều có mốc đầu; dự phòng = 00:00 hôm nay

            await Exporter.ExportExcelAsync(new BaoCaoXuat(
                from,
                to,
                now,
                revenue,
                rowScale,
                rows,
                await dishesTask));
        }
        catch (ApiException ex) when (!token.IsCancellationRequested)
        {
            // ApiException.Message luôn là câu tiếng Việt dành cho người dùng
            exportError = ex.Message;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Rời trang khi đang xuất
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
    // BIỂU ĐỒ
    // =========================================================================

    /// <summary>Nhãn trục tiền của biểu đồ: "0 đ", "200k đ", "1,5tr đ".</summary>
    private static string AxisLabel(object value) => AxisScale.Label(Convert.ToDecimal(value));

    /// <summary>
    /// Nhãn trục thời gian (luôn nằm thẳng, không xoay): nhiều mốc (30 ngày, 24 giờ) thì chỉ ghi khoảng 8 nhãn cách đều
    /// để chữ không dính nhau, đếm ngược từ mốc cuối nên giờ hiện tại / hôm nay luôn có chữ;
    /// số liệu từng cột vẫn xem được khi rê chuột.
    /// </summary>
    private string CategoryLabel(object value)
    {
        int every = (int)Math.Ceiling(points.Count / 8.0);
        int index = points.FindIndex(p => p.Moc == (string)value);
        return every <= 1 || (points.Count - 1 - index) % every == 0 ? (string)value : "";
    }

    /// <summary>Dòng ngày dưới cột (DongBaoCao.MocPhu), null nếu cột không có.</summary>
    private string? MocPhu(object? value) => points.Find(p => p.Moc == Convert.ToString(value))?.MocPhu;

    /// <summary>Tọa độ SVG luôn dùng dấu chấm (vi-VN viết 99,6 làm SVG đọc sai).</summary>
    private static string SvgSo(double so) => so.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public void Dispose()
    {
        loadCts?.Cancel();
        loadCts?.Dispose();
        pageCts.Cancel();
        pageCts.Dispose();
    }
}
