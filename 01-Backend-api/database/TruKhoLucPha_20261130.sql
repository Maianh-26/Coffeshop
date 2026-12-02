-- ============================================================================
-- TRỪ KHO LÚC BẮT ĐẦU PHA (30/11/2026, việc 5C.4, 5C.7; câu trả lời Q3, P6, P13 của chủ quán)
-- Chạy cho CSDL đang có (DB tạo mới từ QuanCaPheDB.sql đã có sẵn). Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\TruKhoLucPha_20261130.sql
--
-- Luật mới: kho bị trừ khi đơn chuyển sang "Đang chuẩn bị" (sp_BatDauPhaVaTruKho), thu tiền KHÔNG trừ kho (sp_ThanhToan
-- thay sp_ThanhToanVaTruKho). Thiếu nguyên liệu lúc bắt đầu pha → không đổi trạng thái, API trả 422. Tồn kho không âm.
--
-- THỨ TỰ CÀI: tắt backend cũ → chạy SAU ThuTienMotLan_20261130.sql và HinhThucChuaChon_20261130.sql → chạy script này
-- → chạy backend mới. (Backend cũ còn gọi sp_ThanhToanVaTruKho; script này xóa thủ tục đó.)
--
-- Script làm:
--   1. (P13) Trừ kho bù MỘT LẦN cho đơn CHƯA THU mà đã Đang chuẩn bị / Đã phục vụ theo luật cũ (luật cũ chỉ trừ lúc thu tiền,
--      luật mới thu tiền không trừ → nếu không bù thì đơn này không bao giờ bị trừ). Ghi Lịch sử kho "TieuHaoTheoDon".
--      Có thể làm tồn âm (nguyên liệu đã thật sự dùng) — xem bước 4.
--   2. Xóa sp_ThanhToanVaTruKho, tạo sp_ThanhToan (không trừ kho) và sp_BatDauPhaVaTruKho.
--   3. Kiểm tra thủ tục tạo với QUOTED_IDENTIFIER ON.
--   4. (5C.7 / P6) Thêm CHECK (SoLuongTon >= 0). Nếu đang có nguyên liệu tồn âm: liệt kê, KHÔNG thêm ràng buộc —
--      nhập kho bù ở trang Kho rồi chạy lại script này.
--
-- CẢNH BÁO (02/12/2026): sp_ThanhToan ở đây là bản CŨ, không cộng dồn bảng tổng hợp món / topping bán chạy. CSDL đã chạy
-- TongHopBanChay_20261202.sql mà chạy lại script này thì PHẢI chạy lại TongHopBanChay_20261202.sql ngay sau đó.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Chặn chạy nhầm CSDL (quên -d → thường là master)
IF OBJECT_ID('dbo.DonHang') IS NULL OR OBJECT_ID('dbo.LichSuKho') IS NULL OR OBJECT_ID('dbo.NguyenLieu') IS NULL
BEGIN
    RAISERROR(N'Không thấy bảng DonHang / LichSuKho / NguyenLieu — chạy script với -d <tên CSDL quán>.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh phía sau
END
GO

-- 1. (P13) Trừ kho bù cho đơn chưa thu đã pha theo luật cũ (chỉ đơn chưa có dòng TieuHaoTheoDon → chạy lại không trừ lần hai)
SET XACT_ABORT ON;
DECLARE @Bu TABLE (MaDonHang INT, MaNguyenLieu INT, SoLuong DECIMAL(12, 2), ThoiGianTao DATETIME, PRIMARY KEY (MaDonHang, MaNguyenLieu));

INSERT INTO @Bu (MaDonHang, MaNguyenLieu, SoLuong, ThoiGianTao)
SELECT MaDonHang, MaNguyenLieu, SUM(SoLuong), MAX(ThoiGianTao)
FROM (
    SELECT ctd.MaDonHang, ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong AS SoLuong, d.ThoiGianTao
    FROM DonHang d
    INNER JOIN ChiTietDonHang ctd ON ctd.MaDonHang = d.MaDonHang
    INNER JOIN CongThucMon ctm ON ctm.MaChiTietMon = ctd.MaChiTietMon
    WHERE d.TrangThaiThanhToan = 'PENDING' AND d.TrangThaiPhucVu IN ('PREPARING', 'SERVED')
      AND NOT EXISTS (SELECT 1 FROM LichSuKho l WHERE l.MaDonHang = d.MaDonHang AND l.LoaiGiaoDich = N'TieuHaoTheoDon')
    UNION ALL
    SELECT ctd.MaDonHang, ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong, d.ThoiGianTao
    FROM DonHang d
    INNER JOIN ChiTietDonHang ctd ON ctd.MaDonHang = d.MaDonHang
    INNER JOIN ChiTietDonHang_Topping ctt ON ctt.MaChiTietDon = ctd.MaChiTietDon
    INNER JOIN CongThucMon ctm ON ctm.MaTopping = ctt.MaTopping
    WHERE d.TrangThaiThanhToan = 'PENDING' AND d.TrangThaiPhucVu IN ('PREPARING', 'SERVED')
      AND NOT EXISTS (SELECT 1 FROM LichSuKho l WHERE l.MaDonHang = d.MaDonHang AND l.LoaiGiaoDich = N'TieuHaoTheoDon')
) x
GROUP BY MaDonHang, MaNguyenLieu;

BEGIN TRANSACTION;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu)
SELECT MaNguyenLieu, MaDonHang, NULL, N'TieuHaoTheoDon', -SoLuong,
       ThoiGianTao,   -- giờ tạo đơn (không dồn mọi đơn tồn đọng vào hôm cài → dự báo kho 7 ngày không lệch)
       CONCAT(N'Trừ kho bù khi đổi luật trừ kho: đơn hàng #', MaDonHang, N' đã pha trước khi thu tiền')
