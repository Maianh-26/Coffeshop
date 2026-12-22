using System.Globalization;
using System.Text.Json;
using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>
/// Trang Đơn hàng — phần chức năng (giao diện ở Orders.razor). API: api/v1/don-hang. Các mục trong file, theo thứ tự:
/// nhận đơn trực tiếp (SignalR, <see cref="OrderRealtime"/>; tự tải lại định kỳ làm dự phòng) → tìm kiếm → tải danh sách →
/// lọc, sắp xếp, phân trang (máy chủ làm) → chọn đơn → đơn mới từ Tablet → đơn treo → phục vụ → thu tiền → tạo / sửa đơn →
/// hủy đơn → hóa đơn (chỉ xem) → thông báo kết quả → focus sau khi vẽ lại → dữ liệu của từng khối.
/// </summary>
public partial class Orders : IAsyncDisposable
{
    [Inject] private OrderService OrderApi { get; set; } = default!;
    [Inject] private ProductService ProductApi { get; set; } = default!;
    [Inject] private ToppingService ToppingApi { get; set; } = default!;
    [Inject] private IConfiguration Configuration { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private ILogger<Orders> Logger { get; set; } = default!;
    [Inject] private IServiceProvider Services { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private UnseenTabletOrders UnseenTablet { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthState { get; set; }

    /// <summary>Màn hình điện thoại (MainLayout): ẩn cột phụ của bảng.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    private const int PageSize = 20;
    private const int SoLuongToiDa = 50;   // backend: mỗi dòng món 1–50 ly
    // Luôn tự làm mới để nhận đơn từ Tablet (không có nút tắt — quầy không được bỏ lỡ đơn).
    // Đồng hồ chạy mỗi 3 giây: đang nối kênh trực tiếp thì chỉ tải khi có chuông hoặc đã quá 30 giây (bù chuông rơi);
    // mất kết nối thì tải mỗi 3 giây như trước.
    private const int RefreshSeconds = 3;
    private static readonly TimeSpan LiveFallbackRefresh = TimeSpan.FromSeconds(30);

    private readonly CancellationTokenSource pageCts = new();

    // Danh sách (phân trang ở máy chủ)
    private List<DonHang> orders = [];
    private int totalOrders;
    private int totalPages = 1;
    private int page = 1;
    private bool loading;
    private bool userLoading;   // lượt tải do người dùng thao tác (không tính lượt tự làm mới nền)
    private string? loadError;

    // Mỗi lần tải danh sách có token riêng: thao tác của người dùng hủy lần tải cũ (kể cả lượt làm mới nền)
    private CancellationTokenSource? loadCts;
    private Timer? autoRefreshTimer;
    private bool isAdmin;

    // Kênh trực tiếp: chuông chưa xử lý (đang mở hộp / đang tải thì để lượt đồng hồ kế tiếp tải) và lần tải nền gần nhất
    private OrderRealtime? realtime;
    private bool liveConnected;
    private bool liveEverConnected;     // đã từng nối được: phân biệt "Đang kết nối…" (lần đầu) với "Đang nối lại…"
    private bool bellPending;
    private DateTime lastAutoRefreshUtc = DateTime.UtcNow;

    // Bộ lọc / tìm kiếm / sắp xếp (các ô lọc sửa trực tiếp)
    private readonly OrderFilters filters = new();
    private bool filtersOpen;           // màn hình hẹp: khung bộ lọc đang mở
    private int searchVersion;          // tăng mỗi lần gõ, để lượt xử lý cũ không ghi đè lượt mới

    /// <summary>Mã đơn cần mở sẵn khi vào trang (nút Xem của thông báo đơn mới ở trang khác — Components/NewOrderNotice).</summary>
    [SupplyParameterFromQuery(Name = "don")]
    public int? Don { get; set; }

    // Đơn đang xem chi tiết — giữ riêng để không mất khi đơn trôi sang trang khác lúc tự làm mới
    private int? selectedId;
    private DonHang? selectedOrder;

    // Kết quả thao tác (dòng dưới nhóm nút) và đơn mà nó nói tới
    private string? alertMessage;
    private string alertType = "success";
    private int? alertOrderId;

    /// <summary>
    /// Máy chủ tìm trên toàn bộ danh sách (tham số <c>timKiem</c>, xem <see cref="ReloadForSearch"/>).
    /// Lọc thêm tại chỗ cùng quy tắc (mã đơn bắt đầu bằng số đã nhập, hoặc số nhận món trùng khớp) để bảng
    /// phản hồi ngay khi đang gõ, trước khi kết quả của máy chủ về.
    /// </summary>
    private List<DonHang> VisibleOrders =>
        filters.Search.Length == 0
            ? orders
            : orders.Where(o =>
                    o.MaDonHang.ToString(CultureInfo.InvariantCulture).StartsWith(filters.Search, StringComparison.Ordinal)
                    || o.SoNhanMon?.ToString(CultureInfo.InvariantCulture) == filters.Search)
                .ToList();

    private string EmptyText =>
        loading && orders.Count == 0
            ? "Đang tải đơn hàng…"
            : filters.Search.Length > 0 && (searchPending || loading)
                ? "Đang tìm…"
            : filters.Search.Length > 0
                ? $"Không có đơn khớp \"{filters.Search}\"."
            : !filters.Active
                ? "Hôm nay chưa có đơn hàng nào."
                : "Không tìm thấy đơn hàng nào phù hợp với bộ lọc.";

    protected override async Task OnInitializedAsync()
    {
        if (AuthState is not null)
        {
            isAdmin = (await AuthState).User.IsInRole(Roles.Admin);
        }

        // Đơn Tablet đã được báo khi đang ở trang khác: vẫn là "đơn mới" ở đây (thông báo đầu trang + nhãn Mới).
        // Đơn vừa đặt nên nằm trong cửa sổ dò đơn mới — CheckNewOrders lấy bản của chúng từ lần dò đầu.
        foreach (int id in UnseenTablet.TakeAll()) newOrderIds.Add(id);

        // Mở từ nút Xem của thông báo đó (orders?don=N): chọn sẵn đơn, lần tải đầu lấy chi tiết
        int? openFromNotice = Don;
        if (openFromNotice is int don)
        {
            selectedId = don;
            newOrderIds.Remove(don);   // mở xem rồi → hết là "đơn mới"
        }

        await LoadOrders();

        if (openFromNotice is not null)
        {
            if (selectedOrder is null && selectedId == openFromNotice)
            {
                selectedId = null;   // mã đơn sai / không tải được: không để kẹt khung chi tiết trống
            }
            else if (selectedOrder is not null)
            {
                // Chỉ cuộn / chuyển focus khi khung chi tiết đã có để vẽ
                scrollToDetail = true;
                focusDetailHeading = true;
                StateHasChanged();
            }

            // Bỏ ?don khỏi địa chỉ: tải lại trang / Back không mở lại đơn này
            Navigation.NavigateTo("orders", replace: true);
        }

        // Rời trang khi lần tải đầu chưa xong → Dispose đã chạy, không tạo timer nữa
        if (pageCts.IsCancellationRequested) return;

        autoRefreshTimer = new Timer(_ => _ = InvokeAsync(OnRefreshTick), null,
            TimeSpan.FromSeconds(RefreshSeconds), TimeSpan.FromSeconds(RefreshSeconds));

        realtime = ActivatorUtilities.CreateInstance<OrderRealtime>(Services);
        realtime.Bell += OnBell;
        realtime.StateChanged += OnLiveStateChanged;
        realtime.Start();
    }

    // =========================================================================
    // NHẬN ĐƠN TRỰC TIẾP (SignalR)
    // =========================================================================

    /// <summary>
    /// Máy chủ báo có đơn mới / đơn đổi → tải lại ngay (đang thao tác thì lượt đồng hồ kế tiếp sẽ tải).
    /// Không chờ lượt tải: client SignalR xử lý tin lần lượt, chờ ở đây thì một lượt tải chậm chặn các chuông sau.
    /// </summary>
    private Task OnBell() => InvokeAsync(() =>
    {
        bellPending = true;
        _ = AutoRefresh();
    });

    private Task OnLiveStateChanged() => InvokeAsync(() =>
    {
        liveConnected = realtime?.IsConnected == true;
        liveEverConnected |= liveConnected;
        StateHasChanged();
    });

    /// <summary>Lượt đồng hồ 3 giây: đang nhận trực tiếp mà không có chuông thì chỉ tải dự phòng mỗi 30 giây.</summary>
    private Task OnRefreshTick() =>
        liveConnected && !bellPending && DateTime.UtcNow - lastAutoRefreshUtc < LiveFallbackRefresh
            ? Task.CompletedTask
            : AutoRefresh();

    // =========================================================================
    // TÌM KIẾM
    // =========================================================================

    /// <summary>
    /// Ô tìm kiếm chỉ giữ chữ số (bỏ "#", chữ cái, khoảng trắng).
    /// Giá trị trong ô (<c>SearchText</c>) tách khỏi giá trị dùng để lọc (<c>Search</c>):
    /// bảng chỉ lọc theo chữ số nên không bao giờ bị lọc theo chuỗi có chữ cái rồi bật lại (gây giật màn hình).
    /// </summary>
    private async Task OnSearchInput(ChangeEventArgs e)
    {
        string raw = e.Value?.ToString() ?? "";
        string digits = new(raw.Where(char.IsAsciiDigit).Take(10).ToArray());

        int version = ++searchVersion;

        string previous = filters.Search;
        filters.Search = digits;
        filters.SearchHint = digits != raw;

        if (filters.SearchHint)
        {
            // Chuỗi đã lọc có thể trùng giá trị cũ → Blazor không vẽ lại và chữ cái vẫn nằm trong ô.
            // Vẽ một nhịp với chuỗi thô (chỉ ô nhập thay đổi, bảng giữ nguyên) rồi gán lại chuỗi chỉ có số.
            filters.SearchText = raw;
            StateHasChanged();
            await Task.Yield();

            // Gõ nhanh: phím sau đã xử lý trong lúc chờ → không ghi đè bằng giá trị cũ của phím này
            if (version != searchVersion) return;
        }

        filters.SearchText = digits;

        if (digits != previous) await ReloadForSearch();
    }

    private const int SearchDebounceMs = 350;
    private int searchReloadVersion;   // tăng mỗi lượt chờ tìm kiếm mới / nút Làm mới → lượt chờ cũ tự bỏ
    private bool searchPending;        // đang chờ debounce → tạm dừng tự làm mới (tránh tải từ khóa mới ở trang cũ)

    /// <summary>
    /// Gõ xong (ngừng gõ <see cref="SearchDebounceMs"/> ms) mới hỏi máy chủ, về trang 1.
    /// </summary>
    private async Task ReloadForSearch()
    {
        int version = ++searchReloadVersion;
        searchPending = true;

        try
        {
            await Task.Delay(SearchDebounceMs, pageCts.Token);
        }
        catch (OperationCanceledException)
        {
            return;   // rời trang
        }

        if (version != searchReloadVersion) return;

        searchPending = false;
        page = 1;
        await LoadOrders();
    }

    /// <summary>Bỏ lượt gõ / lượt chờ tìm kiếm đang dở (trước khi đổi bộ lọc bằng nút).</summary>
    private void CancelPendingSearch()
    {
        searchVersion++;
        searchReloadVersion++;
        searchPending = false;
    }

    // =========================================================================
    // TẢI DANH SÁCH
    // =========================================================================

    /// <param name="quiet">
    /// true = lượt làm mới nền: bỏ qua nếu đang tải, không xóa lỗi đang hiện.
    /// false = thao tác của người dùng: hủy lần tải đang chạy và tải theo bộ lọc / trang mới nhất.
    /// </param>
    /// <returns>true nếu lần tải này chạy xong (không bị lần tải mới hơn thay thế, không lỗi).</returns>
    private async Task<bool> LoadOrders(bool quiet = false)
    {
        if (quiet && loading) return false;

        loadCts?.Cancel();
        loadCts?.Dispose();

        CancellationTokenSource cts;

        try
        {
            cts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        }
        catch (ObjectDisposedException)
        {
            return false; // trang đã đóng
        }

        loadCts = cts;
        loading = true;
        bool completed = false;

        if (!quiet)
        {
            // Chỉ lượt tải do người dùng bấm mới xoay nút Làm mới / khóa nút Áp dụng (lượt nền tự làm mới thì không)
            userLoading = true;
            loadError = null;
        }

        // Mốc tính lại theo thời điểm hiện tại mỗi lần tải (kể cả lượt tự làm mới),
        // để "24 giờ qua" luôn đúng là 24 giờ tính tới lúc này
        if (filters.AppliedPreset != DatePresets.Custom)
        {
            filters.FromDate = DatePresets.From(filters.AppliedPreset, GioViet.Now);
            filters.ToDate = null;
        }

        try
        {
            // "Đã hủy" là trạng thái thanh toán CANCELLED; các trạng thái còn lại là trạng thái phục vụ
            bool cancelledOnly = filters.StatusFilter == TrangThaiPhucVus.CancelledFilter;

            // Đang ở trang khác / đang lọc → dò đơn mới bằng 1 request riêng, chạy song song với request chính
            // (trang 1 theo thứ tự mặc định "mới nhất trước" mới chứa sẵn các đơn mới nhất)
            string? requestedSort = filters.SortParam;
            // Mốc nhanh (Hôm nay / 24h / 7 / 30 ngày) không có mốc cuối → trang 1 "mới nhất trước" vẫn chứa các đơn mới nhất.
            // Trừ "Hôm nay" trong 30 phút đầu ngày: mốc 00:00 (giờ Việt Nam) tính trên đồng hồ máy khách, có thể lệch vài phút với máy chủ,
            // làm đơn vừa tạo (còn mang ngày hôm qua theo giờ máy chủ) nằm ngoài danh sách → dò riêng cho chắc.
            DateTime clock = GioViet.Now;
            bool openEndedPreset = filters.AppliedPreset != DatePresets.Custom
                                   && !(filters.AppliedPreset == DatePresets.Today && clock.TimeOfDay < TimeSpan.FromMinutes(30));
            bool unfilteredFirstPage = page == 1 && filters.StatusFilter == "" && filters.PaymentFilter == ""
                                       && openEndedPreset && requestedSort is null && filters.Search.Length == 0;

            // Lần tải đầu luôn dò bằng request riêng (ScanNewest), không dùng danh sách đang xem: mốc "đơn đã thấy" là mã lớn nhất
            // trong cửa sổ dò (đơn tạo trước cửa sổ không bao giờ là mới), không phải của danh sách đang lọc
            Task<PagedResult<DonHang>>? scanTask = unfilteredFirstPage && newOrdersInitialized
                ? null
                : ScanNewest(cts.Token);

            // Request chính lỗi / bị hủy thì scanTask không được await → "quan sát" lỗi của nó để không thành lỗi bị bỏ rơi
            _ = scanTask?.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);

            string? trangThai = cancelledOnly ? TrangThaiDon.Cancelled : (filters.PaymentFilter == "" ? null : filters.PaymentFilter);
            string? trangThaiPhucVu = cancelledOnly || filters.StatusFilter == "" ? null : filters.StatusFilter;
            string? timKiem = filters.Search.Length == 0 ? null : filters.Search;
            DateTime? tuNgay = filters.FromDate;
            DateTime? denNgay = filters.ToDate;

            // Lọc, tìm kiếm, sắp xếp và phân trang đều do máy chủ làm trên TOÀN BỘ dữ liệu:
            // web chỉ nhận đúng 1 trang (20 đơn), dù trong DB có bao nhiêu đơn.
            Task<PagedResult<DonHang>> FetchPage(int p) => OrderApi.GetPageAsync(
                p, PageSize,
                trangThai: trangThai,
                trangThaiPhucVu: trangThaiPhucVu,
                tuNgay: tuNgay,
                denNgay: denNgay,
                sapXep: requestedSort,
                timKiem: timKiem,
                ct: cts.Token);

            var result = await FetchPage(page);

            // Phản hồi của lượt tải cũ về sau khi đã có lượt mới (WASM không hủy kịp request đã xong):
            // bỏ qua, không ghi đè danh sách
            if (cts.IsCancellationRequested) return false;

            // Danh sách ngắn lại trong lúc đang xem trang cuối (đơn được phục vụ / hủy ở máy khác…)
            // → trang hiện tại không còn đơn nào: lùi về trang cuối còn dữ liệu và tải lại 1 lần
            if (result.Data.Count == 0 && result.Meta.Total > 0 && page > result.Meta.TotalPages)
            {
                page = Math.Max(1, result.Meta.TotalPages);
                result = await FetchPage(page);
                if (cts.IsCancellationRequested) return false;
            }

            orders = result.Data;
            totalOrders = result.Meta.Total;
            totalPages = Math.Max(1, result.Meta.TotalPages);
            loadError = null;

            await RefreshSelected(cts.Token);

            // Dò đơn mới từ Tablet KHÔNG phụ thuộc trang / bộ lọc đang xem.
            // Trang 1 không lọc: dùng lại danh sách vừa tải nếu nó đã phủ hết phần đơn mới
            // (ít hơn 1 trang, hoặc đơn cuối trang đã cũ hơn mốc) — nếu không, hỏi riêng máy chủ để khỏi sót.
            bool pageCoversNew = unfilteredFirstPage && newOrdersInitialized
                                 && (orders.Count < PageSize
                                     || orders.Min(o => o.MaDonHang) <= lastSeenOrderId);
            await CheckNewOrders(pageCoversNew ? orders : null, scanTask, cts.Token);
            await CheckStalePending(cts.Token);
            completed = !cts.IsCancellationRequested;
        }
        catch (ApiException ex)
        {
            if (!cts.IsCancellationRequested)
            {
                loadError = ex.Message;
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Bị thay bởi lần tải mới hơn, hoặc rời trang
        }
        finally
        {
            // Chỉ lần tải mới nhất mới được tắt cờ "đang tải"
            if (loadCts == cts)
            {
                loading = false;
                userLoading = false;
            }
        }

        return completed;
    }

    /// <summary>
    /// Cập nhật đơn đang xem: lấy từ trang vừa tải, nếu đơn không còn trong trang thì hỏi riêng máy chủ.
    /// </summary>
    private async Task RefreshSelected(CancellationToken ct)
    {
        if (selectedId is not { } id) return;

        var inPage = orders.FirstOrDefault(o => o.MaDonHang == id);

        // Trang vừa tải từ máy chủ đã có đơn này → dùng luôn; không có thì hỏi riêng máy chủ
        if (inPage is not null)
        {
            ShowOrder(inPage);
            return;
        }

        try
        {
            var fresh = await OrderApi.GetAsync(id, ct);
            if (selectedId != id) return;   // đã chuyển sang xem đơn khác trong lúc chờ

            ShowOrder(fresh);

            // Cập nhật luôn bản trong danh sách (không xếp lại; lần tải đầy đủ sau sẽ xếp đúng chỗ)
            int i = orders.FindIndex(o => o.MaDonHang == id);
            if (i >= 0) orders[i] = fresh;
        }
        catch (ApiException)
        {
            // Giữ bản đang hiển thị; lần làm mới sau sẽ thử lại
        }
    }

    private async Task AutoRefresh()
    {
        // Không làm mới khi đang thao tác (tránh danh sách nhảy dưới tay người dùng)
        if (loading || searchPending || orderForm is not null || cancelForm is not null || payConfirm is not null
            || pageCts.IsCancellationRequested || servingBusy)
        {
            return;
        }

        bellPending = false;
        lastAutoRefreshUtc = DateTime.UtcNow;
        await LoadOrders(quiet: true);
        StateHasChanged();
    }

    /// <summary>
    /// Thao tác bị máy chủ từ chối vì đơn vừa đổi ở máy khác (409: thu tiền, đổi bước, đổi số, sửa, hủy) — xử lý ở MỘT chỗ:
    /// đóng hộp đang mở (dữ liệu trong hộp đã cũ), báo ở dòng kết quả và tải lại để thấy trạng thái mới.
    /// </summary>
    private async Task OnConflict(int maDonHang)
    {
        orderForm = null;
        cancelForm = null;
        payConfirm = null;
        ShowConflict(maDonHang);
        if (selectedId == maDonHang) focusDetailHeading = true;   // hộp vừa đóng → focus về tiêu đề chi tiết, không rơi về <body>
        StateHasChanged();   // đóng hộp và báo ngay, không chờ tải xong danh sách
        await LoadOrders();
    }

    private void ShowConflict(int maDonHang) =>
        ShowAlert(maDonHang, $"Đơn #{maDonHang} vừa được thay đổi ở máy khác nên thao tác chưa thực hiện. Đã tải lại đơn, hãy kiểm tra rồi thao tác lại.", "error");

    // =========================================================================
    // LỌC, SẮP XẾP, PHÂN TRANG
    // =========================================================================

    /// <summary>Các lựa chọn của ô lọc trạng thái phục vụ.</summary>
    private static readonly string[] ServingFilters =
        [TrangThaiPhucVus.Waiting, TrangThaiPhucVus.Preparing, TrangThaiPhucVus.Served, TrangThaiPhucVus.CancelledFilter];

    private async Task OnDatePresetChanged()
    {
        filters.DateError = null;

        if (filters.DatePreset == DatePresets.Custom)
        {
            // Mở 2 ô Từ / Đến, điền sẵn khoảng đang lọc (hoặc hôm nay). Chưa lọc cho tới khi bấm Áp dụng.
            filters.CustomFrom = (filters.FromDate ?? GioViet.Today).Date;
            filters.CustomTo = (filters.ToDate ?? GioViet.Today).Date;
            return;
        }

        filters.AppliedPreset = filters.DatePreset;
        await ApplyFilter();
    }

    /// <summary>Xóa lỗi một nhịp rồi mới gán, để vùng live đọc lại cả khi lỗi trùng lần trước.</summary>
    private async Task ShowDateError(string message)
    {
        if (filters.DateError == message)
        {
            filters.DateError = null;
            StateHasChanged();
            await Task.Yield();
        }

        filters.DateError = message;
    }

    private async Task ApplyCustomRange()
    {
        if (DatePresets.ValidateCustom(filters.CustomFrom, filters.CustomTo, out DateTime from, out DateTime to) is { } rangeError)
        {
            await ShowDateError(rangeError);
            return;
        }

        filters.DateError = null;
        filters.CustomFrom = from;
        filters.CustomTo = to;
        filters.FromDate = from;
        filters.ToDate = to;
        filters.AppliedPreset = DatePresets.Custom;

        await ApplyFilter();
    }

    private DataTable<DonHang>? orderTable;

    // Trang / cột bảng đã báo lần gần nhất — để biết khi nào trang tự đổi (lọc → trang 1, Làm mới → bỏ sắp xếp)
    private int shownPage = 1;
    private string shownSort = OrderSortKeys.None;

    /// <summary>Độ rộng cột trên màn hình rộng; điện thoại để bảng tự chia (không tràn ngang).</summary>
    private string? W(string width) => Narrow ? null : width;

    private DonHang? SelectedRow => selectedId is { } id ? orders.Find(o => o.MaDonHang == id) : null;

    private void SelectRow(DonHang? order)
    {
        if (order is not null) SelectOrder(order.MaDonHang);
    }

    /// <summary>
    /// Bảng báo đổi trang hoặc bấm tiêu đề cột (RadzenDataGrid: bấm lần 1 thấp → cao, lần 2 cao → thấp, lần 3 bỏ sắp xếp).
    /// Đổi cột / chiều sắp xếp → về trang 1. Yêu cầu trùng trạng thái đang xem (bảng tự báo sau khi trang đổi trang) → bỏ qua.
    /// </summary>
    private async Task OnTableRequest(LoadDataArgs args)
    {
        var sort = args.Sorts?.FirstOrDefault(s => s.SortOrder is not null);
        shownPage = (args.Skip ?? 0) / PageSize + 1;
        shownSort = sort?.Property switch
        {
            nameof(DonHang.MaDonHang) => OrderSortKeys.Id,
            nameof(DonHang.TongTien) => OrderSortKeys.Total,
            _ => OrderSortKeys.None
        };
        bool desc = shownSort != OrderSortKeys.None && sort?.SortOrder == SortOrder.Descending;

        bool sortChanged = shownSort != filters.SortKey || desc != filters.SortDesc;
        int next = sortChanged ? 1 : Math.Clamp(shownPage, 1, totalPages);
        if (!sortChanged && next == page) return;

        filters.SortKey = shownSort;
        filters.SortDesc = desc;
        page = next;
        await LoadOrders();
    }

    /// <summary>Sau khi vẽ: trang vừa tự đổi số trang / bỏ sắp xếp thì đưa bảng về cho khớp.</summary>
    private async Task SyncTable()
    {
        if (orderTable is null) return;

        // Làm mới → bỏ mũi tên trên tiêu đề cột
        if (filters.SortKey == OrderSortKeys.None && shownSort != OrderSortKeys.None)
        {
            shownSort = OrderSortKeys.None;
            await orderTable.ResetAsync();
        }
        // Lọc → trang 1, danh sách ngắn lại → bảng hiện đúng trang đó
        else if (page != shownPage)
        {
            shownPage = page;
            await orderTable.GoToPageAsync(page);
        }
    }

    private async Task ApplyFilter()
    {
        // Lọc "Đã hủy" không đi cùng lọc thanh toán (đơn hủy không còn chưa/đã thanh toán)
        if (filters.StatusFilter == TrangThaiPhucVus.CancelledFilter) filters.PaymentFilter = "";

        page = 1;
        await LoadOrders();
    }

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc / tìm kiếm, về trang 1 và tải lại danh sách mới nhất.</summary>
    private async Task RefreshAll()
    {
        CancelPendingSearch();
        filters.Reset();
        page = 1;

        staleCheckedAt = DateTime.MinValue;   // đếm lại đơn treo ngay

        // Tải lại là thao tác thường xuyên: KHÔNG hiện thông báo "Đã tải lại…" (giống các trang khác — yêu cầu chủ quán).
        // Biểu tượng xoay khi đang tải là đủ phản hồi; chỉ hiện lỗi nếu tải thất bại.
        ClearAlert();
        await LoadOrders();
    }

    // =========================================================================
    // CHỌN ĐƠN
    // =========================================================================

    // Cờ yêu cầu cuộn tới khung chi tiết sau khi vẽ lại (màn hình hẹp)
    private bool scrollToDetail;

    private void SelectOrder(int id)
    {
        // Đơn có thể không nằm trong trang đang xem (bấm "Xem" trên thông báo đơn mới khi đang ở trang khác / đang lọc)
        var order = orders.FirstOrDefault(o => o.MaDonHang == id)
                    ?? newOrderCache.GetValueOrDefault(id)
                    ?? (selectedOrder?.MaDonHang == id ? selectedOrder : null);

        // Mở xem rồi → hết là "đơn mới"
        newOrderIds.Remove(id);

        selectedId = id;
        receiptOrderId = null;
        ShowOrder(order);
        scrollToDetail = true;
    }

    /// <summary>
    /// Gán đơn cho khung chi tiết (mọi chỗ đổi <see cref="selectedOrder"/> đều qua đây). Mở đơn khác → khối phục vụ và
    /// hình thức thu tiền về theo đơn đó; bản mới hơn của cùng đơn → chỉ đồng bộ ô số nhận món.
    /// </summary>
    private void ShowOrder(DonHang? order)
    {
        bool sameOrder = order is not null && order.MaDonHang == selectedOrder?.MaDonHang;
        bool newCopy = !ReferenceEquals(order, selectedOrder);
        selectedOrder = order;
        if (order is null) return;

        if (!sameOrder)
        {
            serving = new ServingState { PickupInput = order.SoNhanMon, PickupServerValue = order.SoNhanMon };
            payMethod = order.PhuongThucThanhToan ?? PhuongThucThanhToans.Cash;   // khách chưa chọn → gợi ý tiền mặt
        }
        else if (newCopy)
        {
            SyncPickupInput(order);
        }

        // Đang hỏi thu tiền mà đơn đã được thu / hủy ở máy khác → đóng hẳn hộp. Chỉ ẩn hộp thì trang vẫn coi như đang thao tác:
        // ngừng tự làm mới (không nhận đơn mới) và hộp tự bật lên ở đơn chưa thu mở sau đó
        if (payConfirm is { } dialog && order.TrangThaiThanhToan != TrangThaiDon.Pending)
        {
            payConfirm = null;
            focusDetailHeading = true;
            if (!dialog.Saving) ShowConflict(order.MaDonHang);   // đang ghi dở thì ConfirmPay báo kết quả
        }
    }

    /// <summary>Thay bản của đơn trong danh sách và khung chi tiết bằng bản máy chủ vừa trả về.</summary>
    private void Replace(DonHang updated)
    {
        int index = orders.FindIndex(o => o.MaDonHang == updated.MaDonHang);
        if (index >= 0) orders[index] = updated;

        if (selectedId == updated.MaDonHang) ShowOrder(updated);
    }

    private void CloseDetail()
    {
        focusRowId = selectedId; // đóng xong đưa focus về dòng vừa xem, không để rơi về <body>
        selectedId = null;
        ShowOrder(null);
        receiptOrderId = null;
    }

    // =========================================================================
    // ĐƠN MỚI TỪ TABLET
    // =========================================================================

    private const int NewOrderScan = 30;                       // số đơn mới nhất xem lại mỗi lần dò
    private readonly HashSet<int> newOrderIds = [];            // đơn mới chưa mở xem (đánh dấu "Mới" + thông báo)
    private readonly Dictionary<int, DonHang> newOrderCache = [];
    private bool newOrdersInitialized;
    private bool newBannerHidden;
    private int lastSeenOrderId;

    /// <summary>
    /// Request dò đơn mới: <see cref="NewOrderScan"/> đơn mới nhất kể từ <see cref="ScanFrom"/>. Không dò trên cả bảng:
    /// máy chủ phải đếm tổng mọi đơn (đo trên 1 triệu đơn: 259 ms → 17 ms). Danh sách sắp "mới nhất trước" theo giờ tạo và
    /// cửa sổ lọc cùng cột đó → các đơn đầu của cửa sổ trùng các đơn mới nhất toàn hệ thống.
    /// </summary>
    private Task<PagedResult<DonHang>> ScanNewest(CancellationToken ct) =>
        OrderApi.GetPageAsync(1, NewOrderScan, tuNgay: ScanFrom(), ct: ct);

    /// <summary>
    /// Đầu cửa sổ dò: 00:00 hôm qua (rộng hơn "Hôm nay" để đồng hồ máy khách lệch máy chủ không làm sót đơn), lùi xa hơn
    /// nếu còn đơn "Mới" cũ hơn — bản lưu của đơn "Mới" chỉ được cập nhật (và bỏ khi đơn đã phục vụ / hủy ở máy khác) từ
    /// kết quả dò, nên mọi đơn "Mới" phải luôn nằm trong cửa sổ. Tính lại mỗi lần dò.
    /// </summary>
    private DateTime ScanFrom() =>
        newOrderCache.Values.Select(o => o.ThoiGianTao).Append(GioViet.Today.AddDays(-1)).Min();

    /// <summary>
    /// Dò đơn mới từ Tablet trên toàn bộ dữ liệu (không theo trang / bộ lọc đang xem).
    /// <paramref name="newestFirst"/> = trang 1 không lọc vừa tải (dùng lại, khỏi gọi thêm); null = hỏi riêng máy chủ.
    /// Lần đầu chỉ ghi nhận mã đơn lớn nhất, không báo (đơn có sẵn khi mở trang không tính là "mới").
    /// </summary>
    private async Task CheckNewOrders(List<DonHang>? newestFirst, Task<PagedResult<DonHang>>? scanTask, CancellationToken ct)
    {
        try
        {
            if (newestFirst is null)
            {
                newestFirst = (await (scanTask ?? ScanNewest(ct))).Data;
            }
            else if (scanTask is not null)
            {
                await scanTask; // không dùng tới, chỉ để không bỏ rơi task đang chạy
            }
        }
        catch (ApiException ex)
        {
            // Không làm phiền người dùng: lần làm mới sau sẽ thử lại
            Logger.LogWarning("Không dò được đơn mới: {Message}", ex.Message);
            return;
        }

        int maxId = newestFirst.Count == 0 ? 0 : newestFirst.Max(o => o.MaDonHang);

        if (newOrdersInitialized)
        {
            var arrived = newestFirst.Where(o => o.MaDonHang > lastSeenOrderId && o.MaNguoiDung is null).ToList();

            if (arrived.Count > 0)
            {
                foreach (var o in arrived) newOrderIds.Add(o.MaDonHang);
                newBannerHidden = false; // có đơn mới nữa → hiện lại thông báo dù trước đó đã ẩn
                await AnnounceNewOrders(arrived);
            }
        }

        // Cập nhật bản lưu của các đơn mới (để mở được chi tiết khi đơn không nằm trong trang đang xem)
        foreach (var o in newestFirst.Where(o => newOrderIds.Contains(o.MaDonHang)))
        {
            newOrderCache[o.MaDonHang] = o;
        }

        // Đơn đã bị hủy hoặc đã phục vụ xong ở máy khác thì thôi báo (không lọc theo "đã thanh toán":
        // đơn chuyển khoản trên tablet tự sang PAID ngay nhưng vẫn cần nhân viên xử lý); bỏ bản lưu của đơn không còn "mới"
        newOrderIds.RemoveWhere(id => newOrderCache.GetValueOrDefault(id) is { DangPhucVu: false });
        foreach (int id in newOrderCache.Keys.Where(id => !newOrderIds.Contains(id)).ToList())
        {
            newOrderCache.Remove(id);
        }

        lastSeenOrderId = Math.Max(lastSeenOrderId, maxId);
        newOrdersInitialized = true;
    }

    // Thông báo nổi + âm báo khi đơn mới tới (chủ quán tắt được tiếng, nhớ theo trình duyệt)
    private static readonly TimeSpan ToastDuration = TimeSpan.FromSeconds(5);
    private string? toastText;
    private CancellationTokenSource? toastCts;
    private bool soundMuted;

    /// <summary>Hiện thông báo nổi vài giây và phát âm báo (nếu không tắt tiếng) cho các đơn vừa tới.</summary>
    private async Task AnnounceNewOrders(List<DonHang> arrived)
    {
        if (pageCts.IsCancellationRequested) return;   // vừa rời trang trong lúc dò: không báo, không kêu

        toastText = arrived.Count == 1
            ? $"Đơn mới #{arrived[0].MaDonHang} từ Tablet"
            : $"{arrived.Count} đơn mới từ Tablet";
        _ = HideToastLater();

        if (soundMuted) return;
        try
        {
            await JS.InvokeVoidAsync(JsPlayNewOrderSound);
        }
        catch (JSException)
        {
            // Âm báo chỉ là tiện ích: trình duyệt chặn / còn app.js cũ thì bỏ qua
        }
    }

    private async Task HideToastLater()
    {
        toastCts?.Cancel();
        toastCts?.Dispose();
        toastCts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        try
        {
            await Task.Delay(ToastDuration, toastCts.Token);
            toastText = null;
            StateHasChanged();
        }
        catch (OperationCanceledException)
        {
            // Có đơn mới nữa (đếm lại từ đầu) hoặc rời trang
        }
    }

    private async Task ToggleSound()
    {
        soundMuted = !soundMuted;
        try
        {
            await JS.InvokeVoidAsync(JsSetNewOrderSoundMuted, soundMuted);
            if (!soundMuted) await JS.InvokeVoidAsync(JsPlayNewOrderSound);   // bật lại thì kêu thử một lần
        }
        catch (JSException)
        {
            // Không lưu được lựa chọn thì vẫn áp dụng trong lần mở trang này
        }
    }

    private const string JsPlayNewOrderSound = "appHelpers.playNewOrderSound";
    private const string JsSetNewOrderSoundMuted = "appHelpers.setNewOrderSoundMuted";
    private const string JsIsNewOrderSoundMuted = "appHelpers.isNewOrderSoundMuted";

    /// <summary>Đơn mới chưa xem, cũ nhất trước (đơn đến trước xử lý trước).</summary>
    private List<DonHang> UnseenNewOrders =>
        newOrderIds.Select(id => newOrderCache.GetValueOrDefault(id))
            .OfType<DonHang>()
            .OrderBy(o => o.MaDonHang)
            .ToList();

    private void OpenFromBanner(int id)
    {
        SelectOrder(id);
        focusDetailHeading = true;
    }

    /// <summary>Ẩn thông báo đơn mới; nút × biến mất nên đưa focus về nút "Tạo đơn tại quầy" (không để rơi về &lt;body&gt;).</summary>
    private void HideNewBanner()
    {
        newBannerHidden = true;
        focusCreateButton = true;
    }

    // =========================================================================
    // ĐƠN TREO (chưa thu tiền từ trước hôm nay)
    // =========================================================================

    private static readonly TimeSpan StaleCheckEvery = TimeSpan.FromSeconds(60);
    private int stalePendingCount;
    private DateTime? stalePendingOldest;
    private DateTime staleCheckedAt = DateTime.MinValue;

    /// <summary>
    /// Đếm đơn PENDING tạo trước 00:00 hôm nay (1 request, lấy kèm đơn cũ nhất). Hỏi tối đa mỗi <see cref="StaleCheckEvery"/>;
    /// lần tải đầu, nút Làm mới, thu tiền / hủy đơn đặt lại <see cref="staleCheckedAt"/> để hỏi ngay lượt sau. Lỗi thì bỏ qua.
    /// </summary>
    private async Task CheckStalePending(CancellationToken ct)
    {
        if (DateTime.UtcNow - staleCheckedAt < StaleCheckEvery) return;

        try
        {
            var result = await OrderApi.GetPageAsync(1, 1,
                trangThai: TrangThaiDon.Pending,
                denNgay: GioViet.Today.AddDays(-1),
                sapXep: OrderSortKeys.Id,   // cũ nhất trước
                ct: ct);

            stalePendingCount = result.Meta.Total;
            stalePendingOldest = result.Data.FirstOrDefault()?.ThoiGianTao;
            staleCheckedAt = DateTime.UtcNow;
        }
        catch (ApiException ex)
        {
            Logger.LogWarning("Không đếm được đơn treo: {Message}", ex.Message);
        }
    }

    /// <summary>Lọc đúng các đơn treo: chưa thu, tạo từ ngày của đơn cũ nhất tới hết hôm qua.</summary>
    private async Task ShowStalePending()
    {
        if (stalePendingOldest is not { } oldest) return;

        DateTime yesterday = GioViet.Today.AddDays(-1);
        DateTime from = oldest.Date <= yesterday ? oldest.Date : yesterday;

        CancelPendingSearch();
        filters.ShowPendingBetween(from, yesterday);

        page = 1;
        await LoadOrders();
    }

    // =========================================================================
    // PHỤC VỤ: số nhận món và bước phục vụ
    // =========================================================================

    private ServingState serving = new();       // ô số nhận món + lỗi của đơn đang xem (tạo mới khi chuyển đơn)
    private bool servingBusy;                   // đang lưu số / đổi bước (trang tạm dừng tự làm mới)
    private ElementReference pickupInputRef;
    private ElementReference confirmFirstButton;
    private ElementReference stepErrorRef;
    private bool focusConfirmButton;
    private bool focusStepError;

    /// <summary>Đơn đang xem chưa thu tiền → chưa được xác nhận đã phục vụ.</summary>
    private bool ChuaThu => selectedOrder?.TrangThaiThanhToan == TrangThaiDon.Pending;

    /// <summary>
    /// Đồng bộ ô "Số nhận món" với dữ liệu máy chủ. Khi người dùng đang gõ dở thì giữ nguyên chữ họ gõ,
    /// nhưng nếu máy khác vừa đổi số của chính đơn này thì báo và nạp lại số mới — tránh lưu đè (vd. xóa mất số).
    /// </summary>
    private void SyncPickupInput(DonHang order)
    {
        if (!serving.PickupDirty)
        {
            serving.PickupInput = order.SoNhanMon;
        }
        else if (order.SoNhanMon != serving.PickupServerValue)
        {
            serving.PickupInput = order.SoNhanMon;
            serving.PickupDirty = false;
            serving.PickupError = order.SoNhanMon is { } so
                ? $"Số nhận món của đơn này vừa được đổi ở máy khác thành {so}. Kiểm tra lại trước khi đổi."
                : "Số nhận món của đơn này vừa được bỏ ở máy khác. Kiểm tra lại trước khi nhập.";
        }

        serving.PickupServerValue = order.SoNhanMon;
    }

    /// <summary>Chọn "Nhập số nhận món" trong hộp hỏi lại: đóng hộp và đưa con trỏ vào ô nhập số.</summary>
    private async Task FocusPickupInput()
    {
        serving.ConfirmNoPickup = false;
        StateHasChanged();
        await Task.Yield();

        await pickupInputRef.FocusSafelyAsync(); // ô nhập có thể đã biến mất (đơn vừa đổi trạng thái)
    }

    /// <summary>Escape trong hộp hỏi lại = Quay lại.</summary>
    private void CloseConfirmOnEscape(KeyboardEventArgs e)
    {
        if (e.Key == "Escape") serving.ConfirmNoPickup = false;
    }

    private void OnPickupInput(ChangeEventArgs e)
    {
        serving.ConfirmNoPickup = false; // đang nhập số → bỏ hộp hỏi lại
        serving.PickupError = null;      // và bỏ lỗi của lần nhập trước
        serving.PickupInput = int.TryParse(e.Value?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : null;
        serving.PickupDirty = true;
    }

    private async Task PickupKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && selectedOrder is { } order) await SavePickupNumber(order);
    }

    /// <returns>Đơn vừa lưu số (đúng đơn được truyền vào), hoặc null nếu không lưu / lỗi.</returns>
    private async Task<DonHang?> SavePickupNumber(DonHang order)
    {
        var state = serving;   // giữ của đúng đơn này: người dùng có thể bấm sang đơn khác trong lúc chờ máy chủ
        if (servingBusy || state.PickupInput == order.SoNhanMon) return null;

        if (SoNhanMons.KiemTra(state.PickupInput) is { } loiSo)
        {
            state.PickupError = loiSo;
            return null;
        }

        servingBusy = true;
        state.PickupError = null;

        try
        {
            var updated = await OrderApi.SetPickupNumberAsync(order.MaDonHang, state.PickupInput, pageCts.Token);
            state.PickupDirty = false;
            Replace(updated);
            ShowAlert(updated.MaDonHang, updated.SoNhanMon is { } so
                ? $"Đã gán số nhận món {so} cho đơn #{updated.MaDonHang}."
                : $"Đã bỏ số nhận món của đơn #{updated.MaDonHang}.", "success");
            return updated;
        }
        catch (ApiException ex) when (ex.Status == 409 && ex.Code != ApiErrorCodes.PickupNumberInUse)
        {
            await OnConflict(order.MaDonHang);
        }
        catch (ApiException ex)
        {
            state.PickupError = ex.Message;   // số đang được đơn khác dùng / số không hợp lệ: báo ngay cạnh ô nhập
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            servingBusy = false;
        }

        return null;
    }

    private async Task SetServing(DonHang order, string status, bool confirmed = false)
    {
        if (servingBusy) return;

        var ct = pageCts.Token;   // lấy trước khi chờ: rời trang giữa hai lần gọi thì pageCts đã đóng
        var state = serving;
        int? savedNumber = null; // số vừa được lưu kèm trong cùng lần bấm (để báo gộp)

        if (status == TrangThaiPhucVus.Preparing && !confirmed)
        {
            if (state.PickupDirty && state.PickupInput != order.SoNhanMon)
            {
                // Ô bị xóa trống / gõ giá trị không hợp lệ trong lúc đơn đang có số → không âm thầm bắt đầu với số cũ
                if (state.PickupInput is null)
                {
                    state.PickupError = "Ô số nhận món đang trống hoặc không hợp lệ. Nhập lại số, hoặc bấm Lưu số để bỏ số.";
                    return;
                }

                // Đã gõ số nhưng chưa bấm "Lưu số" → lưu luôn rồi mới bắt đầu (đỡ một lần bấm, không mất số đã gõ).
                // Dùng đúng đơn vừa lưu: người dùng có thể đã bấm sang đơn khác trong lúc chờ máy chủ.
                if (await SavePickupNumber(order) is not { } saved) return; // số trùng / sai → lỗi đã hiện cạnh ô nhập
                order = saved;
                savedNumber = saved.SoNhanMon;
                StateHasChanged();   // hiện số vừa lưu ngay, không chờ đổi bước
            }

            // Chưa có số nhận món → hỏi lại trước
            if (order.SoNhanMon is null)
            {
                state.ConfirmNoPickup = true;
                focusConfirmButton = true;
                return;
            }
        }

        state.ConfirmNoPickup = false;

        servingBusy = true;
        state.StepError = null;
        state.Shortages = [];

        try
        {
            var updated = await OrderApi.SetServingStatusAsync(order.MaDonHang, status, ct);
            Replace(updated);
            ShowAlert(updated.MaDonHang, status == TrangThaiPhucVus.Served
                ? $"Đơn #{updated.MaDonHang} đã phục vụ.{(updated.SoNhanMon is { } so ? $" Số {so} đã được giải phóng." : "")}"
                : savedNumber is { } no
                    ? $"Đã gán số {no} và bắt đầu chuẩn bị đơn #{updated.MaDonHang}."
                    : $"Đơn #{updated.MaDonHang} đang được chuẩn bị.", "success");

            // Nút vừa bấm bị thay bằng nút bước kế tiếp (hoặc biến mất) → đưa focus về tiêu đề khung chi tiết
            if (selectedId == updated.MaDonHang) focusDetailHeading = true;
        }
        catch (ApiException ex) when (ex.Status == 409)
        {
            await OnConflict(order.MaDonHang);
        }
        catch (ApiException ex)
        {
            state.StepError = ex.Message;
            state.Shortages = ReadShortages(ex);
            focusStepError = state == serving;   // nút vừa bấm có thể đã bị thay (hộp hỏi số) → đưa focus vào khung lỗi
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            servingBusy = false;
        }
    }

    // =========================================================================
    // THU TIỀN
    // =========================================================================

    private static readonly string[] PayMethods = [PhuongThucThanhToans.Cash, PhuongThucThanhToans.QrTransfer];

    private string payMethod = PhuongThucThanhToans.Cash;   // hình thức đang chọn ở khối thu tiền
    private PayConfirm? payConfirm;                         // hộp hỏi lại thu tiền (null = đóng)
    private ElementReference payButtonRef;
    private bool focusPayButton;                            // đóng hộp hỏi lại mà không ghi gì → focus về nút thu tiền

    /// <summary>Bấm nút thu tiền → mở hộp hỏi lại (chưa ghi gì).</summary>
    private void OpenPayConfirm(string method)
    {
        ClearAlert();
        payConfirm = new PayConfirm(method);
    }

    /// <summary>Đóng / Escape / bấm nền: không ghi gì.</summary>
    private void ClosePayConfirm()
    {
        if (payConfirm is { Saving: true }) return;

        payConfirm = null;
        focusPayButton = true;
    }

    private async Task ConfirmPay()
    {
        if (payConfirm is not { Saving: false } dialog || selectedOrder is not { } order) return;

        dialog.Saving = true;
        dialog.Error = null;

        try
        {
            // Không gửi "tiền khách đưa": nhân viên chỉ xác nhận đã thu đủ tiền
            var result = await OrderApi.PayAsync(order.MaDonHang, new ThanhToanRequest { PhuongThucThanhToan = dialog.Method }, pageCts.Token);
            OnPaid(result.DonHang);
        }
        catch (ApiException ex) when (ex.Status == 409)
        {
            await OnConflict(order.MaDonHang);
        }
        catch (ApiException ex)
        {
            if (payConfirm == dialog) dialog.Error = ex.Message;
            else ShowAlert(order.MaDonHang, ex.Message, "error");   // hộp đã đóng vì đơn vừa đổi (ShowOrder): báo ở dòng kết quả
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            dialog.Saving = false;
        }
    }

    private void OnPaid(DonHang paid)
    {
        payConfirm = null;
        Replace(paid);
        staleCheckedAt = DateTime.MinValue;   // lượt tải sau đếm lại đơn treo

        // Chủ quán P19: không hiện khung "Cảnh báo kho" sau thu tiền (thu tiền không trừ kho; xem sắp hết ở trang Kho)
        ShowAlert(paid.MaDonHang,
            $"Đơn #{paid.MaDonHang} đã thanh toán {Money(paid.TongTien)} ({PhuongThucThanhToans.Label(paid.PhuongThucThanhToan)}).",
            "success");

        // Khối thanh toán vừa biến mất → đưa tiêu điểm về tiêu đề chi tiết (không rơi về <body>);
        // màn hẹp: tiêu đề cuộn vào tầm nhìn, ngay dưới là dòng kết quả
        if (selectedId == paid.MaDonHang) focusDetailHeading = true;
    }

    // =========================================================================
    // TẠO ĐƠN TẠI QUẦY / SỬA ĐƠN
    // =========================================================================

    private OrderForm? orderForm;   // hộp tạo / sửa đơn (null = đóng); các món đang lên nằm trong OrderForm, cuối file

    private async Task OpenCreateOrder()
    {
        ClearAlert(); // như các trang khác: mở thao tác mới thì bỏ thông báo của thao tác trước
        orderForm = new OrderForm(null);
        await LoadMenu(orderForm);
    }

    /// <summary>Sửa đơn: mở lại hộp thoại tạo đơn với các món hiện có (chỉ đơn chưa thanh toán, chưa bắt đầu pha).</summary>
    private async Task OpenEditOrder()
    {
        if (selectedOrder is not { CoTheSua: true } order) return;

        ClearAlert();
        orderForm = new OrderForm(order);
        await LoadMenu(orderForm);
    }

    private void CloseOrderForm()
    {
        if (orderForm is not { Saving: true }) orderForm = null;
    }

    /// <summary>Tải thực đơn mỗi lần mở hộp: món hết nguyên liệu / tạm hết sẽ không xuất hiện.</summary>
    private async Task LoadMenu(OrderForm form)
    {
        form.MenuLoading = true;

        try
        {
            var menuTask = ProductApi.GetSellableAsync(pageCts.Token);
            var toppingTask = ToppingApi.GetAllAsync(ct: pageCts.Token);

            form.Menu = (await menuTask).OrderBy(m => m.TenDanhMuc).ThenBy(m => m.TenMon).ToList();
            form.AvailableToppings = (await toppingTask).Where(t => t.ConHang && !t.NgungBan && t.DuNguyenLieu).ToList();

            if (form.Menu.Count == 0)
            {
                form.MenuError = "Hiện không có món nào bán được (hết hàng hoặc thiếu nguyên liệu).";
            }

            form.ResetBuilder();
        }
        catch (ApiException ex)
        {
            form.MenuError = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            form.MenuLoading = false;
        }
    }

    private async Task SaveOrder()
    {
        if (orderForm is not { Saving: false } form) return;

        if (form.Lines.Count == 0)
        {
            form.SaveError = "Vui lòng thêm ít nhất một món vào đơn hàng trước khi lưu.";
            return;
        }

        form.Saving = true;
        form.SaveError = null;
        form.Shortages = [];

        try
        {
            var saved = form.EditOrder is { } order
                ? await OrderApi.UpdateAsync(order.MaDonHang, form.ToRequest(), pageCts.Token)
                : await OrderApi.CreateAsync(form.ToRequest(), pageCts.Token);

            await OnOrderSaved(saved, edited: form.EditOrder is not null);
        }
        catch (ApiException ex) when (ex.Status == 409 && form.EditOrder is { } editing)
        {
            await OnConflict(editing.MaDonHang);   // đơn vừa được thu tiền / bắt đầu pha / hủy ở máy khác
        }
        catch (ApiException ex)
        {
            form.SaveError = ex.Message;
            form.Shortages = ReadShortages(ex);
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            form.Saving = false;
        }
    }

    private async Task OnOrderSaved(DonHang saved, bool edited)
    {
        orderForm = null;

        if (edited)
        {
            Replace(saved);
            if (selectedId == saved.MaDonHang) payMethod = saved.PhuongThucThanhToan ?? PhuongThucThanhToans.Cash;
            ShowAlert(saved.MaDonHang, $"Đã cập nhật đơn #{saved.MaDonHang} — tổng mới {Money(saved.TongTien)}.", "success");
            return;
        }

        ShowAlert(saved.MaDonHang, $"Đã tạo đơn #{saved.MaDonHang} — tổng {Money(saved.TongTien)}.", "success");

        page = 1;
        StateHasChanged();   // đóng hộp và báo ngay: đơn đã tạo rồi, không để nhân viên tưởng chưa xong mà tạo lại
        await LoadOrders();

        // Trong lúc chờ tải, người dùng đã mở hộp thu tiền / hủy của đơn đang xem → giữ nguyên đơn đó:
        // chuyển sang đơn vừa tạo thì hộp đang mở sẽ thu tiền / hủy nhầm đơn
        if (payConfirm is not null || cancelForm is not null) return;

        // Khi đang sắp xếp, đơn mới có thể nằm ở trang khác → vẫn mở chi tiết bằng bản máy chủ vừa trả về
        if (!orders.Any(o => o.MaDonHang == saved.MaDonHang)) ShowOrder(saved);
        SelectOrder(saved.MaDonHang);
    }

    private static readonly JsonSerializerOptions JsonWeb = new(JsonSerializerDefaults.Web);

    /// <summary>Đọc từng nguyên liệu thiếu từ lỗi 422 HET_NGUYEN_LIEU (tạo / sửa đơn, bắt đầu pha); rỗng nếu là lỗi khác.</summary>
    private List<ThieuNguyenLieu> ReadShortages(ApiException ex)
    {
        if (ex.Code != ApiErrorCodes.OutOfIngredients || ex.Details is not { ValueKind: JsonValueKind.Array } details)
        {
            return [];
        }

        try
        {
            return details.Deserialize<List<ThieuNguyenLieu>>(JsonWeb) ?? [];
        }
        catch (JsonException jsonEx)
        {
            Logger.LogWarning(jsonEx, "Không đọc được chi tiết thiếu nguyên liệu.");
            return [];
        }
    }

    // =========================================================================
    // HỦY ĐƠN
    // =========================================================================

    private CancelForm? cancelForm;   // hộp hủy đơn (null = đóng)

    /// <summary>Hủy được: đơn chưa hủy và chưa phục vụ (chủ quán Q5: đơn đã phục vụ không hủy được).</summary>
    private bool CoTheHuy => selectedOrder is { DaHuy: false } order && order.PhucVu != TrangThaiPhucVus.Served;

    /// <summary>
    /// Lý do nút Sửa đơn / Hủy đơn đang khóa với đơn đang chọn, hiện thành dòng chữ dưới nhóm nút
    /// (title không đọc được trên điện thoại / bằng bàn phím). null = không có nút nào bị khóa.
    /// </summary>
    private string? ActionBlockedReason
    {
        get
        {
            if (selectedOrder is not { } order) return null;
            if (order.DaHuy) return $"Đơn #{order.MaDonHang} đã hủy — không sửa, không hủy được nữa.";

            var reasons = new List<string>(2);
            if (!order.CoTheSua) reasons.Add("chỉ sửa được đơn chưa thanh toán và chưa bắt đầu chuẩn bị");
            if (isAdmin && !CoTheHuy) reasons.Add("đơn đã phục vụ thì không hủy được");
            return reasons.Count == 0 ? null : $"Đơn #{order.MaDonHang}: {string.Join("; ", reasons)}.";
        }
    }

    private void OpenCancelOrder()
    {
        ClearAlert(); // như các trang khác: mở thao tác mới thì bỏ thông báo của thao tác trước
        if (CoTheHuy) cancelForm = new CancelForm();
    }

    private void CloseCancelOrder()
    {
        if (cancelForm is { Saving: true }) return;

        cancelForm = null;
        focusCancelButton = true; // đóng hộp (kể cả Escape) → focus về nút "Hủy đơn"
    }

    private async Task ConfirmCancel()
    {
        if (cancelForm is not { Saving: false } form || selectedOrder is not { } order || string.IsNullOrWhiteSpace(form.Reason)) return;

        var ct = pageCts.Token;   // lấy trước khi chờ: rời trang giữa hai lần gọi thì pageCts đã đóng
        form.Saving = true;
        form.Error = null;

        try
        {
            // Hộp mở lâu (tự làm mới tạm dừng): đơn có thể vừa được thu tiền / bắt đầu pha ở máy khác → câu ảnh hưởng tiền / kho
            // trong hộp đã sai. Hỏi lại máy chủ ngay trước khi hủy; khác lúc mở hộp thì coi như đơn vừa đổi (409), không hủy.
            var latest = await OrderApi.GetAsync(order.MaDonHang, ct);
            if (latest.TrangThaiThanhToan != order.TrangThaiThanhToan || latest.PhucVu != order.PhucVu)
            {
                await OnConflict(order.MaDonHang);
                return;
            }

            OnOrderCancelled(await OrderApi.CancelAsync(order.MaDonHang, form.Reason.Trim(), ct));
        }
        catch (ApiException ex) when (ex.Status == 409)
        {
            await OnConflict(order.MaDonHang);
        }
        catch (ApiException ex)
        {
            form.Error = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            form.Saving = false;
        }
    }

    private void OnOrderCancelled(DonHang updated)
    {
        Replace(updated);
        cancelForm = null;
        if (selectedId == updated.MaDonHang) focusDetailHeading = true;   // nút Hủy đơn vừa bị khóa → focus về tiêu đề chi tiết
        staleCheckedAt = DateTime.MinValue;
        ShowAlert(updated.MaDonHang, updated.DaHoanTien
            ? $"Đã hủy đơn #{updated.MaDonHang} và đánh dấu hoàn tiền {Money(updated.TongTien)} cho khách."
            : $"Đã hủy đơn #{updated.MaDonHang}.", "success");
    }

    // =========================================================================
    // HÓA ĐƠN (chỉ xem, không in ra máy in)
    // =========================================================================

    private int? receiptOrderId;        // đơn đang mở hộp xem hóa đơn (nút "In hóa đơn")
    private ElementReference receiptRef;
    private string? receiptSignature;   // nội dung hóa đơn đang hiện trong hộp (đơn tự làm mới → dựng lại khi đổi)
    private bool receiptFailed;

    // Thông tin in trên hóa đơn — chỉnh trong wwwroot/appsettings.json, mục "Receipt"
    private string ReceiptShopName => Configuration["Receipt:ShopName"] is { Length: > 0 } n ? n : "COFFEE SHOP";
    private string? ReceiptAddress => Configuration["Receipt:Address"];
    private string? ReceiptPhone => Configuration["Receipt:Phone"];
    private string? ReceiptFooter => Configuration["Receipt:FooterNote"];

    /// <summary>Khổ giấy máy in hóa đơn: 80 (K80, mặc định) hoặc 58 (K58). Giá trị khác → 80.</summary>
    private int ReceiptPaperWidthMm => Configuration.GetValue("Receipt:PaperWidthMm", 80) == 58 ? 58 : 80;

    private bool ReceiptOpen => selectedOrder is { DaHuy: false } order && order.MaDonHang == receiptOrderId;

    private void OpenReceipt(DonHang order)
    {
        receiptOrderId = order.MaDonHang;
        receiptSignature = null;   // mỗi lần mở dựng lại từ đầu
        receiptFailed = false;
    }

    /// <summary>Dựng hóa đơn vào khung của hộp sau khi vẽ (mẫu #receipt-source đã có nội dung mới nhất).</summary>
    private async Task BuildReceipt()
    {
        if (!ReceiptOpen || receiptFailed) return;

        string signature = JsonSerializer.Serialize(selectedOrder);
        if (signature == receiptSignature) return;
        receiptSignature = signature;

        try
        {
            await JS.InvokeVoidAsync("appHelpers.buildReceiptFrame", "#receipt-source", ReceiptPaperWidthMm, receiptRef);
        }
        catch (JSException ex)
        {
            Logger.LogError(ex, "Không dựng được hóa đơn để xem.");
            receiptFailed = true;
            StateHasChanged();
        }
    }

    // =========================================================================
    // THÔNG BÁO KẾT QUẢ
    // =========================================================================

    /// <summary>
    /// Hiện kết quả thao tác (dòng thông báo dưới nhóm nút, như các trang khác). Không tự ẩn: thao tác kế tiếp thay nó.
    /// <paramref name="maDonHang"/> = đơn mà câu báo nói tới — bản sao ở đầu khung chi tiết chỉ hiện khi đang xem đúng đơn đó.
    /// </summary>
    private void ShowAlert(int? maDonHang, string msg, string type)
    {
        alertOrderId = maDonHang;
        alertMessage = msg;
        alertType = type;
    }

    private void ClearAlert() => alertMessage = null;

    /// <summary>Câu kết quả cho bản sao ở đầu khung chi tiết: chỉ khi nói về đơn đang xem (≤1000px không lẫn sang đơn khác).</summary>
    private string? DetailAlert(DonHang detail) => alertOrderId == detail.MaDonHang ? alertMessage : null;

    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>"29.000 đ"</summary>
    private static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    /// <summary>"29.000" / "0,5" — số trên hóa đơn và cảnh báo kho.</summary>
    private static string Number(decimal value) => value.ToString("#,##0.##", Vi);

    // =========================================================================
    // FOCUS SAU KHI VẼ LẠI
    // =========================================================================

    private ElementReference detailHeading;
    private ElementReference cancelButtonRef;
    private ElementReference createButtonRef;
    private int? focusRowId;
    private bool focusCancelButton;
    private bool focusDetailHeading;
    private bool focusCreateButton;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                soundMuted = await JS.InvokeAsync<bool>(JsIsNewOrderSoundMuted);
                if (soundMuted) StateHasChanged();
            }
            catch (JSException)
            {
                // app.js cũ trong cache: coi như đang bật tiếng
            }
        }

