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
        new(d.MaDanhMuc, d.TenDanhMuc, d.KieuMon, await db.Mons.CountAsync(m => m.MaDanhMuc == d.MaDanhMuc && !m.NgungBan));

    [HttpGet("danh-muc"), AllowAnonymous]
    public async Task<List<DanhMucDto>> DanhSach() =>
        await db.DanhMucs.OrderBy(d => d.TenDanhMuc)
            .Select(d => new DanhMucDto(d.MaDanhMuc, d.TenDanhMuc, d.KieuMon, d.Mons.Count(m => !m.NgungBan)))
            .ToListAsync();

    [HttpGet("danh-muc/{id:int}"), AllowAnonymous]
    public async Task<DanhMucDto> ChiTiet(int id) => await Dto(await Tim(id));

    [HttpPost("danh-muc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(DanhMucRequest req)
    {
        var d = new DanhMuc { TenDanhMuc = req.TenDanhMuc, KieuMon = req.KieuMon! };
        db.DanhMucs.Add(d);
        await db.SaveChangesAsync();
        return StatusCode(201, await Dto(d));
    }

    [HttpPut("danh-muc/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<DanhMucDto> Sua(int id, DanhMucRequest req)
    {
        var d = await Tim(id);
        d.TenDanhMuc = req.TenDanhMuc;
        if (d.KieuMon != req.KieuMon) await DoiKieuMon(d, req.KieuMon!);
        await db.SaveChangesAsync();
        return await Dto(d);
    }

    /// <summary>
    /// Đổi kiểu món của danh mục: đưa các món của danh mục về đúng kiểu mới (cùng lần lưu).
    /// Sang kiểu một giá → tắt các size khác M (không xóa vì đơn cũ tham chiếu); sang bán sẵn → xóa công thức không hợp bánh
    /// (khác đúng 1 dòng định lượng 1) — món đó chưa bán được tới khi gắn hàng kho ở PATCH /mon (chủ quán 07/12/2026).
    /// Mọi kiểu: công thức khác loại hàng của kiểu mới bị xóa (<see cref="XoaCongThucSaiLoai"/>).
    /// Sang THEO_SIZE → giữ giá (món đang có Size M, thêm Size L ở form món nếu cần).
    /// </summary>
    private async Task DoiKieuMon(DanhMuc d, string kieuMoi)
    {
        d.KieuMon = kieuMoi;
        if (KieuMons.MotGia(kieuMoi))
        {
            // Món một giá bán bằng dòng Size M: món đang bán mà chưa có Size M đang bán thì đổi xong sẽ không bán được → chặn
            var thieuM = await db.Mons
                .Where(m => m.MaDanhMuc == d.MaDanhMuc && !m.NgungBan
                            && !m.ChiTietMons.Any(c => c.MaKichThuoc == KieuMons.KichThuocMacDinh && c.DangApDung))
                .Select(m => m.TenMon).ToListAsync();
            if (thieuM.Count > 0)
                throw ApiException.BadRequest($"Món {string.Join(", ", thieuM)} chưa có giá Size M — thêm giá Size M cho món trước khi đổi kiểu danh mục");
        }
        var ctms = await db.ChiTietMons.Include(c => c.CongThucs).ThenInclude(ct => ct.NguyenLieu)
            .Where(c => c.Mon!.MaDanhMuc == d.MaDanhMuc).ToListAsync();
        if (KieuMons.MotGia(kieuMoi))
            foreach (var c in ctms.Where(c => c.MaKichThuoc != KieuMons.KichThuocMacDinh)) c.DangApDung = false;
        if (kieuMoi == KieuMons.BanSan)
            foreach (var c in ctms.Where(c => !(c.CongThucs.Count == 1 && c.CongThucs[0].LuongSuDung == 1)))
                db.CongThucMons.RemoveRange(c.CongThucs);
        XoaCongThucSaiLoai(ctms, kieuMoi);
    }

    /// <summary>
    /// Công thức có nguyên liệu khác loại hàng của kiểu món mới (bánh → đồ uống: đang gắn hàng bán sẵn; đồ uống → bánh:
    /// đang dùng nguyên liệu pha chế) thì xóa — món đó chưa bán được tới khi nhập lại ở form Sửa món.
    /// </summary>
    private void XoaCongThucSaiLoai(List<ChiTietMon> ctms, string kieuMoi)
    {
        var loaiHang = LoaiHangKhos.ChoKieuMon(kieuMoi);
        foreach (var c in ctms.Where(c => c.CongThucs.Any(ct => ct.NguyenLieu!.LoaiHang != loaiHang)))
            db.CongThucMons.RemoveRange(c.CongThucs);
    }

    [HttpDelete("danh-muc/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var d = await Tim(id);
        var n = await db.Mons.CountAsync(m => m.MaDanhMuc == id);
        if (n > 0) throw ApiException.Conflict($"Danh mục còn {n} món (kể cả món ngừng bán), hãy chuyển món sang danh mục khác trước");
        db.DanhMucs.Remove(d);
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
