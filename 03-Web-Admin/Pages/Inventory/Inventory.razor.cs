using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace CoffeeShop.Admin.Pages.Inventory;

/// <summary>
/// Kho nguyên liệu: danh sách nguyên liệu (thêm / sửa / ngừng sử dụng, lọc, sắp xếp), phiếu nhập kho / xuất hủy
/// và tab lịch sử kho (lọc theo nguyên liệu, loại giao dịch, mốc thời gian).
/// Quản lý theo lô (quy trình 08/12/2026, docs/quy-trinh-nghiep-vu-chuan.md mục 5): nhập kho = một lô có "Hết hạn ngày";
/// xuất hủy chọn lô + lý do; form Sửa hiện các lô còn hàng và sửa được hạn từng lô.
/// API: api/v1/nguyen-lieu, nguyen-lieu/{id}/lo | lo/{maLo} | nhap-kho | xuat-huy, lich-su-kho.
/// </summary>
public partial class Inventory : IDisposable
{
    [Inject] private InventoryService InventoryApi { get; set; } = default!;

    private static readonly System.Globalization.CultureInfo Vi = new("vi-VN");

    private static readonly string[] HistoryTypes =
        [LoaiGiaoDichKho.NhapHang, LoaiGiaoDichKho.XuatHuy, LoaiGiaoDichKho.TieuHaoTheoDon, LoaiGiaoDichKho.HoanKhoHuyDon];

    private readonly CancellationTokenSource pageCts = new();

    private List<NguyenLieu> ingredients = [];
    private List<LichSuKho> history = [];
    private int historyTotal;

    // Đổi bộ lọc nhanh → nhiều lần tải chồng nhau; lượt mới hủy lượt cũ, chỉ nhận kết quả của lượt mới nhất
    private CancellationTokenSource? loadCts;
    private int loadVersion;

    private bool transactionTab;
    private bool filtersOpen;   // màn hình hẹp: khung bộ lọc đang mở

    // Bộ lọc tab Nguyên liệu (lọc tại chỗ — danh sách nguyên liệu ít)
    private string search = "";
    private string usageFilter = LocSuDung.TatCa;   // mặc định hiện cả nguyên liệu ngừng sử dụng
    private bool sorted;   // bảng nguyên liệu đang sắp xếp theo một cột (nút Làm mới đổi chữ gợi ý)
    private readonly FilteredView<NguyenLieu> ingredientView = new();
    private string stockFilter = "";
    private string kindFilter = "";   // LoaiHangKho; "" = tất cả loại hàng
    private string expiryFilter = ""; // TinhTrangHan; "" = tất cả hạn sử dụng

    // Bộ lọc tab Lịch sử kho (lọc ở máy chủ, có phân trang)
    private int historyIngredient;
    private string historyType = "";
    private string datePreset = DatePresets.Default;      // lựa chọn đang hiện trong ô chọn (mặc định Hôm nay)
    private string appliedPreset = DatePresets.Default;   // lựa chọn ĐANG ÁP DỤNG (Custom chỉ có hiệu lực sau khi bấm Áp dụng)
    private DateTime? fromDate;     // mốc đang lọc (tính lại mỗi lần tải với mốc nhanh)
    private DateTime? toDate;       // chỉ có với khoảng ngày tự chọn
    private DateTime? customFrom;
    private DateTime? customTo;
    private string? dateError;

    private int? selected;
    private int page = 1;             // trang lịch sử kho đang xem (phân trang ở máy chủ)
    private const int PageSize = 10;

    // Bảng (DataTable / RadzenDataGrid): nguyên liệu tự phân trang 10 dòng; lịch sử kho báo trang cần lấy qua OnHistoryPage
    private DataTable<NguyenLieu>? ingredientTable;
    private DataTable<LichSuKho>? historyTable;

