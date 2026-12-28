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

    /// <summary>Tên topping không trùng topping khác chưa xóa (so không phân biệt hoa thường theo collation CSDL)</summary>
    private async Task KiemTraTrungTen(string ten, int? boQua)
    {
        if (await db.Toppings.AnyAsync(t => t.TenTopping == ten.Trim() && t.MaTopping != boQua))
            throw ApiException.Conflict($"Đã có topping tên \"{ten}\"");
    }

    [HttpPost, Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(ToppingRequest req)
    {
        MenuService.KiemTraGia("Giá thêm", req.GiaThem!.Value);
        await KiemTraTrungTen(req.TenTopping, null);
        var t = new Topping { TenTopping = req.TenTopping, GiaThem = req.GiaThem.Value, ConHang = req.ConHang, NgungBan = req.NgungBan };
        if (req.CongThuc is not null) await GhiDinhLuong(t, req.CongThuc);
        db.Toppings.Add(t);
        await db.SaveChangesAsync();
        return StatusCode(201, await Dto(t));
    }

    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<ToppingDto> Sua(int id, ToppingRequest req)
    {
        MenuService.KiemTraGia("Giá thêm", req.GiaThem!.Value);
        var t = await Tim(id);
        if (req.TenTopping != t.TenTopping) await KiemTraTrungTen(req.TenTopping, id);
        // P8: mở bán lại với định lượng đang có; gửi kèm định lượng mới thì GhiDinhLuong kiểm định lượng đó
        if (!req.NgungBan && t.NgungBan && req.CongThuc is null) await menu.KiemTraMoBanLai(null, id);
        (t.TenTopping, t.GiaThem, t.ConHang, t.NgungBan) = (req.TenTopping, req.GiaThem.Value, req.ConHang, req.NgungBan);
        if (req.CongThuc is not null) await GhiDinhLuong(t, req.CongThuc);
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

    /// <summary>
    /// DELETE /topping/{id} — topping biến khỏi mọi danh sách (quy trình 08/12/2026): chặn khi còn trong đơn chưa xong;
    /// chưa từng bán → xóa hẳn, đã bán → DaXoa = 1 (đơn cũ, báo cáo giữ nguyên). Bỏ định lượng.
    /// </summary>
    [HttpDelete("{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var t = await Tim(id);
        await XoaDuLieu.ChanNeuCoDonChuaXong(
            db.DonChuaXong().Where(d => d.ChiTiets.Any(c => c.Toppings.Any(x => x.MaTopping == id))), "Topping");
        db.CongThucMons.RemoveRange(t.CongThucs);
        if (await db.ChiTietDonHangToppings.AnyAsync(x => x.MaTopping == id)) t.DaXoa = true;
        else db.Toppings.Remove(t);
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
    public async Task<List<CongThucDongDto>> LuuCongThuc(int id, [MaxLength(50), KhongDongRong] List<CongThucDongRequest> req)
    {
        var t = await Tim(id);
        await GhiDinhLuong(t, req);
        await db.SaveChangesAsync();
        return await CongThuc(id);
    }

    /// <summary>Định lượng topping: đúng 1 nguyên liệu pha chế + lượng cho 1 phần (chủ quán 07/12/2026). Chưa SaveChanges.</summary>
    private async Task GhiDinhLuong(Topping t, List<CongThucDongRequest> req)
    {
        if (req.Count != 1) throw ApiException.BadRequest("Topping gắn đúng 1 nguyên liệu pha chế trong kho (lượng dùng cho 1 phần)");
        await menu.KiemTraCongThuc([req], LoaiHangKhos.PhaChe);
        menu.GhiCongThuc(t.CongThucs, req);
    }
}
