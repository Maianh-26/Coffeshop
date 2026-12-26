using Microsoft.EntityFrameworkCore.Storage;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Chạy lại câu lệnh bị SQL Server chọn làm nạn nhân khóa chéo (deadlock, lỗi 1205) — gặp khi tải thực đơn / danh sách đơn
/// đúng lúc máy khác đang ghi đơn. SQL Server đã hủy trọn câu lệnh đó nên chạy lại là an toàn.
/// Đang trong transaction thì KHÔNG chạy lại: SQL Server đã hủy cả transaction, chạy lại riêng một câu là mất các câu trước
/// (ErrorHandlingMiddleware báo "thử lại"). Không dùng EnableRetryOnFailure vì nó cấm tự mở transaction như các service đang làm.
/// </summary>
public sealed class ThuLaiKhiKhoaCheo(ExecutionStrategyDependencies dependencies)
    : ExecutionStrategy(dependencies, maxRetryCount: 4, maxRetryDelay: TimeSpan.FromMilliseconds(300))
{
    /// <summary>Lớp gốc ném lỗi ở đây khi đang trong transaction tự mở; ở đây cho chạy, vì ShouldRetryOn đã không thử lại trong transaction.</summary>
    protected override void OnFirstExecution() => ExceptionsEncountered.Clear();

    protected override bool ShouldRetryOn(Exception exception) =>
        DbErrors.LaKhoaCheo(exception) && Dependencies.CurrentContext.Context.Database.CurrentTransaction is null;
}
