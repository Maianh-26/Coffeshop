using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using CoffeeShop.Api.Hubs;
using CoffeeShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Controllers;

/// <summary>
/// Bảng DonHang + ChiTietDonHang + ChiTietDonHang_Topping.
/// Mỗi thao tác ghi thành công rung chuông qua <see cref="DonHangNotifier"/> (sau khi đã lưu).
/// </summary>
[ApiController]
[Route("api/v1/don-hang")]
public class DonHangController(DonHangService service, DonHangNotifier notifier, TokenService tokens) : ControllerBase
{
    /// <summary>
    /// POST /don-hang — đặt món.
    /// Khách tự order trên tablet: không cần token → MaNguoiDung = NULL.
    /// Nhân viên order hộ tại quầy: gửi token → MaNguoiDung = nhân viên.
    /// Khách đổi giỏ sau khi đã đặt: gửi kèm maDonCu và maDoiDon của đơn đó → đơn cũ chưa thu tiền bị hủy cùng lúc.
    /// Gửi lại vì mất phản hồi: cùng header Idempotency-Key → trả lại đơn đã tạo, không tạo đơn thứ hai.
    /// </summary>
    [HttpPost, AllowAnonymous, ServiceFilter<ChongGuiLap>]
    public async Task<IActionResult> DatMon(DatMonMoiRequest req)
    {
        var don = await service.DatMon(req, User.MaNguoiDung());
        if (req.MaDonCu is { } maDonCu) await notifier.DaDoi(maDonCu);
        await notifier.DonMoi(don);
        return StatusCode(201, don.ToDto() with { MaDoiDon = don.MaNguoiDung is null ? tokens.MaDoiDon(don.MaDonHang) : null });
    }

    /// <summary>GET /don-hang — danh sách đơn (lọc trạng thái, thời gian, tìm mã đơn / số nhận món, sắp xếp)</summary>
    [HttpGet, Authorize(Roles = VaiTros.TatCa)]
    public async Task<Paged<DonHangDto>> DanhSach([FromQuery] DonHangQuery q)
    {
        // Lọc trên bảng DonHang trơn (chưa Include) — các điều kiện đều so cột trực tiếp để SQL dùng được index
        var query = service.DonHangs();
        if (q.TrangThai is not null) query = query.Where(d => d.TrangThaiThanhToan == q.TrangThai);
        if (q.TrangThaiPhucVu is not null)
            query = query.Where(d => d.TrangThaiPhucVu == q.TrangThaiPhucVu && d.TrangThaiThanhToan != TrangThais.Cancelled);
        GioViet.KiemTraKhoangLoc(q.TuNgay, q.DenNgay);
        if (q.TuNgay is { } tu) query = query.Where(d => d.ThoiGianTao >= tu);
        if (q.DenNgay is { } den) query = query.Where(d => d.ThoiGianTao <= den);
        if (!string.IsNullOrEmpty(q.TimKiem)) query = query.Where(TimKiemDonHang.DieuKien(q.TimKiem));

        var total = await query.CountAsync();
        // Sắp xếp TRƯỚC Skip/Take; cùng tổng tiền thì đơn mới hơn (mã lớn hơn) trước để thứ tự giữa các trang ổn định
        var sorted = q.SapXep switch
        {
            "maDonHang" => query.OrderBy(d => d.MaDonHang),
            "-maDonHang" => query.OrderByDescending(d => d.MaDonHang),
            "tongTien" => query.OrderBy(d => d.TongTien).ThenByDescending(d => d.MaDonHang),
            "-tongTien" => query.OrderByDescending(d => d.TongTien).ThenByDescending(d => d.MaDonHang),
            _ => query.OrderByDescending(d => d.ThoiGianTao).ThenByDescending(d => d.MaDonHang),
        };
        // Bước 1: chỉ lấy MÃ đơn của trang → lọc + sắp xếp + phân trang chạy đúng MỘT lần, đọc trên index.
        // (Include + AsSplitQuery trên cả truy vấn sẽ lặp lại lọc/sắp xếp/OFFSET cho mỗi bảng con.)
        var ids = await sorted.Select(d => d.MaDonHang).Skip(q.Skip).Take(q.Limit).ToListAsync();
        // Bước 2: nạp đủ món / topping cho đúng các mã đó (tìm theo khóa chính), giữ nguyên thứ tự bước 1
        var rows = ids.Count == 0
            ? []
            : await service.Query().AsNoTracking().Where(d => ids.Contains(d.MaDonHang)).ToListAsync();
        var byId = rows.ToDictionary(d => d.MaDonHang);
        var data = ids.Where(byId.ContainsKey).Select(id => byId[id].ToDto()).ToList();
        return new Paged<DonHangDto>(data, PhanTrang.Of(q.Page, q.Limit, total));
    }

