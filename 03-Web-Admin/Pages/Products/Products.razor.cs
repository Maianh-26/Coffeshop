using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Products;

/// <summary>
/// Trang Món, ba tab: Món (giá và công thức theo size), Danh mục, Topping (định lượng).
/// Quản lý thêm / sửa / xóa, nhân viên chỉ xem. API mon, danh-muc, topping, kich-thuoc, chi-tiet-mon.
/// </summary>
public partial class Products : CrudPage
{
    [Inject] private MenuService MenuApi { get; set; } = default!;
    [Inject] private InventoryService InventoryApi { get; set; } = default!;
    [Inject] private ILogger<Products> Logger { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = default!;

    private enum Tab { Products, Categories, Toppings }

    private Tab tab;
    private bool canManage;   // Quản lý; nhân viên chỉ xem

    private List<Mon> products = [];
    private List<DanhMuc> categories = [];
    private List<Topping> toppings = [];
    private List<KichThuoc> sizes = [];
    private List<NguyenLieu> ingredients = [];   // để chọn trong công thức, tải khi mở form

    private readonly FilteredView<Mon> productView = new();
    private readonly FilteredView<DanhMuc> categoryView = new();
    private readonly FilteredView<Topping> toppingView = new();
    private DataTable<Mon> productTable = default!;
    private DataTable<DanhMuc> categoryTable = default!;
    private DataTable<Topping> toppingTable = default!;
    private string categoryFilter = "";
    private string statusFilter = "";

    // Hộp thoại: "form" | "delete" | "recipe", nội dung tùy tab đang xem
    private ProductForm productModel = new();
    private DanhMucForm categoryModel = new();
    private ToppingForm toppingModel = new();
    private string? savedKind;       // kiểu món đang lưu của món đang sửa, null khi thêm món
    private string? formLoadError;   // không tải được công thức vào form: khóa nút Lưu để không lưu đè công thức trống
    private (int Id, string Name) dialogItem;   // mục của hộp Xóa / Công thức
    private List<(string? Title, List<CongThucDong> Lines)> recipes = [];

    protected override string Noun => tab switch
    {
        Tab.Categories => "danh mục",
        Tab.Toppings => "topping",
        _ => "món"
    };

    /// <summary>Công thức của món, định lượng của topping: chữ trên nút và tiêu đề hộp.</summary>
    private string RecipeName => tab == Tab.Toppings ? "Định lượng" : "Công thức";

    protected override string DialogTitle =>
        dialog == "recipe" ? $"{RecipeName} {Noun} {dialogItem.Name}"
        : dialog == "form" && tab == Tab.Products && !editing ? "Thêm món mới"
        : base.DialogTitle;

    protected override object? FormState => dialog != "form" ? null : tab switch
    {
        Tab.Categories => categoryModel,
        Tab.Toppings => toppingModel,
        _ => productModel
    };

    protected override bool CanWrite => canManage;

    // ---------------------------------------------------------------- Tải dữ liệu

    protected override async Task OnInitializedAsync()
    {
        canManage = (await AuthState).User.IsInRole(Roles.Admin);
        await Load();
    }

    protected override Task Load() => LoadSafely(async ct =>
    {
        var productTask = MenuApi.GetProductsAsync(ct);
        var categoryTask = MenuApi.GetCategoriesAsync(ct);
        var toppingTask = MenuApi.GetToppingsAsync(includeStopped: true, ct);
        var sizeTask = MenuApi.GetSizesAsync(ct);

        products = await productTask;
        categories = await categoryTask;
        toppings = await toppingTask;
        sizes = await sizeTask;
    });

    private async Task LoadIngredients(CancellationToken ct) =>
        ingredients = (await InventoryApi.GetIngredientsAsync(ct)).OrderBy(i => i.TenNguyenLieu).ToList();

    private void SwitchTab(Tab next)
    {
        if (tab == next) return;

        tab = next;
        message = null;
        ClearFilters();
    }

    // ---------------------------------------------------------------- Bộ lọc

    protected override int ActiveFilterCount => (categoryFilter != "" ? 1 : 0) + (statusFilter != "" ? 1 : 0);

    /// <summary>Khớp ô tìm: tên (không phân biệt dấu) hoặc mã.</summary>
    private static bool Matches(int id, string name, string term) =>
        SearchText.Contains(id, term) || SearchText.Contains(name, term);

    private List<Mon> FilteredProducts
    {
        get
        {
            string term = SearchText.Fold(search);

            return productView.Get((products, term, categoryFilter, statusFilter), () => products.Where(p =>
                Matches(p.MaTenMon, p.TenMon, term)
                && (categoryFilter == "" || p.MaDanhMuc.ToString() == categoryFilter)
                && (statusFilter == "" || TrangThaiMon.Of(p) == statusFilter)));
        }
    }

    private List<DanhMuc> FilteredCategories
    {
        get
        {
            string term = SearchText.Fold(search);

            return categoryView.Get((categories, term), () => categories.Where(c => Matches(c.MaDanhMuc, c.TenDanhMuc, term)));
        }
    }

    private List<Topping> FilteredToppings
    {
        get
        {
            string term = SearchText.Fold(search);

            return toppingView.Get((toppings, term, statusFilter), () => toppings.Where(t =>
                Matches(t.MaTopping, t.TenTopping, term)
                && (statusFilter == "" || TrangThaiMon.Of(t) == statusFilter)));
        }
    }

    // Dòng đang chọn của tab đang xem, chỉ tính các dòng khớp bộ lọc
    private Mon? SelectedProduct => tab == Tab.Products ? FilteredProducts.Find(p => p.MaTenMon == selected) : null;
    private DanhMuc? SelectedCategory => tab == Tab.Categories ? FilteredCategories.Find(c => c.MaDanhMuc == selected) : null;
    private Topping? SelectedTopping => tab == Tab.Toppings ? FilteredToppings.Find(t => t.MaTopping == selected) : null;

    private (int Id, string Name)? SelectedItem =>
        SelectedProduct is { } p ? (p.MaTenMon, p.TenMon)
        : SelectedCategory is { } c ? (c.MaDanhMuc, c.TenDanhMuc)
        : SelectedTopping is { } t ? (t.MaTopping, t.TenTopping)
        : null;

    private Task Filter()
    {
        selected = null;

        return tab switch
        {
            Tab.Categories => categoryTable.FirstPageAsync(),
            Tab.Toppings => toppingTable.FirstPageAsync(),
            _ => productTable.FirstPageAsync()
        };
    }

    private void ClearFilters()
    {
        search = categoryFilter = statusFilter = "";
        sorted = false;
        selected = null;
    }

    protected override Task ResetFilters()
    {
        ClearFilters();

        return tab switch
        {
            Tab.Categories => categoryTable.ResetAsync(),
            Tab.Toppings => toppingTable.ResetAsync(),
            _ => productTable.ResetAsync()
        };
    }

    // ---------------------------------------------------------------- Thêm / sửa

    private Task Add()
    {
        editing = false;

        return tab switch
        {
            Tab.Categories => OpenCategoryForm(null),
            Tab.Toppings => OpenToppingForm(null),
            _ => OpenProductForm(null)
        };
    }

    private Task Edit()
    {
        editing = true;

        return SelectedProduct is { } product ? OpenProductForm(product)
            : SelectedCategory is { } category ? OpenCategoryForm(category)
            : SelectedTopping is { } topping ? OpenToppingForm(topping)
            : Task.CompletedTask;
    }

    /// <summary>Tải nguyên liệu và công thức đang lưu vào form vừa mở.</summary>
    private async Task LoadForm(Func<CancellationToken, Task> loadRecipe)
    {
        formLoadError = null;

        if (await LoadDialog(ct => Task.WhenAll(LoadIngredients(ct), loadRecipe(ct))) is { } problem)
            formLoadError = $"{problem} Đóng và mở lại form để thử lại.";
    }

    /// <summary>Nguyên liệu vừa bị ngừng dùng / đổi loại ở trang Kho → tải lại để đánh dấu đúng dòng cần thay.</summary>
    protected override async Task OnWriteError(ApiException ex)
    {
        error = ex.Message;

        if (ex.Code is ApiErrorCodes.IngredientStopped or ApiErrorCodes.IngredientWrongType)
            await TryLoad(LoadIngredients);
    }

    // ---- Danh mục ----

    private Task OpenCategoryForm(DanhMuc? category)
    {
        categoryModel = category is null
            ? new DanhMucForm()
            : new DanhMucForm { Id = category.MaDanhMuc, Ten = category.TenDanhMuc, KieuMon = category.KieuMon };

        OpenDialog("form");
        return Task.CompletedTask;
    }

    private Task SaveCategory() => Execute(async () =>
    {
        var request = new DanhMucRequest { TenDanhMuc = categoryModel.Ten.Trim(), KieuMon = categoryModel.KieuMon };
        var saved = editing
            ? await MenuApi.UpdateCategoryAsync(categoryModel.Id, request, pageCts.Token)
            : await MenuApi.CreateCategoryAsync(request, pageCts.Token);

        selected = saved.MaDanhMuc;
        return SavedMessage(saved.TenDanhMuc);
    });

    private string SavedMessage(string name) => $"Đã {(editing ? "cập nhật" : "thêm")} {Noun} {name}.";

    // ---- Topping ----

    private Task OpenToppingForm(Topping? topping)
    {
        toppingModel = topping is null
            ? new ToppingForm()
            : new ToppingForm
            {
                MaTopping = topping.MaTopping,
                TenTopping = topping.TenTopping,
                GiaThem = topping.GiaThem,
                TrangThai = TrangThaiMon.Of(topping.NgungBan, topping.ConHang)
            };

        OpenDialog("form");

        return LoadForm(async ct =>
        {
            var lines = topping is null ? [] : await MenuApi.GetToppingRecipeAsync(topping.MaTopping, ct);
            FillForm(() => toppingModel.Recipe = RecipeRows(lines));
        });
    }

    /// <summary>Công thức đang lưu, chưa có dòng nào thì mở sẵn một dòng trống để nhập.</summary>
    private static List<RecipeRow> RecipeRows(List<CongThucDong> lines) =>
        lines.Count == 0 ? [new()] : RecipeRules.FromLines(lines);

    private async Task SaveTopping()
    {
        // Topping gắn đúng một nguyên liệu pha chế
        error = toppingModel.Recipe switch
        {
            { Count: > 1 } => "Topping chỉ gắn 1 nguyên liệu pha chế — xóa bớt dòng.",
            [] or [{ MaNguyenLieu: 0 }] => "Chọn nguyên liệu pha chế của topping.",
            var recipe => RecipeRules.Validate(recipe, ingredients)
        };
        if (error is not null) return;

        await Execute(async () =>
        {
            var current = toppings.Find(t => t.MaTopping == toppingModel.MaTopping);
            var request = new ToppingRequest
            {
                TenTopping = toppingModel.TenTopping.Trim(),
                GiaThem = toppingModel.GiaThem,
                ConHang = TrangThaiMon.ConHang(toppingModel.TrangThai) ?? current?.ConHang ?? true,
                NgungBan = toppingModel.TrangThai == TrangThaiMon.NgungBan,
                CongThuc = RecipeRules.ToRequest(toppingModel.Recipe)
            };
            var saved = editing
                ? await MenuApi.UpdateToppingAsync(toppingModel.MaTopping, request, pageCts.Token)
                : await MenuApi.CreateToppingAsync(request, pageCts.Token);

            selected = saved.MaTopping;
            return SavedMessage(saved.TenTopping);
        });
    }

    // ---- Món ----

    /// <summary>Kiểu món của danh mục đang chọn trong form, null khi chưa chọn.</summary>
    private string? ProductKind => categories.Find(c => c.MaDanhMuc == productModel.MaDanhMuc)?.KieuMon;

    /// <summary>Món một giá: giá và công thức nằm ở dòng size M.</summary>
    private SizePrice? SinglePrice => productModel.Prices.Find(p => p.BatBuoc);

    /// <summary>Món một giá mà chưa tải được danh sách size: không có ô để nhập giá.</summary>
    private bool PriceMissing => ProductKind is { } kind && KieuMons.MotGia(kind) && SinglePrice is null;

    /// <summary>Danh mục chọn được: sửa món thì không đổi giữa bánh bán sẵn và đồ uống pha chế.</summary>
    private IEnumerable<DanhMuc> CategoryChoices => categories.Where(c =>
        savedKind is null || KieuMons.CoCongThuc(c.KieuMon) == KieuMons.CoCongThuc(savedKind));

    private Task OpenProductForm(Mon? product)
    {
        savedKind = product?.KieuMon;
        productModel = product is null
            ? new ProductForm()
            : new ProductForm
            {
                MaTenMon = product.MaTenMon,
                TenMon = product.TenMon,
                MaDanhMuc = product.MaDanhMuc,
                HinhAnh = product.HinhAnh,
                HinhAnhCu = product.HinhAnh,
                TrangThai = TrangThaiMon.Of(product.NgungBan, product.ConHang)
            };

        GiaTheoSize? PriceOf(string size) => product?.KichThuoc.Find(k => k.MaKichThuoc == size);

        productModel.Prices = sizes.Select(s => new SizePrice
        {
            MaKichThuoc = s.MaKichThuoc,
            TenKichThuoc = s.TenKichThuoc,
            Ban = s.MaKichThuoc == KichThuoc.MacDinh || PriceOf(s.MaKichThuoc) is { DangApDung: true },
            GiaBan = PriceOf(s.MaKichThuoc)?.GiaBan
        }).ToList();

        uploading = imageBroken = false;
        imageError = imageStatus = null;
        OpenDialog("form");

        // Tải cả công thức của size đang tắt, để bật lại thì công thức cũ hiện sẵn
        return LoadForm(ct => Task.WhenAll(productModel.Prices.Select(p => LoadPriceRecipe(p, PriceOf(p.MaKichThuoc), ct))));
    }

    /// <summary>Điền công thức của một size vào form, <paramref name="saved"/> = null khi món chưa có size này.</summary>
    private async Task LoadPriceRecipe(SizePrice price, GiaTheoSize? saved, CancellationToken ct)
    {
        var lines = saved is null ? [] : await MenuApi.GetProductRecipeAsync(saved.MaChiTietMon, ct);
        FillForm(() => price.Recipe = price.Ban || lines.Count > 0 ? RecipeRows(lines) : []);
    }

    /// <summary>Tick bán một size chưa có công thức: mở sẵn một dòng trống.</summary>
    private static void SizeToggled(SizePrice price)
    {
        if (price.Ban && price.Recipe.Count == 0) price.Recipe.Add(new());
    }

    /// <summary>Câu lỗi đầu tiên của giá, ảnh và công thức; null = lưu được.</summary>
    private string? ProductProblem(List<SizePrice> prices)
    {
        if (ProductKind is null) return "Chọn danh mục của món.";

        bool onePrice = KieuMons.MotGia(ProductKind);

        if (!prices.Exists(p => p.BatBuoc))
        {
            return onePrice
                ? "Chưa tải được bảng giá — đóng và mở lại form."
                : "Món phải có giá size M (size cố định của quán); size L thêm nếu món có.";
        }

        if (prices.Find(p => p.GiaBan is null or < 0) is { } noPrice)
            return onePrice ? "Nhập giá bán (không âm)." : $"Nhập giá bán (không âm) cho {noPrice.TenKichThuoc}.";

        foreach (var price in prices)
        {
            if (GiaTien.Loi(onePrice ? "Giá bán" : $"Giá bán {price.TenKichThuoc}", price.GiaBan) is { } problem) return problem;
        }

        var sizeM = prices.Find(p => p.BatBuoc)!;
        if (prices.Find(p => p.GiaBan < sizeM.GiaBan) is { } cheaper)
            return $"Giá bán {cheaper.TenKichThuoc} không được thấp hơn {sizeM.TenKichThuoc}.";

        if (imageBroken) return BrokenImageError;

        if (!KieuMons.CoCongThuc(ProductKind)) return null;

        foreach (var price in prices)
        {
            if (RecipeRules.Validate(price.Recipe, ingredients) is { } problem)
                return onePrice ? $"Công thức: {problem}" : $"Công thức {price.TenKichThuoc}: {problem}";
        }

        return null;
    }

    private async Task SaveProduct()
    {
        // Món một giá chỉ gửi dòng size M, món theo size gửi các size đang tick
        var prices = productModel.Prices.Where(p => KieuMons.MotGia(ProductKind) ? p.BatBuoc : p.Ban).ToList();

        error = ProductProblem(prices);
        if (error is not null) return;

        string name = productModel.TenMon.Trim();
        string? image = NullIfBlank(productModel.HinhAnh);
        var priceRequests = prices.Select(p => new GiaSizeRequest
        {
            MaKichThuoc = p.MaKichThuoc,
            GiaBan = p.GiaBan,
            CongThuc = KieuMons.CoCongThuc(ProductKind) ? RecipeRules.ToRequest(p.Recipe) : []
        }).ToList();

        await Execute(async () =>
        {
            var saved = editing
                ? await MenuApi.UpdateProductAsync(productModel.MaTenMon, new MonCapNhatRequest
                {
                    MaDanhMuc = productModel.MaDanhMuc,
                    TenMon = name,
                    // null = giữ ảnh cũ, chuỗi rỗng = bỏ ảnh
                    HinhAnh = image == NullIfBlank(productModel.HinhAnhCu) ? null : image ?? "",
                    NgungBan = productModel.TrangThai == TrangThaiMon.NgungBan,
                    ConHang = TrangThaiMon.ConHang(productModel.TrangThai),
                    KichThuoc = priceRequests
                }, pageCts.Token)
                : await MenuApi.CreateProductAsync(new MonTaoRequest
                {
                    MaDanhMuc = productModel.MaDanhMuc,
                    TenMon = name,
                    HinhAnh = image,
                    KichThuoc = priceRequests
                }, pageCts.Token);

            selected = saved.MaTenMon;
            return SavedMessage(saved.TenMon);
        });
    }

    private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // ---------------------------------------------------------------- Ảnh món

    private const string BrokenImageError = "Ảnh không mở được — chọn file khác hoặc bấm Xóa ảnh rồi lưu lại.";

    private InputFile? imageInput;
    private int imageInputKey;      // đổi khóa để vẽ ô chọn file mới, trống
    private bool focusImageInput;
    private bool uploading;
    private string? imageError;
    private string? imageStatus;
    private bool imageBroken;       // trình duyệt không mở được ảnh xem trước

    /// <summary>Tải file vừa chọn lên máy chủ API. Ảnh chỉ gắn vào món khi bấm Lưu; đóng hộp thì ngừng tải.</summary>
    private async Task UploadImage(InputFileChangeEventArgs e)
    {
        if (uploading) return;

        var file = e.File;
        var ct = DialogToken;
        imageStatus = null;
        imageError = AnhMon.KiemTra(file.Size, file.ContentType);

        if (imageError is null)
        {
            uploading = true;

            try
            {
                await using var stream = file.OpenReadStream(AnhMon.KichThuocToiDa, ct);
                SetImage(await MenuApi.UploadImageAsync(stream, file.Name, file.ContentType, ct));
                imageStatus = $"Đã tải ảnh {file.Name}.";
            }
            catch (Exception) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (ApiException ex)
            {
                imageError = ex.Message;
            }
            catch (Exception ex) when (ex is IOException or JSException)
            {
                Logger.LogWarning(ex, "Không đọc được file ảnh {Name}.", file.Name);
                imageError = "Không đọc được file ảnh này. Chọn lại file khác.";
            }

            uploading = false;
        }

        ResetImageInput();
    }

    private void ClearImage()
    {
        SetImage(null);
        imageStatus = imageError = null;
        ResetImageInput();
    }

    private void SetImage(string? path)
    {
        productModel.HinhAnh = path;
        imageBroken = false;
        if (error == BrokenImageError) error = null;
    }

    /// <summary>Vẽ ô chọn file mới (chọn lại đúng file cũ vẫn nhận) và đưa con trỏ về ô đó.</summary>
    private void ResetImageInput()
    {
        imageInputKey++;
        focusImageInput = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!focusImageInput) return;

        focusImageInput = false;
        if (imageInput?.Element is { } input) await input.FocusSafelyAsync();
    }

