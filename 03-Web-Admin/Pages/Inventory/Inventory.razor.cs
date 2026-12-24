using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Radzen;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Inventory;

/// <summary>
/// Kho nguyên liệu: danh sách nguyên liệu (thêm / sửa / ngừng sử dụng, lọc, sắp xếp), phiếu nhập kho / xuất hủy
/// và tab lịch sử kho (lọc theo nguyên liệu, loại giao dịch, mốc thời gian).
/// Không quản lý theo lô (chủ quán 10/12/2026): mỗi nguyên liệu một số Trong kho,
/// một ngày hết hạn, một giá 1 đơn vị. Nhập kho có "Hết hạn ngày" + "Giá nhập" (tùy chọn); xuất hủy có lý do;
/// form Sửa có ô "Hết hạn ngày" khi còn hàng.
/// API: api/v1/nguyen-lieu, nguyen-lieu/{id}/nhap-kho | xuat-huy, lich-su-kho.
/// </summary>
public partial class Inventory : CrudPage
{
    [Inject] private InventoryService InventoryApi { get; set; } = default!;

    private static readonly string[] HistoryTypes =
        [LoaiGiaoDichKho.NhapHang, LoaiGiaoDichKho.XuatHuy, LoaiGiaoDichKho.TieuHaoTheoDon, LoaiGiaoDichKho.HoanKhoHuyDon];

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
    private readonly DateRange historyDates = new();   // khoảng thời gian (Components/DateRangeFilter), mặc định Hôm nay

    private int? selected;
    private int page = 1;             // trang lịch sử kho đang xem (phân trang ở máy chủ)
    private const int PageSize = 10;

    // Bảng (DataTable / RadzenDataGrid): nguyên liệu tự phân trang 10 dòng; lịch sử kho báo trang cần lấy qua OnHistoryPage
    private DataTable<NguyenLieu>? ingredientTable;
    private DataTable<LichSuKho>? historyTable;

    private bool editingIngredient;

    /// <summary>Hộp Xóa bị backend chặn (409: nguyên liệu còn trong công thức) — bấm lại chỉ ra cùng lỗi nên khóa nút.</summary>
    private bool deleteBlocked;

    /// <summary>Nguyên liệu của hộp Xóa, chốt lúc mở hộp: bảng tải lại trong lúc hộp đang mở có thể làm mất dòng đang chọn.</summary>
    private NguyenLieu? dialogItem;

    private NguyenLieuForm ingredientModel = new();
    private GiaoDichKhoForm transactionModel = new();

