using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Chống ghi hai lần khi mất phản hồi: máy chủ đã lưu nhưng client không nhận được trả lời nên bấm gửi lại.
/// Client sinh một mã cho mỗi lần đặt món / mỗi phiếu kho, gửi ở header <c>Idempotency-Key</c> và giữ nguyên khi gửi lại:
///  - mã đã lưu thành công, nội dung như cũ → trả lại đúng kết quả lần đầu, không ghi thêm,
///  - mã đã lưu thành công, nội dung khác → 409, để người dùng biết lần trước đã lưu,
///  - lần đầu đang chạy → chờ nó xong; lần đầu lỗi → không nhớ gì, lần gửi lại chạy như mới.
/// Không gửi header thì chạy như bình thường. Mã nhớ trong bộ nhớ của máy chủ: khởi động lại API là quên.
/// Dùng cho lệnh ghi mà lưu hai lần vẫn hợp lệ (tạo đơn, nhập kho, xuất hủy); lệnh khác đã bị chặn bởi tên trùng / trạng thái đơn.
/// </summary>
public sealed class ChongGuiLap(IMemoryCache cache) : IAsyncActionFilter
{
    public const string Header = "Idempotency-Key";
    private const int DaiToiDa = 64;
    private static readonly TimeSpan NhoTrong = TimeSpan.FromHours(24);

    private readonly ConcurrentDictionary<string, Task> dangChay = new();

    private sealed record DaLuu(string DauVan, int Status, object? NoiDung);

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var ma = http.Request.Headers[Header].ToString();
        if (ma.Length == 0)
        {
            await next();
            return;
        }
        if (ma.Length > DaiToiDa) throw ApiException.BadRequest($"{Header} tối đa {DaiToiDa} ký tự");

        // Kèm đường dẫn (có mã nguyên liệu) và người gửi: không ai lấy được kết quả của người khác bằng mã trùng
        var khoa = $"{nameof(ChongGuiLap)}|{http.Request.Path}|{http.User.MaNguoiDung()}|{ma}";
        var dauVan = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(context.ActionArguments)));

        while (true)
        {
            if (cache.TryGetValue(khoa, out DaLuu? cu) && cu is not null)
            {
                if (cu.DauVan != dauVan)
                    throw ApiException.Conflict("Lần gửi trước đã lưu thành công. Đóng hộp này và xem lại dữ liệu trước khi gửi tiếp.");
                context.Result = new ObjectResult(cu.NoiDung) { StatusCode = cu.Status };
                return;
            }

            var xong = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if (!dangChay.TryAdd(khoa, xong.Task))
            {
                if (dangChay.TryGetValue(khoa, out var lanTruoc)) await lanTruoc;
                continue;
            }
            try
            {
                // Lần trước có thể vừa xong giữa lúc đọc bộ nhớ và lúc giành lượt
                if (cache.TryGetValue(khoa, out DaLuu? _)) continue;

                var kq = await next();
                if (kq.Exception is null && kq.Result is ObjectResult { StatusCode: null or >= 200 and < 300 } ok)
                    cache.Set(khoa, new DaLuu(dauVan, ok.StatusCode ?? StatusCodes.Status200OK, ok.Value), NhoTrong);
                return;
            }
            finally
            {
                dangChay.TryRemove(khoa, out _);
                xong.SetResult();
            }
        }
    }
}
