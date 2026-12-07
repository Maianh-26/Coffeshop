-- ============================================================================
-- ĐỔI SIZE "MD - Mặc định" SANG SIZE M (07/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO từ CoffeeShopDB_Final.sql bản 04/12/2026.
--   sqlcmd -S . -E -C -I -f 65001 -i database\DoiMDSangM_20261207.sql
--
-- Bản Final 04/12 lưu giá món một giá (cà phê, bánh) ở size 'MD', còn API lưu ở Size M (luật chủ quán 03/12/2026):
-- giữ nguyên, API ẩn giá các món đó và LoaiMonTheoDanhMuc_20261203.sql dừng với lỗi "chưa có giá Size M".
-- 1. Món chỉ có 'MD' (chưa có Size M) → dòng giá 'MD' đổi thành 'M' (giữ MaChiTietMon: đơn cũ, công thức không đổi).
-- 2. Món có cả 'MD' lẫn 'M' → tắt dòng 'MD' (không xóa vì đơn cũ tham chiếu).
--    Nếu dòng M của món đó đang tắt thì món không còn giá đang bán: LoaiMonTheoDanhMuc_20261203.sql sẽ dừng với lỗi
--    "chưa có giá Size M" — bật lại giá Size M của món đó ở trang Món rồi chạy tiếp.
-- 3. Size 'MD' không còn dòng giá nào dùng → xóa khỏi KichThuoc.
-- 4. Xóa thủ tục cũ sp_ThanhToanVaTruKho (bản Final 04/12 còn giữ; code không gọi): nó thu tiền + trừ thẳng SoLuongTon,
--    không theo lô, không cộng BC_MonNgay — gọi tay sẽ làm lệch tồn kho. Thu tiền dùng sp_ThanhToan, trừ kho lúc pha.
-- Tên món đã lưu trong đơn cũ ("… - Mặc định") giữ nguyên.
--
-- Thứ tự cho DB tạo từ Final 04/12: script này → LoaiMonTheoDanhMuc_20261203 → MotQuanLy_20261206 → LoHangHanDung_20261206
--   → GanKhoBanhTopping_20261207 → PhanLoaiKho_20261207. DB tạo từ CoffeeShopDB_Final.sql bản 07/12 trở đi đã có đủ.
-- Chạy lại nhiều lần không hỏng. SAO LƯU CSDL TRƯỚC KHI CHẠY.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
USE QuanCaPheDB;
GO

BEGIN TRAN;

UPDATE ct SET MaKichThuoc = 'M'
FROM ChiTietMon ct
WHERE ct.MaKichThuoc = 'MD'
  AND NOT EXISTS (SELECT 1 FROM ChiTietMon m WHERE m.MaTenMon = ct.MaTenMon AND m.MaKichThuoc = 'M');
PRINT N'Đổi MD → M: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' dòng giá.';

UPDATE ChiTietMon SET DangApDung = 0 WHERE MaKichThuoc = 'MD' AND DangApDung = 1;
PRINT N'Tắt MD của món đã có Size M: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' dòng giá.';

DELETE FROM KichThuoc
WHERE MaKichThuoc = 'MD' AND NOT EXISTS (SELECT 1 FROM ChiTietMon WHERE MaKichThuoc = 'MD');
PRINT N'Xóa size MD: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' dòng.';

COMMIT;
GO

DROP PROCEDURE IF EXISTS sp_ThanhToanVaTruKho;
GO