FROM @Bu;

UPDATE nl
SET nl.SoLuongTon = nl.SoLuongTon - b.TongTru
FROM NguyenLieu nl
INNER JOIN (SELECT MaNguyenLieu, SUM(SoLuong) AS TongTru FROM @Bu GROUP BY MaNguyenLieu) b ON b.MaNguyenLieu = nl.MaNguyenLieu;
COMMIT TRANSACTION;

DECLARE @SoDon INT = (SELECT COUNT(DISTINCT MaDonHang) FROM @Bu);
PRINT CONCAT(N'  (P13) Trừ kho bù cho ', @SoDon, N' đơn chưa thu đã pha theo luật cũ');
GO

-- 2. Thủ tục: bỏ thủ tục cũ (thu tiền + trừ kho), tạo thủ tục mới (giống QuanCaPheDB.sql)
DROP PROCEDURE IF EXISTS sp_ThanhToanVaTruKho;
GO

-- ----------------------------------------------------------------------------
-- THU TIỀN: chuyển PAID, ghi hình thức + giờ + người thu tiền. KHÔNG trừ kho (chủ quán Q3: kho trừ lúc bắt đầu pha).
-- ----------------------------------------------------------------------------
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
    WHERE MaDonHang = @MaDonHang AND TrangThaiThanhToan = 'PENDING';

    IF @@ROWCOUNT = 0
        THROW 50000, N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 1;  -- câu cho người dùng (API trả 409)
END;
GO

