using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Lời gọi JavaScript dùng ở nhiều nơi (các hàm nằm trong wwwroot/js/app.js).</summary>
public static class JsHelpers
{
    /// <summary>Focus vào phần tử, bỏ qua nếu phần tử không còn trên màn hình.</summary>
    public static async Task FocusSafelyAsync(this ElementReference element)
    {
        try
        {
            await element.FocusAsync();
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
        }
    }

    /// <summary>Gọi một hàm phụ trợ (focus, cuộn, âm báo): lỗi thì bỏ qua, trang vẫn chạy bình thường.</summary>
    public static async Task TryInvokeAsync(this IJSRuntime js, string function, params object?[] args)
    {
        try
        {
            await js.InvokeVoidAsync(function, args);
        }
        catch (JSException)
        {
        }
    }

    public static Task PlayNewOrderSoundAsync(this IJSRuntime js) => js.TryInvokeAsync("appHelpers.playNewOrderSound");

    public static Task SetNewOrderSoundMutedAsync(this IJSRuntime js, bool muted) =>
        js.TryInvokeAsync("appHelpers.setNewOrderSoundMuted", muted);

    public static async Task<bool> IsNewOrderSoundMutedAsync(this IJSRuntime js)
    {
        try
        {
            return await js.InvokeAsync<bool>("appHelpers.isNewOrderSoundMuted");
        }
        catch (JSException)
        {
            return false;
        }
    }
}
