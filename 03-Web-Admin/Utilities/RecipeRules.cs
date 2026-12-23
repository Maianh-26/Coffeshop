using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Luật kiểm tra một công thức đang nhập (món-size hoặc topping) — khớp luật của backend
/// (01-Backend-api/Services/MenuService.KiemTraCongThuc): có ít nhất một dòng, định lượng là số nguyên &gt; 0, không trùng nguyên liệu,
/// chỉ dùng nguyên liệu pha chế còn sử dụng.
/// </summary>
public static class RecipeRules
{
    /// <summary>Định lượng tối đa backend nhận (Range của CongThucDongRequest.LuongSuDung).</summary>
    public const decimal MaxAmount = 99_999_999m;

    /// <summary>Câu báo lỗi đầu tiên của công thức, null = hợp lệ.</summary>
    public static string? Validate(IReadOnlyList<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients)
    {
        if (rows.Count == 0)
            return "Thêm ít nhất một nguyên liệu.";

        if (rows.Any(r => r.MaNguyenLieu == 0))
            return "Chọn nguyên liệu cho mọi dòng (hoặc xóa dòng trống).";

        if (rows.Any(r => r.LuongSuDung is null or <= 0m))
            return "Định lượng phải lớn hơn 0.";

        // Công thức ghi số nguyên gam / ml / cái (quy trình kho 3.10) — khớp backend
        if (rows.Any(r => r.LuongSuDung is { } l && l != decimal.Truncate(l)))
            return "Định lượng nhập số nguyên (gam, ml, cái…).";

        if (rows.Any(r => r.LuongSuDung > MaxAmount))
            return "Định lượng quá lớn.";

        if (rows.Select(r => r.MaNguyenLieu).Distinct().Count() != rows.Count)
            return "Mỗi nguyên liệu chỉ xuất hiện một lần.";

        var stopped = Names(rows.Where(r => IsStopped(r, ingredients)), ingredients);
        if (stopped.Count > 0)
            return $"Nguyên liệu đã ngừng sử dụng: {string.Join(", ", stopped)} — thay bằng nguyên liệu đang dùng.";

        var wrongKind = Names(rows.Where(r => IsWrongKind(r, ingredients)), ingredients);
        return wrongKind.Count > 0 ? $"{WrongKindMessage}: {string.Join(", ", wrongKind)}." : null;
    }

    /// <summary>Dòng đang chọn hàng không phải nguyên liệu pha chế (dữ liệu cũ trước khi phân loại kho).</summary>
    public static bool IsWrongKind(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        ingredients.Any(i => i.MaNguyenLieu == row.MaNguyenLieu && i.LoaiHang != LoaiHangKho.PhaChe);

    /// <summary>Câu báo khi chọn sai loại hàng (cùng nghĩa với lỗi 422 NGUYEN_LIEU_SAI_LOAI của backend).</summary>
    private const string WrongKindMessage = "Hàng bán sẵn không dùng làm nguyên liệu pha chế";

    /// <summary>Dòng đang chọn nguyên liệu đã ngừng sử dụng (đánh dấu ngay cạnh dòng).</summary>
    public static bool IsStopped(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        ingredients.Any(i => i.MaNguyenLieu == row.MaNguyenLieu && !i.DangSuDung);

    public static List<CongThucDongRequest> ToRequest(IEnumerable<RecipeRow> rows) =>
        rows.Select(r => new CongThucDongRequest { MaNguyenLieu = r.MaNguyenLieu, LuongSuDung = r.LuongSuDung }).ToList();

    public static List<RecipeRow> FromLines(IEnumerable<CongThucDong> lines) =>
        lines.Select(l => new RecipeRow { MaNguyenLieu = l.MaNguyenLieu, LuongSuDung = DinhDang.Gon(l.LuongSuDung) }).ToList();

    private static List<string> Names(IEnumerable<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients) =>
        rows.Select(r => ingredients.First(i => i.MaNguyenLieu == r.MaNguyenLieu).TenNguyenLieu)
            .Distinct()
            .ToList();
}
