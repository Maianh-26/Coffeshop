-- ============================================================================
-- THU TIỀN CHỈ MỘT LẦN (30/11/2026, việc 5C.1)
-- Chạy cho CSDL đang có (DB tạo mới từ QuanCaPheDB.sql đã có sẵn). Chạy lại nhiều lần không hỏng.
--   sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i database\ThuTienMotLan_20261130.sql
--
-- Vì sao: thủ tục cũ kiểm tra PENDING rồi mới UPDATE (hai bước rời) → hai người bấm thu tiền cùng lúc đều qua bước
-- kiểm tra, đơn bị trừ kho 2 lần; API còn lưu hình thức thanh toán TRƯỚC khi gọi thủ tục nên lần bị từ chối vẫn ghi đè.
-- Sửa: một câu UPDATE ... WHERE TrangThaiThanhToan = 'PENDING' (kiểm tra + ghi cùng lúc, có khóa dòng) + kiểm tra
-- @@ROWCOUNT; hình thức thanh toán truyền vào thủ tục (@PhuongThucThanhToan) và ghi cùng lúc chuyển PAID.
-- Việc 5C.11: lỗi bắt trong thủ tục được ném lại bằng THROW (giữ số lỗi) thay vì RAISERROR — API chỉ trả câu của lỗi 50000.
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

-- Đã cài TruKhoLucPha_20261130.sql (có sp_ThanhToan, thủ tục cũ đã bị xóa) → bỏ qua, không tạo lại thủ tục cũ
IF OBJECT_ID('dbo.sp_ThanhToan', 'P') IS NOT NULL
BEGIN
    PRINT N'  Bỏ qua: CSDL đã dùng sp_ThanhToan / sp_BatDauPhaVaTruKho (TruKhoLucPha_20261130.sql)';
    SET NOEXEC ON;
END
GO

CREATE OR ALTER PROCEDURE sp_ThanhToanVaTruKho
    @MaDonHang INT,
    @MaNguoiThu INT = NULL,                -- Người bấm thu tiền (API truyền người đang đăng nhập)
    @PhuongThucThanhToan VARCHAR(20)       -- Hình thức thực thu: 'CASH' | 'QR_TRANSFER' (ghi cùng lúc chuyển PAID)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- lỗi / client hủy giữa chừng → tự rollback, không giữ khóa dòng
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
            THROW 50000, N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 1;  -- câu cho người dùng (API trả 409)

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
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        -- Ném lại nguyên lỗi (giữ số lỗi): API chỉ đưa câu của lỗi 50000 cho người dùng, lỗi SQL khác → "Lỗi hệ thống"
        THROW;
    END CATCH
END;
GO

IF OBJECTPROPERTY(OBJECT_ID('sp_ThanhToanVaTruKho'), 'ExecIsQuotedIdentOn') = 1
    PRINT N'  sp_ThanhToanVaTruKho: chuyển PAID có điều kiện, nhận @PhuongThucThanhToan, QUOTED_IDENTIFIER ON (OK)';
ELSE
    RAISERROR(N'sp_ThanhToanVaTruKho được tạo với QUOTED_IDENTIFIER OFF — chạy lại script bằng sqlcmd -I', 16, 1);
GO
SET NOEXEC OFF;
GO
