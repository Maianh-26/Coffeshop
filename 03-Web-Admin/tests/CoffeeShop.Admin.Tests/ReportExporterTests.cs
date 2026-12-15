using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Services;

namespace CoffeeShop.Admin.Tests;

/// <summary>
/// Nội dung file Excel của nút "Xuất Excel" (trang Tổng quan): đủ 3 trang, các dòng tổng khớp dữ liệu vào,
/// trang Tổng hợp trừ tiền hoàn theo luật chủ quán Q7 / P16 (doanh thu thuần = tiền đã thu − tiền hoàn).
/// </summary>
public class ReportExporterTests
{
    private static readonly ReportExporter.ThongTinQuan Shop = new("COFFEE SHOP", null, null);

    /// <summary>Một ô đã đọc lại từ file: chữ, số (giá trị tính sẵn) và công thức nếu có.</summary>
    private sealed record O(string? Text, decimal? Number, string? Formula);

    private static string ReadEntry(byte[] xlsx, string path)
    {
        using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
        var entry = zip.GetEntry(path) ?? throw new InvalidOperationException($"Thiếu {path}");
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    /// <summary>Đọc mọi ô của một trang tính thành bảng "A12" → ô.</summary>
    private static Dictionary<string, O> ReadSheet(byte[] xlsx, int index)
    {
        string xml = ReadEntry(xlsx, $"xl/worksheets/sheet{index}.xml");
        var cells = new Dictionary<string, O>();
        // Ô rỗng ghi dạng tự đóng <c r="B10" s="7"/> — phải nhận ra để không nuốt ô kế tiếp
        foreach (Match c in Regex.Matches(xml, """<c r="([A-Z]+\d+)"[^>]*?(?:/>|>(.*?)</c>)"""))
        {
            string body = c.Groups[2].Value;
            var formula = Regex.Match(body, "<f>(.*?)</f>");
            var value = Regex.Match(body, "<v>(.*?)</v>");
            var text = Regex.Match(body, "<t[^>]*>(.*?)</t>");
            cells[c.Groups[1].Value] = new O(
                text.Success ? WebUtility.HtmlDecode(text.Groups[1].Value) : null,
                value.Success ? decimal.Parse(value.Groups[1].Value, CultureInfo.InvariantCulture) : null,
                formula.Success ? WebUtility.HtmlDecode(formula.Groups[1].Value) : null);
        }
        return cells;
    }

    /// <summary>Số dòng của ô cột A (hoặc B) có đúng chữ <paramref name="label"/>.</summary>
    private static int RowOf(Dictionary<string, O> cells, string label) =>
        int.Parse(cells.Single(kv => kv.Value.Text == label && kv.Key[0] is 'A' or 'B').Key[1..], CultureInfo.InvariantCulture);

    private static BaoCaoXuat Data(DonViMoc unit = DonViMoc.Ngay) => new(
        new DateTime(2026, 12, 1, 0, 0, 0),
        new DateTime(2026, 12, 2, 23, 59, 59),
        new DateTime(2026, 12, 3, 8, 0, 0),
        new BaoCaoDoanhThu
        {
            // Đã thu 630.800 (tiền mặt 436.800 + chuyển khoản 194.000), hoàn 134.600 → thuần 496.200
            DoanhThu = 496_200,
            TienHoan = 134_600,
            SoDonDaThanhToan = 15,
            GiaTriDonTrungBinh = 42_053,
            SoDonChoThanhToan = 9,
            SoDonHuy = 6,
            SoDonHoanTien = 3,
            TheoPhuongThuc = new() { ["CASH"] = 436_800, ["QR_TRANSFER"] = 194_000 },
        },
        unit,
        [
            new DongBaoCao("01/12", "01/12/2026", 10, 400_000, new DateTime(2026, 12, 1)),
            new DongBaoCao("02/12", "02/12/2026", 5, 230_800, new DateTime(2026, 12, 2)),
        ],
        [
            new MonBanChay { MaTenMon = 1, TenMon = "Trà sữa", SoLuong = 4, DoanhThu = 156_000, DoanhThuTopping = 20_000, TongDoanhThu = 176_000 },
            new MonBanChay { MaTenMon = 2, TenMon = "Bạc xỉu", SoLuong = 3, DoanhThu = 102_600, DoanhThuTopping = 0, TongDoanhThu = 102_600 },
        ]);

    [Theory]
    [InlineData(DonViMoc.Gio, "Doanh thu theo giờ")]
    [InlineData(DonViMoc.Ngay, "Doanh thu theo ngày")]
    [InlineData(DonViMoc.Thang, "Doanh thu theo tháng")]
    public void Build_Co3TrangDungThuTu(DonViMoc unit, string timelineName)
    {
        string workbook = ReadEntry(ReportExporter.Build(Data(unit), Shop), "xl/workbook.xml");

        var names = Regex.Matches(workbook, """<sheet name="([^"]+)" """).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).ToList();
        Assert.Equal(["Tổng hợp", timelineName, "Món bán chạy"], names);
    }

