-- ============================================================================
-- KHO THEO KG / LÍT (10/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO (chạy lại được).
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -b -i database\KhoKgLit_20261210.sql   (-b: dừng ngay khi một mục lỗi)
-- Chủ quán duyệt 10/12/2026 (03-Web-Admin/docs/quy-trinh-kho-nguyen-lieu.md mục 3.10, Đợt 3 — Đ3-1, Đ3-2):
--   kho lưu và hiện cùng một đơn vị (kg · lít · cái · quả); công thức món / topping vẫn ghi gam / ml;
--   lượng trừ kho = lượng công thức × số ly ÷ hệ số (kg, lít → 1000; còn lại → 1).
-- Đồng bộ: Data/Entities.cs + AppDbContext (HeSoCongThuc, DonViCongThuc chỉ đọc), Services/TonDungDuoc.cs,
-- KhoController (danh sách đơn vị), DTO + openapi.yaml (donViCongThuc, 3 chữ số lẻ), web trang Kho / RecipeEditor.
--
-- 1. Cột số lượng kho: DECIMAL(12,2) → DECIMAL(12,3) (1 gam = 0,001 kg ghi chính xác). Gỡ tạm index / ràng buộc /
--    mặc định đang gắn với các cột (SQL Server không cho đổi kiểu khi còn) rồi tạo lại y như cũ.
-- 2. Dữ liệu: gam / gram → kg, ml → lít; tồn, mức cảnh báo, lần nhập, lịch sử chia 1000 (dữ liệu 10/12/2026 toàn số
--    nguyên gam / ml → không làm tròn). Kể cả nguyên liệu đã xóa (để lịch sử khớp).
-- 3. CK_NguyenLieu_DonViTinh: chỉ kg · lít · cái · quả.
-- 4. Cột tính NguyenLieu.HeSoCongThuc, NguyenLieu.DonViCongThuc.
-- 5. sp_BatDauPhaVaTruKho chia lượng công thức cho hệ số.
-- ============================================================================
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

-- ---------------------------------------------------------------- 1. Kiểu cột (chỉ khi còn scale 2)
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('NguyenLieu') AND name = 'SoLuongTon' AND scale = 2)
BEGIN
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoNguyenLieu_ConHang') DROP INDEX IX_LoNguyenLieu_ConHang ON LoNguyenLieu;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_Loai_ThoiGian') DROP INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho;
    IF OBJECT_ID('CK_NguyenLieu_SoLuongTon') IS NOT NULL ALTER TABLE NguyenLieu DROP CONSTRAINT CK_NguyenLieu_SoLuongTon;
    IF OBJECT_ID('CK_LoNguyenLieu_SoLuong') IS NOT NULL ALTER TABLE LoNguyenLieu DROP CONSTRAINT CK_LoNguyenLieu_SoLuong;

    -- Mặc định của SoLuongTon / MucCanhBaoToiThieu (tên do hệ thống đặt)
    DECLARE @sql NVARCHAR(MAX) = N'';
    SELECT @sql += N'ALTER TABLE NguyenLieu DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID('NguyenLieu') AND c.name IN ('SoLuongTon', 'MucCanhBaoToiThieu');
    EXEC sp_executesql @sql;

    ALTER TABLE NguyenLieu ALTER COLUMN SoLuongTon DECIMAL(12, 3) NOT NULL;
    ALTER TABLE NguyenLieu ALTER COLUMN MucCanhBaoToiThieu DECIMAL(12, 3) NOT NULL;
    ALTER TABLE LoNguyenLieu ALTER COLUMN SoLuongNhap DECIMAL(12, 3) NOT NULL;
    ALTER TABLE LoNguyenLieu ALTER COLUMN SoLuongCon DECIMAL(12, 3) NOT NULL;
    ALTER TABLE LichSuKho ALTER COLUMN SoLuongThayDoi DECIMAL(12, 3) NOT NULL;

    ALTER TABLE NguyenLieu ADD CONSTRAINT DF_NguyenLieu_SoLuongTon DEFAULT ((0)) FOR SoLuongTon;
    ALTER TABLE NguyenLieu ADD CONSTRAINT DF_NguyenLieu_MucCanhBao DEFAULT ((10)) FOR MucCanhBaoToiThieu;
    ALTER TABLE NguyenLieu ADD CONSTRAINT CK_NguyenLieu_SoLuongTon CHECK (SoLuongTon >= 0);
    ALTER TABLE LoNguyenLieu ADD CONSTRAINT CK_LoNguyenLieu_SoLuong CHECK (SoLuongNhap > 0 AND SoLuongCon >= 0 AND SoLuongCon <= SoLuongNhap);

    COMMIT TRANSACTION;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoNguyenLieu_ConHang')
    CREATE NONCLUSTERED INDEX IX_LoNguyenLieu_ConHang ON LoNguyenLieu (MaNguyenLieu, HanSuDung)
        INCLUDE (SoLuongCon) WHERE SoLuongCon > 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LichSuKho_Loai_ThoiGian')
    CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian)
        INCLUDE (MaNguyenLieu, SoLuongThayDoi);
