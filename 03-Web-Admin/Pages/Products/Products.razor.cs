using CoffeeShop.Admin.Components;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Pages.Products;

/// <summary>
/// Quản lý thực đơn: món (giá gốc theo size), danh mục, topping và công thức (định mức nguyên liệu).
/// Danh sách size (Size M / Size L) có sẵn trong CSDL, chỉ dùng để hiện ô giá trong form món — không quản lý ở đây.
/// Khuyến mãi gắn cho món được quản lý ở trang Khuyến mãi — trang này chỉ hiện và lưu giá gốc.
/// API: api/v1/mon, danh-muc, topping, kich-thuoc (chỉ đọc), chi-tiet-mon/{id}/cong-thuc, topping/{id}/cong-thuc.
/// </summary>
public partial class Products : IDisposable
{
    [Inject] private ProductService ProductApi { get; set; } = default!;
    [Inject] private CategoryService CategoryApi { get; set; } = default!;
    [Inject] private ToppingService ToppingApi { get; set; } = default!;
    [Inject] private InventoryService InventoryApi { get; set; } = default!;
    [Inject] private ILogger<Products> Logger { get; set; } = default!;

    private readonly CancellationTokenSource pageCts = new();

    private List<Mon> products = [];
    private List<DanhMuc> categories = [];
    private List<Topping> toppings = [];
    private List<KichThuoc> sizes = [];
    private List<NguyenLieu> ingredients = [];

    /// <summary>"products" | "categories" | "toppings"</summary>
    private string activeTab = "products";
    private bool ProductTab => activeTab == "products";
    private bool CategoryTab => activeTab == "categories";
    private bool ToppingTab => activeTab == "toppings";

    private bool loading;
    private bool refreshing;     // đang tải lại do bấm nút Làm mới (biểu tượng xoay)
    private bool uploading;      // đang tải ảnh món lên máy chủ (khóa nút lưu)
    private string? imageError;  // lỗi chọn / tải ảnh, hiện ngay dưới ô chọn file
    private string? imageStatus; // "Đã tải ảnh … lên" (chưa lưu vào món đến khi bấm lưu)
    private bool imageBroken;    // ảnh xem trước không mở được (file vừa tải hoặc link cũ của món)
    private int imageInputKey;   // đổi để vẽ lại ô chọn file trống (xem ResetImageInput)
    private bool focusImageInput;

    // Bánh: ô "Hàng bán sẵn trong kho" — đánh dấu đỏ + đưa con trỏ vào khi lưu mà chưa chọn
    private ElementReference stockSelectRef;
    private bool stockMissing;
    private bool focusStockSelect;
    private InputFile? imageFileInput;
    private bool saving;
    private bool editing;
    private string? loadError;
    private string? error;
    private string? message;

    // Bảng của từng tab (DataTable / RadzenDataGrid: tự phân trang 10 dòng và sắp xếp theo cột)
    private DataTable<Mon>? productTable;
    private DataTable<DanhMuc>? categoryTable;
    private DataTable<Topping>? toppingTable;
    private bool sorted;   // bảng đang sắp xếp theo một cột (nút Làm mới đổi chữ gợi ý)

    /// <summary>Màn hình điện thoại (MainLayout): ẩn cột phụ của bảng.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Độ rộng cột trên màn hình rộng; điện thoại để bảng tự chia (không tràn ngang).</summary>
    private string? W(string width) => Narrow ? null : width;

    private readonly FilteredView<Mon> productView = new();
    private readonly FilteredView<DanhMuc> categoryView = new();
    private readonly FilteredView<Topping> toppingView = new();

    private string search = "";
    private string categoryFilter = "";
    private string statusFilter = "";
    private bool filtersOpen;    // màn hình hẹp: khung bộ lọc đang mở (giống trang Đơn hàng / Kho)

    /// <summary>Khóa dòng đang chọn: mã món / danh mục / topping.</summary>
    private string? selected;

    /// <summary>"" | "product" | "category" | "topping" | "delete" | "recipe"</summary>
    private string dialog = "";

    private ProductForm productModel = new();
    private NameForm nameModel = new();
    private ToppingForm toppingModel = new();

    // Công thức: món chỉ XEM (sửa trong form Thêm / Sửa món); topping thêm / sửa định lượng tại đây
    private int recipeOwner;      // MaTopping đang sửa định lượng
    private bool recipeLoading;
    private List<RecipeRow> recipe = [];
    private List<(GiaTheoSize Size, List<CongThucDong> Lines)> recipeView = [];
    private bool formLoading;     // form món đang tải nguyên liệu / công thức các size
    private bool formLoadFailed;  // tải form lỗi → khóa nút Lưu (tránh lưu bảng công thức trống đè công thức thật)

    private static readonly CultureInfo Vi = new("vi-VN");

    private static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    // =====================================================================
    // FORM
    // =====================================================================

    public class ProductForm
    {
        public int MaTenMon { get; set; }

        [Required(ErrorMessage = "Nhập tên món.")]
        [StringLength(150, ErrorMessage = "Tên món tối đa 150 ký tự.")]
        public string TenMon { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục.")]
        public int MaDanhMuc { get; set; }

        /// <summary>Đường dẫn ảnh: chỉ đặt bằng ô chọn file (máy chủ trả "/images/mon/…") hoặc giữ ảnh cũ của món.</summary>
        public string? HinhAnh { get; set; }

        /// <summary>Chỉ chọn khi sửa: Đang bán / Tạm hết / Ngừng bán. Món mới luôn Đang bán.</summary>
        public string TrangThai { get; set; } = TrangThaiMon.DangBan;

        public List<SizePrice> Prices { get; set; } = [];
    }

