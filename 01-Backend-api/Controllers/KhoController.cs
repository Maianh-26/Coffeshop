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
    /// Tạo nguyên liệu. soLuongTon &gt; 0 (bắt buộc hanSuDung, giaNhap) → như một lần nhập kho, ghi LichSuKho NhapHang.
    /// </summary>
    [HttpPost("nguyen-lieu"), XepHangNhanDon]
    public async Task<IActionResult> Tao(NguyenLieuRequest req)
    {
        if (req.SoLuongTon > 0 && req.HanSuDung is null)
            throw ApiException.BadRequest("Nhập hạn sử dụng cho tồn kho ban đầu");
        if (req.SoLuongTon > 0 && req.GiaNhap is null)
            throw ApiException.BadRequest("Nhập tổng tiền nhập cho tồn kho ban đầu");
        KiemTraLoaiHang(req.LoaiHang!);
        var donVi = DonViHoac400(req.DonViTinh);
        KiemTraSoLuong(req.SoLuongTon, "Tồn ban đầu", donVi);
        KiemTraSoLuong(req.MucCanhBaoToiThieu, "Mức cảnh báo", donVi);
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
            await kho.NhapKho(nl.MaNguyenLieu, req.SoLuongTon, req.HanSuDung!.Value, req.GiaNhap!.Value, "Tồn kho ban đầu", User.MaNguoiDung());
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

    /// <summary>
    /// Sửa thông tin + ngày hết hạn (đổi ngày đã có phải ghi lý do, lưu vết dòng 'SuaHan'). Không sửa trực tiếp SoLuongTon / giá —
    /// dùng nhap-kho / xuat-huy, phiếu gõ nhầm thì PUT lich-su-kho/{id}.
    /// </summary>
    [HttpPatch("nguyen-lieu/{id:int}"), XepHangNhanDon]
    public async Task<NguyenLieuDto> Sua(int id, NguyenLieuCapNhatRequest req)
    {
        // Khóa nguyên liệu trước như mọi lần ghi kho khác: đang kiểm "chưa có hàng" để đổi đơn vị thì không phiếu nhập nào xen vào
        await using var tx = await db.Database.BeginTransactionAsync();
        var nl = await kho.KhoaNguyenLieu(id);
        if (req.DangSuDung == false && nl.DangSuDung) await kho.KiemTraCoTheNgungDung(nl);
        var loaiHang = req.LoaiHang ?? nl.LoaiHang;
        if (loaiHang != nl.LoaiHang) KiemTraLoaiHang(loaiHang);
        var donViTinh = req.DonViTinh is null ? nl.DonViTinh : DonViHoac400(req.DonViTinh);
        KiemTraSoLuong(req.MucCanhBaoToiThieu ?? nl.MucCanhBaoToiThieu, "Mức cảnh báo", donViTinh);
        // Đơn vị cố định khi đã có hàng / lịch sử kho (quy trình kho N5, Đ1-4): đổi "kg" thành "cái" làm sai nghĩa mọi số cũ
        if (donViTinh != nl.DonViTinh
            && (nl.SoLuongTon > 0 || await db.LichSuKhos.AnyAsync(l => l.MaNguyenLieu == id)))
            throw ApiException.Conflict($"{nl.TenNguyenLieu} đã có hàng nhập / lịch sử kho tính theo \"{nl.DonViTinh}\" — không đổi được đơn vị tính");
        // Hàng riêng của topping luôn cùng tên với topping (29/12/2026): đổi ở topping thì hàng kho đổi theo, không đổi lẻ ở kho
        if (((req.TenNguyenLieu is not null && req.TenNguyenLieu != nl.TenNguyenLieu) || donViTinh != nl.DonViTinh)
            && await db.Toppings.AnyAsync(t => t.TenTopping == nl.TenNguyenLieu && t.CongThucs.Any(c => c.MaNguyenLieu == id)))
            throw ApiException.Conflict($"{nl.TenNguyenLieu} là hàng của topping cùng tên — đổi tên, đơn vị tính ở trang Món, tab Topping");
        // Hàng riêng của bánh cũng luôn cùng tên với món (quy trình 08/12/2026): đổi tên món thì hàng kho đổi theo
        if (req.TenNguyenLieu is not null && req.TenNguyenLieu != nl.TenNguyenLieu && nl.LoaiHang == LoaiHangKhos.BanSan
            && await db.Mons.AnyAsync(m => m.TenMon == nl.TenNguyenLieu && m.ChiTietMons.Any(c => c.CongThucs.Any(ct => ct.MaNguyenLieu == id))))
            throw ApiException.Conflict($"{nl.TenNguyenLieu} là hàng của món cùng tên — đổi tên ở trang Món");
        // Công thức ghi theo gam / ml / cái của đơn vị kho: "kg" thành "cái" thì 20 gam thành 20 cái
        if (donViTinh != nl.DonViTinh && await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == id))
            throw ApiException.Conflict(nl.LoaiHang == LoaiHangKhos.BanSan
                ? $"{nl.TenNguyenLieu} là hàng của món bán sẵn — không đổi được đơn vị tính"
                : $"{nl.TenNguyenLieu} đang có trong công thức món / định lượng topping — bỏ khỏi đó trước khi đổi đơn vị tính");
        // Đổi loại khi đang nằm trong công thức sẽ làm công thức đó lẫn loại (bánh trong đồ uống, nguyên liệu pha chế gắn cho bánh)
        if (loaiHang != nl.LoaiHang && await db.CongThucMons.AnyAsync(c => c.MaNguyenLieu == id))
            throw ApiException.Conflict("Nguyên liệu đang có trong công thức món / định lượng topping — bỏ khỏi đó trước khi đổi loại");
        if (req.TenNguyenLieu is not null && req.TenNguyenLieu != nl.TenNguyenLieu) await KiemTraTrungTen(req.TenNguyenLieu, id);
        nl.LoaiHang = loaiHang;
        nl.TenNguyenLieu = req.TenNguyenLieu ?? nl.TenNguyenLieu;
        nl.DonViTinh = donViTinh;
        nl.MucCanhBaoToiThieu = req.MucCanhBaoToiThieu ?? nl.MucCanhBaoToiThieu;
        nl.DangSuDung = req.DangSuDung ?? nl.DangSuDung;
        // Hạn chỉ sửa khi còn hàng (quy trình kho 3.1); hết hàng thì lần nhập sau đặt hạn mới
        if (req.HanSuDung is { } han && nl.SoLuongTon > 0 && GioViet.TuClient(han).Date is var hanMoi && hanMoi != nl.HanSuDung?.Date)
        {
            var lyDo = req.LyDoSuaHan?.Trim() ?? "";
            if (nl.HanSuDung is not null && lyDo == "") throw ApiException.BadRequest("Ghi lý do sửa ngày hết hạn");
            db.LichSuKhos.Add(new LichSuKho
            {
                MaNguyenLieu = id, MaNguoiDung = User.MaNguoiDung(), LoaiGiaoDich = LoaiGiaoDichs.SuaHan, ThoiGian = GioViet.Now, ThanhTien = 0,
                GhiChu = $"Hết hạn: {(nl.HanSuDung is { } hanCu ? $"{hanCu:dd'/'MM'/'yyyy}" : "chưa có")} → {hanMoi:dd'/'MM'/'yyyy}{(lyDo == "" ? "" : $". {lyDo}")}",
            });
            nl.HanSuDung = hanMoi;
        }
        await db.SaveChangesAsync();
        var kq = await kho.Mot(id);
        await tx.CommitAsync();
        return kq;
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

    private static void KiemTraSoLuong(decimal soLuong, string ten, string donViTinh)
    {
        if (DonViKhos.LeCai(donViTinh, soLuong)) throw ApiException.BadRequest($"{ten} (cái) phải là số nguyên");
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest($"{ten} chỉ được tối đa 3 chữ số sau dấu phẩy");
    }

    /// <summary>
    /// DELETE /nguyen-lieu/{id} — hàng biến khỏi mọi danh sách (quy trình 08/12/2026): chặn khi còn trong công thức của món /
    /// topping chưa xóa (kể cả hàng riêng của món bánh, của topping — xóa món / topping thì hàng xóa theo); chưa có lịch sử kho → xóa hẳn,
    /// có rồi → DaXoa = 1 (lịch sử kho giữ nguyên). Còn hàng trong kho → 409 (XoaNguyenLieu).
    /// Size đã tắt không chặn, công thức của nó bỏ theo; trừ khi còn đơn chưa xong gọi size đó (đơn chờ lúc pha vẫn trừ kho theo công thức ấy).
    /// </summary>
    [HttpDelete("nguyen-lieu/{id:int}"), XepHangNhanDon]
    public async Task<IActionResult> Xoa(int id)
    {
        var nl = await db.NguyenLieus.FindAsync(id) ?? throw ApiException.NotFound("Nguyên liệu");
        var mons = await (from ct in db.CongThucMons
                          join c in db.ChiTietMons on ct.MaChiTietMon equals c.MaChiTietMon
                          join m in db.Mons on c.MaTenMon equals m.MaTenMon
                          where ct.MaNguyenLieu == id && c.DangApDung
                          select m.TenMon).Distinct().ToListAsync();
        var toppings = await (from ct in db.CongThucMons
                              join t in db.Toppings on ct.MaTopping equals t.MaTopping
                              where ct.MaNguyenLieu == id
                              select t.TenTopping).Distinct().ToListAsync();
        var cuaTopping = toppings.Exists(t => string.Equals(t, nl.TenNguyenLieu, StringComparison.OrdinalIgnoreCase));
        if (cuaTopping && mons.Count == 0 && toppings.Count == 1)
            throw ApiException.Conflict($"Hàng của topping {toppings[0]} — xóa topping đó thì hàng xóa theo");
        var dangDung = mons.Order().Concat(toppings.Order().Select(t => "topping " + t)).ToList();
        List<string> cachGo = [];
        if (mons.Count > 0) cachGo.Add("bỏ nguyên liệu khỏi công thức món");
        if (toppings.Count > 0) cachGo.Add(cuaTopping ? "xóa topping" : "sửa hoặc xóa topping");
        if (dangDung.Count > 0)
            throw ApiException.Conflict(nl.LoaiHang == LoaiHangKhos.BanSan
                ? $"Hàng của món {string.Join(", ", mons)} — xóa món đó thì hàng xóa theo"
                : $"Đang dùng trong công thức: {string.Join(", ", dangDung)} — {string.Join(", ", cachGo)} trước khi xóa");
        await XoaDuLieu.ChanNeuCoDonChuaXong(
            db.DonChuaXong().Where(d => d.ChiTiets.Any(c => db.CongThucMons.Any(ct => ct.MaNguyenLieu == id && ct.MaChiTietMon == c.MaChiTietMon))),
            "Nguyên liệu");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.XoaNguyenLieu(nl);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return NoContent();
    }

    /// <summary>POST /nguyen-lieu/{id}/nhap-kho — cộng tồn, cập nhật hạn + giá 1 đơn vị, ghi LichSuKho 'NhapHang' (quy trình kho 3.2)</summary>
    [HttpPost("nguyen-lieu/{id:int}/nhap-kho"), ServiceFilter<ChongGuiLap>]
    public Task<NguyenLieuDto> NhapKho(int id, NhapKhoRequest req) =>
        kho.NhapKho(id, req.SoLuong!.Value, req.HanSuDung!.Value, req.GiaNhap!.Value, req.GhiChu, User.MaNguoiDung());

    /// <summary>POST /nguyen-lieu/{id}/xuat-huy — trừ Trong kho (hỏng, đổ vỡ, quá hạn), bắt buộc lý do, ghi một dòng LichSuKho 'XuatHuy' kèm tiền</summary>
    [HttpPost("nguyen-lieu/{id:int}/xuat-huy"), ServiceFilter<ChongGuiLap>]
    public Task<NguyenLieuDto> XuatHuy(int id, XuatHuyRequest req) =>
        kho.XuatHuy(id, req.SoLuong!.Value, req.GhiChu!, User.MaNguoiDung());

    /// <summary>PUT /lich-su-kho/{id} — sửa phiếu nhập hàng / xuất hủy gõ nhầm, tính lại kho và giá vốn từ phiếu đó; lưu vết dòng 'SuaPhieu'</summary>
    [HttpPut("lich-su-kho/{id:int}")]
    public Task<LichSuKhoDto> SuaPhieu(int id, SuaPhieuKhoRequest req) => kho.SuaPhieu(id, req, User.MaNguoiDung());

    /// <summary>GET /lich-su-kho — nhật ký nhập/xuất/tiêu hao</summary>
    [HttpGet("lich-su-kho")]
    public async Task<Paged<LichSuKhoDto>> LichSu([FromQuery] LichSuKhoQuery q)
    {
        var query = db.LichSuKhos.AsNoTracking().IgnoreQueryFilters().Include(l => l.NguyenLieu).Include(l => l.NguoiDung).AsQueryable();
        if (q.MaNguyenLieu is { } nl) query = query.Where(l => l.MaNguyenLieu == nl);
        if (q.LoaiGiaoDich is not null) query = query.Where(l => l.LoaiGiaoDich == q.LoaiGiaoDich);
        GioViet.KiemTraKhoangLoc(q.TuNgay, q.DenNgay);
        if (q.TuNgay is { } tu) query = query.Where(l => l.ThoiGian >= tu);
        if (q.DenNgay is { } den) query = query.Where(l => l.ThoiGian <= den);
        // Plan lập cho "Hôm nay" dùng lại cho 1 năm: 1,25 s → 0,23 s (xem RecompileInterceptor)
        var total = await query.TagWith(RecompileInterceptor.Tag).CountAsync();
        var rows = await query.OrderByDescending(l => l.ThoiGian).ThenByDescending(l => l.MaLichSu)
            .Skip(q.Skip).Take(q.Limit).ToListAsync();
        return new Paged<LichSuKhoDto>(rows.Select(l => l.ToDto()).ToList(), PhanTrang.Of(q.Page, q.Limit, total));
    }
}
