using System.Data;
using CoffeeShop.Api.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Đặt trên lệnh ghi thực đơn, hàng kho, khuyến mãi: chạy lần lượt với nhau và với lệnh nhận đơn, để phần kiểm tra (còn đơn chưa xong,
/// trùng tên, trùng ngày khuyến mãi) còn đúng tới lúc lưu xong. Giữ khóa trên kết nối của request, từ trước khi đọc tới khi action
/// chạy xong. Action có đặt thuộc tính này không gọi <see cref="KhoaNhanDon.XepHangNhanDon"/> nữa.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class XepHangNhanDonAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        await db.Database.OpenConnectionAsync();   // giữ một kết nối: khóa thuộc về kết nối này
        try
        {
            await db.XepHangNhanDon("Session");
            try
            {
                await next();
            }
            finally
            {
                // Kết nối đã đứt thì SQL Server tự bỏ khóa
                if (db.Database.GetDbConnection().State == ConnectionState.Open)
                    await db.Database.ExecuteSqlRawAsync("EXEC sp_releaseapplock @Resource = N'NhanDon', @LockOwner = 'Session'");
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}

public static class KhoaNhanDon
{
    /// <summary>
    /// Nhận đơn lần lượt: đặt món / sửa món giữ khóa này từ lúc kiểm tồn tới khi transaction kết thúc, để hai máy đặt cùng lúc
    /// không cùng lấy phần hàng cuối. Gọi trong transaction, trước khi đọc tồn.
    /// Khóa riêng chứ không khóa dòng NguyenLieu: sp_BatDauPhaVaTruKho giữ DonHang rồi mới khóa NguyenLieu, còn kiểm tồn thì đọc
    /// DonHang — khóa NguyenLieu trước ở đây sẽ khóa chéo với thủ tục.
    /// <paramref name="chuKhoa"/> = "Session" chỉ dùng trong <see cref="XepHangNhanDonAttribute"/>: không cần transaction nhưng phải tự nhả.
    /// </summary>
    public static async Task XepHangNhanDon(this AppDbContext db, string chuKhoa = "Transaction")
    {
        try
        {
            await db.Database.ExecuteSqlAsync($"""
                DECLARE @KetQua INT;
                EXEC @KetQua = sp_getapplock @Resource = N'NhanDon', @LockMode = 'Exclusive', @LockOwner = {chuKhoa}, @LockTimeout = 5000;
                IF @KetQua < 0 THROW 50000, N'Quán đang nhận nhiều đơn cùng lúc, hãy thử lại', 1;
                """);
        }
        catch (SqlException ex) when (ex.Number == DbErrors.LoiNghiepVu)
        {
            throw ApiException.Conflict(ex.Message);
        }
    }
}
