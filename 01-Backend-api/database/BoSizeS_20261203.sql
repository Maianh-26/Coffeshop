-- ============================================================================
-- BỎ HẲN SIZE S (chủ quán chốt 03/12/2026: quán chỉ bán Size M — cố định — và Size L — tùy món) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\BoSizeS_20261203.sql
-- Đồng bộ tương ứng: database/CoffeeShopDB_Final.sql + Data/SeedData.cs không còn size S.
--
-- Đơn có món size S là dữ liệu chạy thử (chủ quán xác nhận 03/12/2026) → XÓA HẲN các đơn đó cùng chi tiết / topping.
-- Kho đã trừ cho các đơn này (LichSuKho có MaDonHang) được trả lại vào NguyenLieu.SoLuongTon rồi xóa dòng lịch sử,
-- như thể đơn chưa từng có. Sau đó xóa công thức, giá size S của món và chính size S.
-- Nếu có đơn ĐÃ THU TIỀN bị xóa (kể cả đã hủy / hoàn tiền sau đó): chạy lại TongHopBanChay_20261202.sql để dựng lại BC_MonNgay / BC_ToppingNgay
-- (vw_BC_DoanhThuGio tự cập nhật). Chạy lại script này khi không còn size S thì không làm gì.
-- SAO LƯU CSDL TRƯỚC KHI CHẠY — xóa là vĩnh viễn.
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

-- Món đang có size S mà chưa có Size M đang bán → xóa S sẽ để món sai luật "mọi món có Size M": dừng, thêm giá M cho món đó trước
IF EXISTS (SELECT 1 FROM ChiTietMon s
           WHERE s.MaKichThuoc = 'S'
             AND NOT EXISTS (SELECT 1 FROM ChiTietMon m WHERE m.MaTenMon = s.MaTenMon AND m.MaKichThuoc = 'M' AND m.DangApDung = 1))
BEGIN
    SELECT s.MaTenMon AS MonChuaCoSizeM FROM ChiTietMon s
    WHERE s.MaKichThuoc = 'S'
      AND NOT EXISTS (SELECT 1 FROM ChiTietMon m WHERE m.MaTenMon = s.MaTenMon AND m.MaKichThuoc = 'M' AND m.DangApDung = 1);
    THROW 50000, N'Có món chỉ có size S, chưa có Size M đang bán — thêm giá Size M cho các món trên rồi chạy lại.', 1;
END;

BEGIN TRANSACTION;

DECLARE @Don TABLE (MaDonHang INT PRIMARY KEY, DaThu BIT);
INSERT INTO @Don (MaDonHang, DaThu)
SELECT DISTINCT d.MaDonHang, CASE WHEN d.ThoiGianThanhToan IS NOT NULL THEN 1 ELSE 0 END  -- cả đơn đã thu rồi hủy / hoàn tiền
FROM DonHang d
JOIN ChiTietDonHang c ON c.MaDonHang = d.MaDonHang
JOIN ChiTietMon ct ON ct.MaChiTietMon = c.MaChiTietMon
WHERE ct.MaKichThuoc = 'S';

-- Trả kho: cộng ngược tổng thay đổi của mỗi nguyên liệu theo các đơn bị xóa
UPDATE n SET n.SoLuongTon = n.SoLuongTon - x.TongThayDoi
FROM NguyenLieu n
JOIN (SELECT l.MaNguyenLieu, SUM(l.SoLuongThayDoi) AS TongThayDoi
      FROM LichSuKho l JOIN @Don d ON d.MaDonHang = l.MaDonHang
      GROUP BY l.MaNguyenLieu) x ON x.MaNguyenLieu = n.MaNguyenLieu;

DELETE l FROM LichSuKho l JOIN @Don d ON d.MaDonHang = l.MaDonHang;
DELETE t FROM ChiTietDonHang_Topping t
    JOIN ChiTietDonHang c ON c.MaChiTietDon = t.MaChiTietDon
    JOIN @Don d ON d.MaDonHang = c.MaDonHang;
DELETE c FROM ChiTietDonHang c JOIN @Don d ON d.MaDonHang = c.MaDonHang;
DELETE dh FROM DonHang dh JOIN @Don d ON d.MaDonHang = dh.MaDonHang;

DELETE cm FROM CongThucMon cm JOIN ChiTietMon ct ON ct.MaChiTietMon = cm.MaChiTietMon WHERE ct.MaKichThuoc = 'S';
DELETE FROM ChiTietMon WHERE MaKichThuoc = 'S';
DELETE FROM KichThuoc WHERE MaKichThuoc = 'S';

DECLARE @SoDon INT = (SELECT COUNT(*) FROM @Don), @SoDonDaThu INT = (SELECT COUNT(*) FROM @Don WHERE DaThu = 1);
PRINT CONCAT(N'Đã xóa ', @SoDon, N' đơn có size S (', @SoDonDaThu, N' đơn đã thu tiền) và size S.');
IF @SoDonDaThu > 0
    PRINT N'Có đơn đã thu tiền bị xóa → chạy lại TongHopBanChay_20261202.sql.';

COMMIT;
GO
