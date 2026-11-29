using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng KhuyenMai + bảng nối KhuyenMai_Mon (một món nằm được trong nhiều khuyến mãi khác ngày), hỗ trợ khung giờ vàng</summary>
[ApiController]
[Route("api/v1/khuyen-mai")]
public class KhuyenMaiController(AppDbContext db) : ControllerBase
{
    /// <summary>Khuyến mãi kèm danh sách món đã chọn (Include Mons — cần cho ToDto và để thay danh sách món).</summary>
    private async Task<KhuyenMai> Tim(int id) =>
        await db.KhuyenMais.Include(k => k.Mons).FirstOrDefaultAsync(k => k.MaKhuyenMai == id)
        ?? throw ApiException.NotFound("Khuyến mãi");

    /// <summary>?dangApDung=true → chỉ khuyến mãi đang có hiệu lực ngay lúc này</summary>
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

    private static (TimeSpan?, TimeSpan?) KiemTra(KhuyenMaiRequest r)
    {
        if (r.NgayBatDau >= r.NgayKetThuc) throw ApiException.BadRequest("ngayBatDau phải trước ngayKetThuc");
        if ((r.GioBatDau is null) != (r.GioKetThuc is null)) throw ApiException.BadRequest("Phải nhập đủ cả gioBatDau và gioKetThuc (hoặc bỏ trống cả hai)");
        TimeSpan? tu = r.GioBatDau is null ? null : TimeSpan.Parse(r.GioBatDau);
        TimeSpan? den = r.GioKetThuc is null ? null : TimeSpan.Parse(r.GioKetThuc);
        if (tu >= den) throw ApiException.BadRequest("gioBatDau phải trước gioKetThuc");
        return (tu, den);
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

    /// <summary>Tạo khuyến mãi và (tùy chọn) gắn luôn vào danh sách món</summary>
    [HttpPost, Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(KhuyenMaiRequest req)
    {
        var (tu, den) = KiemTra(req);
        var code = req.Code.ToUpperInvariant();
        if (await db.KhuyenMais.AnyAsync(k => k.Code == code)) throw ApiException.Conflict("Code khuyến mãi đã tồn tại");
        var k = new KhuyenMai
        {
            Code = code, PhanTramGiam = req.PhanTramGiam!.Value, NgayBatDau = req.NgayBatDau!.Value,
            NgayKetThuc = req.NgayKetThuc!.Value, GioBatDau = tu, GioKetThuc = den,
        };
        await GanMon(k, req.MaTenMons);
        db.KhuyenMais.Add(k);
        await db.SaveChangesAsync();   // khuyến mãi + dòng nối trong một lần lưu
        return StatusCode(201, k.ToDto(GioViet.Now));
    }

    /// <summary>Sửa toàn bộ khuyến mãi. Nếu gửi maTenMons thì danh sách món áp dụng được thay thế.</summary>
    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<KhuyenMaiDto> Sua(int id, KhuyenMaiRequest req)
    {
        var k = await Tim(id);
        var (tu, den) = KiemTra(req);
        var code = req.Code.ToUpperInvariant();
        if (await db.KhuyenMais.AnyAsync(x => x.Code == code && x.MaKhuyenMai != id)) throw ApiException.Conflict("Code khuyến mãi đã tồn tại");
        (k.Code, k.PhanTramGiam, k.NgayBatDau, k.NgayKetThuc, k.GioBatDau, k.GioKetThuc) =
            (code, req.PhanTramGiam!.Value, req.NgayBatDau!.Value, req.NgayKetThuc!.Value, tu, den);
        await GanMon(k, req.MaTenMons);
        await db.SaveChangesAsync();
        return k.ToDto(GioViet.Now);
    }

    /// <summary>Xóa khuyến mãi: các dòng nối với món bị xóa theo, món về giá gốc</summary>
    [HttpDelete("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var k = await Tim(id);
        db.KhuyenMais.Remove(k);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
