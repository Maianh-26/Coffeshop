-- ============================================================================
-- ĐỐI SOÁT KHO (việc 3.4 — công cụ kiểm thử, không phải chức năng của web)
-- Tồn kho của mỗi nguyên liệu phải BẰNG tổng các dòng lịch sử kho của nó
-- (nhập +, xuất hủy -, tiêu hao theo đơn -, tồn ban đầu +). Lệch → có chỗ đổi tồn mà không ghi lịch sử.
-- Chạy trên CSDL kiểm thử:
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB_KiemThu -i doi-soat-kho.sql
-- Kết quả đúng: không có dòng nào trong bảng lệch, dòng cuối "KHỚP".
-- ============================================================================
SET NOCOUNT ON;

SELECT nl.MaNguyenLieu,
       nl.TenNguyenLieu,
       nl.SoLuongTon,
       ISNULL(SUM(l.SoLuongThayDoi), 0) AS TongLichSuKho,
       nl.SoLuongTon - ISNULL(SUM(l.SoLuongThayDoi), 0) AS ChenhLech
FROM NguyenLieu nl
LEFT JOIN LichSuKho l ON l.MaNguyenLieu = nl.MaNguyenLieu
GROUP BY nl.MaNguyenLieu, nl.TenNguyenLieu, nl.SoLuongTon
HAVING nl.SoLuongTon <> ISNULL(SUM(l.SoLuongThayDoi), 0)
ORDER BY nl.MaNguyenLieu;

IF @@ROWCOUNT = 0
    PRINT N'KHỚP: tồn kho của mọi nguyên liệu bằng tổng lịch sử kho.';
ELSE
    PRINT N'LỆCH: xem các dòng trên.';
