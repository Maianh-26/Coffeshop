namespace CoffeeShop.Admin.Services;

/// <summary>
/// Mã các đơn Tablet được báo khi đang ở trang khác (Components/NewOrderNotice) mà chưa mở trang Đơn hàng.
/// Trang Đơn hàng lấy hết khi mở để các đơn này vẫn hiện thông báo đầu trang và nhãn "Mới" (lần tải đầu của trang
/// không tự coi đơn có sẵn là mới). Chỉ giữ mã đơn, không giữ kết nối.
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

    /// <summary>Lấy ra và xóa hết (trang Đơn hàng gọi khi mở).</summary>
    public List<int> TakeAll()
    {
        var all = ids.ToList();
        ids.Clear();
        return all;
    }
}
