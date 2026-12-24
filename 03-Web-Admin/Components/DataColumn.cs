using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace CoffeeShop.Admin.Components;

/// <summary>
/// Loại dữ liệu của cột, quyết định độ rộng và căn lề — giống nhau ở mọi bảng.
/// Độ rộng nằm ở app.css mục 5 "Bảng danh sách" (biến --col-id, --col-name…).
/// </summary>
public enum ColumnKind
{
    Id,         // mã, số thứ tự
    Short,      // số nhận món
    Image,
    Name,       // tên (cột chính của bảng)
    Text,       // chữ ngắn: danh mục, vai trò, thanh toán
    Date,
    DateTime,
    Status,     // nhãn trạng thái
    Note,       // ghi chú dài
    Number,     // số lượng, phần trăm (căn phải)
    Money       // tiền (căn phải)
}

/// <summary>
/// Cột của <see cref="DataTable{TItem}"/>: trang chỉ khai <see cref="Kind"/>, không tự đặt độ rộng / căn lề.
/// Chữ dài tự xuống dòng (mặc định của Radzen là cắt chữ bằng "…").
/// Kiểu dữ liệu (TItem) lấy theo bảng, không phải khai lại ở từng cột.
/// </summary>
public class DataColumn<TItem> : RadzenDataGridColumn<TItem> where TItem : notnull
{
    [Parameter, EditorRequired] public ColumnKind Kind { get; set; }

    public DataColumn()
    {
        WhiteSpace = WhiteSpace.Wrap;
        HeaderWhiteSpace = WhiteSpace.Wrap;
    }

    protected override void OnParametersSet()
    {
        // --col-extra: phần rộng thêm của cột đầu và cột cuối (app.css)
        Width = $"calc(var(--col-{Kind.ToString().ToLowerInvariant()}) + var(--col-extra, 0px))";

        if (Kind is ColumnKind.Number or ColumnKind.Money)
        {
            TextAlign = TextAlign.Right;
            CssClass = "col-number";
            HeaderCssClass = Sortable ? "col-number-sort" : "col-number";
        }
    }
}
