using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;

namespace CoffeeShop.Admin.Components;

/// <summary>
/// Lớp gốc của các trang quản lý (Món, Kho, Khuyến mãi, Tài khoản): tải danh sách, lọc, hộp thoại Thêm / Sửa / Xóa,
/// gọi API ghi và báo lỗi. Trang chỉ viết phần riêng của mình.
/// </summary>
public abstract class CrudPage : ComponentBase, IDisposable
{
    /// <summary>Hủy mọi lệnh gọi API khi rời trang.</summary>
    protected readonly CancellationTokenSource pageCts = new();

    private CancellationTokenSource? loadCts;            // lượt tải danh sách đang chạy
    private CancellationTokenSource dialogCts = new();   // các lệnh tải của hộp thoại đang mở

    /// <summary>Màn hình điện thoại: bảng ẩn cột phụ.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Tên loại bản ghi trong các câu trên trang: "món", "tài khoản"…</summary>
    protected abstract string Noun { get; }

    // ---------------------------------------------------------------- Danh sách

    protected bool loading;
    protected bool refreshing;    // đang tải lại do bấm Làm mới
    protected string? loadError;
    protected string? message;    // kết quả lần lưu / xóa gần nhất
    protected int? selected;      // mã dòng đang chọn

    /// <summary>Tải dữ liệu của trang: khi mở trang, bấm Làm mới và sau mỗi lần lưu / xóa.</summary>
    protected abstract Task Load();

    protected override Task OnInitializedAsync() => Load();