    private static string Number(decimal value) => value.ToString("#,##0.###", Vi);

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
                    active.Where(i => i.TinhTrangHan == TinhTrangHan.SapHetHan).Select(i => $"{i.TenNguyenLieu} hạn {TinhTrangHan.Ngay(i.HanSuDung)}").ToList()),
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
        ? (historyDates.Active ? 1 : 0) + (historyIngredient > 0 ? 1 : 0) + (historyType != "" ? 1 : 0)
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

    /// <summary>Tải danh sách nguyên liệu (và lịch sử nếu đang ở tab Lịch sử kho).</summary>
    protected override Task Load() => RunLoad(async ct =>
    {
        var list = await InventoryApi.GetIngredientsAsync(ct);
        ct.ThrowIfCancellationRequested();
        SetIngredients(list);

        if (transactionTab)
        {
            await LoadHistory(ct);
        }
    });

    /// <summary>
    /// Nhận danh sách vừa tải. Ô chọn đang giữ nguyên liệu không còn trong danh sách (vừa xóa / ngừng sử dụng) thì bỏ chọn:
    /// phiếu kho và bộ lọc lịch sử luôn dùng đúng mục đang hiện trên ô.
    /// </summary>
    private void SetIngredients(List<NguyenLieu> list)
    {
        ingredients = list;
        TransactionTargetChanged();
        if (!list.Exists(i => i.MaNguyenLieu == historyIngredient)) historyIngredient = 0;
    }

    /// <summary>Lịch sử kho phân trang ở máy chủ (có thể rất nhiều dòng).</summary>
    private async Task LoadHistory(CancellationToken ct)
    {
        // Mốc nhanh tính lại theo thời điểm hiện tại mỗi lần tải (khoảng trượt), giống trang Đơn hàng
        historyDates.RefreshPreset();

        var result = await InventoryApi.GetHistoryAsync(
            page, PageSize,
            historyIngredient > 0 ? historyIngredient : null,
            historyType == "" ? null : historyType,
            historyDates.From, historyDates.To,
            ct);

        // Lượt này đã bị lượt mới hơn thay thế → không ghi đè dữ liệu
        ct.ThrowIfCancellationRequested();

        history = result.Data;
        historyTotal = result.Meta.Total;
    }

    /// <summary>
    /// Chạy một lượt tải: hiện trạng thái đang tải, báo lỗi.
    /// Mỗi lượt mới hủy lượt đang chạy (đổi bộ lọc nhanh): lượt cũ không ghi đè dữ liệu,
    /// không hiện lỗi và không tắt trạng thái đang tải của lượt mới.
    /// </summary>
    private async Task RunLoad(Func<CancellationToken, Task> action)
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

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc của tab đang xem, về trang 1 và tải lại dữ liệu mới nhất.</summary>
    private async Task RefreshAll()
    {
        if (refreshing) return;

        page = 1;

        if (transactionTab)
        {
            historyIngredient = 0;
            historyType = "";
            historyDates.Reset();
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
        ingredientModel = new NguyenLieuForm();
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
    private void Transact()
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
        dialog = "transaction";
        TakeSnapshot();
    }

    /// <summary>Nguyên liệu đang chọn không có trong ô chọn của phiếu thì bỏ chọn (vd. đổi sang Nhập hàng: ngừng sử dụng không nhập được).</summary>
    private void TransactionTargetChanged()
    {
        if (!TransactionChoices.Any(i => i.MaNguyenLieu == transactionModel.MaNguyenLieu))
            transactionModel.MaNguyenLieu = 0;
    }

    /// <summary>Sửa nguyên liệu: thông tin + trạng thái + "Hết hạn ngày" của hàng đang có (khi còn hàng).</summary>
    private void Edit()
    {
        if (Selected is not { } source) return;

        error = null;
        message = null;
        editingIngredient = true;
        ingredientModel = new NguyenLieuForm
        {
            MaNguyenLieu = source.MaNguyenLieu,
            TenNguyenLieu = source.TenNguyenLieu,
            DonViTinh = source.DonViTinh,
            LoaiHang = source.LoaiHang,
            KhoaDonVi = source.SoLuongTon > 0,
            MucCanhBaoToiThieu = DinhDang.Gon(source.MucCanhBaoToiThieu),
            DangSuDung = source.DangSuDung,
            CoHang = source.SoLuongTon > 0,
            HanCu = source.HanSuDung,
            HanSuDung = source.HanSuDung
        };
        dialog = "ingredient";
        TakeSnapshot();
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
        dialogItem = Selected;
        dialog = "delete";
        TakeSnapshot();
    }

    /// <summary>Xóa nguyên liệu: biến khỏi danh sách (lịch sử kho giữ tên). Còn trong công thức → backend 409.</summary>
    private Task Delete()
    {
        if (dialogItem is not { } target) return Task.CompletedTask;

        return Execute(() => DeleteIngredient(target));
    }

    private async Task<string?> DeleteIngredient(NguyenLieu target)
    {
        await InventoryApi.DeleteAsync(target.MaNguyenLieu, pageCts.Token);
        selected = null;
        return $"Đã xóa nguyên liệu {target.TenNguyenLieu}.";
    }

    protected override object? FormState => dialog switch
    {
        "ingredient" => ingredientModel,
        "transaction" => transactionModel,
        _ => null,
    };

    protected override void OnWriteError(ApiException ex)
    {
        base.OnWriteError(ex);
        deleteBlocked = dialog == "delete" && ex.Status == 409;
    }

    private async Task SaveIngredient()
    {
        await Execute(async () =>
        {
            if (editingIngredient)
            {
                var saved = await InventoryApi.UpdateAsync(ingredientModel.MaNguyenLieu, new NguyenLieuCapNhatRequest
                {
                    TenNguyenLieu = ingredientModel.TenNguyenLieu.Trim(),
                    DonViTinh = ingredientModel.DonViTinh.Trim(),
                    MucCanhBaoToiThieu = ingredientModel.MucCanhBaoToiThieu,
                    DangSuDung = ingredientModel.DangSuDung,
                    HanSuDung = ingredientModel.HanSuDungDaDoi
                }, pageCts.Token);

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

    /// <summary>Lưu phiếu; xuất hủy lỗi (vd. hàng vừa bị trừ khi pha) thì tải lại danh sách để số "trong kho" trong ô chọn đúng.</summary>
    private async Task SaveTransaction()
    {
        await Execute(SubmitTransaction);
        if (dialog != "transaction" || error is null || !transactionModel.XuatHuy) return;
        try
        {
            SetIngredients(await InventoryApi.GetIngredientsAsync(pageCts.Token));
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
    }

    private async Task<string?> SubmitTransaction()
    {
        var saved = transactionModel.XuatHuy
            ? await InventoryApi.DisposeAsync(transactionModel.MaNguyenLieu, new XuatHuyRequest
            {
                SoLuong = transactionModel.SoLuong,
                GhiChu = transactionModel.GhiChu!.Trim()
            }, pageCts.Token)
            : await InventoryApi.ImportAsync(transactionModel.MaNguyenLieu, new NhapKhoRequest
            {
                SoLuong = transactionModel.SoLuong,
                GiaNhap = transactionModel.GiaNhap,
                HanSuDung = transactionModel.HanSuDung?.Date,
                GhiChu = string.IsNullOrWhiteSpace(transactionModel.GhiChu) ? null : transactionModel.GhiChu.Trim()
            }, pageCts.Token);

        string verb = transactionModel.XuatHuy ? "xuất hủy" : "nhập";
        return $"Đã {verb} {Number(transactionModel.SoLuong ?? 0)} {saved.DonViTinh} {saved.TenNguyenLieu}. Trong kho: {Number(saved.SoLuongTon)} {saved.DonViTinh}.";
    }

    public override void Dispose()
    {
        base.Dispose();
        loadCts?.Dispose();
    }
}
