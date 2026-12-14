-- ============================================================================
-- BỎ LÔ + GIÁ NHẬP (10/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO (chạy lại được), chạy SAU KhoKgLit_20261210.sql.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -b -i database\BoLoGiaNhap_20261210.sql   (-b: dừng ngay khi một mục lỗi)
-- Chủ quán duyệt 10/12/2026 (03-Web-Admin/docs/quy-trinh-kho-nguyen-lieu.md Q5, mục 3.2, 3.8; Đợt 4 — Đ4-1):
--   quán hết hàng mới nhập → kho KHÔNG quản lý theo lô, kể cả trong CSDL. Mỗi nguyên liệu: Trong kho (SoLuongTon),
--   ngày hết hạn (HanSuDung), giá 1 đơn vị (DonGiaNhap, bình quân khi nhập thêm lúc còn hàng). Mỗi dòng lịch sử kho lưu
--   số tiền của nó (ThanhTien ≥ 0, tính lúc ghi) để báo cáo tiền nguyên liệu và lãi gộp.
-- Đồng bộ: Data/Entities.cs + AppDbContext, KhoService (nhập: hạn sớm hơn + giá bình quân; xuất hủy), TonDungDuoc,
-- DonHangService.HoanKho, BaoCaoController, DTO + openapi.yaml, web trang Kho / Tổng quan.
--
-- 1. Thêm cột NguyenLieu.HanSuDung, NguyenLieu.DonGiaNhap, LichSuKho.ThanhTien (+ CHECK ≥ 0).
-- 2. Chuyển dữ liệu: HanSuDung = hạn sớm nhất của các lô còn hàng (lô không hạn bỏ qua; toàn lô không hạn → NULL).
--    Trước khi đổi kiểm Trong kho = tổng các lô (lệch → dừng, không đổi gì). Rồi xóa FK + cột LichSuKho.MaLo, bảng LoNguyenLieu.
-- 3. IX_LichSuKho_Loai_ThoiGian thêm ThanhTien vào INCLUDE (báo cáo cộng tiền theo loại + thời gian).
-- 4. sp_BatDauPhaVaTruKho trừ thẳng NguyenLieu (quá hạn → coi như 0), ghi ThanhTien.
-- ============================================================================
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

-- ---------------------------------------------------------------- 1. Cột mới
IF COL_LENGTH('NguyenLieu', 'HanSuDung') IS NULL
    ALTER TABLE NguyenLieu ADD HanSuDung DATE NULL;
IF COL_LENGTH('NguyenLieu', 'DonGiaNhap') IS NULL
    ALTER TABLE NguyenLieu ADD DonGiaNhap DECIMAL(14, 2) NULL;
IF COL_LENGTH('LichSuKho', 'ThanhTien') IS NULL
    ALTER TABLE LichSuKho ADD ThanhTien DECIMAL(16, 2) NULL;
GO
IF OBJECT_ID('CK_NguyenLieu_DonGiaNhap') IS NULL
    ALTER TABLE NguyenLieu ADD CONSTRAINT CK_NguyenLieu_DonGiaNhap CHECK (DonGiaNhap >= 0);
IF OBJECT_ID('CK_LichSuKho_ThanhTien') IS NULL
    ALTER TABLE LichSuKho ADD CONSTRAINT CK_LichSuKho_ThanhTien CHECK (ThanhTien >= 0);
GO

-- ---------------------------------------------------------------- 2. Hạn từ lô → nguyên liệu, rồi bỏ lô
IF OBJECT_ID('LoNguyenLieu') IS NOT NULL
BEGIN
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM NguyenLieu nl WITH (UPDLOCK, HOLDLOCK)
               WHERE nl.SoLuongTon <> ISNULL((SELECT SUM(lo.SoLuongCon) FROM LoNguyenLieu lo WHERE lo.MaNguyenLieu = nl.MaNguyenLieu), 0))
        THROW 50000, N'Trong kho lệch tổng các lô — đối soát trước khi bỏ lô', 1;

    EXEC sp_executesql N'
        UPDATE nl SET nl.HanSuDung = (SELECT MIN(lo.HanSuDung) FROM LoNguyenLieu lo
                                      WHERE lo.MaNguyenLieu = nl.MaNguyenLieu AND lo.SoLuongCon > 0)
        FROM NguyenLieu nl;';

    IF OBJECT_ID('FK_LichSuKho_Lo') IS NOT NULL ALTER TABLE LichSuKho DROP CONSTRAINT FK_LichSuKho_Lo;
    IF COL_LENGTH('LichSuKho', 'MaLo') IS NOT NULL ALTER TABLE LichSuKho DROP COLUMN MaLo;
    DROP TABLE LoNguyenLieu;

    COMMIT TRANSACTION;
    PRINT N'Đã bỏ lô: hạn sử dụng chuyển vào nguyên liệu';
