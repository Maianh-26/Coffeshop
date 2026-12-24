using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Promotions;

/// <summary>
/// Quản lý khuyến mãi: mã, phần trăm giảm, khoảng ngày và các món áp dụng (thêm / sửa / xóa, lọc theo trạng thái).
/// API: api/v1/khuyen-mai, mon (danh sách món để chọn).
/// </summary>
public partial class Promotions : CrudPage
{
    [Inject] private PromotionService PromotionApi { get; set; } = default!;
    [Inject] private MenuService MenuApi { get; set; } = default!;

    private List<KhuyenMai> promotions = [];
    private List<Mon> products = [];
    private string? productsError;

    // Danh sách món chưa tải xong → KHÔNG được gửi maTenMons (backend sẽ coi là "gỡ hết món")
    private bool productsLoading;
    private bool productsReady;

    // Món đã ngừng bán đang gắn khuyến mãi này: không hiện trong ô chọn nhưng phải giữ khi lưu
    private List<int> stoppedProductIds = [];

    private string search = "";
    private string statusFilter = "";
    private bool filtersOpen;       // màn hình hẹp: khung bộ lọc đang mở

    // Bảng (DataTable / RadzenDataGrid): tự phân trang 10 dòng và sắp xếp theo cột
    private DataTable<KhuyenMai>? table;

    private bool sorted;   // đang sắp xếp theo một cột (nút Làm mới đổi chữ gợi ý)
    private readonly FilteredView<KhuyenMai> promotionView = new();

    /// <summary>Mốc thời gian để tính trạng thái (đặt lại mỗi lần tải danh sách).</summary>
    private DateTime now = GioViet.Now;
    private int? selected;

    private bool editing;
    private string? dateError;      // 409 trùng ngày với khuyến mãi khác → hiện ngay dưới ô ngày
    private bool focusDateError;    // vừa có dateError → đưa focus vào ô Ngày kết thúc sau khi vẽ lại
    private DateInput? endDateInput;

    /// <summary>Khuyến mãi của hộp Xóa, chốt lúc mở hộp: bảng tải lại trong lúc hộp đang mở có thể làm mất dòng đang chọn.</summary>
    private KhuyenMai? dialogItem;

    private KhuyenMaiForm model = new();

    // Chỉ tính dòng khớp bộ lọc: khuyến mãi bị lọc không còn được "chọn" ngầm cho nút Sửa / Xóa (chuyển trang → bảng tự bỏ chọn)
    private KhuyenMai? Selected => FilteredPromotions.Find(p => p.MaKhuyenMai == selected);

    private string DialogTitle => dialog switch
    {
        "form" => editing ? "Sửa khuyến mãi" : "Thêm khuyến mãi",
        "delete" => "Xóa khuyến mãi",
        _ => ""
    };

    private int ActiveFilterCount => statusFilter != "" ? 1 : 0;

    // Đang lọc / tìm / sắp xếp khác mặc định → nút Làm mới đổi chữ gợi ý
    private bool FiltersActive => ActiveFilterCount > 0 || search.Trim() != "" || sorted;

    private string RefreshTitle => FiltersActive ? "Làm mới và bỏ lọc, xem toàn bộ khuyến mãi" : "Làm mới danh sách khuyến mãi";

    private string EmptyText =>
        loading ? "Đang tải dữ liệu…"
        : FiltersActive ? "Không có khuyến mãi khớp bộ lọc."
        : "Chưa có khuyến mãi.";

    private List<KhuyenMai> FilteredPromotions
    {
        get
        {
            string term = SearchText.Fold(search);

            return promotionView.Get((promotions, now, term, statusFilter), () => promotions.Where(p =>
                SearchText.Contains(p.Code, term)
                && (statusFilter == "" || TrangThaiKhuyenMai.Of(p, now) == statusFilter)));
        }
    }

    protected override Task OnInitializedAsync() => Load();

