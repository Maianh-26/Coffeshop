-- ============================================================================
-- GẮN KHO CHO BÁNH VÀ TOPPING (chủ quán chốt 07/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\GanKhoBanhTopping_20261207.sql
-- Đồng bộ tương ứng: Controllers/MonController.cs, Controllers/ToppingController.cs, Common/Mapping.cs (DuNguyenLieu),
-- Services/TonDungDuoc.cs, Data/SeedData.cs.
--
-- Từ nay món / topping CHƯA gắn kho (không có dòng CongThucMon) thì KHÔNG bán được (tablet hiện hết, đặt → 422).
-- 1. Món bán sẵn (bánh, danh mục BAN_SAN): mỗi size đang bán chưa gắn kho → gắn nguyên liệu cùng tên (không phân biệt
--    hoa thường), định lượng 1 (1 món = 1 cái). Chưa có nguyên liệu cùng tên → tạo mới (đơn vị "cái", tồn 0).
-- 2. Topping (hàng nhập sẵn, thêm theo định lượng cố định): topping chưa gắn kho → gắn nguyên liệu cùng tên, định lượng 1;
--    chưa có → tạo mới (đơn vị "phần") kèm tồn ban đầu @TonBanDauTopping phần (một lô hạn @SoNgayHanTopping ngày + dòng
--    lịch sử "Nhập hàng"). Đặt @TonBanDauTopping = 0 nếu muốn tự nhập kho sau (topping sẽ hết trên tablet tới khi nhập).
--    Chủ quán sửa định lượng / đổi nguyên liệu ở trang Món → tab Topping → Công thức.
-- Chạy lại nhiều lần không hỏng (chỉ xử lý món / topping chưa gắn kho). SAO LƯU CSDL TRƯỚC KHI CHẠY.
-- SAU script này chạy tiếp PhanLoaiKho_20261207.sql (phân loại hàng bán sẵn, đổi topping từ "phần" sang gam / ml).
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

DECLARE @TonBanDauTopping DECIMAL(12, 2) = 100;   -- dữ liệu demo — 0 = không tạo tồn
DECLARE @SoNgayHanTopping INT = 30;
DECLARE @Bay DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());

BEGIN TRAN;

-- ---------------------------------------------------------------- 1. Bánh
DECLARE @Banh TABLE (MaChiTietMon INT PRIMARY KEY, TenMon NVARCHAR(100));
INSERT INTO @Banh (MaChiTietMon, TenMon)
SELECT ctm.MaChiTietMon, m.TenMon
FROM ChiTietMon ctm
JOIN TenMon m ON m.MaTenMon = ctm.MaTenMon
JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
WHERE d.KieuMon = N'BAN_SAN' AND ctm.DangApDung = 1
  AND NOT EXISTS (SELECT 1 FROM CongThucMon c WHERE c.MaChiTietMon = ctm.MaChiTietMon);

INSERT INTO NguyenLieu (TenNguyenLieu, DonViTinh, SoLuongTon, MucCanhBaoToiThieu, DangSuDung)
SELECT DISTINCT b.TenMon, N'cái', 0, 5, 1
FROM @Banh b
WHERE NOT EXISTS (SELECT 1 FROM NguyenLieu nl WHERE nl.DangSuDung = 1
                  AND nl.TenNguyenLieu COLLATE Vietnamese_CI_AS = b.TenMon COLLATE Vietnamese_CI_AS);
PRINT N'Bánh: tạo ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' nguyên liệu mới (tồn 0).';

INSERT INTO CongThucMon (MaChiTietMon, MaTopping, MaNguyenLieu, LuongSuDung)
SELECT b.MaChiTietMon, NULL,
       (SELECT MIN(nl.MaNguyenLieu) FROM NguyenLieu nl WHERE nl.DangSuDung = 1
        AND nl.TenNguyenLieu COLLATE Vietnamese_CI_AS = b.TenMon COLLATE Vietnamese_CI_AS),
       1
FROM @Banh b;
PRINT N'Bánh: gắn kho ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' món.';

