using System.Globalization;
using CoffeeShop.Api.Common;
using CoffeeShop.Api.Data;
using CoffeeShop.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShop.Api.Services;

public class KhoService(AppDbContext db)
{
    private const int SoNgayThongKe = 7;

    /// <summary>Số theo kiểu Việt Nam như web hiện (1.942,4) — không phụ thuộc ngôn ngữ của máy chủ.</summary>
    private static string SoVn(decimal so) => so.ToString("#,##0.###", CultureInfo.GetCultureInfo("vi-VN"));
    private const decimal NguongNgayConLai = 2; // còn ≤ 2 ngày dùng → coi như sắp hết

    /// <summary>
    /// Danh sách nguyên liệu kèm dự báo số ngày còn dùng được (dựa trên LichSuKho 7 ngày gần nhất).
    /// <paramref name="maNguyenLieu"/> = chỉ tính cho một nguyên liệu (<see cref="Mot"/>).
    /// </summary>
    public async Task<List<NguyenLieuDto>> DanhSach(bool? sapHet, bool? dangSuDung, int? maNguyenLieu = null)
    {
        var tu = GioViet.Now.AddDays(-SoNgayThongKe);
        var lichSu = db.LichSuKhos
            // Hoàn kho do hủy đơn (số dương) bù lại phần đã trừ của đơn đó → không tính là đã tiêu hao.
            // Hai loại là hằng → SQL nhận IN (N'…', N'…'); danh sách cả kho nhờ vậy tìm thẳng trên IX_LichSuKho_Loai_ThoiGian.
            // Đổi thành tham số thì SQL không còn tìm theo thời gian được và quét cả index (~40 nghìn trang / năm dữ liệu).
            .Where(l => (l.LoaiGiaoDich == LoaiGiaoDichs.TieuHaoTheoDon || l.LoaiGiaoDich == LoaiGiaoDichs.HoanKhoHuyDon) && l.ThoiGian >= tu);
        var q = db.NguyenLieus.AsNoTracking();
        if (maNguyenLieu is { } id)
        {
            lichSu = lichSu.Where(l => l.MaNguyenLieu == id);
            q = q.Where(n => n.MaNguyenLieu == id);
        }
        if (dangSuDung is { } d) q = q.Where(n => n.DangSuDung == d);

        var tieuHao = await lichSu
            .GroupBy(l => l.MaNguyenLieu)
            .Select(g => new { g.Key, Tong = -g.Sum(l => l.SoLuongThayDoi) })
            .ToDictionaryAsync(x => x.Key, x => x.Tong);

        var homNay = GioViet.Today;

        var list = (await q.OrderBy(n => n.TenNguyenLieu).ToListAsync()).Select(n =>
        {
            var tbNgay = Math.Round(tieuHao.GetValueOrDefault(n.MaNguyenLieu) / SoNgayThongKe, 2);
            decimal? conLai = tbNgay > 0 ? Math.Round(n.SoLuongTon / tbNgay, 1) : null;
            var sap = n.SoLuongTon <= n.MucCanhBaoToiThieu || conLai <= NguongNgayConLai;
            // Không lô: một ngày hết hạn cho cả số Trong kho; hết hàng thì không có hạn để báo
            var han = n.SoLuongTon > 0 ? n.HanSuDung : null;
            var tinhTrangHan = TinhTrangHans.Cua(han, homNay);
            var hetHan = tinhTrangHan == TinhTrangHans.HetHan ? n.SoLuongTon : 0;
            return new NguyenLieuDto(n.MaNguyenLieu, n.TenNguyenLieu, n.DonViTinh, n.SoLuongTon,
                n.MucCanhBaoToiThieu, n.DangSuDung, sap, tbNgay, conLai, han, hetHan, tinhTrangHan, n.LoaiHang,
                n.DonViCongThuc, n.DonGiaNhap);
        });
        if (sapHet is { } s) list = list.Where(n => n.SapHet == s);
        return list.ToList();
    }

    public async Task<NguyenLieuDto> Mot(int id) =>
        (await DanhSach(null, null, id)).SingleOrDefault() ?? throw ApiException.NotFound("Nguyên liệu");

