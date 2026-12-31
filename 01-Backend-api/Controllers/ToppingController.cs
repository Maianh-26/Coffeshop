using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>
/// Bảng Topping + CongThucMon của topping. Topping là một món hàng trong kho (chủ quán 29/12/2026): mỗi topping có đúng 1 hàng
/// pha chế riêng cùng tên, hệ thống tự gắn / đổi tên / xóa theo topping — người dùng chỉ nhập lượng cho 1 phần và đơn vị.
/// </summary>
[ApiController]
[Route("api/v1/topping")]
public class ToppingController(AppDbContext db) : ControllerBase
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
        if (await db.Toppings.AnyAsync(t => t.TenTopping == ten && t.MaTopping != boQua))
            throw ApiException.Conflict($"Đã có topping tên \"{ten}\"");
    }

    [HttpPost, Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Tao(ToppingRequest req)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = new Topping();
        await Ghi(t, req);
        db.Toppings.Add(t);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return StatusCode(201, await Dto(t));
    }

    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<ToppingDto> Sua(int id, ToppingRequest req)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await Tim(id);
        await Ghi(t, req);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Dto(t);
    }

    /// <summary>Kiểm tra rồi ghi topping cùng hàng kho và định lượng của nó. Gọi trong transaction. Chưa SaveChanges.</summary>
    private async Task Ghi(Topping t, ToppingRequest req)
    {
        MenuService.KiemTraGia("Giá thêm", req.GiaThem!.Value);
        var luong = req.LuongMotPhan!.Value;
        if (luong != decimal.Truncate(luong)) throw ApiException.BadRequest("Lượng cho 1 phần nhập số nguyên (gam, ml)");
        var ten = req.TenTopping.Trim();
        await KiemTraTrungTen(ten, t.MaTopping);

        var hang = await HangKho(t, ten, req.DonViCongThuc!);
        if (!req.NgungBan) hang.DangSuDung = true;

        (t.TenTopping, t.GiaThem, t.ConHang, t.NgungBan) = (ten, req.GiaThem.Value, req.ConHang, req.NgungBan);
        var dinhLuong = t.CongThucs.FirstOrDefault();
        if (dinhLuong is null) t.CongThucs.Add(dinhLuong = new CongThucMon());
        db.CongThucMons.RemoveRange(t.CongThucs.Where(c => c != dinhLuong).ToList());   // topping chỉ có 1 dòng
        (dinhLuong.NguyenLieu, dinhLuong.LuongSuDung) = (hang, luong);
    }

    /// <summary>Hàng kho riêng của topping = hàng đang gắn và cùng tên. null: chưa có (topping mới, dữ liệu cũ gắn nhầm hàng khác tên).</summary>
    private async Task<NguyenLieu?> HangRieng(Topping t)
    {
        var maDangGan = t.CongThucs.Select(c => c.MaNguyenLieu).ToList();
        return await db.NguyenLieus.FirstOrDefaultAsync(n => maDangGan.Contains(n.MaNguyenLieu) && n.TenNguyenLieu == t.TenTopping);
    }

    /// <summary>
    /// Hàng kho cho topping tên <paramref name="ten"/>: hàng riêng đang có (đổi tên theo topping), không thì hàng pha chế trùng tên
    /// chưa topping nào dùng, không thì tạo hàng mới tồn 0. Trùng tên với hàng không dùng được → 409. Chưa SaveChanges.
    /// </summary>
    private async Task<NguyenLieu> HangKho(Topping t, string ten, string donViCongThuc)
    {
        var donViTinh = DonViKhos.TuDonViCongThuc(donViCongThuc)
                        ?? throw ApiException.BadRequest("Đơn vị của lượng cho 1 phần phải là gam hoặc ml");
        var hangRieng = await HangRieng(t);
        var maRieng = hangRieng?.MaNguyenLieu;
        var trungTen = await db.NguyenLieus.FirstOrDefaultAsync(n => n.TenNguyenLieu == ten && n.MaNguyenLieu != maRieng);

        if (trungTen is not null)
        {
            if (hangRieng is not null || trungTen.LoaiHang != LoaiHangKhos.PhaChe)
                throw ApiException.Conflict($"Kho đã có hàng tên \"{trungTen.TenNguyenLieu}\"");
            // Dữ liệu cũ: topping khác tên đang gắn nhầm hàng này; sửa và lưu topping đó thì nó gắn lại đúng hàng của mình
            var dangGiu = await db.Toppings.Where(x => x.MaTopping != t.MaTopping && x.CongThucs.Any(c => c.MaNguyenLieu == trungTen.MaNguyenLieu))
                .Select(x => x.TenTopping).FirstOrDefaultAsync();
            if (dangGiu is not null)
                throw ApiException.Conflict($"Hàng {trungTen.TenNguyenLieu} trong kho đang gắn cho topping {dangGiu} — sửa và lưu topping đó trước");
        }

        var hang = hangRieng ?? trungTen;
        if (hang is null) return new NguyenLieu { TenNguyenLieu = ten, DonViTinh = donViTinh, MucCanhBaoToiThieu = MucCanhBaoMacDinh };

        // Đơn vị cố định khi đã có hàng / lịch sử kho / công thức khác dùng, như khi sửa ở trang Kho
        if (hang.DonViTinh != donViTinh
            && (await KhoService.KhoaVaDocTon(db, hang.MaNguyenLieu) > 0 || await db.LichSuKhos.AnyAsync(l => l.MaNguyenLieu == hang.MaNguyenLieu)
                || await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == hang.MaNguyenLieu && c.MaTopping != t.MaTopping)))
            throw ApiException.Conflict($"Kho đang tính {hang.TenNguyenLieu} theo {hang.DonViTinh} — không đổi sang {donViCongThuc} được");
        (hang.TenNguyenLieu, hang.DonViTinh) = (ten, donViTinh);
        return hang;
    }

    /// <summary>Mức cảnh báo của hàng tự tạo (kg / lít), bằng mức của phần lớn topping đang có; sửa ở trang Kho.</summary>
    private const decimal MucCanhBaoMacDinh = 0.5m;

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
    /// chưa từng bán → xóa hẳn, đã bán → DaXoa = 1 (đơn cũ, báo cáo giữ nguyên). Bỏ định lượng; hàng kho riêng xóa theo
    /// (còn hàng trong kho → 409, xuất hủy hết trước), trừ khi công thức khác còn dùng.
    /// </summary>
    [HttpDelete("{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Xoa(int id)
    {
        var t = await Tim(id);
        await XoaDuLieu.ChanNeuCoDonChuaXong(
            db.DonChuaXong().Where(d => d.ChiTiets.Any(c => c.Toppings.Any(x => x.MaTopping == id))), "Topping");
        var hang = await HangRieng(t);

        await using var tx = await db.Database.BeginTransactionAsync();
        db.CongThucMons.RemoveRange(t.CongThucs);
        if (await db.ChiTietDonHangToppings.AnyAsync(x => x.MaTopping == id)) t.DaXoa = true;
        else db.Toppings.Remove(t);
        await db.SaveChangesAsync();

        if (hang is not null && !await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == hang.MaNguyenLieu))
        {
            await db.XoaNguyenLieu(hang);
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return NoContent();
    }

    [HttpGet("{id:int}/cong-thuc"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<List<CongThucDongDto>> CongThuc(int id)
    {
        var congThuc = (await Tim(id)).CongThucs.OrderBy(c => c.MaCongThuc).ToList();
        return congThuc.ToDto(await db.TinhTonDungDuoc(congThuc.Select(c => c.MaNguyenLieu).ToList()));
    }
}
