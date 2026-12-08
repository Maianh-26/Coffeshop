using System.ComponentModel.DataAnnotations;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>
/// Báo cáo cho chủ quán (QuanLy).
/// Doanh thu và giờ cao điểm (theo giờ THU TIỀN) đọc theo <see cref="KhoangBaoCao"/>: các ngày trọn vẹn từ indexed view
/// vw_BC_DoanhThuGio (tổng sẵn theo ngày, giờ), phần giờ lẻ đầu / cuối từ bảng gốc — cộng lại đúng bằng đọc cả khoảng trên bảng gốc.
/// Món / topping bán chạy cùng cách tách: ngày trọn đọc bảng tổng hợp BC_MonNgay / BC_ToppingNgay (sp_ThanhToan cộng dồn lúc thu
/// — database/TongHopBanChay_20261202.sql), giờ lẻ đọc chi tiết đơn. Số đơn tạo / chờ / hủy (theo giờ TẠO) và tiền hoàn (theo giờ HOÀN)
/// đọc bảng gốc. Không dùng indexed view nối ChiTietDonHang: làm thu tiền chậm thất thường (xem database/ToiUuDuLieuLon_20261201.sql).
/// </summary>
[ApiController]
[Route("api/v1/bao-cao")]
[Authorize(Roles = VaiTros.QuanLy)]
public class BaoCaoController(AppDbContext db) : ControllerBase
{
    // Mỗi số liệu lọc theo mốc thời gian riêng (hợp đồng C1): tuNgay so sánh >=, denNgay so sánh <=.

    /// <summary>
    /// Đơn TẠO trong khoảng — cho tongSoDon, soDonChoThanhToan, soDonHuy. Lập plan riêng mỗi lần (RecompileInterceptor):
    /// plan lập cho "Hôm nay" dùng lại cho 1 năm đếm 761 ms thay vì 172 ms.
    /// </summary>
    private IQueryable<DonHang> TaoTrongKhoang(KhoangThoiGian r)
    {
        var q = db.DonHangs.TagWith(RecompileInterceptor.Tag).AsNoTracking();
        if (r.TuNgay is { } tu) q = q.Where(d => d.ThoiGianTao >= tu);
        if (r.DenNgay is { } den) q = q.Where(d => d.ThoiGianTao <= den);
        return q;
    }

    /// <summary>
    /// Đơn ĐÃ THU có giờ THU TIỀN trong khoảng — cho doanh thu, món bán chạy, giờ cao điểm. Đơn tạo 23:50, thu 00:10
    /// hôm sau → tính vào hôm sau. Gồm cả đơn sau đó bị hủy hoàn tiền (chủ quán Q7, P17): số của ngày đã thu không đổi
    /// về sau, tiền hoàn trừ ở ngày hoàn (<see cref="HoanTrongKhoang"/>). ThoiGianThanhToan chỉ được ghi khi chuyển PAID.
    /// </summary>
    private IQueryable<DonHang> DaThuTrongKhoang(KhoangThoiGian r)
    {
        var q = db.DonHangs.AsNoTracking().Where(d => d.ThoiGianThanhToan != null);
        if (r.TuNgay is { } tu) q = q.Where(d => d.ThoiGianThanhToan >= tu);
        if (r.DenNgay is { } den) q = q.Where(d => d.ThoiGianThanhToan <= den);
        return q;
    }

    /// <summary>Đơn HOÀN TIỀN có giờ hoàn trong khoảng — cho tienHoan, soDonHoanTien (tiền hoàn trừ vào ngày hoàn — Q7).</summary>
    private IQueryable<DonHang> HoanTrongKhoang(KhoangThoiGian r)
    {
        var q = db.DonHangs.AsNoTracking().Where(d => d.DaHoanTien && d.GioHoanTien != null);
        if (r.TuNgay is { } tu) q = q.Where(d => d.GioHoanTien >= tu);
        if (r.DenNgay is { } den) q = q.Where(d => d.GioHoanTien <= den);
        return q;
    }

    // ------------------------------------------------------------ Doanh thu theo giờ thu tiền: view (ngày trọn) + bảng gốc (giờ lẻ)

