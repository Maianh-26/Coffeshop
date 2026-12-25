using CoffeeShop.Admin.Components;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Services.Auth;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace CoffeeShop.Admin.Pages.Accounts;

/// <summary>
/// Trang Tài khoản: một Quản lý (chính là người đang xem trang này) và các Nhân viên.
/// Thêm nhân viên, sửa tên / mật khẩu, mở khóa, xóa — API nguoi-dung.
/// </summary>
public partial class Accounts : CrudPage
{
    [Inject] private AccountService AccountApi { get; set; } = default!;
    [Inject] private AuthenticationService AuthService { get; set; } = default!;

    private readonly FilteredView<NguoiDung> accountView = new();
    private DataTable<NguoiDung> table = default!;
    private List<NguoiDung> accounts = [];
    private string roleFilter = "";

    private NguoiDungForm model = new();
    private bool showPassword;
    private bool editingSelf;     // đang sửa tài khoản Quản lý, tức tài khoản đang đăng nhập
    private bool editingLocked;   // tài khoản bị khóa: form có thêm ô Trạng thái để mở khóa
    private NguoiDung? deleting;  // tài khoản trong hộp Xóa

    protected override string Noun => "tài khoản";
    protected override int ActiveFilterCount => roleFilter == "" ? 0 : 1;
    protected override object? FormState => dialog == "form" ? model : null;

    // ---------------------------------------------------------------- Danh sách

    private List<NguoiDung> FilteredAccounts
    {
        get
        {
            string term = SearchText.Fold(search);

            return accountView.Get((accounts, term, roleFilter), () => accounts.Where(a =>
                (roleFilter == "" || a.VaiTro == roleFilter)
                && (SearchText.Contains(a.MaNguoiDung, term)
                    || SearchText.Contains(a.HoTen, term)
                    || SearchText.Contains(a.TenDangNhap, term))));
        }
    }

    /// <summary>Tài khoản đang chọn, chỉ tính các dòng khớp bộ lọc.</summary>
    private NguoiDung? Selected => FilteredAccounts.Find(a => a.MaNguoiDung == selected);

    protected override Task Load() => LoadSafely(async ct => accounts = await AccountApi.GetAllAsync(ct));

    private Task Filter() => table.FirstPageAsync();

    protected override Task ResetFilters()
    {
        search = roleFilter = "";
        sorted = false;
        return table.ResetAsync();
    }

    // ---------------------------------------------------------------- Thêm / sửa

    private void Add()
    {
        editing = editingSelf = editingLocked = showPassword = false;
        model = new NguoiDungForm { IsNew = true };
        OpenDialog("form");
    }

    private void Edit()
    {
        if (Selected is not { } account) return;

        editing = true;
        editingSelf = account.VaiTro == Roles.Admin;
        editingLocked = !account.TrangThai;
        showPassword = false;
        model = new NguoiDungForm
        {
            MaNguoiDung = account.MaNguoiDung,
            TenDangNhap = account.TenDangNhap,
            HoTen = account.HoTen,
            TrangThai = account.TrangThai
        };
        OpenDialog("form");
    }

    /// <summary>Đổi ô Mật khẩu thì kiểm lại ô Nhập lại, trừ khi ô đó còn trống.</summary>
    private void RecheckConfirm(EditContext context)
    {
        if (!string.IsNullOrEmpty(model.NhapLaiMatKhau))
            context.NotifyFieldChanged(context.Field(nameof(NguoiDungForm.NhapLaiMatKhau)));
    }

    private Task Save() => Execute(editing ? Update : Create);

    private async Task<string?> Create()
    {
        var saved = await AccountApi.CreateAsync(new NguoiDungTaoRequest
        {
            TenDangNhap = model.TenDangNhap.Trim(),
            MatKhau = model.MatKhau!,
            HoTen = model.HoTen.Trim(),
            VaiTro = Roles.Staff   // quán chỉ có một Quản lý
        }, pageCts.Token);

        selected = saved.MaNguoiDung;
        return $"Đã thêm tài khoản {saved.HoTen}.";
    }

    private async Task<string?> Update()
    {
        string? newPassword = string.IsNullOrEmpty(model.MatKhau) ? null : model.MatKhau;

        var saved = await AccountApi.UpdateAsync(model.MaNguoiDung, new NguoiDungCapNhatRequest
        {
            HoTen = model.HoTen.Trim(),
            MatKhauMoi = newPassword,
            TrangThai = editingLocked && model.TrangThai ? true : null
        }, pageCts.Token);

        if (editingSelf && newPassword is not null)
        {
            // Đổi mật khẩu của chính mình: backend hủy phiên cũ nên phải đăng nhập lại
            await AuthService.LogoutAsync();
            return null;
        }

        if (editingSelf) await AuthService.UpdateNameAsync(saved.HoTen);

        selected = saved.MaNguoiDung;
        return $"Đã cập nhật tài khoản {saved.HoTen}.";
    }

    protected override Task OnWriteError(ApiException ex)
    {
        if (dialog != "form" || editing || ex.Status != 409) return base.OnWriteError(ex);

        error = "Tên đăng nhập đã được dùng — hãy chọn tên đăng nhập khác.";
        return Task.CompletedTask;
    }

    // ---------------------------------------------------------------- Xóa

    private void AskDelete()
    {
        if (Selected is null) return;

        deleting = Selected;
        OpenDialog("delete");
    }

    private Task Delete() => Execute(async () =>
    {
        await AccountApi.DeleteAsync(deleting!.MaNguoiDung, pageCts.Token);
        selected = null;
        return $"Đã xóa tài khoản {deleting.HoTen}.";
    });
}
