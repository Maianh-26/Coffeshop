using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Luật kiểm tra một công thức đang nhập (món-size hoặc topping) — khớp luật của backend
/// (MenuService.KiemTraCongThuc): định lượng &gt; 0, không trùng nguyên liệu, không dùng nguyên liệu đã ngừng sử dụng.
/// Món bắt buộc có ít nhất một dòng; topping thì không (chủ quán chốt 28/11).
/// </summary>
public static class RecipeRules
{
    /// <summary>Định lượng tối đa backend nhận (Range của CongThucDongRequest.LuongSuDung).</summary>
    public const decimal MaxAmount = 99_999_999m;

    /// <summary>Câu báo lỗi đầu tiên của công thức, null = hợp lệ.</summary>
    public static string? Validate(IReadOnlyList<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients, bool required)
    {
        if (required && rows.Count == 0)
            return "Thêm ít nhất một nguyên liệu.";

        if (rows.Any(r => r.MaNguyenLieu == 0))
            return "Chọn nguyên liệu cho mọi dòng (hoặc xóa dòng trống).";

        if (rows.Any(r => r.LuongSuDung is null or < 0.01m))
            return "Định lượng phải lớn hơn 0.";

        if (rows.Any(r => r.LuongSuDung > MaxAmount))
            return "Định lượng quá lớn.";

        if (rows.Select(r => r.MaNguyenLieu).Distinct().Count() != rows.Count)
            return "Mỗi nguyên liệu chỉ xuất hiện một lần.";

        var stopped = StoppedNames(rows, ingredients);
        return stopped.Count > 0
            ? $"Nguyên liệu đã ngừng sử dụng: {string.Join(", ", stopped)} — thay bằng nguyên liệu đang dùng."
            : null;
    }

    /// <summary>Dòng đang chọn nguyên liệu đã ngừng sử dụng (đánh dấu ngay cạnh dòng).</summary>
    public static bool IsStopped(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        ingredients.Any(i => i.MaNguyenLieu == row.MaNguyenLieu && !i.DangSuDung);

    public static List<CongThucDongRequest> ToRequest(IEnumerable<RecipeRow> rows) =>
        rows.Select(r => new CongThucDongRequest { MaNguyenLieu = r.MaNguyenLieu, LuongSuDung = r.LuongSuDung }).ToList();

    public static List<RecipeRow> FromLines(IEnumerable<CongThucDong> lines) =>
        lines.Select(l => new RecipeRow { MaNguyenLieu = l.MaNguyenLieu, LuongSuDung = SoGon.Gon(l.LuongSuDung) }).ToList();

    private static List<string> StoppedNames(IEnumerable<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients) =>
        rows.Where(r => IsStopped(r, ingredients))
            .Select(r => ingredients.First(i => i.MaNguyenLieu == r.MaNguyenLieu).TenNguyenLieu)
            .Distinct()
            .ToList();
}
