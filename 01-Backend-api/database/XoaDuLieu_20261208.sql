-- ============================================================================
-- NÚT XÓA XÓA THẬT (08/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\XoaDuLieu_20261208.sql
-- Quy trình: 03-Web-Admin/docs/quy-trinh-nghiep-vu-chuan.md mục 1.1 (chủ quán duyệt 08/12/2026).
-- Đồng bộ: Data/Entities.cs, AppDbContext, MonController, ToppingController, DanhMucController, KhoController,
-- MenuService, TonDungDuoc, openapi.yaml.
--
-- Trước đây nút Xóa món / topping / nguyên liệu chỉ đổi sang Ngừng bán / Ngừng sử dụng (vẫn nằm trong bảng).
-- Từ nay Xóa = bản ghi biến khỏi mọi danh sách:
--   - chưa từng dùng → backend xóa hẳn dòng;
--   - đã có trong đơn cũ / lịch sử kho → DaXoa = 1 (giữ dòng để đơn cũ, báo cáo, lịch sử kho không lệch).
-- Thêm cột DaXoa BIT NOT NULL DEFAULT 0 cho TenMon, Topping, NguyenLieu, DanhMuc. Không đổi dữ liệu đang có.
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

IF COL_LENGTH('TenMon', 'DaXoa') IS NULL
    ALTER TABLE TenMon ADD DaXoa BIT NOT NULL CONSTRAINT DF_TenMon_DaXoa DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('Topping', 'DaXoa') IS NULL
    ALTER TABLE Topping ADD DaXoa BIT NOT NULL CONSTRAINT DF_Topping_DaXoa DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('NguyenLieu', 'DaXoa') IS NULL
    ALTER TABLE NguyenLieu ADD DaXoa BIT NOT NULL CONSTRAINT DF_NguyenLieu_DaXoa DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('DanhMuc', 'DaXoa') IS NULL
    ALTER TABLE DanhMuc ADD DaXoa BIT NOT NULL CONSTRAINT DF_DanhMuc_DaXoa DEFAULT (0) WITH VALUES;
GO
PRINT N'Đã có cột DaXoa ở TenMon, Topping, NguyenLieu, DanhMuc.';
GO
