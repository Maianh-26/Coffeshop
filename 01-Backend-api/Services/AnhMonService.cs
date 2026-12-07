using CoffeeShop.Api.Common;

namespace CoffeeShop.Api.Services;

/// <summary>
/// Lưu ảnh món tải lên vào <c>wwwroot/images/mon</c> (Program.cs phục vụ thư mục này ở <c>/images/mon</c>).
/// Loại ảnh xác định theo mấy byte đầu của file (không tin tên / Content-Type máy khách gửi);
/// tên file = GUID nên không bao giờ trùng, không đè ảnh cũ.
/// </summary>
public class AnhMonService(IWebHostEnvironment env)
{
    public const long KichThuocToiDa = 2 * 1024 * 1024;
    public const string DuongDanUrl = "/images/mon";

    public static string ThuMuc(IHostEnvironment env) => Path.Combine(env.ContentRootPath, "wwwroot", "images", "mon");

    /// <returns>Đường dẫn để lưu vào TenMon.HinhAnh, vd "/images/mon/3f2a….jpg".</returns>
    public async Task<string> Luu(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw ApiException.BadRequest("Chưa chọn file ảnh");
        if (file.Length > KichThuocToiDa) throw ApiException.BadRequest("Ảnh tối đa 2 MB — chọn ảnh nhỏ hơn");

        var dau = new byte[12];
        int daDoc;
        await using (var doc = file.OpenReadStream())
            daDoc = await doc.ReadAtLeastAsync(dau, dau.Length, throwOnEndOfStream: false, ct);
        var duoi = DuoiTheoNoiDung(dau.AsSpan(0, daDoc))
                   ?? throw ApiException.BadRequest("File này không phải ảnh JPG, PNG hoặc WEBP hợp lệ (có thể bị hỏng). Chọn file khác.");

        var ten = $"{Guid.NewGuid():N}{duoi}";
        // Tạo lại thư mục nếu bị xóa khi server đang chạy (đã có thì không làm gì)
        var duongDan = Path.Combine(Directory.CreateDirectory(ThuMuc(env)).FullName, ten);
        try
        {
            await using var nguon = file.OpenReadStream();
            await using var dich = File.Create(duongDan);
            await nguon.CopyToAsync(dich, ct);
        }
        catch
        {
            File.Delete(duongDan); // không để lại file ghi dở
            throw;
        }
        return $"{DuongDanUrl}/{ten}";
    }

    /// <summary>Đuôi file theo chữ ký đầu file: JPEG FF D8 FF · PNG 89 50 4E 47 · WEBP "RIFF….WEBP"; khác → null.</summary>
    private static string? DuoiTheoNoiDung(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