    public class SizePrice
    {
        public string MaKichThuoc { get; set; } = "";
        public string TenKichThuoc { get; set; } = "";
        public bool Ban { get; set; }
        public decimal? GiaBan { get; set; }

        /// <summary>Size M: luôn bán, không bỏ tick được.</summary>
        public bool BatBuoc => MaKichThuoc == KichThuoc.MacDinh;

        /// <summary>Công thức của size (bắt buộc ≥ 1 dòng khi size được bán).</summary>
        public List<RecipeRow> Recipe { get; set; } = [];
    }

    public class NameForm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nhập tên danh mục.")]
        [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
        public string Ten { get; set; } = "";

        /// <summary>Kiểu món của danh mục (KieuMons) — danh mục mới phải tự chọn.</summary>
        [Required(ErrorMessage = "Chọn kiểu món.")]
        public string KieuMon { get; set; } = "";
    }

    public class ToppingForm
    {
        public int MaTopping { get; set; }

        [Required(ErrorMessage = "Nhập tên topping.")]
        [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
        public string TenTopping { get; set; } = "";

        [Required(ErrorMessage = "Nhập giá thêm.")]
        [Range(0, 1_000_000_000, ErrorMessage = "Giá thêm không được âm.")]
        public decimal? GiaThem { get; set; }

        /// <summary>Chỉ chọn khi sửa: Đang bán / Tạm hết / Ngừng bán. Topping mới luôn Đang bán.</summary>
        public string TrangThai { get; set; } = TrangThaiMon.DangBan;
    }

    /// <summary>Cờ của backend → lựa chọn trong form (món đang "Hết nguyên liệu" hiện là Đang bán).</summary>
    private static string StatusOf(bool conHang, bool ngungBan) =>
        ngungBan ? TrangThaiMon.NgungBan : !conHang ? TrangThaiMon.TamHet : TrangThaiMon.DangBan;

    // =====================================================================
    // DANH SÁCH & LỌC
    // =====================================================================

    /// <summary>
    /// Chuỗi tìm đã bỏ dấu, chữ thường (xem <see cref="SearchText"/>): gõ "ba" ra "Bạc xỉu", "ca phe" ra "Cà phê".
    /// Trước đây so từng ký tự nên "ạ"/"à" khác "a" → gõ không dấu không tìm ra món có dấu.
    /// </summary>
    private string Term => SearchText.Fold(search);

    /// <summary>Khớp tên (không phân biệt dấu) hoặc mã (chuỗi số chứa chuỗi gõ).</summary>
    private static bool Matches(int id, string name, string term) =>
        term.Length == 0
        || id.ToString(CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal)
        || SearchText.Contains(name, term);

    private List<Mon> ProductMatches
    {
        get
        {
            string term = Term;
            return productView.Get((products, term, categoryFilter, statusFilter), () => products.Where(p =>
                Matches(p.MaTenMon, p.TenMon, term)
                && (categoryFilter == "" || p.MaDanhMuc.ToString(CultureInfo.InvariantCulture) == categoryFilter)
                && (statusFilter == "" || TrangThaiMon.Of(p) == statusFilter)));
        }
    }

    private List<DanhMuc> CategoryMatches
    {
        get
        {
            string term = Term;
            return categoryView.Get((categories, term), () => categories.Where(c => Matches(c.MaDanhMuc, c.TenDanhMuc, term)));
        }
    }

    private List<Topping> ToppingMatches
    {
        get
        {
            string term = Term;
            return toppingView.Get((toppings, term, statusFilter), () => toppings.Where(t =>
                Matches(t.MaTopping, t.TenTopping, term)
                && (statusFilter == "" || TrangThaiMon.Of(t) == statusFilter)));
        }
    }

    // ---------------------------------------------------------------- Bộ lọc (đồng bộ trang Đơn hàng / Kho)

    /// <summary>Tab có ô lọc ngoài ô tìm kiếm (Món: danh mục + trạng thái; Topping: trạng thái).</summary>
    private bool HasFilters => ProductTab || ToppingTab;

    private int ActiveFilterCount =>
        (ProductTab && categoryFilter != "" ? 1 : 0) + (HasFilters && statusFilter != "" ? 1 : 0);

    // Đang lọc / tìm / sắp xếp khác mặc định → nút Làm mới đổi chữ gợi ý (bấm sẽ đưa về mặc định)
    private bool FiltersActive => Term != "" || ActiveFilterCount > 0 || sorted;

    private string TabNoun => ToppingTab ? "topping" : CategoryTab ? "danh mục" : "món";

    private string RefreshTitle => FiltersActive ? $"Làm mới và bỏ lọc, xem toàn bộ {TabNoun}" : $"Làm mới danh sách {TabNoun}";

    private string SearchPlaceholder => $"Tìm theo tên hoặc mã {TabNoun}…";

    private string EmptyText =>
        loading ? "Đang tải dữ liệu…"
        : FiltersActive ? $"Không có {TabNoun} khớp bộ lọc."
        : $"Chưa có {TabNoun}.";

    // Dòng đang chọn trong các dòng khớp bộ lọc: dòng vừa bị lọc mất (ví dụ sửa sang "Ngừng bán" khi đang lọc "Đang bán")
    // không còn được chọn ngầm cho Sửa / Xóa / Công thức. Chuyển trang trong bảng thì bảng tự bỏ chọn.
    private Mon? SelectedProduct => ProductTab ? ProductMatches.Find(p => p.MaTenMon.ToString() == selected) : null;
    private DanhMuc? SelectedCategory => CategoryTab ? CategoryMatches.Find(c => c.MaDanhMuc.ToString() == selected) : null;
    private Topping? SelectedTopping => ToppingTab ? ToppingMatches.Find(t => t.MaTopping.ToString() == selected) : null;

