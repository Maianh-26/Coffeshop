namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Danh sách đã lọc của một bảng, chỉ tính lại khi khóa (danh sách gốc + các ô lọc) đổi.
/// RadzenDataGrid coi mỗi danh sách mới là dữ liệu mới, nên giữa các lần vẽ phải đưa lại đúng danh sách cũ.
/// </summary>
public sealed class FilteredView<T>
{
    private object? key;
    private List<T> rows = [];

    public List<T> Get(object key, Func<IEnumerable<T>> build)
    {
        if (!Equals(key, this.key))
        {
            this.key = key;
            rows = build().ToList();
        }

        return rows;
    }
}
