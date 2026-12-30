using System.Globalization;
using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Radzen;
using static CoffeeShop.Admin.Utilities.DinhDang;

namespace CoffeeShop.Admin.Pages.Inventory;

/// <summary>
/// Trang Kho nguyên liệu, hai tab: Nguyên liệu (thêm / sửa / xóa, phiếu nhập hàng / xuất hủy) và Lịch sử kho (sửa phiếu gõ nhầm).
/// API nguyen-lieu, lich-su-kho.
/// </summary>
public partial class Inventory : CrudPage
{
    [Inject] private InventoryService InventoryApi { get; set; } = default!;

    private bool historyTab;
    private bool hideMoney;        // màn hình hẹp: bớt cột Giá vốn, Thành tiền

    // Tab Nguyên liệu: tải hết một lần, lọc và phân trang tại chỗ
    private readonly FilteredView<NguyenLieu> ingredientView = new();
    private DataTable<NguyenLieu> ingredientTable = default!;
    private List<NguyenLieu> ingredients = [];
    private string kindFilter = "";
    private string usageFilter = LocSuDung.TatCa;
    private string stockFilter = "";
    private string expiryFilter = "";

    // Tab Lịch sử kho: lọc và phân trang ở máy chủ
    private const int PageSize = 10;
    private static readonly string[] HistoryTypes =
        [LoaiGiaoDichKho.NhapHang, LoaiGiaoDichKho.XuatHuy, LoaiGiaoDichKho.TieuHaoTheoDon, LoaiGiaoDichKho.HoanKhoHuyDon,
         LoaiGiaoDichKho.SuaPhieu, LoaiGiaoDichKho.SuaHan];
    private readonly DateRange historyDates = new();
    private DataTable<LichSuKho> historyTable = default!;
    private List<LichSuKho> history = [];
    private int historyTotal;
    private bool historyCompact;   // bớt cột Mã, Đơn hàng
    private int page = 1;
    private int historyIngredient;
    private string historyType = "";

    // Hộp thoại: "form" | "transaction" | "slip" | "delete"
    private NguyenLieuForm model = new();
    private GiaoDichKhoForm transactionModel = new();
    private SuaPhieuKhoForm slipModel = new();
    private decimal? typedTotal;   // Tổng tiền nhập đang gõ, để hiện giá 1 đơn vị trước khi lưu
    private NguyenLieu? deleting;
    private bool deleteBlocked;   // máy chủ không cho xóa (409): khóa nút, bấm lại vẫn ra lỗi đó

    protected override string Noun => historyTab ? "giao dịch" : "nguyên liệu";

    protected override string DialogTitle => dialog switch
    {
        "transaction" => "Phiếu nhập hàng / xuất hủy",
        "slip" => $"Sửa phiếu {(slipModel.NhapHang ? "nhập hàng" : "xuất hủy")} {slipModel.Phieu.MaLichSu}",
        _ => base.DialogTitle
    };

    protected override object? FormState => dialog switch
    {
        "form" => model,
        "transaction" => transactionModel,
        "slip" => slipModel,
        _ => null
    };

    private static string Number(decimal value) => value.ToString("#,##0.###", Vi);

    /// <summary>"200.000 đ/kg"</summary>
    private static string UnitCost(decimal cost, string unit) => $"{Money(cost)}/{unit}";

    // ---------------------------------------------------------------- Tải dữ liệu

    protected override Task Load() => LoadSafely(async ct =>
    {
        await LoadIngredients(ct);
        if (historyTab) await LoadHistory(ct);
    });

    private async Task LoadIngredients(CancellationToken ct)
    {
        ingredients = await InventoryApi.GetIngredientsAsync(ct);

        // Nguyên liệu đang chọn ở phiếu / ở ô lọc lịch sử vừa bị xóa → bỏ chọn
        KeepValidTarget();
        if (!ingredients.Exists(i => i.MaNguyenLieu == historyIngredient)) historyIngredient = 0;
    }

