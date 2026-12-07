-- ============================================================================
-- CHỈ MỘT TÀI KHOẢN QUẢN LÝ (chủ quán chốt 06/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\MotQuanLy_20261206.sql
-- Đồng bộ tương ứng: database/CoffeeShopDB_Final.sql (DB tạo mới đã có index), Controllers/NguoiDungController.cs.
--
-- 1. Giữ MỘT Quản lý chưa xóa: ưu tiên tài khoản đang hoạt động, rồi mã nhỏ nhất (tạo sớm nhất).
--    Các Quản lý chưa xóa khác → hạ xuống Nhân viên (không xóa, không khóa; token đang dùng bị 401 vì đổi vai trò).
-- 2. Index lọc duy nhất UX_NguoiDung_MotQuanLy: không thể có Quản lý thứ hai chưa xóa.
-- Chạy lại nhiều lần không hỏng. SAO LƯU CSDL TRƯỚC KHI CHẠY.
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

BEGIN TRANSACTION;

;WITH QuanLy AS (
    SELECT MaNguoiDung, VaiTro,
           ROW_NUMBER() OVER (ORDER BY TrangThai DESC, MaNguoiDung) AS ThuTu
    FROM NguoiDung
    WHERE VaiTro = N'QuanLy' AND DaXoa = 0
)
UPDATE QuanLy SET VaiTro = N'NhanVien' WHERE ThuTu > 1;
PRINT N'Đã hạ ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' tài khoản Quản lý thừa xuống Nhân viên.';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_NguoiDung_MotQuanLy' AND object_id = OBJECT_ID('NguoiDung'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_NguoiDung_MotQuanLy ON NguoiDung (VaiTro) WHERE VaiTro = N'QuanLy' AND DaXoa = 0;

COMMIT;
GO

IF EXISTS (SELECT 1 FROM NguoiDung WHERE VaiTro = N'QuanLy' AND DaXoa = 0 AND TrangThai = 0)
    PRINT N'CẢNH BÁO: tài khoản Quản lý còn lại đang BỊ KHÓA — mở khóa trực tiếp trong CSDL (UPDATE NguoiDung SET TrangThai = 1 …).';
GO

SELECT MaNguoiDung, TenDangNhap, VaiTro, TrangThai FROM NguoiDung WHERE DaXoa = 0 ORDER BY MaNguoiDung;
GO