    private bool HasSelection => SelectedProduct is not null || SelectedCategory is not null || SelectedTopping is not null;

    /// <summary>
    /// Món / topping đã ngừng bán thì không xóa nữa (backend chỉ xóa mềm: chuyển sang Ngừng bán để giữ lịch sử đơn).
    /// Bán lại: Sửa → Trạng thái "Đang bán".
    /// </summary>
    private string? DeleteBlockedReason =>
        SelectedProduct is { NgungBan: true } || SelectedTopping is { NgungBan: true }
            ? "Đã ngừng bán — chọn Sửa để bán lại"
            // Backend không cho xóa danh mục còn món (kể cả món ngừng bán) → chặn trước, khỏi mở hộp xác nhận rồi mới báo lỗi
            : SelectedCategory is { } c && products.Count(p => p.MaDanhMuc == c.MaDanhMuc) is > 0 and var n
                ? $"Danh mục còn {n} món — chuyển món sang danh mục khác trước"
                : null;

    private string SelectedName =>
        SelectedProduct?.TenMon ?? SelectedCategory?.TenDanhMuc ?? SelectedTopping?.TenTopping ?? "";

    private string DialogTitle => dialog switch
    {
        "product" => editing ? "Sửa món" : "Thêm món mới",
        "category" => editing ? "Sửa danh mục" : "Thêm danh mục",
        "topping" => editing ? "Sửa topping" : "Thêm topping",
        "delete" => ProductTab ? "Xóa món" : ToppingTab ? "Xóa topping" : "Xóa danh mục",
        "recipe" => ToppingTab ? "Định lượng topping" : $"Công thức món {SelectedProduct?.TenMon}",
        _ => ""
    };

    /// <summary>Giá theo size đang bán, ví dụ "M 29.000 đ · L 35.000 đ".</summary>
    private static IEnumerable<GiaTheoSize> ActiveSizes(Mon m) => m.KichThuoc.Where(s => s.DangApDung);

    /// <summary>Kiểu món của danh mục đang chọn trong form món (null = chưa chọn danh mục).</summary>
    private string? ProductKind => categories.FirstOrDefault(c => c.MaDanhMuc == productModel.MaDanhMuc)?.KieuMon;

    /// <summary>Giá của món một giá trong form (dòng size M ẩn tên size).</summary>
    private SizePrice? SinglePrice => productModel.Prices.FirstOrDefault(p => p.BatBuoc);

    /// <summary>Dòng nguyên liệu kho của bánh (dòng công thức đầu của size M) — chưa có thì mở sẵn một dòng.</summary>
    private static RecipeRow StockRow(SizePrice single)
    {
        if (single.Recipe.Count == 0) single.Recipe.Add(new());
        return single.Recipe[0];
    }

    /// <summary>
    /// Đổi danh mục trong form món: sang kiểu bán sẵn (bánh) từ kiểu pha chế thì bỏ công thức đang có — không để bánh tự gắn
    /// nhầm nguyên liệu đầu tiên của công thức cũ (vd. hạt cà phê); người dùng phải tự chọn nguyên liệu kho.
    /// </summary>
    private void ProductCategoryChanged()
    {
        if (!KieuMons.GanMotNguyenLieu(ProductKind) || SinglePrice is not { } single) return;
        bool wasBanh = editing && products.FirstOrDefault(p => p.MaTenMon == productModel.MaTenMon) is { } old
                       && KieuMons.GanMotNguyenLieu(old.KieuMon);
        if (!wasBanh) single.Recipe = [new()];
    }

    /// <summary>
    /// Báo trước khi đổi kiểu món của danh mục đang có món: máy chủ tắt Size L (sang kiểu một giá)
    /// hoặc xóa công thức (sang bán sẵn) của các món đó.
    /// </summary>
    private string? CategoryKindWarning
    {
        get
        {
            if (!editing || categories.FirstOrDefault(c => c.MaDanhMuc == nameModel.Id) is not { } c) return null;
            if (c.KieuMon == nameModel.KieuMon || nameModel.KieuMon == "") return null;
            int n = products.Count(p => p.MaDanhMuc == c.MaDanhMuc);
            if (n == 0) return null;
            return nameModel.KieuMon switch
            {
                KieuMons.BanSan when c.KieuMon == KieuMons.TheoSize => $"{n} món của danh mục sẽ chỉ còn một giá (bỏ Size L) và bị xóa công thức — chưa bán được tới khi gắn hàng bán sẵn ở nút Sửa của từng món.",
                KieuMons.BanSan => $"{n} món của danh mục sẽ bị xóa công thức (trừ món đã gắn đúng 1 hàng bán sẵn) — chưa bán được tới khi gắn hàng bán sẵn ở nút Sửa của từng món.",
                KieuMons.CongThucCoDinh when c.KieuMon == KieuMons.BanSan => $"{n} món của danh mục chưa có công thức — nhập công thức ở nút Sửa của từng món.",
                KieuMons.CongThucCoDinh => $"{n} món của danh mục sẽ chỉ còn một giá (giá Size M), Size L bị tắt. Đơn cũ giữ nguyên.",
                _ when c.KieuMon == KieuMons.BanSan => $"{n} món của danh mục chưa có công thức — nhập công thức ở nút Sửa của từng món; thêm Size L nếu món có.",
                _ => $"{n} món của danh mục giữ giá hiện có (Size M); thêm Size L ở nút Sửa của từng món nếu cần."
            };
        }
    }

    protected override Task OnInitializedAsync() => Load();

