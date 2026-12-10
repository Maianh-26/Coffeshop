using System.Globalization;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng NguyenLieu + LichSuKho</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = VaiTros.QuanLy)] // Toàn bộ phần nguyên liệu & kho chỉ dành cho quản lý
public class KhoController(AppDbContext db, KhoService kho) : ControllerBase
{
    /// <summary>GET /nguyen-lieu — kèm dự báo số ngày còn dùng. ?sapHet=true để lấy danh sách cần nhập gấp.</summary>
    [HttpGet("nguyen-lieu")]
    public Task<List<NguyenLieuDto>> DanhSach([FromQuery] bool? sapHet, [FromQuery] bool? dangSuDung) => kho.DanhSach(sapHet, dangSuDung);

    [HttpGet("nguyen-lieu/{id:int}")]
    public Task<NguyenLieuDto> ChiTiet(int id) => kho.Mot(id);

    /// <summary>
    /// Tạo nguyên liệu. soLuongTon &gt; 0 → thành lô đầu tiên (bắt buộc hanSuDung) như một lần nhập kho, ghi LichSuKho NhapHang.
    /// </summary>
    [HttpPost("nguyen-lieu")]
    public async Task<IActionResult> Tao(NguyenLieuRequest req)
    {
        if (req.SoLuongTon > 0 && req.HanSuDung is null)
            throw ApiException.BadRequest("Nhập hạn sử dụng cho tồn kho ban đầu");
        KiemTraLoaiHang(req.LoaiHang!);
        var donVi = DonViHoac400(req.DonViTinh);
        KiemTraSoLuong(req.SoLuongTon, "Tồn ban đầu");
        KiemTraSoLuong(req.MucCanhBaoToiThieu, "Mức cảnh báo");
        await KiemTraTrungTen(req.TenNguyenLieu, null);
        await using var tx = await db.Database.BeginTransactionAsync();
        var nl = new NguyenLieu
        {
            TenNguyenLieu = req.TenNguyenLieu, DonViTinh = donVi, SoLuongTon = 0,
            MucCanhBaoToiThieu = req.MucCanhBaoToiThieu, DangSuDung = true, LoaiHang = req.LoaiHang!,
        };
        db.NguyenLieus.Add(nl);
        await db.SaveChangesAsync();
        db.Entry(nl).State = EntityState.Detached;   // tồn do NhapKho cộng thẳng trong CSDL
        if (req.SoLuongTon > 0)
            await kho.NhapKho(nl.MaNguyenLieu, req.SoLuongTon, req.HanSuDung!.Value, "Tồn kho ban đầu", User.MaNguoiDung());
        if (!req.DangSuDung)
            await db.NguyenLieus.Where(n => n.MaNguyenLieu == nl.MaNguyenLieu)
                .ExecuteUpdateAsync(u => u.SetProperty(n => n.DangSuDung, false));
        await tx.CommitAsync();
        return StatusCode(201, await kho.Mot(nl.MaNguyenLieu));
    }

    /// <summary>Tên hàng kho không trùng hàng khác chưa xóa (so không phân biệt hoa thường theo collation CSDL)</summary>
    private async Task KiemTraTrungTen(string ten, int? boQua)
    {
        if (await db.NguyenLieus.AnyAsync(n => n.TenNguyenLieu == ten.Trim() && n.MaNguyenLieu != boQua))
            throw ApiException.Conflict($"Kho đã có hàng tên \"{ten}\"");
    }

    /// <summary>GET /nguyen-lieu/{id}/lo — lô còn hàng, theo thứ tự trừ kho (FEFO)</summary>
    [HttpGet("nguyen-lieu/{id:int}/lo")]
    public Task<List<LoNguyenLieuDto>> DanhSachLo(int id) => kho.DanhSachLo(id);