    private async Task LoadHistory(CancellationToken ct)
    {
        historyDates.RefreshPreset();

        var result = await InventoryApi.GetHistoryAsync(
            page, PageSize,
            historyIngredient > 0 ? historyIngredient : null,
            historyType == "" ? null : historyType,
            historyDates.From, historyDates.To, ct);

        history = result.Data;
        historyTotal = result.Meta.Total;
    }

    private Task SwitchTab(bool toHistory)
    {
        if (historyTab == toHistory) return Task.CompletedTask;

        historyTab = toHistory;
        page = 1;
        selected = null;
        sorted = false;
        message = null;
        return Load();
    }

    // ---------------------------------------------------------------- Bộ lọc

    protected override int ActiveFilterCount => historyTab
        ? Count(historyDates.Active, historyIngredient > 0, historyType != "")
        : Count(kindFilter != "", usageFilter != LocSuDung.TatCa, stockFilter != "", expiryFilter != "");

    private static int Count(params bool[] active) => active.Count(a => a);

    protected override bool FiltersActive => historyTab ? ActiveFilterCount > 0 : base.FiltersActive;

    protected override string RefreshTitle =>
        !historyTab ? base.RefreshTitle
        : FiltersActive ? "Làm mới và bỏ lọc, xem lịch sử kho hôm nay"
        : "Làm mới lịch sử kho";

    protected override string EmptyText =>
        historyTab && !loading && !FiltersActive ? "Hôm nay chưa có giao dịch kho." : base.EmptyText;

    private List<NguyenLieu> FilteredIngredients
    {
        get
        {
            string term = SearchText.Fold(search);

            return ingredientView.Get((ingredients, term, kindFilter, usageFilter, stockFilter, expiryFilter), () => ingredients.Where(i =>
                (SearchText.Contains(i.MaNguyenLieu, term) || SearchText.Contains(i.TenNguyenLieu, term))
                && (kindFilter == "" || i.LoaiHang == kindFilter)
                && (usageFilter == LocSuDung.TatCa || i.DangSuDung == (usageFilter == LocSuDung.DangSuDung))
                && (stockFilter == "" || i.TinhTrang == stockFilter)
                && (expiryFilter == "" || i.TinhTrangHan == expiryFilter)));
        }
    }

    /// <summary>Nguyên liệu đang chọn, chỉ tính các dòng khớp bộ lọc.</summary>
    private NguyenLieu? Selected => historyTab ? null : FilteredIngredients.Find(i => i.MaNguyenLieu == selected);

    private Task Filter()
    {
        // Nguyên liệu ngừng sử dụng không có tình trạng tồn
        if (usageFilter == LocSuDung.NgungSuDung) stockFilter = "";
        return ingredientTable.FirstPageAsync();
    }

    private async Task FilterHistory()
    {
        page = 1;
        await historyTable.FirstPageAsync();
        await LoadSafely(LoadHistory);
    }

    /// <summary>Bảng lịch sử đổi trang. Khi về trang 1 bảng cũng báo lại: trang không đổi thì bỏ qua.</summary>
    private async Task OnHistoryPage(LoadDataArgs args)
    {
        int next = (args.Skip ?? 0) / PageSize + 1;
        if (next == page) return;

        page = next;
        await LoadSafely(LoadHistory);
    }

    protected override Task ResetFilters()
    {
        if (historyTab)
        {
            page = 1;
            historyIngredient = 0;
            historyType = "";
            historyDates.Reset();
            return historyTable.FirstPageAsync();
        }

        search = kindFilter = stockFilter = expiryFilter = "";
        usageFilter = LocSuDung.TatCa;
        sorted = false;
        return ingredientTable.ResetAsync();
    }

