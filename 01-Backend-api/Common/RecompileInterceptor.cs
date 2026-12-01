using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Thêm <c>OPTION (RECOMPILE)</c> cho truy vấn được đánh dấu <c>.TagWith(RecompileInterceptor.Tag)</c>
/// (EF Core không có cách gắn query hint).
/// Dùng cho truy vấn mà cùng một câu SQL chạy với khoảng thời gian rất khác nhau (Hôm nay ↔ 1 năm): SQL Server giữ plan lập
/// cho lần chạy đầu và dùng lại cho mọi lần sau, plan của khoảng nhỏ chạy khoảng lớn chậm gấp ~5 lần (đo: đếm lịch sử kho
/// 1 năm 226 ms ↔ 1.250 ms). Lập plan riêng mỗi lần tốn vài ms. Chỉ dùng cho truy vấn đọc nặng, không cho đường nóng.
/// </summary>
public sealed class RecompileInterceptor : DbCommandInterceptor
{
    /// <summary>
    /// Dấu gắn bằng TagWith; EF ghi nó thành dòng chú thích "-- OPTION (RECOMPILE)" ở đầu câu SQL.
    /// Phải là TagWith ĐẦU TIÊN của truy vấn (tag khác đứng trước thì dấu không còn ở dòng đầu, hint không được thêm).
    /// </summary>
    public const string Tag = "OPTION (RECOMPILE)";

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        ThemRecompile(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ThemRecompile(command);
        return ValueTask.FromResult(result);
    }

    private static void ThemRecompile(DbCommand command)
    {
        if (command.CommandText.StartsWith("-- " + Tag, StringComparison.Ordinal))
            command.CommandText += Environment.NewLine + Tag;
    }
}
