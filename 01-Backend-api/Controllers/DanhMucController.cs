using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng DanhMuc và KichThuoc</summary>
[ApiController]
[Route("api/v1")]
public class DanhMucController(AppDbContext db) : ControllerBase
{
    // ============================================================ DANH MỤC
    private async Task<DanhMuc> Tim(int id) => await db.DanhMucs.FindAsync(id) ?? throw ApiException.NotFound("Danh mục");

    private async Task<DanhMucDto> Dto(DanhMuc d) =>
        new(d.MaDanhMuc, d.TenDanhMuc, d.KieuMon, await db.Mons.CountAsync(m => m.MaDanhMuc == d.MaDanhMuc && !m.NgungBan),
            MucTuyChons.Tach(d.MucDa), MucTuyChons.Tach(d.MucDuong));

    [HttpGet("danh-muc"), AllowAnonymous]
    public async Task<List<DanhMucDto>> DanhSach() =>
        (await db.DanhMucs.OrderBy(d => d.TenDanhMuc)
            .Select(d => new { d.MaDanhMuc, d.TenDanhMuc, d.KieuMon, d.MucDa, d.MucDuong, SoMon = d.Mons.Count(m => !m.NgungBan) })
            .ToListAsync())
        .Select(d => new DanhMucDto(d.MaDanhMuc, d.TenDanhMuc, d.KieuMon, d.SoMon, MucTuyChons.Tach(d.MucDa), MucTuyChons.Tach(d.MucDuong)))
        .ToList();

    /// <summary>Mức đá / đường gửi lên: bỏ trống, bỏ trùng; mỗi mức tối đa 20 ký tự.</summary>
    private static string ChuanHoaMuc(List<string>? muc, string ten)
    {
        var gop = MucTuyChons.Gop(muc);
        if (MucTuyChons.Tach(gop).Any(x => x.Length > 20))
            throw ApiException.BadRequest($"Mỗi mức {ten} tối đa 20 ký tự");
        return gop;
    }

    [HttpGet("danh-muc/{id:int}"), AllowAnonymous]
    public async Task<DanhMucDto> ChiTiet(int id) => await Dto(await Tim(id));

    [HttpPost("danh-muc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(DanhMucRequest req)
    {
        var d = new DanhMuc
        {
            TenDanhMuc = req.TenDanhMuc, KieuMon = req.KieuMon!,
            MucDa = ChuanHoaMuc(req.MucDa, "đá"), MucDuong = ChuanHoaMuc(req.MucDuong, "đường"),
        };
        db.DanhMucs.Add(d);
        await db.SaveChangesAsync();
        return StatusCode(201, await Dto(d));
    }

    [HttpPut("danh-muc/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<DanhMucDto> Sua(int id, DanhMucRequest req)
    {
        var d = await Tim(id);
        d.TenDanhMuc = req.TenDanhMuc;
        // Kiểu món quyết định giá / công thức / kho của mọi món trong danh mục → chỉ đổi khi danh mục chưa có món (quy trình 08/12/2026)
        if (d.KieuMon != req.KieuMon && await db.Mons.CountAsync(m => m.MaDanhMuc == id) is > 0 and var n)
            throw ApiException.Conflict($"Danh mục đang có {n} món — chuyển các món sang danh mục khác hoặc xóa món trước khi đổi kiểu món");
        d.KieuMon = req.KieuMon!;
        if (req.MucDa is not null) d.MucDa = ChuanHoaMuc(req.MucDa, "đá");
        if (req.MucDuong is not null) d.MucDuong = ChuanHoaMuc(req.MucDuong, "đường");
        await db.SaveChangesAsync();
        return await Dto(d);
    }

    /// <summary>DELETE /danh-muc/{id} — chặn khi còn món; xóa hẳn hoặc DaXoa = 1 (quy trình 08/12/2026)</summary>
    [HttpDelete("danh-muc/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var d = await Tim(id);
        var n = await db.Mons.CountAsync(m => m.MaDanhMuc == id);
        if (n > 0) throw ApiException.Conflict($"Danh mục còn {n} món — chuyển món sang danh mục khác hoặc xóa món trước");
        // Còn món đã xóa (giữ cho đơn cũ) trỏ tới → chỉ đánh dấu đã xóa; không còn gì → xóa hẳn
        if (await db.Mons.IgnoreQueryFilters().AnyAsync(m => m.MaDanhMuc == id)) d.DaXoa = true;
        else db.DanhMucs.Remove(d);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ============================================================ KÍCH THƯỚC
    [HttpGet("kich-thuoc"), AllowAnonymous]
    public async Task<List<KichThuocDto>> DanhSachKichThuoc() =>
        (await db.KichThuocs.OrderBy(k => k.MaKichThuoc.Length).ThenByDescending(k => k.MaKichThuoc).ToListAsync()).Select(k => k.ToDto()).ToList();

    [HttpPost("kich-thuoc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> TaoKichThuoc(KichThuocRequest req)
    {
        var ma = req.MaKichThuoc.ToUpperInvariant();
        if (await db.KichThuocs.AnyAsync(k => k.MaKichThuoc == ma)) throw ApiException.Conflict($"Kích thước {ma} đã tồn tại");
        var k = new KichThuoc { MaKichThuoc = ma, TenKichThuoc = req.TenKichThuoc };
        db.KichThuocs.Add(k);
        await db.SaveChangesAsync();
        return StatusCode(201, k.ToDto());
    }

    [HttpPut("kich-thuoc/{ma}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<KichThuocDto> SuaKichThuoc(string ma, KichThuocRequest req)
    {
        var k = await db.KichThuocs.FindAsync(ma.ToUpperInvariant()) ?? throw ApiException.NotFound("Kích thước");
        k.TenKichThuoc = req.TenKichThuoc;
        await db.SaveChangesAsync();
        return k.ToDto();
    }

    [HttpDelete("kich-thuoc/{ma}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> XoaKichThuoc(string ma)
    {
        var k = await db.KichThuocs.FindAsync(ma.ToUpperInvariant()) ?? throw ApiException.NotFound("Kích thước");
        if (await db.ChiTietMons.AnyAsync(c => c.MaKichThuoc == k.MaKichThuoc))
            throw ApiException.Conflict("Kích thước đang được dùng trong bảng giá món");
        db.KichThuocs.Remove(k);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
