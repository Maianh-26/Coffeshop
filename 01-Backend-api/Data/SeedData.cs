using CoffeeShop.Api.Common;

namespace CoffeeShop.Api.Data;

/// <summary>
/// Dữ liệu mẫu — CHỈ chạy khi bảng NguoiDung đang trống (CoffeeShopDB_Final.sql đã có sẵn dữ liệu nên DB tạo từ nó không chạy phần này).
/// Tắt bằng "SeedSampleData": false trong appsettings.json.
/// </summary>
public static class SeedData
{
    public static void Run(AppDbContext db)
    {
        if (db.NguoiDungs.Any()) return;

        db.NguoiDungs.AddRange(
            new NguoiDung { TenDangNhap = "quanly", MatKhau = Passwords.Hash("QuanLy@123"), HoTen = "Chủ quán", Email = "quanly@coffee.vn", VaiTro = VaiTros.QuanLy },
            new NguoiDung { TenDangNhap = "nhanvien", MatKhau = Passwords.Hash("NhanVien@123"), HoTen = "Thu ngân A", Email = "nhanvien@coffee.vn", VaiTro = VaiTros.NhanVien });

        if (!db.KichThuocs.Any())
            db.KichThuocs.AddRange(
                new KichThuoc { MaKichThuoc = "M", TenKichThuoc = "Size M" },
                new KichThuoc { MaKichThuoc = "L", TenKichThuoc = "Size L" });

        // Kiểu món theo danh mục (chủ quán 03/12/2026): chỉ trà sữa có size + topping; cà phê, trà 1 công thức; bánh chỉ giá
        // Mức đá / đường do web admin chỉnh theo danh mục (18/12/2026); bánh không có
        const string mucDa = "50%,100%", mucDuong = "30%,50%,100%";
        var caPhe = new DanhMuc { TenDanhMuc = "Cà phê", KieuMon = KieuMons.CongThucCoDinh, MucDa = mucDa, MucDuong = mucDuong };
        var tra = new DanhMuc { TenDanhMuc = "Trà", KieuMon = KieuMons.CongThucCoDinh, MucDa = mucDa, MucDuong = mucDuong };
        var traSuaDm = new DanhMuc { TenDanhMuc = "Trà sữa", KieuMon = KieuMons.TheoSize, MucDa = mucDa, MucDuong = mucDuong };
        var banh = new DanhMuc { TenDanhMuc = "Bánh ngọt", KieuMon = KieuMons.BanSan };
        db.DanhMucs.AddRange(caPhe, tra, traSuaDm, banh);

        // Kho theo kg / lít / cái (quy trình kho 3.10); công thức bên dưới ghi gam / ml (số nguyên)
        NguyenLieu NL(string ten, string dvt, decimal ton, decimal canhBao) =>
            new() { TenNguyenLieu = ten, DonViTinh = dvt, SoLuongTon = ton, MucCanhBaoToiThieu = canhBao };
        var hat = NL("Cà phê hạt", "kg", 5, 0.5m);
        var suaDac = NL("Sữa đặc", "lít", 3, 0.3m);
        var suaTuoi = NL("Sữa tươi", "lít", 8, 1);
        var da = NL("Đá viên", "kg", 50, 5);
        var traDen = NL("Trà đen", "kg", 2, 0.2m);
        var dao = NL("Đào ngâm", "kg", 3, 0.3m);
        var tranChau = NL("Trân châu", "kg", 2, 0.3m);
        var kem = NL("Kem cheese", "lít", 1.5m, 0.2m);
        var banhTiramisu = NL("Bánh Tiramisu", "cái", 20, 5);   // bánh nhập sẵn: 1 món = 1 cái trong kho
        banhTiramisu.LoaiHang = LoaiHangKhos.BanSan;
        NguyenLieu[] nguyenLieus = [hat, suaDac, suaTuoi, da, traDen, dao, tranChau, kem, banhTiramisu];
        db.NguyenLieus.AddRange(nguyenLieus);
        // Tồn ban đầu (hạn 30 ngày, chưa có giá) kèm một dòng lịch sử "Tồn kho ban đầu" như khi thêm nguyên liệu qua API,
        // để tồn kho luôn bằng tổng lịch sử kho (đối soát kho)
        foreach (var nl in nguyenLieus) nl.HanSuDung = GioViet.Today.AddDays(30);
        db.LichSuKhos.AddRange(nguyenLieus.Select(nl => new LichSuKho
        {
            NguyenLieu = nl, LoaiGiaoDich = LoaiGiaoDichs.NhapHang, SoLuongThayDoi = nl.SoLuongTon,
            ThoiGian = GioViet.Now, GhiChu = "Tồn kho ban đầu",
        }));

        // Giảm 20% cho trà một tuần ngay sau khuyến mãi khai trương (mỗi ngày tối đa 1 khuyến mãi)
        var tra20 = new KhuyenMai
        {
            Code = "TRA20", PhanTramGiam = 20, NgayBatDau = GioViet.Today.AddMonths(1).AddDays(1), NgayKetThuc = GioViet.Today.AddMonths(1).AddDays(8).AddSeconds(-1),
        };
        // Giảm 10% cả ngày cho bạc xỉu
        var khaiTruong = new KhuyenMai
        {
            Code = "KHAITRUONG10", PhanTramGiam = 10, NgayBatDau = GioViet.Today.AddDays(-1), NgayKetThuc = GioViet.Today.AddMonths(1).AddDays(1).AddSeconds(-1),
        };
        db.KhuyenMais.AddRange(tra20, khaiTruong);

        // Món + giá từng size + định mức từng size (size lớn dùng nhiều nguyên liệu hơn); món một giá chỉ có dòng size M
        ChiTietMon Size(string ma, decimal gia, double heSo, params (NguyenLieu nl, decimal luong)[] ct) => new()
        {
            MaKichThuoc = ma, GiaBan = gia,
            CongThucs = ct.Select(c => new CongThucMon { NguyenLieu = c.nl, LuongSuDung = Math.Round(c.luong * (decimal)heSo, 0) }).ToList(),
        };
        Mon Mon(DanhMuc dm, string ten, KhuyenMai? km, params ChiTietMon[] sizes) =>
            new() { DanhMuc = dm, TenMon = ten, KhuyenMais = km is null ? new() : new() { km }, ChiTietMons = sizes.ToList() };

        (NguyenLieu, decimal)[] cfsd = { (hat, 20), (suaDac, 30), (da, 150) };
        (NguyenLieu, decimal)[] bacXiu = { (hat, 10), (suaTuoi, 80), (suaDac, 20), (da, 150) };
        (NguyenLieu, decimal)[] traDao = { (traDen, 8), (dao, 60), (da, 150) };
        (NguyenLieu, decimal)[] traSua = { (traDen, 8), (suaTuoi, 100), (da, 120) };

        db.Mons.AddRange(
            Mon(caPhe, "Cà phê sữa đá", null, Size("M", 29000, 1, cfsd)),
            Mon(caPhe, "Cà phê đen", null, Size("M", 25000, 1, (hat, 20))),
            Mon(caPhe, "Bạc xỉu", khaiTruong, Size("M", 32000, 1, bacXiu)),
            Mon(tra, "Trà đào cam sả", tra20, Size("M", 45000, 1, traDao)),
            Mon(traSuaDm, "Trà sữa", tra20, Size("M", 39000, 1, traSua), Size("L", 45000, 1.3, traSua)),
            Mon(banh, "Tiramisu", null, Size("M", 45000, 1, (banhTiramisu, 1))));   // bánh nhập sẵn: gắn 1 nguyên liệu kho, định lượng 1

        db.Toppings.AddRange(
            new Topping { TenTopping = "Trân châu đen", GiaThem = 5000, CongThucs = { new CongThucMon { NguyenLieu = tranChau, LuongSuDung = 30 } } },
            new Topping { TenTopping = "Kem cheese", GiaThem = 10000, CongThucs = { new CongThucMon { NguyenLieu = kem, LuongSuDung = 30 } } });

        db.SaveChanges();
    }
}