    private sealed record DongDoanhThu(DateTime Ngay, int Gio, string? PhuongThuc, int SoDon, decimal TongTien);

    /// <summary>Đơn đã thu cộng theo (ngày, giờ, hình thức) — đủ cho doanh thu theo ngày / hình thức và giờ cao điểm.</summary>
    private async Task<List<DongDoanhThu>> DoanhThuTheoGio(KhoangThoiGian r)
    {
        var k = KhoangBaoCao.Tach(r);
        var ketQua = new List<DongDoanhThu>();
        if (k.CoNgayTron)
        {
            var view = db.BcDoanhThuGios.FromSql(
                $"SELECT Ngay, Gio, PhuongThucThanhToan, SoDon, TongTien FROM dbo.vw_BC_DoanhThuGio WITH (NOEXPAND)");
            if (k.TuNgay is { } tu) view = view.Where(v => v.Ngay >= tu);
            if (k.DenNgay is { } den) view = view.Where(v => v.Ngay <= den);
            ketQua.AddRange(await view
                .Select(v => new DongDoanhThu(v.Ngay, v.Gio, v.PhuongThucThanhToan, (int)v.SoDon, v.TongTien))
                .ToListAsync());
        }
        foreach (var le in k.Le)
            ketQua.AddRange(await DaThuTrongKhoang(le)
                .GroupBy(d => new { Ngay = d.ThoiGianThanhToan!.Value.Date, Gio = d.ThoiGianThanhToan!.Value.Hour, d.PhuongThucThanhToan })
                .Select(g => new DongDoanhThu(g.Key.Ngay, g.Key.Gio, g.Key.PhuongThucThanhToan, g.Count(), g.Sum(d => d.TongTien)))
                .ToListAsync());
        return ketQua;
    }

    // ------------------------------------------------------------ API

    /// <summary>GET /bao-cao/doanh-thu — doanh thu thuần = tiền đã thu theo giờ thu tiền − tiền hoàn theo giờ hoàn</summary>
    [HttpGet("doanh-thu")]
    public async Task<BaoCaoDoanhThuDto> DoanhThu([FromQuery] KhoangThoiGian r)
    {
        var tao = await TaoTrongKhoang(r)
            .GroupBy(d => d.TrangThaiThanhToan)
            .Select(g => new { TrangThai = g.Key, SoDon = g.Count() })
            .ToDictionaryAsync(x => x.TrangThai, x => x.SoDon);

        var hoan = await HoanTrongKhoang(r)
            .GroupBy(d => 1)
            .Select(g => new { SoDon = g.Count(), TongTien = g.Sum(d => d.TongTien) })
            .FirstOrDefaultAsync();

        var daThuTheoGio = await DoanhThuTheoGio(r);
        var daThu = daThuTheoGio.Sum(x => x.TongTien);
        var soDonDaThu = daThuTheoGio.Sum(x => x.SoDon);
        var tienHoan = hoan?.TongTien ?? 0;
        return new BaoCaoDoanhThuDto(
            r.TuNgay, r.DenNgay, tao.Values.Sum(), soDonDaThu,
            tao.GetValueOrDefault(TrangThais.Pending),
            tao.GetValueOrDefault(TrangThais.Cancelled),
            hoan?.SoDon ?? 0,
            daThu - tienHoan,
            tienHoan,
            soDonDaThu == 0 ? 0 : Math.Round(daThu / soDonDaThu, 0),
            // Đơn đã thu luôn có hình thức (thủ tục thu tiền ghi hình thức thực thu); null chỉ có ở đơn chưa thu
            daThuTheoGio.GroupBy(x => x.PhuongThuc!).ToDictionary(g => g.Key, g => g.Sum(x => x.TongTien)),
            daThuTheoGio.GroupBy(x => DateOnly.FromDateTime(x.Ngay)).OrderBy(g => g.Key)
                .Select(g => new DoanhThuNgayDto(g.Key, g.Sum(x => x.SoDon), g.Sum(x => x.TongTien))).ToList());
    }

    // ------------------------------------------------------------ Món / topping bán chạy: bảng tổng hợp (ngày trọn) + bảng gốc (giờ lẻ)

