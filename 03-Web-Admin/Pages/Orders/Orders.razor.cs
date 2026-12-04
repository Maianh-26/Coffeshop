using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>
/// Trang Đơn hàng: danh sách đơn (lọc, tìm, sắp xếp, phân trang ở máy chủ), nhận đơn và thay đổi của đơn ngay khi có
/// qua kênh SignalR (<see cref="OrderRealtime"/>; tự tải lại định kỳ làm dự phòng), báo đơn mới từ Tablet (thông báo,
/// thông báo nổi, âm báo) và đơn treo, khung chi tiết của đơn đang chọn. Các khối nghiệp vụ nằm ở component riêng trong thư mục này:
/// phục vụ (<see cref="ServingPanel"/>), thu tiền (<see cref="PaymentBox"/>), tạo / sửa đơn (<see cref="OrderFormModal"/>),
/// hủy đơn (<see cref="CancelOrderModal"/>), hóa đơn in (<see cref="OrderReceipt"/>). API: api/v1/don-hang.
/// </summary>
public partial class Orders : IAsyncDisposable
{
    [Inject] private OrderService OrderApi { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private ILogger<Orders> Logger { get; set; } = default!;
    [Inject] private IServiceProvider Services { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private UnseenTabletOrders UnseenTablet { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthState { get; set; }

    private const int PageSize = 20;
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

    // Bộ lọc / tìm kiếm / sắp xếp (thanh lọc sửa trực tiếp)
    private readonly OrderFilters filters = new();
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

    // Hộp tạo / sửa đơn (editingOrder != null = đang sửa đơn đó) và hộp hủy đơn
    private bool isOrderModalOpen;
    private DonHang? editingOrder;
    private bool isCancelModalOpen;
    private string? payConfirmMethod;   // hộp hỏi lại thu tiền đang mở với hình thức này (null = đóng)
    private bool focusPayButton;        // đóng hộp hỏi lại mà không ghi gì → focus về nút thu tiền

    // Thành phần con cần gọi trực tiếp (focus, in, trạng thái đang bận). Sau khi khối bị gỡ (đơn đã thu / đóng
    // chi tiết) biến vẫn trỏ bản cũ: đọc Busy hay gọi ResetMethod / FocusAsync trên bản đó đều vô hại.
    private OrderTable? orderTable;
    private ServingPanel? servingPanel;
    private PaymentBox? paymentBox;
    private OrderReceipt? orderReceipt;

    /// <summary>
    /// Máy chủ tìm trên toàn bộ danh sách (tham số <c>timKiem</c>, xem <see cref="ReloadForSearch"/>).
    /// Lọc thêm tại chỗ cùng quy tắc (mã đơn bắt đầu bằng số đã nhập, hoặc số nhận món trùng khớp) để bảng
    /// phản hồi ngay khi đang gõ, trước khi kết quả của máy chủ về.
    /// </summary>
    private List<DonHang> VisibleOrders =>
        filters.Search.Length == 0
            ? orders
            : orders.Where(o =>
                    o.MaDonHang.ToString(System.Globalization.CultureInfo.InvariantCulture).StartsWith(filters.Search, StringComparison.Ordinal)
                    || o.SoNhanMon?.ToString(System.Globalization.CultureInfo.InvariantCulture) == filters.Search)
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
            selectedOrder = inPage;
            return;
        }

        try
        {
            var fresh = await OrderApi.GetAsync(id, ct);
            if (selectedId != id) return;   // đã chuyển sang xem đơn khác trong lúc chờ

            selectedOrder = fresh;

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
        if (loading || searchPending || isOrderModalOpen || isCancelModalOpen || payConfirmMethod is not null
            || pageCts.IsCancellationRequested || servingPanel is { Busy: true })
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
        isOrderModalOpen = false;
        editingOrder = null;
        isCancelModalOpen = false;
        payConfirmMethod = null;
        ShowAlert(maDonHang, $"Đơn #{maDonHang} vừa được thay đổi ở máy khác nên thao tác chưa thực hiện. Đã tải lại đơn, hãy kiểm tra rồi thao tác lại.", "error");
        if (selectedId == maDonHang) focusDetailHeading = true;   // hộp vừa đóng → focus về tiêu đề chi tiết, không rơi về <body>
        await LoadOrders();
    }

    // =========================================================================
    // LỌC, SẮP XẾP, PHÂN TRANG
    // =========================================================================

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
        // Chỉ chọn một đầu → lọc đúng ngày đó (không hiểu thành "từ ngày đó đến nay" hay "mọi ngày trước đó")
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

    /// <summary>
    /// Bảng báo đổi trang hoặc bấm tiêu đề cột (RadzenDataGrid: bấm lần 1 thấp → cao, lần 2 cao → thấp, lần 3 bỏ sắp xếp).
    /// Đổi cột / chiều sắp xếp → về trang 1. Yêu cầu trùng trạng thái đang xem (bảng tự báo sau khi trang đổi trang) → bỏ qua.
    /// </summary>
    private async Task OnTableRequest(OrderPageRequest request)
    {
        bool sortChanged = request.SortKey != filters.SortKey
                           || (request.SortKey != OrderSortKeys.None && request.SortDesc != filters.SortDesc);
        int next = sortChanged ? 1 : Math.Clamp(request.Page, 1, totalPages);
        if (!sortChanged && next == page) return;

        filters.SortKey = request.SortKey;
        filters.SortDesc = request.SortKey != OrderSortKeys.None && request.SortDesc;
        page = next;
        await LoadOrders();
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
        selectedOrder = order;
        scrollToDetail = true;
    }

    /// <summary>Thay bản của đơn trong danh sách và khung chi tiết bằng bản máy chủ vừa trả về.</summary>
    private void Replace(DonHang updated)
    {
        int index = orders.FindIndex(o => o.MaDonHang == updated.MaDonHang);
        if (index >= 0) orders[index] = updated;

        if (selectedId == updated.MaDonHang) selectedOrder = updated;
    }

    private void CloseDetail()
    {
        focusRowId = selectedId; // đóng xong đưa focus về dòng vừa xem, không để rơi về <body>
        selectedId = null;
        selectedOrder = null;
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
    // KẾT QUẢ CÁC KHỐI NGHIỆP VỤ (phục vụ, thu tiền, tạo / sửa / hủy đơn, in)
    // =========================================================================

    private void OnServingChanged(ServingChange change)
    {
        Replace(change.Order);
        ShowAlert(change.Order.MaDonHang, change.Message, "success");
        if (change.FocusHeading && selectedId == change.Order.MaDonHang) focusDetailHeading = true;
    }

    /// <summary>Bấm nút thu tiền ở khối thu tiền → mở hộp hỏi lại (chưa ghi gì).</summary>
    private void OpenPayConfirm(string method)
    {
        ClearAlert();
        payConfirmMethod = method;
    }

    private void ClosePayConfirm()
    {
        payConfirmMethod = null;
        focusPayButton = true;
    }

    private void OnPaid(ThanhToanResponse result)
    {
        payConfirmMethod = null;
        var paid = result.DonHang;
        Replace(paid);
        staleCheckedAt = DateTime.MinValue;   // lượt tải sau đếm lại đơn treo

        // Chủ quán P19: không hiện khung "Cảnh báo kho" sau thu tiền (thu tiền không trừ kho; xem sắp hết ở trang Kho)
        ShowAlert(paid.MaDonHang,
            $"Đơn #{paid.MaDonHang} đã thanh toán {OrderFormat.Money(paid.TongTien)} ({PhuongThucThanhToans.Label(paid.PhuongThucThanhToan)}).",
            "success");

        // Khối thanh toán vừa biến mất → đưa tiêu điểm về tiêu đề chi tiết (không rơi về <body>);
        // màn hẹp: tiêu đề cuộn vào tầm nhìn, ngay dưới là dòng kết quả
        if (selectedId == paid.MaDonHang) focusDetailHeading = true;
    }

    private void OpenCreateOrder()
    {
        ClearAlert(); // như các trang khác: mở thao tác mới thì bỏ thông báo của thao tác trước
        editingOrder = null;
        isOrderModalOpen = true;
    }

    /// <summary>Sửa đơn: mở lại hộp thoại tạo đơn với các món hiện có (chỉ đơn chưa thanh toán, chưa bắt đầu pha).</summary>
    private void OpenEditOrder()
    {
        if (selectedOrder is not { CoTheSua: true } order) return;

        ClearAlert();
        editingOrder = order;
        isOrderModalOpen = true;
    }

    private void CloseOrderModal()
    {
        isOrderModalOpen = false;
        editingOrder = null;
    }

    private async Task OnOrderSaved(DonHang saved)
    {
        bool edited = editingOrder is not null;
        CloseOrderModal();

        if (edited)
        {
            Replace(saved);
            if (selectedId == saved.MaDonHang) paymentBox?.ResetMethod(saved.PhuongThucThanhToan ?? PhuongThucThanhToans.Cash);
            ShowAlert(saved.MaDonHang, $"Đã cập nhật đơn #{saved.MaDonHang} — tổng mới {OrderFormat.Money(saved.TongTien)}.", "success");
            return;
        }

        ShowAlert(saved.MaDonHang, $"Đã tạo đơn #{saved.MaDonHang} — tổng {OrderFormat.Money(saved.TongTien)}.", "success");

        page = 1;
        await LoadOrders();

        // Khi đang sắp xếp, đơn mới có thể nằm ở trang khác → vẫn mở chi tiết bằng bản máy chủ vừa trả về
        if (!orders.Any(o => o.MaDonHang == saved.MaDonHang)) selectedOrder = saved;
        SelectOrder(saved.MaDonHang);
    }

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
        if (!CoTheHuy) return;

        isCancelModalOpen = true;
    }

    private void CloseCancelModal()
    {
        isCancelModalOpen = false;
        focusCancelButton = true; // đóng hộp (kể cả Escape) → focus về nút "Hủy đơn"
    }

    private void OnOrderCancelled(DonHang updated)
    {
        Replace(updated);
        isCancelModalOpen = false;
        if (selectedId == updated.MaDonHang) focusDetailHeading = true;   // nút Hủy đơn vừa bị khóa → focus về tiêu đề chi tiết
        staleCheckedAt = DateTime.MinValue;
        ShowAlert(updated.MaDonHang, updated.DaHoanTien
            ? $"Đã hủy đơn #{updated.MaDonHang} và đánh dấu hoàn tiền {OrderFormat.Money(updated.TongTien)} cho khách."
            : $"Đã hủy đơn #{updated.MaDonHang}.", "success");
    }

    /// <summary>In riêng hóa đơn (mẫu #receipt-source) cho khách — không in cả giao diện trang.</summary>
    private async Task PrintReceipt()
    {
        if (orderReceipt is not null && !await orderReceipt.PrintAsync())
        {
            ShowAlert(selectedId, "Không mở được hộp thoại in. Hãy tải lại trang rồi thử lại.", "error");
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
            if (paymentBox is not null) await paymentBox.FocusAsync();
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

        if (!scrollToDetail) return;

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
}
