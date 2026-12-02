-- ============================================================================
-- Sinh ~1 triệu đơn (365 ngày tới thời điểm chạy) + lịch sử kho vào QuanCaPheDB_Bench. KHÔNG dùng cho DB thật.
-- Theo luật hiện tại (Module 5, chủ quán Q3–Q7):
--   - Kho trừ lúc BẮT ĐẦU PHA (dòng TieuHaoTheoDon có MaDonHang, ghi chú như sp_BatDauPhaVaTruKho), không trừ lúc thu tiền.
--   - Hủy lúc Chờ phục vụ → chưa trừ kho; hủy lúc Đang chuẩn bị → đã trừ, không trả lại. Đơn đã phục vụ không hủy.
--   - Hủy đơn đã thu → DaHoanTien + GioHoanTien (một phần hoàn sang ngày hôm sau để thử luật Q7).
--   - Đơn chưa thu: hình thức NULL.
-- Phân bố (r = 0–99 cố định theo đơn): 90% thu + phục vụ; 2% thu rồi hủy hoàn tiền; 5% hủy chưa thu;
--   3% còn lại: trong 2 ngày gần nhất là đơn chờ thu, cũ hơn thì như 90% đầu. Đơn tạo trong 20 phút cuối: chờ thu, chờ phục vụ
--   (mọi mốc thu / pha / hoàn đều không vượt thời điểm sinh).
-- Chạy MỘT lần trên DB thử vừa dựng, TẮT API trỏ vào DB thử trong lúc sinh (mã đơn phải liền nhau), từ thư mục này:
--   sqlcmd -S . -E -C -I -f 65001 -i sinh-1-trieu-don.sql   (khoảng 10 phút)
-- ============================================================================
SET NOCOUNT ON; SET XACT_ABORT ON; SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON;
USE QuanCaPheDB_Bench;
IF DB_NAME() <> 'QuanCaPheDB_Bench' THROW 50000, 'Sai DB', 1;
ALTER DATABASE CURRENT SET RECOVERY SIMPLE;

DECLARE @t0 datetime2 = SYSDATETIME();
DECLARE @now datetime = DATEADD(HOUR, 7, SYSUTCDATETIME());                       -- giờ Việt Nam, như backend
DECLARE @start datetime = DATEADD(HOUR, 7, CAST(DATEADD(DAY, -364, CAST(@now AS date)) AS datetime));  -- 07:00, 365 ngày
DECLARE @user int = (SELECT MIN(MaNguoiDung) FROM NguoiDung);

