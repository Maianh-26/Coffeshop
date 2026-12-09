-- =====================================================================================================================
-- DỮ LIỆU TIỀN ĐIỀU KIỆN cho file test case docs/kiem-thu/test-case-web-admin-08-12-2026.xlsx
-- Chỉ chạy SAU dữ liệu gốc CoffeeShopDB_Final.sql, chỉ trên CSDL kiểm thử. Không sửa dữ liệu gốc, chỉ THÊM:
--   1. Danh mục trống "Sinh tố"                               → DM-04
--   2. Hai nguyên liệu không nằm trong công thức: "Bột Vani"   → KHO-14 (xóa), "Bột Quế" → KHO-15 (ngừng sử dụng)
--   3. Siro Hạt dẻ nướng tồn 0 (xuất hủy hết)                  → MON-09, MON-10 (Trà sữa Hạt dẻ nướng thiếu nguyên liệu)
--   4. Lô Bột Matcha Nhật Bản hết hạn sau 2 ngày               → KHO-07, KHO-10
--   5. Lô Đào ngâm đóng hộp đã hết hạn hôm qua, còn hàng       → KHO-08
--      Lô Vải ngâm đóng hộp đã hết hạn 2 ngày trước, còn hàng   → KHO-10 (vẫn còn sau khi KHO-08 xuất hủy lô Đào ngâm)
--   6. Đơn hôm nay đã thu, đã phục vụ: 2 Cà phê sữa đá         → MON-13 (món đã bán, không còn trong đơn chưa xong)
--   7. Đơn hôm nay chưa thu, chờ phục vụ: Trà sữa truyền thống
--      size M + Trân châu đen + Trân châu trắng (3Q)            → DON-05, MON-14
-- Mọi ngày tính theo giờ Việt Nam lúc chạy script (giống sp_ThanhToan / backend). Giá món trong đơn = giá sau khuyến mãi
-- đang chạy lúc tạo (giống backend Mapping.GiaSauGiam).
-- Kiểm tra sai → SET NOEXEC ON: mọi batch sau đều bị bỏ qua (kể cả chạy riêng file này trong SSMS / sqlcmd không có -b).
-- Không có câu USE: tao-db-kiem-thu.ps1 gắn file này sau dữ liệu gốc kèm USE đúng CSDL kiểm thử.
-- =====================================================================================================================
IF DB_NAME() NOT LIKE 'QuanCaPheDB[_]%'
BEGIN
    RAISERROR(N'Chỉ chạy trên CSDL kiểm thử QuanCaPheDB_<tên>, không chạy trên QuanCaPheDB thật. Không có gì được ghi.', 16, 1);
    SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF EXISTS (SELECT 1 FROM DanhMuc WHERE TenDanhMuc = N'Sinh tố')
