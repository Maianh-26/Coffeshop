using CoffeeShop.Admin.Services;
using CoffeeShop.Admin.Utilities;
using Microsoft.AspNetCore.Components;

namespace CoffeeShop.Admin.Components;

/// <summary>
/// Khung chung của các trang quản lý Thêm · Sửa · Xóa (Món, Kho, Khuyến mãi, Tài khoản): tải danh sách, mở / đóng hộp thoại,
/// hỏi lại khi bỏ dữ liệu đang nhập, gọi API ghi và báo lỗi. Trang khai báo <c>@inherits CrudPage</c>, tự lo phần riêng:
/// <see cref="Load"/>, <see cref="FormState"/> và (nếu có) <see cref="CanWrite"/>, <see cref="OnWriteError"/>, <see cref="ClearError"/>.
/// </summary>
public abstract class CrudPage : ComponentBase, IDisposable
{
    /// <summary>Hủy mọi lệnh gọi API của trang khi rời trang.</summary>
    protected readonly CancellationTokenSource pageCts = new();

    protected bool loading;       // đang tải danh sách
    protected bool refreshing;    // đang tải lại do bấm nút Làm mới (biểu tượng xoay)
    protected bool saving;        // đang gọi API ghi (khóa nút trong hộp thoại)

    protected string? loadError;  // lỗi tải danh sách, hiện trên bảng
    protected string? message;    // kết quả lần ghi gần nhất, hiện trên bảng
    protected string? error;      // lỗi trong hộp thoại

    /// <summary>Hộp thoại đang mở; "" = không mở hộp nào.</summary>
    protected string dialog = "";

    /// <summary>Màn hình điện thoại (MainLayout): ẩn cột phụ của bảng.</summary>
    [CascadingParameter(Name = "Narrow")] public bool Narrow { get; set; }

    /// <summary>Độ rộng cột trên màn hình rộng; điện thoại để bảng tự chia (không tràn ngang).</summary>
    protected string? W(string width) => Narrow ? null : width;

    // ---------------------------------------------------------------- Tải danh sách

    /// <summary>Tải lại dữ liệu của trang (mở trang, Làm mới, sau khi lưu / xóa).</summary>
    protected abstract Task Load();

    /// <summary>Chạy một lượt tải: hiện trạng thái đang tải, lỗi ghi vào <see cref="loadError"/>.</summary>
    protected async Task LoadSafely(Func<Task> action)
    {
        loading = true;
        loadError = null;

        try
        {
            await action();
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

    /// <summary>Tải lại sau khi bấm Làm mới; đang có lượt tải khác thì không gọi API thêm lần nữa.</summary>
    protected async Task Reload()
    {
        if (refreshing || loading) return;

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

    // ---------------------------------------------------------------- Hộp thoại

    // Hỏi lại khi đóng form có thay đổi chưa lưu (Esc / × / Hủy — Components/Modal.HasChanges)
    protected Modal? formModal;
    protected string? formSnapshot;

    /// <summary>Nội dung đang sửa của hộp đang mở; hộp chỉ xem / xác nhận Xóa → null (đóng không hỏi).</summary>
    protected abstract object? FormState { get; }

    // FormState null (hộp Xóa) → không so với ảnh chụp còn lại của form mở trước đó
    protected bool FormChanged => FormState is { } form && FormSnapshot.Changed(formSnapshot, form);

    /// <summary>Chụp form lúc vừa mở / vừa tải xong: từ đây mới tính là "đã sửa".</summary>
    protected void TakeSnapshot() => formSnapshot = FormSnapshot.Of(FormState);

    /// <summary>Nút Hủy / Đóng trong hộp: đi qua Modal để cùng hỏi lại như Esc / ×.</summary>
    protected Task CancelDialog() => formModal?.RequestCloseAsync() ?? Task.CompletedTask;

    protected void Close()
    {
        if (saving) return;

        dialog = "";
        error = null;
    }

    /// <summary>Form không hợp lệ ở trình duyệt → bỏ lỗi máy chủ của lần lưu trước, chỉ còn lỗi dưới từng ô (CN-06).</summary>
    protected virtual void ClearError() => error = null;

    // ---------------------------------------------------------------- Lưu / xóa

    /// <summary>false → chặn mọi lệnh ghi của trang (backend cũng trả 403).</summary>
    protected virtual bool CanWrite => true;

    /// <summary>
    /// Gọi API ghi: khóa nút, báo lỗi trong hộp thoại; xong thì đóng hộp, hiện câu kết quả và tải lại danh sách.
    /// <paramref name="action"/> trả về câu kết quả, hoặc null khi trang tự rời đi (không đóng hộp, không tải lại).
    /// </summary>
    protected async Task Execute(Func<Task<string?>> action)
    {
        if (saving || !CanWrite) return;

        saving = true;
        error = null;

        try
        {
            if (await action() is not { } result) return;

            message = result;
            dialog = "";
            await Load();
        }
        catch (ApiException ex)
        {
            OnWriteError(ex);
        }
        catch (OperationCanceledException) when (pageCts.IsCancellationRequested)
        {
        }
        finally
        {
            saving = false;
        }
    }

    /// <summary>Lệnh ghi bị backend từ chối: mặc định hiện câu báo của máy chủ trong hộp thoại.</summary>
    protected virtual void OnWriteError(ApiException ex) => error = ex.Message;

    public virtual void Dispose()
    {
        pageCts.Cancel();
        pageCts.Dispose();
    }
}