-- ---------------------------------------------------------------- 1. Đơn hàng
-- 2.740 đơn/ngày, 07:00 → ~21:30, cách nhau ~19 giây; bỏ phần sau thời điểm chạy của hôm nay
DROP TABLE IF EXISTS #o;
WITH n AS (SELECT TOP (365 * 2740) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS i
           FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
SELECT i,
       DATEADD(SECOND, ((i - 1) % 2740) * 19 + (CHECKSUM(i * 7) & 2147483647) % 19, DATEADD(DAY, (i - 1) / 2740, @start)) AS Tao,
       (CHECKSUM(CAST(i AS bigint) * 7919) & 2147483647) % 100 AS r
INTO #o FROM n;
DELETE FROM #o WHERE Tao > @now;

-- Trạng thái và các mốc giờ của từng đơn (Pha = giờ bắt đầu pha, NULL = chưa pha → không trừ kho)
DROP TABLE IF EXISTS #d;
SELECT ROW_NUMBER() OVER (ORDER BY i) AS k, i, Tao, r, s.ThanhToan, s.PhucVu,
       IIF(s.ThanhToan = 'PAID' OR s.Hoan = 1, DATEADD(MINUTE, r % 10 + 1, Tao), NULL) AS Thu,
       IIF(s.PhucVu <> 'WAITING', DATEADD(SECOND, 60 + r * 3, Tao), NULL) AS Pha,
       s.Hoan,
       IIF(s.Hoan = 1, IIF(i % 2 = 0 AND Tao < DATEADD(DAY, -2, @now), DATEADD(HOUR, 8, CAST(CAST(DATEADD(DAY, 1, Tao) AS date) AS datetime)), DATEADD(MINUTE, 20, Tao)), NULL) AS GioHoan
INTO #d
FROM #o
CROSS APPLY (SELECT IIF(Tao > DATEADD(MINUTE, -20, @now), 1, 0) AS Moi) m
CROSS APPLY (SELECT
    CASE WHEN m.Moi = 1 THEN 'PENDING'
         WHEN r < 90 THEN 'PAID'
         WHEN r < 97 THEN 'CANCELLED'
         WHEN Tao >= DATEADD(DAY, -2, @now) THEN 'PENDING'
         ELSE 'PAID' END AS ThanhToan,
    CASE WHEN m.Moi = 1 THEN 'WAITING'
         WHEN r < 90 THEN 'SERVED'
         WHEN r = 90 THEN 'PREPARING'                 -- thu, đang pha thì hủy hoàn tiền (kho đã trừ)
         WHEN r = 91 THEN 'WAITING'                   -- thu, chưa pha thì hủy hoàn tiền (chưa trừ)
         WHEN r < 95 THEN 'WAITING'                   -- hủy chưa thu, chưa pha
         WHEN r < 97 THEN 'PREPARING'                 -- hủy chưa thu, đang pha
         WHEN Tao >= DATEADD(DAY, -2, @now) THEN IIF(r = 99, 'PREPARING', 'WAITING')
         ELSE 'SERVED' END AS PhucVu,
    IIF(m.Moi = 0 AND r IN (90, 91), 1, 0) AS Hoan) s;
DECLARE @soDon int = (SELECT COUNT(*) FROM #d);

INSERT INTO DonHang WITH (TABLOCK)
    (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao, LyDoHuy, DaHoanTien,
     GioHoanTien, SoNhanMon, TrangThaiPhucVu, ThoiGianThanhToan, MaNguoiThu)
SELECT IIF(r % 2 = 0, NULL, @user), 0,
       IIF(Thu IS NULL, NULL, IIF(r % 3 = 0, 'QR_TRANSFER', 'CASH')),
       ThanhToan, Tao,
       IIF(ThanhToan = 'CANCELLED', N'Khách đổi ý', NULL), Hoan, GioHoan, NULL, PhucVu, Thu,
       IIF(Thu IS NULL, NULL, @user)
FROM #d ORDER BY k;                                    -- mã đơn cấp theo đúng thứ tự k
DECLARE @base int = (SELECT MAX(MaDonHang) FROM DonHang) - @soDon;   -- MaDonHang = @base + k
IF (SELECT COUNT(*) FROM DonHang WHERE MaDonHang > @base) <> @soDon
    THROW 50002, N'Mã đơn không liền nhau (có đơn khác ghi vào trong lúc sinh) — tắt API rồi dựng lại DB thử', 1;
PRINT CONCAT('DonHang: ', @soDon, ' đơn, ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

-- ---------------------------------------------------------------- 2. Món + topping
DROP TABLE IF EXISTS #menu;
SELECT ROW_NUMBER() OVER (ORDER BY cm.MaChiTietMon) - 1 AS rn, cm.MaChiTietMon,
       CAST(m.TenMon + N' (' + cm.MaKichThuoc + N')' AS nvarchar(150)) AS ten, cm.GiaBan
INTO #menu FROM ChiTietMon cm JOIN TenMon m ON m.MaTenMon = cm.MaTenMon WHERE cm.DangApDung = 1;
DECLARE @nm int = (SELECT COUNT(*) FROM #menu);

-- 1–4 món mỗi đơn (trung bình 2,5)
INSERT INTO ChiTietDonHang WITH (TABLOCK) (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
SELECT d.MaDonHang, mn.MaChiTietMon, mn.ten, mn.GiaBan,
       IIF((CHECKSUM(d.MaDonHang * 13 + v.k) & 2147483647) % 5 = 0, 2, 1),
       IIF((CHECKSUM(d.MaDonHang * 3 + v.k) & 2147483647) % 8 = 0, N'Ít đá', NULL)
FROM DonHang d
CROSS JOIN (VALUES (1), (2), (3), (4)) v(k)
JOIN #menu mn ON mn.rn = (CHECKSUM(d.MaDonHang * 31 + v.k * 101) & 2147483647) % @nm
WHERE d.MaDonHang > @base
  AND v.k <= 1 + (CHECKSUM(d.MaDonHang * 31) & 2147483647) % 4
ORDER BY d.MaDonHang, v.k;
PRINT CONCAT('ChiTietDonHang: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

DROP TABLE IF EXISTS #tp;
SELECT ROW_NUMBER() OVER (ORDER BY MaTopping) - 1 AS rn, MaTopping, TenTopping, GiaThem INTO #tp FROM Topping WHERE NgungBan = 0;
DECLARE @nt int = (SELECT COUNT(*) FROM #tp);
DECLARE @baseCt int = (SELECT MIN(MaChiTietDon) FROM ChiTietDonHang WHERE MaDonHang > @base);

-- ~40% ly có 1 topping
INSERT INTO ChiTietDonHang_Topping WITH (TABLOCK) (MaChiTietDon, MaTopping, TenToppingLuu, DonGiaTopping)
SELECT ct.MaChiTietDon, tp.MaTopping, tp.TenTopping, tp.GiaThem
FROM ChiTietDonHang ct
JOIN #tp tp ON tp.rn = (CHECKSUM(ct.MaChiTietDon * 7) & 2147483647) % @nt
WHERE ct.MaChiTietDon >= @baseCt AND (CHECKSUM(ct.MaChiTietDon * 17) & 2147483647) % 10 < 4
ORDER BY ct.MaChiTietDon;
PRINT CONCAT('Topping: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

-- Tổng tiền = Σ (đơn giá + topping) × số lượng
UPDATE d SET TongTien = s.tong
FROM DonHang d
JOIN (SELECT ct.MaDonHang, SUM((ct.DonGiaBan + ISNULL(t.tien, 0)) * ct.SoLuong) AS tong
      FROM ChiTietDonHang ct
      LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS tien FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) t
             ON t.MaChiTietDon = ct.MaChiTietDon
      WHERE ct.MaDonHang > @base
      GROUP BY ct.MaDonHang) s ON s.MaDonHang = d.MaDonHang;
PRINT CONCAT('TongTien: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

-- ---------------------------------------------------------------- 3. Lịch sử kho
-- 3a. Tồn kho có sẵn của DB thật chưa có dòng lịch sử tương ứng (DB tạo trước việc 3.8) → ghi 1 dòng "Tồn kho ban đầu"
--     trước mọi dữ liệu sinh, để đối soát kho (tồn = Σ lịch sử) khớp
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu)
SELECT nl.MaNguyenLieu, NULL, @user, N'NhapHang', nl.SoLuongTon - ISNULL(l.Tong, 0), DATEADD(DAY, -1, @start), N'Tồn kho ban đầu'
FROM NguyenLieu nl
LEFT JOIN (SELECT MaNguyenLieu, SUM(SoLuongThayDoi) AS Tong FROM LichSuKho GROUP BY MaNguyenLieu) l ON l.MaNguyenLieu = nl.MaNguyenLieu
WHERE nl.SoLuongTon <> ISNULL(l.Tong, 0);

-- 3b. Lượng trừ của từng đơn đã bắt đầu pha, đúng công thức của sp_BatDauPhaVaTruKho (món - size + topping gọi thêm)
DROP TABLE IF EXISTS #tru;
SELECT x.MaDonHang, x.MaNguyenLieu, SUM(x.SoLuong) AS SoLuong, d.Pha
INTO #tru
FROM (SELECT ctd.MaDonHang, ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong AS SoLuong
      FROM ChiTietDonHang ctd JOIN CongThucMon ctm ON ctm.MaChiTietMon = ctd.MaChiTietMon
      WHERE ctd.MaDonHang > @base
      UNION ALL
      SELECT ctd.MaDonHang, ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong
      FROM ChiTietDonHang ctd
      JOIN ChiTietDonHang_Topping ctt ON ctt.MaChiTietDon = ctd.MaChiTietDon
      JOIN CongThucMon ctm ON ctm.MaTopping = ctt.MaTopping
      WHERE ctd.MaDonHang > @base) x
JOIN #d d ON d.k = x.MaDonHang - @base
WHERE d.Pha IS NOT NULL
GROUP BY x.MaDonHang, x.MaNguyenLieu, d.Pha;
PRINT CONCAT('Tính lượng trừ: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

-- 3c. Nhập hàng 06:30 mỗi ngày = 105% lượng tiêu hao của ngày đó; xuất hủy 22:00 thứ Bảy (tuần Chủ nhật → thứ Bảy) = 1% lượng nhập của tuần
DROP TABLE IF EXISTS #ngay;
SELECT MaNguyenLieu, CAST(Pha AS date) AS Ngay, SUM(SoLuong) AS TieuHao INTO #ngay FROM #tru GROUP BY MaNguyenLieu, CAST(Pha AS date);

-- Ghi theo thứ tự thời gian để mã lịch sử tăng theo giờ như dữ liệu thật
INSERT INTO LichSuKho WITH (TABLOCK) (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu)
SELECT MaNguyenLieu, MaDonHang, MaNguoiDung, Loai, SoLuong, ThoiGian, GhiChu
FROM (
    SELECT MaNguyenLieu, MaDonHang, NULL AS MaNguoiDung, N'TieuHaoTheoDon' AS Loai, -SoLuong AS SoLuong, Pha AS ThoiGian,
           CONCAT(N'Tự động trừ kho khi bắt đầu pha đơn hàng #', MaDonHang) AS GhiChu
    FROM #tru
    UNION ALL
    SELECT MaNguyenLieu, NULL, @user, N'NhapHang', CEILING(TieuHao * 1.05), DATEADD(MINUTE, 390, CAST(Ngay AS datetime)), N'Nhập hàng buổi sáng'
    FROM #ngay
    UNION ALL
    SELECT MaNguyenLieu, NULL, @user, N'XuatHuy', -CEILING(SUM(TieuHao) * 0.0105),
           DATEADD(HOUR, 22, CAST(MAX(Ngay) AS datetime)), N'Hỏng, hết hạn cuối tuần'
    FROM #ngay
    GROUP BY MaNguyenLieu, DATEDIFF(DAY, '19000107', Ngay) / 7          -- tuần bắt đầu Chủ nhật
    HAVING MAX(Ngay) < CAST(@now AS date) AND CEILING(SUM(TieuHao) * 0.0105) > 0
) x
ORDER BY ThoiGian;
PRINT CONCAT('LichSuKho: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');

-- 3d. Tồn kho = Σ lịch sử (đối soát kho phải KHỚP; CHECK tồn ≥ 0 chặn nếu sinh sai)
UPDATE nl SET SoLuongTon = l.Tong
FROM NguyenLieu nl
JOIN (SELECT MaNguyenLieu, SUM(SoLuongThayDoi) AS Tong FROM LichSuKho GROUP BY MaNguyenLieu) l ON l.MaNguyenLieu = nl.MaNguyenLieu;

UPDATE STATISTICS DonHang WITH FULLSCAN;
UPDATE STATISTICS ChiTietDonHang WITH FULLSCAN;
UPDATE STATISTICS ChiTietDonHang_Topping WITH FULLSCAN;
UPDATE STATISTICS LichSuKho WITH FULLSCAN;
CHECKPOINT;
PRINT CONCAT('Hoàn tất: ', DATEDIFF(SECOND, @t0, SYSDATETIME()), 's');
PRINT N'NHẮC: đơn đã thu được ghi thẳng vào bảng gốc → chạy lại database/TongHopBanChay_20261202.sql với dòng USE đổi thành QuanCaPheDB_Bench để dựng lại bảng tổng hợp món / topping (README mục Làm lại phép đo).';