    private async Task Load()
    {
        loading = true;
        loadError = null;

        try
        {
            var productTask = ProductApi.GetAllAsync(pageCts.Token);
            var categoryTask = CategoryApi.GetAllAsync(pageCts.Token);
            var toppingTask = ToppingApi.GetAllAsync(includeStopped: true, pageCts.Token);
            var sizeTask = CategoryApi.GetSizesAsync(pageCts.Token);

            products = await productTask;
            categories = await categoryTask;
            toppings = await toppingTask;
            sizes = await sizeTask;

        }
        catch (ApiException ex)
        {
            loadError = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            loading = false;
        }
    }

    private void Select(int? id) => selected = id?.ToString(CultureInfo.InvariantCulture);

    /// <summary>Đổi tìm kiếm / bộ lọc: bỏ chọn dòng, bảng về trang 1.</summary>
    private async Task Filter()
    {
        selected = null;
        await FirstPage();
    }

    private Task FirstPage() =>
        ToppingTab ? toppingTable?.FirstPageAsync() ?? Task.CompletedTask
        : CategoryTab ? categoryTable?.FirstPageAsync() ?? Task.CompletedTask
        : productTable?.FirstPageAsync() ?? Task.CompletedTask;

    /// <summary>Đưa bộ lọc, tìm kiếm và sắp xếp về mặc định, về trang 1.</summary>
    private async Task ResetFilters()
    {
        search = "";
        categoryFilter = "";
        statusFilter = "";
        selected = null;
        sorted = false;

        var table = ToppingTab ? toppingTable?.ResetAsync() : CategoryTab ? categoryTable?.ResetAsync() : productTable?.ResetAsync();
        if (table is not null) await table;
    }

    // Mỗi tab một bảng riêng (vẽ mới khi đổi tab) → trang 1, không sắp xếp
    private void SwitchTab(string tab)
    {
        if (activeTab == tab) return;

        activeTab = tab;
        message = null;
        filtersOpen = false;
        search = "";
        categoryFilter = "";
        statusFilter = "";
        selected = null;
        sorted = false;
    }

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc / tìm kiếm / sắp xếp của tab đang xem, về trang 1 và tải lại dữ liệu mới nhất.</summary>
    private async Task RefreshAll()
    {
        await ResetFilters();

        // Đang có lượt tải khác (mở trang, sau khi lưu) → chỉ bỏ lọc, không gọi API thêm lần nữa
        if (refreshing || loading) return;

        message = null;
        refreshing = true;

        try
        {
            await Load();
        }
        finally
        {
            refreshing = false;
        }
    }

    private void Prepare()
    {
        formSnapshot = null;   // chụp lại khi form mới mở / tải xong
        error = null;
        message = null;
        uploading = false;
        imageError = null;
        imageStatus = null;
        imageBroken = false;
        focusImageInput = false;
    }

    // ---- Hỏi lại khi đóng form có thay đổi chưa lưu (Esc / × / Hủy — Components/Modal.HasChanges)
    private Modal? formModal;
    private string? formSnapshot;

    /// <summary>Nội dung đang sửa của hộp đang mở; hộp chỉ xem / xác nhận → null (đóng không hỏi).</summary>
    private object? FormState => dialog switch
    {
        "product" => productModel,
        "category" => nameModel,
        "topping" => toppingModel,
        "recipe" when ToppingTab => recipe,
        _ => null,
    };

    private bool FormChanged => FormSnapshot.Changed(formSnapshot, FormState);

    private void TakeSnapshot() => formSnapshot = FormSnapshot.Of(FormState);

    /// <summary>Nút Hủy / Đóng trong hộp: đi qua Modal để cùng hỏi lại như Esc / ×.</summary>
    private Task CancelDialog() => formModal?.RequestCloseAsync() ?? Task.CompletedTask;

    private void Close()
    {
        if (saving) return;

        dialog = "";
        error = null;
    }

    // =====================================================================
    // THÊM / SỬA
    // =====================================================================

    private async Task Add()
    {
        Prepare();
        editing = false;

        switch (activeTab)
        {
            case "categories":
                nameModel = new NameForm();
                dialog = "category";
                TakeSnapshot();
                break;
            case "toppings":
                toppingModel = new ToppingForm();
                dialog = "topping";
                TakeSnapshot();
                break;
            default:
                productModel = new ProductForm
                {
                    // Không chọn sẵn danh mục: người dùng phải tự chọn (tránh lưu nhầm danh mục đầu danh sách)
                    MaDanhMuc = 0,
                    // Size M tick sẵn (bắt buộc), mở sẵn một dòng công thức để nhập
                    Prices = sizes.Select(s => new SizePrice
                    {
                        MaKichThuoc = s.MaKichThuoc,
                        TenKichThuoc = s.TenKichThuoc,
                        Ban = s.MaKichThuoc == KichThuoc.MacDinh,
                        Recipe = s.MaKichThuoc == KichThuoc.MacDinh ? [new()] : []
                    }).ToList()
                };
                stockMissing = false;
                dialog = "product";
                await LoadProductForm(null);
                break;
        }
    }

