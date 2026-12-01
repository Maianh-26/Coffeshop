-- ============================================================================
-- TỐI ƯU DỮ LIỆU LỚN (kế hoạch 03-Web-Admin/docs/ke-hoach-toi-uu-du-lieu-lon.md) — patch cho QuanCaPheDB ĐÃ TẠO.
-- Không đổi dữ liệu, không đổi chức năng, chạy lại nhiều lần không lỗi. Chạy SAU TruKhoLucPha_20261130.sql (script này tạo lại
-- sp_ThanhToan có gợi ý; chạy TruKhoLucPha sau thì mất gợi ý — chạy lại script này). Với ToiUuHieuNang_20261123.sql: thứ tự tùy ý.
--   sqlcmd -S . -E -C -I -f 65001 -i database\ToiUuDuLieuLon_20261201.sql
-- Đồng bộ tương ứng: database/QuanCaPheDB.sql (DB tạo mới đã có sẵn).
-- Số đo trên bản sao ~1 triệu đơn / 5,1 triệu dòng LichSuKho: docs/do-hieu-nang/README.md (Đợt 3).
-- Từ T3.1 có indexed view trên DonHang / ChiTietDonHang / ChiTietDonHang_Topping: mọi phiên GHI vào 3 bảng này phải bật
-- QUOTED_IDENTIFIER, ANSI_NULLS, ANSI_WARNINGS (EF / SqlClient đã bật sẵn; sqlcmd phải có -I).
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
GO
USE QuanCaPheDB;
GO
-- Chưa có thủ tục của Module 5 (TruKhoLucPha_20261130.sql) → dừng: sp_ThanhToan bên dưới là bản của Module 5
IF OBJECT_ID(N'dbo.sp_BatDauPhaVaTruKho', N'P') IS NULL
BEGIN
    RAISERROR(N'Chưa chạy TruKhoLucPha_20261130.sql — chạy script đó trước, rồi chạy lại script này.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh còn lại của script
END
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

-- ---------------------------------------------------------------------------- T3.1 — indexed view cho báo cáo
-- Báo cáo khoảng dài cộng lại cả triệu dòng mỗi lần mở. Indexed view giữ sẵn tổng theo NGÀY THU TIỀN (luật Q7: tiền đã thu
-- tính theo giờ thu, gồm cả đơn sau đó hoàn tiền; tiền hoàn vẫn đọc từ DonHang theo GioHoanTien). SQL Server tự cập nhật view
-- trong cùng transaction với lệnh thu tiền / sửa món → không lệch được, không phải sửa code ghi (chỉ thêm gợi ý ở mục 0).
-- Đọc phải ghi WITH (NOEXPAND) (bản Express / Developer không tự dùng view). Dựng lần đầu trên 1 triệu đơn: ~9 s; cả 3 view ~1,3 MB / năm.
-- Không dùng CREATE OR ALTER: ALTER VIEW xóa index của view → chỉ tạo khi chưa có.

-- 0. Thủ tục thu tiền: thêm OPTION (LOOP JOIN) cho câu UPDATE (giống QuanCaPheDB.sql). Thu tiền là lệnh duy nhất đổi
--    giờ thu / hình thức / tổng tiền của đơn đã thu → lệnh duy nhất phải cập nhật view theo cách nặng. Không gợi ý thì mỗi lần
--    thu ~2,6 s trên 1 năm dữ liệu (đo DB thử, chỉ xảy ra khi biết mã đơn cụ thể — đúng như thủ tục); có gợi ý ~3 ms.
--    Không đổi logic: vẫn UPDATE có điều kiện PENDING + kiểm @@ROWCOUNT như ThuTienMotLan_20261130.sql.
CREATE OR ALTER PROCEDURE sp_ThanhToan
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
    WHERE MaDonHang = @MaDonHang AND TrangThaiThanhToan = 'PENDING'
    -- Câu này còn cập nhật 3 indexed view báo cáo (vw_BC_*). Không có gợi ý, SQL Server nối TOÀN BỘ ChiTietDonHang ×
    -- ChiTietDonHang_Topping rồi mới lọc 1 đơn (~2,6 s / lần thu trên 1 năm dữ liệu); LOOP JOIN → đi thẳng từ đơn tới
    -- vài dòng của nó (~2 ms). Đúng cho mọi trường hợp vì chỉ cập nhật đúng 1 đơn. Xem ToiUuDuLieuLon_20261201.sql (T3.1).
    OPTION (LOOP JOIN);

    IF @@ROWCOUNT = 0
        THROW 50000, N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 1;  -- câu cho người dùng (API trả 409)
END;
GO

-- 1. Doanh thu + giờ cao điểm: theo ngày, giờ, hình thức thanh toán
IF OBJECT_ID(N'dbo.vw_BC_DoanhThuGio', N'V') IS NULL
BEGIN
    EXEC (N'CREATE VIEW dbo.vw_BC_DoanhThuGio WITH SCHEMABINDING AS
SELECT CAST(ThoiGianThanhToan AS date) AS Ngay, DATEPART(HOUR, ThoiGianThanhToan) AS Gio, PhuongThucThanhToan,
       COUNT_BIG(*) AS SoDon, SUM(TongTien) AS TongTien
FROM dbo.DonHang
WHERE ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(ThoiGianThanhToan AS date), DATEPART(HOUR, ThoiGianThanhToan), PhuongThucThanhToan;');
END
-- Tạo index riêng một bước: view còn mà mất index (ALTER VIEW, lần chạy trước lỗi giữa chừng) thì báo cáo đọc NOEXPAND sẽ lỗi
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'CX_vw_BC_DoanhThuGio' AND object_id = OBJECT_ID(N'dbo.vw_BC_DoanhThuGio'))
    CREATE UNIQUE CLUSTERED INDEX CX_vw_BC_DoanhThuGio ON dbo.vw_BC_DoanhThuGio (Ngay, Gio, PhuongThucThanhToan);
GO

-- 2. Món bán chạy: theo ngày, món - size (gom theo món lúc đọc qua ChiTietMon)
IF OBJECT_ID(N'dbo.vw_BC_MonNgay', N'V') IS NULL
BEGIN
    EXEC (N'CREATE VIEW dbo.vw_BC_MonNgay WITH SCHEMABINDING AS
SELECT CAST(d.ThoiGianThanhToan AS date) AS Ngay, ct.MaChiTietMon,
       COUNT_BIG(*) AS SoDong, SUM(ct.SoLuong) AS SoLuong, SUM(ct.DonGiaBan * ct.SoLuong) AS DoanhThu
FROM dbo.DonHang d
JOIN dbo.ChiTietDonHang ct ON ct.MaDonHang = d.MaDonHang
WHERE d.ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(d.ThoiGianThanhToan AS date), ct.MaChiTietMon;');
END
-- Tạo index riêng một bước: view còn mà mất index (ALTER VIEW, lần chạy trước lỗi giữa chừng) thì báo cáo đọc NOEXPAND sẽ lỗi
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'CX_vw_BC_MonNgay' AND object_id = OBJECT_ID(N'dbo.vw_BC_MonNgay'))
    CREATE UNIQUE CLUSTERED INDEX CX_vw_BC_MonNgay ON dbo.vw_BC_MonNgay (Ngay, MaChiTietMon);
GO

-- 3. Topping bán chạy + tiền topping theo món: theo ngày, topping, món - size (số ly = số lượng của dòng món)
IF OBJECT_ID(N'dbo.vw_BC_ToppingNgay', N'V') IS NULL
BEGIN
    EXEC (N'CREATE VIEW dbo.vw_BC_ToppingNgay WITH SCHEMABINDING AS
SELECT CAST(d.ThoiGianThanhToan AS date) AS Ngay, t.MaTopping, ct.MaChiTietMon,
       COUNT_BIG(*) AS SoDong, SUM(ct.SoLuong) AS SoLy, SUM(t.DonGiaTopping * ct.SoLuong) AS DoanhThu
FROM dbo.DonHang d
JOIN dbo.ChiTietDonHang ct ON ct.MaDonHang = d.MaDonHang
JOIN dbo.ChiTietDonHang_Topping t ON t.MaChiTietDon = ct.MaChiTietDon
WHERE d.ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(d.ThoiGianThanhToan AS date), t.MaTopping, ct.MaChiTietMon;');
END
-- Tạo index riêng một bước: view còn mà mất index (ALTER VIEW, lần chạy trước lỗi giữa chừng) thì báo cáo đọc NOEXPAND sẽ lỗi
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'CX_vw_BC_ToppingNgay' AND object_id = OBJECT_ID(N'dbo.vw_BC_ToppingNgay'))
    CREATE UNIQUE CLUSTERED INDEX CX_vw_BC_ToppingNgay ON dbo.vw_BC_ToppingNgay (Ngay, MaTopping, MaChiTietMon);
GO

PRINT N'Đã áp dụng ToiUuDuLieuLon_20261201.sql';
