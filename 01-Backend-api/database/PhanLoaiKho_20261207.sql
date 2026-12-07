-- ============================================================================
-- PHÂN LOẠI HÀNG TRONG KHO + ĐỊNH LƯỢNG TOPPING THEO GAM / ML (07/12/2026) — patch cho QuanCaPheDB ĐÃ TẠO.
--   sqlcmd -S . -E -C -I -f 65001 -i database\PhanLoaiKho_20261207.sql
-- Đồng bộ: Data/Entities.cs (NguyenLieu.LoaiHang, LoaiHangKhos), Services/MenuService.KiemTraCongThuc,
-- Controllers/KhoController.cs, MonController.cs, ToppingController.cs, DanhMucController.cs, openapi.yaml.
--
-- Lỗi được sửa: kho chỉ có một danh sách chung, nên ô chọn nguyên liệu khi nhập công thức đồ uống liệt kê cả bánh
-- (Bánh Tiramisu…), còn topping gắn với nguyên liệu tính theo "phần" — không biết 1 phần là bao nhiêu gam / ml.
--
-- 1. Thêm cột NguyenLieu.LoaiHang: PHA_CHE (nguyên liệu pha chế — công thức đồ uống, định lượng topping)
--    | BAN_SAN (hàng bán sẵn — gắn cho món bán sẵn, 1 món = 1 đơn vị). Mặc định PHA_CHE.
-- 2. Hàng đang gắn cho món bán sẵn → BAN_SAN; lần chạy đầu (chưa có hàng BAN_SAN nào) thêm hàng tính theo cái / chiếc / miếng
--    chưa nằm trong công thức — chạy lại không ghi đè loại chủ quán đã tự đổi ở trang Kho.
-- 3. Nguyên liệu tính theo "phần" mà topping đang dùng → đổi sang gam / ml với lượng cho 1 phần dưới đây
--    (dữ liệu demo — chủ quán sửa lại ở trang Món → tab Topping → Định lượng nếu khác). Tồn, lô, mức cảnh báo,
--    lịch sử kho của nguyên liệu đó nhân cùng hệ số để số lượng thật không đổi (100 phần × 50 g = 5000 g).
-- Chạy lại nhiều lần không hỏng. SAO LƯU CSDL TRƯỚC KHI CHẠY.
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

IF COL_LENGTH('NguyenLieu', 'LoaiHang') IS NULL
BEGIN
    ALTER TABLE NguyenLieu ADD LoaiHang VARCHAR(20) NOT NULL
        CONSTRAINT DF_NguyenLieu_LoaiHang DEFAULT ('PHA_CHE') WITH VALUES;
    PRINT N'Đã thêm cột NguyenLieu.LoaiHang.';
END
GO
IF OBJECT_ID('CK_NguyenLieu_LoaiHang', 'C') IS NULL
    ALTER TABLE NguyenLieu ADD CONSTRAINT CK_NguyenLieu_LoaiHang CHECK (LoaiHang IN ('PHA_CHE', 'BAN_SAN'));
GO

BEGIN TRAN;

-- ---------------------------------------------------------------- 2. Hàng bán sẵn
UPDATE nl SET LoaiHang = 'BAN_SAN'
FROM NguyenLieu nl
WHERE nl.LoaiHang <> 'BAN_SAN'
  AND (EXISTS (SELECT 1 FROM CongThucMon c
               JOIN ChiTietMon ctm ON ctm.MaChiTietMon = c.MaChiTietMon
               JOIN TenMon m ON m.MaTenMon = ctm.MaTenMon
               JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
               WHERE c.MaNguyenLieu = nl.MaNguyenLieu AND d.KieuMon = N'BAN_SAN')
       OR (LTRIM(RTRIM(nl.DonViTinh)) IN (N'cái', N'chiếc', N'miếng')
           AND NOT EXISTS (SELECT 1 FROM NguyenLieu b WHERE b.LoaiHang = 'BAN_SAN')))
  -- hàng đang nằm trong công thức đồ uống / topping thì giữ là nguyên liệu pha chế
  AND NOT EXISTS (SELECT 1 FROM CongThucMon c
                  LEFT JOIN ChiTietMon ctm ON ctm.MaChiTietMon = c.MaChiTietMon
                  LEFT JOIN TenMon m ON m.MaTenMon = ctm.MaTenMon
                  LEFT JOIN DanhMuc d ON d.MaDanhMuc = m.MaDanhMuc
                  WHERE c.MaNguyenLieu = nl.MaNguyenLieu AND (c.MaTopping IS NOT NULL OR d.KieuMon <> N'BAN_SAN'));
