using System.Data.SqlTypes;
using CoffeeShop.Api.Dtos;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Khoảng báo cáo tách làm hai phần đọc khác nhau, cộng lại đúng bằng đọc cả khoảng trên bảng gốc:
/// <list type="bullet">
/// <item>các ngày TRỌN VẸN [<see cref="TuNgay"/>, <see cref="DenNgay"/>] (00:00 của ngày) → đọc indexed view theo ngày;</item>
/// <item>phần lẻ đầu / cuối (<see cref="Le"/>, mỗi phần &lt; 1 ngày) → đọc bảng gốc như trước.</item>
/// </list>
/// Không có ngày trọn nào (vd. "24 giờ qua" ngắn, giờ lẻ trong một ngày) → <see cref="CoNgayTron"/> = false, Le = cả khoảng.
/// </summary>
public sealed record KhoangBaoCao(bool CoNgayTron, DateTime? TuNgay, DateTime? DenNgay, IReadOnlyList<KhoangThoiGian> Le)
{
    private static readonly TimeSpan CuoiNgay = TimeSpan.FromDays(1) - TimeSpan.FromMilliseconds(3);   // 23:59:59.997

    public static KhoangBaoCao Tach(KhoangThoiGian r)
    {
        // Làm tròn như SQL Server làm khi so với cột datetime (bội 1/300 giây: .999 → 00:00 hôm sau) để ranh giới ngày
        // ở đây trùng ranh giới mà truy vấn bảng gốc thật sự dùng
        DateTime? tu = r.TuNgay is { } a ? new SqlDateTime(a).Value : null;
        DateTime? den = r.DenNgay is { } b ? new SqlDateTime(b).Value : null;
        // Mốc rơi vào ngày cuối cùng kiểu DateTime cho phép (31/12/9999): không tách — cộng thêm ngày sẽ tràn
        if (tu?.Date == DateTime.MaxValue.Date || den?.Date == DateTime.MaxValue.Date) return new KhoangBaoCao(false, null, null, [r]);

        // Ngày trọn đầu tiên: ngày của mốc đầu nếu mốc đúng 00:00, ngược lại ngày hôm sau.
        // Ngày trọn cuối cùng: ngày của mốc cuối nếu mốc tới 23:59:59.997 (giá trị datetime cuối ngày), ngược lại ngày hôm trước.
        DateTime? ngayDau = tu is { } t ? (t == t.Date ? t : t.Date.AddDays(1)) : null;
        DateTime? ngayCuoi = den is { } d ? (d - d.Date >= CuoiNgay ? d.Date : d.Date.AddDays(-1)) : null;
        if (ngayDau > ngayCuoi) return new KhoangBaoCao(false, null, null, [r]);

        var le = new List<KhoangThoiGian>();
        // Phần lẻ đầu: [mốc đầu, 23:59:59.997 hôm trước ngày trọn đầu]; phần lẻ cuối: [00:00 sau ngày trọn cuối, mốc cuối]
        if (tu is { } tuLe && tuLe < ngayDau!.Value)
            le.Add(new KhoangThoiGian { TuNgay = tuLe, DenNgay = ngayDau.Value.AddDays(-1) + CuoiNgay });
        if (den is { } denLe && denLe >= ngayCuoi!.Value.AddDays(1))
            le.Add(new KhoangThoiGian { TuNgay = ngayCuoi.Value.AddDays(1), DenNgay = denLe });
        return new KhoangBaoCao(true, ngayDau, ngayCuoi, le);
    }
}
