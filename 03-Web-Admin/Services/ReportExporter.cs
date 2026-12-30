using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;
using Microsoft.JSInterop;
using static CoffeeShop.Admin.Utilities.DinhDang;
using static CoffeeShop.Admin.Utilities.XlsxCell;

namespace CoffeeShop.Admin.Services;

/// <summary>
/// Xuất báo cáo của trang Tổng quan ra file Excel gồm 3 trang tính: Tổng hợp · Doanh thu theo giờ / ngày / tháng · Món bán chạy.
/// </summary>
public class ReportExporter(IJSRuntime js, ThongTinQuan shop)
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Dựng file rồi tải về máy.</summary>
    public async Task ExportExcelAsync(BaoCaoXuat data)
    {
        var book = new XlsxWriter();
        SummarySheet(book.AddSheet("Tổng hợp"), data);
        TimelineSheet(book.AddSheet($"Doanh thu theo {UnitName(data.DonVi)}"), data);
        DishesSheet(book.AddSheet("Món bán chạy"), data);

        string period = data.TuLuc.Date == data.DenLuc.Date
            ? $"{data.TuLuc:yyyyMMdd}"
            : $"{data.TuLuc:yyyyMMdd}-{data.DenLuc:yyyyMMdd}";

        await js.InvokeVoidAsync("appHelpers.downloadFile", $"BaoCaoDoanhThu_{period}.xlsx", book.ToBytes(), XlsxMime);
    }

    private static string UnitName(DonViMoc unit) => unit switch
    {
        DonViMoc.Gio => "giờ",
        DonViMoc.Thang => "tháng",
        _ => "ngày"
    };

    /// <summary>Phần đầu mỗi trang tính: tên quán, liên hệ, tiêu đề, kỳ báo cáo, ngày lập.</summary>
    private void Heading(XlsxSheet sheet, string title, BaoCaoXuat data, int columns)
    {
        string contact = string.Join(" · ", new[] { shop.DiaChi, shop.DienThoai is { Length: > 0 } phone ? "ĐT: " + phone : null }
            .Where(x => !string.IsNullOrWhiteSpace(x)));

        sheet.TextRow(shop.Ten, XlsxStyle.Section, columns);
        if (contact != "") sheet.TextRow(contact, XlsxStyle.Note, columns);
        sheet.Row();
        sheet.TextRow(title, XlsxStyle.Title, columns);
        sheet.TextRow($"Kỳ báo cáo: từ {data.TuLuc:HH:mm dd/MM/yyyy} đến {data.DenLuc:HH:mm dd/MM/yyyy}", XlsxStyle.Default, columns);
        sheet.TextRow($"Ngày lập: {data.XuatLuc:HH:mm dd/MM/yyyy}", XlsxStyle.Note, columns);
        sheet.Row();
    }

    private static void HeaderRow(XlsxSheet sheet, params string[] titles) =>
        sheet.Row(titles.Select(t => Str(t, XlsxStyle.Header)).ToArray());

    private static decimal Share(decimal part, decimal total) =>
        total == 0 ? 0 : Math.Round(part / total, 4, MidpointRounding.AwayFromZero);

    /// <summary>Trung bình một đơn, làm tròn tới đồng giống hàm ROUND của Excel.</summary>
    private static decimal PerOrder(decimal revenue, int orders) =>
        orders == 0 ? 0 : Math.Round(revenue / orders, 0, MidpointRounding.AwayFromZero);

    // ---- Trang 1: Tổng hợp ----

    private void SummarySheet(XlsxSheet sheet, BaoCaoXuat data)
    {
        var r = data.TongQuan;

        sheet.Widths(34, 20, 14);
        Heading(sheet, "BÁO CÁO DOANH THU", data, 3);

        sheet.Row(Str("1. DOANH THU", XlsxStyle.Section));
        HeaderRow(sheet, "Khoản mục", "Số tiền", "Tỷ trọng");

        // Tiền mặt, chuyển khoản, rồi hình thức khác nếu có
        string[] known = [PhuongThucThanhToans.Cash, PhuongThucThanhToans.QrTransfer];
        string[] methods = [.. known, .. r.TheoPhuongThuc.Keys.Except(known).Order()];

        int first = sheet.RowCount + 1;
        int total = first + methods.Length;

        foreach (string method in methods)
        {
            decimal amount = r.TheoPhuongThuc.GetValueOrDefault(method);
            string share = $"IF($B${total}=0,0,B{sheet.RowCount + 1}/$B${total})";

            sheet.Row(Str(PhuongThucThanhToans.Label(method)), Num(amount, XlsxStyle.Money),
                Calc(share, Share(amount, r.TienDaThu), XlsxStyle.Percent));
        }

        sheet.Row(Str("Tổng tiền đã thu", XlsxStyle.TotalText),
            Sum($"B{first}:B{total - 1}", r.TienDaThu, XlsxStyle.TotalMoney),
            Calc($"IF($B${total}=0,0,1)", r.TienDaThu == 0 ? 0 : 1, XlsxStyle.TotalPercent));
        sheet.Row(Str("Trừ: tiền hoàn"), Num(r.TienHoan, XlsxStyle.Money), Empty());
        sheet.Row(Str("Doanh thu thuần", XlsxStyle.TotalText),
            Calc($"B{total}-B{total + 1}", r.DoanhThu, XlsxStyle.TotalMoney), Empty(XlsxStyle.TotalText));
        sheet.Row(Str("Giá trị trung bình / đơn"), Num(r.GiaTriDonTrungBinh, XlsxStyle.Money), Empty());
        sheet.Row();

        sheet.Row(Str("2. LỢI NHUẬN GỘP", XlsxStyle.Section));
        HeaderRow(sheet, "Khoản mục", "Số tiền");
        int used = sheet.RowCount + 1;
        sheet.Row(Str("Nguyên liệu đã dùng"), StockMoney(r.TienNguyenLieu));
        sheet.Row(Str("Hàng xuất hủy"), StockMoney(r.TienXuatHuy));
        sheet.Row(Str("Giá vốn", XlsxStyle.TotalText), StockTotal($"B{used}+B{used + 1}", r.GiaVon));
        sheet.Row(Str("Doanh thu thuần"), Calc($"B{total + 2}", r.DoanhThu, XlsxStyle.Money));
        sheet.Row(Str("Lợi nhuận gộp", XlsxStyle.TotalText), StockTotal($"B{used + 3}-B{used + 2}", r.LoiNhuanGop));
        sheet.Row();

        sheet.Row(Str("3. NHẬP HÀNG", XlsxStyle.Section));
        HeaderRow(sheet, "Khoản mục", "Số tiền");
        sheet.Row(Str("Tổng tiền nhập"), StockMoney(r.TienNhapHang));
        sheet.Row();

        sheet.Row(Str("4. ĐƠN HÀNG", XlsxStyle.Section));
        HeaderRow(sheet, "Chỉ tiêu", "Số đơn");
        sheet.Row(Str("Đơn đã thanh toán"), Num(r.SoDonDaThanhToan));
        sheet.Row(Str("Đơn chờ thanh toán (tạo trong kỳ)"), Num(r.SoDonChoThanhToan));
        sheet.Row(Str("Đơn đã hủy (tạo trong kỳ)"), Num(r.SoDonHuy));
        sheet.Row(Str("Đơn hoàn tiền trong kỳ"), Num(r.SoDonHoanTien));
    }

    /// <summary>Tiền kho; thiếu giá nhập thì ghi chữ thay vì 0.</summary>
    private static XlsxCell StockMoney(decimal? amount) =>
        amount is { } value ? Num(value, XlsxStyle.Money) : Str(BaoCaoDoanhThu.ThieuGiaNhap);

    /// <summary>Dòng cộng / trừ tiền kho; thiếu giá nhập thì ghi chữ, không đặt công thức.</summary>
    private static XlsxCell StockTotal(string formula, decimal? amount) =>
        amount is { } value ? Calc(formula, value, XlsxStyle.TotalMoney) : Str(BaoCaoDoanhThu.ThieuGiaNhap, XlsxStyle.TotalText);

    // ---- Trang 2: Doanh thu theo giờ / ngày / tháng ----

    private void TimelineSheet(XlsxSheet sheet, BaoCaoXuat data)
    {
        // Báo cáo theo tháng không có cột thứ hai (khung giờ / thứ), nên cột số đơn và cột tiền lùi một cột
        bool monthly = data.DonVi == DonViMoc.Thang;
        bool hourly = data.DonVi == DonViMoc.Gio;
        var (countCol, moneyCol) = monthly ? ("B", "C") : ("C", "D");

        sheet.Widths(monthly ? [14, 10, 20, 18] : [14, 15, 10, 20, 18]);
        Heading(sheet, $"DOANH THU THEO {UnitName(data.DonVi).ToUpper(Vi)}", data, monthly ? 4 : 5);
        HeaderRow(sheet, monthly
            ? ["Tháng", "Số đơn", "Tiền đã thu", "Trung bình / đơn"]
            : ["Ngày", hourly ? "Khung giờ" : "Thứ", "Số đơn", "Tiền đã thu", "Trung bình / đơn"]);
        sheet.FreezeRows();

        if (data.TheoMoc.All(p => p.SoDon == 0 && p.DoanhThu == 0))
        {
            sheet.Row(Str("Không có doanh thu trong kỳ báo cáo"));
            return;
        }

        int first = sheet.RowCount + 1;

        foreach (var p in data.TheoMoc)
        {
            int row = sheet.RowCount + 1;
            string second = hourly
                ? $"{p.BatDau:HH:mm} – {p.BatDau.AddHours(1):HH:mm}"
                : Vi.DateTimeFormat.GetDayName(p.BatDau.DayOfWeek);

            sheet.Row([
                Day(p.BatDau, monthly ? XlsxStyle.Month : XlsxStyle.Date),
                .. monthly ? Array.Empty<XlsxCell>() : [Str(second)],
                Num(p.SoDon),
                Num(p.DoanhThu, XlsxStyle.Money),
                Calc($"IF({countCol}{row}=0,0,ROUND({moneyCol}{row}/{countCol}{row},0))", PerOrder(p.DoanhThu, p.SoDon), XlsxStyle.Money)
            ]);
        }

        int last = sheet.RowCount, total = last + 1;
        int orders = data.TheoMoc.Sum(p => p.SoDon);
        decimal revenue = data.TheoMoc.Sum(p => p.DoanhThu);

        sheet.Row([
            Str("Tổng", XlsxStyle.TotalText),
            .. monthly ? Array.Empty<XlsxCell>() : [Empty(XlsxStyle.TotalText)],
            Sum($"{countCol}{first}:{countCol}{last}", orders, XlsxStyle.TotalInteger),
            Sum($"{moneyCol}{first}:{moneyCol}{last}", revenue, XlsxStyle.TotalMoney),
            Calc($"IF({countCol}{total}=0,0,ROUND({moneyCol}{total}/{countCol}{total},0))", PerOrder(revenue, orders), XlsxStyle.TotalMoney)
        ]);
    }

    // ---- Trang 3: Món bán chạy ----

    private void DishesSheet(XlsxSheet sheet, BaoCaoXuat data)
    {
        sheet.Widths(7, 30, 11, 18, 20, 18, 16);
        Heading(sheet, "MÓN BÁN CHẠY", data, 7);
        HeaderRow(sheet, "Hạng", "Tên món", "Số lượng", "Doanh thu món", "Doanh thu topping kèm", "Tổng doanh thu", "Tỷ trọng / tiền đã thu");
        sheet.FreezeRows();

        if (data.Mon.Count == 0)
        {
            sheet.Row(Empty(), Str("Không có món nào được bán trong kỳ báo cáo"));
            return;
        }

        // Món bán chạy tính trên tiền đã thu, chưa trừ tiền hoàn
        decimal ShareOf(MonBanChay m) => Share(m.TongDoanhThu, data.TongQuan.TienDaThu);

        int first = sheet.RowCount + 1;
        int rank = 0;

        foreach (var m in data.Mon)
        {
            sheet.Row(
                Num(++rank),
                Str(m.TenMon),
                Num(m.SoLuong),
                Num(m.DoanhThu, XlsxStyle.Money),
                Num(m.DoanhThuTopping, XlsxStyle.Money),
                Num(m.TongDoanhThu, XlsxStyle.Money),
                Num(ShareOf(m), XlsxStyle.Percent));
        }

        int last = sheet.RowCount;

        sheet.Row(
            Empty(XlsxStyle.TotalText),
            Str($"Tổng {data.Mon.Count} món", XlsxStyle.TotalText),
            Sum($"C{first}:C{last}", data.Mon.Sum(m => m.SoLuong), XlsxStyle.TotalInteger),
            Sum($"D{first}:D{last}", data.Mon.Sum(m => m.DoanhThu), XlsxStyle.TotalMoney),
            Sum($"E{first}:E{last}", data.Mon.Sum(m => m.DoanhThuTopping), XlsxStyle.TotalMoney),
            Sum($"F{first}:F{last}", data.Mon.Sum(m => m.TongDoanhThu), XlsxStyle.TotalMoney),
            Sum($"G{first}:G{last}", data.Mon.Sum(ShareOf), XlsxStyle.TotalPercent));
    }
}
