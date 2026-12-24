namespace CoffeeShop.Admin.Utilities;

/// <summary>Ảnh món: kiểm tra file tải lên và ghép đường dẫn để hiển thị (ảnh lưu trên máy chủ API).</summary>
public static class AnhMon
{
    /// <summary>2 MB, bằng giới hạn của backend.</summary>
    public const long KichThuocToiDa = 2 * 1024 * 1024;

    /// <summary>Giá trị <c>accept</c> của ô chọn file.</summary>
    public const string LoaiChapNhan = "image/jpeg,image/png,image/webp";

    /// <summary>Câu lỗi của file vừa chọn, null = hợp lệ.</summary>
    public static string? KiemTra(long kichThuoc, string? loai) =>
        !LoaiChapNhan.Split(',').Contains(loai, StringComparer.OrdinalIgnoreCase) ? "Chỉ chọn được ảnh JPG, PNG hoặc WEBP."
        : kichThuoc > KichThuocToiDa ? "Ảnh tối đa 2 MB — chọn ảnh nhỏ hơn."
        : null;

    /// <summary>
    /// Địa chỉ đặt vào &lt;img src&gt;: link http(s) giữ nguyên, đường dẫn "/images/mon/…" ghép với máy chủ API.
    /// </summary>
    public static string? Url(string? hinhAnh, Uri? gocApi)
    {
        if (string.IsNullOrWhiteSpace(hinhAnh)) return null;

        string path = hinhAnh.Trim();
        bool laLink = path.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                      || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        return laLink || gocApi is null
            ? path
            : $"{gocApi.GetLeftPart(UriPartial.Authority)}/{path.TrimStart('/')}";
    }
}