    // Nút lưu bị khóa lúc gửi nên focus rơi ra ngoài: có lỗi trùng ngày thì đưa focus về ô Ngày kết thúc
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!focusDateError || endDateInput is null) return;

        focusDateError = false;

        try
        {
            await endDateInput.FocusAsync();
        }
        catch (JSException)
        {
        }
    }

    protected override Task Load() => LoadSafely(async () =>
    {
        promotions = await PromotionApi.GetAllAsync(pageCts.Token);
        now = GioViet.Now;
    });

    /// <summary>
    /// Danh sách món cho ô "Món áp dụng" (tải lại mỗi lần mở form), đánh dấu sẵn các món <paramref name="chosen"/>
    /// của khuyến mãi đang sửa. Một món nằm được trong nhiều khuyến mãi khác ngày nên không cần biết khuyến mãi khác của món.
    /// Kết quả chỉ vào đúng form đang mở lúc bắt đầu tải: đóng hộp rồi mở khuyến mãi khác trong lúc chờ thì bỏ kết quả của
    /// lượt cũ, không để món của khuyến mãi này lẫn sang khuyến mãi kia.
    /// </summary>
    private async Task LoadProducts(IReadOnlyCollection<int> chosen)
    {
        var form = model;
        bool Current() => ReferenceEquals(form, model);

        productsError = null;
        productsReady = false;
        productsLoading = true;
        products = [];
        stoppedProductIds = [];
        TakeSnapshot();   // sửa trong lúc chờ danh sách món vẫn được hỏi khi đóng

        try
        {
            var all = await MenuApi.GetProductsAsync(pageCts.Token);
            if (!Current()) return;

            products = all.Where(m => !m.NgungBan).OrderBy(m => m.TenDanhMuc).ThenBy(m => m.TenMon).ToList();
            stoppedProductIds = all
                .Where(m => m.NgungBan && chosen.Contains(m.MaTenMon))
                .Select(m => m.MaTenMon)
                .ToList();
            bool untouched = !FormChanged;
            form.MaTenMons = products
                .Where(m => chosen.Contains(m.MaTenMon))
                .Select(m => m.MaTenMon)
                .ToHashSet();
            // Món đã chọn nằm trong form nên chụp lại — trừ khi người dùng đã sửa trong lúc chờ (giữ để còn hỏi khi đóng)
            if (untouched) TakeSnapshot();
            productsReady = true;
        }
        catch (ApiException ex)
        {
            if (Current()) productsError = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (Current()) productsLoading = false;
        }
    }

    /// <summary>Đổi tìm kiếm / bộ lọc: bảng về trang 1.</summary>
    private Task Filter() => table?.FirstPageAsync() ?? Task.CompletedTask;

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc / tìm kiếm / sắp xếp, về trang 1 và tải lại.</summary>
    private async Task RefreshAll()
    {
        search = "";
        statusFilter = "";
        sorted = false;
        if (table is not null) await table.ResetAsync();
        message = null;

        await Reload();
    }

    private async Task Add()
    {
        editing = false;
        error = null;
        dateError = null;
        message = null;
        model = new KhuyenMaiForm { NgayBatDau = GioViet.Today, NgayKetThuc = GioViet.Today.AddDays(7) };
        dialog = "form";
        await LoadProducts([]);
    }

    private async Task Edit()
    {
        if (Selected is not { } source) return;

        editing = true;
        error = null;
        dateError = null;
        message = null;
        model = new KhuyenMaiForm
        {
            MaKhuyenMai = source.MaKhuyenMai,
            Code = source.Code,
            PhanTramGiam = DinhDang.Gon(source.PhanTramGiam),   // 15.00 → 15 trong ô số
            NgayBatDau = source.NgayBatDau.Date,
            NgayKetThuc = source.NgayKetThuc.Date
        };
        dialog = "form";

        await LoadProducts(source.MaTenMons);
    }

    /// <summary>Tách mã khuyến mãi sau mỗi dấu _ / - để chèn chỗ xuống dòng (giữ nguyên dấu).</summary>
    private static IEnumerable<string> CodeParts(string code) =>
        System.Text.RegularExpressions.Regex.Split(code, "(?<=[_-])").Where(p => p.Length > 0);

    private static string GroupTitle(Mon mon) =>
        string.IsNullOrWhiteSpace(mon.TenDanhMuc) ? "Chưa có danh mục" : mon.TenDanhMuc;

    /// <summary>Giá gốc các size đang bán, ví dụ "29.000 – 42.000 đ" (giúp phân biệt món khi chọn).</summary>
    private static string PriceRange(Mon mon)
    {
        var prices = mon.KichThuoc.Where(s => s.DangApDung).Select(s => s.GiaBan).ToList();
        if (prices.Count == 0) return "";

        decimal min = prices.Min(), max = prices.Max();
        return min == max
            ? Money(min)
            : $"{min.ToString("N0", Vi)} – {Money(max)}";
    }

    private void ToggleProduct(int id, ChangeEventArgs e)
    {
        if (e.Value is true) model.MaTenMons.Add(id);
        else model.MaTenMons.Remove(id);
    }

    private void AskDelete()
    {
        if (Selected is null) return;

        error = null;
        message = null;
        dialogItem = Selected;
        dialog = "delete";
    }

    // Form không hợp lệ ở trình duyệt → bỏ lỗi máy chủ của lần lưu trước (kể cả lỗi trùng ngày), chỉ còn lỗi dưới từng ô
    protected override void ClearError()
    {
        base.ClearError();
        dateError = null;
    }

    protected override object? FormState => dialog == "form" ? model : null;

    private async Task Save()
    {
        if (saving || productsLoading) return;

        dateError = null;

        // Ngày chọn trên form là giờ địa phương "không múi giờ" — tránh gửi kèm +07:00
        static DateTime Plain(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Unspecified);

        var request = new KhuyenMaiRequest
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            PhanTramGiam = model.PhanTramGiam,
            NgayBatDau = Plain(model.NgayBatDau!.Value.Date),
            NgayKetThuc = Plain(GioViet.HetNgayTronGiay(model.NgayKetThuc!.Value)),
            // Chưa tải được danh sách món → gửi null = giữ nguyên món áp dụng (không gỡ hết).
            // Có danh sách → món đã chọn + món ngừng bán đang gắn khuyến mãi này (không để mất).
            MaTenMons = productsReady ? model.MaTenMons.Concat(stoppedProductIds).Distinct().ToList() : null
        };

        await Execute(async () =>
        {
            var saved = editing
                ? await PromotionApi.UpdateAsync(model.MaKhuyenMai, request, pageCts.Token)
                : await PromotionApi.CreateAsync(request, pageCts.Token);

            selected = saved.MaKhuyenMai;
            return editing ? $"Đã cập nhật khuyến mãi {saved.Code}." : $"Đã thêm khuyến mãi {saved.Code}.";
        });
    }

    protected override void OnWriteError(ApiException ex)
    {
        if (ex.Code != ApiErrorCodes.PromotionDateOverlap)
        {
            base.OnWriteError(ex);
            return;
        }

        dateError = ex.Message;
        focusDateError = true;
    }

    private void ClearDateError() => dateError = null;

    private async Task Delete()
    {
        if (dialogItem is not { } target) return;

        await Execute(async () =>
        {
            await PromotionApi.DeleteAsync(target.MaKhuyenMai, pageCts.Token);
            selected = null;
            return $"Đã xóa khuyến mãi {target.Code}.";
        });
    }
}
