namespace CoffeeShop.Admin.Services;

/// <summary>
/// Mã các đơn Tablet đã báo ở trang khác (Components/NewOrderNotice), chờ trang Đơn hàng mở ra để đánh dấu "Mới".
/// </summary>
public sealed class UnseenTabletOrders
{
    private readonly List<int> ids = [];

    /// <summary>Cũ nhất trước.</summary>
    public IReadOnlyList<int> Ids => ids;

    public void Add(int maDonHang)
    {
        if (!ids.Contains(maDonHang)) ids.Add(maDonHang);
    }

    public List<int> TakeAll()
    {
        List<int> all = [.. ids];
        ids.Clear();
        return all;
    }
}
