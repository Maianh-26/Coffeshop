using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng KhuyenMai + bảng nối KhuyenMai_Mon (một món nằm được trong nhiều khuyến mãi khác ngày); áp cả ngày theo khoảng ngày</summary>
[ApiController]
[Route("api/v1/khuyen-mai")]
public class KhuyenMaiController(AppDbContext db) : ControllerBase
{
    /// <summary>Khuyến mãi kèm danh sách món đã chọn (Include Mons — cần cho ToDto và để thay danh sách món).</summary>
    private async Task<KhuyenMai> Tim(int id) =>
        await db.KhuyenMais.Include(k => k.Mons).FirstOrDefaultAsync(k => k.MaKhuyenMai == id)
        ?? throw ApiException.NotFound("Khuyến mãi");

    /// <summary>?dangApDung=true → chỉ khuyến mãi có khoảng ngày chứa hôm nay</summary>
    [HttpGet, AllowAnonymous]
    public async Task<List<KhuyenMaiDto>> DanhSach([FromQuery] bool? dangApDung)
    {
        var now = GioViet.Now;
        var list = (await db.KhuyenMais.Include(k => k.Mons).OrderByDescending(k => k.NgayBatDau).AsSplitQuery().ToListAsync())
            .Select(k => k.ToDto(now));
        if (dangApDung is { } d) list = list.Where(k => k.DangApDung == d);
        return list.ToList();
    }

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<KhuyenMaiDto> ChiTiet(int id) => (await Tim(id)).ToDto(GioViet.Now);

    /// <summary>Chuẩn hóa ngày (chủ quán 01/12, P22): khuyến mãi áp cả ngày nên bắt đầu = 00:00:00, kết thúc = 23:59:59
    /// dù client gửi giờ nào; rồi kiểm tra ngày kết thúc không trước ngày bắt đầu.</summary>
    private static void ChuanHoaVaKiemTra(KhuyenMaiRequest r)
    {
        var batDau = GioViet.TuClient(r.NgayBatDau!.Value).Date;
        var ketThuc = GioViet.TuClient(r.NgayKetThuc!.Value).Date;
        if (batDau.Year < 2000 || ketThuc.Year > 9998) throw ApiException.BadRequest("Ngày khuyến mãi không hợp lệ");
        if (ketThuc < batDau) throw ApiException.BadRequest("Ngày kết thúc không được trước ngày bắt đầu");
        r.NgayBatDau = batDau;
        r.NgayKetThuc = ketThuc.AddDays(1).AddSeconds(-1);
    }

    /// <summary>Mỗi ngày tối đa 1 khuyến mãi (chủ quán, Q2): khoảng ngày chồng lên khuyến mãi khác → 409 KHUYEN_MAI_TRUNG_NGAY.
    /// <paramref name="boQua"/> = khuyến mãi đang sửa (null khi tạo mới; không dùng 0 vì dữ liệu mẫu có khuyến mãi mang mã 0).</summary>
    private async Task KiemTraTrungNgay(KhuyenMaiRequest r, int? boQua)
    {
        var trung = await db.KhuyenMais
            .Where(k => (boQua == null || k.MaKhuyenMai != boQua) && k.NgayBatDau <= r.NgayKetThuc && k.NgayKetThuc >= r.NgayBatDau)
            .OrderBy(k => k.NgayBatDau)
            .Select(k => new { k.MaKhuyenMai, k.Code, k.NgayBatDau, k.NgayKetThuc })
            .ToListAsync();
        if (trung.Count == 0) return;
        var ds = string.Join(", ", trung.Select(k => $"{k.Code} ({k.NgayBatDau:dd/MM/yyyy} – {k.NgayKetThuc:dd/MM/yyyy})"));
        throw new ApiException(409, "KHUYEN_MAI_TRUNG_NGAY", $"Mỗi ngày chỉ có một khuyến mãi — khoảng ngày này trùng với {ds}", trung);
    }

    /// <summary>Khuyến mãi đã hết hạn thì không bao giờ áp dụng (chỉ kiểm khi tạo mới / đổi ngày).</summary>
    private static void KiemTraNgayDaQua(KhuyenMaiRequest r)
    {
        if (r.NgayKetThuc < GioViet.Now)
            throw new ApiException(400, "KHUYEN_MAI_NGAY_DA_QUA", "Ngày kết thúc đã qua — chọn từ hôm nay trở đi");
    }

