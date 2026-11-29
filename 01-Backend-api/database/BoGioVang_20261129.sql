-- ============================================================================
-- BỎ GIỜ VÀNG KHUYẾN MÃI (29/11/2026, việc 4.1)
-- Chạy cho CSDL đang có, SAU KhuyenMaiMon_20261129.sql. Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\BoGioVang_20261129.sql
--
-- Vì sao: chủ quán bỏ giờ vàng — khuyến mãi chỉ theo ngày, áp cả ngày. Khuyến mãi đang có khung giờ (GioBatDau /
-- GioKetThuc) bị XÓA theo yêu cầu của chủ quán (để không tự thành giảm giá cả ngày): dòng nối món tự xóa theo
-- (ON DELETE CASCADE), món về giá gốc; đơn cũ không đổi vì giá đã lưu cố định trong ChiTietDonHang.
-- Cột GioBatDau / GioKetThuc vẫn giữ (luôn NULL) để code backend cũ không lỗi.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

-- Chặn chạy nhầm CSDL / chạy trước script bảng nối (cột TenMon.MaKhuyenMai còn thì khóa ngoại chặn xóa khuyến mãi)
IF OBJECT_ID('dbo.KhuyenMai') IS NULL OR OBJECT_ID('dbo.KhuyenMai_Mon') IS NULL OR COL_LENGTH('dbo.TenMon', 'MaKhuyenMai') IS NOT NULL
BEGIN
    RAISERROR(N'Chạy với -d <tên CSDL quán>, và chạy KhuyenMaiMon_20261129.sql trước script này.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh phía sau
END
GO

DECLARE @xoa TABLE (MaKhuyenMai INT, Code VARCHAR(20), GioBatDau TIME, GioKetThuc TIME);

DELETE FROM KhuyenMai
OUTPUT deleted.MaKhuyenMai, deleted.Code, deleted.GioBatDau, deleted.GioKetThuc INTO @xoa
WHERE GioBatDau IS NOT NULL OR GioKetThuc IS NOT NULL;

IF EXISTS (SELECT 1 FROM @xoa)
BEGIN
    PRINT N'Đã xóa các khuyến mãi theo giờ vàng:';
    SELECT MaKhuyenMai, Code, GioBatDau, GioKetThuc FROM @xoa;
END
ELSE
    PRINT N'Không còn khuyến mãi theo giờ vàng — không cần xóa.';
GO

SET NOEXEC OFF;
GO
