using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Services.Auth;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace CoffeeShop.Admin.Pages.Accounts;

/// <summary>
/// Quản lý tài khoản: một Quản lý (chủ quán) và các Nhân viên — thêm nhân viên, sửa tên / đổi mật khẩu, mở khóa, xóa.
/// API: api/v1/nguoi-dung, auth/toi.
/// </summary>
public partial class Accounts : CrudPage
{
    [Inject] private AccountService AccountApi { get; set; } = default!;
    [Inject] private AuthenticationService AuthService { get; set; } = default!;
    [Inject] private ILogger<Accounts> Logger { get; set; } = default!;

    private List<NguoiDung> accounts = [];

    private string search = "";
    private string roleFilter = "";
    private bool filtersOpen;       // màn hình hẹp: khung bộ lọc đang mở

    // Bảng (DataTable / RadzenDataGrid): tự phân trang 10 dòng và sắp xếp theo cột
    private DataTable<NguoiDung>? table;

    private bool sorted;   // đang sắp xếp theo một cột (nút Làm mới đổi chữ gợi ý)
    private readonly FilteredView<NguoiDung> accountView = new();
    private int? selected;

    private bool editing;
    private bool editingLocked;   // đang sửa tài khoản bị khóa → hiện ô Trạng thái để mở khóa
    private bool showPassword;    // nút con mắt: hiện chữ ở hai ô mật khẩu
    private bool editingSelf;     // đang sửa tài khoản đang đăng nhập (đổi mật khẩu xong phải đăng nhập lại)

    private NguoiDungForm model = new();

    // Chỉ tính dòng đang thấy: tài khoản bị lọc / ở trang khác không còn được "chọn" ngầm cho nút Sửa / Xóa
    private NguoiDung? Selected => FilteredAccounts.Find(a => a.MaNguoiDung == selected);

    /// <summary>Mã tài khoản đang đăng nhập: sửa chính mình mà đổi mật khẩu thì đăng xuất ngay.</summary>
    private int? myId;

    private bool IsMe(NguoiDung? account) => account is not null && account.MaNguoiDung == myId;

    private string DialogTitle => dialog switch
    {
        "form" => editing ? "Sửa tài khoản" : "Thêm tài khoản",
        "delete" => "Xóa tài khoản",
        _ => ""
    };

    private int ActiveFilterCount => roleFilter != "" ? 1 : 0;

    // Đang lọc / tìm / sắp xếp khác mặc định → nút Làm mới đổi chữ gợi ý
    private bool FiltersActive => ActiveFilterCount > 0 || search.Trim() != "" || sorted;

    private string RefreshTitle => FiltersActive ? "Làm mới và bỏ lọc, xem toàn bộ tài khoản" : "Làm mới danh sách tài khoản";

    private string EmptyText =>
        loading ? "Đang tải dữ liệu…"
        : FiltersActive ? "Không có tài khoản khớp bộ lọc."
        : "Chưa có tài khoản.";