    [HttpGet("{id:int}"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<DonHangDto> ChiTiet(int id) => (await service.Tim(id)).ToDto();

    /// <summary>PUT /don-hang/{id} — sửa món của đơn chưa thanh toán, chưa phục vụ (body giống POST /don-hang, thêm chiTietDaXem)</summary>
    [HttpPut("{id:int}"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<DonHangDto> SuaMon(int id, SuaMonRequest req) => await DaDoi(await service.SuaMon(id, req));

    /// <summary>POST /don-hang/{id}/thanh-toan — gọi sp_ThanhToan (PAID + hình thức + giờ/người thu tiền; không trừ kho)</summary>
    [HttpPost("{id:int}/thanh-toan"), Authorize(Roles = VaiTros.TatCa)]
    public Task<ThanhToanResponse> ThanhToan(int id, ThanhToanRequest req) => ThuTien(id, req);

    /// <summary>
    /// POST /don-hang/{id}/xac-nhan-tien-mat — nút "Xác nhận đã thanh toán tiền mặt" trên web admin.
    /// Giống /thanh-toan với CASH; tablet đang chờ sẽ hiện "Đã thanh toán bằng tiền mặt".
    /// </summary>
    [HttpPost("{id:int}/xac-nhan-tien-mat"), Authorize(Roles = VaiTros.TatCa)]
    public Task<ThanhToanResponse> XacNhanTienMat(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] XacNhanTienMatRequest? req) =>
        ThuTien(id, new ThanhToanRequest { PhuongThucThanhToan = "CASH", TienKhachDua = req?.TienKhachDua });

    /// <summary>
    /// GET /don-hang/{id}/trang-thai — công khai cho tablet hỏi định kỳ "đã thanh toán chưa, bằng cách nào".
    /// Chỉ trả thông tin rút gọn (không lộ chi tiết món / nhân viên).
    /// </summary>
    [HttpGet("{id:int}/trang-thai"), AllowAnonymous]
    public async Task<TrangThaiDonDto> TrangThai(int id) => TrangThaiDonDto.Of(await service.Tim(id));

    /// <summary>PUT /don-hang/{id}/phuong-thuc-thanh-toan — công khai: khách đổi QR ↔ tiền mặt khi đơn còn PENDING</summary>
    [HttpPut("{id:int}/phuong-thuc-thanh-toan"), AllowAnonymous]
    public async Task<TrangThaiDonDto> DoiPhuongThuc(int id, DoiPhuongThucRequest req)
    {
        var don = await service.DoiPhuongThuc(id, req.PhuongThucThanhToan);
        await notifier.DaDoi(don.MaDonHang);
        return TrangThaiDonDto.Of(don);
    }

    /// <summary>POST /don-hang/{id}/huy — quản lý hủy đơn (đơn đã PAID sẽ được đánh dấu hoàn tiền)</summary>
    [HttpPost("{id:int}/huy"), Authorize(Roles = VaiTros.QuanLy)]
    public async Task<DonHangDto> Huy(int id, HuyDonRequest req) => await DaDoi(await service.Huy(id, req.LyDoHuy));

    /// <summary>PUT /don-hang/{id}/so-nhan-mon — gán / đổi / bỏ số trên bảng gỗ đưa khách</summary>
    [HttpPut("{id:int}/so-nhan-mon"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<DonHangDto> SoNhanMon(int id, SoNhanMonRequest req) =>
        await DaDoi(await service.GanSoNhanMon(id, req.SoNhanMon));

    /// <summary>PUT /don-hang/{id}/trang-thai-phuc-vu — WAITING → PREPARING → SERVED</summary>
    [HttpPut("{id:int}/trang-thai-phuc-vu"), Authorize(Roles = VaiTros.TatCa)]
    public async Task<DonHangDto> TrangThaiPhucVu(int id, TrangThaiPhucVuRequest req) =>
        await DaDoi(await service.DoiTrangThaiPhucVu(id, req.TrangThaiPhucVu));

    /// <summary>Thu tiền (chung cho /thanh-toan và /xac-nhan-tien-mat) rồi báo "đã thanh toán" cho web và tablet</summary>
    private async Task<ThanhToanResponse> ThuTien(int id, ThanhToanRequest req)
    {
        var kq = await service.ThanhToan(id, req, User.MaNguoiDung());
        await notifier.DaThanhToan(id, req.PhuongThucThanhToan);
        return kq;
    }

    /// <summary>Báo "đơn vừa đổi" rồi trả DTO của đơn</summary>
    private async Task<DonHangDto> DaDoi(DonHang don)
    {
        await notifier.DaDoi(don.MaDonHang);
        return don.ToDto();
    }
}
