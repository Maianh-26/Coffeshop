using System.ComponentModel.DataAnnotations;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng Topping + CongThucMon của topping</summary>
[ApiController]
[Route("api/v1/topping")]
public class ToppingController(AppDbContext db, MenuService menu) : ControllerBase
{
    private IQueryable<Topping> DayDu() => db.Toppings.Include(t => t.CongThucs).ThenInclude(c => c.NguyenLieu);

    private async Task<Topping> Tim(int id) =>
        await DayDu().FirstOrDefaultAsync(t => t.MaTopping == id) ?? throw ApiException.NotFound("Topping");

    /// <summary>Khách chỉ thấy topping đang phục vụ; quản lý xem tất cả với ?baoGomNgungBan=true</summary>
    [HttpGet, AllowAnonymous]
    public async Task<List<ToppingDto>> DanhSach([FromQuery] bool baoGomNgungBan = false)
    {
        var q = DayDu();
        if (!baoGomNgungBan) q = q.Where(t => !t.NgungBan);
        var tonDungDuoc = await db.TinhTonDungDuoc();
        return (await q.OrderBy(t => t.TenTopping).ToListAsync()).Select(t => t.ToDto(tonDungDuoc)).ToList();
    }

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<ToppingDto> ChiTiet(int id) => await Dto(await Tim(id));

    /// <summary>DTO một topping — tính tồn dùng được của các nguyên liệu trong công thức của nó.</summary>
    private async Task<ToppingDto> Dto(Topping t) =>
        t.ToDto(await db.TinhTonDungDuoc(t.CongThucs.Select(c => c.MaNguyenLieu).ToList()));

    [HttpPost, Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(ToppingRequest req)
    {
        var t = new Topping { TenTopping = req.TenTopping, GiaThem = req.GiaThem!.Value, ConHang = req.ConHang, NgungBan = req.NgungBan };
        db.Toppings.Add(t);
        await db.SaveChangesAsync();
        return StatusCode(201, await Dto(t));
    }

    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<ToppingDto> Sua(int id, ToppingRequest req)
    {
        var t = await Tim(id);
        if (!req.NgungBan && t.NgungBan) await menu.KiemTraMoBanLai(null, id);   // P8: mở bán lại
        (t.TenTopping, t.GiaThem, t.ConHang, t.NgungBan) = (req.TenTopping, req.GiaThem!.Value, req.ConHang, req.NgungBan);
        await db.SaveChangesAsync();
        return await Dto(t);
    }

    /// <summary>Nhân viên báo topping tạm hết / có lại</summary>
    [HttpPatch("{id:int}/con-hang"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<ToppingDto> ConHang(int id, ConHangRequest req)
    {
        var t = await Tim(id);
        t.ConHang = req.ConHang!.Value;
        await db.SaveChangesAsync();
        return await Dto(t);
    }

    /// <summary>Xóa mềm: NgungBan = 1</summary>
    [HttpDelete("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var t = await Tim(id);
        t.NgungBan = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:int}/cong-thuc"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<List<CongThucDongDto>> CongThuc(int id) =>
        (await Tim(id)).CongThucs.OrderBy(c => c.MaCongThuc).Select(c => c.ToDto()).ToList();

    /// <summary>
    /// PUT /topping/{id}/cong-thuc — định lượng topping (chủ quán 07/12/2026): gắn đúng 1 nguyên liệu pha chế trong kho với
    /// lượng dùng cho 1 phần khách thêm, theo đơn vị đo được của nguyên liệu đó (gam, ml…). Chưa gắn thì không bán được.
    /// </summary>
    [HttpPut("{id:int}/cong-thuc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<List<CongThucDongDto>> LuuCongThuc(int id, [MaxLength(50)] List<CongThucDongRequest> req)
    {
        if (req.Count != 1) throw ApiException.BadRequest("Topping gắn đúng 1 nguyên liệu pha chế trong kho (lượng dùng cho 1 phần)");
        var t = await Tim(id);
        await menu.KiemTraCongThuc([req], LoaiHangKhos.PhaChe);
        menu.GhiCongThuc(t.CongThucs, req);
        await db.SaveChangesAsync();
        return await CongThuc(id);
    }
}
