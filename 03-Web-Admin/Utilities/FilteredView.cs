namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Danh sách đã lọc của một bảng, chỉ tính lại khi khóa đổi (danh sách gốc mới tải, ô tìm kiếm, ô lọc).
/// Bảng RadzenDataGrid coi mỗi tham chiếu Data mới là dữ liệu mới, nên trang phải đưa cùng một danh sách
/// qua các lần vẽ lại (bấm chọn dòng không được làm bảng tính lại / nhảy trang).
/// Khóa là một tuple: danh sách gốc so theo tham chiếu (trang luôn thay cả danh sách khi tải lại), chuỗi so theo giá trị.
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
