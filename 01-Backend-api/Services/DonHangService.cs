using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.Data.SqlClient;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace CoffeeShop.Api.Services;

public class DonHangService(AppDbContext db, TokenService tokens)
{
    public IQueryable<DonHang> Query() => db.DonHangs
        .Include(d => d.NguoiDung)
        .Include(d => d.NguoiThu)
        .Include(d => d.ChiTiets).ThenInclude(c => c.Toppings)
        .AsSplitQuery();

    /// <summary>Bảng DonHang trơn, không Include — để lọc / đếm / sắp xếp trước khi nạp chi tiết.</summary>
    public IQueryable<DonHang> DonHangs() => db.DonHangs.AsNoTracking();

    public async Task<DonHang> Tim(int id) =>
        await Query().FirstOrDefaultAsync(d => d.MaDonHang == id) ?? throw ApiException.NotFound("Đơn hàng");

    // ------------------------------------------------------------------ ĐẶT MÓN
    /// <summary>
    /// Tạo đơn PENDING. Hệ thống tự:
    ///  - kiểm tra món/size/topping còn bán,
    ///  - áp khuyến mãi đang áp dụng hôm nay của món → lưu vào DonGiaBan,
    ///  - kiểm tra đủ nguyên liệu theo CongThucMon (chưa trừ kho — trừ lúc bắt đầu pha bằng sp_BatDauPhaVaTruKho),
    ///  - snapshot tên món + size, tên & giá topping.
    /// Có MaDonCu (khách đổi giỏ sau khi đã đặt trên tablet), phải kèm đúng MaDoiDon của đơn đó: hủy đơn cũ và tạo đơn mới trong CÙNG transaction — không còn đơn
    /// treo giữ nguyên liệu; món mới lỗi (404 / 422) thì đơn cũ giữ nguyên.
    /// </summary>
    public async Task<DonHang> DatMon(DatMonMoiRequest req, int? maNhanVien)
    {
        var now = GioViet.Now;
        var maDonCu = await DonCuCanHuy(req.MaDonCu, req.MaDoiDon);
        await using var tx = await db.Database.BeginTransactionAsync();
        await XepHangNhanDon();
        // Tồn kho: không tính phần đơn cũ đang giữ, vì đơn đó sắp hủy
        var chiTiets = await DungChiTiet(req, now, maDonSua: maDonCu);
        var donHang = new DonHang
        {
            MaNguoiDung = maNhanVien,
            PhuongThucThanhToan = req.PhuongThucThanhToan,   // không chọn → null (không tự điền CASH, để phân biệt với khách chọn tiền mặt)
            TrangThaiThanhToan = TrangThais.Pending,
            ThoiGianTao = now,
            ChiTiets = chiTiets,
            TongTien = TinhTongTien(chiTiets),
        };
        // Có điều kiện: nhân viên vừa thu tiền / bắt đầu pha đơn cũ → 409, tx tự rollback, không tạo đơn mới
        if (maDonCu is { } cu)
        {
            try
            {
                await CapNhatCoDieuKien(cu,
                    d => d.TrangThaiThanhToan == TrangThais.Pending && d.TrangThaiPhucVu == TrangThaiPhucVus.Waiting,
                    s => s.SetProperty(d => d.TrangThaiThanhToan, TrangThais.Cancelled).SetProperty(d => d.LyDoHuy, "Khách đổi món trên Tablet"),
                    DonVuaDoi);
            }
            catch (ApiException)
            {
                await DonCuCanHuy(cu, req.MaDoiDon); // đọc lại để trả đúng mã DON_CU_DA_THU / DON_CU_DANG_PHA
                throw;
            }
        }
        db.DonHangs.Add(donHang);
        await db.SaveChangesAsync();
        // Đọc lại đơn trước khi commit: đọc lỗi thì chưa có đơn nào, khách gửi lại không thành hai đơn
        var kq = await Tim(donHang.MaDonHang);
        await tx.CommitAsync();
        return kq;
    }

    /// <summary>
    /// Kiểm tra đơn cũ mà khách muốn thay: trả mã đơn cần hủy, null = không có gì để hủy (không gửi, không còn đơn đó, đã hủy).
    ///  - đã thu tiền → 409 DON_CU_DA_THU: tablet báo khách đã trả, không tính tiền lại món đã trả,
    ///  - đang pha / đã phục vụ → 409 DON_CU_DANG_PHA: nguyên liệu đã dùng, để nhân viên xử lý,
    ///  - đơn nhân viên đặt hộ → 409: chỉ đơn khách tự đặt mới thay được (API công khai),
    ///  - thiếu / sai mã riêng của đơn → 403 SAI_MA_DOI_DON. Kiểm sau cùng: đơn đã hủy hoặc đã thu thì không còn gì để hủy trộm,
    ///    máy không có mã vẫn đặt tiếp / biết đơn đã thu.
    /// </summary>
    private async Task<int?> DonCuCanHuy(int? maDonCu, string? maDoiDon)
    {
        if (maDonCu is null) return null;
        var don = await db.DonHangs.AsNoTracking().FirstOrDefaultAsync(d => d.MaDonHang == maDonCu);
        if (don is null || don.TrangThaiThanhToan == TrangThais.Cancelled) return null;
        if (don.MaNguoiDung is not null) throw ApiException.Conflict($"Đơn DH{maDonCu} không phải đơn đặt trên Tablet");
        if (don.TrangThaiThanhToan == TrangThais.Paid)
            throw new ApiException(409, "DON_CU_DA_THU", $"Đơn DH{maDonCu} đã thanh toán");
        if (don.TrangThaiPhucVu != TrangThaiPhucVus.Waiting)
            throw new ApiException(409, "DON_CU_DANG_PHA", $"Đơn DH{maDonCu} đang được pha. Vui lòng gọi nhân viên để đổi món.");
        if (!tokens.DungMaDoiDon(don.MaDonHang, maDoiDon))
            throw new ApiException(403, "SAI_MA_DOI_DON", $"Không đổi được đơn DH{maDonCu} từ máy này. Vui lòng gọi nhân viên.");
        return maDonCu;
    }

