using Radzen.Blazor;

namespace CoffeeShop.Admin.Components;

/// <summary>
/// Cột của <see cref="DataTable{TItem}"/>: RadzenDataGridColumn tự xuống dòng khi chữ dài (mặc định của Radzen là cắt chữ bằng "…").
/// Kiểu dữ liệu (TItem) lấy theo bảng, không phải khai lại ở từng cột.
/// </summary>
public class DataColumn<TItem> : RadzenDataGridColumn<TItem> where TItem : notnull
{
    public DataColumn()
    {
        WhiteSpace = WhiteSpace.Wrap;
        HeaderWhiteSpace = WhiteSpace.Wrap;
    }
}