    private async Task Edit()
    {
        Prepare();
        editing = true;

        if (SelectedProduct is { } p)
        {
            productModel = new ProductForm
            {
                MaTenMon = p.MaTenMon,
                TenMon = p.TenMon,
                MaDanhMuc = p.MaDanhMuc,
                HinhAnh = p.HinhAnh,
                TrangThai = StatusOf(p.ConHang, p.NgungBan),
                Prices = sizes.Select(s =>
                {
                    var price = p.KichThuoc.FirstOrDefault(k => k.MaKichThuoc == s.MaKichThuoc);
                    return new SizePrice
                    {
                        MaKichThuoc = s.MaKichThuoc,
                        TenKichThuoc = s.TenKichThuoc,
                        // Size M luôn bán: món cũ chưa có M thì tick sẵn để nhập giá
                        Ban = (price?.DangApDung ?? false) || s.MaKichThuoc == KichThuoc.MacDinh,
                        GiaBan = price?.GiaBan
                    };
                }).ToList()
            };
            stockMissing = false;
            dialog = "product";
            await LoadProductForm(p);
        }
        else if (SelectedCategory is { } c)
        {
            nameModel = new NameForm { Id = c.MaDanhMuc, Ten = c.TenDanhMuc, KieuMon = c.KieuMon };
            dialog = "category";
            TakeSnapshot();
        }
        else if (SelectedTopping is { } t)
        {
            toppingModel = new ToppingForm
            {
                MaTopping = t.MaTopping, TenTopping = t.TenTopping, GiaThem = t.GiaThem, TrangThai = StatusOf(t.ConHang, t.NgungBan)
            };
            dialog = "topping";
            TakeSnapshot();
        }
    }

    /// <summary>
    /// Tải những gì form món cần: danh sách nguyên liệu và (khi sửa) công thức hiện có của từng size —
    /// kể cả size đang tắt, để bật lại thì công thức cũ hiện sẵn.
    /// </summary>
    private async Task LoadProductForm(Mon? product)
    {
        // Ghi vào đúng form đang mở lúc bắt đầu tải: đóng hộp thoại rồi mở món khác trong lúc chờ
        // thì kết quả của lượt cũ chỉ rơi vào form cũ (đã bỏ), không đè công thức sang món mới
        var form = productModel;
        formLoading = true;
        formLoadFailed = false;

        try
        {
            await LoadIngredients();

            if (product is not null)
            {
                var loads = product.KichThuoc
                    .Select(async s => (s.MaKichThuoc, Lines: await ProductApi.GetRecipeAsync(s.MaChiTietMon, pageCts.Token)))
                    .ToList();

                foreach (var (size, lines) in await Task.WhenAll(loads))
                {
                    if (form.Prices.FirstOrDefault(p => p.MaKichThuoc == size) is { } price)
                        price.Recipe = RecipeRules.FromLines(lines);
                }
            }

            // Size đang bán mà chưa có công thức (món cũ): mở sẵn một dòng trống để nhập
            foreach (var price in form.Prices.Where(p => p.Ban && p.Recipe.Count == 0)) price.Recipe.Add(new());
        }
        catch (ApiException ex) when (ReferenceEquals(form, productModel))
        {
            error = $"{ex.Message} Đóng và mở lại form để thử lại.";
            formLoadFailed = true;
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(form, productModel))
            {
                formLoading = false;
                // giá + công thức đã nạp đủ: từ đây mới tính là "đã sửa" (hộp món đã đóng / đổi sang form khác thì thôi)
                if (dialog == "product") TakeSnapshot();
            }
        }
    }

    private async Task LoadIngredients() =>
        ingredients = (await InventoryApi.GetIngredientsAsync(ct: pageCts.Token)).OrderBy(i => i.TenNguyenLieu).ToList();

    /// <summary>Tải lại nguyên liệu sau lỗi 422 — lỗi ở bước này bỏ qua (câu báo 422 đã nêu tên nguyên liệu).</summary>
    private async Task TryReloadIngredients()
    {
        try
        {
            await LoadIngredients();
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
    }

    // ---------------------------------------------------------------- Ảnh món

    /// <summary>
    /// Chọn file ảnh trong máy: kiểm tra loại / cỡ rồi tải lên máy chủ API ngay (POST mon/anh) và điền đường dẫn
    /// vào form. Ảnh chỉ gắn vào món khi bấm Thêm món / Lưu thay đổi.
    /// </summary>
    private async Task UploadImage(InputFileChangeEventArgs e)
    {
        // Đóng hộp rồi mở form khác trong lúc chờ → kết quả không rơi sang form mới
        if (uploading) return;   // đang tải ảnh trước: bỏ qua lần chọn thêm (ô file không khóa để giữ con trỏ trong hộp)

        var form = productModel;
        var file = e.File;
        imageError = null;
        imageStatus = null;

        if (AnhMon.KiemTra(file.Size, file.ContentType) is { } loi)
        {
            imageError = loi;
            ResetImageInput(focus: true);
            return;
        }

        uploading = true;

        try
        {
            await using var stream = file.OpenReadStream(AnhMon.KichThuocToiDa, pageCts.Token);
            string path = await ProductApi.UploadImageAsync(stream, file.Name, file.ContentType, pageCts.Token);
            if (!ReferenceEquals(form, productModel)) return;

            form.HinhAnh = path;
            imageBroken = false;
            imageStatus = $"Đã tải ảnh {file.Name}.";
        }
        catch (ApiException ex) when (ReferenceEquals(form, productModel))
        {
            imageError = ex.Message;
        }
        catch (ApiException)
        {
        }
        catch (Exception ex) when (ex is IOException or JSException && ReferenceEquals(form, productModel))
        {
            Logger.LogWarning(ex, "Không đọc được file ảnh {Name}.", file.Name);
            imageError = "Không đọc được file ảnh này. Chọn lại file khác.";
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(form, productModel))
            {
                uploading = false;
                ResetImageInput(focus: true);
            }
        }
    }

    /// <summary>
    /// Làm trống ô chọn file (đổi @key → vẽ ô mới): ô không còn ghi tên file cũ, chọn lại đúng file đó vẫn tải được.
    /// <paramref name="focus"/>: đưa con trỏ về ô file sau khi vẽ (không để rơi ra ngoài hộp thoại).
    /// </summary>
    private void ResetImageInput(bool focus)
    {
        imageInputKey++;
        focusImageInput |= focus;
    }