    /// <summary>Khung cảnh báo trên bảng: hết hàng, sắp hết, quá hạn, sắp hết hạn (chỉ nguyên liệu đang sử dụng).</summary>
    private List<(string? Label, List<string> Items)> Warnings
    {
        get
        {
            (string? Label, List<string> Items) Line(string? label, Func<NguyenLieu, bool> match, Func<NguyenLieu, string> text) =>
                (label, ingredients.Where(i => i.DangSuDung && match(i)).Select(text).ToList());

            return new[]
            {
                Line(TinhTrangKho.Label(TinhTrangKho.HetHang), i => i.TinhTrang == TinhTrangKho.HetHang,
                    i => i.TenNguyenLieu),
                Line(TinhTrangKho.Label(TinhTrangKho.SapHet), i => i.TinhTrang == TinhTrangKho.SapHet,
                    i => $"{i.TenNguyenLieu} còn {Number(i.DungDuoc)} {i.DonViTinh}"),
                Line(TinhTrangHan.LabelNguyenLieu(TinhTrangHan.HetHan), i => i.TinhTrangHan == TinhTrangHan.HetHan,
                    i => $"{i.TenNguyenLieu} ({Number(i.SoLuongHetHan)} {i.DonViTinh})"),
                Line(TinhTrangHan.LabelNguyenLieu(TinhTrangHan.SapHetHan), i => i.TinhTrangHan == TinhTrangHan.SapHetHan,
                    i => $"{i.TenNguyenLieu} hạn {TinhTrangHan.Ngay(i.HanSuDung)}")
            }.Where(line => line.Items.Count > 0).ToList();
        }
    }

    // ---------------------------------------------------------------- Thêm / sửa nguyên liệu

    private void Add()
    {
        editing = false;
        model = new NguyenLieuForm();
        OpenDialog("form");
    }

    private void Edit()
    {
        if (Selected is not { } item) return;

        editing = true;
        model = new NguyenLieuForm
        {
            MaNguyenLieu = item.MaNguyenLieu,
            TenNguyenLieu = item.TenNguyenLieu,
            DonViTinh = item.DonViTinh,
            MucCanhBaoToiThieu = Gon(item.MucCanhBaoToiThieu),
            DangSuDung = item.DangSuDung,
            CoHang = item.SoLuongTon > 0,
            HanCu = item.HanSuDung,
            HanSuDung = item.HanSuDung
        };
        OpenDialog("form");
    }

    private Task Save() => Execute(async () =>
    {
        var saved = editing
            ? await InventoryApi.UpdateAsync(model.MaNguyenLieu, new NguyenLieuCapNhatRequest
            {
                TenNguyenLieu = model.TenNguyenLieu.Trim(),
                DonViTinh = model.DonViTinh.Trim(),
                MucCanhBaoToiThieu = model.MucCanhBaoToiThieu,
                DangSuDung = model.DangSuDung,
                HanSuDung = model.HanSuDungDaDoi,
                LyDoSuaHan = model.CanLyDo ? model.LyDoSuaHan!.Trim() : null
            }, pageCts.Token)
            : await InventoryApi.CreateAsync(new NguyenLieuRequest
            {
                TenNguyenLieu = model.TenNguyenLieu.Trim(),
                DonViTinh = model.DonViTinh.Trim(),
                MucCanhBaoToiThieu = model.MucCanhBaoToiThieu
            }, pageCts.Token);

        selected = saved.MaNguyenLieu;
        return $"Đã {(editing ? "cập nhật" : "thêm")} nguyên liệu {saved.TenNguyenLieu}.";
    });

    // ---------------------------------------------------------------- Phiếu nhập hàng / xuất hủy

    /// <summary>Nhập hàng: chỉ nguyên liệu đang sử dụng. Xuất hủy: thêm nguyên liệu ngừng sử dụng còn hàng.</summary>
    private static bool CanTransact(NguyenLieu item, bool xuatHuy) => item.DangSuDung || (xuatHuy && item.SoLuongTon > 0);

    private IEnumerable<NguyenLieu> TransactionChoices => ingredients.Where(i => CanTransact(i, transactionModel.XuatHuy));

    /// <summary>Mở phiếu, chọn sẵn nguyên liệu đang chọn trong bảng; ngừng sử dụng mà còn hàng thì mở phiếu xuất hủy.</summary>
    private void Transact()
    {
        bool stopped = Selected is { DangSuDung: false, SoLuongTon: > 0 };
        transactionModel = new GiaoDichKhoForm
        {
            Loai = stopped ? LoaiGiaoDichKho.XuatHuy : LoaiGiaoDichKho.NhapHang,
            MaNguyenLieu = Selected?.MaNguyenLieu ?? 0
        };
        typedTotal = null;
        KeepValidTarget();
        OpenDialog("transaction");
    }