    /// <summary>Màn hình điện thoại (MainLayout): ẩn cột phụ của bảng.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Độ rộng cột trên màn hình rộng; điện thoại để bảng tự chia (không tràn ngang).</summary>
    private string? W(string width) => Narrow ? null : width;

    private string dialog = "";
    private bool editingIngredient;
    private bool loading;
    private bool refreshing;
    private bool saving;
    private string? error;

    // Form không hợp lệ ở trình duyệt → bỏ lỗi máy chủ của lần lưu trước, chỉ còn lỗi dưới từng ô (CN-06)
    private void ClearError() => error = null;

    /// <summary>Hộp Xóa bị backend chặn (409: nguyên liệu còn trong công thức) — bấm lại chỉ ra cùng lỗi nên khóa nút.</summary>
    private bool deleteBlocked;
    private string? loadError;
    private string? message;

    private NguyenLieuForm ingredientModel = new();
    private GiaoDichKhoForm transactionModel = new();

    // Lô còn hàng của một nguyên liệu: bảng lô trong form Sửa và ô chọn lô của phiếu xuất hủy
    private List<LoNguyenLieu> lots = [];
    private int lotsOf;            // nguyên liệu của danh sách lô đang có (0 = chưa tải)
    private bool lotsLoading;
    private string? lotsError;
    private bool lotChecked;       // đã bấm Lưu: hiện lỗi ô hạn của từng lô

    private static string Number(decimal value) => value.ToString("#,##0.##", Vi);

    private string UnitOf(int maNguyenLieu) =>
        ingredients.FirstOrDefault(i => i.MaNguyenLieu == maNguyenLieu)?.DonViTinh ?? "";

    // Chỉ tính dòng khớp bộ lọc: nguyên liệu bị ẩn (vừa ngừng sử dụng, bị lọc) không còn được "chọn" ngầm
    // cho nút Sửa / Nhập / xuất hủy. Chuyển trang trong bảng thì bảng tự bỏ chọn.
    private NguyenLieu? Selected => transactionTab ? null : FilteredIngredients.Find(i => i.MaNguyenLieu == selected);

    /// <summary>Các dòng của ô cảnh báo đầu trang (chỉ nguyên liệu đang sử dụng): nhãn + các mục.</summary>
    private List<(string Label, List<string> Items)> Warnings
    {
        get
        {
            var active = ingredients.Where(i => i.DangSuDung).ToList();
            var rows = new List<(string, List<string>)>
            {
                (TinhTrangKho.Label(TinhTrangKho.HetHang),
                    active.Where(i => i.TinhTrang == TinhTrangKho.HetHang).Select(i => i.TenNguyenLieu).ToList()),
                (TinhTrangKho.Label(TinhTrangKho.SapHet),
                    active.Where(i => i.TinhTrang == TinhTrangKho.SapHet).Select(i => $"{i.TenNguyenLieu} còn {Number(i.DungDuoc)} {i.DonViTinh}").ToList()),
                (TinhTrangHan.LabelNguyenLieu(TinhTrangHan.HetHan)!,
                    active.Where(i => i.TinhTrangHan == TinhTrangHan.HetHan).Select(i => $"{i.TenNguyenLieu} ({Number(i.SoLuongHetHan)} {i.DonViTinh})").ToList()),
                (TinhTrangHan.LabelNguyenLieu(TinhTrangHan.SapHetHan)!,
                    active.Where(i => i.TinhTrangHan == TinhTrangHan.SapHetHan).Select(i => $"{i.TenNguyenLieu} hạn {TinhTrangHan.Ngay(i.HanSuDungGanNhat)}").ToList()),
            };
            return rows.Where(r => r.Item2.Count > 0).ToList();
        }
    }

    private string DialogTitle => dialog switch
    {
        "ingredient" => editingIngredient ? "Sửa nguyên liệu" : "Thêm nguyên liệu",
        "transaction" => "Phiếu nhập hàng / xuất hủy",
        "delete" => "Xóa nguyên liệu",
        _ => ""
    };

