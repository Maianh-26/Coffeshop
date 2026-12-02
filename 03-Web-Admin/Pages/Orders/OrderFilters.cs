using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Pages.Orders;

/// <summary>Khóa sắp xếp danh sách đơn gửi lên máy chủ (tham số <c>sapXep</c>).</summary>
public static class OrderSortKeys
{
    public const string None = "";          // mặc định: mới nhất trước
    public const string Id = "maDonHang";
    public const string Total = "tongTien";
}

/// <summary>Bảng đơn báo người dùng muốn xem trang <see cref="Page"/> (đếm từ 1) theo cột <see cref="SortKey"/>.</summary>
public sealed record OrderPageRequest(int Page, string SortKey, bool SortDesc);

/// <summary>
/// Bộ lọc, tìm kiếm và sắp xếp của danh sách đơn — trang giữ một bản; chỉ <see cref="OrderFilterBar"/> (ô nhập, ô chọn)
/// và trang được sửa trực tiếp các giá trị này, trang luôn tải lại danh sách sau khi thanh lọc báo đổi.
/// Thời gian: mốc chọn nhanh (Hôm nay — mặc định, 24 giờ / 7 / 30 ngày qua) hoặc tự chọn khoảng ngày, giống trang
/// Tổng quan (<see cref="DatePresets"/>). Mốc nhanh: <see cref="FromDate"/> tính lại mỗi lần tải, không có mốc kết thúc.
/// Chọn khoảng ngày: <see cref="FromDate"/> = 00:00 ngày bắt đầu, <see cref="ToDate"/> = ngày kết thúc (gửi tới hết
/// 23:59:59); <see cref="CustomFrom"/> / <see cref="CustomTo"/> là bản nháp trong 2 ô, chỉ áp dụng khi bấm Áp dụng.
/// </summary>
public sealed class OrderFilters
{
    /// <summary>Chuỗi chữ số dùng để lọc (mã đơn bắt đầu bằng / số nhận món bằng).</summary>
    public string Search { get; set; } = "";

    /// <summary>Nội dung đang hiện trong ô tìm kiếm (có thể tạm có chữ cái trước khi bị lọc bỏ).</summary>
    public string SearchText { get; set; } = "";

    /// <summary>Vừa gõ ký tự không phải số → hiện gợi ý "Chỉ nhập số".</summary>
    public bool SearchHint { get; set; }

    public string DatePreset { get; set; } = DatePresets.Default;      // lựa chọn đang hiện trong ô chọn
    public string AppliedPreset { get; set; } = DatePresets.Default;   // lựa chọn ĐANG ÁP DỤNG (Custom chỉ có hiệu lực sau Áp dụng)
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? CustomFrom { get; set; }
    public DateTime? CustomTo { get; set; }
    public string? DateError { get; set; }

    /// <summary>Trạng thái phục vụ, hoặc <see cref="TrangThaiPhucVus.CancelledFilter"/> = đã hủy; "" = tất cả.</summary>
    public string StatusFilter { get; set; } = "";

    /// <summary>PENDING / PAID; "" = tất cả.</summary>
    public string PaymentFilter { get; set; } = "";

    public string SortKey { get; set; } = OrderSortKeys.None;
    public bool SortDesc { get; set; }

    public int ActiveFilterCount =>
        (AppliedPreset != DatePresets.Default ? 1 : 0) + (StatusFilter != "" ? 1 : 0) + (PaymentFilter != "" ? 1 : 0);

    /// <summary>Đang lọc / tìm / sắp xếp khác mặc định → nút Làm mới đổi chữ gợi ý (bấm sẽ đưa về mặc định).</summary>
    public bool Active => Search.Length > 0 || ActiveFilterCount > 0 || SortKey != OrderSortKeys.None;

    /// <summary>Giá trị gửi lên máy chủ: "maDonHang" / "-maDonHang" / "tongTien" / "-tongTien"; null = mặc định.</summary>
    public string? SortParam => SortKey == OrderSortKeys.None ? null : (SortDesc ? "-" : "") + SortKey;

    /// <summary>Đang xem đúng danh sách đơn treo (đã bấm "Xem các đơn này") → không hiện lại thông báo.</summary>
    public bool ViewingStalePending =>
        PaymentFilter == TrangThaiDon.Pending && AppliedPreset == DatePresets.Custom
        && ToDate is { } to && to.Date < GioViet.Today;

    /// <summary>Bỏ mọi lọc, tìm kiếm, sắp xếp — về mặc định (Hôm nay, mới nhất trước).</summary>
    public void Reset()
    {
        ClearSearch();
        DatePreset = DatePresets.Default;
        AppliedPreset = DatePresets.Default;
        FromDate = null;
        ToDate = null;
        CustomFrom = null;
        CustomTo = null;
        DateError = null;
        SortKey = OrderSortKeys.None;
        SortDesc = false;
        StatusFilter = "";
        PaymentFilter = "";
    }

    /// <summary>Lọc đúng các đơn treo: chưa thu, tạo trong khoảng ngày <paramref name="from"/> → <paramref name="to"/>.</summary>
    public void ShowPendingBetween(DateTime from, DateTime to)
    {
        ClearSearch();
        StatusFilter = "";
        PaymentFilter = TrangThaiDon.Pending;
        DatePreset = DatePresets.Custom;
        AppliedPreset = DatePresets.Custom;
        CustomFrom = from;
        CustomTo = to;
        FromDate = from;
        ToDate = to;
        DateError = null;
    }

    private void ClearSearch()
    {
        Search = "";
        SearchText = "";
        SearchHint = false;
    }
}