    /// <summary>Hàng của phiếu theo danh sách mới nhất; không còn chọn được (đổi loại phiếu, vừa bị xóa) → bỏ chọn.</summary>
    private void KeepValidTarget()
    {
        transactionModel.Hang = TransactionChoices.FirstOrDefault(i => i.MaNguyenLieu == transactionModel.MaNguyenLieu);
        if (transactionModel.Hang is null) transactionModel.MaNguyenLieu = 0;
    }

    /// <summary>Đổi loại phiếu / nguyên liệu: luật số nguyên của ô Số lượng đổi theo đơn vị tính.</summary>
    private void ChangeTarget(EditContext context)
    {
        KeepValidTarget();
        if (transactionModel.SoLuong is not null) Recheck(context, nameof(GiaoDichKhoForm.SoLuong));
    }

    private void PreviewCost(ChangeEventArgs e) =>
        typedTotal = decimal.TryParse(e.Value?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var total) ? total : null;

    /// <summary>Giá 1 đơn vị của phiếu đang nhập: thấy ngay khi gõ nhầm giá 1 kg vào ô tổng tiền.</summary>
    private string? ImportCost(decimal? quantity, string? unit) =>
        typedTotal is > 0 and <= 9_999_999_999 && quantity >= 0.001m && !string.IsNullOrEmpty(unit)
            ? UnitCost(typedTotal.Value / quantity.Value, unit)
            : null;

    private static void Recheck(EditContext context, string field) => context.NotifyFieldChanged(context.Field(field));

    private Task SaveTransaction() => Execute(async () =>
    {
        var form = transactionModel;
        string? note = string.IsNullOrWhiteSpace(form.GhiChu) ? null : form.GhiChu.Trim();

        var saved = form.XuatHuy
            ? await InventoryApi.DisposeAsync(form.MaNguyenLieu,
                new XuatHuyRequest { SoLuong = form.SoLuong, GhiChu = note! }, form.MaGui, pageCts.Token)
            : await InventoryApi.ImportAsync(form.MaNguyenLieu,
                new NhapKhoRequest { SoLuong = form.SoLuong, GiaNhap = form.GiaNhap, HanSuDung = form.HanSuDung?.Date, GhiChu = note }, form.MaGui, pageCts.Token);

        return $"Đã {(form.XuatHuy ? "xuất hủy" : "nhập")} {Number(form.SoLuong ?? 0)} {saved.DonViTinh} {saved.TenNguyenLieu}. "
            + $"Trong kho: {Number(saved.SoLuongTon)} {saved.DonViTinh}.";
    });

    // ---------------------------------------------------------------- Sửa phiếu nhập hàng / xuất hủy đã lưu

    /// <summary>Dòng lịch sử đang chọn.</summary>
    private LichSuKho? SelectedSlip => historyTab ? history.Find(h => h.MaLichSu == selected) : null;

    /// <summary>Chỉ phiếu nhập hàng / xuất hủy do người nhập mới sửa được, dòng hệ thống ghi thì không.</summary>
    private string? SlipBlockedReason => SelectedSlip switch
    {
        null => null,
        { MaDonHang: { } order } => $"dòng tự sinh từ đơn hàng DH{order}",
        { LoaiGiaoDich: var type } when LoaiGiaoDichKho.LuuVet(type) => "dòng lưu vết lần sửa",
        { MaNguyenLieu: var id } when !ingredients.Exists(i => i.MaNguyenLieu == id) => "nguyên liệu đã xóa",
        _ => null
    };

    /// <summary>Nguyên liệu của phiếu và các nguyên liệu đang sử dụng.</summary>
    private IEnumerable<NguyenLieu> SlipChoices => ingredients.Where(i => i.DangSuDung || i.MaNguyenLieu == slipModel.Phieu.MaNguyenLieu);

