using System.ComponentModel.DataAnnotations;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>Bảng TenMon + ChiTietMon (giá theo size) + CongThucMon của món</summary>
[ApiController]
[Route("api/v1")]
public class MonController(AppDbContext db, MenuService menu) : ControllerBase
{
    // ============================================================ ĐỌC (công khai — tablet của khách)
    /// <summary>GET /mon — menu kèm giá theo size, giá sau khuyến mãi, trạng thái còn bán</summary>
    [HttpGet("mon"), AllowAnonymous]
    public async Task<Paged<MonDto>> DanhSach([FromQuery] MonQuery q)
    {
        var now = GioViet.Now;
        var query = menu.MonDayDu();
        if (!q.BaoGomNgungBan) query = query.Where(m => !m.NgungBan);
        if (q.MaDanhMuc is { } dm) query = query.Where(m => m.MaDanhMuc == dm);
        if (!string.IsNullOrWhiteSpace(q.TuKhoa)) query = query.Where(m => m.TenMon.Contains(q.TuKhoa));

        // Menu quán cà phê có quy mô nhỏ → tính giá KM / tồn kho trong bộ nhớ
        IEnumerable<MonDto> items = (await query.ToListAsync()).Select(m => m.ToDto(now));
        if (q.CoTheBan is { } ctb) items = items.Where(m => m.CoTheBan == ctb);
        if (q.DangKhuyenMai is { } km) items = items.Where(m => (m.KhuyenMai?.DangApDung ?? false) == km);

        decimal GiaThapNhat(MonDto m) => m.KichThuoc.Where(s => s.DangApDung).Select(s => s.GiaSauGiam).DefaultIfEmpty(0).Min();
        if (q.SapXep == "ban_chay")
        {
            var daBan = await menu.SoLuongDaBan(now.AddDays(-30));
            items = items.OrderByDescending(m => daBan.GetValueOrDefault(m.MaTenMon)).ThenBy(m => m.TenMon);
        }
        else
        {
            items = q.SapXep switch
            {
                "gia_tang" => items.OrderBy(GiaThapNhat),
                "gia_giam" => items.OrderByDescending(GiaThapNhat),
                _ => items.OrderBy(m => m.TenMon),
            };
        }
        var list = items.ToList();
        return new Paged<MonDto>(list.Skip(q.Skip).Take(q.Limit).ToList(), PhanTrang.Of(q.Page, q.Limit, list.Count));
    }

    [HttpGet("mon/{id:int}"), AllowAnonymous]
    public Task<MonDto> ChiTiet(int id) => menu.LayMonDto(id);

    // ============================================================ GHI (QuanLy)
    private const string KichThuocMacDinh = "M";

    private async Task KiemTraThamChieu(int? maDanhMuc, List<GiaSizeRequest>? kichThuoc)
    {
        var sizes = kichThuoc?.Select(k => k.MaKichThuoc);
        if (maDanhMuc is { } dm && !await db.DanhMucs.AnyAsync(d => d.MaDanhMuc == dm)) throw ApiException.NotFound("Danh mục");
        if (sizes is not null)
        {
            var list = sizes.Select(s => s.ToUpperInvariant()).ToList();
            if (list.Distinct().Count() != list.Count) throw ApiException.BadRequest("Mỗi kích thước chỉ khai báo một lần");
            var coSan = await db.KichThuocs.Select(k => k.MaKichThuoc).ToListAsync();
            var thieu = list.Except(coSan).ToList();
            if (thieu.Count > 0) throw ApiException.NotFound($"Kích thước {string.Join(", ", thieu)}");
            // Chủ quán chốt 03/12/2026: size M là size cố định của mọi món (tạo đơn chọn sẵn M), size L thêm nếu món có
            if (!kichThuoc!.Any(k => k.DangApDung && string.Equals(k.MaKichThuoc, KichThuocMacDinh, StringComparison.OrdinalIgnoreCase)))
                throw ApiException.BadRequest("Món phải có giá size M (size cố định của quán); size L thêm nếu món có");
            await menu.KiemTraCongThuc(kichThuoc!.Select(k => k.CongThuc!));
        }
    }

