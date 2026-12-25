using System.Globalization;
using System.Text;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Tìm kiếm không phân biệt dấu và hoa thường: "ca phe" khớp "Cà phê".
/// Tự đổi chữ có dấu bằng bảng vì string.Normalize phụ thuộc bộ dữ liệu ngôn ngữ (ICU) mà WebAssembly nạp.
/// </summary>
public static class SearchText
{
    private static readonly Dictionary<char, char> Plain =
        new (string CoDau, char KhongDau)[]
        {
            ("àáạảãâầấậẩẫăằắặẳẵ", 'a'),
            ("èéẹẻẽêềếệểễ", 'e'),
            ("ìíịỉĩ", 'i'),
            ("òóọỏõôồốộổỗơờớợởỡ", 'o'),
            ("ùúụủũưừứựửữ", 'u'),
            ("ỳýỵỷỹ", 'y'),
            ("đ", 'd')
        }
        .SelectMany(g => g.CoDau, (g, coDau) => (coDau, g.KhongDau))
        .ToDictionary(x => x.coDau, x => x.KhongDau);

    /// <summary>Chữ thường, bỏ dấu, gộp khoảng trắng, bỏ khoảng trắng hai đầu.</summary>
    public static string Fold(string? text)
    {
        var sb = new StringBuilder();

        foreach (char c in (text ?? "").ToLowerInvariant())
        {
            // Dấu rời của bộ gõ "Unicode tổ hợp": bỏ
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;

            if (!char.IsWhiteSpace(c)) sb.Append(Plain.GetValueOrDefault(c, c));
            else if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary><paramref name="text"/> có chứa chuỗi tìm (đã qua <see cref="Fold"/>) không; chuỗi rỗng khớp mọi thứ.</summary>
    public static bool Contains(string? text, string foldedTerm) =>
        foldedTerm == "" || Fold(text).Contains(foldedTerm, StringComparison.Ordinal);

    /// <summary>Mã số có chứa chuỗi tìm không.</summary>
    public static bool Contains(int id, string foldedTerm) =>
        id.ToString(CultureInfo.InvariantCulture).Contains(foldedTerm, StringComparison.Ordinal);
}
