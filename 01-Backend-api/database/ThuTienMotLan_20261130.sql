-- ============================================================================
-- THU TIỀN CHỈ MỘT LẦN (30/11/2026, việc 5C.1)
-- Chạy cho CSDL đang có (DB tạo mới từ QuanCaPheDB.sql đã có sẵn). Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\ThuTienMotLan_20261130.sql
--
-- Vì sao: thủ tục cũ kiểm tra PENDING rồi mới UPDATE (hai bước rời) → hai người bấm thu tiền cùng lúc đều qua bước
-- kiểm tra, đơn bị trừ kho 2 lần; API còn lưu hình thức thanh toán TRƯỚC khi gọi thủ tục nên lần bị từ chối vẫn ghi đè.
-- Sửa: một câu UPDATE ... WHERE TrangThaiThanhToan = 'PENDING' (kiểm tra + ghi cùng lúc, có khóa dòng) + kiểm tra
-- @@ROWCOUNT; hình thức thanh toán truyền vào thủ tục (@PhuongThucThanhToan) và ghi cùng lúc chuyển PAID.
-- Chạy SAU GioVietNam_20261128.sql. Backend bản mới gọi thủ tục với 3 tham số → chạy script này trước khi chạy backend mới.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Chặn chạy nhầm CSDL (quên -d → thường là master)
IF OBJECT_ID('dbo.DonHang') IS NULL OR OBJECT_ID('dbo.LichSuKho') IS NULL
BEGIN
    RAISERROR(N'Không thấy bảng DonHang / LichSuKho — chạy script với -d <tên CSDL quán>.', 16, 1);
    SET NOEXEC ON;   -- bỏ qua mọi lệnh phía sau
END
GO

CREATE OR ALTER PROCEDURE sp_ThanhToanVaTruKho
    @MaDonHang INT,
    @MaNguoiThu INT = NULL,                -- Người bấm thu tiền (API truyền người đang đăng nhập)
    @PhuongThucThanhToan VARCHAR(20)       -- Hình thức thực thu: 'CASH' | 'QR_TRANSFER' (ghi cùng lúc chuyển PAID)
AS
BEGIN
    SET NOCOUNT ON;
    -- Giờ Việt Nam (UTC+7), không phụ thuộc múi giờ của máy chủ SQL
    DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
    BEGIN TRANSACTION;

    BEGIN TRY
        -- 1. Chuyển PAID CÓ ĐIỀU KIỆN (chỉ đơn còn PENDING), ghi hình thức + giờ + người thu tiền.
        --    Hai lần thu cùng lúc: lần sau chờ khóa dòng của lần trước rồi thấy đơn đã PAID → 0 dòng → báo lỗi,
        --    không trừ kho lần hai, không ghi đè hình thức thanh toán.
        UPDATE DonHang
        SET TrangThaiThanhToan = 'PAID',
            PhuongThucThanhToan = @PhuongThucThanhToan,
            ThoiGianThanhToan = @Now,
            MaNguoiThu = @MaNguoiThu
        WHERE MaDonHang = @MaDonHang AND TrangThaiThanhToan = 'PENDING';

        IF @@ROWCOUNT = 0
        BEGIN
            RAISERROR(N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- 2. Bảng tạm gom định mức nguyên liệu cần trừ
        DECLARE @NguyenLieuTieuHao TABLE (
            MaNguyenLieu INT,
            TongLuongTieuHao DECIMAL(12, 2)
        );

        -- Gom định mức món gốc (kèm topping mặc định)
        INSERT INTO @NguyenLieuTieuHao (MaNguyenLieu, TongLuongTieuHao)
        SELECT
            ctm.MaNguyenLieu,
            SUM(ctm.LuongSuDung * ctd.SoLuong)
        FROM ChiTietDonHang ctd
        INNER JOIN CongThucMon ctm ON ctd.MaChiTietMon = ctm.MaChiTietMon
        WHERE ctd.MaDonHang = @MaDonHang
        GROUP BY ctm.MaNguyenLieu;

        -- Gom định mức Topping gọi thêm
        INSERT INTO @NguyenLieuTieuHao (MaNguyenLieu, TongLuongTieuHao)
        SELECT
            ctm.MaNguyenLieu,
            SUM(ctm.LuongSuDung * ctd.SoLuong)
        FROM ChiTietDonHang ctd
        INNER JOIN ChiTietDonHang_Topping ctt ON ctd.MaChiTietDon = ctt.MaChiTietDon
        INNER JOIN CongThucMon ctm ON ctt.MaTopping = ctm.MaTopping
        WHERE ctd.MaDonHang = @MaDonHang
        GROUP BY ctm.MaNguyenLieu;

        -- 3. Ghi nhận nhật ký trừ kho vào LichSuKho
        INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu)
        SELECT
            MaNguyenLieu,
            @MaDonHang,
            NULL,
            N'TieuHaoTheoDon',
            -SUM(TongLuongTieuHao),
            @Now,
            CONCAT(N'Tự động trừ kho theo đơn hàng #', @MaDonHang)
        FROM @NguyenLieuTieuHao
        GROUP BY MaNguyenLieu;

        -- 4. Trừ số lượng tồn thực tế trong bảng NguyenLieu
        UPDATE nl
        SET nl.SoLuongTon = nl.SoLuongTon - th.TongTru
        FROM NguyenLieu nl
        INNER JOIN (
            SELECT MaNguyenLieu, SUM(TongLuongTieuHao) AS TongTru
            FROM @NguyenLieuTieuHao
            GROUP BY MaNguyenLieu
        ) th ON nl.MaNguyenLieu = th.MaNguyenLieu;

        COMMIT TRANSACTION;
        PRINT N'Thanh toán thành công và đã tự động trừ kho!';
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        RAISERROR(@ErrorMessage, 16, 1);
    END CATCH
END;
GO

PRINT N'  sp_ThanhToanVaTruKho: chuyển PAID có điều kiện, nhận @PhuongThucThanhToan';
GO
SET NOEXEC OFF;
GO