-- ---------------------------------------------------------------- 2. Topping
DECLARE @Tp TABLE (MaTopping INT PRIMARY KEY, TenTopping NVARCHAR(100));
INSERT INTO @Tp (MaTopping, TenTopping)
SELECT t.MaTopping, t.TenTopping FROM Topping t
WHERE NOT EXISTS (SELECT 1 FROM CongThucMon c WHERE c.MaTopping = t.MaTopping);

DECLARE @NlMoi TABLE (MaNguyenLieu INT PRIMARY KEY);
INSERT INTO NguyenLieu (TenNguyenLieu, DonViTinh, SoLuongTon, MucCanhBaoToiThieu, DangSuDung)
OUTPUT inserted.MaNguyenLieu INTO @NlMoi
SELECT DISTINCT tp.TenTopping, N'phần', @TonBanDauTopping, 10, 1
FROM @Tp tp
WHERE NOT EXISTS (SELECT 1 FROM NguyenLieu nl WHERE nl.DangSuDung = 1
                  AND nl.TenNguyenLieu COLLATE Vietnamese_CI_AS = tp.TenTopping COLLATE Vietnamese_CI_AS);
PRINT N'Topping: tạo ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' nguyên liệu mới.';

-- Tồn ban đầu của nguyên liệu mới = một lô có hạn + một dòng lịch sử (giữ luật tồn = tổng lô = tổng lịch sử)
IF @TonBanDauTopping > 0
BEGIN
    DECLARE @LoMoi TABLE (MaLo INT, MaNguyenLieu INT);
    INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
    OUTPUT inserted.MaLo, inserted.MaNguyenLieu INTO @LoMoi
    SELECT n.MaNguyenLieu, @Bay, DATEADD(DAY, @SoNgayHanTopping, CAST(@Bay AS DATE)), @TonBanDauTopping, @TonBanDauTopping,
           N'Tồn kho ban đầu'
    FROM @NlMoi n;

    INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
    SELECT l.MaNguyenLieu, NULL, NULL, N'NhapHang', @TonBanDauTopping, @Bay, N'Tồn kho ban đầu', l.MaLo
    FROM @LoMoi l;
END

INSERT INTO CongThucMon (MaChiTietMon, MaTopping, MaNguyenLieu, LuongSuDung)
SELECT NULL, tp.MaTopping,
       (SELECT MIN(nl.MaNguyenLieu) FROM NguyenLieu nl WHERE nl.DangSuDung = 1
        AND nl.TenNguyenLieu COLLATE Vietnamese_CI_AS = tp.TenTopping COLLATE Vietnamese_CI_AS),
       1
FROM @Tp tp;
PRINT N'Topping: gắn kho ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' topping.';

COMMIT;
GO

-- ---------------------------------------------------------------- Kiểm tra
PRINT N'Món / topping đang bán còn chưa gắn kho (phải rỗng):';
SELECT N'Món' AS Loai, m.TenMon AS Ten, ctm.MaKichThuoc
FROM ChiTietMon ctm JOIN TenMon m ON m.MaTenMon = ctm.MaTenMon
WHERE m.NgungBan = 0 AND ctm.DangApDung = 1 AND NOT EXISTS (SELECT 1 FROM CongThucMon c WHERE c.MaChiTietMon = ctm.MaChiTietMon)
UNION ALL
SELECT N'Topping', t.TenTopping, NULL FROM Topping t
WHERE t.NgungBan = 0 AND NOT EXISTS (SELECT 1 FROM CongThucMon c WHERE c.MaTopping = t.MaTopping);

PRINT N'Đối soát tồn = tổng lô (phải rỗng):';
SELECT nl.MaNguyenLieu, nl.TenNguyenLieu, nl.SoLuongTon, ISNULL(SUM(lo.SoLuongCon), 0) AS TongLo
FROM NguyenLieu nl LEFT JOIN LoNguyenLieu lo ON lo.MaNguyenLieu = nl.MaNguyenLieu
GROUP BY nl.MaNguyenLieu, nl.TenNguyenLieu, nl.SoLuongTon
HAVING nl.SoLuongTon <> ISNULL(SUM(lo.SoLuongCon), 0);
GO
