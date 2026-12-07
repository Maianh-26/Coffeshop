-- ============================================================================
-- KIỂU MÓN THEO DANH MỤC (chủ quán chốt 03/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\LoaiMonTheoDanhMuc_20261203.sql
-- Đồng bộ tương ứng: database/CoffeeShopDB_Final.sql (DB tạo mới đã có cột), Data/SeedData.cs.
--
-- Luật:
--   THEO_SIZE         — trà sữa: Size M bắt buộc + Size L tùy món, công thức theo size, ĐƯỢC chọn topping.
--   CONG_THUC_CO_DINH — cà phê, trà: một giá, một công thức cố định, không size, không topping.
--   BAN_SAN           — bánh nhập về: chỉ giá, không công thức (không trừ kho), không size, không topping.
-- Món một giá vẫn lưu đúng 1 dòng ChiTietMon size 'M' (đặt món bằng maChiTietMon như cũ); size khác bị tắt (DangApDung = 0),
-- không xóa vì đơn cũ tham chiếu. Đơn đã bán giữ nguyên (tên món lưu, topping cũ).
--
-- Phần 2 (dữ liệu) theo tên danh mục / món / topping của dữ liệu mẫu và chỉ chạy lần đầu (khi mọi danh mục còn THEO_SIZE):
--   tách món "Trà sữa" sang danh mục mới "Trà sữa" (THEO_SIZE); Cà phê, Trà → CONG_THUC_CO_DINH; Bánh ngọt → BAN_SAN;
--   tắt Size L của món một giá; xóa công thức món bánh; topping "Thêm shot espresso" → ngừng bán (cà phê không còn topping).
-- SAO LƯU CSDL TRƯỚC KHI CHẠY.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
USE QuanCaPheDB;
GO

-- ---------------------------------------------------------------- 1. Cột DanhMuc.KieuMon
IF COL_LENGTH('DanhMuc', 'KieuMon') IS NULL
    ALTER TABLE DanhMuc ADD KieuMon VARCHAR(20) NOT NULL CONSTRAINT DF_DanhMuc_KieuMon DEFAULT 'THEO_SIZE'
        CONSTRAINT CK_DanhMuc_KieuMon CHECK (KieuMon IN ('THEO_SIZE', 'CONG_THUC_CO_DINH', 'BAN_SAN'));
GO

-- ---------------------------------------------------------------- 2. Dữ liệu (chỉ lần đầu)
IF EXISTS (SELECT 1 FROM DanhMuc WHERE KieuMon <> 'THEO_SIZE')
BEGIN
    PRINT N'Đã có danh mục khác THEO_SIZE — bỏ qua phần dữ liệu.';
    SET NOEXEC ON;
END;
GO

BEGIN TRANSACTION;

-- Tách trà sữa ra danh mục riêng
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE TenDanhMuc = N'Trà sữa')
    INSERT INTO DanhMuc (TenDanhMuc, KieuMon) VALUES (N'Trà sữa', 'THEO_SIZE');
UPDATE TenMon SET MaDanhMuc = (SELECT MaDanhMuc FROM DanhMuc WHERE TenDanhMuc = N'Trà sữa')
WHERE TenMon = N'Trà sữa' AND MaDanhMuc = (SELECT MaDanhMuc FROM DanhMuc WHERE TenDanhMuc = N'Trà');

UPDATE DanhMuc SET KieuMon = 'CONG_THUC_CO_DINH' WHERE TenDanhMuc IN (N'Cà phê', N'Trà');
UPDATE DanhMuc SET KieuMon = 'BAN_SAN' WHERE TenDanhMuc = N'Bánh ngọt';

-- Món một giá: chỉ còn giá Size M
UPDATE ct SET ct.DangApDung = 0
FROM ChiTietMon ct
JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
WHERE d.KieuMon <> 'THEO_SIZE' AND ct.MaKichThuoc <> 'M' AND ct.DangApDung = 1;

-- Bánh bán sẵn: không công thức (không trừ kho)
DELETE cm
FROM CongThucMon cm
JOIN ChiTietMon ct ON ct.MaChiTietMon = cm.MaChiTietMon
JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
WHERE d.KieuMon = 'BAN_SAN';

-- Cà phê không còn topping → topping espresso ngừng bán (xóa mềm, đơn cũ giữ nguyên)
UPDATE Topping SET NgungBan = 1 WHERE TenTopping = N'Thêm shot espresso';

-- Món một giá thiếu giá Size M đang bán → sai luật, dừng để sửa tay
IF EXISTS (SELECT 1 FROM TenMon m JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
           WHERE NOT EXISTS (SELECT 1 FROM ChiTietMon ct WHERE ct.MaTenMon = m.MaTenMon AND ct.MaKichThuoc = 'M' AND ct.DangApDung = 1)
             AND m.NgungBan = 0)
    THROW 50000, N'Có món đang bán chưa có giá Size M — thêm giá rồi chạy lại.', 1;

COMMIT;
PRINT N'Đã đặt kiểu món cho danh mục và chuẩn hóa giá / công thức / topping.';
-- Phần dữ liệu khớp theo TÊN của dữ liệu mẫu: in kết quả để người chạy kiểm — danh mục còn THEO_SIZE ngoài "Trà sữa"
-- là tên khác dữ liệu mẫu, đặt kiểu ở trang Món → tab Danh mục → Sửa
SELECT TenDanhMuc, KieuMon FROM DanhMuc ORDER BY TenDanhMuc;
GO
SET NOEXEC OFF;
GO