BEGIN
    RAISERROR(N'CSDL này đã có dữ liệu tiền điều kiện. Tạo lại CSDL kiểm thử từ đầu rồi chạy lại. Không có gì được ghi.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @HomNay DATE = CAST(@Now AS DATE);
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaNL INT, @MaLo INT, @SoLuong DECIMAL(12, 2);

BEGIN TRANSACTION;

-- 1. Danh mục trống (không có món) → xóa được
INSERT INTO DanhMuc (TenDanhMuc, KieuMon, DaXoa) VALUES (N'Sinh tố', 'CONG_THUC_CO_DINH', 0);

-- 2. Hai nguyên liệu pha chế không có trong công thức nào, mỗi cái một lô 500 g còn hạn
DECLARE @MoiNL TABLE (Ten NVARCHAR(100) PRIMARY KEY);
INSERT INTO @MoiNL (Ten) VALUES (N'Bột Vani'), (N'Bột Quế');
DECLARE @Ten NVARCHAR(100) = (SELECT MIN(Ten) FROM @MoiNL);
WHILE @Ten IS NOT NULL
BEGIN
    INSERT INTO NguyenLieu (TenNguyenLieu, DonViTinh, SoLuongTon, MucCanhBaoToiThieu, DangSuDung, LoaiHang, DaXoa)
    VALUES (@Ten, N'gam', 500, 100, 1, 'PHA_CHE', 0);
    SET @MaNL = SCOPE_IDENTITY();
    INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
    VALUES (@MaNL, @Now, DATEADD(DAY, 60, @HomNay), 500, 500, NULL);
    SET @MaLo = SCOPE_IDENTITY();
    INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
    VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', 500, @Now, NULL, @MaLo);
    SET @Ten = (SELECT MIN(Ten) FROM @MoiNL WHERE Ten > @Ten);
END

-- 3. Siro Hạt dẻ nướng: xuất hủy hết từng lô → tồn 0, Trà sữa Hạt dẻ nướng thiếu nguyên liệu
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Siro Hạt dẻ nướng');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Siro Hạt dẻ nướng" trong dữ liệu gốc.', 1;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
SELECT MaNguyenLieu, NULL, @QuanLy, N'XuatHuy', -SoLuongCon, @Now, N'Đổ vỡ', MaLo
FROM LoNguyenLieu WHERE MaNguyenLieu = @MaNL AND SoLuongCon > 0;
UPDATE LoNguyenLieu SET SoLuongCon = 0 WHERE MaNguyenLieu = @MaNL;
UPDATE NguyenLieu SET SoLuongTon = 0 WHERE MaNguyenLieu = @MaNL;

-- 4. Bột Matcha Nhật Bản: thêm lô 500 g hết hạn sau 2 ngày (≤ 3 ngày → "Sắp hết hạn")
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Bột Matcha Nhật Bản');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Bột Matcha Nhật Bản" trong dữ liệu gốc.', 1;
SET @SoLuong = 500;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -5, @Now), DATEADD(DAY, 2, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -5, @Now), NULL, @MaLo);

-- 5. Đào ngâm đóng hộp: thêm lô 1.000 gram đã hết hạn hôm qua, còn nguyên → "Có hàng hết hạn", xuất hủy được
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Đào ngâm đóng hộp');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Đào ngâm đóng hộp" trong dữ liệu gốc.', 1;
SET @SoLuong = 1000;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -10, @Now), DATEADD(DAY, -1, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -10, @Now), NULL, @MaLo);

-- Vải ngâm đóng hộp: thêm lô 500 gram đã hết hạn 2 ngày trước, còn nguyên → lọc "Có hàng hết hạn" vẫn có dữ liệu sau KHO-08
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Vải ngâm đóng hộp');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Vải ngâm đóng hộp" trong dữ liệu gốc.', 1;
SET @SoLuong = 500;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -12, @Now), DATEADD(DAY, -2, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -12, @Now), NULL, @MaLo);

COMMIT TRANSACTION;
GO

-- 6. Đơn hôm nay: 2 Cà phê sữa đá → bắt đầu pha (trừ kho theo lô) → thu tiền mặt (cộng bảng tổng hợp) → đã phục vụ
DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaCtm INT, @Gia DECIMAL(18, 0), @MaDon INT;

SELECT @MaCtm = ct.MaChiTietMon, @Gia = ct.GiaBan
FROM ChiTietMon ct JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
WHERE m.TenMon = N'Cà phê sữa đá' AND ct.DangApDung = 1;
IF @MaCtm IS NULL THROW 50000, N'Không thấy giá đang áp dụng của "Cà phê sữa đá".', 1;
-- Giá sau khuyến mãi đang chạy (giống Mapping.GiaSauGiam: làm tròn tới đồng)
SELECT TOP 1 @Gia = ROUND(@Gia * (100 - km.PhanTramGiam) / 100, 0)
FROM KhuyenMai km JOIN KhuyenMai_Mon kmm ON kmm.MaKhuyenMai = km.MaKhuyenMai
JOIN ChiTietMon ct ON ct.MaTenMon = kmm.MaTenMon
WHERE ct.MaChiTietMon = @MaCtm AND @Now BETWEEN km.NgayBatDau AND km.NgayKetThuc;