        if (focusRowId is not null)
        {
            focusRowId = null;
            if (orderTable is not null) await orderTable.FocusAsync();
        }

        if (focusCancelButton)
        {
            focusCancelButton = false;
            await cancelButtonRef.FocusSafelyAsync();
        }

        if (focusPayButton)
        {
            focusPayButton = false;
            await payButtonRef.FocusSafelyAsync();
        }

        if (focusStepError)
        {
            focusStepError = false;
            await stepErrorRef.FocusSafelyAsync();
        }

        if (focusConfirmButton)
        {
            // Hộp hỏi lại thay chỗ nút vừa bấm → đưa focus vào hộp, không để rơi về <body>
            focusConfirmButton = false;
            await confirmFirstButton.FocusSafelyAsync();
        }

        if (orderForm is { RefocusQtyIndex: { } line } form)
        {
            form.RefocusQtyIndex = null;
            if (form.QtyInputs.TryGetValue(line, out var input)) await input.FocusSafelyAsync();
        }

        if (focusCreateButton)
        {
            focusCreateButton = false;
            await createButtonRef.FocusSafelyAsync();
        }

        if (focusDetailHeading)
        {
            // Mở từ thông báo đơn mới / sau thao tác: chuyển focus vào khung chi tiết để Enter lần nữa không mở nhầm đơn kế tiếp
            focusDetailHeading = false;
            await detailHeading.FocusSafelyAsync();
        }

