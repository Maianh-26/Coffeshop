-- ============================================================================
-- TỐI ƯU DỮ LIỆU LỚN (kế hoạch 03-Web-Admin/docs/ke-hoach-toi-uu-du-lieu-lon.md) — patch cho QuanCaPheDB ĐÃ TẠO.
-- Không đổi dữ liệu, không đổi chức năng, chạy lại nhiều lần không lỗi. Thứ tự với các script vá khác: tùy ý.
--   sqlcmd -S . -E -C -I -f 65001 -i database\ToiUuDuLieuLon_20261201.sql
-- Đồng bộ tương ứng: database/QuanCaPheDB.sql (DB tạo mới đã có sẵn).
-- Số đo trên bản sao ~1 triệu đơn / 5,1 triệu dòng LichSuKho: docs/do-hieu-nang/README.md (Đợt 3).
-- Từ T3.1 bảng DonHang có indexed view: mọi phiên GHI vào DonHang phải bật QUOTED_IDENTIFIER, ANSI_NULLS, ANSI_WARNINGS
-- (EF / SqlClient đã bật sẵn; sqlcmd phải có -I — vốn đã bắt buộc vì index lọc của DonHang).
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
GO
USE QuanCaPheDB;
GO

-- ---------------------------------------------------------------------------- T1.1 — index LichSuKho
-- Bảng chỉ có khóa chính → mọi lọc / sắp xếp quét cả bảng (5 triệu dòng / năm).
-- Khóa chính MaLichSu tự nằm cuối khóa của mỗi index phụ → ORDER BY ThoiGian DESC, MaLichSu DESC đọc ngược index, không sắp lại.
-- Mọi cột khóa để TĂNG DẦN: bản ThoiGian DESC không tìm được theo thời gian khi lọc LoaiGiaoDich IN (2 loại)
-- (đo: 39.809 trang so với 761 trang). Index cùng tên còn cột giảm dần (bản thử cũ) → tạo lại.

-- 1. Tra theo đơn: sp_BatDauPhaVaTruKho ("đơn đã bị trừ chưa") và DonHangService.HoanKho (trả kho khi hủy).
--    Chạy trong transaction của mỗi lần bắt đầu pha / hủy đơn. Bản gọn (~70 MB/năm) nhanh như bản có INCLUDE (290 MB).
--    Không dùng bộ lọc IS NOT NULL: gần như mọi dòng đều có mã đơn, mà index lọc buộc mọi phiên ghi bảng bật QUOTED_IDENTIFIER.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_MaDonHang' AND object_id = OBJECT_ID('LichSuKho'))
    CREATE NONCLUSTERED INDEX IX_LichSuKho_MaDonHang ON LichSuKho (MaDonHang);
ELSE IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_MaDonHang' AND object_id = OBJECT_ID('LichSuKho') AND has_filter = 1)
    CREATE NONCLUSTERED INDEX IX_LichSuKho_MaDonHang ON LichSuKho (MaDonHang)
        WITH (DROP_EXISTING = ON);   -- bản thử trước đó có bộ lọc
GO

-- 2. Dự báo kho 7 ngày (KhoService: tiêu hao + hoàn kho theo thời gian) và Lịch sử kho lọc theo loại.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_Loai_ThoiGian' AND object_id = OBJECT_ID('LichSuKho'))
    CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian)
        INCLUDE (MaNguyenLieu, SoLuongThayDoi);
ELSE IF EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                WHERE i.name = 'IX_LichSuKho_Loai_ThoiGian' AND i.object_id = OBJECT_ID('LichSuKho') AND ic.is_descending_key = 1)
    CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian)
        INCLUDE (MaNguyenLieu, SoLuongThayDoi)
        WITH (DROP_EXISTING = ON);
GO

-- 3. Lịch sử kho lọc 1 nguyên liệu; dự báo của 1 nguyên liệu. Không INCLUDE: nhanh hơn 16 ms nhưng nặng thêm ~200 MB/năm.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_NguyenLieu_ThoiGian' AND object_id = OBJECT_ID('LichSuKho'))
    CREATE NONCLUSTERED INDEX IX_LichSuKho_NguyenLieu_ThoiGian ON LichSuKho (MaNguyenLieu, ThoiGian);
ELSE IF EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                WHERE i.name = 'IX_LichSuKho_NguyenLieu_ThoiGian' AND i.object_id = OBJECT_ID('LichSuKho') AND ic.is_descending_key = 1)
    CREATE NONCLUSTERED INDEX IX_LichSuKho_NguyenLieu_ThoiGian ON LichSuKho (MaNguyenLieu, ThoiGian)
        WITH (DROP_EXISTING = ON);
GO

-- 4. Lịch sử kho không lọc loại / nguyên liệu (mặc định "Hôm nay"): lọc + đếm + sắp theo thời gian.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_ThoiGian' AND object_id = OBJECT_ID('LichSuKho'))
    CREATE NONCLUSTERED INDEX IX_LichSuKho_ThoiGian ON LichSuKho (ThoiGian);