    private void ClearImage()
    {
        productModel.HinhAnh = null;
        imageBroken = false;
        imageStatus = null;
        imageError = null;
        ResetImageInput(focus: true);   // nút Xóa ảnh vừa biến mất
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (focusStockSelect)
        {
            focusStockSelect = false;
            await stockSelectRef.FocusSafelyAsync();
        }

        if (focusRecipeTarget)
        {
            focusRecipeTarget = false;
            await recipeTargetRef.FocusSafelyAsync();
        }

        if (!focusImageInput) return;

        focusImageInput = false;
        if (imageFileInput?.Element is { } input) await input.FocusSafelyAsync();
    }

    /// <summary>Tick chọn bán một size: chưa có công thức thì mở sẵn một dòng nguyên liệu.</summary>
    private static void SizeToggled(SizePrice price)
    {
        if (price.Ban && price.Recipe.Count == 0) price.Recipe.Add(new());
    }

    /// <summary>Gọi API ghi: khóa nút, báo lỗi trong hộp thoại, đóng hộp thoại và tải lại khi xong.</summary>
    private async Task Execute(Func<Task<string>> action)
    {
        if (saving) return;

        saving = true;
        error = null;

        try
        {
            message = await action();
            dialog = "";
            await Load();
        }
        catch (ApiException ex)
        {
            error = ex.Message;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            saving = false;
        }
    }

    // Form không hợp lệ ở trình duyệt → bỏ lỗi máy chủ của lần lưu trước, chỉ còn lỗi dưới từng ô (CN-06).
    // Giữ lỗi "không tải được form" vì nó hướng dẫn đóng / mở lại.
    private void ClearError()
    {
        if (!formLoadFailed) error = null;
    }

    private async Task SaveProduct()
    {
        // Danh mục đã chọn (EditForm bắt chọn danh mục trước) → kiểu món quyết định gửi giá / công thức nào
        if (ProductKind is not { } kind)
        {
            error = "Chọn danh mục của món.";
            return;
        }
        bool motGia = KieuMons.MotGia(kind);
        bool coCongThuc = KieuMons.CoCongThuc(kind);
        bool motNguyenLieu = KieuMons.GanMotNguyenLieu(kind);

        // Món một giá (cà phê, trà, bánh): chỉ một giá, máy chủ lưu ở size M; món theo size: các size đang tick
        var prices = productModel.Prices.Where(p => motGia ? p.BatBuoc : p.Ban).ToList();

        if (!prices.Any(p => p.BatBuoc))
        {
            error = motGia
                ? "Chưa tải được bảng giá — đóng và mở lại form."
                : "Món phải có giá size M (size cố định của quán); size L thêm nếu món có.";
            return;
        }

        if (prices.FirstOrDefault(p => p.GiaBan is null or < 0) is { } badPrice)
        {
            error = motGia ? "Nhập giá bán (không âm)." : $"Nhập giá bán (không âm) cho {badPrice.TenKichThuoc}.";
            return;
        }

        // Chỉ chặn khi ảnh vừa chọn trong lần này mà không mở được; ảnh cũ tạm không tải được (mạng chập chờn)
        // thì vẫn cho lưu các thay đổi khác
        string? oldImage = editing ? products.FirstOrDefault(p => p.MaTenMon == productModel.MaTenMon)?.HinhAnh : null;
        if (imageBroken && !string.Equals(productModel.HinhAnh?.Trim() ?? "", oldImage?.Trim() ?? "", StringComparison.Ordinal))
        {
            error = "Ảnh không mở được — chọn file khác hoặc bấm Xóa ảnh rồi lưu lại.";
            return;
        }

        // Món pha chế bắt buộc có công thức cho mọi size đang bán (chủ quán chốt Q1, P4) — backend cũng chặn.
        // Món bán sẵn (bánh): bắt buộc chọn 1 hàng bán sẵn trong kho (chủ quán 07/12/2026); các dòng công thức khác (vừa đổi danh mục) bỏ qua
        if (motNguyenLieu)
        {
            var stock = prices[0].Recipe.FirstOrDefault();
            stockMissing = stock is not { MaNguyenLieu: > 0 };
            if (stockMissing || RecipeRules.IsStopped(stock!, ingredients) || RecipeRules.IsWrongKind(stock!, ingredients, LoaiHangKho.BanSan))
            {
                error = stockMissing ? "Chọn hàng bán sẵn trong kho của món."
                    : RecipeRules.IsStopped(stock!, ingredients) ? "Hàng trong kho đã ngừng sử dụng — chọn hàng khác."
                    : RecipeRules.WrongKindMessage(LoaiHangKho.BanSan) + ".";
                focusStockSelect = true;
                return;
            }
        }
        else if (coCongThuc)
        {
            foreach (var price in prices)
            {
                if (RecipeRules.Validate(price.Recipe, ingredients, required: true, LoaiHangKho.PhaChe) is { } recipeError)
                {
                    error = motGia ? $"Công thức: {recipeError}" : $"Công thức {price.TenKichThuoc}: {recipeError}";
                    return;
                }
            }
        }

        var priceRequests = prices
            .Select(p => new GiaSizeRequest
            {
                MaKichThuoc = p.MaKichThuoc, GiaBan = p.GiaBan, DangApDung = true,
                CongThuc = motNguyenLieu
                    ? [new CongThucDongRequest { MaNguyenLieu = p.Recipe[0].MaNguyenLieu, LuongSuDung = KieuMons.DinhLuongBanSan }]
                    : RecipeRules.ToRequest(p.Recipe)
            })
            .ToList();
        string? image = string.IsNullOrWhiteSpace(productModel.HinhAnh) ? null : productModel.HinhAnh.Trim();

        await Execute(async () =>
        {
            Mon saved;

            try
            {
                saved = editing ? await UpdateProduct(priceRequests, image) : await CreateProduct(priceRequests, image);
            }
            catch (ApiException ex) when (ex.Code is "NGUYEN_LIEU_NGUNG_DUNG" or "NGUYEN_LIEU_SAI_LOAI")
            {
                // Nguyên liệu vừa bị ngừng dùng / đổi loại ở trang Kho → tải lại để đánh dấu đúng dòng cần thay
                await TryReloadIngredients();
                throw;
            }

            selected = saved.MaTenMon.ToString();
            return editing ? $"Đã cập nhật món {saved.TenMon}." : $"Đã thêm món {saved.TenMon}.";
        });
    }

