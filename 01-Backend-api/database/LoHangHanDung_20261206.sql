-- ============================================================================
-- LÔ HÀNG & HẠN SỬ DỤNG (chủ quán chốt 06/12/2026 — phương án A) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\LoHangHanDung_20261206.sql
-- Đồng bộ tương ứng: database/CoffeeShopDB_Final.sql (DB tạo mới đã có), Data/Entities.cs, Services/KhoService.cs.
--
-- 1. Bảng LoNguyenLieu (mỗi lần nhập kho = một lô có hạn sử dụng) + index lô còn hàng.
-- 2. LichSuKho.MaLo (lô bị cộng / trừ).
-- 3. Tồn hiện có của mỗi nguyên liệu → một lô "Tồn đầu kỳ" không hạn (HanSuDung NULL, được trừ trước tiên).
--    Chỉ làm cho nguyên liệu còn tồn mà chưa có lô nào → chạy lại không nhân đôi.
-- 4. sp_BatDauPhaVaTruKho trừ theo lô: hạn sớm nhất trước (FEFO), bỏ qua lô đã hết hạn.
-- Chạy lại nhiều lần không hỏng. SAO LƯU CSDL TRƯỚC KHI CHẠY.
-- DỪNG API VÀ TABLET TRƯỚC KHI CHẠY (giữa bước 3 và 4 thủ tục cũ vẫn trừ tồn không theo lô → lệch tồn với tổng lô);
-- chạy patch này TRƯỚC khi chạy bản API mới (API mới đọc bảng LoNguyenLieu).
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

-- ---------------------------------------------------------------- 1. Bảng lô
IF OBJECT_ID('LoNguyenLieu', 'U') IS NULL
BEGIN
    CREATE TABLE LoNguyenLieu (
        MaLo INT IDENTITY(1,1) PRIMARY KEY,
        MaNguyenLieu INT NOT NULL,
        NgayNhap DATETIME NOT NULL CONSTRAINT DF_LoNguyenLieu_NgayNhap DEFAULT (DATEADD(HOUR, 7, SYSUTCDATETIME())),
        HanSuDung DATE NULL,
        SoLuongNhap DECIMAL(12, 2) NOT NULL,
        SoLuongCon DECIMAL(12, 2) NOT NULL,
        GhiChu NVARCHAR(255) NULL,
        CONSTRAINT FK_LoNguyenLieu_NguyenLieu FOREIGN KEY (MaNguyenLieu) REFERENCES NguyenLieu(MaNguyenLieu),
        CONSTRAINT CK_LoNguyenLieu_SoLuong CHECK (SoLuongNhap > 0 AND SoLuongCon >= 0 AND SoLuongCon <= SoLuongNhap)
    );
    CREATE NONCLUSTERED INDEX IX_LoNguyenLieu_ConHang ON LoNguyenLieu (MaNguyenLieu, HanSuDung)
        INCLUDE (SoLuongCon) WHERE SoLuongCon > 0;
END;
GO

-- ---------------------------------------------------------------- 2. LichSuKho.MaLo
IF COL_LENGTH('LichSuKho', 'MaLo') IS NULL
    ALTER TABLE LichSuKho ADD MaLo INT NULL CONSTRAINT FK_LichSuKho_Lo FOREIGN KEY REFERENCES LoNguyenLieu(MaLo);
GO

-- ---------------------------------------------------------------- 3. Tồn hiện có → lô "Tồn đầu kỳ"
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
SELECT nl.MaNguyenLieu, DATEADD(HOUR, 7, SYSUTCDATETIME()), NULL, nl.SoLuongTon, nl.SoLuongTon,
       N'Tồn đầu kỳ (trước khi quản lý theo lô)'
FROM NguyenLieu nl
WHERE nl.SoLuongTon > 0
  AND NOT EXISTS (SELECT 1 FROM LoNguyenLieu lo WHERE lo.MaNguyenLieu = nl.MaNguyenLieu);
PRINT N'Đã tạo ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' lô tồn đầu kỳ.';
GO