    /// <summary>
    /// Tài khoản đã xóa backend không trả về. Tài khoản bị khóa (TrangThai = false, khóa từ trước — web không còn nút khóa)
    /// vẫn hiện kèm nhãn "Bị khóa" để chủ quán mở khóa (Sửa → Trạng thái) hoặc xóa. Tìm không phân biệt dấu theo họ tên, tên đăng nhập, mã.
    /// </summary>
    private List<NguoiDung> FilteredAccounts
    {
        get
        {
            string term = SearchText.Fold(search);

            return accountView.Get((accounts, term, roleFilter), () => accounts.Where(a =>
                    (roleFilter == "" || a.VaiTro == roleFilter)
                    && (term == ""
                        || a.MaNguoiDung.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal)
                        || SearchText.Contains(a.HoTen, term)
                        || SearchText.Contains(a.TenDangNhap, term))));
        }
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            myId = (await AccountApi.GetMeAsync(pageCts.Token)).MaNguoiDung;
        }
        catch (ApiException ex)
        {
            // Không biết tài khoản đang đăng nhập: backend vẫn chặn tự xóa / tự hạ quyền (409)
            Logger.LogWarning("Không tải được tài khoản đang đăng nhập: {Message}", ex.Message);
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
            return;
        }

        await Load();
    }

    protected override Task Load() => LoadSafely(async () =>
        accounts = await AccountApi.GetAllAsync(pageCts.Token));

    /// <summary>Đổi tìm kiếm / bộ lọc: bảng về trang 1.</summary>
    private Task Filter() => table?.FirstPageAsync() ?? Task.CompletedTask;

    /// <summary>Nút Làm mới: bỏ mọi bộ lọc / tìm kiếm / sắp xếp, về trang 1 và tải lại.</summary>
    private async Task RefreshAll()
    {
        search = "";
        roleFilter = "";
        sorted = false;
        if (table is not null) await table.ResetAsync();
        message = null;

        await Reload();
    }

    private void Add()
    {
        editing = false;
        editingLocked = false;
        editingSelf = false;
        error = null;
        message = null;
        model = new NguoiDungForm { IsNew = true };
        showPassword = false;
        dialog = "form";
        TakeSnapshot();
    }

    private void Edit()
    {
        if (Selected is not { } source) return;

        editing = true;
        error = null;
        message = null;
        model = new NguoiDungForm
        {
            MaNguoiDung = source.MaNguoiDung,
            TenDangNhap = source.TenDangNhap,
            HoTen = source.HoTen,
            TrangThai = source.TrangThai
        };
        editingLocked = !source.TrangThai;
        // Người mở trang này luôn là Quản lý duy nhất → dòng Quản lý là chính mình (kể cả khi chưa tải được GetMe)
        editingSelf = IsMe(source) || source.VaiTro == Roles.Admin;
        showPassword = false;
        dialog = "form";
        TakeSnapshot();
    }

    private void AskDelete()
    {
        if (Selected is null or { VaiTro: Roles.Admin }) return;

        error = null;
        message = null;
        dialog = "delete";
    }

    /// <summary>
    /// Ô Mật khẩu đổi → kiểm lại ô Nhập lại (lỗi "chưa giống nhau" tự mất / hiện ngay, không chờ bấm Lưu).
    /// Ô Nhập lại còn trống thì chưa kiểm — tránh báo lỗi khi người dùng chưa kịp gõ ô thứ hai.
    /// </summary>
    private void RecheckConfirm(EditContext context)
    {
        if (!string.IsNullOrEmpty(model.NhapLaiMatKhau))
            context.NotifyFieldChanged(context.Field(nameof(NguoiDungForm.NhapLaiMatKhau)));
    }

    protected override object? FormState => dialog == "form" ? model : null;

    private async Task Save()
    {
        if (saving) return;

        if (!editing && string.IsNullOrEmpty(model.MatKhau))
        {
            error = "Nhập mật khẩu cho tài khoản mới (tối thiểu 6 ký tự).";
            return;
        }

        await Execute(async () =>
        {
            NguoiDung saved;

            if (!editing)
            {
                saved = await AccountApi.CreateAsync(new NguoiDungTaoRequest
                {
                    TenDangNhap = model.TenDangNhap.Trim(),
                    MatKhau = model.MatKhau!,
                    HoTen = model.HoTen.Trim(),
                    // Web không nhập email (không có quên mật khẩu); backend cho phép không có email
                    Email = null,
                    // Chỉ một tài khoản Quản lý (chủ quán chốt 06/12/2026): tài khoản mới luôn là Nhân viên
                    VaiTro = Roles.Staff
                }, pageCts.Token);

                selected = saved.MaNguoiDung;
                return $"Đã thêm tài khoản {saved.HoTen}.";
            }

            saved = await AccountApi.UpdateAsync(model.MaNguoiDung, new NguoiDungCapNhatRequest
            {
                HoTen = model.HoTen.Trim(),
                VaiTro = null,   // không đổi vai trò: chỉ một Quản lý (chủ quán), còn lại là Nhân viên
                MatKhauMoi = string.IsNullOrEmpty(model.MatKhau) ? null : model.MatKhau,
                // Chỉ gửi khi mở khóa tài khoản đang bị khóa (web không khóa tài khoản: dùng Xóa)
                TrangThai = editingLocked && model.TrangThai ? true : null
            }, pageCts.Token);

            // Đổi mật khẩu của chính mình → token đang dùng hết hiệu lực ngay (backend): đăng xuất gọn
            // thay vì để lần tải danh sách kế tiếp bị 401 rồi bị đẩy ra giữa chừng
            if (editingSelf && !string.IsNullOrEmpty(model.MatKhau))
            {
                await AuthService.LogoutAsync();
                return null;
            }

            // Tên ở đầu trang lấy từ phiên đăng nhập → đổi theo ngay, không chờ đăng nhập lại
            if (editingSelf) await AuthService.UpdateNameAsync(saved.HoTen);

            selected = saved.MaNguoiDung;
            return $"Đã cập nhật tài khoản {saved.HoTen}.";
        });
    }

    protected override void OnWriteError(ApiException ex)
    {
        if (dialog != "form" || editing || ex.Status != 409)
        {
            base.OnWriteError(ex);
            return;
        }

        // Không gửi email nên lỗi trùng khi thêm chỉ có thể là trùng tên đăng nhập. Tài khoản xóa bằng DELETE đã được
        // giải phóng tên; còn tài khoản "xóa" kiểu cũ (PATCH trangThai=false, bảng ẩn) nếu chưa được script backend
        // DongBoWebAdmin_20261118.sql chuyển sang đã xóa thì vẫn giữ tên → gợi ý để người dùng hiểu vì sao trùng.
        error = "Tên đăng nhập đã được dùng (có thể bởi một tài khoản đã xóa trước đây) — hãy chọn tên đăng nhập khác.";
    }

    private async Task Delete()
    {
        if (Selected is not { } target || target.VaiTro == Roles.Admin) return;

        await Execute(async () =>
        {
            await AccountApi.DeleteAsync(target.MaNguoiDung, pageCts.Token);
            selected = null;
            return $"Đã xóa tài khoản {target.HoTen}.";
        });
    }
}