END
GO

-- ---------------------------------------------------------------- 3. Index báo cáo tiền
IF NOT EXISTS (SELECT 1 FROM sys.index_columns ic
               JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE i.name = 'IX_LichSuKho_Loai_ThoiGian' AND c.name = 'ThanhTien')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_Loai_ThoiGian') DROP INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho;
    CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian)
        INCLUDE (MaNguyenLieu, SoLuongThayDoi, ThanhTien);
END
GO

-- ---------------------------------------------------------------- 4. Thủ tục trừ kho khi bắt đầu pha (không lô)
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
            DECLARE @CanTru TABLE (MaNguyenLieu INT PRIMARY KEY, SoLuong DECIMAL(12, 3));

            -- Công thức ghi theo đơn vị công thức (gam / ml); kho theo đơn vị kho (kg / lít) → chia hệ số (quy trình kho 3.10)
            INSERT INTO @CanTru (MaNguyenLieu, SoLuong)
            SELECT x.MaNguyenLieu, CAST(SUM(x.SoLuong) / MAX(nl.HeSoCongThuc) AS DECIMAL(12, 3))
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
            INNER JOIN NguyenLieu nl ON nl.MaNguyenLieu = x.MaNguyenLieu
            GROUP BY x.MaNguyenLieu;

            -- Khóa các nguyên liệu cần trừ (UPDLOCK, HOLDLOCK) để hai đơn bắt đầu pha cùng lúc phải xếp hàng — đơn sau thấy
            -- số còn lại sau khi đơn trước đã trừ. Không có lô (BoLoGiaNhap_20261210): mỗi nguyên liệu một số Trong kho,
            -- một ngày hết hạn; quá hạn (HanSuDung < hôm nay) thì coi như còn 0.
            DECLARE @HomNay DATE = CAST(@Now AS DATE);
            DECLARE @Ton TABLE (MaNguyenLieu INT PRIMARY KEY, DungDuoc DECIMAL(12, 3) NOT NULL, DonGiaNhap DECIMAL(14, 2) NULL);

            INSERT INTO @Ton (MaNguyenLieu, DungDuoc, DonGiaNhap)
            SELECT nl.MaNguyenLieu,
                   CASE WHEN nl.HanSuDung < @HomNay THEN 0 ELSE nl.SoLuongTon END,
                   nl.DonGiaNhap
            FROM NguyenLieu nl WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN @CanTru c ON c.MaNguyenLieu = nl.MaNguyenLieu;

            -- Thiếu (hoặc quá hạn) dù một loại → hủy cả lần pha (tồn không bao giờ âm)
            IF EXISTS (SELECT 1 FROM @CanTru c LEFT JOIN @Ton t ON t.MaNguyenLieu = c.MaNguyenLieu
                       WHERE c.SoLuong > ISNULL(t.DungDuoc, 0))
                THROW 50001, N'Không đủ nguyên liệu để pha chế đơn này', 1;   -- API trả 422 HET_NGUYEN_LIEU kèm từng nguyên liệu thiếu

            UPDATE nl
            SET nl.SoLuongTon = nl.SoLuongTon - c.SoLuong
            FROM NguyenLieu nl
            INNER JOIN @CanTru c ON c.MaNguyenLieu = nl.MaNguyenLieu;

            -- Một dòng lịch sử cho mỗi nguyên liệu; ThanhTien = số trừ × giá 1 đơn vị lúc trừ (NULL: chưa có giá)
            INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, ThanhTien)
            SELECT c.MaNguyenLieu, @MaDonHang, NULL, N'TieuHaoTheoDon', -c.SoLuong, @Now,
                   CONCAT(N'Tự động trừ kho khi bắt đầu pha đơn hàng #', @MaDonHang),
                   CAST(ROUND(c.SoLuong * t.DonGiaNhap, 2) AS DECIMAL(16, 2))
            FROM @CanTru c
            INNER JOIN @Ton t ON t.MaNguyenLieu = c.MaNguyenLieu;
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