    /// <summary>Thay danh sách món của khuyến mãi (cần Include Mons); null = giữ nguyên. Chưa SaveChanges.</summary>
    private async Task GanMon(KhuyenMai k, List<int>? maTenMons)
    {
        if (maTenMons is null) return;
        var ma = maTenMons.Distinct().ToList();
        var mons = await db.Mons.Where(m => ma.Contains(m.MaTenMon)).ToListAsync();
        var thieu = ma.Except(mons.Select(m => m.MaTenMon)).ToList();
        if (thieu.Count > 0) throw ApiException.NotFound($"Món #{string.Join(", #", thieu)}");
        k.Mons.Clear();
        k.Mons.AddRange(mons);
    }

    /// <summary>Khuyến mãi chỉ có món ngừng bán thì không giảm cho ai mà vẫn giữ chỗ ngày.</summary>
    private static void KiemTraCoMonDangBan(KhuyenMai k)
    {
        if (k.Mons.All(m => m.NgungBan)) throw ApiException.BadRequest("Chọn ít nhất 1 món đang bán để áp dụng khuyến mãi");
    }

    /// <summary>Tạo khuyến mãi và gắn luôn vào danh sách món (ít nhất 1 món đang bán)</summary>
    [HttpPost, Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Tao(KhuyenMaiRequest req)
    {
        ChuanHoaVaKiemTra(req);
        KiemTraNgayDaQua(req);
        var code = req.Code.ToUpperInvariant();
        if (await db.KhuyenMais.AnyAsync(k => k.Code == code)) throw ApiException.Conflict("Mã khuyến mãi đã tồn tại");
        await KiemTraTrungNgay(req, null);
        var k = new KhuyenMai
        {
            Code = code, PhanTramGiam = req.PhanTramGiam!.Value, NgayBatDau = req.NgayBatDau!.Value,
            NgayKetThuc = req.NgayKetThuc!.Value,
        };
        await GanMon(k, req.MaTenMons);
        KiemTraCoMonDangBan(k);
        db.KhuyenMais.Add(k);
        await db.SaveChangesAsync();   // khuyến mãi + dòng nối trong một lần lưu
        return StatusCode(201, k.ToDto(GioViet.Now));
    }

    /// <summary>Sửa toàn bộ khuyến mãi. Nếu gửi maTenMons thì danh sách món áp dụng được thay thế.</summary>
    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<KhuyenMaiDto> Sua(int id, KhuyenMaiRequest req)
    {
        var k = await Tim(id);
        ChuanHoaVaKiemTra(req);
        var code = req.Code.ToUpperInvariant();
        if (await db.KhuyenMais.AnyAsync(x => x.Code == code && x.MaKhuyenMai != id)) throw ApiException.Conflict("Mã khuyến mãi đã tồn tại");
        // Chỉ kiểm trùng khi đổi ngày (chủ quán 29/11, P12): khuyến mãi cũ lỡ trùng ngày từ trước luật 4.2 vẫn sửa được % / món
        if (req.NgayBatDau != k.NgayBatDau || req.NgayKetThuc != k.NgayKetThuc)
        {
            // Đang áp dụng mà chỉ rút ngày kết thúc về trước hôm nay = dừng khuyến mãi ngay, vẫn cho
            var dungNgay = req.NgayBatDau == k.NgayBatDau && k.NgayBatDau <= GioViet.Now && k.NgayKetThuc >= GioViet.Now;
            if (!dungNgay) KiemTraNgayDaQua(req);
            await KiemTraTrungNgay(req, id);
        }
        (k.Code, k.PhanTramGiam, k.NgayBatDau, k.NgayKetThuc) =
            (code, req.PhanTramGiam!.Value, req.NgayBatDau!.Value, req.NgayKetThuc!.Value);
        var monCu = k.Mons.Select(m => m.MaTenMon).ToHashSet();
        await GanMon(k, req.MaTenMons);
        // Chỉ kiểm khi đổi danh sách món: món của khuyến mãi bị ngừng bán / xóa hết sau này thì vẫn sửa được % và dừng được
        if (!monCu.SetEquals(k.Mons.Select(m => m.MaTenMon))) KiemTraCoMonDangBan(k);
        await db.SaveChangesAsync();
        return k.ToDto(GioViet.Now);
    }

    /// <summary>Xóa khuyến mãi: các dòng nối với món bị xóa theo, món về giá gốc</summary>
    [HttpDelete("{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Xoa(int id)
    {
        var k = await Tim(id);
        db.KhuyenMais.Remove(k);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