ELSE IF EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                WHERE i.name = 'IX_LichSuKho_ThoiGian' AND i.object_id = OBJECT_ID('LichSuKho') AND ic.is_descending_key = 1)
    CREATE NONCLUSTERED INDEX IX_LichSuKho_ThoiGian ON LichSuKho (ThoiGian)
        WITH (DROP_EXISTING = ON);
GO

-- ---------------------------------------------------------------------------- Q-11 — đếm đơn theo giờ tạo (báo cáo doanh thu)
-- Báo cáo đếm đơn tạo / chờ thu / hủy theo ThoiGianTao + TrangThaiThanhToan. Index giờ tạo (ToiUuHieuNang_20261123.sql) thiếu cột
-- trạng thái → SQL quét cả IX_DonHang_TrangThai_ThoiGianTao kể cả khi xem "Hôm nay" (~150–190 ms). Thêm INCLUDE: 1 / 7 / 30 ngày
-- còn 8 / 15 / 48 ms, 1 năm 172 ms (cùng OPTION (RECOMPILE) ở BaoCaoController). Index lớn thêm ~8 MB / 1 triệu đơn.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonHang_ThoiGianTao' AND object_id = OBJECT_ID('DonHang'))
    CREATE NONCLUSTERED INDEX IX_DonHang_ThoiGianTao ON DonHang (ThoiGianTao DESC, MaDonHang DESC) INCLUDE (TrangThaiThanhToan);
ELSE IF NOT EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                    WHERE i.name = 'IX_DonHang_ThoiGianTao' AND i.object_id = OBJECT_ID('DonHang') AND ic.is_included_column = 1
                      AND COL_NAME(ic.object_id, ic.column_id) = 'TrangThaiThanhToan')
    CREATE NONCLUSTERED INDEX IX_DonHang_ThoiGianTao ON DonHang (ThoiGianTao DESC, MaDonHang DESC) INCLUDE (TrangThaiThanhToan)
        WITH (DROP_EXISTING = ON);
GO

-- ---------------------------------------------------------------------------- T3.1 — indexed view cho báo cáo doanh thu
-- Báo cáo khoảng dài cộng lại cả triệu đơn mỗi lần mở. View giữ sẵn số đơn + tiền đã thu theo NGÀY, GIỜ THU TIỀN và hình thức
-- (luật Q7: tính theo giờ thu, gồm cả đơn sau đó hoàn tiền; tiền hoàn vẫn đọc từ DonHang theo GioHoanTien). SQL Server tự cập nhật
-- view trong cùng transaction với lệnh thu tiền → không lệch được, không phải sửa code ghi. View chỉ đọc MỘT bảng → mỗi lần thu tiền
-- chỉ cập nhật đúng 1 dòng tổng (~1–2 ms).
-- Đọc phải ghi WITH (NOEXPAND) (bản Express / Developer không tự dùng view). Dựng lần đầu trên 1 triệu đơn: vài giây, ~0,6 MB / năm.
-- Không dùng CREATE OR ALTER: ALTER VIEW xóa index của view → chỉ tạo khi chưa có; index tạo riêng một bước (view còn mà mất index
-- thì báo cáo đọc NOEXPAND sẽ lỗi).
IF OBJECT_ID(N'dbo.vw_BC_DoanhThuGio', N'V') IS NULL
BEGIN
    EXEC (N'CREATE VIEW dbo.vw_BC_DoanhThuGio WITH SCHEMABINDING AS
SELECT CAST(ThoiGianThanhToan AS date) AS Ngay, DATEPART(HOUR, ThoiGianThanhToan) AS Gio, PhuongThucThanhToan,
       COUNT_BIG(*) AS SoDon, SUM(TongTien) AS TongTien
FROM dbo.DonHang
WHERE ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(ThoiGianThanhToan AS date), DATEPART(HOUR, ThoiGianThanhToan), PhuongThucThanhToan;');
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'CX_vw_BC_DoanhThuGio' AND object_id = OBJECT_ID(N'dbo.vw_BC_DoanhThuGio'))
    CREATE UNIQUE CLUSTERED INDEX CX_vw_BC_DoanhThuGio ON dbo.vw_BC_DoanhThuGio (Ngay, Gio, PhuongThucThanhToan);
GO

-- Dọn bản 01/12 đầu tiên (commit f3c3625): 2 view NỐI bảng (món, topping) làm mỗi lần thu tiền có lúc quét cả ChiTietDonHang
-- (7–30 s, kể cả khi thêm gợi ý LOOP JOIN — SQL Server ước lượng sai khi cập nhật view có nối bảng với mã đơn mới). Chủ dự án chọn
-- bỏ (Q-10 = B). CSDL đã chạy bản đó còn gợi ý LOOP JOIN trong sp_ThanhToan: vô hại khi không còn view nối bảng; bản hiện hành
-- của sp_ThanhToan nằm ở TongHopBanChay_20261202.sql (chạy script đó là thay luôn bản có gợi ý).
DROP VIEW IF EXISTS dbo.vw_BC_MonNgay;
DROP VIEW IF EXISTS dbo.vw_BC_ToppingNgay;
GO

PRINT N'Đã áp dụng ToiUuDuLieuLon_20261201.sql';