    /// <summary>Sửa món: thông tin, trạng thái, giá + công thức từng size — backend lưu trong một lần.</summary>
    private Task<Mon> UpdateProduct(List<GiaSizeRequest> priceRequests, string? image)
    {
        var original = products.First(p => p.MaTenMon == productModel.MaTenMon);

        return ProductApi.UpdateAsync(productModel.MaTenMon, new MonCapNhatRequest
        {
            MaDanhMuc = productModel.MaDanhMuc,
            TenMon = productModel.TenMon.Trim(),
            // Backend giữ ảnh cũ khi gửi null → gửi chuỗi rỗng để xóa ảnh
            HinhAnh = image ?? (original.HinhAnh is null ? null : ""),
            NgungBan = productModel.TrangThai == TrangThaiMon.NgungBan,
            // Đang bán ↔ Tạm hết đổi cờ "còn hàng"; chọn Ngừng bán thì giữ nguyên cờ này (null)
            ConHang = productModel.TrangThai switch
            {
                TrangThaiMon.DangBan => true,
                TrangThaiMon.TamHet => false,
                _ => null
            },
            KichThuoc = priceRequests
        }, pageCts.Token);
    }

    /// <summary>Thêm món: luôn ở trạng thái Đang bán (backend mặc định còn hàng, chưa ngừng bán).</summary>
    private Task<Mon> CreateProduct(List<GiaSizeRequest> priceRequests, string? image) =>
        ProductApi.CreateAsync(new MonTaoRequest
        {
            MaDanhMuc = productModel.MaDanhMuc,
            TenMon = productModel.TenMon.Trim(),
            HinhAnh = image,
            KichThuoc = priceRequests
        }, pageCts.Token);

    private Task SaveCategory() => Execute(async () =>
    {
        var request = new DanhMucRequest { TenDanhMuc = nameModel.Ten.Trim(), KieuMon = nameModel.KieuMon };
        var saved = editing
            ? await CategoryApi.UpdateAsync(nameModel.Id, request, pageCts.Token)
            : await CategoryApi.CreateAsync(request, pageCts.Token);

        selected = saved.MaDanhMuc.ToString();
        return editing ? $"Đã cập nhật danh mục {saved.TenDanhMuc}." : $"Đã thêm danh mục {saved.TenDanhMuc}.";
    });

    private Task SaveTopping() => Execute(async () =>
    {
        // Topping mới luôn Đang bán. Khi sửa: Ngừng bán giữ nguyên cờ "còn hàng" đang có.
        var original = editing ? toppings.FirstOrDefault(t => t.MaTopping == toppingModel.MaTopping) : null;
        string status = editing ? toppingModel.TrangThai : TrangThaiMon.DangBan;

        var request = new ToppingRequest
        {
            TenTopping = toppingModel.TenTopping.Trim(),
            GiaThem = toppingModel.GiaThem,
            ConHang = status switch
            {
                TrangThaiMon.DangBan => true,
                TrangThaiMon.TamHet => false,
                _ => original?.ConHang ?? true
            },
            NgungBan = status == TrangThaiMon.NgungBan
        };

        var saved = editing
            ? await ToppingApi.UpdateAsync(toppingModel.MaTopping, request, pageCts.Token)
            : await ToppingApi.CreateAsync(request, pageCts.Token);

        selected = saved.MaTopping.ToString();
        return editing ? $"Đã cập nhật topping {saved.TenTopping}." : $"Đã thêm topping {saved.TenTopping}.";
    });

    // =====================================================================
    // XÓA
    // =====================================================================

    private void AskDelete()
    {
        if (!HasSelection || DeleteBlockedReason is not null) return;

        Prepare();
        dialog = "delete";
    }

    private Task Delete() => Execute(async () =>
    {
        string name = SelectedName;

        if (SelectedProduct is { } p) await ProductApi.DeleteAsync(p.MaTenMon, pageCts.Token);
        else if (SelectedTopping is { } t) await ToppingApi.DeleteAsync(t.MaTopping, pageCts.Token);
        else if (SelectedCategory is { } c) await CategoryApi.DeleteAsync(c.MaDanhMuc, pageCts.Token);

        // Danh mục: xóa hẳn. Món / topping: backend xóa mềm — chuyển sang Ngừng bán, dòng vẫn hiện trong bảng
        if (CategoryTab)
        {
            selected = null;
            return $"Đã xóa danh mục {name}.";
        }

        return $"Đã chuyển {TabNoun} {name} sang {TrangThaiMon.NgungBan}.";
    });

    // =====================================================================
    // CÔNG THỨC
    // =====================================================================

    /// <summary>Topping chọn được trong hộp định lượng (giữ ô chọn như trước — P1).</summary>
    private IEnumerable<(int Id, string Label)> RecipeTargets =>
        toppings.OrderBy(t => t.TenTopping).Select(t => (t.MaTopping, t.TenTopping));