    /// <summary>Sửa thông tin. Không sửa trực tiếp SoLuongTon — dùng nhap-kho / xuat-huy để có lịch sử.</summary>
    [HttpPatch("nguyen-lieu/{id:int}")]
    public async Task<NguyenLieuDto> Sua(int id, NguyenLieuCapNhatRequest req)
    {
        var nl = await db.NguyenLieus.FindAsync(id) ?? throw ApiException.NotFound("Nguyên liệu");
        if (req.DangSuDung == false && nl.DangSuDung) await kho.KiemTraCoTheNgungDung(id);
        var loaiHang = req.LoaiHang ?? nl.LoaiHang;
        if (loaiHang != nl.LoaiHang) KiemTraLoaiHang(loaiHang);
        var donViTinh = req.DonViTinh is null ? nl.DonViTinh : DonViHoac400(req.DonViTinh);
        if (req.MucCanhBaoToiThieu is { } muc) KiemTraSoLuong(muc, "Mức cảnh báo");
        // Đơn vị cố định khi đã có lô / lịch sử kho (quy trình kho N5, Đ1-4): đổi "kg" thành "cái" làm sai nghĩa mọi số cũ
        if (donViTinh != nl.DonViTinh
            && (await db.LoNguyenLieus.AnyAsync(l => l.MaNguyenLieu == id) || await db.LichSuKhos.AnyAsync(l => l.MaNguyenLieu == id)))
            throw ApiException.Conflict($"{nl.TenNguyenLieu} đã có hàng nhập / lịch sử kho tính theo \"{nl.DonViTinh}\" — không đổi được đơn vị tính");
        // Đổi loại khi đang nằm trong công thức sẽ làm công thức đó lẫn loại (bánh trong đồ uống, nguyên liệu pha chế gắn cho bánh)
        if (loaiHang != nl.LoaiHang && await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == id))
            throw ApiException.Conflict("Nguyên liệu đang có trong công thức món / định lượng topping — bỏ khỏi đó trước khi đổi loại");
        if (req.TenNguyenLieu is not null && req.TenNguyenLieu != nl.TenNguyenLieu) await KiemTraTrungTen(req.TenNguyenLieu, id);
        nl.LoaiHang = loaiHang;
        nl.TenNguyenLieu = req.TenNguyenLieu ?? nl.TenNguyenLieu;
        nl.DonViTinh = donViTinh;
        nl.MucCanhBaoToiThieu = req.MucCanhBaoToiThieu ?? nl.MucCanhBaoToiThieu;
        nl.DangSuDung = req.DangSuDung ?? nl.DangSuDung;
        await db.SaveChangesAsync();
        return await kho.Mot(id);
    }

    private static void KiemTraLoaiHang(string loaiHang)
    {
        if (!LoaiHangKhos.TatCa.Contains(loaiHang))
            throw ApiException.BadRequest("Loại hàng phải là PHA_CHE (nguyên liệu pha chế) hoặc BAN_SAN (hàng bán sẵn)");
    }

    /// <summary>Đơn vị kho chỉ trong danh sách cố định (quy trình kho 3.10) — trả về dạng chuẩn.</summary>
    private static string DonViHoac400(string donViTinh) =>
        DonViKhos.ChuanHoa(donViTinh)
        ?? throw ApiException.BadRequest($"Đơn vị tính phải là một trong: {string.Join(", ", DonViKhos.TatCa)}");

    private static void KiemTraSoLuong(decimal soLuong, string ten)
    {
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest($"{ten} chỉ được tối đa 3 chữ số sau dấu phẩy");
    }

    /// <summary>
    /// DELETE /nguyen-lieu/{id} — hàng biến khỏi mọi danh sách (quy trình 08/12/2026): chặn khi còn trong công thức của món /
    /// topping chưa xóa (kể cả hàng riêng của món bánh — xóa món thì hàng xóa theo); chưa có lô / lịch sử kho → xóa hẳn,
    /// có rồi → DaXoa = 1 (lịch sử kho giữ nguyên). Còn hàng trong kho → 409: phải xuất hủy hết trước, để mọi lượng hàng
    /// rời kho đều có dòng lịch sử (quy trình kho N2, Đ1-3).
    /// </summary>
    [HttpDelete("nguyen-lieu/{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        var nl = await db.NguyenLieus.FindAsync(id) ?? throw ApiException.NotFound("Nguyên liệu");
        var mons = await (from ct in db.CongThucMons
                          join c in db.ChiTietMons on ct.MaChiTietMon equals c.MaChiTietMon
                          join m in db.Mons on c.MaTenMon equals m.MaTenMon
                          where ct.MaNguyenLieu == id
                          select m.TenMon).Distinct().ToListAsync();
        var toppings = await (from ct in db.CongThucMons
                              join t in db.Toppings on ct.MaTopping equals t.MaTopping
                              where ct.MaNguyenLieu == id
                              select "topping " + t.TenTopping).Distinct().ToListAsync();
        var dangDung = mons.Order().Concat(toppings.Order()).ToList();
        if (dangDung.Count > 0)
            throw ApiException.Conflict(nl.LoaiHang == LoaiHangKhos.BanSan
                ? $"Hàng của món {string.Join(", ", mons)} — xóa món đó thì hàng xóa theo"
                : $"Đang dùng trong công thức: {string.Join(", ", dangDung)}. Bỏ nguyên liệu khỏi các công thức đó trước khi xóa.");
        if (nl.SoLuongTon > 0)
            throw ApiException.Conflict(
                $"Còn {nl.SoLuongTon.ToString("#,##0.###", CultureInfo.GetCultureInfo("vi-VN"))} {nl.DonViTinh} {nl.TenNguyenLieu} trong kho — xuất hủy hết trước khi xóa");
        await db.XoaNguyenLieu(nl);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>PATCH /nguyen-lieu/{id}/lo/{maLo} — sửa hạn sử dụng của một lô (nhập sai hạn). Hạn không trước ngày nhập.</summary>
    [HttpPatch("nguyen-lieu/{id:int}/lo/{maLo:int}")]
    public async Task<LoNguyenLieuDto> SuaLo(int id, int maLo, LoCapNhatRequest req)
    {
        var lo = await db.LoNguyenLieus.FirstOrDefaultAsync(l => l.MaLo == maLo && l.MaNguyenLieu == id
                                                                 && db.NguyenLieus.Any(n => n.MaNguyenLieu == id))
                 ?? throw ApiException.NotFound("Lần nhập hàng");
        var han = GioViet.TuClient(req.HanSuDung!.Value).Date;
        if (han < lo.NgayNhap.Date) throw ApiException.BadRequest("Hạn sử dụng không được trước ngày nhập");
        lo.HanSuDung = han;
        await db.SaveChangesAsync();
        return new LoNguyenLieuDto(lo.MaLo, lo.MaNguyenLieu, lo.NgayNhap, lo.HanSuDung, lo.SoLuongNhap, lo.SoLuongCon,
            lo.GhiChu, TinhTrangHans.Cua(lo.HanSuDung, GioViet.Today));
    }

    /// <summary>POST /nguyen-lieu/{id}/nhap-kho — tạo lô mới (bắt buộc hạn sử dụng), cộng tồn + ghi LichSuKho 'NhapHang'</summary>
    [HttpPost("nguyen-lieu/{id:int}/nhap-kho")]
    public Task<NguyenLieuDto> NhapKho(int id, NhapKhoRequest req) =>
        kho.NhapKho(id, req.SoLuong!.Value, req.HanSuDung!.Value, req.GhiChu, User.MaNguoiDung());

    /// <summary>POST /nguyen-lieu/{id}/xuat-huy — trừ phần quá hạn trước rồi hạn gần trước (hỏng, đổ vỡ, quá hạn), bắt buộc lý do + ghi LichSuKho 'XuatHuy'</summary>
    [HttpPost("nguyen-lieu/{id:int}/xuat-huy")]
    public Task<NguyenLieuDto> XuatHuy(int id, XuatHuyRequest req) =>
        kho.XuatHuy(id, req.SoLuong!.Value, req.GhiChu!, User.MaNguoiDung());

    /// <summary>GET /lich-su-kho — nhật ký nhập/xuất/tiêu hao</summary>
    [HttpGet("lich-su-kho")]
    public async Task<Paged<LichSuKhoDto>> LichSu([FromQuery] LichSuKhoQuery q)
    {
        var query = db.LichSuKhos.AsNoTracking().IgnoreQueryFilters().Include(l => l.NguyenLieu).Include(l => l.NguoiDung).Include(l => l.Lo).AsQueryable();
        if (q.MaNguyenLieu is { } nl) query = query.Where(l => l.MaNguyenLieu == nl);
        if (q.LoaiGiaoDich is not null) query = query.Where(l => l.LoaiGiaoDich == q.LoaiGiaoDich);
        if (q.TuNgay is { } tu) query = query.Where(l => l.ThoiGian >= tu);
        if (q.DenNgay is { } den) query = query.Where(l => l.ThoiGian <= den);
        // Plan lập cho "Hôm nay" dùng lại cho 1 năm: 1,25 s → 0,23 s (xem RecompileInterceptor)
        var total = await query.TagWith(RecompileInterceptor.Tag).CountAsync();
        var rows = await query.OrderByDescending(l => l.ThoiGian).ThenByDescending(l => l.MaLichSu)
            .Skip(q.Skip).Take(q.Limit).ToListAsync();
        return new Paged<LichSuKhoDto>(rows.Select(l => l.ToDto()).ToList(), PhanTrang.Of(q.Page, q.Limit, total));
    }
}
