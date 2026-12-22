using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Âm báo đơn mới (wwwroot/js/app.js), dùng ở trang Đơn hàng và Components/NewOrderNotice. Âm báo chỉ là tiện ích:
/// nơi gọi tự bắt <see cref="JSException"/> (trình duyệt chặn / còn app.js cũ trong bộ nhớ đệm).
/// </summary>
public static class NewOrderSound
{
    public static ValueTask PlayNewOrderSoundAsync(this IJSRuntime js) =>
        js.InvokeVoidAsync("appHelpers.playNewOrderSound");

    public static ValueTask<bool> IsNewOrderSoundMutedAsync(this IJSRuntime js) =>
        js.InvokeAsync<bool>("appHelpers.isNewOrderSoundMuted");

    public static ValueTask SetNewOrderSoundMutedAsync(this IJSRuntime js, bool muted) =>
        js.InvokeVoidAsync("appHelpers.setNewOrderSoundMuted", muted);
}