    /// <summary>
    /// Nhận đơn lần lượt: đặt món / sửa món giữ khóa này từ lúc kiểm tồn tới khi transaction kết thúc, để hai máy đặt cùng lúc
    /// không cùng lấy phần hàng cuối. Gọi trong transaction, trước khi đọc tồn.
    /// Khóa riêng chứ không khóa dòng NguyenLieu: sp_BatDauPhaVaTruKho giữ DonHang rồi mới khóa NguyenLieu, còn kiểm tồn thì đọc
    /// DonHang — khóa NguyenLieu trước ở đây sẽ khóa chéo với thủ tục.
    /// </summary>
    private async Task XepHangNhanDon()
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @KetQua INT;
                EXEC @KetQua = sp_getapplock @Resource = N'NhanDon', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                IF @KetQua < 0 THROW 50000, N'Quán đang nhận nhiều đơn cùng lúc, hãy thử lại', 1;
                """);
        }
        catch (SqlException ex) when (ex.Number == DbErrors.LoiNghiepVu)
        {
            throw ApiException.Conflict(ex.Message);
        }
    }

    private static decimal TinhTongTien(IEnumerable<ChiTietDonHang> chiTiets) =>
        chiTiets.Sum(c => (c.DonGiaBan + c.Toppings.Sum(t => t.DonGiaTopping)) * c.SoLuong);

    /// <summary>
    /// Dựng danh sách chi tiết đơn từ request (dùng chung cho đặt món và sửa món). Không ghi DB.
    ///  - kiểm tra món/size/topping còn bán → 404 / 422 (MON_NGUNG_BAN, MON_HET_HANG, SIZE_KHONG_AP_DUNG, TOPPING_HET_HANG,
    ///    TOPPING_KHONG_AP_DUNG = topping cho món không thuộc danh mục THEO_SIZE),
    ///  - giá và khuyến mãi lấy tại <paramref name="now"/>; sửa món: món - size và topping có trong <paramref name="dongCu"/> giữ giá
    ///    lúc đặt, chỉ món / topping thêm mới lấy giá hiện tại,
    ///  - kiểm tra đủ nguyên liệu theo CongThucMon → 422 HET_NGUYEN_LIEU,
    ///  - snapshot tên món + size, tên & giá topping.
    /// Sửa món (<paramref name="daCo"/> khác null, chủ quán D4): phần số lượng đơn đã có sẵn (cùng món - size, cùng bộ topping)
    /// KHÔNG kiểm lại còn bán / tồn kho — món cũ vừa tạm hết không chặn cả lần sửa; chỉ dòng mới hoặc phần tăng thêm mới kiểm.
    /// Kho vẫn được kiểm đủ lúc bắt đầu pha (sp_BatDauPhaVaTruKho). Tồn kho khi sửa: tồn dùng được KHÔNG tính phần đơn này đang
    /// giữ (<paramref name="maDonSua"/>), so với lượng cần của TOÀN BỘ đơn mới, nhưng chỉ báo thiếu ở nguyên liệu có phần thêm mới.
    /// </summary>
    private async Task<List<ChiTietDonHang>> DungChiTiet(DatMonRequest req, DateTime now,
        Dictionary<(int MaChiTietMon, string Toppings), int>? daCo = null, int? maDonSua = null, IReadOnlyCollection<ChiTietDonHang>? dongCu = null)
    {
        var maCtms = req.ChiTiet.Select(c => c.MaChiTietMon!.Value).Distinct().ToList();
        var maToppings = req.ChiTiet.SelectMany(c => c.Toppings ?? new()).Distinct().ToList();

        var ctms = await db.ChiTietMons
            .Include(c => c.Mon).ThenInclude(m => m!.KhuyenMais)
            .Include(c => c.Mon).ThenInclude(m => m!.DanhMuc)
            .Include(c => c.KichThuoc)
            .Include(c => c.CongThucs)
            .Where(c => maCtms.Contains(c.MaChiTietMon))
            .AsSplitQuery()
            .ToDictionaryAsync(c => c.MaChiTietMon);
        var toppings = await db.Toppings.Include(t => t.CongThucs)
            .Where(t => maToppings.Contains(t.MaTopping)).ToDictionaryAsync(t => t.MaTopping);

        // Giá lúc đặt của món - size / topping đơn đã có (sửa món): đổi giá hay khuyến mãi sau đó không làm đổi tiền của khách
        dongCu ??= [];
        var giaMonCu = dongCu.GroupBy(c => c.MaChiTietMon).ToDictionary(g => g.Key, g => g.First().DonGiaBan);
        var giaToppingCu = dongCu.SelectMany(c => c.Toppings).GroupBy(t => t.MaTopping).ToDictionary(g => g.Key, g => g.First().DonGiaTopping);

        var canDung = new Dictionary<int, decimal>();    // MaNguyenLieu → lượng cần của phần mới / tăng thêm
        var canDungTong = new Dictionary<int, decimal>(); // MaNguyenLieu → lượng cần của cả đơn (sửa món)
        void Cong(IEnumerable<CongThucMon> ct, int themMoi, int soLuong)
        {
            foreach (var c in ct)
            {
                if (themMoi > 0) canDung[c.MaNguyenLieu] = canDung.GetValueOrDefault(c.MaNguyenLieu) + c.LuongSuDung * themMoi;
                canDungTong[c.MaNguyenLieu] = canDungTong.GetValueOrDefault(c.MaNguyenLieu) + c.LuongSuDung * soLuong;
            }
        }

        var chiTiets = new List<ChiTietDonHang>();
        foreach (var dong in req.ChiTiet)
        {
            if (!ctms.TryGetValue(dong.MaChiTietMon!.Value, out var ctm))
                throw ApiException.NotFound($"Chi tiết món #{dong.MaChiTietMon}");
            var mon = ctm.Mon!;
            var kieuMon = mon.DanhMuc?.KieuMon ?? KieuMons.TheoSize;
            var dsTopping = dong.Toppings ?? new();
            if (dsTopping.Distinct().Count() != dsTopping.Count)
                throw ApiException.BadRequest("Mỗi topping chỉ được chọn tối đa 1 phần/ly");

            var soLuong = dong.SoLuong!.Value;
            // Sửa món: lấy phần đơn đã có sẵn trước (trừ dần nếu nhiều dòng cùng khóa); phần còn lại là phần thêm mới
            var giuLai = 0;
            var khoa = (ctm.MaChiTietMon, KhoaTopping(dsTopping));
            if (daCo is not null && daCo.TryGetValue(khoa, out var conLai) && conLai > 0)
            {
                giuLai = Math.Min(conLai, soLuong);
                daCo[khoa] = conLai - giuLai;
            }
            var themMoi = soLuong - giuLai;

            if (themMoi > 0)
            {
                if (mon.NgungBan) throw ApiException.Unprocessable("MON_NGUNG_BAN", $"Món \"{mon.TenMon}\" đã ngừng kinh doanh");
                // Chưa gắn kho (không công thức) → không bán được, giống thực đơn (Mapping.DuNguyenLieu)
                if (!mon.ConHang || ctm.CongThucs.Count == 0) throw ApiException.Unprocessable("MON_HET_HANG", $"Món \"{mon.TenMon}\" tạm hết hàng");
                if (!ctm.DangApDung) throw ApiException.Unprocessable("SIZE_KHONG_AP_DUNG", $"Size {ctm.MaKichThuoc} của \"{mon.TenMon}\" không còn bán");
                // Chỉ món theo size (trà sữa) được thêm topping — cà phê, trà, bánh thì không (chủ quán 03/12/2026)
                if (dsTopping.Count > 0 && !KieuMons.ChoTopping(kieuMon))
                    throw ApiException.Unprocessable("TOPPING_KHONG_AP_DUNG", $"Món \"{mon.TenMon}\" không thêm được topping");
            }

            var chiTiet = new ChiTietDonHang
            {
                MaChiTietMon = ctm.MaChiTietMon,
                // Món một giá không có size → hóa đơn / bếp chỉ ghi tên món
                TenMonLuu = KieuMons.MotGia(kieuMon) ? mon.TenMon : $"{mon.TenMon} - {ctm.KichThuoc?.TenKichThuoc ?? ctm.MaKichThuoc}",
                DonGiaBan = giaMonCu.TryGetValue(ctm.MaChiTietMon, out var giaCu)
                    ? giaCu
                    : Mapping.GiaSauGiam(ctm.GiaBan, mon.KhuyenMaiTai(now), now),
                SoLuong = soLuong,
                GhiChu = dong.GhiChu,
            };
            Cong(ctm.CongThucs, themMoi, soLuong);

            foreach (var maTp in dsTopping)
            {
                if (!toppings.TryGetValue(maTp, out var tp)) throw ApiException.NotFound($"Topping #{maTp}");
                if (themMoi > 0 && (tp.NgungBan || !tp.ConHang || tp.CongThucs.Count == 0))
                    throw ApiException.Unprocessable("TOPPING_HET_HANG", $"Topping \"{tp.TenTopping}\" hiện không phục vụ");
                chiTiet.Toppings.Add(new ChiTietDonHangTopping
                {
                    MaTopping = tp.MaTopping, TenToppingLuu = tp.TenTopping,
                    DonGiaTopping = giaToppingCu.GetValueOrDefault(tp.MaTopping, tp.GiaThem),
                });
                Cong(tp.CongThucs, themMoi, soLuong);
            }
            chiTiets.Add(chiTiet);
        }

        // Kiểm tra tồn kho: chặn đơn không thể pha chế ngay từ lúc đặt; kho chỉ bị trừ lúc bắt đầu pha nên tính trên tồn dùng được
        // (Trong kho còn hạn trừ phần các đơn chờ đang giữ). Sửa món: bỏ phần đơn này đang giữ, so với cả đơn mới, chỉ xét nguyên
        // liệu có phần thêm mới (D4: phần đã có không chặn lần sửa)
        var thieu = maDonSua is { } maDon
            ? (await TimThieu(canDungTong, boQuaDon: maDon)).Where(t => canDung.ContainsKey(t.MaNguyenLieu)).Select(t => t.ChiTiet).ToList()
            : (await TimThieu(canDung)).Select(t => t.ChiTiet).ToList();
        if (thieu.Count > 0) throw HetNguyenLieu(thieu);
        return chiTiets;
    }

    /// <summary>Khóa bộ topping của một dòng (không phụ thuộc thứ tự chọn), vd "1,3".</summary>
    private static string KhoaTopping(IEnumerable<int> maToppings) => string.Join(",", maToppings.Order());

    /// <summary>422 HET_NGUYEN_LIEU, <c>details</c> = từng nguyên liệu thiếu (cùng dạng khi đặt món, thu tiền và bắt đầu pha).</summary>
    private static ApiException HetNguyenLieu(object thieu) =>
        ApiException.Unprocessable("HET_NGUYEN_LIEU", "Không đủ nguyên liệu để pha chế đơn này", thieu);

    /// <summary>
    /// Các nguyên liệu còn ít hơn lượng cần (MaNguyenLieu → lượng cần). Tính trên tồn dùng được (TonDungDuoc): hàng còn hạn — đúng
    /// như sp_BatDauPhaVaTruKho trừ — bớt phần các đơn chờ đang giữ (<paramref name="giuChoDonCho"/> = false khi lấy chi tiết
    /// lỗi lúc bắt đầu pha, cho khớp thủ tục). conTon = lượng dùng được (không âm).
    /// </summary>
    private async Task<List<(int MaNguyenLieu, object ChiTiet)>> TimThieu(Dictionary<int, decimal> canDung, bool giuChoDonCho = true, int? boQuaDon = null)
    {
        var maNls = canDung.Keys.ToList();
        var nls = await db.NguyenLieus.AsNoTracking().Where(n => maNls.Contains(n.MaNguyenLieu)).ToDictionaryAsync(n => n.MaNguyenLieu);
        var dungDuoc = await db.TinhTonDungDuoc(maNls, giuChoDonCho, boQuaDon);
        decimal Con(int ma) => Math.Max(0, dungDuoc.GetValueOrDefault(ma));
        return canDung
            .Where(kv => Con(kv.Key) < kv.Value)
            .Select(kv => (kv.Key, (object)new { tenNguyenLieu = nls[kv.Key].TenNguyenLieu, canDung = kv.Value, conTon = Con(kv.Key), donViTinh = nls[kv.Key].DonViCongThuc }))
            .ToList();
    }

    /// <summary>Đơn chờ chưa thu tiền từ ngày trước: qua ngày đã nhả phần giữ hàng (TonDungDuoc).</summary>
    private static bool DaNhaHang(DonHang d) =>
        d.TrangThaiThanhToan == TrangThais.Pending && d.TrangThaiPhucVu == TrangThaiPhucVus.Waiting && d.ThoiGianTao < GioViet.Today;

    /// <summary>
    /// Trước khi thu tiền / bắt đầu pha đơn đã nhả hàng: phần còn lại sau khi trừ các đơn đang giữ phải đủ cho đơn này, thiếu → 422
    /// HET_NGUYEN_LIEU — không lấy hàng của đơn đã thu tiền (chủ quán 30/12/2026). Gọi trong transaction; đọc lại đơn sau khi
    /// có khóa vì máy khác có thể vừa thu, pha hoặc hủy trong lúc chờ.
    /// </summary>
    private async Task KiemKhoDonDaNhaHang(int id, Action<DonHang>? kiemTra = null)
    {
        await XepHangNhanDon();
        db.ChangeTracker.Clear();
        var don = await Tim(id);
        kiemTra?.Invoke(don);
        if (!DaNhaHang(don)) return;
        var thieu = await TimThieu(await CanDungTheoDon(id), boQuaDon: id);
        if (thieu.Count > 0) throw HetNguyenLieu(thieu.Select(t => t.ChiTiet).ToList());
    }

    /// <summary>Lượng nguyên liệu cần để pha cả đơn (công thức món - size + topping gọi thêm), MaNguyenLieu → lượng.</summary>
    private async Task<Dictionary<int, decimal>> CanDungTheoDon(int id)
    {
        var dong = db.ChiTietDonHangs.Where(c => c.MaDonHang == id);
        var theoMon = await dong
            .Join(db.CongThucMons, c => (int?)c.MaChiTietMon, ct => ct.MaChiTietMon,
                (c, ct) => new { ct.MaNguyenLieu, Luong = ct.LuongSuDung * c.SoLuong })
            .ToListAsync();
        var theoTopping = await dong
            .SelectMany(c => c.Toppings, (c, t) => new { c.SoLuong, t.MaTopping })
            .Join(db.CongThucMons, x => (int?)x.MaTopping, ct => ct.MaTopping,
                (x, ct) => new { ct.MaNguyenLieu, Luong = ct.LuongSuDung * x.SoLuong })
            .ToListAsync();

        // Một đơn chỉ vài dòng → gộp theo nguyên liệu ngay trong bộ nhớ
        return theoMon.Concat(theoTopping)
            .GroupBy(x => x.MaNguyenLieu)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Luong));
    }

    // ------------------------------------------------------------------ SỬA MÓN
    private const string KhongSuaDuoc = "Chỉ sửa được đơn chưa thanh toán và chưa bắt đầu pha";

    /// <summary>
    /// PUT /don-hang/{id}: thay TOÀN BỘ món của đơn PENDING chưa SERVED, tính lại TongTien.
    /// Kiểm tra giống đặt món nhưng chỉ cho phần mới / tăng thêm (phần đã có trong đơn không kiểm lại — D4);
    /// món / topping đã có giữ giá lúc đặt, món thêm mới lấy giá và khuyến mãi hiện tại; không trừ kho;
    /// giữ nguyên người tạo, giờ tạo, số nhận món, trạng thái phục vụ.
    /// </summary>
    public async Task<DonHang> SuaMon(int id, SuaMonRequest req)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await XepHangNhanDon();
        var don = await Tim(id);
        // Chỉ đơn Chờ phục vụ (chủ quán P15): đơn đã bắt đầu pha đã bị trừ kho theo món cũ
        if (don.TrangThaiThanhToan != TrangThais.Pending || don.TrangThaiPhucVu != TrangThaiPhucVus.Waiting)
            throw ApiException.Conflict(KhongSuaDuoc);
        // Máy khác vừa sửa món của đơn này → không ghi đè lên bản người sửa chưa thấy
        if (req.ChiTietDaXem is { } daXem && !daXem.Order().SequenceEqual(don.ChiTiets.Select(c => c.MaChiTietDon).Order()))
            throw ApiException.Conflict(DonVuaDoi);

        // Số lượng đơn đang có theo (món - size, bộ topping): phần này không kiểm lại còn bán / tồn kho (D4)
        var daCo = don.ChiTiets
            .GroupBy(c => (c.MaChiTietMon, KhoaTopping(c.Toppings.Select(t => t.MaTopping))))
            .ToDictionary(g => g.Key, g => g.Sum(c => c.SoLuong));

        // Kiểm tra & dựng món mới TRƯỚC khi ghi: lỗi 404/422 thì đơn cũ giữ nguyên
        var chiTiets = await DungChiTiet(req, GioViet.Now, daCo, id, don.ChiTiets);
        var tongTien = TinhTongTien(chiTiets);
        var phuongThuc = req.PhuongThucThanhToan ?? don.PhuongThucThanhToan;
        db.ChangeTracker.Clear();

        // Câu ghi ĐẦU TIÊN là cập nhật có điều kiện trên dòng DonHang: vừa kiểm tra lại trạng thái, vừa giữ khóa dòng
        // tới khi commit → thu tiền / bắt đầu pha chạy cùng lúc phải chờ (bắt đầu pha sau đó trừ kho theo món MỚI), hoặc ta nhận 409 nếu chúng xong trước.
        await CapNhatCoDieuKien(id, // 409 thì tx chưa commit → tự rollback khi dispose
            d => d.TrangThaiThanhToan == TrangThais.Pending && d.TrangThaiPhucVu == TrangThaiPhucVus.Waiting,
            s => s.SetProperty(d => d.TongTien, tongTien).SetProperty(d => d.PhuongThucThanhToan, phuongThuc),
            KhongSuaDuoc);

        // Không có ON DELETE CASCADE: xóa topping của các dòng → xóa dòng → thêm dòng mới
        await db.ChiTietDonHangToppings
            .Where(t => db.ChiTietDonHangs.Any(c => c.MaChiTietDon == t.MaChiTietDon && c.MaDonHang == id))
            .ExecuteDeleteAsync();
        await db.ChiTietDonHangs.Where(c => c.MaDonHang == id).ExecuteDeleteAsync();
        foreach (var c in chiTiets) c.MaDonHang = id;
        db.ChiTietDonHangs.AddRange(chiTiets);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        db.ChangeTracker.Clear();
        return await Tim(id);
    }

    // ------------------------------------------------------------------ THANH TOÁN
    /// <summary>
    /// Gọi stored procedure sp_ThanhToan: đổi PAID có điều kiện (chỉ đơn còn PENDING) + ghi hình thức, giờ thu tiền,
    /// người thu tiền. Không trừ kho (chủ quán Q3: kho trừ lúc bắt đầu pha). Hai lần thu cùng lúc → một lần thành công, lần kia 409.
    /// Đơn chờ từ ngày trước đã nhả phần giữ hàng → kiểm lại kho, thiếu thì 422 HET_NGUYEN_LIEU, không thu (chủ quán 30/12/2026).
    /// </summary>
    /// <param name="maNguoiThu">Người đang đăng nhập bấm thu tiền (lấy từ token, không nhận từ client).</param>
    public async Task<ThanhToanResponse> ThanhToan(int id, ThanhToanRequest req, int? maNguoiThu)
    {
        void KiemTraThuDuoc(DonHang d)
        {
            if (d.TrangThaiThanhToan != TrangThais.Pending)
                throw ApiException.Conflict($"Đơn đang ở trạng thái {TenThanhToan(d.TrangThaiThanhToan)}, không thể thanh toán");
            if (req.TienKhachDua is { } dua && dua < d.TongTien)
                throw ApiException.BadRequest($"Tiền khách đưa ({dua:N0}) nhỏ hơn tổng tiền ({d.TongTien:N0})");
        }

        var don = await Tim(id);
        KiemTraThuDuoc(don);

        // Khóa nhận đơn giữ tới khi ghi PAID (thu xong đơn lại giữ hàng), để đơn mới không lấy mất phần vừa kiểm
        await using var tx = DaNhaHang(don) ? await db.Database.BeginTransactionAsync() : null;
        if (tx is not null) await KiemKhoDonDaNhaHang(id, KiemTraThuDuoc);

        try
        {
            // Hình thức thanh toán ghi trong thủ tục, cùng lúc chuyển PAID — lần thu bị từ chối không ghi đè gì
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_ThanhToan @MaDonHang = {id}, @MaNguoiThu = {maNguoiThu}, @PhuongThucThanhToan = {req.PhuongThucThanhToan}");
        }
        catch (SqlException ex) when (ex.Number == DbErrors.LoiNghiepVu)
        {
            // Chỉ câu do thủ tục tự ném (THROW 50000) là câu cho người dùng; lỗi SQL khác để middleware trả 500 "Lỗi hệ thống"
            throw ApiException.Conflict(ex.Message);
        }
        if (tx is not null) await tx.CommitAsync();

        db.ChangeTracker.Clear();
        var daThanhToan = await Tim(id);
        var canhBao = await db.NguyenLieus
            .Where(n => n.DangSuDung && n.SoLuongTon <= n.MucCanhBaoToiThieu)
            .OrderBy(n => n.TenNguyenLieu)
            .Select(n => new CanhBaoKhoDto(n.MaNguyenLieu, n.TenNguyenLieu, n.SoLuongTon, n.MucCanhBaoToiThieu, n.DonViTinh))
            .ToListAsync();
        var tienThua = req.TienKhachDua is { } t ? t - daThanhToan.TongTien : 0;
        return new ThanhToanResponse(daThanhToan.ToDto(), tienThua, canhBao);
    }

    /// <summary>Khách đổi QR ↔ tiền mặt trên tablet (không tạo đơn trùng). Chỉ áp dụng cho đơn còn PENDING.</summary>
    public async Task<DonHang> DoiPhuongThuc(int id, string phuongThuc)
    {
        var don = await db.DonHangs.AsNoTracking().FirstOrDefaultAsync(d => d.MaDonHang == id) ?? throw ApiException.NotFound("Đơn hàng");
        if (don.TrangThaiThanhToan != TrangThais.Pending)
            throw ApiException.Conflict($"Đơn đang ở trạng thái {TenThanhToan(don.TrangThaiThanhToan)}, không đổi được phương thức thanh toán");
        if (don.PhuongThucThanhToan == phuongThuc) return don;

        // Cập nhật có điều kiện: nhân viên vừa thu tiền giữa lúc đọc và lúc ghi → 0 dòng → 409, không ghi đè hình thức đã thu
        await CapNhatCoDieuKien(id,
            d => d.TrangThaiThanhToan == TrangThais.Pending,
            s => s.SetProperty(d => d.PhuongThucThanhToan, phuongThuc),
            DonVuaDoi);

        don.PhuongThucThanhToan = phuongThuc;
        return don;
    }

    /// <summary>Câu 409 khi cập nhật có điều kiện không khớp dòng nào: đơn vừa đổi ở máy khác giữa lúc đọc và lúc ghi.</summary>
    private const string DonVuaDoi = "Đơn vừa được cập nhật ở máy khác, hãy tải lại";

    /// <summary>
    /// Cập nhật CÓ ĐIỀU KIỆN dòng DonHang (mẫu dùng chung cho sửa món, đổi hình thức, đổi số, phục vụ, hủy): chỉ ghi khi đơn
    /// còn thỏa <paramref name="dieuKien"/> — kiểm tra và ghi trong một câu SQL, có khóa dòng; máy khác vừa đổi đơn giữa lúc
    /// đọc và lúc ghi → 0 dòng → 409 <paramref name="cau409"/>. Kiểm tra trước trên bản đã đọc vẫn giữ để trả câu cụ thể hơn.
    /// </summary>
    private async Task CapNhatCoDieuKien(int id, Expression<Func<DonHang, bool>> dieuKien,
        Expression<Func<SetPropertyCalls<DonHang>, SetPropertyCalls<DonHang>>> gan, string cau409)
    {
        var soDong = await db.DonHangs.Where(d => d.MaDonHang == id).Where(dieuKien).ExecuteUpdateAsync(gan);
        if (soDong == 0) throw ApiException.Conflict(cau409);
    }

    // ------------------------------------------------------------------ PHỤC VỤ TẠI QUẦY
    /// <summary>Đơn đang giữ số = có số + chưa phục vụ xong + chưa hủy (trùng điều kiện index UX_DonHang_SoNhanMon_DangGiu).</summary>
    private IQueryable<DonHang> DonDangGiuSo(int soNhanMon) => db.DonHangs.AsNoTracking().Where(d =>
        d.SoNhanMon == soNhanMon
        && (d.TrangThaiPhucVu == TrangThaiPhucVus.Waiting || d.TrangThaiPhucVu == TrangThaiPhucVus.Preparing)
        && d.TrangThaiThanhToan != TrangThais.Cancelled);

    private static ApiException SoDangDung(int so, int maDonGiu) => new(409, "SO_NHAN_MON_DANG_DUNG",
        $"Số {so} đang được dùng cho đơn DH{maDonGiu} (chưa phục vụ xong). Hãy chọn số khác.",
        new { soNhanMon = so, maDonHangDangGiu = maDonGiu });

    /// <summary>
    /// Gán / đổi / bỏ (null) số nhận món. Chỉ khi đơn chưa phục vụ xong và chưa hủy.
    /// Kiểm tra trùng trước, và vẫn bắt lỗi unique index cho trường hợp hai máy gán cùng số cùng lúc.
    /// </summary>
    public async Task<DonHang> GanSoNhanMon(int id, int? soNhanMon)
    {
        var don = await Tim(id);
        if (don.TrangThaiThanhToan == TrangThais.Cancelled || don.TrangThaiPhucVu == TrangThaiPhucVus.Served)
            throw ApiException.Conflict("Đơn đã phục vụ hoặc đã hủy, không đổi được số nhận món");
        if (don.SoNhanMon == soNhanMon) return don; // gửi lại đúng số đang có → không tính là trùng

        if (soNhanMon is { } so)
        {
            var maDonGiu = await DonDangGiuSo(so).Where(d => d.MaDonHang != id).Select(d => (int?)d.MaDonHang).FirstOrDefaultAsync();
            if (maDonGiu is { } ma) throw SoDangDung(so, ma);
        }

        // Cập nhật có điều kiện: máy khác vừa chuyển SERVED / hủy đơn giữa lúc kiểm tra và lúc ghi → 0 dòng → 409
        try
        {
            await CapNhatCoDieuKien(id,
                d => d.TrangThaiPhucVu != TrangThaiPhucVus.Served && d.TrangThaiThanhToan != TrangThais.Cancelled,
                s => s.SetProperty(d => d.SoNhanMon, soNhanMon),
                "Đơn đã phục vụ hoặc đã hủy, không đổi được số nhận món");
        }
        catch (SqlException ex) when (soNhanMon is not null && DbErrors.LaTrungKhoa(ex))
        {
            // Hai máy gán cùng số cùng lúc: unique index lọc chặn máy thứ hai
            var soTrung = soNhanMon.Value;
            var ma = await DonDangGiuSo(soTrung).Where(d => d.MaDonHang != id).Select(d => (int?)d.MaDonHang).FirstOrDefaultAsync();
            throw ma is { } m ? SoDangDung(soTrung, m) : new ApiException(409, "SO_NHAN_MON_DANG_DUNG", $"Số {soTrung} đang được dùng cho đơn khác. Hãy chọn số khác.");
        }

        db.ChangeTracker.Clear();
        return await Tim(id);
    }

    private const string ChuaThuTien = "Đơn chưa thu tiền: hãy thu tiền trước khi xác nhận đã phục vụ";

    private static string TenPhucVu(string trangThai) => trangThai switch
    {
        TrangThaiPhucVus.Waiting => "Chờ phục vụ",   // cùng chữ với web admin
        TrangThaiPhucVus.Preparing => "Đang chuẩn bị",
        TrangThaiPhucVus.Served => "Đã phục vụ",
        _ => trangThai,
    };

    /// <summary>Tên tiếng Việt của trạng thái thanh toán cho câu 409 (không đưa mã PAID / CANCELLED cho người dùng).</summary>
    private static string TenThanhToan(string trangThai) => trangThai switch
    {
        TrangThais.Pending => "Chưa thu",
        TrangThais.Paid => "Đã thu",
        TrangThais.Cancelled => "Đã hủy",
        _ => trangThai,
    };

    /// <summary>
    /// Chỉ cho bước kế tiếp: WAITING → PREPARING → SERVED (không bỏ bước, không lùi).
    /// SERVED chỉ khi đơn đã thu tiền (chủ quán Q5: bắt buộc thu tiền trước khi phục vụ).
    /// </summary>
    public async Task<DonHang> DoiTrangThaiPhucVu(int id, string trangThaiMoi)
    {
        var don = await Tim(id);
        if (don.TrangThaiThanhToan == TrangThais.Cancelled) throw ApiException.Conflict("Đơn đã bị hủy");

        var hienTai = don.TrangThaiPhucVu;
        var buocKe = hienTai switch
        {
            TrangThaiPhucVus.Waiting => TrangThaiPhucVus.Preparing,
            TrangThaiPhucVus.Preparing => TrangThaiPhucVus.Served,
            _ => null,
        };
        if (trangThaiMoi != buocKe)
            throw ApiException.Conflict(hienTai == TrangThaiPhucVus.Waiting && trangThaiMoi == TrangThaiPhucVus.Served
                ? "Đơn chưa bắt đầu chuẩn bị, không thể xác nhận đã phục vụ"
                : $"Đơn đang ở trạng thái {TenPhucVu(hienTai)}, không chuyển sang {TenPhucVu(trangThaiMoi)} được");
        if (trangThaiMoi == TrangThaiPhucVus.Preparing) await BatDauPha(id, don);
        else await XacNhanDaPhucVu(id, don);

        db.ChangeTracker.Clear();
        return await Tim(id);
    }

    /// <summary>
    /// WAITING → PREPARING và trừ kho theo công thức (chủ quán Q3) trong thủ tục sp_BatDauPhaVaTruKho, cùng một transaction.
    /// Thiếu nguyên liệu → 422 HET_NGUYEN_LIEU kèm từng nguyên liệu thiếu, đơn giữ nguyên Chờ phục vụ, kho không đổi.
    /// Thủ tục chỉ so với Trong kho nên đơn đã nhả hàng phải kiểm phần các đơn khác đang giữ trước.
    /// </summary>
    private async Task BatDauPha(int id, DonHang don)
    {
        try
        {
            // tx nằm trong try: thủ tục báo lỗi thì đã rollback, phải đóng tx trước khi catch đọc CSDL tiếp
            await using var tx = DaNhaHang(don) ? await db.Database.BeginTransactionAsync() : null;
            if (tx is not null) await KiemKhoDonDaNhaHang(id);
            await db.Database.ExecuteSqlInterpolatedAsync($"EXEC sp_BatDauPhaVaTruKho @MaDonHang = {id}");
            if (tx is not null) await tx.CommitAsync();
        }
        catch (SqlException ex) when (ex.Number == DbErrors.ThieuNguyenLieu)
        {
            throw HetNguyenLieu((await TimThieu(await CanDungTheoDon(id), giuChoDonCho: false)).Select(t => t.ChiTiet).ToList());
        }
        catch (SqlException ex) when (ex.Number == DbErrors.LoiNghiepVu)
        {
            throw ApiException.Conflict(ex.Message);
        }
    }

    /// <summary>PREPARING → SERVED; chỉ khi đơn đã thu tiền (chủ quán Q5).</summary>
    private async Task XacNhanDaPhucVu(int id, DonHang don)
    {
        if (don.TrangThaiThanhToan != TrangThais.Paid) throw ApiException.Conflict(ChuaThuTien);

        // Cập nhật có điều kiện: hai máy bấm cùng lúc thì chỉ một máy thành công; đơn vẫn phải đang PAID
        await CapNhatCoDieuKien(id,
            d => d.TrangThaiPhucVu == TrangThaiPhucVus.Preparing && d.TrangThaiThanhToan == TrangThais.Paid,
            s => s.SetProperty(d => d.TrangThaiPhucVu, TrangThaiPhucVus.Served),
            DonVuaDoi);
    }

    // ------------------------------------------------------------------ HỦY / HOÀN TIỀN
    /// <summary>
    /// Quản lý hủy đơn (ghi LyDoHuy).
    /// - Đơn đã thu tiền: đánh dấu DaHoanTien + GioHoanTien.
    /// - Kho (chủ quán Q3, Q4; 29/12/2026): đơn đã bắt đầu pha thì chỉ bánh (hàng bán sẵn) cộng lại kho, nguyên liệu pha chế và
    ///   topping coi như đã tiêu hao. Đơn Chờ phục vụ mà đã bị trừ kho (thu tiền trước khi pha theo luật cũ) → trả lại hết (P14).
    ///   Mỗi hàng trả lại ghi một dòng LichSuKho "HoanKhoHuyDon".
    /// - Đơn đã phục vụ: không hủy được (chủ quán Q5) → 409.
    /// Cập nhật có điều kiện theo trạng thái thanh toán + phục vụ vừa đọc: thu tiền / bắt đầu pha xen giữa lúc đọc và lúc ghi
    /// → 409 (không thành đơn "Đã hủy" mà đã thu tiền nhưng thiếu cờ hoàn tiền, không trả kho của đơn vừa bắt đầu pha).
    /// </summary>
    public async Task<DonHang> Huy(int id, string lyDo)
    {
        var don = await Tim(id);
        if (don.TrangThaiThanhToan == TrangThais.Cancelled) throw ApiException.Conflict("Đơn đã bị hủy trước đó");
        if (don.TrangThaiPhucVu == TrangThaiPhucVus.Served) throw ApiException.Conflict("Đơn đã phục vụ, không hủy được");

        var thanhToanDaDoc = don.TrangThaiThanhToan;
        var phucVuDaDoc = don.TrangThaiPhucVu;
        bool hoanTien = thanhToanDaDoc == TrangThais.Paid;
        var now = GioViet.Now;
        DateTime? gioHoanTien = hoanTien ? now : null;

        await using var tx = await db.Database.BeginTransactionAsync();
        await CapNhatCoDieuKien(id, // 409 thì tx chưa commit → tự rollback khi dispose
            d => d.TrangThaiThanhToan == thanhToanDaDoc && d.TrangThaiPhucVu == phucVuDaDoc,
            s => s
                .SetProperty(d => d.TrangThaiThanhToan, TrangThais.Cancelled)
                .SetProperty(d => d.LyDoHuy, lyDo)
                .SetProperty(d => d.DaHoanTien, hoanTien)
                .SetProperty(d => d.GioHoanTien, gioHoanTien),
            DonVuaDoi);

        await HoanKho(id, now, daPha: phucVuDaDoc == TrangThaiPhucVus.Preparing);
        await tx.CommitAsync();

        db.ChangeTracker.Clear();
        return await Tim(id);
    }

    /// <summary>
    /// Trả lại kho lượng đã trừ theo đơn, ghi LichSuKho "HoanKhoHuyDon" cùng số tiền đã trừ; giá 1 đơn vị tính lại bình quân
    /// như một lần nhập (KhoService.GiaBinhQuan). <paramref name="daPha"/>: đơn đã bắt đầu pha → chỉ trả hàng bán sẵn (bánh).
    /// Đơn chưa bị trừ (luật mới: chưa pha thì chưa trừ) → không làm gì. Gọi trong transaction của Huy.
    /// </summary>
    private async Task HoanKho(int id, DateTime now, bool daPha)
    {
        var dongTru = db.LichSuKhos.Where(l => l.MaDonHang == id && l.LoaiGiaoDich == LoaiGiaoDichs.TieuHaoTheoDon);
        if (daPha)
            dongTru = dongTru.Where(l => db.NguyenLieus.IgnoreQueryFilters()
                .Any(n => n.MaNguyenLieu == l.MaNguyenLieu && n.LoaiHang == LoaiHangKhos.BanSan));
        // Thứ tự khóa theo mã tăng dần (như thủ tục pha khóa NguyenLieu) để tránh deadlock
        foreach (var maNguyenLieu in await dongTru.Select(l => l.MaNguyenLieu).Distinct().OrderBy(ma => ma).ToListAsync())
        {
            var nl = await db.NguyenLieus
                .FromSqlInterpolated($"SELECT * FROM NguyenLieu WITH (UPDLOCK, HOLDLOCK) WHERE MaNguyenLieu = {maNguyenLieu}")
                .IgnoreQueryFilters()
                .FirstAsync();
            // Đọc số đã trừ sau khi khóa: máy khác có thể vừa sửa phiếu nhập, tiền của dòng tiêu hao đã tính lại (KhoService.SuaPhieu)
            var daTru = await dongTru.AsNoTracking().Where(l => l.MaNguyenLieu == maNguyenLieu)
                .Select(l => new { l.SoLuongThayDoi, l.ThanhTien }).ToListAsync();
            var soLuong = -daTru.Sum(l => l.SoLuongThayDoi);
            var tien = daTru.Exists(l => l.ThanhTien is null) ? null : daTru.Sum(l => l.ThanhTien);
            nl.DonGiaNhap = KhoService.GiaBinhQuan(nl.SoLuongTon, nl.DonGiaNhap, soLuong, tien);
            nl.SoLuongTon += soLuong;
            db.LichSuKhos.Add(new LichSuKho
            {
                MaNguyenLieu = maNguyenLieu, MaDonHang = id, LoaiGiaoDich = LoaiGiaoDichs.HoanKhoHuyDon,
                SoLuongThayDoi = soLuong, ThoiGian = now, GhiChu = $"Hoàn kho do hủy đơn hàng #{id} ({(daPha ? "hàng bán sẵn" : "chưa pha")})", ThanhTien = tien,
            });
        }
        await db.SaveChangesAsync();
    }
}