    // ---------------------------------------------------------------- Xóa

    private string? DeleteBlockedReason =>
        SelectedCategory is { } category && products.Count(p => p.MaDanhMuc == category.MaDanhMuc) is > 0 and var count
            ? $"Danh mục còn {count} món"
            : null;

    private void AskDelete()
    {
        if (SelectedItem is not { } item) return;

        dialogItem = item;
        OpenDialog("delete");
    }

    private Task Delete() => Execute(async () =>
    {
        var (id, name) = dialogItem;

        await (tab switch
        {
            Tab.Categories => MenuApi.DeleteCategoryAsync(id, pageCts.Token),
            Tab.Toppings => MenuApi.DeleteToppingAsync(id, pageCts.Token),
            _ => MenuApi.DeleteProductAsync(id, pageCts.Token)
        });

        selected = null;
        return $"Đã xóa {Noun} {name}.";
    });

    // ---------------------------------------------------------------- Xem công thức / định lượng

    private bool CanViewRecipe => SelectedTopping is not null || (SelectedProduct is { } p && KieuMons.CoCongThuc(p.KieuMon));

    private async Task OpenRecipe()
    {
        if (SelectedItem is not { } item) return;

        var product = SelectedProduct;
        dialogItem = item;
        recipes = [];
        OpenDialog("recipe");

        error = await LoadDialog(async ct =>
        {
            if (product is null) recipes = [(null, await MenuApi.GetToppingRecipeAsync(item.Id, ct))];
            else recipes = [.. await Task.WhenAll(product.SizeDangBan.Select(size => SizeRecipe(product, size, ct)))];
        });
    }

    private async Task<(string? Title, List<CongThucDong> Lines)> SizeRecipe(Mon product, GiaTheoSize size, CancellationToken ct) =>
        ($"{(KieuMons.MotGia(product.KieuMon) ? "Giá bán" : size.TenKichThuoc)}: {Money(size.GiaBan)}",
         await MenuApi.GetProductRecipeAsync(size.MaChiTietMon, ct));
}