    [Fact]
    public void TongHop_TongTienDaThuBangTongCacHinhThuc_ThuanBangDaThuTruHoan()
    {
        var cells = ReadSheet(ReportExporter.Build(Data(), Shop), 1);

        int cash = RowOf(cells, "Tiền mặt"), qr = RowOf(cells, "Chuyển khoản");
        int total = RowOf(cells, "Tổng tiền đã thu"), refund = RowOf(cells, "Trừ: tiền hoàn"), net = RowOf(cells, "Doanh thu thuần");

        Assert.Equal(436_800, cells[$"B{cash}"].Number);
        Assert.Equal(194_000, cells[$"B{qr}"].Number);
        Assert.Equal($"SUM(B{cash}:B{qr})", cells[$"B{total}"].Formula);
        Assert.Equal(630_800, cells[$"B{total}"].Number);
        Assert.Equal(134_600, cells[$"B{refund}"].Number);
        Assert.Equal($"B{total}-B{refund}", cells[$"B{net}"].Formula);
        Assert.Equal(496_200, cells[$"B{net}"].Number);
        // Tỷ trọng hình thức tính trên tiền đã thu (không trên doanh thu thuần) → cộng lại 100%
        Assert.Equal(1m, cells[$"C{cash}"].Number + cells[$"C{qr}"].Number);
    }

    [Fact]
    public void TongHop_LaiGop_ThieuGiaGhiChuaDuGia()
    {
        var data = Data();
        data.TongQuan.TienNguyenLieu = 120_000;
        data.TongQuan.TienXuatHuy = null;
        data.TongQuan.LaiGop = null;
        data.TongQuan.TienNhapHang = 300_000;
        var cells = ReadSheet(ReportExporter.Build(data, Shop), 1);

        Assert.Equal(120_000, cells[$"B{RowOf(cells, "Trừ: tiền nguyên liệu đã dùng")}"].Number);
        Assert.Equal(BaoCaoDoanhThu.ChuaDuGia, cells[$"B{RowOf(cells, "Trừ: tiền hàng xuất hủy")}"].Text);
        Assert.Equal(BaoCaoDoanhThu.ChuaDuGia, cells[$"B{RowOf(cells, "Lãi gộp")}"].Text);
        Assert.Equal(300_000, cells[$"B{RowOf(cells, "Tiền nhập hàng")}"].Number);
    }

    [Fact]
    public void TheoMoc_DongTongBangTongCacMoc()
    {
        var cells = ReadSheet(ReportExporter.Build(Data(DonViMoc.Ngay), Shop), 2);

        int total = RowOf(cells, "Tổng");
        // Theo ngày: Ngày · Thứ · Số đơn (C) · Tiền đã thu (D) · Trung bình / đơn (E)
        Assert.Equal("Tiền đã thu", cells[$"D{total - 3}"].Text);   // tiêu đề cột ngay trên 2 dòng mốc
        Assert.Equal(15, cells[$"C{total}"].Number);
        Assert.Equal(630_800, cells[$"D{total}"].Number);
        Assert.Equal($"SUM(D{total - 2}:D{total - 1})", cells[$"D{total}"].Formula);
        Assert.Equal(42_053, cells[$"E{total}"].Number);   // 630.800 / 15 = 42.053,33 → làm tròn đồng
    }

    [Fact]
    public void TheoMoc_KyKhongCoDoanhThu_ChiGhiMotCau()
    {
        var data = Data(DonViMoc.Gio) with
        {
            TheoMoc = Enumerable.Range(0, 24)
                .Select(h => new DongBaoCao($"{h:00}:00", "", 0, 0, new DateTime(2026, 1, 1, h, 0, 0)))
                .ToList(),
        };
        var cells = ReadSheet(ReportExporter.Build(data, Shop), 2);

        RowOf(cells, "Không có doanh thu trong kỳ báo cáo");
        Assert.DoesNotContain(cells.Values, c => c.Text == "Tổng");
        Assert.DoesNotContain(cells.Values, c => c.Formula is not null);
    }

    [Fact]
    public void TheoMoc_CoDon0Dong_VanGhiDuDong()
    {
        // Đơn 0 đ (khuyến mãi 100%) vẫn là có đơn: giữ đủ dòng và dòng Tổng, không ghi câu "không có doanh thu"
        var data = Data(DonViMoc.Ngay) with
        {
            TheoMoc =
            [
                new DongBaoCao("01/12", "01/12/2026", 2, 0, new DateTime(2026, 12, 1)),
                new DongBaoCao("02/12", "02/12/2026", 0, 0, new DateTime(2026, 12, 2)),
            ],
        };
        var cells = ReadSheet(ReportExporter.Build(data, Shop), 2);

        Assert.Equal(2, cells[$"C{RowOf(cells, "Tổng")}"].Number);
        Assert.DoesNotContain(cells.Values, c => c.Text == "Không có doanh thu trong kỳ báo cáo");
    }

    [Fact]
    public void MonBanChay_DongTongBangTongCacMon_TyTrongTrenTienDaThu()
    {
        var cells = ReadSheet(ReportExporter.Build(Data(), Shop), 3);

        int total = RowOf(cells, "Tổng 2 món");
        int first = RowOf(cells, "Trà sữa");
        Assert.Equal(7, cells[$"C{total}"].Number);
        Assert.Equal(20_000, cells[$"E{total}"].Number);
        Assert.Equal(278_600, cells[$"F{total}"].Number);
        Assert.Equal(Math.Round(176_000m / 630_800m, 4), cells[$"G{first}"].Number);
    }
}