BEGIN TRANSACTION;
INSERT INTO DonHang (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao, DaHoanTien, TrangThaiPhucVu)
VALUES (@QuanLy, @Gia * 2, 'CASH', 'PENDING', DATEADD(MINUTE, -30, @Now), 0, 'WAITING');
SET @MaDon = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
VALUES (@MaDon, @MaCtm, N'Cà phê sữa đá', @Gia, 2, NULL);
COMMIT TRANSACTION;

EXEC sp_BatDauPhaVaTruKho @MaDonHang = @MaDon;
EXEC sp_ThanhToan @MaDonHang = @MaDon, @MaNguoiThu = @QuanLy, @PhuongThucThanhToan = 'CASH';
UPDATE DonHang SET TrangThaiPhucVu = 'SERVED' WHERE MaDonHang = @MaDon;
GO

-- 7. Đơn hôm nay chưa thu, chờ phục vụ: Trà sữa truyền thống size M + Trân châu đen + Trân châu trắng (3Q)
DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaCtm INT, @Gia DECIMAL(18, 0), @MaDon INT, @MaCtd INT;
DECLARE @Tp1 INT, @GiaTp1 DECIMAL(18, 0), @Tp2 INT, @GiaTp2 DECIMAL(18, 0);

SELECT @MaCtm = ct.MaChiTietMon, @Gia = ct.GiaBan
FROM ChiTietMon ct JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
WHERE m.TenMon = N'Trà sữa truyền thống' AND ct.MaKichThuoc = 'M' AND ct.DangApDung = 1;
SELECT @Tp1 = MaTopping, @GiaTp1 = GiaThem FROM Topping WHERE TenTopping = N'Trân châu đen';
SELECT @Tp2 = MaTopping, @GiaTp2 = GiaThem FROM Topping WHERE TenTopping = N'Trân châu trắng (3Q)';
IF @MaCtm IS NULL OR @Tp1 IS NULL OR @Tp2 IS NULL
    THROW 50000, N'Không thấy "Trà sữa truyền thống" size M hoặc topping Trân châu đen / Trân châu trắng (3Q).', 1;
-- Giá sau khuyến mãi đang chạy (giống Mapping.GiaSauGiam: làm tròn tới đồng)
SELECT TOP 1 @Gia = ROUND(@Gia * (100 - km.PhanTramGiam) / 100, 0)
FROM KhuyenMai km JOIN KhuyenMai_Mon kmm ON kmm.MaKhuyenMai = km.MaKhuyenMai
JOIN ChiTietMon ct ON ct.MaTenMon = kmm.MaTenMon
WHERE ct.MaChiTietMon = @MaCtm AND @Now BETWEEN km.NgayBatDau AND km.NgayKetThuc;

BEGIN TRANSACTION;
INSERT INTO DonHang (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao, DaHoanTien, TrangThaiPhucVu)
VALUES (@QuanLy, @Gia + @GiaTp1 + @GiaTp2, 'CASH', 'PENDING', DATEADD(MINUTE, -10, @Now), 0, 'WAITING');
SET @MaDon = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
VALUES (@MaDon, @MaCtm, N'Trà sữa truyền thống - Size M', @Gia, 1, N'Ít đá');
SET @MaCtd = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang_Topping (MaChiTietDon, MaTopping, TenToppingLuu, DonGiaTopping)
VALUES (@MaCtd, @Tp1, N'Trân châu đen', @GiaTp1), (@MaCtd, @Tp2, N'Trân châu trắng (3Q)', @GiaTp2);
COMMIT TRANSACTION;
GO

PRINT N'Đã thêm dữ liệu tiền điều kiện cho file test case 08/12.';
GO
SET NOEXEC OFF;
GO