    /// <summary>Chạy một lượt tải và báo lỗi. Lượt mới hủy lượt đang chạy, nên kết quả cũ không ghi đè kết quả mới.</summary>
    protected async Task LoadSafely(Func<CancellationToken, Task> action)
    {
        var previous = loadCts;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        loadCts = cts;
        previous?.Cancel();

        loading = true;
        loadError = null;

        try
        {
            await action(cts.Token);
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
                loading = false;
            }
        }
    }

    // ---------------------------------------------------------------- Bộ lọc

    protected string search = "";
    protected bool sorted;        // bảng đang sắp xếp theo một cột

    /// <summary>Số ô lọc đang dùng, không tính ô tìm kiếm.</summary>
    protected abstract int ActiveFilterCount { get; }

    protected virtual bool FiltersActive => ActiveFilterCount > 0 || search.Trim() != "" || sorted;

    protected virtual string RefreshTitle =>
        FiltersActive ? $"Làm mới và bỏ lọc, xem toàn bộ {Noun}" : $"Làm mới danh sách {Noun}";

    protected virtual string EmptyText =>
        loading ? "Đang tải dữ liệu…"
        : FiltersActive ? $"Không có {Noun} khớp bộ lọc."
        : $"Chưa có {Noun}.";

    /// <summary>Đưa ô tìm, ô lọc và sắp xếp về mặc định, bảng về trang 1.</summary>
    protected abstract Task ResetFilters();

    /// <summary>Nút Làm mới.</summary>
    protected async Task RefreshAll()
    {
        if (refreshing) return;

        refreshing = true;
        message = null;
        selected = null;   // còn dòng đang chọn thì bảng nhảy tới trang của dòng đó, không về trang 1

        try
        {
            await ResetFilters();
            await Load();
        }
        finally
        {
            refreshing = false;
        }
    }

    // ---------------------------------------------------------------- Hộp thoại

    /// <summary>Hộp đang mở: "form", "delete"… hoặc "" khi không mở hộp nào.</summary>
    protected string dialog = "";

    protected bool editing;       // hộp "form": true = Sửa, false = Thêm
    protected bool saving;
    protected bool dialogLoading; // hộp đang tải dữ liệu của nó
    protected string? error;      // lỗi trong hộp
    protected Modal? formModal;
    private string? formSnapshot;

    /// <summary>Form của hộp đang mở, null với hộp không nhập liệu.</summary>
    protected abstract object? FormState { get; }

    protected virtual string DialogTitle => $"{(dialog == "delete" ? "Xóa" : editing ? "Sửa" : "Thêm")} {Noun}";

    protected string SaveText => saving ? "Đang lưu…" : editing ? "Lưu thay đổi" : $"Thêm {Noun}";

    /// <summary>Có dữ liệu chưa lưu → hộp hỏi lại trước khi đóng.</summary>
    protected bool FormChanged => FormState is { } form && FormSnapshot.Changed(formSnapshot, form);

    /// <summary>Mở hộp <paramref name="name"/>; gán form của hộp trước khi gọi.</summary>
    protected void OpenDialog(string name)
    {
        HideDialog();
        dialogCts.Dispose();
        dialogCts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        dialogLoading = false;
        message = null;
        dialog = name;
        TakeSnapshot();
    }

    private void HideDialog()
    {
        dialogCts.Cancel();
        dialog = "";
        error = null;
    }

    protected void Close()
    {
        if (!saving) HideDialog();
    }

    /// <summary>Nút Hủy / Đóng trong hộp: cùng hỏi lại như Escape và ×.</summary>
    protected Task CancelDialog() => formModal?.RequestCloseAsync() ?? Task.CompletedTask;

    /// <summary>Ghi lại nội dung form làm mốc để biết người dùng đã sửa hay chưa.</summary>
    private void TakeSnapshot() => formSnapshot = FormSnapshot.Of(FormState);

    /// <summary>Điền dữ liệu vừa tải vào form mà không tính là người dùng đã sửa.</summary>
    protected void FillForm(Action fill)
    {
        bool untouched = !FormChanged;
        fill();
        if (untouched) TakeSnapshot();
    }

    /// <summary>Tải dữ liệu cho hộp đang mở, trả câu lỗi; null = xong, hoặc hộp đã đóng nên lệnh tải bị hủy.</summary>
    protected async Task<string?> LoadDialog(Func<CancellationToken, Task> action)
    {
        var ct = dialogCts.Token;
        dialogLoading = true;

        try
        {
            await action(ct);
            return null;
        }
        catch (Exception) when (ct.IsCancellationRequested)
        {
            return null;
        }
        catch (ApiException ex)
        {
            return ex.Message;
        }
        finally
        {
            if (!ct.IsCancellationRequested) dialogLoading = false;
        }
    }

    /// <summary>Bị hủy khi đóng hộp đang mở.</summary>
    protected CancellationToken DialogToken => dialogCts.Token;

    /// <summary>Tải lại dữ liệu phụ sau khi lưu lỗi; tải không được thì bỏ qua vì câu lỗi chính đã hiện.</summary>
    protected async Task TryLoad(Func<CancellationToken, Task> action)
    {
        try
        {
            await action(pageCts.Token);
        }
        catch (ApiException)
        {
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
    }

    /// <summary>Form không hợp lệ ở trình duyệt → bỏ lỗi của lần lưu trước.</summary>
    protected virtual void ClearError() => error = null;

    // ---------------------------------------------------------------- Lưu / xóa

    /// <summary>false → chặn mọi lệnh ghi của trang.</summary>
    protected virtual bool CanWrite => true;

    /// <summary>
    /// Gọi API ghi. Xong thì đóng hộp, hiện câu kết quả do <paramref name="action"/> trả về và tải lại danh sách;
    /// trả về null nghĩa là trang đã tự rời đi.
    /// </summary>
    protected async Task Execute(Func<Task<string?>> action)
    {
        if (saving || !CanWrite) return;

        saving = true;
        error = null;

        try
        {
            if (await action() is not { } result) return;

            HideDialog();
            message = result;
            await Load();
        }
        catch (ApiException ex)
        {
            await OnWriteError(ex);
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            saving = false;
        }
    }

    /// <summary>Backend từ chối lệnh ghi: mặc định hiện câu báo của máy chủ trong hộp.</summary>
    protected virtual Task OnWriteError(ApiException ex)
    {
        error = ex.Message;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        pageCts.Cancel();
        dialogCts.Dispose();
        pageCts.Dispose();
    }
}
