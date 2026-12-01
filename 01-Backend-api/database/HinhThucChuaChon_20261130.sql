-- ============================================================================
-- HÌNH THỨC THANH TOÁN ĐƯỢC ĐỂ TRỐNG (30/11/2026, việc 5C.10)
-- Chạy cho CSDL đang có (DB tạo mới từ QuanCaPheDB.sql đã có sẵn). Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\HinhThucChuaChon_20261130.sql
--
-- Vì sao: cột DonHang.PhuongThucThanhToan NOT NULL DEFAULT 'CASH' và API tự điền "CASH" khi khách không chọn
-- → không phân biệt được "khách chọn tiền mặt" với "chưa chọn". Sửa: cho phép NULL, bỏ default; API lưu NULL khi không chọn.
-- Dữ liệu cũ giữ nguyên (không biết đơn cũ nào thật sự "chưa chọn"). Thu tiền luôn ghi hình thức thực thu.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Chặn chạy nhầm CSDL (quên -d → thường là master)
IF OBJECT_ID('dbo.DonHang') IS NULL
BEGIN
    RAISERROR(N'Không thấy bảng DonHang — chạy script với -d <tên CSDL quán>.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh phía sau
END
GO

-- 1. Bỏ default 'CASH' (tên do SQL Server tự sinh)
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql += N'ALTER TABLE DonHang DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID('dbo.DonHang') AND c.name = 'PhuongThucThanhToan';
EXEC sp_executesql @sql;
GO

-- 2. Cho phép NULL
ALTER TABLE DonHang ALTER COLUMN PhuongThucThanhToan VARCHAR(20) NULL;
PRINT N'  DonHang.PhuongThucThanhToan: cho phép NULL, không còn default CASH';
GO
SET NOEXEC OFF;
GO
