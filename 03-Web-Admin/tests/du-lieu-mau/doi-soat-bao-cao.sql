-- ============================================================================
-- ĐỐI SOÁT BÁO CÁO (việc 6.4 — công cụ kiểm thử, không phải chức năng của web)
-- Tính lại bằng SQL các số của trang Tổng quan / file Excel cho MỘT ngày, theo luật chủ quán Q7, P16–P18:
--   - Tiền đã thu: đơn có giờ thu tiền trong ngày, kể cả đơn sau đó bị hủy hoàn tiền.
--   - Tiền hoàn: đơn hoàn tiền có giờ hoàn trong ngày (trừ vào ngày hoàn).
--   - Doanh thu thuần = tiền đã thu − tiền hoàn.
--   - Chờ thanh toán / đã hủy: đơn TẠO trong ngày.
-- Chạy trên CSDL kiểm thử (đổi ngày ở -v Ngay=...):
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB_KiemThu -v Ngay="2026-12-01" -i doi-soat-bao-cao.sql
-- So từng số với thẻ của trang Tổng quan (chọn đúng ngày đó) và các trang Tổng hợp / Món bán chạy / Topping của file Excel.
-- ============================================================================
SET NOCOUNT ON;

DECLARE @Tu DATETIME = CAST('$(Ngay)' AS DATE);
DECLARE @Den DATETIME = DATEADD(MILLISECOND, -3, DATEADD(DAY, 1, @Tu));   -- 23:59:59.997, như web gửi

-- 1. Thẻ "Doanh thu thuần", "Đơn đã thanh toán", "Giá trị đơn trung bình" + trang Tổng hợp
DECLARE @DaThu DECIMAL(18, 0) = (SELECT ISNULL(SUM(TongTien), 0) FROM DonHang WHERE ThoiGianThanhToan BETWEEN @Tu AND @Den);
DECLARE @SoDonDaThu INT = (SELECT COUNT(*) FROM DonHang WHERE ThoiGianThanhToan BETWEEN @Tu AND @Den);
DECLARE @Hoan DECIMAL(18, 0) = (SELECT ISNULL(SUM(TongTien), 0) FROM DonHang WHERE DaHoanTien = 1 AND GioHoanTien BETWEEN @Tu AND @Den);

SELECT @DaThu AS TongTienDaThu,
       @Hoan AS TienHoan,
       @DaThu - @Hoan AS DoanhThuThuan,
       @SoDonDaThu AS SoDonDaThanhToan,
       CASE WHEN @SoDonDaThu = 0 THEN 0 ELSE ROUND(@DaThu / @SoDonDaThu, 0) END AS GiaTriDonTrungBinh,
       (SELECT COUNT(*) FROM DonHang WHERE DaHoanTien = 1 AND GioHoanTien BETWEEN @Tu AND @Den) AS SoDonHoanTien,
       (SELECT COUNT(*) FROM DonHang WHERE ThoiGianTao BETWEEN @Tu AND @Den AND TrangThaiThanhToan = 'PENDING') AS ChoThanhToan_TaoTrongNgay,
       (SELECT COUNT(*) FROM DonHang WHERE ThoiGianTao BETWEEN @Tu AND @Den AND TrangThaiThanhToan = 'CANCELLED') AS DaHuy_TaoTrongNgay;

-- 2. Tiền đã thu theo hình thức (dòng "Đã thu — Tiền mặt · Chuyển khoản")
SELECT PhuongThucThanhToan, COUNT(*) AS SoDon, SUM(TongTien) AS TienDaThu
FROM DonHang WHERE ThoiGianThanhToan BETWEEN @Tu AND @Den
GROUP BY PhuongThucThanhToan ORDER BY PhuongThucThanhToan;

-- 3. Món bán chạy (Tổng doanh thu = tiền món + tiền topping kèm), trên đơn đã thu trong ngày
SELECT m.TenMon,
       SUM(c.SoLuong) AS SoLuong,
       SUM(c.DonGiaBan * c.SoLuong) AS DoanhThuMon,
       SUM(ISNULL(tp.Gia, 0) * c.SoLuong) AS DoanhThuTopping,
       SUM((c.DonGiaBan + ISNULL(tp.Gia, 0)) * c.SoLuong) AS TongDoanhThu
FROM ChiTietDonHang c
JOIN DonHang d ON d.MaDonHang = c.MaDonHang AND d.ThoiGianThanhToan BETWEEN @Tu AND @Den
JOIN ChiTietMon cm ON cm.MaChiTietMon = c.MaChiTietMon
JOIN TenMon m ON m.MaTenMon = cm.MaTenMon
LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS Gia FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) tp
    ON tp.MaChiTietDon = c.MaChiTietDon
GROUP BY m.MaTenMon, m.TenMon
ORDER BY SoLuong DESC, TongDoanhThu DESC;

