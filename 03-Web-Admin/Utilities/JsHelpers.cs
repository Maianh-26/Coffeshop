using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Lời gọi JavaScript dùng ở nhiều nơi: đưa focus vào phần tử, âm báo đơn mới (wwwroot/js/app.js).</summary>
public static class JsHelpers
{
    /// <summary>Focus vào phần tử; bỏ qua nếu phần tử không còn trên màn hình (chưa vẽ / vừa bị gỡ) hoặc JS chưa sẵn sàng.</summary>
    public static async Task FocusSafelyAsync(this ElementReference element)
    {
        try
        {
            await element.FocusAsync();
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    // Âm báo đơn mới (trang Đơn hàng và Components/NewOrderNotice). Âm báo chỉ là tiện ích: nơi gọi tự bắt JSException
    // (trình duyệt chặn / còn app.js cũ trong bộ nhớ đệm).

    public static ValueTask PlayNewOrderSoundAsync(this IJSRuntime js) =>
        js.InvokeVoidAsync("appHelpers.playNewOrderSound");

    public static ValueTask<bool> IsNewOrderSoundMutedAsync(this IJSRuntime js) =>
        js.InvokeAsync<bool>("appHelpers.isNewOrderSoundMuted");

    public static ValueTask SetNewOrderSoundMutedAsync(this IJSRuntime js, bool muted) =>
        js.InvokeVoidAsync("appHelpers.setNewOrderSoundMuted", muted);
}
