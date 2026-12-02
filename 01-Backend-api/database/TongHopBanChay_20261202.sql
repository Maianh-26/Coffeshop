-- ============================================================================
-- TỔNG HỢP MÓN / TOPPING BÁN CHẠY THEO NGÀY (kế hoạch 03-Web-Admin/docs/ke-hoach-toi-uu-du-lieu-lon.md, Q-13) — patch cho
-- QuanCaPheDB ĐÃ TẠO, chạy SAU TruKhoLucPha_20261130.sql (script này định nghĩa lại sp_ThanhToan; chạy lại TruKhoLucPha thì
-- phải chạy lại script này).
--   sqlcmd -S . -E -C -I -f 65001 -i database\TongHopBanChay_20261202.sql
-- Đồng bộ tương ứng: database/QuanCaPheDB.sql (DB tạo mới đã có sẵn).
--
-- Vì sao: báo cáo món / topping bán chạy khoảng dài phải cộng lại hàng triệu dòng chi tiết đơn mỗi lần mở (1 năm ~1–2 s mỗi API).
-- Hai bảng dưới giữ sẵn tổng theo NGÀY THU TIỀN; sp_ThanhToan cộng dồn đơn vừa thu trong CÙNG transaction → không lệch được.
-- Chỉ sp_ThanhToan đặt giờ thu tiền; đơn đã thu không sửa món được (DonHangService.SuaMon) và tiền hoàn trừ ở ngày hoàn (luật Q7)
-- → số của một ngày đã thu không đổi về sau. KHÔNG dùng indexed view nối ChiTietDonHang (đã thử 01/12: thu tiền 7–30 s).
--
-- Chạy lại script = DỰNG LẠI hai bảng từ dữ liệu gốc (dùng khi đối soát lệch, hoặc sau khi chép / sinh dữ liệu thẳng vào bảng gốc).
-- Lúc dựng lại thu tiền phải chờ (khóa DonHang) → chạy ngoài giờ bán. Đối soát: 03-Web-Admin/tests/du-lieu-mau/doi-soat-bao-cao.sql.
-- ============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
GO
USE QuanCaPheDB;
GO

-- Chưa có Module 5 (sp_BatDauPhaVaTruKho) → sp_ThanhToan dưới đây sai luật kho của DB này: dừng
IF OBJECT_ID('sp_BatDauPhaVaTruKho') IS NULL
BEGIN
    RAISERROR (N'Chưa chạy TruKhoLucPha_20261130.sql — dừng.', 16, 1);
    SET NOEXEC ON;
END;
GO

-- ---------------------------------------------------------------------------- Bảng tổng hợp
-- Một dòng / (ngày thu tiền, món). DoanhThu = Σ đơn giá bán × số lượng; TienTopping = Σ giá topping của ly × số lượng.
IF OBJECT_ID('BC_MonNgay') IS NULL
    CREATE TABLE BC_MonNgay (
        Ngay DATE NOT NULL,
        MaTenMon INT NOT NULL,
        SoLuong INT NOT NULL,
        DoanhThu DECIMAL(18, 0) NOT NULL,
        TienTopping DECIMAL(18, 0) NOT NULL,
        CONSTRAINT PK_BC_MonNgay PRIMARY KEY (Ngay, MaTenMon)
    );
-- Một dòng / (ngày thu tiền, topping). SoLuong = số ly có gọi topping, DoanhThu = Σ giá topping × số ly.
IF OBJECT_ID('BC_ToppingNgay') IS NULL
    CREATE TABLE BC_ToppingNgay (
        Ngay DATE NOT NULL,
        MaTopping INT NOT NULL,
        SoLuong INT NOT NULL,
        DoanhThu DECIMAL(18, 0) NOT NULL,
        CONSTRAINT PK_BC_ToppingNgay PRIMARY KEY (Ngay, MaTopping)
    );
GO

