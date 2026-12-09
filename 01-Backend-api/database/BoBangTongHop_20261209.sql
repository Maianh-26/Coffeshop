-- ============================================================================
-- BỎ BẢNG TỔNG HỢP BC_MonNgay / BC_ToppingNgay (09/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\BoBangTongHop_20261209.sql
-- Chủ dự án chốt 09/12/2026: CSDL theo dạng chuẩn hóa, không giữ dữ liệu tổng hợp lặp lại.
-- Đồng bộ: BaoCaoController (món bán chạy gom thẳng từ ChiTietDonHang / ChiTietMon / ChiTietDonHang_Topping,
-- bỏ API topping bán chạy), Data/Entities.cs, AppDbContext, openapi.yaml.
--
-- 1. sp_ThanhToan chỉ còn chuyển đơn sang PAID (bỏ phần cộng dồn vào 2 bảng tổng hợp).
-- 2. Xóa 2 bảng BC_MonNgay, BC_ToppingNgay (chỉ chứa số liệu tính lại được từ chi tiết đơn).
-- Không đổi đơn hàng hay chi tiết đơn. Chạy lại nhiều lần không hỏng. SAO LƯU CSDL TRƯỚC KHI CHẠY.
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

CREATE OR ALTER PROCEDURE dbo.sp_ThanhToan
    @MaDonHang INT,
    @MaNguoiThu INT = NULL,                -- Người bấm thu tiền (API truyền người đang đăng nhập)
    @PhuongThucThanhToan VARCHAR(20)       -- Hình thức thực thu: 'CASH' | 'QR_TRANSFER' (ghi cùng lúc chuyển PAID)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- lỗi / client hủy giữa chừng → tự rollback, không giữ khóa dòng
    -- Giờ Việt Nam (UTC+7), không phụ thuộc múi giờ của máy chủ SQL
    DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());

    -- Chuyển PAID CÓ ĐIỀU KIỆN (chỉ đơn còn PENDING) trong một câu: hai lần thu cùng lúc → lần sau chờ khóa dòng
    -- của lần trước rồi thấy đơn đã PAID → 0 dòng → báo lỗi, không ghi đè hình thức thanh toán.
    UPDATE DonHang
    SET TrangThaiThanhToan = 'PAID',
        PhuongThucThanhToan = @PhuongThucThanhToan,
        ThoiGianThanhToan = @Now,
        MaNguoiThu = @MaNguoiThu
    WHERE MaDonHang = @MaDonHang AND TrangThaiThanhToan = 'PENDING';

    IF @@ROWCOUNT = 0
        THROW 50000, N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 1;  -- câu cho người dùng (API trả 409)
END;
GO

DROP TABLE IF EXISTS dbo.BC_MonNgay;
DROP TABLE IF EXISTS dbo.BC_ToppingNgay;
GO