    private sealed record DongMon(int MaTenMon, int SoLuong, decimal DoanhThu, decimal TienTopping);
    private sealed record DongTopping(int MaTopping, int SoLuong, decimal DoanhThu);

    /// <summary>
    /// Món đã bán theo giờ thu tiền, cộng theo món. Ngày trọn đọc BC_MonNgay (sp_ThanhToan cộng dồn lúc thu), giờ lẻ đầu / cuối
    /// (mỗi phần &lt; 1 ngày) đọc chi tiết đơn — cộng lại đúng bằng đọc cả khoảng trên bảng gốc. Một món có thể có 2–3 dòng (mỗi phần một dòng).
    /// </summary>
    private async Task<List<DongMon>> MonTheoKhoang(KhoangThoiGian r)
    {
        var k = KhoangBaoCao.Tach(r);
        var ketQua = new List<DongMon>();
        if (k.CoNgayTron)
        {
            var bang = db.BcMonNgays.AsNoTracking();
            if (k.TuNgay is { } tu) bang = bang.Where(b => b.Ngay >= tu);
            if (k.DenNgay is { } den) bang = bang.Where(b => b.Ngay <= den);
            ketQua.AddRange(await bang.GroupBy(b => b.MaTenMon)
                .Select(g => new DongMon(g.Key, g.Sum(b => b.SoLuong), g.Sum(b => b.DoanhThu), g.Sum(b => b.TienTopping)))
                .ToListAsync());
        }
        foreach (var le in k.Le)
        {
            var don = DaThuTrongKhoang(le).Select(d => d.MaDonHang);
            var mon = await (from ct in db.ChiTietDonHangs
                             join cm in db.ChiTietMons on ct.MaChiTietMon equals cm.MaChiTietMon
                             where don.Contains(ct.MaDonHang)
                             group ct by cm.MaTenMon into g
                             select new { MaTenMon = g.Key, SoLuong = g.Sum(x => x.SoLuong), DoanhThu = g.Sum(x => x.DonGiaBan * x.SoLuong) })
                            .ToListAsync();
            // Tiền topping gom theo món: truy vấn riêng (SQL Server không cho SUM trên biểu thức chứa subquery)
            var topping = await (from t in db.ChiTietDonHangToppings
                                 join ct in db.ChiTietDonHangs on t.MaChiTietDon equals ct.MaChiTietDon
                                 join cm in db.ChiTietMons on ct.MaChiTietMon equals cm.MaChiTietMon
                                 where don.Contains(ct.MaDonHang)
                                 group new { t.DonGiaTopping, ct.SoLuong } by cm.MaTenMon into g
                                 select new { MaTenMon = g.Key, TienTopping = g.Sum(x => x.DonGiaTopping * x.SoLuong) })
                                .ToDictionaryAsync(x => x.MaTenMon, x => x.TienTopping);
            ketQua.AddRange(mon.Select(x => new DongMon(x.MaTenMon, x.SoLuong, x.DoanhThu, topping.GetValueOrDefault(x.MaTenMon))));
        }
        return ketQua;
    }

    /// <summary>Topping đã bán theo giờ thu tiền, cộng theo topping — cách tách khoảng như <see cref="MonTheoKhoang"/> (BC_ToppingNgay).</summary>
    private async Task<List<DongTopping>> ToppingTheoKhoang(KhoangThoiGian r)
    {
        var k = KhoangBaoCao.Tach(r);
        var ketQua = new List<DongTopping>();
        if (k.CoNgayTron)
        {
            var bang = db.BcToppingNgays.AsNoTracking();
            if (k.TuNgay is { } tu) bang = bang.Where(b => b.Ngay >= tu);
            if (k.DenNgay is { } den) bang = bang.Where(b => b.Ngay <= den);
            ketQua.AddRange(await bang.GroupBy(b => b.MaTopping)
                .Select(g => new DongTopping(g.Key, g.Sum(b => b.SoLuong), g.Sum(b => b.DoanhThu)))
                .ToListAsync());
        }
        foreach (var le in k.Le)
        {
            var don = DaThuTrongKhoang(le).Select(d => d.MaDonHang);
            ketQua.AddRange(await (from t in db.ChiTietDonHangToppings
                                   join ct in db.ChiTietDonHangs on t.MaChiTietDon equals ct.MaChiTietDon
                                   where don.Contains(ct.MaDonHang)
                                   group new { t.DonGiaTopping, ct.SoLuong } by t.MaTopping into g
                                   select new DongTopping(g.Key, g.Sum(x => x.SoLuong), g.Sum(x => x.DonGiaTopping * x.SoLuong)))
                                  .ToListAsync());
        }
        return ketQua;
    }

