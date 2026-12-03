namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Ảnh món: luật chọn file tải lên và cách ghép đường dẫn để hiển thị.
/// Backend lưu ảnh tải lên dạng đường dẫn tương đối trên máy chủ API (vd "/images/mon/3f2a….jpg"),
/// nên web phải ghép với gốc máy chủ API (không phải địa chỉ của web admin) — giống cách tablet làm.
/// </summary>
public static class AnhMon
{
    /// <summary>Cỡ tối đa — trùng giới hạn của backend (POST api/v1/mon/anh).</summary>
    public const long KichThuocToiDa = 2 * 1024 * 1024;

    /// <summary>Giá trị <c>accept</c> của ô chọn file.</summary>
    public const string LoaiChapNhan = "image/jpeg,image/png,image/webp";

    private static readonly string[] Loai = ["image/jpeg", "image/png", "image/webp"];

    /// <summary>
    /// Dạng link ảnh hợp lệ cho ô "Link ảnh" — trùng luật backend (http(s)://… hoặc /images/…; rỗng = không có ảnh),
    /// chỉ nới thêm khoảng trắng hai đầu vì web cắt bỏ trước khi gửi.
    /// </summary>
    public const string MauLink = @"^\s*(https?://\S+|/images/\S+)?\s*$";

    /// <summary>Lỗi hiện dưới ô Link ảnh khi sai dạng — cùng câu với backend.</summary>
    public const string LoiLink = "Link ảnh phải bắt đầu bằng http://, https:// hoặc /images/.";

    /// <summary>Link rỗng hoặc đúng dạng <see cref="MauLink"/>.</summary>
    public static bool LinkHopLe(string? link) =>
        string.IsNullOrWhiteSpace(link) || System.Text.RegularExpressions.Regex.IsMatch(link, MauLink);

    /// <summary>Lỗi của file vừa chọn (kiểm tra sớm ở trình duyệt; backend kiểm tra lại theo nội dung file); null = hợp lệ.</summary>
    public static string? KiemTra(long kichThuoc, string? loai) =>
        !Loai.Contains(loai, StringComparer.OrdinalIgnoreCase) ? "Chỉ chọn được ảnh JPG, PNG hoặc WEBP."
        : kichThuoc > KichThuocToiDa ? "Ảnh tối đa 2 MB — chọn ảnh nhỏ hơn."
        : null;

    /// <summary>
    /// Đường dẫn để đặt vào &lt;img src&gt;: link http(s) giữ nguyên; đường dẫn tương đối ghép với gốc máy chủ API
    /// (bỏ phần đường dẫn của gốc, như tablet); rỗng → null.
    /// </summary>
    public static string? Url(string? hinhAnh, Uri? gocApi)
    {
        if (string.IsNullOrWhiteSpace(hinhAnh)) return null;

        string path = hinhAnh.Trim();
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || gocApi is null)
        {
            return path;
        }

        return $"{gocApi.GetLeftPart(UriPartial.Authority)}/{path.TrimStart('/')}";
    }
}