    /// <summary>POST /mon — tạo món kèm giá và công thức từng size (một lần lưu, không có món thiếu công thức)</summary>
    [HttpPost("mon"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(MonTaoRequest req)
    {
        await KiemTraThamChieu(req.MaDanhMuc, req.KichThuoc);
        var mon = new Mon { MaDanhMuc = req.MaDanhMuc!.Value, TenMon = req.TenMon, HinhAnh = req.HinhAnh };
        menu.GhiKichThuoc(mon, req.KichThuoc);
        db.Mons.Add(mon);
        await db.SaveChangesAsync();
        return StatusCode(201, await menu.LayMonDto(mon.MaTenMon));
    }

    /// <summary>PATCH /mon/{id} — sửa thông tin, ngừng/mở bán, còn hàng,
    /// giá + công thức từng size — tất cả trong một lần lưu</summary>
    [HttpPatch("mon/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<MonDto> Sua(int id, MonCapNhatRequest req)
    {
        var m = await menu.TimMonDeGhi(id) ?? throw ApiException.NotFound("Món");
        await KiemTraThamChieu(req.MaDanhMuc, req.KichThuoc);
        // Mở bán lại mà không gửi kèm công thức mới → công thức đang có không được còn nguyên liệu ngừng dùng (P8);
        // gửi kèm kichThuoc thì công thức mới đã được KiemTraCongThuc kiểm ở trên
        if (req.NgungBan == false && m.NgungBan && req.KichThuoc is null) await menu.KiemTraMoBanLai(id, null);
        m.MaDanhMuc = req.MaDanhMuc ?? m.MaDanhMuc;
        m.TenMon = req.TenMon ?? m.TenMon;
        m.HinhAnh = req.HinhAnh ?? m.HinhAnh;
        m.NgungBan = req.NgungBan ?? m.NgungBan;
        m.ConHang = req.ConHang ?? m.ConHang;
        if (req.KichThuoc is not null) menu.GhiKichThuoc(m, req.KichThuoc);
        await db.SaveChangesAsync();
        return await menu.LayMonDto(id);
    }

    /// <summary>POST /mon/anh — tải ảnh món từ máy lên (multipart, trường "file"; JPG / PNG / WEBP ≤ 2 MB).
    /// Trả đường dẫn ảnh để gửi vào hinhAnh khi thêm / sửa món; chưa gắn vào món nào.</summary>
    [HttpPost("mon/anh"), Authorize(Roles = VaiTros.QuanLy)]
    [RequestSizeLimit(AnhMonService.KichThuocToiDa + 64 * 1024), KhongDocFormTruoc]   // dư chỗ cho phần đầu multipart
    public async Task<IActionResult> TaiAnh([FromServices] AnhMonService anh, CancellationToken ct)
    {
        // Đọc form bằng tay (không bind IFormFile) để mọi lỗi đều theo định dạng { error } chung
        if (!Request.HasFormContentType) throw ApiException.BadRequest("Gửi ảnh dạng multipart/form-data, trường \"file\"");
        IFormFile? file;
        try
        {
            file = (await Request.ReadFormAsync(ct)).Files.GetFile("file");
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw ApiException.BadRequest("Ảnh tối đa 2 MB — chọn ảnh nhỏ hơn");
        }
        catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException
                                   || (ex is IOException && !ct.IsCancellationRequested))
        {
            // Multipart hỏng (thiếu boundary, phần đầu sai, body bị cắt) → 400 thay vì 500
            throw ApiException.BadRequest("Gửi ảnh dạng multipart/form-data, trường \"file\"");
        }
        var duongDan = await anh.Luu(file, ct);
        return Created(duongDan, new AnhMonDto(duongDan));
    }

    /// <summary>PATCH /mon/{id}/con-hang — nhân viên báo tạm hết / có hàng lại trong ngày</summary>
    [HttpPatch("mon/{id:int}/con-hang"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<MonDto> ConHang(int id, ConHangRequest req)
    {
        var m = await db.Mons.FindAsync(id) ?? throw ApiException.NotFound("Món");
        m.ConHang = req.ConHang!.Value;
        await db.SaveChangesAsync();
        return await menu.LayMonDto(id);
    }

    /// <summary>DELETE /mon/{id} — xóa mềm: NgungBan = 1 (giữ lịch sử đơn hàng)</summary>
    [HttpDelete("mon/{id:int}"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Xoa(int id)
    {
        var m = await db.Mons.FindAsync(id) ?? throw ApiException.NotFound("Món");
        m.NgungBan = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ============================================================ GIÁ THEO SIZE (ChiTietMon)
    /// <summary>PUT /mon/{id}/kich-thuoc — thêm/sửa giá + công thức từng size. Size không gửi lên sẽ bị tắt (DangApDung = 0),
    /// không xóa vật lý vì ChiTietDonHang tham chiếu tới.</summary>
    [HttpPut("mon/{id:int}/kich-thuoc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<MonDto> CapNhatGia(int id, [MinLength(1), MaxLength(10)] List<GiaSizeRequest> req)
    {
        var m = await menu.TimMonDeGhi(id) ?? throw ApiException.NotFound("Món");
        await KiemTraThamChieu(null, req);
        menu.GhiKichThuoc(m, req);
        await db.SaveChangesAsync();
        return await menu.LayMonDto(id);
    }

    // ============================================================ CÔNG THỨC (CongThucMon theo ChiTietMon)
    [HttpGet("chi-tiet-mon/{maChiTietMon:int}/cong-thuc"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<List<CongThucDongDto>> CongThuc(int maChiTietMon)
    {
        if (!await db.ChiTietMons.AnyAsync(c => c.MaChiTietMon == maChiTietMon)) throw ApiException.NotFound("Chi tiết món");
        return (await db.CongThucMons.Include(c => c.NguyenLieu).Where(c => c.MaChiTietMon == maChiTietMon)
            .OrderBy(c => c.MaCongThuc).ToListAsync()).Select(c => c.ToDto()).ToList();
    }

    /// <summary>PUT /chi-tiet-mon/{id}/cong-thuc — thay toàn bộ định mức của 1 món-size</summary>
    [HttpPut("chi-tiet-mon/{maChiTietMon:int}/cong-thuc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<List<CongThucDongDto>> LuuCongThuc(int maChiTietMon, [MinLength(1), MaxLength(50)] List<CongThucDongRequest> req)
    {
        var ct = await db.ChiTietMons.Include(c => c.CongThucs).FirstOrDefaultAsync(c => c.MaChiTietMon == maChiTietMon)
                 ?? throw ApiException.NotFound("Chi tiết món");
        await menu.KiemTraCongThuc([req]);
        menu.GhiCongThuc(ct.CongThucs, req);
        await db.SaveChangesAsync();
        return await CongThuc(maChiTietMon);
    }
}