    /// <summary>
    /// Chủ quán chốt P7: không cho ngừng sử dụng nguyên liệu còn nằm trong công thức của món-size đang bán
    /// hoặc topping chưa ngừng bán (kho vẫn bị trừ theo dòng đó) → 409, câu báo nêu tên để sửa công thức trước
    /// (hàng của bánh: ngừng bán món, vì bánh không có công thức để sửa).
    /// </summary>
    public async Task KiemTraCoTheNgungDung(NguyenLieu nl)
    {
        var id = nl.MaNguyenLieu;
        var monSize = await (
            from ct in db.CongThucMons
            join c in db.ChiTietMons on ct.MaChiTietMon equals c.MaChiTietMon
            join m in db.Mons on c.MaTenMon equals m.MaTenMon
            where ct.MaNguyenLieu == id && c.DangApDung && !m.NgungBan
            orderby m.TenMon, c.GiaBan   // size nhỏ (rẻ) trước: M rồi L
            select new { m.TenMon, c.MaKichThuoc }).ToListAsync();
        if (nl.LoaiHang == LoaiHangKhos.BanSan && monSize.Count > 0)
            throw ApiException.Conflict(
                $"Hàng của món đang bán: {string.Join(", ", monSize.Select(x => x.TenMon).Distinct())}. Ngừng bán món đó trước khi ngừng sử dụng.");
        // Gom size theo món cho câu báo ngắn: "Bạc xỉu (M, L)"
        var mons = monSize.GroupBy(x => x.TenMon)
            .Select(g => $"{g.Key} ({string.Join(", ", g.Select(x => x.MaKichThuoc))})");
        var toppings = await (
            from ct in db.CongThucMons
            join t in db.Toppings on ct.MaTopping equals t.MaTopping
            where ct.MaNguyenLieu == id && !t.NgungBan
            orderby t.TenTopping
            select "topping " + t.TenTopping).ToListAsync();

        var dangDung = mons.Concat(toppings).ToList();
        if (dangDung.Count > 0)
            throw ApiException.Conflict(
                $"Nguyên liệu đang có trong công thức: {string.Join(", ", dangDung)}. " +
                (toppings.Count == 0 ? "Sửa công thức (thay hoặc bỏ nguyên liệu này)"
                    : monSize.Count == 0 ? "Ngừng bán topping đó"
                    : "Sửa công thức món và ngừng bán topping đó") + " trước khi ngừng sử dụng.");
    }

