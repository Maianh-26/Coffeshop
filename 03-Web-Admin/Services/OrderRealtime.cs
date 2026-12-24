using CoffeeShop.Admin.Services.Auth;
using Microsoft.AspNetCore.SignalR.Client;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Kết nối SignalR tới hub đơn hàng (<c>hubs/don-hang</c>). Máy chủ chỉ báo "có đơn vừa đổi", trang tự tải lại qua REST.
/// </summary>
/// <remarks>
/// Không đăng ký DI: trang Đơn hàng và Components/NewOrderNotice tự tạo khi mở, hủy khi đóng,
/// để mỗi lúc chỉ có một kết nối. Các sự kiện được gọi ngoài luồng giao diện.
/// </remarks>
public sealed class OrderRealtime : IAsyncDisposable
{
    private const string NewOrderEvent = "ReceiveNewOrder";

    // Thử nối lại: ngay lập tức, rồi 2, 5, 10 giây, sau đó 30 giây một lần, không bỏ cuộc
    private static readonly int[] RetrySeconds = [0, 2, 5, 10, 30];

    private readonly HubConnection connection;
    private readonly ILogger<OrderRealtime> logger;
    private readonly CancellationTokenSource cts = new();

    /// <summary>Có đơn mới / vừa thu tiền / vừa đổi.</summary>
    public event Func<Task>? Bell;

    /// <summary>Khách vừa đặt đơn trên tablet (mã đơn).</summary>
    public event Func<int, Task>? TabletOrder;

    /// <summary>Vừa nối được hoặc vừa mất kết nối.</summary>
    public event Func<Task>? StateChanged;

    public bool IsConnected => connection.State == HubConnectionState.Connected;

    public OrderRealtime(HttpClient http, AppState appState, ILogger<OrderRealtime> logger)
    {
        this.logger = logger;

        connection = new HubConnectionBuilder()
            .WithUrl(new Uri(http.BaseAddress!, "hubs/don-hang"), o =>
                o.AccessTokenProvider = () => Task.FromResult(appState.Session?.Token))
            .WithAutomaticReconnect(new RetryForever())
            .Build();

        foreach (string name in new[] { NewOrderEvent, "OrderPaymentConfirmed", "OrderUpdated" })
        {
            connection.On<OrderMessage>(name, async order =>
            {
                await RaiseAsync(Bell);
                if (name == NewOrderEvent && order.TuTablet && TabletOrder is { } handler) await handler(order.MaDonHang);
            });
        }

        connection.Reconnecting += _ => RaiseAsync(StateChanged);
        connection.Reconnected += async _ =>
        {
            await RaiseAsync(StateChanged);
            await RaiseAsync(Bell);   // có thể đã lỡ tin lúc mất kết nối
        };
        connection.Closed += async _ =>
        {
            await RaiseAsync(StateChanged);
            Start();
        };
    }

    /// <summary>Bắt đầu nối, không chờ kết quả.</summary>
    public void Start() => _ = ConnectAsync();

    private async Task ConnectAsync()
    {
        for (int attempt = 1; !cts.IsCancellationRequested; attempt++)
        {
            try
            {
                await connection.StartAsync(cts.Token);
                await RaiseAsync(StateChanged);
                return;
            }
            catch (Exception ex) when (!cts.IsCancellationRequested)
            {
                logger.LogWarning("Chưa nối được kênh đơn hàng trực tiếp: {Message}", ex.Message);
            }

            await Task.Delay(RetryDelay(attempt), cts.Token);
        }
    }

    private static TimeSpan RetryDelay(long attempt) =>
        TimeSpan.FromSeconds(RetrySeconds[Math.Min(attempt, RetrySeconds.Length - 1)]);

    private static Task RaiseAsync(Func<Task>? handler) => handler?.Invoke() ?? Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        cts.Cancel();
        Bell = null;
        TabletOrder = null;
        StateChanged = null;
        await connection.DisposeAsync();
        cts.Dispose();
    }

    /// <summary>Nội dung tin của hub; TuTablet chỉ có ở tin "đơn mới".</summary>
    private sealed record OrderMessage(int MaDonHang, bool TuTablet = false);

    private sealed class RetryForever : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext context) => RetryDelay(context.PreviousRetryCount);
    }
}