-- 4. Topping bán chạy (số ly có gọi topping, tiền topping)
SELECT tg.TenTopping, SUM(c.SoLuong) AS SoLy, SUM(t.DonGiaTopping * c.SoLuong) AS DoanhThu
FROM ChiTietDonHang_Topping t
JOIN ChiTietDonHang c ON c.MaChiTietDon = t.MaChiTietDon
JOIN DonHang d ON d.MaDonHang = c.MaDonHang AND d.ThoiGianThanhToan BETWEEN @Tu AND @Den
JOIN Topping tg ON tg.MaTopping = t.MaTopping
GROUP BY tg.MaTopping, tg.TenTopping
ORDER BY SoLy DESC, DoanhThu DESC;

-- 5. Kiểm tra chéo: tổng "Tổng doanh thu" của mọi món = tổng tiền đã thu (mỗi đơn = Σ dòng món + topping)
SELECT CASE WHEN @DaThu = (
        SELECT ISNULL(SUM((c.DonGiaBan + ISNULL(tp.Gia, 0)) * c.SoLuong), 0)
        FROM ChiTietDonHang c
        JOIN DonHang d ON d.MaDonHang = c.MaDonHang AND d.ThoiGianThanhToan BETWEEN @Tu AND @Den
        LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS Gia FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) tp
            ON tp.MaChiTietDon = c.MaChiTietDon)
    THEN N'KHỚP: tổng món = tổng tiền đã thu' ELSE N'LỆCH: tổng món khác tổng tiền đã thu' END AS KiemTraCheo;

-- 6. Bảng tổng hợp BC_MonNgay / BC_ToppingNgay (API món / topping đọc cho ngày trọn) = bảng gốc, xét MỌI ngày.
--    LỆCH → chạy lại 01-Backend-api/database/TongHopBanChay_20261202.sql để dựng lại. Tính bảng gốc một lần vào bảng tạm.
--    Khóa DonHang (TABLOCK, HOLDLOCK) tới khi so xong: lần thu xen giữa phải chờ, không báo LỆCH giả (1 triệu đơn: ~10 s).
DROP TABLE IF EXISTS #GocMon, #GocTopping;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SELECT CAST(d.ThoiGianThanhToan AS DATE) AS Ngay, cm.MaTenMon, SUM(c.SoLuong) AS SoLuong,
       SUM(c.DonGiaBan * c.SoLuong) AS DoanhThu, SUM(ISNULL(tp.Gia, 0) * c.SoLuong) AS TienTopping
INTO #GocMon
FROM ChiTietDonHang c
JOIN DonHang d WITH (TABLOCK, HOLDLOCK) ON d.MaDonHang = c.MaDonHang AND d.ThoiGianThanhToan IS NOT NULL
JOIN ChiTietMon cm ON cm.MaChiTietMon = c.MaChiTietMon
LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS Gia FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) tp
    ON tp.MaChiTietDon = c.MaChiTietDon
GROUP BY CAST(d.ThoiGianThanhToan AS DATE), cm.MaTenMon;

SELECT CAST(d.ThoiGianThanhToan AS DATE) AS Ngay, t.MaTopping, SUM(c.SoLuong) AS SoLuong, SUM(t.DonGiaTopping * c.SoLuong) AS DoanhThu
INTO #GocTopping
FROM ChiTietDonHang_Topping t
JOIN ChiTietDonHang c ON c.MaChiTietDon = t.MaChiTietDon
JOIN DonHang d ON d.MaDonHang = c.MaDonHang AND d.ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(d.ThoiGianThanhToan AS DATE), t.MaTopping;

DECLARE @Lech INT =
      (SELECT COUNT(*) FROM (SELECT * FROM #GocMon EXCEPT SELECT Ngay, MaTenMon, SoLuong, DoanhThu, TienTopping FROM BC_MonNgay) a)
    + (SELECT COUNT(*) FROM (SELECT Ngay, MaTenMon, SoLuong, DoanhThu, TienTopping FROM BC_MonNgay EXCEPT SELECT * FROM #GocMon) b)
    + (SELECT COUNT(*) FROM (SELECT * FROM #GocTopping EXCEPT SELECT Ngay, MaTopping, SoLuong, DoanhThu FROM BC_ToppingNgay) c)
    + (SELECT COUNT(*) FROM (SELECT Ngay, MaTopping, SoLuong, DoanhThu FROM BC_ToppingNgay EXCEPT SELECT * FROM #GocTopping) e);
COMMIT TRANSACTION;
SELECT CASE WHEN @Lech = 0 THEN N'KHỚP: bảng tổng hợp món / topping = bảng gốc (mọi ngày)'
            ELSE CONCAT(N'LỆCH: bảng tổng hợp khác bảng gốc ở ', @Lech, N' dòng') END AS KiemTraTongHop;
DROP TABLE #GocMon, #GocTopping;
