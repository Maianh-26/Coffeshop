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
    ///  - THEO_SIZE (trà sữa): bắt buộc Size M đang bán, Size L tùy món và không rẻ hơn Size M, mỗi size có công thức;
    ///  - CONG_THUC_CO_DINH (cà phê, trà): đúng 1 giá (lưu ở size M), có công thức;
    ///  - BAN_SAN (bánh): đúng 1 giá (size M), không gửi công thức — hệ thống tự gắn hàng kho riêng của món
    ///    (<see cref="GanHangKhoBanSan"/>, quy trình 08/12/2026).
    /// Rồi kiểm nguyên liệu trong công thức đồ uống (KiemTraCongThuc; <paramref name="ngungBan"/> = món đang / sẽ ngừng bán).
    /// </summary>
    private async Task KiemTraKichThuoc(string kieuMon, List<GiaSizeRequest> kichThuoc, bool ngungBan)
    {
        var list = kichThuoc.Select(k => k.MaKichThuoc.ToUpperInvariant()).ToList();
        if (list.Distinct().Count() != list.Count) throw ApiException.BadRequest("Mỗi kích thước chỉ khai báo một lần");
        foreach (var k in kichThuoc) MenuService.KiemTraGia("Giá bán", k.GiaBan!.Value);
        if (kichThuoc.Exists(k => k.GiaBan <= 0)) throw ApiException.BadRequest("Giá bán phải lớn hơn 0 đồng");
        var coSan = await db.KichThuocs.Select(k => k.MaKichThuoc).ToListAsync();
        var thieu = list.Except(coSan).ToList();
        if (thieu.Count > 0) throw ApiException.NotFound($"Kích thước {string.Join(", ", thieu)}");

        static bool LaM(GiaSizeRequest k) => string.Equals(k.MaKichThuoc, KieuMons.KichThuocMacDinh, StringComparison.OrdinalIgnoreCase);
        if (KieuMons.MotGia(kieuMon))
        {
            if (kichThuoc.Count != 1 || !LaM(kichThuoc[0]) || !kichThuoc[0].DangApDung)
                throw ApiException.BadRequest("Món của danh mục này chỉ có một giá, không chọn size — gửi đúng 1 giá (size M)");
        }
        else
        {
            var giaM = kichThuoc.Find(k => k.DangApDung && LaM(k))?.GiaBan
                ?? throw ApiException.BadRequest("Món phải có giá size M (size cố định của quán); size L thêm nếu món có");
            if (kichThuoc.Find(k => k.DangApDung && k.GiaBan < giaM) is { } reHon)
                throw ApiException.BadRequest($"Giá size {reHon.MaKichThuoc.ToUpperInvariant()} không được thấp hơn giá size M");
        }

        if (kieuMon == KieuMons.BanSan) return;
        if (kichThuoc.Any(k => k.CongThuc is not { Count: > 0 }))
            throw ApiException.BadRequest("Món pha chế phải có công thức (ít nhất 1 nguyên liệu)");
        await menu.KiemTraCongThuc(kichThuoc.Select(k => k.CongThuc!), LoaiHangKhos.ChoKieuMon(kieuMon), ngungBan);
    }

    /// <summary>Đổi danh mục mà không gửi giá mới (cùng loại pha chế): giá / công thức đang có phải hợp kiểu món mới.</summary>
    private static void KiemTraMonHienCo(Mon m, string kieuMon)
    {
        var dangBan = m.ChiTietMons.Where(c => c.DangApDung).ToList();
        if (KieuMons.MotGia(kieuMon) && dangBan.Any(c => c.MaKichThuoc != KieuMons.KichThuocMacDinh))
            throw ApiException.BadRequest("Danh mục mới chỉ cho một giá — gửi kèm giá mới của món (bỏ size L)");
    }

    /// <summary>Độ dài cột NguyenLieu.TenNguyenLieu (ngắn hơn TenMon 150): bánh và hàng kho của nó cùng tên.</summary>
    private const int TenHangToiDa = 100;

    /// <summary>
    /// Món bán sẵn (bánh) = hàng bán thẳng (quy trình 08/12/2026): mỗi món có một hàng bán sẵn riêng trong kho, cùng tên, đơn vị
    /// "cái"; công thức mọi size là 1 dòng định lượng 1 trỏ vào hàng đó. Món đã có hàng (kể cả dữ liệu cũ gắn tay) thì giữ.
    /// Đổi tên món → đổi tên hàng nếu hàng chỉ thuộc món này. Món bán lại → hàng dùng lại; món đang ngừng bán thì giữ trạng thái hàng.
    /// Chưa SaveChanges cho công thức; hàng mới được lưu ngay để có mã.
    /// </summary>
    private async Task GanHangKhoBanSan(Mon m, List<GiaSizeRequest> kichThuoc)
    {
        var maNl = m.ChiTietMons.SelectMany(c => c.CongThucs).Select(ct => (int?)ct.MaNguyenLieu).FirstOrDefault();
        var hang = maNl is { } id ? await db.NguyenLieus.FirstOrDefaultAsync(n => n.MaNguyenLieu == id && n.LoaiHang == LoaiHangKhos.BanSan) : null;
        // Đặt tên hàng = tên món khi tạo hàng mới, hoặc đổi tên hàng chỉ thuộc món này → tên đó không được trùng hàng kho khác
        var doiTen = hang is not null && hang.TenNguyenLieu != m.TenMon
                     && !await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == hang.MaNguyenLieu
                                                             && (c.MaTopping != null || db.ChiTietMons.Any(ctm => ctm.MaChiTietMon == c.MaChiTietMon && ctm.MaTenMon != m.MaTenMon)));
        var maHang = hang?.MaNguyenLieu;
        if (hang is null || doiTen)
        {
            if (m.TenMon.Length > TenHangToiDa) throw ApiException.BadRequest($"Tên món bán sẵn tối đa {TenHangToiDa} ký tự");
            if (await db.NguyenLieus.AnyAsync(n => n.TenNguyenLieu == m.TenMon && n.MaNguyenLieu != maHang))
                throw ApiException.Conflict($"Kho đã có hàng tên \"{m.TenMon}\"");
        }
        if (hang is null)
        {
            hang = new NguyenLieu { TenNguyenLieu = m.TenMon, DonViTinh = "cái", LoaiHang = LoaiHangKhos.BanSan };
            db.NguyenLieus.Add(hang);
            await db.SaveChangesAsync();
        }
        else if (doiTen) hang.TenNguyenLieu = m.TenMon;
        if (!m.NgungBan) hang.DangSuDung = true;
        foreach (var k in kichThuoc) k.CongThuc = [new CongThucDongRequest { MaNguyenLieu = hang.MaNguyenLieu, LuongSuDung = 1 }];
    }

    /// <summary>Tên món không trùng món khác chưa xóa (so không phân biệt hoa thường theo collation CSDL)</summary>
    private async Task KiemTraTrungTen(string ten, int? boQua)
    {
        if (await db.Mons.AnyAsync(x => x.TenMon == ten.Trim() && x.MaTenMon != boQua))
            throw ApiException.Conflict($"Đã có món tên \"{ten}\"");
    }

    /// <summary>POST /mon — tạo món kèm giá (và công thức) theo kiểu món của danh mục, một lần lưu</summary>
    [HttpPost("mon"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Tao(MonTaoRequest req)
    {
        var kieuMon = await KieuMonCua(req.MaDanhMuc!.Value);
        await KiemTraKichThuoc(kieuMon, req.KichThuoc, ngungBan: false);
        await KiemTraTrungTen(req.TenMon, null);
        await using var tx = await db.Database.BeginTransactionAsync();
        var mon = new Mon { MaDanhMuc = req.MaDanhMuc!.Value, TenMon = req.TenMon, HinhAnh = req.HinhAnh };
        if (kieuMon == KieuMons.BanSan) await GanHangKhoBanSan(mon, req.KichThuoc);
        menu.GhiKichThuoc(mon, req.KichThuoc);
        db.Mons.Add(mon);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return StatusCode(201, await menu.LayMonDto(mon.MaTenMon));
    }

    /// <summary>PATCH /mon/{id} — sửa thông tin, ngừng/mở bán, còn hàng,
    /// giá + công thức từng size — tất cả trong một lần lưu</summary>
    [HttpPatch("mon/{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<MonDto> Sua(int id, MonCapNhatRequest req)
    {
        var m = await menu.TimMonDeGhi(id) ?? throw ApiException.NotFound("Món");
        var kieuCu = await KieuMonCua(m.MaDanhMuc);
        var kieuMon = await KieuMonCua(req.MaDanhMuc ?? m.MaDanhMuc);
        // Bánh (hàng bán thẳng) và đồ uống (pha theo công thức) quản lý kho khác nhau → không chuyển qua lại
        if ((kieuCu == KieuMons.BanSan) != (kieuMon == KieuMons.BanSan))
            throw ApiException.Conflict(kieuCu == KieuMons.BanSan
                ? "Món bán sẵn chỉ chuyển sang danh mục bán sẵn khác"
                : "Món pha chế không chuyển sang danh mục bán sẵn");
        if (req.KichThuoc is not null) await KiemTraKichThuoc(kieuMon, req.KichThuoc, req.NgungBan ?? m.NgungBan);
        else if (req.MaDanhMuc is { } dm && dm != m.MaDanhMuc) KiemTraMonHienCo(m, kieuMon);
        // Mở bán lại mà không gửi kèm công thức mới → công thức đang có không được còn nguyên liệu ngừng dùng (P8);
        // gửi kèm kichThuoc thì công thức mới đã được KiemTraCongThuc kiểm ở trên; bánh thì hàng kho tự dùng lại (GanHangKhoBanSan)
        if (req.NgungBan == false && m.NgungBan && req.KichThuoc is null && kieuMon != KieuMons.BanSan) await menu.KiemTraMoBanLai(id);
        if (req.TenMon is not null && req.TenMon != m.TenMon) await KiemTraTrungTen(req.TenMon, id);
        m.MaDanhMuc = req.MaDanhMuc ?? m.MaDanhMuc;
        m.TenMon = req.TenMon ?? m.TenMon;
        m.HinhAnh = req.HinhAnh ?? m.HinhAnh;
        m.NgungBan = req.NgungBan ?? m.NgungBan;
        m.ConHang = req.ConHang ?? m.ConHang;
        await using var tx = await db.Database.BeginTransactionAsync();
        var kichThuoc = req.KichThuoc;
        if (kieuMon == KieuMons.BanSan)
        {
            // Không gửi giá mới: giữ giá đang bán, vẫn bảo đảm món có hàng kho riêng (món cũ chưa gắn / vừa đổi tên)
            kichThuoc ??= m.ChiTietMons.Where(c => c.DangApDung)
                .Select(c => new GiaSizeRequest { MaKichThuoc = c.MaKichThuoc, GiaBan = c.GiaBan }).ToList();
            await GanHangKhoBanSan(m, kichThuoc);
        }
        if (kichThuoc is not null) menu.GhiKichThuoc(m, kichThuoc);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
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

    /// <summary>
    /// DELETE /mon/{id} — món biến khỏi mọi danh sách (quy trình 08/12/2026): chặn khi còn trong đơn chưa xong; chưa từng bán
    /// → xóa hẳn, đã bán → DaXoa = 1 (đơn cũ, báo cáo giữ nguyên). Bỏ công thức, bỏ khỏi khuyến mãi; món bán sẵn xóa luôn
    /// hàng kho riêng của nó (hàng còn trong kho → 409, xuất hủy hết trước).
    /// </summary>
    [HttpDelete("mon/{id:int}"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<IActionResult> Xoa(int id)
    {
        var m = await db.Mons.Include(x => x.KhuyenMais).Include(x => x.DanhMuc)
                    .Include(x => x.ChiTietMons).ThenInclude(c => c.CongThucs)
                    .AsSplitQuery().FirstOrDefaultAsync(x => x.MaTenMon == id)
                ?? throw ApiException.NotFound("Món");
        var maCtms = m.ChiTietMons.Select(c => c.MaChiTietMon).ToList();
        await XoaDuLieu.ChanNeuCoDonChuaXong(db.DonChuaXong().Where(d => d.ChiTiets.Any(c => maCtms.Contains(c.MaChiTietMon))), "Món");

        var hangRieng = m.DanhMuc?.KieuMon == KieuMons.BanSan
            ? m.ChiTietMons.SelectMany(c => c.CongThucs).Select(ct => ct.MaNguyenLieu).Distinct().ToList()
            : [];
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var c in m.ChiTietMons) db.CongThucMons.RemoveRange(c.CongThucs);
        m.KhuyenMais.Clear();
        if (await db.ChiTietDonHangs.AnyAsync(c => maCtms.Contains(c.MaChiTietMon))) m.DaXoa = true;
        else
        {
            db.ChiTietMons.RemoveRange(m.ChiTietMons);
            db.Mons.Remove(m);
        }
        await db.SaveChangesAsync();

        // Hàng bán sẵn của bánh: xóa theo, trừ khi còn món khác (chưa xóa) đang dùng
        foreach (var hang in await db.NguyenLieus.Where(n => hangRieng.Contains(n.MaNguyenLieu) && n.LoaiHang == LoaiHangKhos.BanSan
                                                             && !db.CongThucMons.Any(c => c.MaNguyenLieu == n.MaNguyenLieu)).ToListAsync())
            await db.XoaNguyenLieu(hang);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return NoContent();
    }

    // ============================================================ GIÁ THEO SIZE (ChiTietMon)
    /// <summary>PUT /mon/{id}/kich-thuoc — thêm/sửa giá + công thức từng size (theo kiểu món của danh mục). Size không gửi lên sẽ bị tắt (DangApDung = 0),
    /// không xóa vật lý vì ChiTietDonHang tham chiếu tới.</summary>
    [HttpPut("mon/{id:int}/kich-thuoc"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<MonDto> CapNhatGia(int id, [MinLength(1), MaxLength(10), KhongDongRong] List<GiaSizeRequest> req)
    {
        var m = await menu.TimMonDeGhi(id) ?? throw ApiException.NotFound("Món");
        var kieuMon = await KieuMonCua(m.MaDanhMuc);
        await KiemTraKichThuoc(kieuMon, req, m.NgungBan);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (kieuMon == KieuMons.BanSan) await GanHangKhoBanSan(m, req);
        menu.GhiKichThuoc(m, req);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await menu.LayMonDto(id);
    }

    // ============================================================ CÔNG THỨC (CongThucMon theo ChiTietMon)
    [HttpGet("chi-tiet-mon/{maChiTietMon:int}/cong-thuc"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<List<CongThucDongDto>> CongThuc(int maChiTietMon)
    {
        if (!await db.ChiTietMons.AnyAsync(c => c.MaChiTietMon == maChiTietMon)) throw ApiException.NotFound("Chi tiết món");
        var congThuc = await db.CongThucMons.Include(c => c.NguyenLieu).Where(c => c.MaChiTietMon == maChiTietMon)
            .OrderBy(c => c.MaCongThuc).ToListAsync();
        return congThuc.ToDto(await db.TinhTonDungDuoc(congThuc.Select(c => c.MaNguyenLieu).ToList()));
    }

    /// <summary>PUT /chi-tiet-mon/{id}/cong-thuc — thay toàn bộ định mức của 1 món-size</summary>
    [HttpPut("chi-tiet-mon/{maChiTietMon:int}/cong-thuc"), Authorize(Roles = VaiTros.QuanLy), XepHangNhanDon]
    public async Task<List<CongThucDongDto>> LuuCongThuc(int maChiTietMon, [MinLength(1), MaxLength(50), KhongDongRong] List<CongThucDongRequest> req)
    {
        var ct = await db.ChiTietMons.Include(c => c.CongThucs).Include(c => c.Mon!.DanhMuc)
                     .FirstOrDefaultAsync(c => c.MaChiTietMon == maChiTietMon)
                 ?? throw ApiException.NotFound("Chi tiết món");
        var kieuMon = ct.Mon?.DanhMuc?.KieuMon ?? KieuMons.TheoSize;
        if (kieuMon == KieuMons.BanSan) throw ApiException.BadRequest("Món bán sẵn không có công thức — hệ thống tự gắn hàng kho riêng của món");
        await menu.KiemTraCongThuc([req], LoaiHangKhos.ChoKieuMon(kieuMon), ct.Mon is { NgungBan: true });
        menu.GhiCongThuc(ct.CongThucs, req);
        await db.SaveChangesAsync();
        return await CongThuc(maChiTietMon);
    }
}
