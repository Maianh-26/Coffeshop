-- ============================================================================
-- BẢNG NỐI KHUYẾN MÃI – MÓN (29/11/2026, việc 4.7)
-- Chạy cho CSDL đang có (DB tạo mới từ QuanCaPheDB.sql đã có sẵn). Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\KhuyenMaiMon_20261129.sql
--
-- Vì sao: cột TenMon.MaKhuyenMai chỉ cho mỗi món nằm trong MỘT khuyến mãi → tạo trước KM 11/11 có món A thì
-- món A bị rút khỏi KM 20/10 chưa diễn ra. Chủ quán chọn bảng nối (P2-b): một món nằm được trong nhiều khuyến mãi khác ngày.
--   1. Tạo bảng KhuyenMai_Mon (xóa khuyến mãi → tự xóa dòng nối).
--   2. Chép liên kết cũ TenMon.MaKhuyenMai sang bảng nối.
--   3. Bỏ khóa ngoại, chỉ mục và cột TenMon.MaKhuyenMai.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;   -- lỗi bất kỳ → hủy cả giao dịch (không bỏ cột khi chưa chép xong liên kết)
GO

-- Chặn chạy nhầm CSDL (quên -d → thường là master)
IF OBJECT_ID('dbo.TenMon') IS NULL OR OBJECT_ID('dbo.KhuyenMai') IS NULL
BEGIN
    RAISERROR(N'Không thấy bảng TenMon / KhuyenMai — chạy script với -d <tên CSDL quán>.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh phía sau
END
GO

-- 1. Bảng nối
IF OBJECT_ID('dbo.KhuyenMai_Mon') IS NULL
BEGIN
    CREATE TABLE KhuyenMai_Mon (
        MaKhuyenMai INT NOT NULL,
        MaTenMon INT NOT NULL,
        CONSTRAINT PK_KhuyenMai_Mon PRIMARY KEY (MaKhuyenMai, MaTenMon),
        CONSTRAINT FK_KhuyenMaiMon_KhuyenMai FOREIGN KEY (MaKhuyenMai) REFERENCES KhuyenMai(MaKhuyenMai) ON DELETE CASCADE,
        CONSTRAINT FK_KhuyenMaiMon_TenMon FOREIGN KEY (MaTenMon) REFERENCES TenMon(MaTenMon)
    );
    CREATE INDEX IX_KhuyenMaiMon_TenMon ON KhuyenMai_Mon (MaTenMon);
END
GO

-- 2 + 3. Chỉ chạy khi cột cũ còn (dùng câu lệnh động vì cột có thể đã bị bỏ ở lần chạy trước)
IF COL_LENGTH('dbo.TenMon', 'MaKhuyenMai') IS NOT NULL
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        EXEC sp_executesql N'
            INSERT INTO KhuyenMai_Mon (MaKhuyenMai, MaTenMon)
            SELECT m.MaKhuyenMai, m.MaTenMon
            FROM TenMon m
            WHERE m.MaKhuyenMai IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM KhuyenMai_Mon x WHERE x.MaKhuyenMai = m.MaKhuyenMai AND x.MaTenMon = m.MaTenMon);';

        -- Khóa ngoại và chỉ mục trên cột (tên có thể do SQL Server tự sinh) → tìm theo cột rồi bỏ
        DECLARE @sql NVARCHAR(MAX) = N'';
        SELECT @sql += N'ALTER TABLE dbo.TenMon DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
        FROM sys.foreign_keys fk
        JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
        WHERE fk.parent_object_id = OBJECT_ID('dbo.TenMon') AND c.name = 'MaKhuyenMai';

        SELECT @sql += N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.TenMon;'
        FROM sys.indexes i
        JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE i.object_id = OBJECT_ID('dbo.TenMon') AND c.name = 'MaKhuyenMai' AND i.is_primary_key = 0;

        EXEC sp_executesql @sql;
        EXEC sp_executesql N'ALTER TABLE dbo.TenMon DROP COLUMN MaKhuyenMai;';

        COMMIT TRANSACTION;
        PRINT N'Đã chuyển liên kết khuyến mãi – món sang bảng KhuyenMai_Mon và bỏ cột TenMon.MaKhuyenMai.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
ELSE
    PRINT N'Cột TenMon.MaKhuyenMai đã bỏ từ trước — không cần chuyển.';
GO

SET NOEXEC OFF;
GO
