-- GiaNhapMau_20261230.sql
-- Điền giá nhập mẫu cho hàng kho và số tiền cho lịch sử kho đang trống, để Lợi nhuận gộp ở Tổng quan ra số.
-- Giá mẫu dùng để demo (chủ dự án duyệt 30/12/2026). Chỉ ghi vào chỗ đang NULL, không đổi cấu trúc bảng, chạy lại được.
-- Chạy: sqlcmd -S . -E -C -I -f 65001 -d QuanCaPheDB -i GiaNhapMau_20261230.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Gia TABLE (MaNguyenLieu INT PRIMARY KEY, TenNguyenLieu NVARCHAR(100) NOT NULL, DonGia DECIMAL(14, 2) NOT NULL);
INSERT INTO @Gia (MaNguyenLieu, TenNguyenLieu, DonGia) VALUES
    (1, N'Hạt cà phê Robusta', 180000),  -- đ/kg
    (2, N'Hạt cà phê Arabica', 320000),  -- đ/kg
    (3, N'Sữa đặc Ngôi Sao Phương Nam', 65000),  -- đ/lít
    (4, N'Sữa tươi thanh trùng không đường', 36000),  -- đ/lít
    (5, N'Kem béo thực vật (Rich)', 75000),  -- đ/lít
    (6, N'Whipping Cream', 130000),  -- đ/lít
    (7, N'Hồng trà (Trà đen)', 150000),  -- đ/kg
    (8, N'Trà Oolong lá', 280000),  -- đ/kg
    (9, N'Trà xanh lài', 180000),  -- đ/kg
    (10, N'Bột Matcha Nhật Bản', 900000),  -- đ/kg
    (11, N'Bột Cacao nguyên chất', 250000),  -- đ/kg
    (12, N'Đường cát trắng', 22000),  -- đ/kg
    (13, N'Đường đen Hàn Quốc', 60000),  -- đ/kg
    (14, N'Siro Đào', 110000),  -- đ/lít
    (15, N'Siro Vải', 110000),  -- đ/lít
    (16, N'Đào ngâm đóng hộp', 75000),  -- đ/kg
    (17, N'Vải ngâm đóng hộp', 80000),  -- đ/kg
    (18, N'Cốt dừa đóng lon', 70000),  -- đ/lít
    (19, N'Đá viên', 2000),  -- đ/kg
    (20, N'Bánh bông lan trứng muối', 15000),  -- đ/cái
    (21, N'Bánh Tiramisu', 13000),  -- đ/cái
    (22, N'Bánh Croissant bơ tỏi', 11000),  -- đ/cái
    (23, N'Bánh Brownie socola', 16000),  -- đ/cái
    (24, N'Bánh Matcha opera', 20000),  -- đ/cái
    (25, N'Bánh Cheesecake dâu tây', 17000),  -- đ/cái
    (26, N'Bánh Mousse chanh leo', 18000),  -- đ/cái
    (27, N'Bánh su kem vỏ giòn', 6000),  -- đ/cái
    (28, N'Bánh Red velvet', 20000),  -- đ/cái
    (29, N'Bánh Tart trứng', 7000),  -- đ/cái
    (30, N'Muối hồng Himalaya', 40000),  -- đ/kg
    (31, N'Trứng gà tươi', 3500),  -- đ/quả
    (32, N'Sốt Caramel', 160000),  -- đ/lít
    (33, N'Trà Hibiscus khô', 250000),  -- đ/kg
    (34, N'Bột Khoai môn', 140000),  -- đ/kg
    (35, N'Siro Thái xanh', 100000),  -- đ/lít
    (36, N'Siro Thái đỏ', 100000),  -- đ/lít
    (37, N'Siro Bạc hà', 120000),  -- đ/lít
    (38, N'Siro Hạt dẻ nướng', 130000),  -- đ/lít
    (39, N'Cam vàng tươi', 35000),  -- đ/kg
    (40, N'Sả tươi', 20000),  -- đ/kg
    (41, N'Siro Dâu tằm', 110000),  -- đ/lít
    (42, N'Siro Chanh leo', 110000),  -- đ/lít
    (43, N'Siro Ổi hồng', 110000),  -- đ/lít
    (44, N'Hạt sen tươi đóng lon', 120000),  -- đ/kg
    (45, N'Củ năng đóng lon', 60000),  -- đ/kg
    (46, N'Siro Mãng cầu', 110000),  -- đ/lít
    (47, N'Siro Dứa', 110000),  -- đ/lít
    (48, N'Siro Táo xanh', 110000),  -- đ/lít
    (49, N'Hạt chia khô', 180000),  -- đ/kg
    (50, N'Củ năng giòn', 70000),  -- đ/kg
    (51, N'Hạt chia', 180000),  -- đ/kg
    (52, N'Kem cheese mặn', 140000),  -- đ/lít
    (53, N'Kem trứng nướng', 130000),  -- đ/lít
    (54, N'Pudding trứng', 70000),  -- đ/kg
    (55, N'Thạch cà phê', 50000),  -- đ/kg
    (56, N'Thạch đào giòn', 50000),  -- đ/kg
    (57, N'Thạch dừa sợi', 50000),  -- đ/kg
    (58, N'Thạch vải', 50000),  -- đ/kg
    (59, N'Trân châu đen', 45000),  -- đ/kg
    (60, N'Trân châu hoàng kim', 55000),  -- đ/kg
    (61, N'Trân châu trắng (3Q)', 60000),  -- đ/kg
    (64, N'đường', 22000);  -- đ/kg

BEGIN TRANSACTION;

-- Tiền của giao dịch = số lượng × giá 1 đơn vị
UPDATE l
SET l.ThanhTien = ROUND(ABS(l.SoLuongThayDoi) * g.DonGia, 2)
FROM LichSuKho l
INNER JOIN NguyenLieu nl ON nl.MaNguyenLieu = l.MaNguyenLieu
INNER JOIN @Gia g ON g.MaNguyenLieu = nl.MaNguyenLieu AND g.TenNguyenLieu = nl.TenNguyenLieu
WHERE l.ThanhTien IS NULL AND nl.DonGiaNhap IS NULL;
PRINT CONCAT(N'Lịch sử kho đã điền tiền: ', @@ROWCOUNT);

UPDATE nl
SET nl.DonGiaNhap = g.DonGia
FROM NguyenLieu nl
INNER JOIN @Gia g ON g.MaNguyenLieu = nl.MaNguyenLieu AND g.TenNguyenLieu = nl.TenNguyenLieu
WHERE nl.DonGiaNhap IS NULL;
PRINT CONCAT(N'Hàng kho đã điền giá: ', @@ROWCOUNT);

COMMIT TRANSACTION;
