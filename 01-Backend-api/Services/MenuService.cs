using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Services;

public class MenuService(AppDbContext db)
{
    /// <summary>Truy vấn món kèm đủ dữ liệu để tính giá khuyến mãi & tồn kho.</summary>
    public IQueryable<Mon> MonDayDu() => db.Mons
        .Include(m => m.DanhMuc)
        .Include(m => m.KhuyenMai)
        .Include(m => m.ChiTietMons).ThenInclude(c => c.KichThuoc)
        .Include(m => m.ChiTietMons).ThenInclude(c => c.CongThucs).ThenInclude(ct => ct.NguyenLieu)
        .AsSplitQuery();

    public async Task<Mon> TimMon(int id) =>
        await MonDayDu().FirstOrDefaultAsync(m => m.MaTenMon == id) ?? throw ApiException.NotFound("Món");

    public async Task<MonDto> LayMonDto(int id) => (await TimMon(id)).ToDto(GioViet.Now);

    /// <summary>
    /// Kiểm tra các công thức gửi lên (một hoặc nhiều — ví dụ mỗi size một công thức):
    /// không trùng nguyên liệu trong một công thức, nguyên liệu phải tồn tại và còn đang sử dụng
    /// (nguyên liệu ngừng dùng → 422 NGUYEN_LIEU_NGUNG_DUNG, details = các nguyên liệu bị từ chối).
    /// </summary>
    public async Task KiemTraCongThuc(IEnumerable<List<CongThucDongRequest>> congThucs)
    {
        var danhSach = congThucs.ToList();
        if (danhSach.Any(ct => ct.Select(r => r.MaNguyenLieu).Distinct().Count() != ct.Count))
            throw ApiException.BadRequest("Mỗi nguyên liệu chỉ xuất hiện một lần trong công thức");

        var ids = danhSach.SelectMany(ct => ct.Select(r => r.MaNguyenLieu!.Value)).Distinct().ToList();
        var nguyenLieus = await db.NguyenLieus.Where(n => ids.Contains(n.MaNguyenLieu))
            .Select(n => new { n.MaNguyenLieu, n.TenNguyenLieu, n.DangSuDung }).ToListAsync();

        var thieu = ids.Except(nguyenLieus.Select(n => n.MaNguyenLieu)).ToList();
        if (thieu.Count > 0) throw ApiException.NotFound($"Nguyên liệu #{string.Join(", #", thieu)}");

        var ngung = nguyenLieus.Where(n => !n.DangSuDung).Select(n => new { n.MaNguyenLieu, n.TenNguyenLieu }).ToList();
        if (ngung.Count > 0)
            throw ApiException.Unprocessable("NGUYEN_LIEU_NGUNG_DUNG",
                $"Nguyên liệu đã ngừng sử dụng: {string.Join(", ", ngung.Select(n => n.TenNguyenLieu))}. Thay bằng nguyên liệu đang dùng.",
                ngung);
    }

    /// <summary>
    /// Đưa công thức đang có (đã Include, đang được theo dõi) về đúng danh sách gửi lên: sửa định lượng dòng cũ,
    /// thêm dòng mới, xóa dòng không còn. Sửa tại chỗ nên không vướng chỉ mục duy nhất (nguyên liệu) khi lưu.
    /// Chưa SaveChanges — người gọi lưu một lần cùng các thay đổi khác.
    /// </summary>
    public void GhiCongThuc(List<CongThucMon> hienCo, List<CongThucDongRequest> req)
    {
        var moi = req.ToDictionary(r => r.MaNguyenLieu!.Value, r => r.LuongSuDung!.Value);

        foreach (var cu in hienCo.Where(c => !moi.ContainsKey(c.MaNguyenLieu)).ToList())
        {
            hienCo.Remove(cu);
            db.CongThucMons.Remove(cu);
        }

        foreach (var (maNguyenLieu, luong) in moi)
        {
            var dong = hienCo.FirstOrDefault(c => c.MaNguyenLieu == maNguyenLieu);
            if (dong is null) hienCo.Add(new CongThucMon { MaNguyenLieu = maNguyenLieu, LuongSuDung = luong });
            else dong.LuongSuDung = luong;
        }
    }

    /// <summary>Số lượng đã bán theo MaTenMon (đơn chưa hủy) — dùng cho sắp xếp "bán chạy" và gợi ý.</summary>
    public Task<Dictionary<int, int>> SoLuongDaBan(DateTime? tu = null)
    {
        var q = from ct in db.ChiTietDonHangs
                join d in db.DonHangs on ct.MaDonHang equals d.MaDonHang
                join cm in db.ChiTietMons on ct.MaChiTietMon equals cm.MaChiTietMon
                where d.TrangThaiThanhToan != TrangThais.Cancelled && (tu == null || d.ThoiGianTao >= tu)
                select new { cm.MaTenMon, ct.SoLuong };
        return q.GroupBy(x => x.MaTenMon).Select(g => new { g.Key, Sl = g.Sum(x => x.SoLuong) })
            .ToDictionaryAsync(x => x.Key, x => x.Sl);
    }
}
