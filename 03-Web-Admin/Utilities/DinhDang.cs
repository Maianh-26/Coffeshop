using System.Globalization;

namespace CoffeeShop.Admin.Utilities;

/// <summary>Định dạng tiền / số kiểu Việt Nam (mọi trang gọi thẳng <c>Money(…)</c> nhờ using static).</summary>
public static class DinhDang
{
    public static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>"29.000 đ"</summary>
    public static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    /// <summary>
    /// Bỏ số 0 thừa sau dấu thập phân (500.00 → 500) để ô nhập hiện gọn; chia cho 1 có 30 chữ số 0 là cách làm sẵn của decimal.
    /// </summary>
    public static decimal Gon(decimal so) => so / 1.000000000000000000000000000000m;
}

/// <summary>
/// Đọc số tiền thành chữ cho dòng "Bằng chữ" trên hóa đơn: 1250500 → "Một triệu hai trăm năm mươi nghìn năm trăm đồng".
/// </summary>
public static class DocSoTien
{
    private const long MotTy = 1_000_000_000;

    private static readonly string[] ChuSo = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];

    public static string Doc(decimal soTien)
    {
        decimal lamTron = Math.Round(soTien, MidpointRounding.AwayFromZero);
        if (lamTron == 0) return "Không đồng";

        long so = (long)Math.Min(Math.Abs(lamTron), long.MaxValue);
        string chu = (lamTron < 0 ? "âm " : "") + DocSo(so, docDu: false) + " đồng";

        return char.ToUpper(chu[0]) + chu[1..];
    }

    /// <param name="docDu">true khi đứng sau một phần lớn hơn → đọc đủ "không trăm", "linh".</param>
    private static string DocSo(long so, bool docDu)
    {
        var phan = new List<string>();

        // Phần tỷ đọc như một số riêng rồi thêm "tỷ"
        long ty = so / MotTy, duoiTy = so % MotTy;
        if (ty > 0) phan.Add(DocSo(ty, docDu) + " tỷ");

        // Phần dưới tỷ chia ba nhóm: triệu, nghìn, đơn vị
        (long GiaTri, string Hang)[] cacNhom =
            [(duoiTy / 1_000_000, " triệu"), (duoiTy / 1_000 % 1_000, " nghìn"), (duoiTy % 1_000, "")];

        foreach (var (giaTri, hang) in cacNhom)
        {
            if (giaTri > 0) phan.Add(DocNhom((int)giaTri, docDu || phan.Count > 0) + hang);
        }

        return string.Join(" ", phan);
    }

    /// <summary>Đọc một nhóm ba chữ số (1–999).</summary>
    private static string DocNhom(int n, bool docDu)
    {
        int tram = n / 100, chuc = n / 10 % 10, donVi = n % 10;
        var tu = new List<string>();

        if (tram > 0 || docDu) tu.Add(ChuSo[tram] + " trăm");

        if (chuc > 1) tu.Add(ChuSo[chuc] + " mươi");
        else if (chuc == 1) tu.Add("mười");
        else if (donVi > 0 && tu.Count > 0) tu.Add("linh");

        if (donVi > 0)
        {
            tu.Add(donVi switch
            {
                1 when chuc > 1 => "mốt",
                4 when chuc > 1 => "tư",
                5 when chuc > 0 => "lăm",
                _ => ChuSo[donVi]
            });
        }

        return string.Join(" ", tu);
    }
}