    /// <summary>GET /bao-cao/mon-ban-chay — gom theo món (mọi size), đơn đã thu theo giờ thu tiền (kể cả đơn sau đó hoàn tiền)</summary>
    [HttpGet("mon-ban-chay")]
    public async Task<List<MonBanChayDto>> MonBanChay([FromQuery] KhoangThoiGian r, [FromQuery, Range(1, 50)] int soLuong = 10)
    {
        // Cộng các phần theo món TRƯỚC, rồi mới sắp xếp và lấy top N
        var top = (await MonTheoKhoang(r))
            .GroupBy(x => x.MaTenMon)
            .Select(g => new DongMon(g.Key, g.Sum(x => x.SoLuong), g.Sum(x => x.DoanhThu), g.Sum(x => x.TienTopping)))
            .OrderByDescending(x => x.SoLuong).ThenByDescending(x => x.DoanhThu).Take(soLuong).ToList();
        var ma = top.Select(x => x.MaTenMon).ToList();
        var ten = await db.Mons.IgnoreQueryFilters().Where(m => ma.Contains(m.MaTenMon)).ToDictionaryAsync(m => m.MaTenMon, m => m.TenMon);
        return top.Select(x => new MonBanChayDto(x.MaTenMon, ten[x.MaTenMon], x.SoLuong, x.DoanhThu, x.TienTopping, x.DoanhThu + x.TienTopping))
            .ToList();
    }

    /// <summary>
    /// GET /bao-cao/topping-ban-chay — đơn đã thu theo giờ thu tiền (kể cả đơn sau đó hoàn tiền). SoLuong = tổng số ly có gọi topping,
    /// DoanhThu = Σ DonGiaTopping × số ly. Gom theo mã topping, tên lấy tên hiện tại (đổi tên không tách dòng).
    /// </summary>
    [HttpGet("topping-ban-chay")]
    public async Task<List<ToppingBanChayDto>> ToppingBanChay([FromQuery] KhoangThoiGian r, [FromQuery, Range(1, 50)] int soLuong = 10)
    {
        var top = (await ToppingTheoKhoang(r))
            .GroupBy(x => x.MaTopping)
            .Select(g => new DongTopping(g.Key, g.Sum(x => x.SoLuong), g.Sum(x => x.DoanhThu)))
            .OrderByDescending(x => x.SoLuong).ThenByDescending(x => x.DoanhThu).Take(soLuong).ToList();
        var ma = top.Select(x => x.MaTopping).ToList();
        var ten = await db.Toppings.IgnoreQueryFilters().Where(t => ma.Contains(t.MaTopping)).ToDictionaryAsync(t => t.MaTopping, t => t.TenTopping);
        return top.Select(x => new ToppingBanChayDto(x.MaTopping, ten[x.MaTopping], x.SoLuong, x.DoanhThu)).ToList();
    }

    /// <summary>GET /bao-cao/gio-cao-diem — 24 khung giờ (theo giờ thu tiền), hỗ trợ xếp ca</summary>
    [HttpGet("gio-cao-diem")]
    public async Task<List<GioCaoDiemDto>> GioCaoDiem([FromQuery] KhoangThoiGian r)
    {
        var theoGio = (await DoanhThuTheoGio(r))
            .GroupBy(x => x.Gio)
            .ToDictionary(g => g.Key, g => new GioCaoDiemDto(g.Key, g.Sum(x => x.SoDon), g.Sum(x => x.TongTien)));
        return Enumerable.Range(0, 24).Select(h => theoGio.GetValueOrDefault(h) ?? new GioCaoDiemDto(h, 0, 0)).ToList();
    }
}