    /// <summary>
    /// Nhập kho (quy trình kho 3.2, không lô): cộng Trong kho + ghi LichSuKho 'NhapHang' (ThanhTien = giaNhap = tổng tiền nhập của phiếu).
    /// Hạn: kho đang hết → hạn của phiếu; còn hàng → giữ ngày sớm hơn. Giá 1 đơn vị: bình quân (GiaBinhQuan).
    /// Hàng tính theo cái: số lượng phải nguyên (400). Còn hàng quá hạn → 409 (xuất hủy trước, không thì hàng mới cũng bị tính quá hạn).
    /// Gọi trong transaction của người gọi khi cần (tạo nguyên liệu kèm tồn ban đầu) — tự mở transaction nếu chưa có.
    /// </summary>
    public async Task<NguyenLieuDto> NhapKho(int id, decimal soLuong, DateTime hanSuDung, decimal giaNhap, string? ghiChu, int? maNguoiDung)
    {
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        if (giaNhap != decimal.Truncate(giaNhap)) throw ApiException.BadRequest("Tổng tiền nhập là số tiền nguyên (đồng)");
        hanSuDung = GioViet.TuClient(hanSuDung).Date;
        var homNay = GioViet.Today;
        if (hanSuDung < homNay) throw ApiException.BadRequest("Hạn sử dụng không được trước hôm nay");
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync() : null;
        var nl = await KhoaNguyenLieu(id);
        if (DonViKhos.LeCai(nl.DonViTinh, soLuong)) throw ApiException.BadRequest($"Số lượng {nl.TenNguyenLieu} (cái) phải là số nguyên");
        if (!nl.DangSuDung)
            throw ApiException.Conflict($"{nl.TenNguyenLieu} đã ngừng sử dụng — chọn Sửa → Trạng thái \"Đang sử dụng\" trước khi nhập kho");
        if (nl.SoLuongTon > 0 && nl.HanSuDung < homNay)
            throw ApiException.Conflict(
                $"Còn {SoVn(nl.SoLuongTon)} {nl.DonViTinh} {nl.TenNguyenLieu} đã quá hạn — xuất hủy trước khi nhập hàng mới");
        if (nl.SoLuongTon + soLuong > DonViKhos.TonToiDa)
        {
            var conNhapDuoc = DonViKhos.TonToiDa - nl.SoLuongTon;
            throw ApiException.BadRequest(
                $"Trong kho tối đa {SoVn(DonViKhos.TonToiDa)} {nl.DonViTinh} — {nl.TenNguyenLieu} đang có {SoVn(nl.SoLuongTon)} {nl.DonViTinh}, "
                + (conNhapDuoc > 0 ? $"chỉ nhập thêm được tối đa {SoVn(conNhapDuoc)} {nl.DonViTinh}" : "không nhập thêm được"));
        }

        var donGia = GiaBinhQuan(nl.SoLuongTon, nl.DonGiaNhap, soLuong, giaNhap);
        if (donGia > GiaToiDa) throw ApiException.BadRequest("Tổng tiền nhập quá lớn so với số lượng nhập");
        nl.HanSuDung = nl.SoLuongTon > 0 && nl.HanSuDung is { } cu && cu < hanSuDung ? cu : hanSuDung;
        nl.DonGiaNhap = donGia;
        nl.SoLuongTon += soLuong;
        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.NhapHang,
            SoLuongThayDoi = soLuong, ThoiGian = GioViet.Now, GhiChu = ghiChu, ThanhTien = giaNhap,
        });
        await db.SaveChangesAsync();
        // Đọc lại trước khi commit: đọc lỗi thì chưa lưu gì, gửi lại không thành hai phiếu
        var kq = await Mot(id);
        if (tx is not null) await tx.CommitAsync();
        return kq;
    }

    /// <summary>
    /// Giá 1 đơn vị sau khi thêm <paramref name="soLuongThem"/> trị giá <paramref name="tienThem"/> vào kho đang còn
    /// <paramref name="ton"/> giá <paramref name="giaCu"/> (quy trình kho 3.2): kho hết → tiền ÷ số lượng; còn hàng → bình quân.
    /// Hàng đang còn chưa có giá → cả kho lấy giá của phần thêm (chủ quán chốt 28/12/2026).
    /// <paramref name="tienThem"/> null (hoàn kho của đơn bị trừ lúc chưa có giá) → giữ giá cũ.
    /// null chỉ khi chưa từng có giá nào.
    /// </summary>
    public static decimal? GiaBinhQuan(decimal ton, decimal? giaCu, decimal soLuongThem, decimal? tienThem) =>
        tienThem is not { } tien ? giaCu
        : ton > 0 && giaCu is { } gia ? Tron((ton * gia + tien) / (ton + soLuongThem))
        : Tron(tien / soLuongThem);

    /// <summary>Lớn nhất của NguyenLieu.DonGiaNhap DECIMAL(14,2).</summary>
    private const decimal GiaToiDa = 999_999_999_999.99m;

    /// <summary>Làm tròn 2 chữ số kiểu ROUND của SQL Server (xa số 0) — cùng cách sp_BatDauPhaVaTruKho tính tiền.</summary>
    private static decimal Tron(decimal so) => Math.Round(so, 2, MidpointRounding.AwayFromZero);

    /// <summary>Tiền của một lượng theo giá 1 đơn vị (null: chưa có giá).</summary>
    public static decimal? TienCua(decimal soLuong, decimal? donGia) => donGia is { } g ? Tron(soLuong * g) : null;

    /// <summary>
    /// Xuất hủy (hỏng, đổ vỡ, quá hạn, nhập dư…), bắt buộc lý do: trừ Trong kho, ghi một dòng 'XuatHuy' kèm tiền.
    /// Được cả khi nguyên liệu đã ngừng sử dụng (Đ1-2): hàng quá hạn của nó vẫn phải đem bỏ được.
    /// Hàng tính theo cái: số lượng phải nguyên (400), trừ khi hủy hết số đang có (tồn lẻ nhập từ trước 29/12/2026).
    /// </summary>
    public async Task<NguyenLieuDto> XuatHuy(int id, decimal soLuong, string ghiChu, int? maNguoiDung)
    {
        if (string.IsNullOrWhiteSpace(ghiChu)) throw ApiException.BadRequest("Ghi lý do xuất hủy");
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");
        await using var tx = await db.Database.BeginTransactionAsync();
        var nl = await KhoaNguyenLieu(id);
        if (nl.SoLuongTon < soLuong)
            throw ApiException.Unprocessable("KHONG_DU_TON",
                $"Trong kho chỉ còn {SoVn(nl.SoLuongTon)} {nl.DonViTinh} {nl.TenNguyenLieu}, không thể xuất hủy {SoVn(soLuong)} {nl.DonViTinh}");
        if (DonViKhos.LeCai(nl.DonViTinh, soLuong) && soLuong != nl.SoLuongTon)
            throw ApiException.BadRequest($"Số lượng {nl.TenNguyenLieu} (cái) phải là số nguyên");

        nl.SoLuongTon -= soLuong;
        db.LichSuKhos.Add(new LichSuKho
        {
            MaNguyenLieu = id, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.XuatHuy,
            SoLuongThayDoi = -soLuong, ThoiGian = GioViet.Now, GhiChu = ghiChu.Trim(), ThanhTien = TienCua(soLuong, nl.DonGiaNhap),
        });
        await db.SaveChangesAsync();
        var kq = await Mot(id);   // trước khi commit, như NhapKho
        await tx.CommitAsync();
        return kq;
    }

    /// <summary>
    /// Sửa phiếu nhập hàng / xuất hủy gõ nhầm (chủ quán 30/12/2026): thay số đúng vào phiếu, giữ nguyên ngày, rồi tính lại Trong kho,
    /// giá 1 đơn vị và tiền của mọi dòng phía sau (tiêu hao, xuất hủy, hoàn kho) như thể đã ghi đúng từ đầu — báo cáo từng ngày tự đúng.
    /// Số cũ → số mới và lý do ghi vào dòng 'SuaPhieu' (lượng 0, tiền 0). Không có gì đổi → không ghi.
    /// </summary>
    public async Task<LichSuKhoDto> SuaPhieu(int maLichSu, SuaPhieuKhoRequest req, int? maNguoiDung)
    {
        var soLuong = req.SoLuong!.Value;
        if (string.IsNullOrWhiteSpace(req.LyDo)) throw ApiException.BadRequest("Ghi lý do sửa phiếu");
        if (DonViKhos.QuaBaSoLe(soLuong)) throw ApiException.BadRequest("Số lượng chỉ được tối đa 3 chữ số sau dấu phẩy");

        await using var tx = await db.Database.BeginTransactionAsync();
        var maCu = await db.LichSuKhos.Where(l => l.MaLichSu == maLichSu).Select(l => (int?)l.MaNguyenLieu).FirstOrDefaultAsync()
            ?? throw ApiException.NotFound("Phiếu kho");
        var maMoi = req.MaNguyenLieu!.Value;

        // Khóa theo mã tăng dần (như HoanKho) rồi mới đọc lịch sử: từ đây không máy nào nhập / hủy / pha hai hàng này được
        var hang = new Dictionary<int, NguyenLieu>();
        foreach (var ma in new[] { maCu, maMoi }.Distinct().Order())
            hang[ma] = await KhoaNguyenLieu(ma, ma == maCu ? ApiException.Conflict("Nguyên liệu của phiếu đã bị xóa, không sửa được phiếu") : null);
        // MaLichSu tăng theo đúng thứ tự kho thay đổi (ghi khi đang giữ khóa); ThoiGian thì có thể lệch vài mili giây
        var dong = await db.LichSuKhos
            .Where(l => (l.MaNguyenLieu == maCu || l.MaNguyenLieu == maMoi) && l.MaLichSu >= maLichSu)
            .OrderBy(l => l.MaLichSu).ToListAsync();
        var phieu = dong.Find(l => l.MaLichSu == maLichSu && l.MaNguyenLieu == maCu)
            ?? throw ApiException.Conflict("Phiếu vừa được sửa ở máy khác, hãy tải lại");

        var laNhap = phieu.LoaiGiaoDich == LoaiGiaoDichs.NhapHang;
        if (!laNhap && phieu.LoaiGiaoDich != LoaiGiaoDichs.XuatHuy)
            throw ApiException.Conflict("Chỉ sửa được phiếu nhập hàng và phiếu xuất hủy");
        var (cu, moi) = (hang[maCu], hang[maMoi]);
        KiemTraPhieuSua(req, phieu, laNhap, moi, doiHang: maCu != maMoi);

        var (soLuongCu, tienCu) = (Math.Abs(phieu.SoLuongThayDoi), phieu.ThanhTien);
        if (maCu == maMoi && soLuong == soLuongCu && (!laNhap || req.GiaNhap == tienCu)) return await MotDong(maLichSu);

        foreach (var nl in hang.Values) await KiemTraGiaTruocPhieu(nl, maLichSu);
        var truocPhieu = hang.ToDictionary(h => h.Key, h => LuiVeTruocPhieu(h.Value, dong.Where(l => l.MaNguyenLieu == h.Key)));
        phieu.MaNguyenLieu = maMoi;
        phieu.SoLuongThayDoi = laNhap ? soLuong : -soLuong;
        phieu.ThanhTien = laNhap ? req.GiaNhap : 0;   // xuất hủy: TinhLaiTuPhieu tính theo giá vốn lúc hủy
        if (laNhap && maCu != maMoi && soLuong > 0)
        {
            var han = GioViet.TuClient(req.HanSuDung!.Value).Date;
            moi.HanSuDung = moi.SoLuongTon > 0 && moi.HanSuDung < han ? moi.HanSuDung : han;
        }
        foreach (var (ma, nl) in hang)
        {
            var thieu = TinhLaiTuPhieu(nl, truocPhieu[ma], dong.Where(l => l.MaNguyenLieu == ma));
            if (thieu > 0) throw ApiException.Unprocessable("KHONG_DU_TON", CauThieu(nl, laNhap, soLuong, thieu, conPhieu: ma == maMoi));
        }

        // Đổi nguyên liệu: ghi vết ở cả hai hàng, lọc lịch sử theo hàng nào cũng thấy vì sao số trong kho đổi
        var ghiChu = $"Phiếu {maLichSu}: {MoTaPhieu(cu, soLuongCu, laNhap ? tienCu : null, maCu != maMoi)} → "
            + $"{MoTaPhieu(moi, soLuong, laNhap ? req.GiaNhap : null, maCu != maMoi)}. {req.LyDo.Trim()}";
        var bayGio = GioViet.Now;
        db.LichSuKhos.AddRange(hang.Keys.Select(ma => new LichSuKho
        {
            MaNguyenLieu = ma, MaNguoiDung = maNguoiDung, LoaiGiaoDich = LoaiGiaoDichs.SuaPhieu, ThoiGian = bayGio, ThanhTien = 0, GhiChu = ghiChu,
        }));
        await db.SaveChangesAsync();
        var kq = await MotDong(maLichSu);   // trước khi commit, như NhapKho
        await tx.CommitAsync();
        return kq;
    }

    /// <summary>Số đúng của phiếu phải qua cùng luật như lúc nhập kho / xuất hủy; số lượng 0 = phiếu gõ thừa.</summary>
    private static void KiemTraPhieuSua(SuaPhieuKhoRequest req, LichSuKho phieu, bool laNhap, NguyenLieu moi, bool doiHang)
    {
        var soLuong = req.SoLuong!.Value;
        if (DonViKhos.LeCai(moi.DonViTinh, soLuong)) throw ApiException.BadRequest($"Số lượng {moi.TenNguyenLieu} (cái) phải là số nguyên");
        if (doiHang && !moi.DangSuDung) throw ApiException.Conflict($"{moi.TenNguyenLieu} đã ngừng sử dụng, không đổi phiếu sang được");
        if (!laNhap)
        {
            if (req.GiaNhap is not null || req.HanSuDung is not null) throw ApiException.BadRequest("Phiếu xuất hủy không có tổng tiền nhập và hạn sử dụng");
            return;
        }

        if (req.GiaNhap is not { } gia) throw ApiException.BadRequest("Nhập tổng tiền nhập");
        if (gia != decimal.Truncate(gia)) throw ApiException.BadRequest("Tổng tiền nhập là số tiền nguyên (đồng)");
        if (soLuong > 0 != gia > 0)
            throw ApiException.BadRequest(soLuong > 0 ? "Tổng tiền nhập phải lớn hơn 0" : "Số lượng bằng 0 thì tổng tiền nhập cũng bằng 0");
        if (!doiHang)
        {
            if (req.HanSuDung is not null) throw ApiException.BadRequest("Sửa ngày hết hạn ở nguyên liệu, không sửa ở phiếu");
            return;
        }
        if (soLuong == 0) throw ApiException.BadRequest("Số lượng bằng 0 thì giữ nguyên nguyên liệu của phiếu");
        if (req.HanSuDung is not { } han) throw ApiException.BadRequest($"Nhập hạn sử dụng của {moi.TenNguyenLieu}");
        if (GioViet.TuClient(han).Date < phieu.ThoiGian.Date) throw ApiException.BadRequest("Hạn sử dụng không được trước ngày của phiếu");
        if (moi.SoLuongTon > 0 && GioViet.TuClient(han).Date < GioViet.Today)
            throw ApiException.Conflict($"{moi.TenNguyenLieu} đang còn hàng, không đổi phiếu đã quá hạn sang được");
        if (moi.SoLuongTon > 0 && moi.HanSuDung < GioViet.Today)
            throw ApiException.Conflict($"Còn {SoVn(moi.SoLuongTon)} {moi.DonViTinh} {moi.TenNguyenLieu} đã quá hạn — xuất hủy trước khi đổi phiếu sang");
    }

    /// <summary>
    /// Dòng ngay trước phiếu thiếu tiền = lúc đó hàng còn lại chưa có giá, phiếu nhập kế tiếp đã lấy giá của nó cho cả kho
    /// (GiaBinhQuan) → trị giá kho không còn trừ ngược lại được.
    /// </summary>
    private async Task KiemTraGiaTruocPhieu(NguyenLieu nl, int maLichSu)
    {
        var truoc = await db.LichSuKhos.AsNoTracking()
            .Where(l => l.MaNguyenLieu == nl.MaNguyenLieu && l.MaLichSu < maLichSu && l.SoLuongThayDoi != 0)
            .OrderByDescending(l => l.MaLichSu).FirstOrDefaultAsync();
        if (truoc is { ThanhTien: null }) throw ThieuGia(nl);
    }

    private static ApiException ThieuGia(NguyenLieu nl) =>
        ApiException.Conflict($"{nl.TenNguyenLieu} có giao dịch thiếu giá nhập, không tính lại được giá vốn");

    /// <summary>
    /// Số trong kho và trị giá hàng ngay trước phiếu: lấy số hiện tại trừ ngược các dòng đã ghi từ phiếu tới nay. Không cần lịch sử
    /// từ đầu — hàng mẫu có tồn mà không có phiếu nhập vẫn tính được.
    /// </summary>
    private static (decimal Ton, decimal TriGia) LuiVeTruocPhieu(NguyenLieu nl, IEnumerable<LichSuKho> dong)
    {
        var ds = dong.Where(l => l.SoLuongThayDoi != 0).ToList();
        if ((nl.SoLuongTon > 0 && nl.DonGiaNhap is null) || ds.Exists(l => l.ThanhTien is null))
            throw ThieuGia(nl);
        var ton = nl.SoLuongTon - ds.Sum(l => l.SoLuongThayDoi);
        var triGia = nl.SoLuongTon * (nl.DonGiaNhap ?? 0) - ds.Sum(l => Math.Sign(l.SoLuongThayDoi) * l.ThanhTien!.Value);
        if (ton < 0) throw ApiException.Conflict($"Lịch sử kho của {nl.TenNguyenLieu} không khớp số trong kho, không sửa được phiếu");
        return (ton, Math.Max(0, triGia));   // âm vài đồng do làm tròn giá 1 đơn vị
    }

    /// <summary>
    /// Ghi lại Trong kho, giá 1 đơn vị và tiền từng dòng từ phiếu tới nay, cùng công thức với lúc nhập / pha / hủy / hoàn kho.
    /// Trả về số lượng thiếu ở lúc kho thấp nhất (0 = không lúc nào âm).
    /// </summary>
    private static decimal TinhLaiTuPhieu(NguyenLieu nl, (decimal Ton, decimal TriGia) truoc, IEnumerable<LichSuKho> dong)
    {
        var ton = truoc.Ton;
        decimal? gia = ton > 0 ? Tron(truoc.TriGia / ton) : null;
        decimal thapNhat = 0, caoNhat = 0;
        var tienTheoDon = new Dictionary<int, decimal>();   // tiền vừa tính lại của đơn, để hoàn kho đúng bằng số đã trừ
        foreach (var l in dong.Where(l => l.SoLuongThayDoi != 0))
        {
            if (l.SoLuongThayDoi < 0)
            {
                l.ThanhTien = TienCua(-l.SoLuongThayDoi, gia) ?? l.ThanhTien;
                if (l.MaDonHang is { } don) tienTheoDon[don] = tienTheoDon.GetValueOrDefault(don) + l.ThanhTien!.Value;
            }
            else
            {
                if (l.LoaiGiaoDich == LoaiGiaoDichs.HoanKhoHuyDon && l.MaDonHang is { } don && tienTheoDon.TryGetValue(don, out var tien))
                    l.ThanhTien = tien;
                gia = GiaBinhQuan(ton, gia, l.SoLuongThayDoi, l.ThanhTien);
                if (gia > GiaToiDa) throw ApiException.BadRequest("Tổng tiền nhập quá lớn so với số lượng nhập");
            }
            ton += l.SoLuongThayDoi;
            thapNhat = Math.Min(thapNhat, ton);
            caoNhat = Math.Max(caoNhat, ton);
        }
        if (caoNhat > DonViKhos.TonToiDa)
            throw ApiException.BadRequest($"Trong kho tối đa {SoVn(DonViKhos.TonToiDa)} {nl.DonViTinh}");
        if (thapNhat < 0) return -thapNhat;
        nl.SoLuongTon = ton;
        nl.DonGiaNhap = gia;
        return 0;
    }

    /// <summary>Câu báo khi số mới làm kho âm. <paramref name="conPhieu"/> = false: nguyên liệu cũ, phiếu đã chuyển sang hàng khác.</summary>
    private static string CauThieu(NguyenLieu nl, bool laNhap, decimal soLuong, decimal thieu, bool conPhieu)
    {
        if (!conPhieu) return $"{nl.TenNguyenLieu} của phiếu này đã được dùng, không đổi sang nguyên liệu khác được";
        if (laNhap) return $"{nl.TenNguyenLieu} của phiếu này đã được dùng, số lượng phải từ {SoVn(soLuong + thieu)} {nl.DonViTinh} trở lên";
        return soLuong > thieu
            ? $"Không đủ {nl.TenNguyenLieu} trong kho, phiếu này chỉ xuất hủy được tối đa {SoVn(soLuong - thieu)} {nl.DonViTinh}"
            : $"Không đủ {nl.TenNguyenLieu} trong kho để xuất hủy";
    }

    /// <summary>"20 kg, 4.000.000 đ"; đổi nguyên liệu thì kèm tên (cắt còn 28 ký tự để cả câu vừa cột GhiChu 255).</summary>
    private static string MoTaPhieu(NguyenLieu nl, decimal soLuong, decimal? tien, bool kemTen)
    {
        var ten = !kemTen ? "" : (nl.TenNguyenLieu.Length > 28 ? nl.TenNguyenLieu[..27] + "…" : nl.TenNguyenLieu) + " ";
        return $"{ten}{SoVn(soLuong)} {nl.DonViTinh}{(tien is { } t ? $", {SoVn(t)} đ" : "")}";
    }

    private async Task<LichSuKhoDto> MotDong(int maLichSu) =>
        (await db.LichSuKhos.AsNoTracking().Include(l => l.NguyenLieu).Include(l => l.NguoiDung).FirstAsync(l => l.MaLichSu == maLichSu)).ToDto();

    /// <summary>
    /// Đọc nguyên liệu và khóa dòng tới hết transaction (UPDLOCK, HOLDLOCK — cùng cách sp_BatDauPhaVaTruKho khóa): máy khác
    /// nhập / hủy / pha cùng nguyên liệu phải chờ, không đọc số cũ rồi ghi đè.
    /// </summary>
    public async Task<NguyenLieu> KhoaNguyenLieu(int id, ApiException? khongCo = null) =>
        await db.NguyenLieus
            .FromSqlInterpolated($"SELECT * FROM NguyenLieu WITH (UPDLOCK, HOLDLOCK) WHERE MaNguyenLieu = {id}")
            .FirstOrDefaultAsync() ?? throw khongCo ?? ApiException.NotFound("Nguyên liệu");

    /// <summary>
    /// Khóa dòng như <see cref="KhoaNguyenLieu"/> rồi đọc riêng số Trong kho. Dùng khi nguyên liệu đã được nạp trước lúc khóa: đọc lại
    /// cả dòng thì EF vẫn giữ số cũ.
    /// </summary>
    public static Task<decimal> KhoaVaDocTon(AppDbContext db, int id) => db.NguyenLieus
        .FromSql($"SELECT * FROM NguyenLieu WITH (UPDLOCK, HOLDLOCK) WHERE MaNguyenLieu = {id}")
        .Select(n => n.SoLuongTon).FirstOrDefaultAsync();
}