    // ---------------------------------------------------------------- Bộ lọc

    private int ActiveFilterCount => transactionTab
        ? (appliedPreset != DatePresets.Default ? 1 : 0) + (historyIngredient > 0 ? 1 : 0) + (historyType != "" ? 1 : 0)
        : (usageFilter != LocSuDung.TatCa ? 1 : 0) + (stockFilter != "" ? 1 : 0) + (kindFilter != "" ? 1 : 0) + (expiryFilter != "" ? 1 : 0);

    // Đang lọc / tìm khác mặc định → nút Làm mới đổi chữ gợi ý (bấm sẽ đưa về mặc định)
    private bool FiltersActive => ActiveFilterCount > 0 || (!transactionTab && (search.Trim() != "" || sorted));

    private string RefreshTitle => transactionTab
        ? (FiltersActive ? "Làm mới và bỏ lọc, xem lịch sử kho hôm nay" : "Làm mới lịch sử kho")
        : (FiltersActive ? "Làm mới và bỏ lọc, xem toàn bộ nguyên liệu" : "Làm mới danh sách nguyên liệu");

    private List<NguyenLieu> FilteredIngredients
    {
        get
        {
            // Tìm không phân biệt dấu (giống trang Món): "duong" ra "Đường", "sua" ra "Sữa đặc"
            string term = SearchText.Fold(search);

            return ingredientView.Get((ingredients, term, usageFilter, stockFilter, kindFilter, expiryFilter), () => ingredients.Where(i =>
                (kindFilter == "" || i.LoaiHang == kindFilter)
                && (expiryFilter == "" || i.TinhTrangHan == expiryFilter)
                && (term == ""
                 || i.MaNguyenLieu.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal)
                 || SearchText.Contains(i.TenNguyenLieu, term))
                && usageFilter switch
                {
                    LocSuDung.NgungSuDung => !i.DangSuDung,
                    LocSuDung.DangSuDung => i.DangSuDung,
                    _ => true
                }
                // Lọc tình trạng tồn chỉ áp dụng cho nguyên liệu đang sử dụng
                && (usageFilter == LocSuDung.NgungSuDung || TinhTrangKho.Matches(i, stockFilter))));
        }
    }

    private string EmptyText =>
        loading ? "Đang tải dữ liệu…"
        : FiltersActive ? (transactionTab ? "Không có giao dịch khớp bộ lọc." : "Không có nguyên liệu khớp bộ lọc.")
        : transactionTab ? "Hôm nay chưa có giao dịch kho." : "Chưa có nguyên liệu.";

    // ---------------------------------------------------------------- Tải dữ liệu

    protected override async Task OnInitializedAsync() => await Load();

    /// <summary>Tải danh sách nguyên liệu (và lịch sử nếu đang ở tab Lịch sử kho); true nếu thành công.</summary>
    private Task<bool> Load() => RunLoad(async ct =>
    {
        var list = await InventoryApi.GetIngredientsAsync(ct: ct);
        ct.ThrowIfCancellationRequested();
        ingredients = list;

        if (transactionTab)
        {
            await LoadHistory(ct);
        }
    });

    /// <summary>Lịch sử kho phân trang ở máy chủ (có thể rất nhiều dòng).</summary>
    private async Task LoadHistory(CancellationToken ct)
    {
        // Mốc nhanh tính lại theo thời điểm hiện tại mỗi lần tải (khoảng trượt), giống trang Đơn hàng
        if (appliedPreset != DatePresets.Custom)
        {
            fromDate = DatePresets.From(appliedPreset, GioViet.Now);
            toDate = null;
        }

        var result = await InventoryApi.GetHistoryAsync(
            page, PageSize,
            historyIngredient > 0 ? historyIngredient : null,
            historyType == "" ? null : historyType,
            fromDate, toDate,
            ct);

        // Lượt này đã bị lượt mới hơn thay thế → không ghi đè dữ liệu
        ct.ThrowIfCancellationRequested();

        history = result.Data;
        historyTotal = result.Meta.Total;
    }

    /// <summary>
    /// Chạy một lượt tải: hiện trạng thái đang tải, báo lỗi; trả về true nếu thành công.
    /// Mỗi lượt mới hủy lượt đang chạy (đổi bộ lọc nhanh): lượt cũ không ghi đè dữ liệu,
    /// không hiện lỗi và không tắt trạng thái đang tải của lượt mới.
    /// </summary>
    private async Task<bool> RunLoad(Func<CancellationToken, Task> action)
    {
        // Hủy lượt cũ; lượt cũ tự giải phóng token của nó khi kết thúc (finally bên dưới)
        loadCts?.Cancel();
        var cts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        loadCts = cts;
        int version = ++loadVersion;

        loading = true;
        loadError = null;

        try
        {
            await action(cts.Token);
            return version == loadVersion;
        }
        catch (ApiException ex)
        {
            if (version == loadVersion) loadError = ex.Message;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Bị lượt mới thay thế hoặc rời trang
        }
        finally
        {
            if (version == loadVersion) loading = false;

            // Lượt đã bị thay thế: giải phóng token liên kết (bỏ đăng ký khỏi pageCts). Lượt mới nhất được giải phóng ở Dispose.
            if (!ReferenceEquals(loadCts, cts)) cts.Dispose();
        }

        return false;
    }

    private async Task SwitchTab(bool isTransaction)
    {
        if (transactionTab == isTransaction) return;

        transactionTab = isTransaction;
        page = 1;
        sorted = false;   // bảng của tab kia vẽ mới, không còn sắp xếp
        selected = null;
        message = null;
        filtersOpen = false;

        // Mỗi lần chuyển tab tải lại dữ liệu mới nhất (tồn kho thay đổi theo đơn đã thanh toán)
        await Load();
    }

    /// <summary>Đổi tìm kiếm / bộ lọc nguyên liệu: bảng về trang 1 (chuyển trang thì bảng tự bỏ chọn dòng).</summary>
    private Task ResetPage() => ingredientTable?.FirstPageAsync() ?? Task.CompletedTask;

    /// <summary>Bảng lịch sử kho báo đổi trang → tải trang đó từ máy chủ (bảng tự báo trang 1 khi vừa hiện: bỏ qua).</summary>
    private async Task OnHistoryPage(LoadDataArgs args)
    {
        int next = (args.Skip ?? 0) / PageSize + 1;
        if (next == page) return;

        page = next;
        await RunLoad(LoadHistory);
    }

    private Task ApplyIngredientFilter()
    {
        // Giống "Đã hủy" ở trang Đơn hàng: lọc ngừng sử dụng không đi cùng lọc tình trạng tồn
        if (usageFilter == LocSuDung.NgungSuDung) stockFilter = "";
        return ResetPage();
    }

    private async Task ApplyHistoryFilter()
    {
        page = 1;
        if (historyTable is not null) await historyTable.FirstPageAsync();   // bảng về trang 1 (báo lại trang 1 → bỏ qua)
        await RunLoad(LoadHistory);
    }

    private async Task OnDatePresetChanged()
    {
        dateError = null;

        if (datePreset == DatePresets.Custom)
        {
            // Mở 2 ô Từ / Đến, điền sẵn khoảng đang lọc (hoặc hôm nay). Chưa lọc cho tới khi bấm Áp dụng.
            customFrom = (fromDate ?? GioViet.Today).Date;
            customTo = (toDate ?? GioViet.Today).Date;
            return;
        }

        appliedPreset = datePreset;
        await ApplyHistoryFilter();
    }

    /// <summary>Xóa lỗi một nhịp rồi mới gán, để vùng live đọc lại cả khi lỗi trùng lần trước.</summary>
    private async Task ShowDateError(string text)
    {
        if (dateError == text)
        {
            dateError = null;
            StateHasChanged();
            await Task.Yield();
        }

        dateError = text;
    }

    private async Task ApplyCustomRange()
    {
        if (DatePresets.ValidateCustom(customFrom, customTo, out DateTime from, out DateTime to) is { } rangeError)
        {
            await ShowDateError(rangeError);
            return;
        }

        dateError = null;
        customFrom = from;
        customTo = to;
        fromDate = from;
        toDate = to;
        appliedPreset = DatePresets.Custom;

        await ApplyHistoryFilter();
    }

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc của tab đang xem, về trang 1 và tải lại dữ liệu mới nhất.</summary>
    private async Task RefreshAll()
    {
        if (refreshing) return;

        page = 1;

        if (transactionTab)
        {
            historyIngredient = 0;
            historyType = "";
            datePreset = DatePresets.Default;
            appliedPreset = DatePresets.Default;
            fromDate = null;
            toDate = null;
            customFrom = null;
            customTo = null;
            dateError = null;
            if (historyTable is not null) await historyTable.FirstPageAsync();
        }
        else
        {
            search = "";
            usageFilter = LocSuDung.TatCa;
            kindFilter = "";
            stockFilter = "";
            expiryFilter = "";
            sorted = false;
            if (ingredientTable is not null) await ingredientTable.ResetAsync();
        }

        // Tải lại là thao tác thường xuyên: không hiện thông báo "Đã tải lại…" (yêu cầu chủ quán).
        // Biểu tượng xoay khi đang tải là đủ phản hồi; chỉ hiện lỗi nếu tải thất bại.
        refreshing = true;
        message = null;

        try
        {
            await Load();
        }
        finally
        {
            refreshing = false;
        }
    }

    // ---------------------------------------------------------------- Hộp thoại

    private void Add()
    {
        error = null;
        message = null;
        editingIngredient = false;
        ingredientModel = new NguyenLieuForm { IsNew = true };
        lotChecked = false;
        lots = [];
        lotsOf = 0;
        lotsError = null;
        lotsLoading = false;
        dialog = "ingredient";
        TakeSnapshot();
    }

    /// <summary>
    /// Nguyên liệu chọn được trong phiếu: Nhập hàng chỉ nguyên liệu đang sử dụng; Xuất hủy thêm nguyên liệu ngừng sử dụng
    /// còn hàng trong kho (quy trình kho 3.5 — hàng quá hạn của nó vẫn phải đem bỏ được).
    /// </summary>
    private IEnumerable<NguyenLieu> TransactionChoices =>
        ingredients.Where(i => CoTheChon(i, transactionModel.XuatHuy));

    private static bool CoTheChon(NguyenLieu i, bool xuatHuy) => i.DangSuDung || (xuatHuy && i.SoLuongTon > 0);

    /// <summary>
    /// Phiếu nhập / xuất hủy: bấm được ngay; đang chọn nguyên liệu thì điền sẵn — đang sử dụng: phiếu Nhập hàng;
    /// ngừng sử dụng còn hàng: phiếu Xuất hủy (chỉ xuất hủy được).
    /// </summary>
    private async Task Transact()
    {
        error = null;
        message = null;
        var source = Selected;
        bool chiXuatHuy = source is { DangSuDung: false } && CoTheChon(source, true);
        transactionModel = new GiaoDichKhoForm
        {
            Loai = chiXuatHuy ? LoaiGiaoDichKho.XuatHuy : LoaiGiaoDichKho.NhapHang,
            MaNguyenLieu = source is not null && CoTheChon(source, chiXuatHuy) ? source.MaNguyenLieu : 0
        };
        lots = [];
        lotsOf = 0;
        lotsError = null;
        lotsLoading = false;
        dialog = "transaction";
        TakeSnapshot();

        if (chiXuatHuy) await LoadLots(transactionModel.MaNguyenLieu);
    }

    /// <summary>
    /// Đổi loại phiếu / nguyên liệu: phiếu xuất hủy cần danh sách lô của nguyên liệu đang chọn;
    /// đổi sang Nhập hàng mà đang chọn nguyên liệu ngừng sử dụng thì bỏ chọn (ngừng sử dụng không nhập được).
    /// </summary>
    private async Task TransactionTargetChanged()
    {
        transactionModel.MaLo = 0;
        if (transactionModel.MaNguyenLieu > 0
            && ingredients.Find(i => i.MaNguyenLieu == transactionModel.MaNguyenLieu) is { } chon
            && !CoTheChon(chon, transactionModel.XuatHuy))
            transactionModel.MaNguyenLieu = 0;
        if (transactionModel.MaNguyenLieu == 0)
        {
            // Chưa chọn nguyên liệu: bỏ danh sách lô cũ và lượt tải đang chạy (lotsOf = 0 → kết quả cũ bị bỏ qua)
            lots = [];
            lotsOf = 0;
            lotsError = null;
            lotsLoading = false;
            return;
        }
        if (transactionModel.XuatHuy && transactionModel.MaNguyenLieu > 0)
            await LoadLots(transactionModel.MaNguyenLieu);
    }

    /// <summary>Tải lô còn hàng; đổi nguyên liệu khi đang tải thì chỉ nhận kết quả của lần sau cùng.</summary>
    private async Task LoadLots(int maNguyenLieu)
    {
        lots = [];
        lotsOf = maNguyenLieu;
        lotsError = null;
        lotsLoading = true;

        try
        {
            var result = await InventoryApi.GetLotsAsync(maNguyenLieu, pageCts.Token);
            if (lotsOf == maNguyenLieu) lots = result;
        }
        catch (ApiException ex) when (lotsOf == maNguyenLieu)
        {
            lotsError = ex.Message;
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            if (lotsOf == maNguyenLieu) lotsLoading = false;
        }
    }

    /// <summary>Chữ của một lô trong ô chọn lô: "Lô #12 · HSD 08/12/2026 · còn 500 gam (Quá hạn)".</summary>
    private string LotText(LoNguyenLieu lo)
    {
        string han = lo.HanSuDung is null ? "Chưa có hạn" : $"HSD {TinhTrangHan.Ngay(lo.HanSuDung)}";
        string tinhTrang = TinhTrangHan.LabelLo(lo.TinhTrangHan) is { } nhan ? $" ({nhan})" : "";
        return $"Lô #{lo.MaLo} · {han} · còn {Number(lo.SoLuongCon)} {UnitOf(lo.MaNguyenLieu)}{tinhTrang}";
    }

    /// <summary>Sửa nguyên liệu: thông tin + trạng thái + các lô còn hàng (sửa được "Hết hạn ngày" của từng lô).</summary>
    private async Task Edit()
    {
        if (Selected is not { } source) return;

        error = null;
        message = null;
        editingIngredient = true;
        lotChecked = false;
        var form = new NguyenLieuForm
        {
            MaNguyenLieu = source.MaNguyenLieu,
            TenNguyenLieu = source.TenNguyenLieu,
            DonViTinh = source.DonViTinh,
            LoaiHang = source.LoaiHang,
            DonViTinhCu = source.DonViTinh,
            KhoaDonVi = source.SoLuongTon > 0,
            MucCanhBaoToiThieu = SoGon.Gon(source.MucCanhBaoToiThieu),
            DangSuDung = source.DangSuDung
        };
        ingredientModel = form;
        dialog = "ingredient";
        TakeSnapshot();

        await LoadLots(source.MaNguyenLieu);

        // Hộp đã đóng / mở cho nguyên liệu khác trong lúc chờ → bỏ kết quả
        if (!ReferenceEquals(form, ingredientModel) || dialog != "ingredient" || lotsOf != source.MaNguyenLieu) return;
        bool untouched = !FormChanged;   // đã gõ trong lúc chờ → giữ ảnh chụp cũ để Esc / × còn hỏi
        form.Lots = lots.Select(lo => new LoSua
        {
            MaLo = lo.MaLo, NgayNhap = lo.NgayNhap, HanCu = lo.HanSuDung, HanSuDung = lo.HanSuDung,
            SoLuongCon = lo.SoLuongCon, TinhTrangHan = lo.TinhTrangHan
        }).ToList();
        if (untouched) TakeSnapshot();
    }

    /// <summary>
    /// Lý do khóa nút Xóa: hàng bán sẵn xóa theo món; còn hàng trong kho phải xuất hủy hết trước (quy trình kho 3.9 —
    /// backend cũng chặn 409).
    /// </summary>
    private string? DeleteBlockedReason => Selected switch
    {
        { LoaiHang: LoaiHangKho.BanSan } => "Hàng của món bán sẵn",
        { SoLuongTon: > 0 } => "Còn hàng trong kho",
        _ => null
    };

    private void AskDelete()
    {
        if (Selected is null || DeleteBlockedReason is not null) return;

        error = null;
        message = null;
        deleteBlocked = false;
        dialog = "delete";
        TakeSnapshot();
    }

    /// <summary>Xóa nguyên liệu: biến khỏi danh sách (lịch sử kho giữ tên). Còn trong công thức → backend 409.</summary>
    private Task Delete()
    {
        if (Selected is not { } target) return Task.CompletedTask;

        return Save(() => DeleteIngredient(target));
    }

    private async Task<string> DeleteIngredient(NguyenLieu target)
    {
        await InventoryApi.DeleteAsync(target.MaNguyenLieu, pageCts.Token);
        selected = null;
        return $"Đã xóa nguyên liệu {target.TenNguyenLieu}.";
    }

    // ---- Hỏi lại khi đóng form có thay đổi chưa lưu (Esc / × / Hủy — Components/Modal.HasChanges)
    private Modal? formModal;
    private string? formSnapshot;

    private bool FormChanged => FormSnapshot.Changed(formSnapshot, FormState);

    private void TakeSnapshot() => formSnapshot = FormSnapshot.Of(FormState);

    /// <summary>Nút Hủy / Đóng trong hộp: đi qua Modal để cùng hỏi lại như Esc / ×.</summary>
    private Task CancelDialog() => formModal?.RequestCloseAsync() ?? Task.CompletedTask;

    /// <summary>Nội dung đang sửa của hộp đang mở; hộp xác nhận Xóa → null (đóng không hỏi).</summary>
    private object? FormState => dialog switch
    {
        "ingredient" => ingredientModel,
        "transaction" => transactionModel,
        _ => null,
    };

    private void Close()
    {
        if (saving) return;

        dialog = "";
        error = null;
    }

    /// <summary>Gọi API ghi dữ liệu: khóa nút, báo lỗi trong hộp thoại, tải lại danh sách khi xong.</summary>
    private async Task Save(Func<Task<string>> action)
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
            deleteBlocked = dialog == "delete" && ex.Status == 409;
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            saving = false;
        }
    }

    private async Task SaveIngredient()
    {
        if (editingIngredient)
        {
            lotChecked = true;
            // Lỗi hiện ngay dưới ô hạn của lô (không lặp lại trong khung lỗi chung)
            if (ingredientModel.Lots.Any(l => l.Loi is not null))
            {
                error = null;
                return;
            }
        }

        await Save(async () =>
        {
            if (editingIngredient)
            {
                var saved = await InventoryApi.UpdateAsync(ingredientModel.MaNguyenLieu, new NguyenLieuCapNhatRequest
                {
                    TenNguyenLieu = ingredientModel.TenNguyenLieu.Trim(),
                    DonViTinh = ingredientModel.DonViTinh.Trim(),
                    MucCanhBaoToiThieu = ingredientModel.MucCanhBaoToiThieu,
                    DangSuDung = ingredientModel.DangSuDung
                }, pageCts.Token);

                // Lô đổi hạn: lưu từng lô; lưu xong lô nào thì ghi nhận hạn mới (lưu lại sau lỗi không gửi lại lô đó).
                // Lỗi ở bước lô: thông tin nguyên liệu đã lưu → tải lại bảng rồi mới báo lỗi trong hộp
                try
                {
                    foreach (var lo in ingredientModel.Lots.Where(l => l.DaDoi))
                    {
                        var updated = await InventoryApi.UpdateLotAsync(ingredientModel.MaNguyenLieu, lo.MaLo,
                            new LoCapNhatRequest { HanSuDung = lo.HanSuDung!.Value.Date }, pageCts.Token);
                        lo.HanCu = updated.HanSuDung;
                        lo.TinhTrangHan = updated.TinhTrangHan;
                    }
                }
                catch (ApiException)
                {
                    await Load();
                    throw;
                }

                // Cùng một câu cho mọi trang (Món, Topping, Kho…): đổi trạng thái là một phần của "Sửa"
                return $"Đã cập nhật nguyên liệu {saved.TenNguyenLieu}.";
            }

            // Hàng vào kho chỉ bằng phiếu Nhập hàng (một nơi nhập hạn): nguyên liệu mới tồn 0
            var created = await InventoryApi.CreateAsync(new NguyenLieuRequest
            {
                TenNguyenLieu = ingredientModel.TenNguyenLieu.Trim(),
                DonViTinh = ingredientModel.DonViTinh.Trim(),
                LoaiHang = LoaiHangKho.PhaChe,
                MucCanhBaoToiThieu = ingredientModel.MucCanhBaoToiThieu,
                DangSuDung = true
            }, pageCts.Token);

            selected = created.MaNguyenLieu;
            return $"Đã thêm nguyên liệu {created.TenNguyenLieu}.";
        });
    }

    /// <summary>Lưu phiếu; xuất hủy lỗi (vd. lô vừa bị trừ khi pha) thì tải lại lô để số "còn" đúng.</summary>
    private async Task SaveTransaction()
    {
        await Save(SubmitTransaction);
        if (dialog == "transaction" && error is not null && transactionModel.XuatHuy && transactionModel.MaNguyenLieu > 0)
            await LoadLots(transactionModel.MaNguyenLieu);
    }

    private async Task<string> SubmitTransaction()
    {
        var saved = transactionModel.XuatHuy
            ? await InventoryApi.DisposeLotAsync(transactionModel.MaNguyenLieu, new XuatHuyRequest
            {
                MaLo = transactionModel.MaLo,
                SoLuong = transactionModel.SoLuong,
                GhiChu = transactionModel.GhiChu!.Trim()
            }, pageCts.Token)
            : await InventoryApi.ImportAsync(transactionModel.MaNguyenLieu, new NhapKhoRequest
            {
                SoLuong = transactionModel.SoLuong,
                HanSuDung = transactionModel.HanSuDung?.Date,
                GhiChu = string.IsNullOrWhiteSpace(transactionModel.GhiChu) ? null : transactionModel.GhiChu.Trim()
            }, pageCts.Token);

        string verb = transactionModel.XuatHuy ? "xuất hủy" : "nhập";
        return $"Đã {verb} {Number(transactionModel.SoLuong ?? 0)} {saved.DonViTinh} {saved.TenNguyenLieu}. Trong kho: {Number(saved.SoLuongTon)} {saved.DonViTinh}.";
    }

    public void Dispose()
    {
        pageCts.Cancel();
        loadCts?.Dispose();
        pageCts.Dispose();
    }
}
