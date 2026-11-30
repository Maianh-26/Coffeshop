using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Đưa focus vào phần tử mà không làm sập trang khi phần tử đã bị gỡ hoặc JS chưa sẵn sàng.</summary>
public static class ElementFocus
{
    /// <summary>Focus vào phần tử; bỏ qua nếu phần tử không còn trên màn hình (chưa vẽ / vừa bị gỡ).</summary>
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
}