-- ---------------------------------------------------------------------------- Thu tiền + cộng dồn bảng tổng hợp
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
    DECLARE @Ngay DATE = CAST(@Now AS DATE);

    BEGIN TRANSACTION;

    -- Chuyển PAID CÓ ĐIỀU KIỆN (chỉ đơn còn PENDING) trong một câu: hai lần thu cùng lúc → lần sau chờ khóa dòng
    -- của lần trước rồi thấy đơn đã PAID → 0 dòng → báo lỗi, không ghi đè hình thức thanh toán.
    UPDATE DonHang
    SET TrangThaiThanhToan = 'PAID',
        PhuongThucThanhToan = @PhuongThucThanhToan,
        ThoiGianThanhToan = @Now,
        MaNguoiThu = @MaNguoiThu
    WHERE MaDonHang = @MaDonHang AND TrangThaiThanhToan = 'PENDING';

    IF @@ROWCOUNT = 0
        THROW 50000, N'Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó.', 1;  -- câu cho người dùng (API trả 409); XACT_ABORT rollback

    -- Tổng của RIÊNG đơn này (tìm theo IX_ChiTietDonHang_MaDonHang). Khóa chính của biến bảng → cập nhật bảng tổng hợp
    -- theo thứ tự mã tăng dần ở mọi lần thu → hai lần thu cùng lúc không khóa chéo nhau.
    DECLARE @Mon TABLE (MaTenMon INT PRIMARY KEY, SoLuong INT, DoanhThu DECIMAL(18, 0), TienTopping DECIMAL(18, 0));
    INSERT @Mon (MaTenMon, SoLuong, DoanhThu, TienTopping)
    SELECT cm.MaTenMon, SUM(ct.SoLuong), SUM(ct.DonGiaBan * ct.SoLuong), SUM(ISNULL(tp.Tien, 0) * ct.SoLuong)
    FROM ChiTietDonHang ct
    JOIN ChiTietMon cm ON cm.MaChiTietMon = ct.MaChiTietMon
    OUTER APPLY (SELECT SUM(t.DonGiaTopping) AS Tien FROM ChiTietDonHang_Topping t WHERE t.MaChiTietDon = ct.MaChiTietDon) tp
    WHERE ct.MaDonHang = @MaDonHang
    GROUP BY cm.MaTenMon;

    DECLARE @Topping TABLE (MaTopping INT PRIMARY KEY, SoLuong INT, DoanhThu DECIMAL(18, 0));
    INSERT @Topping (MaTopping, SoLuong, DoanhThu)
    SELECT t.MaTopping, SUM(ct.SoLuong), SUM(t.DonGiaTopping * ct.SoLuong)
    FROM ChiTietDonHang ct
    JOIN ChiTietDonHang_Topping t ON t.MaChiTietDon = ct.MaChiTietDon
    WHERE ct.MaDonHang = @MaDonHang
    GROUP BY t.MaTopping;

    -- Tạo dòng còn thiếu của hôm nay (UPDLOCK + HOLDLOCK: hai lần thu cùng món mới chỉ một lần tạo), rồi cộng dồn
    INSERT BC_MonNgay (Ngay, MaTenMon, SoLuong, DoanhThu, TienTopping)
    SELECT @Ngay, m.MaTenMon, 0, 0, 0 FROM @Mon m
    WHERE NOT EXISTS (SELECT 1 FROM BC_MonNgay b WITH (UPDLOCK, HOLDLOCK) WHERE b.Ngay = @Ngay AND b.MaTenMon = m.MaTenMon);
    UPDATE b
    SET SoLuong = b.SoLuong + m.SoLuong, DoanhThu = b.DoanhThu + m.DoanhThu, TienTopping = b.TienTopping + m.TienTopping
    FROM BC_MonNgay b JOIN @Mon m ON b.Ngay = @Ngay AND b.MaTenMon = m.MaTenMon;

    INSERT BC_ToppingNgay (Ngay, MaTopping, SoLuong, DoanhThu)
    SELECT @Ngay, t.MaTopping, 0, 0 FROM @Topping t
    WHERE NOT EXISTS (SELECT 1 FROM BC_ToppingNgay b WITH (UPDLOCK, HOLDLOCK) WHERE b.Ngay = @Ngay AND b.MaTopping = t.MaTopping);
    UPDATE b
    SET SoLuong = b.SoLuong + t.SoLuong, DoanhThu = b.DoanhThu + t.DoanhThu
    FROM BC_ToppingNgay b JOIN @Topping t ON b.Ngay = @Ngay AND b.MaTopping = t.MaTopping;

    COMMIT TRANSACTION;
END;
GO

-- ---------------------------------------------------------------------------- Dựng (lại) từ dữ liệu gốc
-- Câu đầu tiên khóa DonHang (TABLOCK, HOLDLOCK) tới hết transaction: lần thu đang dở chạy xong trước, lần thu mới chờ tới khi
-- dựng xong → không sót, không cộng trùng đơn nào. Tính vào bảng tạm trước rồi mới ghi hai bảng tổng hợp (không khóa chéo với thu tiền).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

SELECT CAST(d.ThoiGianThanhToan AS DATE) AS Ngay, cm.MaTenMon,
       SUM(ct.SoLuong) AS SoLuong, SUM(ct.DonGiaBan * ct.SoLuong) AS DoanhThu, SUM(ISNULL(tp.Tien, 0) * ct.SoLuong) AS TienTopping
INTO #Mon
FROM DonHang d WITH (TABLOCK, HOLDLOCK)
JOIN ChiTietDonHang ct ON ct.MaDonHang = d.MaDonHang
JOIN ChiTietMon cm ON cm.MaChiTietMon = ct.MaChiTietMon
LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS Tien FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) tp
       ON tp.MaChiTietDon = ct.MaChiTietDon
WHERE d.ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(d.ThoiGianThanhToan AS DATE), cm.MaTenMon;

SELECT CAST(d.ThoiGianThanhToan AS DATE) AS Ngay, t.MaTopping,
       SUM(ct.SoLuong) AS SoLuong, SUM(t.DonGiaTopping * ct.SoLuong) AS DoanhThu
INTO #Topping
FROM DonHang d
JOIN ChiTietDonHang ct ON ct.MaDonHang = d.MaDonHang
JOIN ChiTietDonHang_Topping t ON t.MaChiTietDon = ct.MaChiTietDon
WHERE d.ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(d.ThoiGianThanhToan AS DATE), t.MaTopping;

DELETE BC_MonNgay;
INSERT BC_MonNgay (Ngay, MaTenMon, SoLuong, DoanhThu, TienTopping)
SELECT Ngay, MaTenMon, SoLuong, DoanhThu, TienTopping FROM #Mon;
DELETE BC_ToppingNgay;
INSERT BC_ToppingNgay (Ngay, MaTopping, SoLuong, DoanhThu)
SELECT Ngay, MaTopping, SoLuong, DoanhThu FROM #Topping;

COMMIT TRANSACTION;
DECLARE @SoMon INT = (SELECT COUNT(*) FROM #Mon), @SoTopping INT = (SELECT COUNT(*) FROM #Topping);
DROP TABLE #Mon, #Topping;
PRINT CONCAT(N'  Dựng lại BC_MonNgay: ', @SoMon, N' dòng, BC_ToppingNgay: ', @SoTopping, N' dòng');
GO

SET NOEXEC OFF;
GO
PRINT N'Đã áp dụng TongHopBanChay_20261202.sql';
GO
