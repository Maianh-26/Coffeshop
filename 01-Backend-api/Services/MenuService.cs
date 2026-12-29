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
        .Include(m => m.KhuyenMais)
        .Include(m => m.ChiTietMons).ThenInclude(c => c.KichThuoc)
        .Include(m => m.ChiTietMons).ThenInclude(c => c.CongThucs).ThenInclude(ct => ct.NguyenLieu)
        .AsSplitQuery();

    public async Task<Mon> TimMon(int id) =>
        await MonDayDu().FirstOrDefaultAsync(m => m.MaTenMon == id) ?? throw ApiException.NotFound("Món");

    public async Task<MonDto> LayMonDto(int id)
    {
        var mon = await TimMon(id);
        var maNls = mon.ChiTietMons.SelectMany(c => c.CongThucs).Select(ct => ct.MaNguyenLieu).Distinct().ToList();
        return mon.ToDto(GioViet.Now, await db.TinhTonDungDuoc(maNls));
    }

    /// <summary>Truy vấn món kèm giá từng size và công thức đang có — dùng khi ghi (GhiKichThuoc).</summary>
    public Task<Mon?> TimMonDeGhi(int id) => db.Mons
        .Include(m => m.ChiTietMons).ThenInclude(c => c.CongThucs)
        .FirstOrDefaultAsync(m => m.MaTenMon == id);

    /// <summary>Giá món / topping là số tiền nguyên: cột giá DECIMAL(18,0) tự làm tròn số lẻ.</summary>
    public static void KiemTraGia(string ten, decimal gia)
    {
        if (gia != decimal.Truncate(gia)) throw ApiException.BadRequest($"{ten} là số tiền nguyên (đồng)");
    }

    /// <summary>
    /// Ghi giá + công thức từng size (đã kiểm tra bằng KiemTraCongThuc): size gửi lên → thêm hoặc sửa giá và thay công thức;
    /// size không gửi → tắt (DangApDung = 0, không xóa vì đơn cũ tham chiếu). Cần ChiTietMons.CongThucs đã Include.
    /// Chưa SaveChanges.
    /// </summary>
    public void GhiKichThuoc(Mon m, List<GiaSizeRequest> req)
    {
        foreach (var r in req)
        {
            var ma = r.MaKichThuoc.ToUpperInvariant();
            var ct = m.ChiTietMons.FirstOrDefault(c => c.MaKichThuoc == ma);
            if (ct is null)
            {
                ct = new ChiTietMon { MaKichThuoc = ma };
                m.ChiTietMons.Add(ct);
            }
            (ct.GiaBan, ct.DangApDung) = (r.GiaBan!.Value, r.DangApDung);
            GhiCongThuc(ct.CongThucs, r.CongThuc ?? []);   // món bán sẵn: không công thức
        }

        var giu = req.Select(r => r.MaKichThuoc.ToUpperInvariant()).ToHashSet();
        foreach (var ct in m.ChiTietMons.Where(c => !giu.Contains(c.MaKichThuoc))) ct.DangApDung = false;
    }

    /// <summary>
    /// Kiểm tra các công thức gửi lên (một hoặc nhiều — ví dụ mỗi size một công thức):
    /// không trùng nguyên liệu trong một công thức, nguyên liệu phải tồn tại và còn đang sử dụng
    /// (nguyên liệu ngừng dùng → 422 NGUYEN_LIEU_NGUNG_DUNG, details = các nguyên liệu bị từ chối; món <paramref name="ngungBan"/>
    /// thì chưa kiểm, để vẫn sửa được tên / giá — kiểm khi mở bán lại),
    /// và đúng loại hàng <paramref name="loaiHang"/> (LoaiHangKhos: đồ uống dùng nguyên liệu pha chế, món bán sẵn
    /// gắn hàng bán sẵn — sai loại → 422 NGUYEN_LIEU_SAI_LOAI).
    /// </summary>
    public async Task KiemTraCongThuc(IEnumerable<List<CongThucDongRequest>> congThucs, string loaiHang, bool ngungBan)
    {
        var danhSach = congThucs.ToList();
        if (danhSach.Any(ct => ct.Select(r => r.MaNguyenLieu).Distinct().Count() != ct.Count))
            throw ApiException.BadRequest("Mỗi nguyên liệu chỉ xuất hiện một lần trong công thức");
        // Công thức ghi số nguyên gam / ml / cái (quy trình kho 3.10): chia hệ số 1000 luôn ra đúng 3 chữ số lẻ, không làm tròn
        if (danhSach.Any(ct => ct.Any(r => r.LuongSuDung!.Value != decimal.Truncate(r.LuongSuDung.Value))))
            throw ApiException.BadRequest("Định lượng trong công thức nhập số nguyên (gam, ml, cái…)");

        var ids = danhSach.SelectMany(ct => ct.Select(r => r.MaNguyenLieu!.Value)).Distinct().ToList();
        var nguyenLieus = await db.NguyenLieus.Where(n => ids.Contains(n.MaNguyenLieu))
            .Select(n => new { n.MaNguyenLieu, n.TenNguyenLieu, n.DangSuDung, n.LoaiHang }).ToListAsync();

        var thieu = ids.Except(nguyenLieus.Select(n => n.MaNguyenLieu)).ToList();
        if (thieu.Count > 0) throw ApiException.NotFound($"Nguyên liệu #{string.Join(", #", thieu)}");

        var ngung = nguyenLieus.Where(n => !n.DangSuDung).Select(n => new { n.MaNguyenLieu, n.TenNguyenLieu }).ToList();
        if (ngung.Count > 0 && !ngungBan)
            throw ApiException.Unprocessable("NGUYEN_LIEU_NGUNG_DUNG",
                $"Nguyên liệu đã ngừng sử dụng: {string.Join(", ", ngung.Select(n => n.TenNguyenLieu))}. Thay bằng nguyên liệu đang dùng.",
                ngung);

        var saiLoai = nguyenLieus.Where(n => n.LoaiHang != loaiHang).Select(n => new { n.MaNguyenLieu, n.TenNguyenLieu }).ToList();
        if (saiLoai.Count > 0)
            throw ApiException.Unprocessable("NGUYEN_LIEU_SAI_LOAI",
                (loaiHang == LoaiHangKhos.BanSan
                    ? "Món bán sẵn phải gắn hàng bán sẵn trong kho, không gắn nguyên liệu pha chế: "
                    : "Hàng bán sẵn không dùng làm nguyên liệu pha chế: ")
                + string.Join(", ", saiLoai.Select(n => n.TenNguyenLieu)) + ".",
                saiLoai);
    }

    /// <summary>
    /// Chủ quán chốt P8: mở bán lại món (các size đang bán) mà công thức còn nguyên liệu đã ngừng sử dụng
    /// → 422 NGUYEN_LIEU_NGUNG_DUNG (cùng mã với khi lưu công thức), phải thay nguyên liệu trong công thức trước.
    /// Đi cùng P7 (không cho ngừng dùng nguyên liệu còn trong công thức đang bán), chặn đường vòng
    /// "ngừng bán món → ngừng dùng nguyên liệu → mở bán lại".
    /// </summary>
    public async Task KiemTraMoBanLai(int maTenMon)
    {
        var ngung = await db.CongThucMons
            .Where(ct => db.ChiTietMons.Any(c => c.MaChiTietMon == ct.MaChiTietMon && c.MaTenMon == maTenMon && c.DangApDung))
            .Where(ct => !ct.NguyenLieu!.DangSuDung)
            .Select(ct => new { ct.MaNguyenLieu, ct.NguyenLieu!.TenNguyenLieu })
            .Distinct().ToListAsync();

        if (ngung.Count > 0)
            throw ApiException.Unprocessable("NGUYEN_LIEU_NGUNG_DUNG",
                $"Công thức còn nguyên liệu đã ngừng sử dụng: {string.Join(", ", ngung.Select(n => n.TenNguyenLieu))}. " +
                "Thay trong công thức trước khi mở bán lại.",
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