PRINT N'Hàng bán sẵn: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' mặt hàng.';

-- ---------------------------------------------------------------- 3. Topping: "phần" → gam / ml
DECLARE @Doi TABLE (MaNguyenLieu INT PRIMARY KEY, HeSo DECIMAL(12, 4) NOT NULL, Luong DECIMAL(12, 2) NOT NULL, DonVi NVARCHAR(20) NOT NULL);
INSERT INTO @Doi (MaNguyenLieu, HeSo, Luong, DonVi)
SELECT nl.MaNguyenLieu, x.Luong / c.LuongSuDung, x.Luong, x.DonVi
FROM NguyenLieu nl
JOIN CongThucMon c ON c.MaNguyenLieu = nl.MaNguyenLieu AND c.MaTopping IS NOT NULL
JOIN Topping t ON t.MaTopping = c.MaTopping
CROSS APPLY (SELECT
    CASE WHEN t.TenTopping LIKE N'Kem%' THEN 30
         WHEN t.TenTopping LIKE N'Hạt chia%' THEN 10
         WHEN t.TenTopping LIKE N'Củ năng%' THEN 30
         ELSE 50 END AS Luong,                                         -- trân châu, thạch, pudding: 50 g
    CASE WHEN t.TenTopping LIKE N'Kem%' THEN N'ml' ELSE N'gam' END AS DonVi) x
WHERE LTRIM(RTRIM(nl.DonViTinh)) = N'phần' AND c.LuongSuDung > 0
  -- chỉ nguyên liệu riêng của topping (không nằm trong công thức món nào)
  AND NOT EXISTS (SELECT 1 FROM CongThucMon c2 WHERE c2.MaNguyenLieu = nl.MaNguyenLieu AND c2.MaChiTietMon IS NOT NULL)
  AND (SELECT COUNT(*) FROM CongThucMon c3 WHERE c3.MaNguyenLieu = nl.MaNguyenLieu) = 1;

UPDATE nl SET DonViTinh = d.DonVi, SoLuongTon = nl.SoLuongTon * d.HeSo, MucCanhBaoToiThieu = nl.MucCanhBaoToiThieu * d.HeSo,
              LoaiHang = 'PHA_CHE'
FROM NguyenLieu nl JOIN @Doi d ON d.MaNguyenLieu = nl.MaNguyenLieu;
PRINT N'Topping: đổi ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' nguyên liệu từ "phần" sang gam / ml.';

UPDATE lo SET SoLuongNhap = lo.SoLuongNhap * d.HeSo, SoLuongCon = lo.SoLuongCon * d.HeSo
FROM LoNguyenLieu lo JOIN @Doi d ON d.MaNguyenLieu = lo.MaNguyenLieu;

UPDATE ls SET SoLuongThayDoi = ls.SoLuongThayDoi * d.HeSo
FROM LichSuKho ls JOIN @Doi d ON d.MaNguyenLieu = ls.MaNguyenLieu;

UPDATE c SET LuongSuDung = d.Luong
FROM CongThucMon c JOIN @Doi d ON d.MaNguyenLieu = c.MaNguyenLieu
WHERE c.MaTopping IS NOT NULL;

COMMIT;

-- Còn nguyên liệu pha chế tính theo "phần" (không đổi tự động được: dùng chung nhiều topping / trong công thức món)
-- → chủ quán sửa đơn vị ở trang Kho và định lượng ở công thức / topping.
SELECT MaNguyenLieu, TenNguyenLieu, DonViTinh FROM NguyenLieu
WHERE LoaiHang = 'PHA_CHE' AND LTRIM(RTRIM(DonViTinh)) = N'phần';
GO