    /// <summary>
    /// Nút Công thức. Món: chỉ XEM công thức mọi size đang bán (sửa trong form Sửa món — Q1).
    /// Topping: thêm / sửa định lượng như trước (P1).
    /// </summary>
    private async Task OpenRecipe()
    {
        Prepare();
        recipe = [];
        recipeView = [];
        dialog = "recipe";
        // Bật cờ đang tải ngay: trong lúc chờ không được hiện nhầm "chưa có công thức"
        recipeLoading = true;

        if (SelectedProduct is { } product)
        {
            await LoadRecipeView(product);
            return;
        }

        recipeOwner = SelectedTopping?.MaTopping ?? 0;

        try
        {
            await LoadIngredients();
        }
        catch (ApiException ex)
        {
            error = ex.Message;
            recipeLoading = false;
            return;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
            return;
        }

        await LoadRecipe();
    }

    /// <summary>Đọc công thức của mọi size đang bán của món (gọi song song).</summary>
    private async Task LoadRecipeView(Mon product)
    {
        // Hộp đã đóng / đã mở cho món khác trong lúc chờ → bỏ kết quả của lượt cũ
        bool Current() => dialog == "recipe" && SelectedProduct?.MaTenMon == product.MaTenMon;

        try
        {
            var loads = ActiveSizes(product)
                .Select(async s => (s, await ProductApi.GetRecipeAsync(s.MaChiTietMon, pageCts.Token)))
                .ToList();
            var view = (await Task.WhenAll(loads)).ToList();
            if (Current()) recipeView = view;
        }
        catch (ApiException ex) when (Current())
        {
            error = ex.Message;
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (Current()) recipeLoading = false;
        }
    }

    private int recipeTargetVersion;
    private ElementReference recipeTargetRef;
    private bool focusRecipeTarget;

    private async Task PickRecipe(ChangeEventArgs e)
    {
        if (FormChanged)
        {
            // Đang sửa định lượng chưa lưu: không đổi sang topping khác (mất số vừa sửa) — giữ ô chọn ở topping cũ
            error = "Định lượng đang sửa chưa lưu. Bấm Lưu định lượng, hoặc Đóng → Bỏ và đóng, rồi mới chọn topping khác.";
            recipeTargetVersion++;
            focusRecipeTarget = true;
            return;
        }

        recipeOwner = int.TryParse(e.Value?.ToString(), out int id) ? id : 0;
        error = null;
        await LoadRecipe();
    }

    /// <summary>Đọc định lượng của topping đang chọn vào bảng nhập.</summary>
    private async Task LoadRecipe()
    {
        recipe = [];
        if (recipeOwner == 0)
        {
            recipeLoading = false;
            return;
        }

        recipeLoading = true;
        // Topping đã đổi (ô chọn / mở lại hộp cho topping khác) trong lúc chờ → bỏ kết quả của lượt cũ,
        // không gán định lượng của topping A vào bảng đang sửa của topping B
        int owner = recipeOwner;
        bool Current() => dialog == "recipe" && owner == recipeOwner;

        try
        {
            var rows = RecipeRules.FromLines(await ToppingApi.GetRecipeAsync(owner, pageCts.Token));
            // Topping gắn đúng 1 nguyên liệu kho: chưa gắn thì mở sẵn một dòng để chọn
            if (rows.Count == 0) rows.Add(new());
            if (Current()) recipe = rows;
        }
        catch (ApiException ex) when (Current())
        {
            error = ex.Message;
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (Current())
            {
                recipeLoading = false;
                TakeSnapshot();   // định lượng topping đã nạp (chỉ tính khi đang ở tab Topping — FormState)
            }
        }
    }

    /// <summary>Sửa dòng định lượng topping: bỏ câu lỗi của lần lưu trước (đã sửa theo nó), vẽ lại.</summary>
    private void ToppingRecipeChanged()
    {
        if (!recipeLoading) error = null;
        StateHasChanged();
    }

    /// <summary>Lưu định lượng topping: đúng 1 nguyên liệu kho + định lượng mỗi lần thêm (chủ quán 07/12/2026 — backend cũng chặn).</summary>
    private async Task SaveRecipe()
    {
        if (saving) return;

        if (recipeOwner == 0)
        {
            error = "Chọn topping trước khi lưu định lượng.";
            return;
        }

        // Topping gắn đúng 1 nguyên liệu kho (backend cũng chặn); topping cũ có nhiều dòng phải xóa bớt
        if (recipe.Count == 0 || recipe.All(r => r.MaNguyenLieu == 0))
        {
            error = "Chọn nguyên liệu pha chế của topping.";
            return;
        }
        if (recipe.Count > 1)
        {
            error = "Topping chỉ gắn 1 nguyên liệu pha chế — xóa bớt dòng.";
            return;
        }
        if (RecipeRules.Validate(recipe, ingredients, required: true, LoaiHangKho.PhaChe) is { } recipeError)
        {
            error = recipeError;
            return;
        }

        saving = true;
        error = null;

        try
        {
            await ToppingApi.SaveRecipeAsync(recipeOwner, RecipeRules.ToRequest(recipe), pageCts.Token);

            message = "Đã lưu định lượng topping.";
            dialog = "";
            await Load(); // nhãn "Chưa có định lượng" / "Hết nguyên liệu" có thể đổi
        }
        catch (ApiException ex)
        {
            error = ex.Message;
            // Nguyên liệu vừa bị ngừng dùng ở trang Kho → tải lại để đánh dấu đúng dòng cần thay
            if (ex.Code is "NGUYEN_LIEU_NGUNG_DUNG" or "NGUYEN_LIEU_SAI_LOAI") await TryReloadIngredients();
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            saving = false;
        }
    }

    public void Dispose()
    {
        pageCts.Cancel();
        pageCts.Dispose();
    }
}