-- ---------------------------------------------------------------- 4. Trừ kho theo lô khi bắt đầu pha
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

            -- Lô còn hạn của các nguyên liệu cần trừ, khóa lại (UPDLOCK, HOLDLOCK) để hai đơn bắt đầu pha cùng lúc phải
            -- xếp hàng — đơn sau thấy số còn lại sau khi đơn trước đã trừ. Thứ tự trừ (FEFO): lô không hạn (tồn đầu kỳ)
            -- trước, rồi hạn sớm nhất, rồi lô nhập trước. Lô đã hết hạn (HanSuDung < hôm nay) không được dùng.
            DECLARE @HomNay DATE = CAST(@Now AS DATE);
            DECLARE @Lo TABLE (MaLo INT PRIMARY KEY, MaNguyenLieu INT NOT NULL, SoLuongCon DECIMAL(12, 2) NOT NULL, LuyKe DECIMAL(14, 2) NOT NULL);

            INSERT INTO @Lo (MaLo, MaNguyenLieu, SoLuongCon, LuyKe)
            SELECT lo.MaLo, lo.MaNguyenLieu, lo.SoLuongCon,
                   SUM(lo.SoLuongCon) OVER (PARTITION BY lo.MaNguyenLieu
                                            ORDER BY CASE WHEN lo.HanSuDung IS NULL THEN 0 ELSE 1 END, lo.HanSuDung, lo.MaLo
                                            ROWS UNBOUNDED PRECEDING)
            FROM LoNguyenLieu lo WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN @CanTru c ON c.MaNguyenLieu = lo.MaNguyenLieu
            WHERE lo.SoLuongCon > 0 AND (lo.HanSuDung IS NULL OR lo.HanSuDung >= @HomNay);

            -- Thiếu (chỉ tính lô còn hạn) dù một loại → hủy cả lần pha (tồn không bao giờ âm)
            IF EXISTS (SELECT 1 FROM @CanTru c
                       WHERE c.SoLuong > ISNULL((SELECT SUM(l.SoLuongCon) FROM @Lo l WHERE l.MaNguyenLieu = c.MaNguyenLieu), 0))
                THROW 50001, N'Không đủ nguyên liệu để pha chế đơn này', 1;   -- API trả 422 HET_NGUYEN_LIEU kèm từng nguyên liệu thiếu

            -- Phần trừ của từng lô: lấy hết lô đầu, tới lô cuối chỉ lấy phần còn thiếu
            DECLARE @Tru TABLE (MaLo INT PRIMARY KEY, MaNguyenLieu INT NOT NULL, SoLuong DECIMAL(12, 2) NOT NULL);

            INSERT INTO @Tru (MaLo, MaNguyenLieu, SoLuong)
            SELECT l.MaLo, l.MaNguyenLieu,
                   CASE WHEN l.LuyKe <= c.SoLuong THEN l.SoLuongCon ELSE c.SoLuong - (l.LuyKe - l.SoLuongCon) END
            FROM @Lo l
            INNER JOIN @CanTru c ON c.MaNguyenLieu = l.MaNguyenLieu
            WHERE l.LuyKe - l.SoLuongCon < c.SoLuong;

            UPDATE lo
            SET lo.SoLuongCon = lo.SoLuongCon - t.SoLuong
            FROM LoNguyenLieu lo
            INNER JOIN @Tru t ON t.MaLo = lo.MaLo;

            UPDATE nl
            SET nl.SoLuongTon = nl.SoLuongTon - c.SoLuong
            FROM NguyenLieu nl
            INNER JOIN @CanTru c ON c.MaNguyenLieu = nl.MaNguyenLieu;

            -- Một dòng lịch sử cho mỗi lô bị trừ (hủy đơn cũ hoàn đúng lô)
            INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
            SELECT MaNguyenLieu, @MaDonHang, NULL, N'TieuHaoTheoDon', -SoLuong, @Now,
                   CONCAT(N'Tự động trừ kho khi bắt đầu pha đơn hàng #', @MaDonHang), MaLo
            FROM @Tru;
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

-- Đối soát: tồn của nguyên liệu phải bằng tổng còn lại của các lô (kết quả rỗng = khớp)
SELECT nl.MaNguyenLieu, nl.TenNguyenLieu, nl.SoLuongTon, ISNULL(SUM(lo.SoLuongCon), 0) AS TongLo
FROM NguyenLieu nl
LEFT JOIN LoNguyenLieu lo ON lo.MaNguyenLieu = nl.MaNguyenLieu
GROUP BY nl.MaNguyenLieu, nl.TenNguyenLieu, nl.SoLuongTon
HAVING nl.SoLuongTon <> ISNULL(SUM(lo.SoLuongCon), 0);
GO
