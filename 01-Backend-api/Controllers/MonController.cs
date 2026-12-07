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
        var tonDungDuoc = await db.TinhTonDungDuoc();
        IEnumerable<MonDto> items = (await query.ToListAsync()).Select(m => m.ToDto(now, tonDungDuoc));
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
    /// <summary>Kiểu món của danh mục (404 nếu không có danh mục).</summary>
    private async Task<string> KieuMonCua(int maDanhMuc) =>
        await db.DanhMucs.Where(d => d.MaDanhMuc == maDanhMuc).Select(d => d.KieuMon).FirstOrDefaultAsync()
        ?? throw ApiException.NotFound("Danh mục");

    /// <summary>
    /// Kiểm danh sách giá gửi lên theo kiểu món của danh mục (chủ quán chốt 03/12/2026):
    ///  - THEO_SIZE (trà sữa): bắt buộc Size M đang bán, Size L tùy món, mỗi size có công thức;
    ///  - CONG_THUC_CO_DINH (cà phê, trà): đúng 1 giá (lưu ở size M), có công thức;
    ///  - BAN_SAN (bánh): đúng 1 giá (size M), gắn đúng 1 nguyên liệu kho, định lượng 1 (chủ quán 07/12/2026 — 1 món = 1 cái
    ///    trong kho, để hết bánh thì hết món và trừ kho theo lô khi bắt đầu pha).
    /// Rồi kiểm nguyên liệu trong công thức (KiemTraCongThuc).
    /// </summary>
    private async Task KiemTraKichThuoc(string kieuMon, List<GiaSizeRequest> kichThuoc)
    {
        var list = kichThuoc.Select(k => k.MaKichThuoc.ToUpperInvariant()).ToList();
        if (list.Distinct().Count() != list.Count) throw ApiException.BadRequest("Mỗi kích thước chỉ khai báo một lần");
        var coSan = await db.KichThuocs.Select(k => k.MaKichThuoc).ToListAsync();
        var thieu = list.Except(coSan).ToList();
        if (thieu.Count > 0) throw ApiException.NotFound($"Kích thước {string.Join(", ", thieu)}");

        static bool LaM(GiaSizeRequest k) => string.Equals(k.MaKichThuoc, KieuMons.KichThuocMacDinh, StringComparison.OrdinalIgnoreCase);
        if (KieuMons.MotGia(kieuMon))
        {
            if (kichThuoc.Count != 1 || !LaM(kichThuoc[0]) || !kichThuoc[0].DangApDung)
                throw ApiException.BadRequest("Món của danh mục này chỉ có một giá, không chọn size — gửi đúng 1 giá (size M)");
        }
        else if (!kichThuoc.Any(k => k.DangApDung && LaM(k)))
            throw ApiException.BadRequest("Món phải có giá size M (size cố định của quán); size L thêm nếu món có");

        if (kieuMon == KieuMons.BanSan)
        {
            if (kichThuoc.Any(k => !GanKhoBanSan(k.CongThuc)))
                throw ApiException.BadRequest(BanSanPhaiGanKho);
        }
        else if (kichThuoc.Any(k => k.CongThuc is not { Count: > 0 }))
            throw ApiException.BadRequest("Món pha chế phải có công thức (ít nhất 1 nguyên liệu)");
        await menu.KiemTraCongThuc(kichThuoc.Select(k => k.CongThuc!), LoaiHangKhos.ChoKieuMon(kieuMon));
    }

    private const string BanSanPhaiGanKho = "Món bán sẵn (bánh) phải gắn đúng 1 hàng bán sẵn trong kho, định lượng 1";

    /// <summary>Món bán sẵn: công thức đúng 1 dòng, định lượng 1 (1 món = 1 đơn vị của nguyên liệu kho đó).</summary>
    private static bool GanKhoBanSan(IReadOnlyCollection<CongThucDongRequest>? congThuc) =>
        congThuc is { Count: 1 } && congThuc.First().LuongSuDung == 1;

    private static bool GanKhoBanSan(ICollection<CongThucMon> congThuc) =>
        congThuc.Count == 1 && congThuc.First().LuongSuDung == 1;

    /// <summary>Đổi danh mục mà không gửi giá mới: giá / công thức đang có phải hợp kiểu món của danh mục mới
    /// (kể cả loại hàng: bánh → đồ uống thì công thức đang là hàng bán sẵn, phải gửi công thức mới).</summary>
    private async Task KiemTraMonHienCo(Mon m, string kieuMon)
    {
        var dangBan = m.ChiTietMons.Where(c => c.DangApDung).ToList();
        if (KieuMons.MotGia(kieuMon) && dangBan.Any(c => c.MaKichThuoc != KieuMons.KichThuocMacDinh))
            throw ApiException.BadRequest("Danh mục mới chỉ cho một giá — gửi kèm giá mới của món (bỏ size L)");
        if (kieuMon == KieuMons.BanSan && dangBan.Any(c => !GanKhoBanSan(c.CongThucs)))
            throw ApiException.BadRequest("Danh mục mới là món bán sẵn — gửi kèm giá mới của món và nguyên liệu kho (định lượng 1)");
        if (kieuMon != KieuMons.BanSan && dangBan.Any(c => c.CongThucs.Count == 0))
            throw ApiException.BadRequest("Danh mục mới là món pha chế — gửi kèm công thức của món");
        var maNls = dangBan.SelectMany(c => c.CongThucs).Select(ct => ct.MaNguyenLieu).Distinct().ToList();
        var loaiHang = LoaiHangKhos.ChoKieuMon(kieuMon);
        if (await db.NguyenLieus.AnyAsync(n => maNls.Contains(n.MaNguyenLieu) && n.LoaiHang != loaiHang))
            throw ApiException.BadRequest(kieuMon == KieuMons.BanSan
                ? "Danh mục mới là món bán sẵn — gửi kèm giá mới của món và hàng bán sẵn trong kho"
                : "Danh mục mới là món pha chế — gửi kèm công thức của món (nguyên liệu pha chế)");
    }

    /// <summary>POST /mon — tạo món kèm giá (và công thức) theo kiểu món của danh mục, một lần lưu</summary>
    [HttpPost("mon"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<IActionResult> Tao(MonTaoRequest req)
    {
        await KiemTraKichThuoc(await KieuMonCua(req.MaDanhMuc!.Value), req.KichThuoc);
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
        var kieuMon = await KieuMonCua(req.MaDanhMuc ?? m.MaDanhMuc);
        if (req.KichThuoc is not null) await KiemTraKichThuoc(kieuMon, req.KichThuoc);
        else if (req.MaDanhMuc is { } dm && dm != m.MaDanhMuc) await KiemTraMonHienCo(m, kieuMon);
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
    /// <summary>PUT /mon/{id}/kich-thuoc — thêm/sửa giá + công thức từng size (theo kiểu món của danh mục). Size không gửi lên sẽ bị tắt (DangApDung = 0),
    /// không xóa vật lý vì ChiTietDonHang tham chiếu tới.</summary>
    [HttpPut("mon/{id:int}/kich-thuoc"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<MonDto> CapNhatGia(int id, [MinLength(1), MaxLength(10)] List<GiaSizeRequest> req)
    {
        var m = await menu.TimMonDeGhi(id) ?? throw ApiException.NotFound("Món");
        await KiemTraKichThuoc(await KieuMonCua(m.MaDanhMuc), req);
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
        var ct = await db.ChiTietMons.Include(c => c.CongThucs).Include(c => c.Mon!.DanhMuc)
                     .FirstOrDefaultAsync(c => c.MaChiTietMon == maChiTietMon)
                 ?? throw ApiException.NotFound("Chi tiết món");
        var kieuMon = ct.Mon?.DanhMuc?.KieuMon ?? KieuMons.TheoSize;
        if (kieuMon == KieuMons.BanSan && !GanKhoBanSan(req)) throw ApiException.BadRequest(BanSanPhaiGanKho);
        await menu.KiemTraCongThuc([req], LoaiHangKhos.ChoKieuMon(kieuMon));
        menu.GhiCongThuc(ct.CongThucs, req);
        await db.SaveChangesAsync();
        return await CongThuc(maChiTietMon);
    }
}