        if (scrollToDetail)
        {
            scrollToDetail = false;

            try
            {
                await JS.InvokeVoidAsync("appHelpers.scrollIntoViewOnNarrow", ".detail-panel", 1000);
            }
            catch (JSException)
            {
                // Cuộn chỉ là tiện ích: nếu trình duyệt còn app.js cũ thì bỏ qua, không làm sập trang
            }
        }

        await BuildReceipt();
        await SyncTable();
    }

    public async ValueTask DisposeAsync()
    {
        // Gỡ chuông trước tiên: trong lúc kết nối đang đóng, tin đến muộn không còn gọi vào trang đã hủy
        if (realtime is not null)
        {
            realtime.Bell -= OnBell;
            realtime.StateChanged -= OnLiveStateChanged;
        }

        autoRefreshTimer?.Dispose();
        loadCts?.Cancel();
        loadCts?.Dispose();
        toastCts?.Cancel();
        toastCts?.Dispose();
        pageCts.Cancel();
        pageCts.Dispose();
        if (realtime is not null) await realtime.DisposeAsync();
    }

    // =========================================================================
    // DỮ LIỆU CỦA TỪNG KHỐI (mở hộp / chuyển đơn thì tạo bản mới, nên không lẫn dữ liệu của lần trước)
    // =========================================================================

    /// <summary>Khối phục vụ của đơn đang xem.</summary>
    private sealed class ServingState
    {
        public int? PickupInput { get; set; }
        public bool PickupDirty { get; set; }          // người dùng đã gõ vào ô số nhận món mà chưa lưu
        public int? PickupServerValue { get; set; }    // số nhận món máy chủ trả về lần gần nhất
        public string? PickupError { get; set; }
        public bool ConfirmNoPickup { get; set; }      // đang hỏi lại "bắt đầu chuẩn bị khi chưa có số nhận món"
        public string? StepError { get; set; }         // lỗi của lần đổi bước phục vụ (không gắn vào ô số nhận món)
        public List<ThieuNguyenLieu> Shortages { get; set; } = [];   // nguyên liệu thiếu của lần bắt đầu pha bị từ chối (422)
    }

    /// <summary>Hộp hỏi lại trước khi ghi thu tiền; <paramref name="method"/> = hình thức đã chọn: CASH | QR_TRANSFER.</summary>
    private sealed class PayConfirm(string method)
    {
        public string Method { get; } = method;
        public bool TienMat => Method == PhuongThucThanhToans.Cash;
        public bool Saving { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>Hộp hủy đơn.</summary>
    private sealed class CancelForm
    {
        public string Reason { get; set; } = "";
        public bool Saving { get; set; }
        public string? Error { get; set; }
        public Modal? Dialog { get; set; }
    }

    /// <summary>Một dòng món trong đơn đang tạo (hiển thị tạm tính; giá chính thức do backend tính).</summary>
    private sealed record DraftLine(
        int MaChiTietMon,
        string TenMon,
        string TenKichThuoc,
        decimal GiaSize,
        int SoLuong,
        string? GhiChu,
        List<Topping> Toppings)
    {
        public decimal DonGia => GiaSize + Toppings.Sum(t => t.GiaThem);
        public decimal ThanhTien => DonGia * SoLuong;
    }

    /// <summary>Hộp tạo / sửa đơn: ô "Thêm món" đang chọn và các món đã lên. Tải thực đơn và lưu nằm ở trang.</summary>
    private sealed class OrderForm
    {
        /// <summary>Đơn đang sửa (chưa thu, chưa bắt đầu pha); null = tạo đơn mới tại quầy.</summary>
        public DonHang? EditOrder { get; }

        private readonly string? hinhThucBanDau;   // hình thức của đơn đang sửa lúc mở hộp (null = khách chưa chọn)
        private readonly string? snapshot;

        public OrderForm(DonHang? editOrder)
        {
            EditOrder = editOrder;

            if (editOrder is not null)
            {
                hinhThucBanDau = editOrder.PhuongThucThanhToan;
                PaymentMethod = editOrder.PhuongThucThanhToan ?? PhuongThucThanhToans.Cash;
                Lines = (editOrder.ChiTiet ?? []).Select(ToDraftLine).ToList();
            }

            snapshot = FormSnapshot.Of(Content);   // tạo đơn: chưa có món; sửa đơn: các dòng cũ
        }

        public string PaymentMethod { get; set; } = PhuongThucThanhToans.Cash;
        public List<DraftLine> Lines { get; } = [];

        // Lưu đơn
        public bool Saving { get; set; }
        public string? SaveError { get; set; }
        public List<ThieuNguyenLieu> Shortages { get; set; } = [];

        // Hỏi lại khi đóng mà các món / hình thức thanh toán đã đổi (Esc / × / Đóng — Components/Modal.HasChanges);
        // ô "Thêm món" đang chọn dở không tính (chưa vào đơn)
        public Modal? Dialog { get; set; }
        private object Content => new { Lines, Method = PaymentMethod };
        public bool Changed => FormSnapshot.Changed(snapshot, Content);

        /// <summary>
        /// Sửa đơn khách chưa chọn hình thức mà người dùng để nguyên lựa chọn gợi ý (Tiền mặt) → gửi null (backend giữ nguyên),
        /// không biến đơn "chưa chọn" thành tiền mặt (5C.10). Tạo đơn tại quầy luôn gửi hình thức đang chọn.
        /// </summary>
        private string? HinhThucGuiDi =>
            EditOrder is not null && hinhThucBanDau is null && PaymentMethod == PhuongThucThanhToans.Cash ? null : PaymentMethod;

        public DatMonRequest ToRequest() => new()
        {
            PhuongThucThanhToan = HinhThucGuiDi,
            ChiTiet = Lines.Select(l => new DongDatMonRequest
            {
                MaChiTietMon = l.MaChiTietMon,
                SoLuong = l.SoLuong,
                GhiChu = l.GhiChu,
                Toppings = l.Toppings.Count == 0 ? null : l.Toppings.Select(t => t.MaTopping).ToList()
            }).ToList()
        };

        /// <summary>Dòng món của đơn đang sửa → dòng nháp (TenMonLuu = "Tên món - Size").</summary>
        private static DraftLine ToDraftLine(ChiTietDon c)
        {
            int cut = c.TenMonLuu.LastIndexOf(" - ", StringComparison.Ordinal);
            return new DraftLine(
                c.MaChiTietMon,
                cut > 0 ? c.TenMonLuu[..cut] : c.TenMonLuu,
                cut > 0 ? c.TenMonLuu[(cut + 3)..] : "",
                c.DonGiaBan,
                c.SoLuong,
                string.IsNullOrWhiteSpace(c.GhiChu) ? null : c.GhiChu.Trim(),   // chuẩn hóa như dòng mới để gộp được dòng trùng
                c.Toppings.Select(t => new Topping { MaTopping = t.MaTopping, TenTopping = t.TenToppingLuu, GiaThem = t.DonGiaTopping }).ToList());
        }

        // ---- Ô "Thêm món & topping vào đơn"

        public bool MenuLoading { get; set; }
        public string? MenuError { get; set; }
        public List<Mon> Menu { get; set; } = [];
        public List<Topping> AvailableToppings { get; set; } = [];

        public int ProductId { get; set; }
        public int SizeId { get; set; }
        public int? Quantity { get; set; } = 1;      // null = ô để trống / gõ không phải số
        public string? QuantityError { get; set; }
        public string Note { get; set; } = "";
        public HashSet<int> SelectedToppingIds { get; } = [];

        public Mon? Product => Menu.FirstOrDefault(m => m.MaTenMon == ProductId);
        public List<GiaTheoSize> Sizes => Product?.KichThuoc.Where(s => s.DangApDung && s.DuNguyenLieu).ToList() ?? [];
        public GiaTheoSize? Size => Sizes.FirstOrDefault(s => s.MaChiTietMon == SizeId);

        /// <summary>Món đang chọn chỉ có một giá (cà phê, trà, bánh) → không hiện ô Kích cỡ.</summary>
        public bool OneSize => Product is { } p && KieuMons.MotGia(p.KieuMon);

        public void ResetBuilder()
        {
            ProductId = Menu.FirstOrDefault()?.MaTenMon ?? 0;
            OnProductChanged();
            ClearOptions();
        }

        private void ClearOptions()
        {
            Quantity = 1;
            QuantityError = null;
            Note = "";
            SelectedToppingIds.Clear();
        }

        public void OnProductChanged()
        {
            // Chọn sẵn Size M (size cố định của quán); món không có M bán được thì lấy size đầu tiên
            SizeId = (Sizes.FirstOrDefault(s => s.MaKichThuoc == KichThuoc.MacDinh) ?? Sizes.FirstOrDefault())?.MaChiTietMon ?? 0;
        }

        public void ToggleTopping(int id, ChangeEventArgs e)
        {
            if (e.Value is true) SelectedToppingIds.Add(id);
            else SelectedToppingIds.Remove(id);
        }

        /// <summary>
        /// Thêm món đang chọn vào đơn. Số lượng phải là số 1–50 (báo lỗi ngay ô, không tự đổi số người dùng gõ).
        /// Đã có dòng cùng món, cùng size, cùng topping, cùng ghi chú → cộng dồn số lượng vào dòng đó thay vì thêm dòng trùng.
        /// </summary>
        public void AddItem()
        {
            if (Product is not { } product || Size is not { } size) return;

            if (Quantity is not { } quantity || quantity is < 1 or > SoLuongToiDa)
            {
                QuantityError = $"Nhập số lượng từ 1 đến {SoLuongToiDa}.";
                return;
            }

            string? note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();
            // Đổi sang món không cho topping sau khi đã tick → không mang topping theo
            var toppings = KieuMons.ChoTopping(product.KieuMon)
                ? AvailableToppings.Where(t => SelectedToppingIds.Contains(t.MaTopping)).ToList()
                : [];
            int index = Lines.FindIndex(l => l.MaChiTietMon == size.MaChiTietMon
                && string.Equals(l.GhiChu, note, StringComparison.CurrentCultureIgnoreCase)   // "ít đá" = "Ít đá"
                && l.Toppings.Select(t => t.MaTopping).Order().SequenceEqual(toppings.Select(t => t.MaTopping).Order()));

            if (index >= 0)
            {
                var same = Lines[index];
                if (same.SoLuong + quantity > SoLuongToiDa)
                {
                    QuantityError = $"Đơn đã có {same.SoLuong} phần món này (cùng size, topping, ghi chú) — mỗi dòng tối đa {SoLuongToiDa}.";
                    return;
                }

                Lines[index] = same with { SoLuong = same.SoLuong + quantity };
            }
            else
            {
                // Món một giá: không ghi size (giống tên món lưu trên đơn của máy chủ)
                string sizeName = KieuMons.MotGia(product.KieuMon) ? "" : size.TenKichThuoc;
                Lines.Add(new DraftLine(size.MaChiTietMon, product.TenMon, sizeName, size.GiaSauGiam, quantity, note, toppings));
            }

            SaveError = null;
            Shortages = [];
            LineQtyError = null;   // câu "đã giữ số cũ" của lần sửa trước không còn đúng chỗ
            ClearOptions();        // giữ món đang chọn (hay gọi nhiều ly cùng món), chỉ xóa phần tùy chọn
        }

        // ---- Bảng các món trong đơn

        public string? LineQtyError { get; private set; }            // số lượng sửa tại dòng không hợp lệ (đã giữ số cũ)
        public int LineQtyErrorIndex { get; private set; } = -1;     // dòng đang báo lỗi (viền đỏ, aria-invalid chỉ ở dòng đó)
        public int QtyVersion { get; private set; }                  // tăng khi nhập sai → @key đổi → ô số lượng vẽ lại với số cũ
        public int? RefocusQtyIndex { get; set; }                    // ô vừa vẽ lại sau khi nhập sai → đưa focus về (không rơi ra <body>)
        public Dictionary<int, ElementReference> QtyInputs { get; } = [];

        /// <summary>Sửa số lượng tại dòng: 1–50 thì nhận, sai thì giữ số cũ và báo (không tự đổi số — như ô Số lượng phía trên).</summary>
        public void ChangeLineQuantity(int index, ChangeEventArgs e)
        {
            var line = Lines[index];
            if (int.TryParse(e.Value?.ToString(), out int quantity) && quantity is >= 1 and <= SoLuongToiDa)
            {
                Lines[index] = line with { SoLuong = quantity };
                LineQtyError = null;
                return;
            }

            string detail = string.Join(", ", new[]
            {
                line.TenKichThuoc,
                line.Toppings.Count > 0 ? "topping " + string.Join(", ", line.Toppings.Select(t => t.TenTopping)) : ""
            }.Where(x => x != ""));
            LineQtyError = $"Số lượng mỗi dòng từ 1 đến {SoLuongToiDa} — đã giữ {line.SoLuong} phần {line.TenMon}{(detail == "" ? "" : $" ({detail})")}. Muốn bỏ món thì bấm ×.";
            LineQtyErrorIndex = index;
            RefocusQtyIndex = index;
            QtyVersion++;
        }

        public void RemoveLine(int index)
        {
            Lines.RemoveAt(index);
            LineQtyError = null;
        }
    }

    /// <summary>Khóa sắp xếp danh sách đơn gửi lên máy chủ (tham số <c>sapXep</c>).</summary>
    private static class OrderSortKeys
    {
        public const string None = "";          // mặc định: mới nhất trước
        public const string Id = "maDonHang";
        public const string Total = "tongTien";
    }

    /// <summary>
    /// Bộ lọc, tìm kiếm và sắp xếp của danh sách đơn — các ô lọc sửa trực tiếp, trang tải lại danh sách sau mỗi lần đổi.
    /// Thời gian: mốc chọn nhanh (Hôm nay — mặc định, 24 giờ / 7 / 30 ngày qua) hoặc tự chọn khoảng ngày, giống trang
    /// Tổng quan (<see cref="DatePresets"/>). Mốc nhanh: <see cref="FromDate"/> tính lại mỗi lần tải, không có mốc kết thúc.
    /// Chọn khoảng ngày: <see cref="FromDate"/> = 00:00 ngày bắt đầu, <see cref="ToDate"/> = ngày kết thúc (gửi tới hết
    /// 23:59:59); <see cref="CustomFrom"/> / <see cref="CustomTo"/> là bản nháp trong 2 ô, chỉ áp dụng khi bấm Áp dụng.
    /// </summary>
    private sealed class OrderFilters
    {
        /// <summary>Chuỗi chữ số dùng để lọc (mã đơn bắt đầu bằng / số nhận món bằng).</summary>
        public string Search { get; set; } = "";

        /// <summary>Nội dung đang hiện trong ô tìm kiếm (có thể tạm có chữ cái trước khi bị lọc bỏ).</summary>
        public string SearchText { get; set; } = "";

        /// <summary>Vừa gõ ký tự không phải số → hiện gợi ý "Chỉ nhập số".</summary>
        public bool SearchHint { get; set; }

        public string DatePreset { get; set; } = DatePresets.Default;      // lựa chọn đang hiện trong ô chọn
        public string AppliedPreset { get; set; } = DatePresets.Default;   // lựa chọn ĐANG ÁP DỤNG (Custom chỉ có hiệu lực sau Áp dụng)
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public DateTime? CustomFrom { get; set; }
        public DateTime? CustomTo { get; set; }
        public string? DateError { get; set; }

        /// <summary>Trạng thái phục vụ, hoặc <see cref="TrangThaiPhucVus.CancelledFilter"/> = đã hủy; "" = tất cả.</summary>
        public string StatusFilter { get; set; } = "";

        /// <summary>PENDING / PAID; "" = tất cả.</summary>
        public string PaymentFilter { get; set; } = "";

        public string SortKey { get; set; } = OrderSortKeys.None;
        public bool SortDesc { get; set; }

        public int ActiveFilterCount =>
            (AppliedPreset != DatePresets.Default ? 1 : 0) + (StatusFilter != "" ? 1 : 0) + (PaymentFilter != "" ? 1 : 0);

        /// <summary>Đang lọc / tìm / sắp xếp khác mặc định → nút Làm mới đổi chữ gợi ý (bấm sẽ đưa về mặc định).</summary>
        public bool Active => Search.Length > 0 || ActiveFilterCount > 0 || SortKey != OrderSortKeys.None;

        /// <summary>Giá trị gửi lên máy chủ: "maDonHang" / "-maDonHang" / "tongTien" / "-tongTien"; null = mặc định.</summary>
        public string? SortParam => SortKey == OrderSortKeys.None ? null : (SortDesc ? "-" : "") + SortKey;

        /// <summary>Đang xem đúng danh sách đơn treo (đã bấm "Xem các đơn này") → không hiện lại thông báo.</summary>
        public bool ViewingStalePending =>
            PaymentFilter == TrangThaiDon.Pending && AppliedPreset == DatePresets.Custom
            && ToDate is { } to && to.Date < GioViet.Today;

        /// <summary>Bỏ mọi lọc, tìm kiếm, sắp xếp — về mặc định (Hôm nay, mới nhất trước).</summary>
        public void Reset()
        {
            ClearSearch();
            DatePreset = DatePresets.Default;
            AppliedPreset = DatePresets.Default;
            FromDate = null;
            ToDate = null;
            CustomFrom = null;
            CustomTo = null;
            DateError = null;
            SortKey = OrderSortKeys.None;
            SortDesc = false;
            StatusFilter = "";
            PaymentFilter = "";
        }

        /// <summary>Lọc đúng các đơn treo: chưa thu, tạo trong khoảng ngày <paramref name="from"/> → <paramref name="to"/>.</summary>
        public void ShowPendingBetween(DateTime from, DateTime to)
        {
            ClearSearch();
            StatusFilter = "";
            PaymentFilter = TrangThaiDon.Pending;
            DatePreset = DatePresets.Custom;
            AppliedPreset = DatePresets.Custom;
            CustomFrom = from;
            CustomTo = to;
            FromDate = from;
            ToDate = to;
            DateError = null;
        }

        private void ClearSearch()
        {
            Search = "";
            SearchText = "";
            SearchHint = false;
        }
    }
}
