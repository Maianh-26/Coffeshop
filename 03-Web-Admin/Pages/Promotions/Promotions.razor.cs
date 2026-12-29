using System.Text.RegularExpressions;
using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Promotions;

/// <summary>Trang Khuyến mãi: mã, phần trăm giảm, khoảng ngày và các món áp dụng — API khuyen-mai, mon.</summary>
public partial class Promotions : CrudPage
{
    [Inject] private PromotionService PromotionApi { get; set; } = default!;
    [Inject] private MenuService MenuApi { get; set; } = default!;

    private readonly FilteredView<KhuyenMai> promotionView = new();
    private DataTable<KhuyenMai> table = default!;
    private List<KhuyenMai> promotions = [];
    private DateTime now = GioViet.Now;   // mốc tính trạng thái, đặt lại mỗi lần tải
    private string statusFilter = "";

    private KhuyenMaiForm model = new();
    private KhuyenMai? deleting;

    // Ô "Món áp dụng" của form
    private List<Mon> products = [];
    private List<int> stoppedProducts = [];   // món ngừng bán đang gắn khuyến mãi: không hiện để chọn nhưng vẫn giữ khi lưu
    private string? productsError;

    // Máy chủ từ chối ngày (trùng khuyến mãi khác, đã qua): báo dưới ô ngày và đưa focus về đó
    private string? dateError;
    private bool focusDateError;
    private DateInput? endDateInput;

    protected override string Noun => "khuyến mãi";
    protected override int ActiveFilterCount => statusFilter == "" ? 0 : 1;
    protected override object? FormState => dialog == "form" ? model : null;

    // ---------------------------------------------------------------- Danh sách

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

    /// <summary>Khuyến mãi đang chọn, chỉ tính các dòng khớp bộ lọc.</summary>
    private KhuyenMai? Selected => FilteredPromotions.Find(p => p.MaKhuyenMai == selected);

    protected override Task Load() => LoadSafely(async ct =>
    {
        promotions = await PromotionApi.GetAllAsync(ct);
        now = GioViet.Now;
    });

    private Task Filter() => table.FirstPageAsync();

    protected override Task ResetFilters()
    {
        search = statusFilter = "";
        sorted = false;
        return table.ResetAsync();
    }

    /// <summary>Tách mã sau mỗi dấu _ hoặc - để mã dài xuống dòng ở đó, không cắt giữa chữ.</summary>
    private static IEnumerable<string> CodeParts(string code) =>
        Regex.Split(code, "(?<=[_-])").Where(part => part != "");

    // ---------------------------------------------------------------- Thêm / sửa

    private Task Add()
    {
        editing = false;
        model = new KhuyenMaiForm { NgayBatDau = GioViet.Today, NgayKetThuc = GioViet.Today.AddDays(7) };
        return OpenForm([]);
    }

    private async Task Edit()
    {
        if (Selected is not { } promotion) return;

        editing = true;
        model = new KhuyenMaiForm
        {
            MaKhuyenMai = promotion.MaKhuyenMai,
            Code = promotion.Code,
            PhanTramGiam = Gon(promotion.PhanTramGiam),
            NgayBatDau = promotion.NgayBatDau.Date,
            NgayKetThuc = promotion.NgayKetThuc.Date
        };
        await OpenForm(promotion.MaTenMons);
    }

    /// <summary>Mở form rồi tải danh sách món, đánh dấu sẵn các món <paramref name="chosen"/>.</summary>
    private async Task OpenForm(List<int> chosen)
    {
        products = [];
        stoppedProducts = [];
        productsError = dateError = null;
        OpenDialog("form");

        productsError = await LoadDialog(async ct =>
        {
            var all = await MenuApi.GetProductsAsync(ct);

            products = all.Where(m => !m.NgungBan).OrderBy(m => m.TenDanhMuc).ThenBy(m => m.TenMon).ToList();
            stoppedProducts = all.Where(m => m.NgungBan && chosen.Contains(m.MaTenMon)).Select(m => m.MaTenMon).ToList();
            FillForm(() => model.MaTenMons = products.Select(m => m.MaTenMon).Where(chosen.Contains).ToHashSet());
        });
    }

    /// <summary>Giá gốc các size đang bán: "29.000 – 42.000 đ".</summary>
    private static string PriceRange(Mon mon)
    {
        var prices = mon.SizeDangBan.Select(s => s.GiaBan).Order().ToList();

        return prices.Count == 0 ? ""
            : prices[0] == prices[^1] ? Money(prices[0])
            : $"{prices[0].ToString("N0", Vi)} – {Money(prices[^1])}";
    }

    private void ToggleProduct(int id, bool chosen)
    {
        if (chosen) model.MaTenMons.Add(id);
        else model.MaTenMons.Remove(id);
    }

    private async Task Save()
    {
        if (dialogLoading) return;

        dateError = null;

        // Bỏ múi giờ để máy chủ nhận đúng ngày đã chọn
        static DateTime Plain(DateTime date) => DateTime.SpecifyKind(date, DateTimeKind.Unspecified);

        var request = new KhuyenMaiRequest
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            PhanTramGiam = model.PhanTramGiam,
            NgayBatDau = Plain(model.NgayBatDau!.Value.Date),
            NgayKetThuc = Plain(GioViet.HetNgayTronGiay(model.NgayKetThuc!.Value)),
            // Không tải được danh sách món → gửi null để máy chủ giữ nguyên các món đang áp dụng
            MaTenMons = productsError is null ? [.. model.MaTenMons, .. stoppedProducts] : null
        };

        await Execute(async () =>
        {
            var saved = editing
                ? await PromotionApi.UpdateAsync(model.MaKhuyenMai, request, pageCts.Token)
                : await PromotionApi.CreateAsync(request, pageCts.Token);

            selected = saved.MaKhuyenMai;
            return $"Đã {(editing ? "cập nhật" : "thêm")} khuyến mãi {saved.Code}.";
        });
    }

    protected override Task OnWriteError(ApiException ex)
    {
        if (ex.Code is not (ApiErrorCodes.PromotionDateOverlap or ApiErrorCodes.PromotionDatePassed)) return base.OnWriteError(ex);

        dateError = ex.Message;
        focusDateError = true;
        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!focusDateError || endDateInput is null) return;

        focusDateError = false;
        await endDateInput.FocusAsync();
    }

    protected override void ClearError() => error = dateError = null;

    // ---------------------------------------------------------------- Xóa

    private void AskDelete()
    {
        if (Selected is null) return;

        deleting = Selected;
        OpenDialog("delete");
    }

    private Task Delete() => Execute(async () =>
    {
        await PromotionApi.DeleteAsync(deleting!.MaKhuyenMai, pageCts.Token);
        selected = null;
        return $"Đã xóa khuyến mãi {deleting.Code}.";
    });
}
