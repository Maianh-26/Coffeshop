using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace CoffeeShop.Admin.Components;

/// <summary>Loại dữ liệu của cột. Mỗi loại có một độ rộng ở app.css mục 5 (--col-id, --col-name…).</summary>
public enum ColumnKind
{
    Id,
    Short,      // số nhận món
    Image,
    Name,       // cột chính của bảng
    Text,       // chữ ngắn: danh mục, vai trò, thanh toán
    Date,
    DateTime,
    Status,
    Note,       // ghi chú dài
    Number,     // căn phải
    Money       // căn phải
}

/// <summary>
/// Cột của <see cref="DataTable{TItem}"/>: trang chỉ khai <see cref="Kind"/>, độ rộng và căn lề giống nhau ở mọi bảng.
/// Chữ dài tự xuống dòng (Radzen mặc định cắt bằng "…").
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
        // --col-extra: phần rộng thêm của cột đầu và cột cuối
        Width = $"calc(var(--col-{Kind.ToString().ToLowerInvariant()}) + var(--col-extra, 0px))";

        if (Kind is ColumnKind.Number or ColumnKind.Money)
        {
            TextAlign = TextAlign.Right;
            CssClass = "col-number";
            HeaderCssClass = Sortable ? "col-number-sort" : "col-number";
        }
    }
}