-- ----------------------------------------------------------------------------
-- BẮT ĐẦU PHA + TRỪ KHO (chủ quán Q3): WAITING → PREPARING và trừ nguyên liệu theo công thức món + topping,
-- ghi LichSuKho 'TieuHaoTheoDon' — cùng một transaction. Thiếu nguyên liệu → lỗi 50001, không đổi trạng thái, không trừ gì.
-- Đơn đã bị trừ theo luật cũ (thu tiền trước khi pha) thì chỉ đổi trạng thái, không trừ lần hai.
-- ----------------------------------------------------------------------------
CREATE OR ALTER PROCEDURE sp_BatDauPhaVaTruKho
    @MaDonHang INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());

    BEGIN TRANSACTION;
    BEGIN TRY
        -- 1. Đổi trạng thái có điều kiện: hai máy bấm cùng lúc → máy sau 0 dòng → báo lỗi, kho chỉ trừ một lần
        UPDATE DonHang
        SET TrangThaiPhucVu = 'PREPARING'
        WHERE MaDonHang = @MaDonHang AND TrangThaiPhucVu = 'WAITING' AND TrangThaiThanhToan <> 'CANCELLED';

        IF @@ROWCOUNT = 0
            THROW 50000, N'Đơn vừa được cập nhật ở máy khác, hãy tải lại', 1;

        -- 2. Đơn chưa bị trừ kho thì trừ (đơn thu tiền trước khi pha theo luật cũ đã bị trừ lúc thu)
        IF NOT EXISTS (SELECT 1 FROM LichSuKho WHERE MaDonHang = @MaDonHang AND LoaiGiaoDich = N'TieuHaoTheoDon')
        BEGIN
            DECLARE @CanTru TABLE (MaNguyenLieu INT PRIMARY KEY, SoLuong DECIMAL(12, 2));

            INSERT INTO @CanTru (MaNguyenLieu, SoLuong)
            SELECT MaNguyenLieu, SUM(SoLuong)
            FROM (
                -- Định mức món - size (kèm topping mặc định)
                SELECT ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong AS SoLuong
                FROM ChiTietDonHang ctd
                INNER JOIN CongThucMon ctm ON ctm.MaChiTietMon = ctd.MaChiTietMon
                WHERE ctd.MaDonHang = @MaDonHang
                UNION ALL
                -- Định mức topping gọi thêm
                SELECT ctm.MaNguyenLieu, ctm.LuongSuDung * ctd.SoLuong
                FROM ChiTietDonHang ctd
                INNER JOIN ChiTietDonHang_Topping ctt ON ctt.MaChiTietDon = ctd.MaChiTietDon
                INNER JOIN CongThucMon ctm ON ctm.MaTopping = ctt.MaTopping
                WHERE ctd.MaDonHang = @MaDonHang
            ) x
            GROUP BY MaNguyenLieu;

            -- Trừ CÓ ĐIỀU KIỆN: chỉ trừ nguyên liệu còn đủ. Thiếu dù một loại → hủy cả lần pha (tồn không bao giờ âm,
            -- kể cả khi hai đơn bắt đầu pha cùng lúc lúc kho vừa đủ một đơn).
            UPDATE nl
            SET nl.SoLuongTon = nl.SoLuongTon - c.SoLuong
            FROM NguyenLieu nl
            INNER JOIN @CanTru c ON c.MaNguyenLieu = nl.MaNguyenLieu
            WHERE nl.SoLuongTon >= c.SoLuong;

            IF @@ROWCOUNT < (SELECT COUNT(*) FROM @CanTru)
                THROW 50001, N'Không đủ nguyên liệu để pha chế đơn này', 1;   -- API trả 422 HET_NGUYEN_LIEU kèm từng nguyên liệu thiếu

            INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu)
            SELECT MaNguyenLieu, @MaDonHang, NULL, N'TieuHaoTheoDon', -SoLuong, @Now,
                   CONCAT(N'Tự động trừ kho khi bắt đầu pha đơn hàng #', @MaDonHang)
            FROM @CanTru;
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        -- Ném lại nguyên lỗi (giữ số lỗi): 50000 / 50001 là câu cho người dùng, lỗi SQL khác → API trả "Lỗi hệ thống"
        THROW;
    END CATCH
END;
GO

-- 3. Thủ tục ghi vào bảng có index lọc → phải tạo với QUOTED_IDENTIFIER ON
IF OBJECTPROPERTY(OBJECT_ID('sp_ThanhToan'), 'ExecIsQuotedIdentOn') = 1
   AND OBJECTPROPERTY(OBJECT_ID('sp_BatDauPhaVaTruKho'), 'ExecIsQuotedIdentOn') = 1
    PRINT N'  sp_ThanhToan (không trừ kho), sp_BatDauPhaVaTruKho: QUOTED_IDENTIFIER ON (OK)';
ELSE
    RAISERROR(N'Thủ tục được tạo với QUOTED_IDENTIFIER OFF — chạy lại script bằng sqlcmd -I', 16, 1);
GO

-- 4. (5C.7 / P6) Chặn tồn âm ở CSDL — chỉ thêm khi không còn nguyên liệu nào đang âm
IF EXISTS (SELECT 1 FROM NguyenLieu WHERE SoLuongTon < 0)
BEGIN
    SELECT MaNguyenLieu, TenNguyenLieu, SoLuongTon, DonViTinh FROM NguyenLieu WHERE SoLuongTon < 0 ORDER BY TenNguyenLieu;
    RAISERROR(N'  CHƯA thêm CK_NguyenLieu_SoLuongTon: còn nguyên liệu tồn âm (danh sách trên). Nhập kho bù ở trang Kho rồi chạy lại script này.', 10, 1);
END
ELSE IF OBJECT_ID('dbo.CK_NguyenLieu_SoLuongTon', 'C') IS NULL
BEGIN
    ALTER TABLE NguyenLieu ADD CONSTRAINT CK_NguyenLieu_SoLuongTon CHECK (SoLuongTon >= 0);
    PRINT N'  Đã thêm CK_NguyenLieu_SoLuongTon (tồn kho không âm)';
END
ELSE
    PRINT N'  CK_NguyenLieu_SoLuongTon đã có';
GO
SET NOEXEC OFF;
GO
IF OBJECT_ID('BC_MonNgay') IS NOT NULL
    PRINT N'CẢNH BÁO: sp_ThanhToan vừa về bản không cộng dồn bảng tổng hợp món / topping → chạy lại TongHopBanChay_20261202.sql ngay.';
GO