GO

-- ---------------------------------------------------------------- 2. Dữ liệu gam / ml → kg / lít (chỉ đổi phần còn đơn vị cũ)
BEGIN TRANSACTION;

DECLARE @Doi TABLE (MaNguyenLieu INT PRIMARY KEY, DonViMoi NVARCHAR(20) NOT NULL);
INSERT INTO @Doi (MaNguyenLieu, DonViMoi)
SELECT MaNguyenLieu, CASE WHEN LTRIM(RTRIM(DonViTinh)) = N'ml' THEN N'lít' ELSE N'kg' END
FROM NguyenLieu WITH (UPDLOCK, HOLDLOCK)
WHERE LTRIM(RTRIM(DonViTinh)) IN (N'gam', N'gram', N'ml');

UPDATE lo SET lo.SoLuongNhap = lo.SoLuongNhap / 1000, lo.SoLuongCon = lo.SoLuongCon / 1000
FROM LoNguyenLieu lo INNER JOIN @Doi d ON d.MaNguyenLieu = lo.MaNguyenLieu;

UPDATE ls SET ls.SoLuongThayDoi = ls.SoLuongThayDoi / 1000
FROM LichSuKho ls INNER JOIN @Doi d ON d.MaNguyenLieu = ls.MaNguyenLieu;

UPDATE nl SET nl.SoLuongTon = nl.SoLuongTon / 1000, nl.MucCanhBaoToiThieu = nl.MucCanhBaoToiThieu / 1000, nl.DonViTinh = d.DonViMoi
FROM NguyenLieu nl INNER JOIN @Doi d ON d.MaNguyenLieu = nl.MaNguyenLieu;

PRINT CONCAT(N'Đã đổi sang kg / lít: ', @@ROWCOUNT, N' nguyên liệu');
COMMIT TRANSACTION;
GO

-- ---------------------------------------------------------------- 3. Chỉ 4 đơn vị kho
IF OBJECT_ID('CK_NguyenLieu_DonViTinh') IS NULL
    ALTER TABLE NguyenLieu ADD CONSTRAINT CK_NguyenLieu_DonViTinh CHECK (DonViTinh IN (N'kg', N'lít', N'cái', N'quả'));
GO

-- ---------------------------------------------------------------- 4. Hệ số và đơn vị công thức (cột tính, không lưu)
IF COL_LENGTH('NguyenLieu', 'HeSoCongThuc') IS NULL
    ALTER TABLE NguyenLieu ADD HeSoCongThuc AS (CAST(CASE WHEN DonViTinh IN (N'kg', N'lít') THEN 1000 ELSE 1 END AS INT));
IF COL_LENGTH('NguyenLieu', 'DonViCongThuc') IS NULL
    ALTER TABLE NguyenLieu ADD DonViCongThuc AS (CAST(CASE DonViTinh WHEN N'kg' THEN N'gam' WHEN N'lít' THEN N'ml' ELSE DonViTinh END AS NVARCHAR(20)));
GO

-- ---------------------------------------------------------------- 5. Trừ kho khi bắt đầu pha: chia hệ số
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

            -- Lô còn hạn của các nguyên liệu cần trừ, khóa lại (UPDLOCK, HOLDLOCK) để hai đơn bắt đầu pha cùng lúc phải
            -- xếp hàng — đơn sau thấy số còn lại sau khi đơn trước đã trừ. Thứ tự trừ (FEFO): lô không hạn (tồn đầu kỳ)
            -- trước, rồi hạn sớm nhất, rồi lô nhập trước. Lô đã hết hạn (HanSuDung < hôm nay) không được dùng.
            DECLARE @HomNay DATE = CAST(@Now AS DATE);
            DECLARE @Lo TABLE (MaLo INT PRIMARY KEY, MaNguyenLieu INT NOT NULL, SoLuongCon DECIMAL(12, 3) NOT NULL, LuyKe DECIMAL(14, 3) NOT NULL);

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
            DECLARE @Tru TABLE (MaLo INT PRIMARY KEY, MaNguyenLieu INT NOT NULL, SoLuong DECIMAL(12, 3) NOT NULL);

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
