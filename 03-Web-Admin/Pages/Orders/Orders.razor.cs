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
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>
/// Trang Đơn hàng, phần chức năng (giao diện ở Orders.razor). Thứ tự các mục: mở trang → tự làm mới → tải danh sách →
/// tìm, lọc, sắp xếp → chọn đơn → đơn mới từ Tablet → đơn treo → gửi lệnh ghi → phục vụ → thu tiền → tạo / sửa đơn →
/// hủy đơn → hóa đơn → việc làm sau khi vẽ → dữ liệu của từng khối.
/// </summary>
public partial class Orders : IAsyncDisposable
{
    [Inject] private OrderService OrderApi { get; set; } = default!;
    [Inject] private MenuService MenuApi { get; set; } = default!;
    [Inject] private ThongTinQuan Quan { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private ILogger<Orders> Logger { get; set; } = default!;
    [Inject] private IServiceProvider Services { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private UnseenTabletOrders UnseenTablet { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = default!;

    /// <summary>Màn hình điện thoại: bảng ẩn cột phụ.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Đơn cần mở sẵn (orders?don=603), từ nút Xem của thông báo đơn mới ở trang khác.</summary>
    [SupplyParameterFromQuery(Name = "don")] public int? Don { get; set; }

    private const int PageSize = 20;
    private const int SoLuongToiDa = 50;   // mỗi dòng món 1–50 phần, giống backend
    private const int ToppingToiDa = 10;   // mỗi dòng món tối đa 10 topping, giống backend

    private readonly CancellationTokenSource pageCts = new();   // hủy mọi lệnh gọi API khi rời trang
    private bool isAdmin;

    // =========================================================================
    // MỞ TRANG
    // =========================================================================

    protected override async Task OnInitializedAsync()
    {
        isAdmin = (await AuthState).User.IsInRole(Roles.Admin);

        // Đơn Tablet đã báo khi đang ở trang khác thì vẫn là "đơn mới" ở đây
        foreach (int id in UnseenTablet.TakeAll()) newOrders[id] = null;

        int? opened = Don;
        if (opened is { } don)
        {
            selectedId = don;
            newOrders.Remove(don);
        }

        await LoadOrders();
        if (pageCts.IsCancellationRequested) return;   // đã rời trang trong lúc tải

        if (opened is not null) FinishOpening();

        refreshTimer = new Timer(_ => _ = InvokeAsync(OnRefreshTick), null, RefreshEvery, RefreshEvery);

        realtime = ActivatorUtilities.CreateInstance<OrderRealtime>(Services);
        realtime.Bell += OnBell;
        realtime.StateChanged += OnLiveStateChanged;
        realtime.Start();
    }

    /// <summary>Tới khung chi tiết của đơn mở sẵn, rồi bỏ ?don khỏi địa chỉ để tải lại trang không mở lại đơn này.</summary>
    private void FinishOpening()
    {
        if (selectedOrder is null)
        {
            selectedId = null;   // mã đơn sai hoặc không tải được
        }
        else
        {
            scrollToDetail = true;
            FocusDetail();
            StateHasChanged();
        }

        Navigation.NavigateTo(TrangQuanTri.DonHang, replace: true);
    }

    // =========================================================================
    // TỰ LÀM MỚI (kênh trực tiếp SignalR, đồng hồ 3 giây làm dự phòng)
    // =========================================================================

    private static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LiveRefreshEvery = TimeSpan.FromSeconds(30);

    private OrderRealtime? realtime;
    private Timer? refreshTimer;
    private bool liveConnected;
    private bool everConnected;
    private bool bellPending;   // có tin báo nhưng chưa tải lại vì đang thao tác
    private DateTime lastRefresh = DateTime.UtcNow;

    private string LiveText => liveConnected ? "Nhận đơn trực tiếp" : everConnected ? "Đang nối lại…" : "Đang kết nối…";

    /// <summary>Đang thao tác dở thì không tự tải lại, để danh sách không nhảy dưới tay người dùng.</summary>
    private bool Busy => loading || searchPending || servingBusy
        || orderForm is not null || cancelForm is not null || payConfirm is not null;

    /// <summary>Máy chủ báo có đơn vừa đổi. Không chờ tải xong, vì SignalR chỉ gửi tin kế tiếp khi hàm này kết thúc.</summary>
    private Task OnBell() => InvokeAsync(() =>
    {
        bellPending = true;
        _ = AutoRefresh();
    });

    private Task OnLiveStateChanged() => InvokeAsync(() =>
    {
        liveConnected = realtime?.IsConnected == true;
        everConnected |= liveConnected;
        StateHasChanged();
    });

    /// <summary>
    /// Đang nối kênh trực tiếp thì chỉ tải khi có tin báo, hoặc sau mỗi 30 giây phòng khi rơi tin. Lượt trước lỗi thì tải lại ngay
    /// ở nhịp sau: mất mạng tới 30 giây SignalR mới biết, chờ nó thì có mạng lại rồi dòng báo lỗi vẫn còn.
    /// </summary>
    private Task OnRefreshTick()
    {
        bool upToDate = liveConnected && !bellPending && loadError is null && DateTime.UtcNow - lastRefresh < LiveRefreshEvery;
        return upToDate ? Task.CompletedTask : AutoRefresh();
    }

    private async Task AutoRefresh()
    {
        if (Busy || pageCts.IsCancellationRequested) return;

        bellPending = false;
        lastRefresh = DateTime.UtcNow;
        await LoadOrders(quiet: true);
        StateHasChanged();
    }

    // =========================================================================
    // TẢI DANH SÁCH (máy chủ lọc, sắp xếp và phân trang; web chỉ nhận đúng một trang)
    // =========================================================================

    private List<DonHang> orders = [];
    private int totalOrders;
    private int totalPages = 1;
    private int page = 1;
    private bool loading;
    private bool userLoading;    // lượt tải do người dùng bấm: nút Làm mới xoay
    private string? loadError;
    private CancellationTokenSource? loadCts;   // lượt tải đang chạy
    private int orderWrites;     // số lần đơn được thay bằng bản vừa ghi: bản tải về từ trước lần ghi là bản cũ

    /// <summary>Tải lại danh sách, lượt mới hủy lượt đang chạy.</summary>
    /// <param name="quiet">Lượt tự làm mới: bỏ qua khi đang tải, không xóa lỗi đang hiện.</param>
    private async Task LoadOrders(bool quiet = false)
    {
        if (pageCts.IsCancellationRequested || (quiet && loading)) return;

        var previous = loadCts;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        loadCts = cts;
        previous?.Cancel();

        loading = true;
        if (!quiet)
        {
            userLoading = true;
            loadError = null;
        }

        try
        {
            await LoadPage(cts.Token);
        }
        catch (ApiException ex)
        {
            if (loadCts == cts) loadError = ex.Message;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
        }
        finally
        {
            if (loadCts == cts)
            {
                loadCts = null;
                loading = userLoading = false;
            }
        }
    }

    private Task LoadFirstPage()
    {
        page = 1;
        return LoadOrders();
    }

    private async Task LoadPage(CancellationToken ct)
    {
        filters.Dates.RefreshPreset();   // "24 giờ qua" luôn tính tới lúc này
        var query = filters.ToQuery();

        // Dò đơn mới bằng một lượt riêng chạy song song, trừ khi trang đang tải đã chứa sẵn các đơn mới nhất
        bool pageHasNewest = page == 1 && filters.NewestFirst && lastSeenOrderId is not null;
        var scan = pageHasNewest ? null : ScanNewest(ct);

        var result = await FetchPage(query, ct);

        if (result.Data.Count == 0 && result.Meta.Total > 0 && page > result.Meta.TotalPages)
        {
            page = Math.Max(1, result.Meta.TotalPages);   // danh sách vừa ngắn lại → lùi về trang cuối còn đơn
            result = await FetchPage(query, ct);
        }

        orders = result.Data;
        totalOrders = result.Meta.Total;
        totalPages = Math.Max(1, result.Meta.TotalPages);
        loadError = null;

        await RefreshSelected(ct);

        // Cả trang đều mới hơn mốc đã thấy → có thể còn đơn mới ở trang sau, phải hỏi riêng
        bool pageCoversNew = orders.Count < PageSize || orders.Min(o => o.MaDonHang) <= lastSeenOrderId;
        var newest = orders;
        if (scan is not null) newest = await scan;
        else if (!pageCoversNew) newest = await ScanNewest(ct);

        await CheckNewOrders(newest);
        await CheckStale(ct);
    }

    /// <summary>Một trang đơn. Vừa có lệnh ghi trong lúc chờ thì hỏi lại, vì trang nhận về có thể còn bản cũ của đơn đó.</summary>
    private async Task<PagedResult<DonHang>> FetchPage(LocDonHang query, CancellationToken ct)
    {
        while (true)
        {
            int writes = orderWrites;
            var result = await OrderApi.GetPageAsync(page, PageSize, query, ct);
            ct.ThrowIfCancellationRequested();   // đã có lượt tải mới hơn

            if (writes == orderWrites) return result;
        }
    }

    /// <summary>Cập nhật đơn đang xem; đơn không nằm trong trang vừa tải thì hỏi riêng.</summary>
    private async Task RefreshSelected(CancellationToken ct)
    {
        if (selectedId is not { } id) return;

        if (SelectedRow is { } inPage)
        {
            ShowOrder(inPage);
            return;
        }

        try
        {
            int writes = orderWrites;
            var fresh = await OrderApi.GetAsync(id, ct);
            if (selectedId == id && writes == orderWrites) ShowOrder(fresh);
        }
        catch (ApiException)
        {
            // Giữ bản đang hiện, lượt làm mới sau thử lại
        }
    }

    // =========================================================================
    // TÌM, LỌC, SẮP XẾP, PHÂN TRANG
    // =========================================================================

    private const int SearchDelayMs = 350;

    private static readonly string[] ServingFilters =
        [TrangThaiPhucVus.Waiting, TrangThaiPhucVus.Preparing, TrangThaiPhucVus.Served, TrangThaiPhucVus.CancelledFilter];

    private readonly OrderFilters filters = new();
    private bool filtersOpen;     // màn hình hẹp: khung bộ lọc đang mở
    private int searchVersion;    // tăng mỗi lần gõ: lượt chờ cũ biết để tự bỏ
    private bool searchPending;   // đang chờ người dùng gõ xong

    private DataTable<DonHang>? orderTable;
    private int shownPage = 1;       // trang và cột sắp xếp bảng đang hiện
    private string shownSort = "";

    /// <summary>Lọc tại chỗ cùng quy tắc với máy chủ, để bảng đổi ngay khi đang gõ.</summary>
    private List<DonHang> VisibleOrders => filters.Search == ""
        ? orders
        : orders.Where(o => o.MaDonHang.ToString().StartsWith(filters.Search, StringComparison.Ordinal)
            || o.SoNhanMon?.ToString() == filters.Search).ToList();

    private string EmptyText
    {
        get
        {
            if (loading && orders.Count == 0) return "Đang tải đơn hàng…";
            if (filters.Search != "") return searchPending || loading ? "Đang tìm…" : $"Không có đơn khớp \"{filters.Search}\".";
            return filters.Active ? "Không tìm thấy đơn hàng nào phù hợp với bộ lọc." : "Hôm nay chưa có đơn hàng nào.";
        }
    }

    /// <summary>Ô tìm kiếm chỉ giữ chữ số; ngừng gõ một lúc mới hỏi máy chủ.</summary>
    private async Task OnSearchInput(ChangeEventArgs e)
    {
        string raw = e.Value?.ToString() ?? "";
        string digits = new(raw.Where(char.IsAsciiDigit).Take(10).ToArray());

        int version = ++searchVersion;
        searchPending |= digits != filters.Search;
        filters.Search = digits;
        filters.SearchText = raw;
        filters.SearchHint = digits != raw;

        if (filters.SearchHint)
        {
            // Vẽ một nhịp với chuỗi vừa gõ rồi mới bỏ chữ cái, nếu không Blazor coi giá trị ô là không đổi và để nguyên chữ cái
            StateHasChanged();
            await Task.Yield();
            if (version != searchVersion) return;

            filters.SearchText = digits;
            StateHasChanged();
        }

        if (!searchPending) return;

        await Task.Delay(SearchDelayMs, pageCts.Token);
        if (version != searchVersion) return;

        searchPending = false;
        await LoadFirstPage();
    }

    /// <summary>Bỏ lượt tìm đang chờ, trước khi đổi bộ lọc bằng nút.</summary>
    private void CancelPendingSearch()
    {
        searchVersion++;
        searchPending = false;
    }

    private Task ApplyFilter()
    {
        // Đơn đã hủy không còn chưa thu / đã thu
        if (filters.StatusFilter == TrangThaiPhucVus.CancelledFilter) filters.PaymentFilter = "";
        return LoadFirstPage();
    }

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc, tìm kiếm, sắp xếp và tải lại.</summary>
    private Task RefreshAll()
    {
        CancelPendingSearch();
        filters.Reset();
        staleCheckedAt = DateTime.MinValue;
        alert = null;
        return LoadFirstPage();
    }

    /// <summary>Bảng báo người dùng đổi trang hoặc bấm tiêu đề cột. Đổi sắp xếp thì về trang 1.</summary>
    private async Task OnTableRequest(LoadDataArgs args)
    {
        var column = args.Sorts?.FirstOrDefault(s => s.SortOrder is not null);
        string sort = column?.Property switch
        {
            nameof(DonHang.MaDonHang) => LocDonHang.TheoMa,
            nameof(DonHang.TongTien) => LocDonHang.TheoTongTien,
            _ => ""
        };
        if (sort != "" && column!.SortOrder == SortOrder.Descending) sort = "-" + sort;

        shownPage = (args.Skip ?? 0) / PageSize + 1;
        shownSort = sort;

        int next = sort == filters.Sort ? Math.Clamp(shownPage, 1, totalPages) : 1;
        if (sort == filters.Sort && next == page) return;

        filters.Sort = sort;
        page = next;
        await LoadOrders();
    }

    /// <summary>Trang tự về trang 1 hoặc tự bỏ sắp xếp → đưa bảng về cho khớp.</summary>
    private async Task SyncTable()
    {
        if (orderTable is null) return;

        if (filters.Sort == "" && shownSort != "")
        {
            shownSort = "";
            await orderTable.ResetAsync();
        }
        else if (page != shownPage)
        {
            shownPage = page;
            await orderTable.GoToPageAsync(page);
        }
    }

    // =========================================================================
    // CHỌN ĐƠN
    // =========================================================================

    private int? selectedId;
    private DonHang? selectedOrder;   // giữ riêng, vì đơn có thể không nằm trong trang đang xem

    private DonHang? SelectedRow => orders.Find(o => o.MaDonHang == selectedId);

    private void SelectOrder(DonHang? order)
    {
        if (order is null) return;

        newOrders.Remove(order.MaDonHang);   // đã mở xem
        selectedId = order.MaDonHang;
        receiptOpen = false;
        ShowOrder(SelectedRow ?? order);   // bản trong danh sách mới hơn bản lưu của thông báo đơn mới
        scrollToDetail = true;
    }

    /// <summary>Mọi chỗ đổi đơn ở khung chi tiết đều qua đây: chuyển sang đơn khác, hoặc nhận bản mới hơn của đơn đang xem.</summary>
    private void ShowOrder(DonHang? order)
    {
        var previous = selectedOrder;
        selectedOrder = order;
        if (order is null) return;

        if (previous is null || previous.MaDonHang != order.MaDonHang)
        {
            serving = new ServingState(order.SoNhanMon);
            payMethod = MethodOf(order);
        }
        else
        {
            serving.Sync(order.SoNhanMon);

            // Khách vừa đổi hình thức trên Tablet thì nút chọn đổi theo, còn lại giữ lựa chọn của nhân viên
            if (order.PhuongThucThanhToan != previous.PhuongThucThanhToan) payMethod = MethodOf(order);
        }

        // Đang hỏi thu tiền mà đơn vừa được thu / hủy ở máy khác → đóng hộp; đang ghi dở thì ConfirmPay tự báo kết quả
        if (payConfirm is { } dialog && order.TrangThaiThanhToan != TrangThaiDon.Pending)
        {
            payConfirm = null;
            FocusDetail();
            if (!dialog.Saving) ShowConflict(order.MaDonHang);
        }
    }

    private void CloseDetail()
    {
        selectedId = null;
        ShowOrder(null);
        receiptOpen = false;
        focusNext = () => orderTable?.FocusAsync() ?? Task.CompletedTask;
    }

    // =========================================================================
    // ĐƠN MỚI TỪ TABLET
    // =========================================================================

    private const int NewOrderScan = 30;   // số đơn mới nhất xem lại mỗi lần dò
    private static readonly TimeSpan ToastDuration = TimeSpan.FromSeconds(5);

    /// <summary>Đơn mới chưa mở xem: mã đơn → bản mới nhất của đơn, null khi chưa tải được.</summary>
    private readonly Dictionary<int, DonHang?> newOrders = [];
    private int? lastSeenOrderId;   // mã lớn nhất đã thấy, null = chưa dò lần nào
    private bool newBannerHidden;
    private string? toastText;
    private bool soundMuted;

    /// <summary>Đơn đến trước xử lý trước.</summary>
    private List<DonHang> UnseenNewOrders => newOrders.Values.OfType<DonHang>().OrderBy(o => o.MaDonHang).ToList();

    /// <summary>
    /// Các đơn mới nhất tính từ 00:00 hôm qua (phòng đồng hồ hai máy lệch nhau), lùi xa hơn nếu còn đơn mới chưa xem cũ hơn.
    /// Có mốc đầu để máy chủ không phải đếm cả bảng đơn. null khi không hỏi được, lượt sau thử lại.
    /// </summary>
    private async Task<List<DonHang>?> ScanNewest(CancellationToken ct)
    {
        DateTime from = UnseenNewOrders.Select(o => o.ThoiGianTao).Append(GioViet.Today.AddDays(-1)).Min();

        try
        {
            return (await OrderApi.GetPageAsync(1, NewOrderScan, new() { TuNgay = from }, ct)).Data;
        }
        catch (ApiException ex)
        {
            Logger.LogWarning("Không dò được đơn mới: {Message}", ex.Message);
            return null;
        }
    }

    /// <summary>Tìm đơn khách vừa đặt trong các đơn mới nhất. Lần đầu chỉ ghi mốc: đơn có sẵn không phải đơn mới.</summary>
    private async Task CheckNewOrders(List<DonHang>? newest)
    {
        if (newest is null) return;

        var arrived = newest.Where(o => o.MaDonHang > lastSeenOrderId && o.MaNguoiDung is null).ToList();
        lastSeenOrderId = newest.Select(o => o.MaDonHang).Append(lastSeenOrderId ?? 0).Max();

        foreach (var order in arrived) newOrders[order.MaDonHang] = order;
        foreach (var order in newest.Where(o => newOrders.ContainsKey(o.MaDonHang)))
        {
            // Đã phục vụ hoặc đã hủy ở máy khác thì thôi báo
            if (order.DangPhucVu) newOrders[order.MaDonHang] = order;
            else newOrders.Remove(order.MaDonHang);
        }

        if (arrived.Count == 0 || pageCts.IsCancellationRequested) return;

        newBannerHidden = false;
        _ = ShowToast(arrived.Count == 1 ? $"Đơn mới DH{arrived[0].MaDonHang} từ Tablet" : $"{arrived.Count} đơn mới từ Tablet");
        if (!soundMuted) await JS.PlayNewOrderSoundAsync();
    }

    private async Task ShowToast(string text)
    {
        toastText = text;
        await Task.Delay(ToastDuration, pageCts.Token);

        if (!ReferenceEquals(toastText, text)) return;   // đã có thông báo mới hơn, lượt đó sẽ ẩn
        toastText = null;
        StateHasChanged();
    }

    private async Task ToggleSound()
    {
        soundMuted = !soundMuted;
        await JS.SetNewOrderSoundMutedAsync(soundMuted);
        if (!soundMuted) await JS.PlayNewOrderSoundAsync();   // bật lại thì kêu thử một lần
    }

    private void OpenFromBanner(DonHang order)
    {
        SelectOrder(order);
        FocusDetail();
    }

    private void HideNewBanner()
    {
        newBannerHidden = true;
        focusNext = () => createButtonRef.FocusSafelyAsync();
    }

    // =========================================================================
    // ĐƠN TREO (tạo trước hôm nay mà chưa thu tiền, hoặc đã thu mà chưa phục vụ xong)
    // =========================================================================

    private static readonly TimeSpan StaleCheckEvery = TimeSpan.FromSeconds(60);
    private DateTime staleCheckedAt = DateTime.MinValue; // MinValue = đếm lại ngay ở lượt tải sau
    private List<StaleOrders> staleOrders = [];

    /// <summary>Loại đơn treo: thanh toán và bước phục vụ ("" = mọi bước) đúng như hai ô lọc, để "Xem các đơn này" ra đúng số đã đếm.</summary>
    private sealed record StaleKind(string Payment, string Serving, string Label, string NextStep);

    private sealed record StaleOrders(StaleKind Kind, int Count, DateTime Oldest);

    private static readonly StaleKind[] StaleKinds =
    [
        new(TrangThaiDon.Pending, "", "chưa thu", "thu tiền"),
        new(TrangThaiDon.Paid, TrangThaiPhucVus.Waiting, "đã thu nhưng chưa phục vụ", "phục vụ"),
        new(TrangThaiDon.Paid, TrangThaiPhucVus.Preparing, "đã thu nhưng còn đang chuẩn bị", "phục vụ")
    ];

    /// <summary>Dải nhắc đang hiện: bỏ loại đang xem đúng danh sách đó, và loại khác với ô lọc thanh toán đang chọn.</summary>
    private IEnumerable<StaleOrders> ShownStale => staleOrders.Where(s =>
        !filters.ViewingStale(s.Kind) && (filters.PaymentFilter == "" || filters.PaymentFilter == s.Kind.Payment));

    /// <summary>Đếm đơn treo từng loại, tối đa mỗi 60 giây một lần.</summary>
    private async Task CheckStale(CancellationToken ct)
    {
        if (DateTime.UtcNow - staleCheckedAt < StaleCheckEvery) return;

        try
        {
            int writes = orderWrites;
            var pages = await Task.WhenAll(StaleKinds.Select(kind => OrderApi.GetPageAsync(1, 1, new()
            {
                TrangThai = kind.Payment,
                TrangThaiPhucVu = kind.Serving,
                DenNgay = GioViet.Today.AddDays(-1),
                SapXep = LocDonHang.TheoMa
            }, ct)));

            if (writes != orderWrites) return;   // vừa có lệnh ghi trong lúc chờ, lượt sau đếm lại

            staleOrders = StaleKinds.Zip(pages)
                .Where(x => x.Second.Data.Count > 0)
                .Select(x => new StaleOrders(x.First, x.Second.Meta.Total, x.Second.Data[0].ThoiGianTao))
                .ToList();
            staleCheckedAt = DateTime.UtcNow;
        }
        catch (ApiException ex)
        {
            Logger.LogWarning("Không đếm được đơn treo: {Message}", ex.Message);
        }
    }

    private Task ShowStale(StaleOrders stale)
    {
        CancelPendingSearch();
        filters.ShowStale(stale.Kind, stale.Oldest.Date, GioViet.Today.AddDays(-1));
        return LoadFirstPage();
    }

    // =========================================================================
    // GỬI LỆNH GHI (đổi số, đổi bước, thu tiền, sửa, hủy)
    // =========================================================================

    private ActionResult? alert;   // kết quả thao tác gần nhất

    private void ShowAlert(int maDonHang, string message, bool isError = false) => alert = new(maDonHang, message, isError);

    /// <summary>
    /// Khung chung của mọi lệnh ghi: khóa nút trong lúc gửi, xử lý đơn vừa đổi ở máy khác (409), lỗi khác giao cho
    /// <paramref name="onError"/>. Rời trang thì lệnh bị hủy và Blazor tự bỏ qua.
    /// </summary>
    /// <param name="maDonHang">Đơn đang sửa, null khi tạo đơn mới.</param>
    /// <param name="setBusy">Bật / tắt cờ khóa nút của khối đang gửi.</param>
    /// <param name="action">Lệnh gọi API và việc làm tiếp khi thành công.</param>
    private async Task Send(int? maDonHang, Action<bool> setBusy, Func<CancellationToken, Task> action, Action<ApiException> onError)
    {
        setBusy(true);

        try
        {
            await action(pageCts.Token);
        }
        catch (ApiException ex) when (ex.Status == 409 && maDonHang is not null && ex.Code != ApiErrorCodes.PickupNumberInUse)
        {
            await OnConflict(maDonHang.Value);
        }
        catch (ApiException ex)
        {
            onError(ex);
        }
        finally
        {
            setBusy(false);
        }
    }

    /// <summary>Đơn vừa đổi ở máy khác: đóng hộp đang mở (dữ liệu trong hộp đã cũ), báo và tải lại.</summary>
    private async Task OnConflict(int maDonHang)
    {
        orderForm = null;
        cancelForm = null;
        payConfirm = null;
        ShowConflict(maDonHang);
        FocusDetail(maDonHang);
        StateHasChanged();   // đóng hộp và báo ngay, không chờ tải xong
        await LoadOrders();
    }

    private void ShowConflict(int maDonHang) => ShowAlert(maDonHang,
        $"Đơn DH{maDonHang} vừa được thay đổi ở máy khác nên thao tác chưa thực hiện. Đã tải lại đơn, hãy kiểm tra rồi thao tác lại.",
        isError: true);

    /// <summary>Thay bản của đơn trong danh sách và khung chi tiết bằng bản máy chủ vừa trả về.</summary>
    private void Replace(DonHang updated)
    {
        orderWrites++;
        orders = orders.Select(o => o.MaDonHang == updated.MaDonHang ? updated : o).ToList();   // danh sách mới thì bảng mới vẽ lại
        if (selectedId == updated.MaDonHang) ShowOrder(updated);
    }

    private static readonly JsonSerializerOptions JsonWeb = new(JsonSerializerDefaults.Web);

    /// <summary>Các nguyên liệu thiếu trong lỗi 422 HET_NGUYEN_LIEU, rỗng với lỗi khác.</summary>
    private List<ThieuNguyenLieu> ReadShortages(ApiException ex)
    {
        if (ex.Code != ApiErrorCodes.OutOfIngredients || ex.Details is not { ValueKind: JsonValueKind.Array } details) return [];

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
    // PHỤC VỤ: số nhận món và bước phục vụ
    // =========================================================================

    private ServingState serving = new(null);
    private bool servingBusy;   // đang lưu số hoặc đổi bước

    private bool ChuaThu => selectedOrder?.TrangThaiThanhToan == TrangThaiDon.Pending;

    private void OnPickupInput(ChangeEventArgs e)
    {
        serving.ConfirmNoPickup = false;
        serving.PickupError = null;
        serving.PickupText = e.Value?.ToString() ?? "";
        serving.PickupDirty = true;
    }

    private async Task PickupKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && selectedOrder is { } order) await SavePickupNumber(order);
    }

    /// <summary>Nút "Nhập số nhận món" trong hộp hỏi lại.</summary>
    private void FocusPickupInput()
    {
        serving.ConfirmNoPickup = false;
        focusNext = () => pickupInputRef.FocusSafelyAsync();
    }

    private void CloseConfirmOnEscape(KeyboardEventArgs e)
    {
        if (e.Key == "Escape") serving.ConfirmNoPickup = false;
    }

    /// <returns>Đơn vừa lưu số, null nếu không lưu được.</returns>
    private async Task<DonHang?> SavePickupNumber(DonHang order)
    {
        var state = serving;   // người dùng có thể bấm sang đơn khác trong lúc chờ
        if (servingBusy || !state.PickupChanged(order.SoNhanMon)) return null;

        state.PickupError = SoNhanMons.KiemTra(state.PickupText);
        if (state.PickupError is not null) return null;

        DonHang? saved = null;
        await Send(order.MaDonHang, busy => servingBusy = busy, async ct =>
        {
            saved = await OrderApi.SetPickupNumberAsync(order.MaDonHang, SoNhanMons.Doc(state.PickupText), ct);
            state.PickupDirty = false;
            Replace(saved);
            ShowAlert(saved.MaDonHang, saved.SoNhanMon is { } so
                ? $"Đã gán số nhận món {so} cho đơn DH{saved.MaDonHang}."
                : $"Đã bỏ số nhận món của đơn DH{saved.MaDonHang}.");
        }, ex => state.PickupError = ex.Message);

        return saved;
    }

    /// <summary>Bắt đầu chuẩn bị: lưu số đang gõ dở; chưa có số nhận món thì hỏi lại trước.</summary>
    private async Task StartPreparing(DonHang order)
    {
        if (servingBusy) return;

        var state = serving;
        bool numberSaved = false;

        if (state.PickupDirty && state.PickupChanged(order.SoNhanMon))
        {
            if (state.PickupText == "")
            {
                state.PickupError = "Ô số nhận món đang trống. Nhập lại số, hoặc bấm Đổi số để bỏ số.";
                return;
            }

            if (await SavePickupNumber(order) is not { } saved || pageCts.IsCancellationRequested) return;

            order = saved;
            numberSaved = true;
            StateHasChanged();   // hiện số vừa lưu ngay, không chờ đổi bước
        }

        if (order.SoNhanMon is null)
        {
            state.ConfirmNoPickup = true;
            focusNext = () => confirmFirstButton.FocusSafelyAsync();
            return;
        }

        await SetServing(order, TrangThaiPhucVus.Preparing, state, numberSaved);
    }

    private async Task SetServing(DonHang order, string status, ServingState state, bool numberSaved = false)
    {
        if (servingBusy) return;

        state.ConfirmNoPickup = false;
        state.StepError = null;
        state.Shortages = [];

        await Send(order.MaDonHang, busy => servingBusy = busy, async ct =>
        {
            var updated = await OrderApi.SetServingStatusAsync(order.MaDonHang, status, ct);
            Replace(updated);
            staleCheckedAt = DateTime.MinValue;
            FocusDetail(updated.MaDonHang);

            int ma = updated.MaDonHang;
            ShowAlert(ma, status == TrangThaiPhucVus.Served
                ? $"Đơn DH{ma} đã phục vụ.{(updated.SoNhanMon is { } so ? $" Số {so} đã được giải phóng." : "")}"
                : numberSaved
                    ? $"Đã gán số {order.SoNhanMon} và bắt đầu chuẩn bị đơn DH{ma}."
                    : $"Đơn DH{ma} đang được chuẩn bị.");
        }, ex =>
        {
            state.StepError = ex.Message;
            state.Shortages = ReadShortages(ex);
            if (state == serving) focusNext = () => stepErrorRef.FocusSafelyAsync();
        });
    }

    // =========================================================================
    // THU TIỀN
    // =========================================================================

    private static readonly string[] PayMethods = [PhuongThucThanhToans.Cash, PhuongThucThanhToans.QrTransfer];

    private string payMethod = PhuongThucThanhToans.Cash;   // hình thức đang chọn ở khối thu tiền
    private PayConfirm? payConfirm;                         // hộp hỏi lại, null = đóng

    /// <summary>Hình thức của đơn; khách chưa chọn thì gợi ý tiền mặt.</summary>
    private static string MethodOf(DonHang order) => order.PhuongThucThanhToan ?? PhuongThucThanhToans.Cash;

    private void OpenPayConfirm(DonHang order)
    {
        alert = null;
        payConfirm = new PayConfirm(payMethod, order.TongTien);
    }

    private void ClosePayConfirm()
    {
        if (payConfirm is { Saving: true }) return;

        payConfirm = null;
        focusNext = () => payButtonRef.FocusSafelyAsync();
    }

    private async Task ConfirmPay()
    {
        if (payConfirm is not { Saving: false } dialog || selectedOrder is not { } order) return;

        dialog.Error = null;
        dialog.Shortages = [];
        await Send(order.MaDonHang, busy => dialog.Saving = busy, async ct =>
        {
            // Món có thể vừa được sửa ở máy khác, còn máy chủ thu theo tổng tiền mới → khác số trong hộp thì không thu
            var latest = await OrderApi.GetAsync(order.MaDonHang, ct);
            if (latest.TongTien != dialog.TongTien) await OnConflict(order.MaDonHang);
            else OnPaid(await OrderApi.PayAsync(order.MaDonHang, dialog.Method, ct));
        }, ex =>
        {
            if (payConfirm == dialog)
            {
                dialog.Error = ex.Message;
                dialog.Shortages = ReadShortages(ex);
            }
            else ShowAlert(order.MaDonHang, ex.Message, isError: true);   // hộp đã đóng vì đơn vừa đổi
        });
    }

    private void OnPaid(DonHang paid)
    {
        payConfirm = null;
        Replace(paid);
        staleCheckedAt = DateTime.MinValue;
        ShowAlert(paid.MaDonHang,
            $"Đơn DH{paid.MaDonHang} đã thanh toán {Money(paid.TongTien)} ({PhuongThucThanhToans.Label(paid.PhuongThucThanhToan)}).");
        FocusDetail(paid.MaDonHang);
    }

    // =========================================================================
    // TẠO ĐƠN TẠI QUẦY / SỬA ĐƠN
    // =========================================================================

    private OrderForm? orderForm;   // null = đóng

    private Task OpenCreateOrder() => OpenOrderForm(null);

    private Task OpenEditOrder() => selectedOrder is { CoTheSua: true } order ? OpenOrderForm(order) : Task.CompletedTask;

    private async Task OpenOrderForm(DonHang? order)
    {
        alert = null;
        var form = orderForm = new OrderForm(order) { MenuLoading = true };

        try
        {
            // Sửa đơn: tải cả món / topping tạm hết, ngừng bán để giữ lại những thứ đơn này đang có
            var menu = order is null ? MenuApi.GetSellableProductsAsync(pageCts.Token) : MenuApi.GetProductsAsync(pageCts.Token);
            var toppings = MenuApi.GetToppingsAsync(includeStopped: order is not null, pageCts.Token);

            form.SetMenu(await menu, await toppings);
            if (form.Menu.Count == 0) form.MenuError = "Hiện không có món nào bán được (hết hàng hoặc thiếu nguyên liệu).";
            form.ResetBuilder();
        }
        catch (ApiException ex)
        {
            form.MenuError = ex.Message;
        }
        finally
        {
            form.MenuLoading = false;
        }
    }

    private void CloseOrderForm()
    {
        if (orderForm is not { Saving: true }) orderForm = null;
    }

    private async Task SaveOrder()
    {
        if (orderForm is not { Saving: false, Lines.Count: > 0 } form) return;

        form.SaveError = null;
        form.Shortages = [];

        await Send(form.EditOrder?.MaDonHang, busy => form.Saving = busy, async ct =>
        {
            if (form.EditOrder is { } order) OnOrderUpdated(await OrderApi.UpdateAsync(order.MaDonHang, form.ToRequest(), ct));
            else await OnOrderCreated(await OrderApi.CreateAsync(form.ToRequest(), form.MaGui, ct));
        }, ex =>
        {
            form.SaveError = ex.Message;
            form.Shortages = ReadShortages(ex);
        });
    }

    private void OnOrderUpdated(DonHang saved)
    {
        orderForm = null;
        Replace(saved);
        if (selectedId == saved.MaDonHang) payMethod = MethodOf(saved);
        ShowAlert(saved.MaDonHang, $"Đã cập nhật đơn DH{saved.MaDonHang} — tổng mới {Money(saved.TongTien)}.");
    }

    private async Task OnOrderCreated(DonHang saved)
    {
        orderForm = null;
        ShowAlert(saved.MaDonHang, $"Đã tạo đơn DH{saved.MaDonHang} — tổng {Money(saved.TongTien)}.");
        StateHasChanged();   // đóng hộp và báo ngay, để nhân viên không tưởng chưa xong mà tạo lại
        await LoadFirstPage();

        // Đã mở hộp thu tiền / hủy của đơn khác trong lúc chờ → không chuyển đơn, nếu không hộp sẽ thu / hủy nhầm đơn
        if (payConfirm is not null || cancelForm is not null) return;

        SelectOrder(saved);
    }

    // =========================================================================
    // HỦY ĐƠN (chỉ Quản lý)
    // =========================================================================

    private CancelForm? cancelForm;   // null = đóng

    /// <summary>Đơn đã phục vụ thì không hủy được.</summary>
    private bool CoTheHuy => selectedOrder is { DangPhucVu: true };

    /// <summary>Lý do nút Sửa / Hủy đơn đang khóa, hiện thành dòng chữ vì điện thoại không đọc được title.</summary>
    private string? ActionBlockedReason
    {
        get
        {
            if (selectedOrder is not { } order) return null;
            if (order.DaHuy) return $"Đơn DH{order.MaDonHang} đã hủy — không sửa, không hủy được nữa.";

            var reasons = new List<string>();
            if (!order.CoTheSua) reasons.Add("chỉ sửa được đơn chưa thanh toán và chưa bắt đầu chuẩn bị");
            if (isAdmin && !CoTheHuy) reasons.Add("đơn đã phục vụ thì không hủy được");
            return reasons.Count == 0 ? null : $"Đơn DH{order.MaDonHang}: {string.Join("; ", reasons)}.";
        }
    }

    private void OpenCancelOrder()
    {
        alert = null;
        if (CoTheHuy) cancelForm = new CancelForm();
    }

    private void CloseCancelOrder()
    {
        if (cancelForm is { Saving: true }) return;

        cancelForm = null;
        focusNext = () => cancelButtonRef.FocusSafelyAsync();
    }

    private async Task ConfirmCancel()
    {
        if (cancelForm is not { Saving: false, HasReason: true } form || selectedOrder is not { } order) return;

        form.Error = null;
        await Send(order.MaDonHang, busy => form.Saving = busy, async ct =>
        {
            // Đơn vừa được thu tiền / bắt đầu pha ở máy khác thì câu hoàn tiền trong hộp đã sai → không hủy, báo xem lại
            var latest = await OrderApi.GetAsync(order.MaDonHang, ct);
            if (latest.TrangThaiThanhToan != order.TrangThaiThanhToan || latest.PhucVu != order.PhucVu) await OnConflict(order.MaDonHang);
            else OnOrderCancelled(await OrderApi.CancelAsync(order.MaDonHang, form.Reason.Trim(), ct));
        }, ex => form.Error = ex.Message);
    }

    private void OnOrderCancelled(DonHang cancelled)
    {
        cancelForm = null;
        Replace(cancelled);
        staleCheckedAt = DateTime.MinValue;
        ShowAlert(cancelled.MaDonHang, cancelled.DaHoanTien
            ? $"Đã hủy đơn DH{cancelled.MaDonHang} và đánh dấu hoàn tiền {Money(cancelled.TongTien)} cho khách."
            : $"Đã hủy đơn DH{cancelled.MaDonHang}.");
        FocusDetail(cancelled.MaDonHang);
    }

    // =========================================================================
    // HÓA ĐƠN (chỉ xem)
    // =========================================================================

    private bool receiptOpen;
    private bool receiptFailed;
    private string? receiptSignature;   // nội dung đang hiện trong hộp, đơn đổi thì dựng lại

    private bool ReceiptVisible => receiptOpen && selectedOrder is { DaHuy: false };

    private void OpenReceipt()
    {
        receiptOpen = true;
        receiptFailed = false;
        receiptSignature = null;
    }

    /// <summary>Chép mẫu #receipt-source vào khung xem hóa đơn.</summary>
    private async Task BuildReceipt()
    {
        if (!ReceiptVisible || receiptFailed) return;

        string signature = JsonSerializer.Serialize(selectedOrder);
        if (signature == receiptSignature) return;
        receiptSignature = signature;

        try
        {
            await JS.InvokeVoidAsync("appHelpers.buildReceiptFrame", "#receipt-source", Quan.KhoGiayMm, receiptRef);
        }
        catch (JSException ex)
        {
            Logger.LogError(ex, "Không dựng được hóa đơn để xem.");
            receiptFailed = true;
            StateHasChanged();
        }
    }

    /// <summary>"29.000", "0,5": số trên hóa đơn và danh sách nguyên liệu thiếu.</summary>
    private static string Number(decimal value) => value.ToString("#,##0.##", Vi);

    // =========================================================================
    // VIỆC LÀM SAU KHI VẼ: đưa con trỏ, cuộn, dựng hóa đơn, khớp lại bảng
    // =========================================================================

    private ElementReference detailHeading;
    private ElementReference createButtonRef;
    private ElementReference cancelButtonRef;
    private ElementReference payButtonRef;
    private ElementReference pickupInputRef;
    private ElementReference confirmFirstButton;
    private ElementReference stepErrorRef;
    private ElementReference receiptRef;

    private Func<Task>? focusNext;   // nút vừa bấm biến mất → nơi nhận con trỏ sau lần vẽ kế tiếp
    private bool scrollToDetail;     // màn hình hẹp: cuộn tới khung chi tiết

    private void FocusDetail() => focusNext = () => detailHeading.FocusSafelyAsync();

    /// <summary>Đưa con trỏ về tiêu đề khung chi tiết, nếu vẫn đang xem đơn này.</summary>
    private void FocusDetail(int maDonHang)
    {
        if (selectedId == maDonHang) FocusDetail();
    }

    private void ChangeLineQuantity(OrderForm form, int index, ChangeEventArgs e)
    {
        // Số sai → ô được vẽ lại với số cũ, đưa con trỏ về lại ô đó
        if (!form.ChangeLineQuantity(index, e)) focusNext = () => form.QtyInputs[index].FocusSafelyAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            soundMuted = await JS.IsNewOrderSoundMutedAsync();
            if (soundMuted) StateHasChanged();
        }

        if (focusNext is { } focus)
        {
            focusNext = null;
            await focus();
        }

        if (scrollToDetail)
        {
            scrollToDetail = false;
            await JS.TryInvokeAsync("appHelpers.scrollIntoViewOnNarrow", ".detail-panel", 1200);
        }

        await BuildReceipt();
        await SyncTable();
    }

    public async ValueTask DisposeAsync()
    {
        refreshTimer?.Dispose();
        pageCts.Cancel();
        pageCts.Dispose();
        if (realtime is not null) await realtime.DisposeAsync();
    }

    // =========================================================================
    // DỮ LIỆU CỦA TỪNG KHỐI (mở hộp / chuyển đơn thì tạo bản mới)
    // =========================================================================

    /// <summary>Kết quả thao tác và đơn mà nó nói tới.</summary>
    private sealed record ActionResult(int MaDonHang, string Message, bool IsError);

    /// <summary>Khối phục vụ của đơn đang xem.</summary>
    private sealed class ServingState(int? soNhanMon)
    {
        private int? serverNumber = soNhanMon;

        /// <summary>Chữ đang có trong ô, giữ nguyên cả khi gõ sai để ô không bị xóa trắng.</summary>
        public string PickupText { get; set; } = soNhanMon.ToString() ?? "";
        public bool PickupDirty { get; set; }       // đã gõ mà chưa lưu
        public string? PickupError { get; set; }
        public bool ConfirmNoPickup { get; set; }   // đang hỏi lại vì chưa có số nhận món
        public string? StepError { get; set; }
        public List<ThieuNguyenLieu> Shortages { get; set; } = [];

        /// <summary>Ô đang khác số đã lưu của đơn, kể cả khi gõ sai.</summary>
        public bool PickupChanged(int? saved) => SoNhanMons.KiemTra(PickupText) is not null || SoNhanMons.Doc(PickupText) != saved;

        /// <summary>Nhận số mới nhất từ máy chủ. Giữ số đang gõ dở, trừ khi máy khác vừa đổi số của chính đơn này.</summary>
        public void Sync(int? latest)
        {
            if (PickupDirty && latest != serverNumber)
            {
                PickupDirty = false;
                PickupError = latest is { } so
                    ? $"Số nhận món của đơn này vừa được đổi ở máy khác thành {so}. Kiểm tra lại trước khi đổi."
                    : "Số nhận món của đơn này vừa được bỏ ở máy khác. Kiểm tra lại trước khi nhập.";
            }

            if (!PickupDirty) PickupText = latest.ToString() ?? "";
            serverNumber = latest;
        }
    }

    /// <summary>Hộp hỏi lại trước khi thu tiền, giữ hình thức và số tiền lúc mở hộp.</summary>
    private sealed class PayConfirm(string method, decimal tongTien)
    {
        public string Method => method;
        public decimal TongTien => tongTien;
        public bool TienMat => method == PhuongThucThanhToans.Cash;
        public bool Saving { get; set; }
        public string? Error { get; set; }
        public List<ThieuNguyenLieu> Shortages { get; set; } = [];
    }

    private sealed class CancelForm
    {
        public string Reason { get; set; } = "";
        public bool HasReason => !string.IsNullOrWhiteSpace(Reason);
        public bool Saving { get; set; }
        public string? Error { get; set; }
        public Modal? Dialog { get; set; }
    }

    /// <summary>Một dòng món trong đơn đang lên. Tiền chỉ là tạm tính, máy chủ tính giá chính thức.</summary>
    private sealed record DraftLine(
        int MaChiTietMon, string TenMon, string TenKichThuoc, decimal GiaSize, int SoLuong, string? GhiChu, List<Topping> Toppings)
    {
        public decimal DonGia => GiaSize + Toppings.Sum(t => t.GiaThem);
        public decimal ThanhTien => DonGia * SoLuong;

        public string ToppingText => string.Join(", ", Toppings.Select(t => t.TenTopping));

        /// <summary>Dòng nhỏ dưới tên món: size và ghi chú.</summary>
        public string SubText => JoinParts(TenKichThuoc, GhiChu);

        /// <summary>Size và topping, để phân biệt hai dòng cùng món.</summary>
        public string Variant => JoinParts(TenKichThuoc, Toppings.Count > 0 ? "topping " + ToppingText : null);

        private static string JoinParts(params string?[] parts) =>
            string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    /// <summary>Hộp tạo / sửa đơn: ô "Thêm món" và các món đã lên.</summary>
    private sealed class OrderForm
    {
        private readonly string? snapshot;

        public OrderForm(DonHang? editOrder)
        {
            EditOrder = editOrder;

            if (editOrder is not null)
            {
                PaymentMethod = MethodOf(editOrder);
                Lines = (editOrder.ChiTiet ?? []).Select(ToDraftLine).ToList();
            }

            snapshot = FormSnapshot.Of(Content);
        }

        /// <summary>Đơn đang sửa, null = tạo đơn mới.</summary>
        public DonHang? EditOrder { get; }

        /// <summary>Mã của đơn đang tạo: mất mạng rồi bấm lại vẫn là mã này nên không tạo đơn thứ hai.</summary>
        public string MaGui { get; } = Guid.NewGuid().ToString("N");

        public string PaymentMethod { get; set; } = PhuongThucThanhToans.Cash;
        public List<DraftLine> Lines { get; } = [];

        public bool Saving { get; set; }
        public string? SaveError { get; set; }
        public List<ThieuNguyenLieu> Shortages { get; set; } = [];
        public Modal? Dialog { get; set; }

        /// <summary>Món hoặc hình thức thanh toán đã đổi → hỏi lại khi đóng hộp.</summary>
        public bool Changed => FormSnapshot.Changed(snapshot, Content);
        private object Content => new { Lines, PaymentMethod };

        public DatMonRequest ToRequest() => new()
        {
            // Sửa đơn mà không đổi hình thức → gửi null để backend giữ nguyên, không ghi đè hình thức khách vừa đổi trên Tablet
            PhuongThucThanhToan = EditOrder is { } old && PaymentMethod == MethodOf(old) ? null : PaymentMethod,
            ChiTiet = Lines.Select(l => new DongDatMonRequest
            {
                MaChiTietMon = l.MaChiTietMon,
                SoLuong = l.SoLuong,
                GhiChu = l.GhiChu,
                Toppings = l.Toppings.Count == 0 ? null : l.Toppings.Select(t => t.MaTopping).ToList()
            }).ToList(),
            ChiTietDaXem = EditOrder?.ChiTiet?.Select(l => l.MaChiTietDon).ToList()
        };

        /// <summary>
        /// Dòng món của đơn đang sửa → dòng đang lên. Tên lưu trong đơn là "Tên món - Size L" (món theo size) hoặc chỉ tên món
        /// (món một giá), nên chỉ tách khi đuôi đúng là size: "Bánh kem dâu - Noel" giữ nguyên cả tên.
        /// </summary>
        private static DraftLine ToDraftLine(ChiTietDon line)
        {
            int cut = line.TenMonLuu.LastIndexOf(" - Size ", StringComparison.Ordinal);
            var (name, size) = cut > 0 ? (line.TenMonLuu[..cut], line.TenMonLuu[(cut + 3)..]) : (line.TenMonLuu, "");
            var toppings = line.Toppings
                .Select(t => new Topping { MaTopping = t.MaTopping, TenTopping = t.TenToppingLuu, GiaThem = t.DonGiaTopping })
                .ToList();

            return new(line.MaChiTietMon, name, size, line.DonGiaBan, line.SoLuong, CleanNote(line.GhiChu), toppings);
        }

        private static string? CleanNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        // ---- Ô "Thêm món và topping vào đơn"

        public bool MenuLoading { get; set; }
        public string? MenuError { get; set; }
        public List<Mon> Menu { get; private set; } = [];
        public List<Topping> AvailableToppings { get; private set; } = [];

        public int ProductId { get; set; }
        public int SizeId { get; set; }
        public int? Quantity { get; set; } = 1;   // null = ô trống hoặc không phải số
        public string? QuantityError { get; set; }
        public string Note { get; set; } = "";
        public HashSet<int> SelectedToppingIds { get; } = [];
        public bool ToppingsFull => SelectedToppingIds.Count >= ToppingToiDa;

        public Mon? Product => Menu.Find(m => m.MaTenMon == ProductId);
        public List<GiaTheoSize> Sizes => Product is { } p
            ? p.KichThuoc.Where(s => InOrder(s) || (p.CoTheBan && s.DangApDung && s.DuNguyenLieu)).ToList()
            : [];
        public GiaTheoSize? Size => Sizes.Find(s => s.MaChiTietMon == SizeId);

        /// <summary>Cà phê, trà, bánh chỉ có một giá → không hiện ô Kích cỡ.</summary>
        public bool OneSize => Product is { } p && KieuMons.MotGia(p.KieuMon);

        public string PriceText => Size is not { } size ? ""
            : size.GiaSauGiam < size.GiaBan ? $"{Money(size.GiaSauGiam)} (gốc {Money(size.GiaBan)})"
            : Money(size.GiaSauGiam);

        /// <summary>
        /// Món và topping để chọn: thứ đang bán được, cộng thứ đơn đang sửa đã có — backend không kiểm lại phần đã có, và chính
        /// đơn này có thể đang giữ phần hàng cuối nên thực đơn báo hết.
        /// </summary>
        public void SetMenu(List<Mon> products, List<Topping> toppings)
        {
            Menu = products.Where(m => m.CoTheBan || m.KichThuoc.Any(InOrder)).OrderBy(m => m.TenDanhMuc).ThenBy(m => m.TenMon).ToList();
            AvailableToppings = toppings.Where(t => InOrder(t) || (t.ConHang && !t.NgungBan && t.DuNguyenLieu)).ToList();
            KeepOrderedPrices();
        }

        private bool InOrder(GiaTheoSize size) => EditOrder?.ChiTiet?.Any(l => l.MaChiTietMon == size.MaChiTietMon) == true;

        private bool InOrder(Topping topping) =>
            EditOrder?.ChiTiet?.Any(l => l.Toppings.Any(t => t.MaTopping == topping.MaTopping)) == true;

        /// <summary>Món và topping đơn đang sửa đã có thì giữ giá lúc đặt như backend, không lấy giá thực đơn hiện tại.</summary>
        private void KeepOrderedPrices()
        {
            foreach (var line in EditOrder?.ChiTiet ?? [])
            {
                var size = Menu.SelectMany(m => m.KichThuoc).FirstOrDefault(s => s.MaChiTietMon == line.MaChiTietMon);
                if (size is not null && size.GiaSauGiam != line.DonGiaBan) size.GiaBan = size.GiaSauGiam = line.DonGiaBan;

                foreach (var ordered in line.Toppings)
                {
                    if (AvailableToppings.Find(t => t.MaTopping == ordered.MaTopping) is { } topping) topping.GiaThem = ordered.DonGiaTopping;
                }
            }
        }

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

        /// <summary>Chọn sẵn size M; món không có M thì lấy size đầu tiên.</summary>
        public void OnProductChanged() =>
            SizeId = (Sizes.Find(s => s.MaKichThuoc == KichThuoc.MacDinh) ?? Sizes.FirstOrDefault())?.MaChiTietMon ?? 0;

        public void ToggleTopping(int id, ChangeEventArgs e)
        {
            if (e.Value is true) SelectedToppingIds.Add(id);
            else SelectedToppingIds.Remove(id);
        }

        /// <summary>Thêm món đang chọn; đã có dòng giống hệt (món, size, topping, ghi chú) thì cộng dồn số lượng.</summary>
        public void AddItem()
        {
            if (Product is not { } product || Size is not { } size) return;

            if (Quantity is not { } quantity || quantity is < 1 or > SoLuongToiDa)
            {
                QuantityError = $"Nhập số lượng từ 1 đến {SoLuongToiDa}.";
                return;
            }

            // Đã tích topping rồi mới đổi sang món không cho topping → bỏ topping
            var toppings = KieuMons.ChoTopping(product.KieuMon)
                ? AvailableToppings.Where(t => SelectedToppingIds.Contains(t.MaTopping)).ToList()
                : [];
            string sizeName = OneSize ? "" : size.TenKichThuoc;
            var line = new DraftLine(size.MaChiTietMon, product.TenMon, sizeName, size.GiaSauGiam, quantity, CleanNote(Note), toppings);

            int index = Lines.FindIndex(l => SameItem(l, line));
            int existing = index < 0 ? 0 : Lines[index].SoLuong;

            if (existing + quantity > SoLuongToiDa)
            {
                QuantityError = $"Đơn đã có {existing} phần món này (cùng size, topping, ghi chú) — mỗi dòng tối đa {SoLuongToiDa}.";
                return;
            }

            if (index < 0) Lines.Add(line);
            else Lines[index] = Lines[index] with { SoLuong = existing + quantity };

            SaveError = null;
            Shortages = [];
            LineQtyError = null;
            ClearOptions();   // giữ món đang chọn vì khách hay gọi nhiều ly cùng món
        }

        private static bool SameItem(DraftLine a, DraftLine b) =>
            a.MaChiTietMon == b.MaChiTietMon
            && string.Equals(a.GhiChu, b.GhiChu, StringComparison.CurrentCultureIgnoreCase)
            && a.Toppings.Select(t => t.MaTopping).Order().SequenceEqual(b.Toppings.Select(t => t.MaTopping).Order());

        // ---- Bảng các món trong đơn

        public string? LineQtyError { get; private set; }
        private int lineQtyErrorIndex;
        public int QtyVersion { get; private set; }   // tăng khi nhập sai → @key đổi → ô số lượng được vẽ lại với số cũ
        public Dictionary<int, ElementReference> QtyInputs { get; } = [];

        public bool QtyInvalid(int index) => LineQtyError is not null && lineQtyErrorIndex == index;

        /// <returns>false khi số không hợp lệ: giữ số cũ và báo lỗi.</returns>
        public bool ChangeLineQuantity(int index, ChangeEventArgs e)
        {
            var line = Lines[index];
            if (int.TryParse(e.Value?.ToString(), out int quantity) && quantity is >= 1 and <= SoLuongToiDa)
            {
                Lines[index] = line with { SoLuong = quantity };
                LineQtyError = null;
                return true;
            }

            string variant = line.Variant == "" ? "" : $" ({line.Variant})";
            LineQtyError = $"Số lượng mỗi dòng từ 1 đến {SoLuongToiDa} — đã giữ {line.SoLuong} phần {line.TenMon}{variant}. Muốn bỏ món thì bấm ×.";
            lineQtyErrorIndex = index;
            QtyVersion++;
            return false;
        }

        public void RemoveLine(int index)
        {
            Lines.RemoveAt(index);
            LineQtyError = null;
        }
    }

    /// <summary>Bộ lọc, tìm kiếm và sắp xếp của danh sách; các ô trên trang sửa trực tiếp.</summary>
    private sealed class OrderFilters
    {
        public string Search { get; set; } = "";       // chữ số dùng để lọc
        public string SearchText { get; set; } = "";   // nội dung đang hiện trong ô tìm kiếm
        public bool SearchHint { get; set; }           // vừa gõ ký tự không phải số
        public DateRange Dates { get; } = new();
        public string StatusFilter { get; set; } = "";    // trạng thái phục vụ hoặc "đã hủy", "" = tất cả
        public string PaymentFilter { get; set; } = "";   // PENDING / PAID, "" = tất cả
        public string Sort { get; set; } = "";            // xem LocDonHang.SapXep

        public int ActiveFilterCount =>
            (Dates.Active ? 1 : 0) + (StatusFilter != "" ? 1 : 0) + (PaymentFilter != "" ? 1 : 0);

        public bool Active => Search != "" || ActiveFilterCount > 0 || Sort != "";

        /// <summary>
        /// Trang 1 chắc chắn chứa các đơn mới nhất. "Hôm nay" trong 30 phút đầu ngày thì không chắc: đồng hồ hai máy lệch
        /// vài phút, đơn vừa tạo có thể còn mang ngày hôm qua.
        /// </summary>
        public bool NewestFirst => Search == "" && StatusFilter == "" && PaymentFilter == "" && Sort == "" && !Dates.IsCustom
            && (Dates.Applied != DatePresets.Today || GioViet.Now.TimeOfDay >= TimeSpan.FromMinutes(30));

        /// <summary>Đang xem đúng danh sách đơn treo loại này.</summary>
        public bool ViewingStale(StaleKind kind) =>
            PaymentFilter == kind.Payment && (kind.Serving == "" || StatusFilter == kind.Serving)
            && Dates.IsCustom && Dates.To is { } to && to.Date < GioViet.Today;

        public LocDonHang ToQuery()
        {
            // "Đã hủy" là trạng thái thanh toán, các lựa chọn còn lại của ô này là trạng thái phục vụ
            bool cancelled = StatusFilter == TrangThaiPhucVus.CancelledFilter;
            return new()
            {
                TrangThai = cancelled ? TrangThaiDon.Cancelled : PaymentFilter,
                TrangThaiPhucVu = cancelled ? "" : StatusFilter,
                TuNgay = Dates.From,
                DenNgay = Dates.To,
                SapXep = Sort,
                TimKiem = Search
            };
        }

        public void Reset()
        {
            ClearSearch();
            StatusFilter = PaymentFilter = Sort = "";
            Dates.Reset();
        }

        private void ClearSearch()
        {
            Search = SearchText = "";
            SearchHint = false;
        }

        public void ShowStale(StaleKind kind, DateTime from, DateTime to)
        {
            ClearSearch();
            StatusFilter = kind.Serving;
            PaymentFilter = kind.Payment;
            Dates.SetCustom(from, to);
        }
    }
}
