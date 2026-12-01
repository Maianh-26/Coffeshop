-- ============================================================================
-- TỐI ƯU DỮ LIỆU LỚN (kế hoạch 03-Web-Admin/docs/ke-hoach-toi-uu-du-lieu-lon.md) — patch cho QuanCaPheDB ĐÃ TẠO.
-- Không đổi dữ liệu, không đổi chức năng, chạy lại nhiều lần không lỗi. Chạy cùng đợt với ToiUuHieuNang_20261123.sql (thứ tự tùy ý).
--   sqlcmd -S . -E -C -I -f 65001 -i database\ToiUuDuLieuLon_20261201.sql
-- Đồng bộ tương ứng: database/QuanCaPheDB.sql (DB tạo mới đã có sẵn).
-- Số đo trên bản sao ~1 triệu đơn / 5,1 triệu dòng LichSuKho: docs/do-hieu-nang/README.md (Đợt 3).
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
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

PRINT N'Đã áp dụng ToiUuDuLieuLon_20261201.sql';
