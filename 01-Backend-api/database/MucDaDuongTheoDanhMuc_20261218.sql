-- ============================================================================
-- MỨC ĐÁ / ĐƯỜNG THEO DANH MỤC (18/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\MucDaDuongTheoDanhMuc_20261218.sql
-- Đồng bộ tương ứng: database/CoffeeShopDB_Final.sql (DB tạo mới đã có cột), Data/SeedData.cs.
--
-- Luật:
--   DanhMuc.MucDa / DanhMuc.MucDuong — các mức cách nhau dấu phẩy (vd N'50%,100%'), web admin sửa trong "Sửa danh mục".
--   Rỗng = tablet ẩn mục "Lượng đá" / "Lượng đường" của mọi món trong danh mục.
--   Topping: tablet chỉ hiện khi danh mục THEO_SIZE và web admin đang có topping còn bán (không cần cột mới).
-- Lần đầu thêm cột: danh mục không phải BAN_SAN nhận mức cũ của tablet (đá 50%,100% — đường 30%,50%,100%).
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

IF OBJECT_ID('tempdb..#ThemCotMoi') IS NOT NULL DROP TABLE #ThemCotMoi;
CREATE TABLE #ThemCotMoi (X INT);
IF COL_LENGTH('DanhMuc', 'MucDa') IS NULL
BEGIN
    INSERT #ThemCotMoi VALUES (1);
    ALTER TABLE DanhMuc ADD MucDa NVARCHAR(200) NOT NULL CONSTRAINT DF_DanhMuc_MucDa DEFAULT N'';
END;
IF COL_LENGTH('DanhMuc', 'MucDuong') IS NULL
    ALTER TABLE DanhMuc ADD MucDuong NVARCHAR(200) NOT NULL CONSTRAINT DF_DanhMuc_MucDuong DEFAULT N'';
GO

IF EXISTS (SELECT 1 FROM #ThemCotMoi)
    UPDATE DanhMuc SET MucDa = N'50%,100%', MucDuong = N'30%,50%,100%' WHERE KieuMon <> 'BAN_SAN';
ELSE
    PRINT N'Cột MucDa đã có — giữ nguyên dữ liệu web admin đã chỉnh.';
GO

SELECT MaDanhMuc, TenDanhMuc, KieuMon, MucDa, MucDuong FROM DanhMuc;
GO
