using CoffeeShop.Admin.Models;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Kiểm tra công thức đang nhập của món — cùng luật với backend.</summary>
public static class RecipeRules
{
    /// <summary>
    /// Câu lỗi đầu tiên của công thức, null = hợp lệ. <paramref name="allowStopped"/>: món Ngừng bán được giữ nguyên liệu
    /// đã ngừng sử dụng, thay khi mở bán lại.
    /// </summary>
    public static string? Validate(IReadOnlyList<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients, bool allowStopped)
    {
        if (rows.Count == 0)
            return "Thêm ít nhất một nguyên liệu.";

        if (rows.Any(r => r.MaNguyenLieu == 0))
            return "Chọn nguyên liệu cho mọi dòng (hoặc xóa dòng trống).";

        if (rows.Any(r => r.LuongSuDung is null or <= 0))
            return "Định lượng phải lớn hơn 0.";

        if (rows.Any(r => r.LuongSuDung % 1 != 0))
            return "Định lượng nhập số nguyên (gam, ml, cái…).";

        if (rows.Any(r => r.LuongSuDung > DonViKho.LuongToiDa))
            return "Định lượng quá lớn.";

        if (rows.DistinctBy(r => r.MaNguyenLieu).Count() != rows.Count)
            return "Mỗi nguyên liệu chỉ xuất hiện một lần.";

        string stopped = Names(rows.Where(r => IsStopped(r, ingredients)), ingredients);
        if (stopped != "" && !allowStopped)
            return $"Nguyên liệu đã ngừng sử dụng: {stopped} — thay bằng nguyên liệu đang dùng.";

        string wrongKind = Names(rows.Where(r => IsWrongKind(r, ingredients)), ingredients);
        return wrongKind != "" ? $"Hàng bán sẵn không dùng làm nguyên liệu pha chế: {wrongKind}." : null;
    }

    /// <summary>Dòng đang chọn nguyên liệu đã ngừng sử dụng.</summary>
    public static bool IsStopped(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        Find(row, ingredients) is { DangSuDung: false };

    /// <summary>Dòng đang chọn hàng bán sẵn, không phải nguyên liệu pha chế.</summary>
    public static bool IsWrongKind(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        Find(row, ingredients) is { LoaiHang: not LoaiHangKho.PhaChe };

    public static List<CongThucDongRequest> ToRequest(IEnumerable<RecipeRow> rows) =>
        rows.Select(r => new CongThucDongRequest { MaNguyenLieu = r.MaNguyenLieu, LuongSuDung = r.LuongSuDung }).ToList();

    public static List<RecipeRow> FromLines(IEnumerable<CongThucDong> lines) =>
        lines.Select(l => new RecipeRow { MaNguyenLieu = l.MaNguyenLieu, LuongSuDung = DinhDang.Gon(l.LuongSuDung) }).ToList();

    private static NguyenLieu? Find(RecipeRow row, IReadOnlyCollection<NguyenLieu> ingredients) =>
        ingredients.FirstOrDefault(i => i.MaNguyenLieu == row.MaNguyenLieu);

    private static string Names(IEnumerable<RecipeRow> rows, IReadOnlyCollection<NguyenLieu> ingredients) =>
        string.Join(", ", rows.Select(r => Find(r, ingredients)!.TenNguyenLieu).Distinct());
}