    private void EditSlip()
    {
        if (SelectedSlip is not { } slip || SlipBlockedReason is not null) return;

        bool import = slip.LoaiGiaoDich == LoaiGiaoDichKho.NhapHang;
        slipModel = new SuaPhieuKhoForm
        {
            Phieu = slip,
            MaNguyenLieu = slip.MaNguyenLieu,
            DonViTinh = slip.DonViTinh,
            SoLuong = Gon(Math.Abs(slip.SoLuongThayDoi)),
            GiaNhap = import && slip.ThanhTien is { } total ? Gon(total) : null
        };
        typedTotal = slipModel.GiaNhap;
        OpenDialog("slip");
    }

    private void ChangeSlipTarget(EditContext context)
    {
        slipModel.DonViTinh = ingredients.Find(i => i.MaNguyenLieu == slipModel.MaNguyenLieu)?.DonViTinh ?? "";
        if (slipModel.SoLuong is not null) Recheck(context, nameof(SuaPhieuKhoForm.SoLuong));
    }

    private async Task SaveSlip()
    {
        if (!slipModel.DaDoi)
        {
            error = "Phiếu chưa có gì thay đổi.";
            return;
        }

        await Execute(async () =>
        {
            var form = slipModel;
            var saved = await InventoryApi.UpdateSlipAsync(form.Phieu.MaLichSu, new SuaPhieuKhoRequest
            {
                MaNguyenLieu = form.MaNguyenLieu,
                SoLuong = form.SoLuong,
                GiaNhap = !form.NhapHang ? null : form.CoTien ? form.GiaNhap : 0,
                HanSuDung = form.CoHan ? form.HanSuDung?.Date : null,
                LyDo = form.LyDo.Trim()
            }, pageCts.Token);

            return $"Đã sửa phiếu {saved.MaLichSu}: {(form.NhapHang ? "nhập" : "xuất hủy")} "
                + $"{Number(Math.Abs(saved.SoLuongThayDoi))} {saved.DonViTinh} {saved.TenNguyenLieu}."
                + await LeftoverExpiry(form);
        });
    }

    /// <summary>
    /// Phiếu nhập rời khỏi nguyên liệu (đổi hàng, hoặc số lượng về 0): hạn của phiếu đó có thể còn nằm lại ở số hàng đang có,
    /// nên câu kết quả nêu hạn hiện tại để kiểm tra.
    /// </summary>
    private async Task<string> LeftoverExpiry(SuaPhieuKhoForm form)
    {
        if (!form.NhapHang || (!form.DoiNguyenLieu && form.SoLuong != 0)) return "";

        await TryLoad(LoadIngredients);
        return ingredients.Find(i => i.MaNguyenLieu == form.Phieu.MaNguyenLieu) is { SoLuongTon: > 0, HanSuDung: not null } old
            ? $" {old.TenNguyenLieu} còn {Number(old.SoLuongTon)} {old.DonViTinh}, hết hạn {TinhTrangHan.Ngay(old.HanSuDung)}."
            : "";
    }

    protected override async Task OnWriteError(ApiException ex)
    {
        error = ex.Message;
        deleteBlocked = dialog == "delete" && ex.Status == 409;

        // Phiếu bị từ chối: hàng có thể vừa bị trừ khi pha, hoặc lần gửi trước đã lưu → cập nhật số "trong kho" ở ô chọn
        if (dialog == "transaction") await TryLoad(LoadIngredients);
    }

    // ---------------------------------------------------------------- Xóa

    /// <summary>Hàng bán sẵn xóa theo món; còn hàng thì phải xuất hủy hết trước.</summary>
    private string? DeleteBlockedReason => Selected switch
    {
        { LoaiHang: LoaiHangKho.BanSan } => "Hàng của món bán sẵn",
        { SoLuongTon: > 0 } => "Còn hàng trong kho",
        _ => null
    };

    private void AskDelete()
    {
        if (Selected is null) return;

        deleting = Selected;
        deleteBlocked = false;
        OpenDialog("delete");
    }

    private Task Delete() => Execute(async () =>
    {
        await InventoryApi.DeleteAsync(deleting!.MaNguyenLieu, pageCts.Token);
        selected = null;
        return $"Đã xóa nguyên liệu {deleting.TenNguyenLieu}.";
    });
}
