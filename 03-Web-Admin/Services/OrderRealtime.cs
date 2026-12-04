using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Kết nối SignalR tới hub đơn hàng của backend (<c>hubs/don-hang</c>). Máy chủ chỉ rung chuông "đơn vừa đổi";
/// trang nghe <see cref="Bell"/> rồi tự tải lại qua REST, nên chuông có rơi thì lần tải định kỳ vẫn lấy đủ.
/// </summary>
/// <remarks>
/// Trang Đơn hàng tạo một bản khi mở và hủy khi rời trang; Components/NewOrderNotice giữ một bản khi đang ở các trang
/// khác (hủy khi vào trang Đơn hàng) — mỗi lúc chỉ một kết nối (không đăng ký DI: container WASM giữ mọi bản có Dispose
/// tới hết phiên, mỗi lần mở trang sẽ sót một kết nối). Xem docs/ke-hoach-dong-bo-thoi-gian-thuc.md mục 6.0.1.
/// </remarks>
public sealed class OrderRealtime : IAsyncDisposable
{
    // Tên sự kiện do backend gửi (Hubs/DonHangNotifier.cs)
    private const string NewOrderEvent = "ReceiveNewOrder";
    private static readonly string[] Events = [NewOrderEvent, "OrderPaymentConfirmed", "OrderUpdated"];

    // Nối lần đầu thất bại (máy chủ chưa chạy, mất mạng): thử lại thưa dần, tối đa 30 giây một lần
    private static readonly TimeSpan[] StartRetryDelays =
        [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)];

    private readonly HubConnection connection;
    private readonly ILogger<OrderRealtime> logger;
    private readonly CancellationTokenSource cts = new();

    /// <summary>Có chuông từ máy chủ (đơn mới / đã thu tiền / đơn đổi). Gọi ngoài luồng giao diện.</summary>
    public event Func<Task>? Bell;

    /// <summary>Khách vừa đặt đơn trên tablet (mã đơn). Gọi ngoài luồng giao diện.</summary>
    public event Func<int, Task>? TabletOrder;

    /// <summary>Trạng thái kết nối đổi (đã nối / đang nối lại).</summary>
    public event Func<Task>? StateChanged;

    /// <summary>Đang nhận chuông trực tiếp; false thì trang tự tải lại dày hơn để bù.</summary>
    public bool IsConnected => connection.State == HubConnectionState.Connected;

    public OrderRealtime(HttpClient http, AppState appState, ILogger<OrderRealtime> logger)
    {
        this.logger = logger;
        connection = new HubConnectionBuilder()
            .WithUrl(new Uri(http.BaseAddress!, "hubs/don-hang"), o =>
                // Trình duyệt không gắn header khi mở WebSocket → token đi qua ?access_token= (backend chỉ nhận ở hub)
                o.AccessTokenProvider = () => Task.FromResult(appState.Token))
            .WithAutomaticReconnect(new ForeverRetryPolicy())
            .Build();

        foreach (string name in Events)
        {
            connection.On<JsonElement>(name, async payload =>
            {
                await (Bell?.Invoke() ?? Task.CompletedTask);

                // "ReceiveNewOrder" mang { maDonHang, tuTablet } (Hubs/DonHangNotifier.cs)
                if (name == NewOrderEvent && TabletOrder is { } handler
                    && payload.ValueKind == JsonValueKind.Object
                    && payload.TryGetProperty("tuTablet", out var tuTablet) && tuTablet.ValueKind == JsonValueKind.True
                    && payload.TryGetProperty("maDonHang", out var ma) && ma.TryGetInt32(out int maDonHang))
                {
                    await handler(maDonHang);
                }
            });
        }

        connection.Reconnecting += _ => RaiseStateChanged();
        connection.Reconnected += async _ =>
        {
            await RaiseStateChanged();
            await (Bell?.Invoke() ?? Task.CompletedTask);   // có thể đã lỡ chuông lúc mất kết nối → tải lại ngay
        };
        connection.Closed += async error =>
        {
            await RaiseStateChanged();
            if (!cts.IsCancellationRequested) _ = StartLoopAsync();
        };
    }

    /// <summary>Bắt đầu nối (không chờ): thất bại thì tự thử lại cho tới khi được hoặc trang bị hủy.</summary>
    public void Start() => _ = StartLoopAsync();

    private async Task StartLoopAsync()
    {
        for (int attempt = 0; !cts.IsCancellationRequested; attempt++)
        {
            try
            {
                await connection.StartAsync(cts.Token);
                await RaiseStateChanged();
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Chưa nối được kênh đơn hàng trực tiếp: {Message}", ex.Message);
            }

            try
            {
                await Task.Delay(StartRetryDelays[Math.Min(attempt, StartRetryDelays.Length - 1)], cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private Task RaiseStateChanged() => StateChanged?.Invoke() ?? Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        cts.Cancel();
        Bell = null;
        TabletOrder = null;
        StateChanged = null;
        await connection.DisposeAsync();
        cts.Dispose();
    }

    /// <summary>Nối lại không bao giờ bỏ cuộc: ngay lập tức, rồi 2, 5, 10 giây, sau đó 30 giây một lần.</summary>
    private sealed class ForeverRetryPolicy : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext context) => context.PreviousRetryCount switch
        {
            0 => TimeSpan.Zero,
            1 => TimeSpan.FromSeconds(2),
            2 => TimeSpan.FromSeconds(5),
            3 => TimeSpan.FromSeconds(10),
            _ => TimeSpan.FromSeconds(30),
        };
    }
}
