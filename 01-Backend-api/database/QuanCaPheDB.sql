-- ============================================================================
-- HỆ QUẢN TRỊ CSDL: Microsoft SQL Server
-- CƠ SỞ DỮ LIỆU: QuanCaPheDB (Cập nhật: KhuyenMai nối với TenMon qua bảng KhuyenMai_Mon)
-- ============================================================================

-- Bắt buộc cho index lọc của DonHang (và CongThucMon nếu đã chạy FixCongThucUnique.sql)
-- và để sp_ThanhToan / sp_BatDauPhaVaTruKho được tạo với QUOTED_IDENTIFIER ON.
-- Vẫn nên chạy bằng sqlcmd -I.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE master;
GO

-- 1. XÓA VÀ TẠO MỚI CƠ SỞ DỮ LIỆU SẠCH SẼ
IF EXISTS (SELECT name FROM sys.databases WHERE name = N'QuanCaPheDB')
BEGIN
    ALTER DATABASE QuanCaPheDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanCaPheDB;
END
GO

CREATE DATABASE QuanCaPheDB;
GO

USE QuanCaPheDB;
GO

-- ----------------------------------------------------------------------------
-- KHỐI 1: NGƯỜI DÙNG & PHÂN QUYỀN (1 BẢNG DUY NHẤT)
-- ----------------------------------------------------------------------------
CREATE TABLE NguoiDung (
    MaNguoiDung INT IDENTITY(1,1) PRIMARY KEY,
    TenDangNhap VARCHAR(50) NOT NULL UNIQUE,
    MatKhau VARCHAR(255) NOT NULL, -- Mật khẩu băm (BCrypt/Argon2)[cite: 6]
    HoTen NVARCHAR(100) NOT NULL,
    Email VARCHAR(100) NULL,  -- Không bắt buộc; duy nhất khi có giá trị (UX_NguoiDung_Email bên dưới)
    VaiTro NVARCHAR(50) NOT NULL DEFAULT N'NhanVien', -- 'QuanLy' (Chủ quán) hoặc 'NhanVien' (Thu ngân/Pha chế)
    TrangThai BIT NOT NULL DEFAULT 1, -- 1: Hoạt động, 0: Khóa tài khoản
    DaXoa BIT NOT NULL CONSTRAINT DF_NguoiDung_DaXoa DEFAULT 0 -- 1: Đã xóa (xóa mềm: TenDangNhap → '<cũ>#xoa<id>', Email → NULL)
);
-- Email duy nhất khi có giá trị (nhiều tài khoản không có email). Cần QUOTED_IDENTIFIER ON (sqlcmd -I).
CREATE UNIQUE NONCLUSTERED INDEX UX_NguoiDung_Email ON NguoiDung (Email) WHERE Email IS NOT NULL;
-- Chỉ MỘT tài khoản Quản lý (chủ quán) chưa xóa — chủ quán chốt 06/12/2026 (API cũng chặn, đây là chốt cuối ở CSDL)
CREATE UNIQUE NONCLUSTERED INDEX UX_NguoiDung_MotQuanLy ON NguoiDung (VaiTro) WHERE VaiTro = N'QuanLy' AND DaXoa = 0;
-- DB tạo mới không có tài khoản "xóa tạm" cũ → đánh dấu sẵn để patch DongBoWebAdmin_20261118.sql
-- không bao giờ chuyển tài khoản bị khóa (PATCH trangThai=false) thành đã xóa.
EXEC sys.sp_addextendedproperty @name = N'DongBo_Dot3_DaChuyenTaiKhoanKhoa', @value = N'DB tạo mới — không cần chuyển',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'NguoiDung';

-- ----------------------------------------------------------------------------
-- KHỐI 2: DANH MỤC, TÊN MÓN, KÍCH CỠ, TOPPING & KHUYẾN MÃI
-- ----------------------------------------------------------------------------
CREATE TABLE DanhMuc (
    MaDanhMuc INT IDENTITY(1,1) PRIMARY KEY,
    TenDanhMuc NVARCHAR(100) NOT NULL,
    -- Kiểu món (chủ quán 03/12/2026): THEO_SIZE = trà sữa (Size M + L tùy món, công thức theo size, có topping);
    -- CONG_THUC_CO_DINH = cà phê, trà (1 giá, 1 công thức, không size, không topping); BAN_SAN = bánh (chỉ giá).
    -- Món một giá lưu 1 dòng ChiTietMon size 'M'. Patch cho DB cũ: LoaiMonTheoDanhMuc_20261203.sql
    KieuMon VARCHAR(20) NOT NULL CONSTRAINT DF_DanhMuc_KieuMon DEFAULT 'THEO_SIZE'
        CONSTRAINT CK_DanhMuc_KieuMon CHECK (KieuMon IN ('THEO_SIZE', 'CONG_THUC_CO_DINH', 'BAN_SAN'))
);

-- Bảng Khuyến mãi (tạo trước để TenMon tham chiếu)
CREATE TABLE KhuyenMai (
    MaKhuyenMai INT IDENTITY(1,1) PRIMARY KEY,
    Code VARCHAR(20) NOT NULL UNIQUE,
    PhanTramGiam DECIMAL(5,2) NOT NULL CHECK (PhanTramGiam > 0 AND PhanTramGiam <= 100),
    NgayBatDau DATETIME NOT NULL,
    NgayKetThuc DATETIME NOT NULL,
    GioBatDau TIME NULL, -- Không dùng nữa (bỏ giờ vàng 29/11/2026, luôn NULL) — giữ cột để code backend cũ không lỗi
    GioKetThuc TIME NULL
);

-- Bảng TenMon (đổi từ ThucDon)
CREATE TABLE TenMon (
    MaTenMon INT IDENTITY(1,1) PRIMARY KEY,
    MaDanhMuc INT NOT NULL,
    TenMon NVARCHAR(150) NOT NULL,
    HinhAnh NVARCHAR(255) NULL,
    ConHang BIT NOT NULL DEFAULT 1,  -- 1: Đang bán, 0: Tạm hết hàng trong ngày[cite: 6]
    NgungBan BIT NOT NULL DEFAULT 0, -- 1: Ngừng kinh doanh món vĩnh viễn[cite: 6]
    CONSTRAINT FK_TenMon_DanhMuc FOREIGN KEY (MaDanhMuc) REFERENCES DanhMuc(MaDanhMuc)
);

-- Món được giảm của từng khuyến mãi: một món nằm được trong nhiều khuyến mãi khác ngày
CREATE TABLE KhuyenMai_Mon (
    MaKhuyenMai INT NOT NULL,
    MaTenMon INT NOT NULL,
    CONSTRAINT PK_KhuyenMai_Mon PRIMARY KEY (MaKhuyenMai, MaTenMon),
    CONSTRAINT FK_KhuyenMaiMon_KhuyenMai FOREIGN KEY (MaKhuyenMai) REFERENCES KhuyenMai(MaKhuyenMai) ON DELETE CASCADE,
    CONSTRAINT FK_KhuyenMaiMon_TenMon FOREIGN KEY (MaTenMon) REFERENCES TenMon(MaTenMon)
);
CREATE INDEX IX_KhuyenMaiMon_TenMon ON KhuyenMai_Mon (MaTenMon);

CREATE TABLE KichThuoc (
    MaKichThuoc VARCHAR(10) PRIMARY KEY, -- 'M' (cố định, mọi món có), 'L' (tùy món); size S đã bỏ 03/12/2026
    TenKichThuoc NVARCHAR(50) NOT NULL   -- Size M, Size L (tên hiển thị trên web, tablet, hóa đơn)
);

CREATE TABLE ChiTietMon (
    MaChiTietMon INT IDENTITY(1,1) PRIMARY KEY,
    MaTenMon INT NOT NULL, -- Khóa ngoại tham chiếu sang TenMon
    MaKichThuoc VARCHAR(10) NOT NULL,
    GiaBan DECIMAL(18, 0) NOT NULL CHECK (GiaBan >= 0),
    DangApDung BIT NOT NULL DEFAULT 1,
    CONSTRAINT UQ_TenMon_KichThuoc UNIQUE (MaTenMon, MaKichThuoc),
    CONSTRAINT FK_ChiTietMon_TenMon FOREIGN KEY (MaTenMon) REFERENCES TenMon(MaTenMon),
    CONSTRAINT FK_ChiTietMon_KichThuoc FOREIGN KEY (MaKichThuoc) REFERENCES KichThuoc(MaKichThuoc)
);

CREATE TABLE Topping (
    MaTopping INT IDENTITY(1,1) PRIMARY KEY,
    TenTopping NVARCHAR(100) NOT NULL,
    GiaThem DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (GiaThem >= 0),
    ConHang BIT NOT NULL DEFAULT 1,
    NgungBan BIT NOT NULL DEFAULT 0
);

-- ----------------------------------------------------------------------------
-- KHỐI 3: HÓA ĐƠN & ĐẶT MÓN (BỎ KHÓA NGOẠI KHUYENMAI)
-- ----------------------------------------------------------------------------
CREATE TABLE DonHang (
    MaDonHang INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NULL, -- NULL nếu khách tự order trên Tablet[cite: 1, 6]
    TongTien DECIMAL(18, 0) NOT NULL DEFAULT 0,
    PhuongThucThanhToan VARCHAR(20) NULL, -- 'CASH', 'QR_TRANSFER'; NULL = khách chưa chọn (đơn chưa thu). Thu tiền luôn ghi hình thức thực thu
    TrangThaiThanhToan VARCHAR(20) NOT NULL DEFAULT 'PENDING', -- 'PENDING', 'PAID', 'CANCELLED'[cite: 1]
    ThoiGianTao DATETIME NOT NULL CONSTRAINT DF_DonHang_ThoiGianTao DEFAULT (DATEADD(HOUR, 7, SYSUTCDATETIME())), -- giờ Việt Nam, không theo múi giờ máy chủ
    LyDoHuy NVARCHAR(255) NULL,   -- Quản lý hủy đơn[cite: 6]
    DaHoanTien BIT NOT NULL DEFAULT 0, --[cite: 6]
    GioHoanTien DATETIME NULL,    --[cite: 6]
    SoNhanMon INT NULL,           -- Số trên bảng gỗ đưa khách (1–50), NULL = chưa nhập
    TrangThaiPhucVu VARCHAR(20) NOT NULL CONSTRAINT DF_DonHang_TrangThaiPhucVu DEFAULT 'WAITING', -- 'WAITING' → 'PREPARING' → 'SERVED' (độc lập với thanh toán)
    ThoiGianThanhToan DATETIME NULL, -- Lúc chuyển PAID (sp_ThanhToan ghi); NULL khi chưa thu. Báo cáo doanh thu lọc theo cột này
    MaNguoiThu INT NULL,             -- Người bấm thu tiền; NULL nếu thu tự động
    CONSTRAINT FK_DonHang_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung),
    CONSTRAINT FK_DonHang_NguoiThu FOREIGN KEY (MaNguoiThu) REFERENCES NguoiDung(MaNguoiDung),
    CONSTRAINT CK_DonHang_SoNhanMon CHECK (SoNhanMon IS NULL OR SoNhanMon BETWEEN 1 AND 50),
    CONSTRAINT CK_DonHang_TrangThaiPhucVu CHECK (TrangThaiPhucVu IN ('WAITING', 'PREPARING', 'SERVED'))
);

-- "Đơn đang giữ số": mỗi số nhận món chỉ thuộc một đơn chưa phục vụ xong và chưa hủy.
-- Đơn SERVED / CANCELLED rơi khỏi điều kiện lọc → số tự giải phóng. Cần QUOTED_IDENTIFIER ON (sqlcmd -I).
CREATE UNIQUE NONCLUSTERED INDEX UX_DonHang_SoNhanMon_DangGiu ON DonHang (SoNhanMon)
    WHERE SoNhanMon IS NOT NULL AND TrangThaiPhucVu IN ('WAITING', 'PREPARING') AND TrangThaiThanhToan <> 'CANCELLED';
CREATE NONCLUSTERED INDEX IX_DonHang_TrangThaiPhucVu ON DonHang (TrangThaiPhucVu, ThoiGianTao DESC);
-- Báo cáo theo giờ thu tiền (INCLUDE để đọc thẳng từ index)
CREATE NONCLUSTERED INDEX IX_DonHang_ThoiGianThanhToan ON DonHang (ThoiGianThanhToan)
    INCLUDE (TrangThaiThanhToan, PhuongThucThanhToan, TongTien) WHERE ThoiGianThanhToan IS NOT NULL;
-- Hiệu năng danh sách đơn (xem database/ToiUuHieuNang_20261123.sql)
CREATE NONCLUSTERED INDEX IX_DonHang_ThoiGianTao ON DonHang (ThoiGianTao DESC, MaDonHang DESC)
    INCLUDE (TrangThaiThanhToan);                                   -- báo cáo đếm đơn theo giờ tạo + trạng thái (ToiUuDuLieuLon_20261201.sql)
CREATE NONCLUSTERED INDEX IX_DonHang_TongTien ON DonHang (TongTien, MaDonHang);                 -- sapXep=-tongTien (đọc ngược)
CREATE NONCLUSTERED INDEX IX_DonHang_TongTien_MaGiam ON DonHang (TongTien, MaDonHang DESC);     -- sapXep=tongTien
CREATE NONCLUSTERED INDEX IX_DonHang_TrangThai_ThoiGianTao ON DonHang (TrangThaiThanhToan, ThoiGianTao DESC, MaDonHang DESC);
CREATE NONCLUSTERED INDEX IX_DonHang_SoNhanMon ON DonHang (SoNhanMon) WHERE SoNhanMon IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_DonHang_GioHoanTien ON DonHang (GioHoanTien) WHERE DaHoanTien = 1 AND GioHoanTien IS NOT NULL;

CREATE TABLE ChiTietDonHang (
    MaChiTietDon INT IDENTITY(1,1) PRIMARY KEY,
    MaDonHang INT NOT NULL,
    MaChiTietMon INT NOT NULL,
    TenMonLuu NVARCHAR(150) NOT NULL, -- Cố định Tên món + Size lúc đặt[cite: 6]
    DonGiaBan DECIMAL(18, 0) NOT NULL,  -- Lưu cố định đơn giá lúc đặt (đã trừ khuyến mãi nếu có)[cite: 6]
    SoLuong INT NOT NULL CHECK (SoLuong > 0),
    GhiChu NVARCHAR(255) NULL,
    CONSTRAINT FK_ChiTietDon_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang),
    CONSTRAINT FK_ChiTietDon_ChiTietMon FOREIGN KEY (MaChiTietMon) REFERENCES ChiTietMon(MaChiTietMon)
);
-- SQL Server không tự tạo index cho khóa ngoại: thiếu index này thì nạp món của 1 đơn phải quét cả bảng
CREATE NONCLUSTERED INDEX IX_ChiTietDonHang_MaDonHang ON ChiTietDonHang (MaDonHang);

CREATE TABLE ChiTietDonHang_Topping (
    MaChiTietTopping INT IDENTITY(1,1) PRIMARY KEY,
    MaChiTietDon INT NOT NULL,
    MaTopping INT NOT NULL,
    TenToppingLuu NVARCHAR(100) NOT NULL, -- Cố định tên Topping lúc đặt[cite: 6]
    DonGiaTopping DECIMAL(18, 0) NOT NULL, -- Cố định giá Topping lúc đặt[cite: 6]
    CONSTRAINT UQ_ChiTietDon_Topping UNIQUE (MaChiTietDon, MaTopping), -- Mỗi topping tối đa 1 phần / ly[cite: 6]
    CONSTRAINT FK_CTDH_Topping_ChiTietDon FOREIGN KEY (MaChiTietDon) REFERENCES ChiTietDonHang(MaChiTietDon),
    CONSTRAINT FK_CTDH_Topping_Topping FOREIGN KEY (MaTopping) REFERENCES Topping(MaTopping)
);

-- ----------------------------------------------------------------------------
-- KHỐI 4: KHO NGUYÊN LIỆU & ĐỊNH MỨC TIÊU HAO
-- ----------------------------------------------------------------------------
CREATE TABLE NguyenLieu (
    MaNguyenLieu INT IDENTITY(1,1) PRIMARY KEY,
    TenNguyenLieu NVARCHAR(100) NOT NULL,
    DonViTinh NVARCHAR(20) NOT NULL, -- gram, ml, miếng, hộp,...
    SoLuongTon DECIMAL(12, 2) NOT NULL DEFAULT 0,
    MucCanhBaoToiThieu DECIMAL(12, 2) NOT NULL DEFAULT 10,
    DangSuDung BIT NOT NULL DEFAULT 1, --[cite: 6]
    -- Loại hàng (07/12/2026): PHA_CHE = nguyên liệu pha chế (công thức đồ uống, định lượng topping — đo bằng gam, ml…);
    -- BAN_SAN = hàng bán sẵn (bánh — gắn cho món bán sẵn, 1 món = 1 đơn vị). Công thức không lẫn hai loại.
    LoaiHang VARCHAR(20) NOT NULL CONSTRAINT DF_NguyenLieu_LoaiHang DEFAULT ('PHA_CHE'),
    CONSTRAINT CK_NguyenLieu_LoaiHang CHECK (LoaiHang IN ('PHA_CHE', 'BAN_SAN')),
    -- Tồn kho không bao giờ âm: trừ kho lúc bắt đầu pha / xuất hủy đều trừ có điều kiện, đây là chốt chặn cuối ở CSDL
    CONSTRAINT CK_NguyenLieu_SoLuongTon CHECK (SoLuongTon >= 0)
);

-- Lô hàng (chủ quán chốt 06/12/2026 — phương án A): mỗi lần nhập kho = một lô có hạn sử dụng.
-- Luật: NguyenLieu.SoLuongTon = tổng SoLuongCon các lô của nó (mọi lệnh ghi kho cập nhật cả hai trong một transaction).
-- Trừ khi pha: lô hết hạn sớm nhất trước (FEFO), bỏ qua lô đã hết hạn (HanSuDung < hôm nay); xuất hủy chọn đúng lô.
-- HanSuDung NULL chỉ cho lô "Tồn đầu kỳ" (tồn có từ trước khi quản lý theo lô) và lô hoàn kho cũ — dùng trước tiên.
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
-- Lô còn hàng của một nguyên liệu theo thứ tự trừ (FEFO)
CREATE NONCLUSTERED INDEX IX_LoNguyenLieu_ConHang ON LoNguyenLieu (MaNguyenLieu, HanSuDung)
    INCLUDE (SoLuongCon) WHERE SoLuongCon > 0;

CREATE TABLE CongThucMon (
    MaCongThuc INT IDENTITY(1,1) PRIMARY KEY, --[cite: 6]
    MaChiTietMon INT NULL, -- Gắn với Món - Size cụ thể (bao gồm cả topping mặc định)
    MaTopping INT NULL,    -- Gắn với Topping gọi thêm[cite: 6]
    MaNguyenLieu INT NOT NULL, --[cite: 6]
    LuongSuDung DECIMAL(10, 2) NOT NULL CHECK (LuongSuDung > 0), --[cite: 6]
    CONSTRAINT FK_CongThuc_ChiTietMon FOREIGN KEY (MaChiTietMon) REFERENCES ChiTietMon(MaChiTietMon),
    CONSTRAINT FK_CongThuc_Topping FOREIGN KEY (MaTopping) REFERENCES Topping(MaTopping),
    CONSTRAINT FK_CongThuc_NguyenLieu FOREIGN KEY (MaNguyenLieu) REFERENCES NguyenLieu(MaNguyenLieu),
    CONSTRAINT CK_CongThuc_DoiTuong CHECK (
        (MaChiTietMon IS NOT NULL AND MaTopping IS NULL) OR 
        (MaChiTietMon IS NULL AND MaTopping IS NOT NULL)
    )
);
-- Một nguyên liệu chỉ xuất hiện một lần trong công thức của một món-size / một topping.
-- Dùng chỉ mục LỌC NULL (không dùng UNIQUE constraint): UNIQUE coi NULL = NULL nên hai món-size
-- (MaTopping NULL) hoặc hai topping (MaChiTietMon NULL) sẽ không được dùng chung một nguyên liệu.
CREATE UNIQUE NONCLUSTERED INDEX UQ_CongThuc_ChiTietMon ON CongThucMon (MaChiTietMon, MaNguyenLieu) WHERE MaChiTietMon IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UQ_CongThuc_Topping ON CongThucMon (MaTopping, MaNguyenLieu) WHERE MaTopping IS NOT NULL;

CREATE TABLE LichSuKho (
    MaLichSu INT IDENTITY(1,1) PRIMARY KEY,
    MaNguyenLieu INT NOT NULL,
    MaDonHang INT NULL,     -- NULL nếu nhập kho độc lập hoặc kiểm kê[cite: 6]
    MaNguoiDung INT NULL,   -- NULL nếu hệ thống tự sinh log trừ kho theo đơn[cite: 6]
    LoaiGiaoDich NVARCHAR(50) NOT NULL, -- 'NhapHang', 'XuatHuy', 'TieuHaoTheoDon', 'HoanKhoHuyDon' (trả kho khi hủy đơn chưa pha)
    SoLuongThayDoi DECIMAL(12, 2) NOT NULL, -- (+) khi nhập, (-) khi tiêu hao[cite: 6]
    ThoiGian DATETIME NOT NULL CONSTRAINT DF_LichSuKho_ThoiGian DEFAULT (DATEADD(HOUR, 7, SYSUTCDATETIME())), -- giờ Việt Nam
    GhiChu NVARCHAR(255) NULL,
    MaLo INT NULL,          -- Lô bị cộng / trừ (NULL: dòng ghi trước khi quản lý theo lô 06/12/2026)
    CONSTRAINT FK_LichSuKho_NguyenLieu FOREIGN KEY (MaNguyenLieu) REFERENCES NguyenLieu(MaNguyenLieu),
    CONSTRAINT FK_LichSuKho_Lo FOREIGN KEY (MaLo) REFERENCES LoNguyenLieu(MaLo),
    CONSTRAINT FK_LichSuKho_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang),
    CONSTRAINT FK_LichSuKho_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung)
);
-- Hiệu năng (xem database/ToiUuDuLieuLon_20261201.sql). Cột khóa TĂNG DẦN: bản ThoiGian DESC không tìm theo thời gian khi lọc
-- LoaiGiaoDich IN (...). Khóa chính MaLichSu nằm cuối mọi index phụ → ORDER BY ThoiGian DESC, MaLichSu DESC đọc ngược index.
CREATE NONCLUSTERED INDEX IX_LichSuKho_MaDonHang ON LichSuKho (MaDonHang);                            -- bắt đầu pha, hoàn kho
CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian)
    INCLUDE (MaNguyenLieu, SoLuongThayDoi);                                                              -- dự báo kho, lọc theo loại
CREATE NONCLUSTERED INDEX IX_LichSuKho_NguyenLieu_ThoiGian ON LichSuKho (MaNguyenLieu, ThoiGian);      -- lọc 1 nguyên liệu
CREATE NONCLUSTERED INDEX IX_LichSuKho_ThoiGian ON LichSuKho (ThoiGian);                               -- lịch sử kho theo ngày
GO

-- ----------------------------------------------------------------------------
-- BÁO CÁO: indexed view giữ sẵn số đơn + tiền đã thu theo NGÀY, GIỜ THU TIỀN, hình thức (luật Q7); SQL Server tự cập nhật khi
-- thu tiền. Đọc bằng WITH (NOEXPAND). Mọi phiên ghi DonHang phải bật QUOTED_IDENTIFIER, ANSI_NULLS, ANSI_WARNINGS (EF đã bật;
-- sqlcmd cần -I). Chỉ một bảng, không nối: view nối ChiTietDonHang từng làm thu tiền chậm vài giây (ToiUuDuLieuLon_20261201.sql).
-- ----------------------------------------------------------------------------
CREATE VIEW dbo.vw_BC_DoanhThuGio WITH SCHEMABINDING AS            -- doanh thu + giờ cao điểm
SELECT CAST(ThoiGianThanhToan AS date) AS Ngay, DATEPART(HOUR, ThoiGianThanhToan) AS Gio, PhuongThucThanhToan,
       COUNT_BIG(*) AS SoDon, SUM(TongTien) AS TongTien
FROM dbo.DonHang
WHERE ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(ThoiGianThanhToan AS date), DATEPART(HOUR, ThoiGianThanhToan), PhuongThucThanhToan;
GO
CREATE UNIQUE CLUSTERED INDEX CX_vw_BC_DoanhThuGio ON dbo.vw_BC_DoanhThuGio (Ngay, Gio, PhuongThucThanhToan);
GO

-- Món / topping bán chạy theo NGÀY THU TIỀN (TongHopBanChay_20261202.sql): sp_ThanhToan cộng dồn đơn vừa thu trong cùng transaction.
-- Không dùng indexed view vì view nối ChiTietDonHang làm thu tiền chậm thất thường. Lệch thì chạy lại script vá để dựng lại.
CREATE TABLE BC_MonNgay (
    Ngay DATE NOT NULL,
    MaTenMon INT NOT NULL,
    SoLuong INT NOT NULL,
    DoanhThu DECIMAL(18, 0) NOT NULL,      -- Σ đơn giá bán × số lượng
    TienTopping DECIMAL(18, 0) NOT NULL,   -- Σ giá topping của ly × số lượng
    CONSTRAINT PK_BC_MonNgay PRIMARY KEY (Ngay, MaTenMon)
);
CREATE TABLE BC_ToppingNgay (
    Ngay DATE NOT NULL,
    MaTopping INT NOT NULL,
    SoLuong INT NOT NULL,                  -- số ly có gọi topping
    DoanhThu DECIMAL(18, 0) NOT NULL,      -- Σ giá topping × số ly
    CONSTRAINT PK_BC_ToppingNgay PRIMARY KEY (Ngay, MaTopping)
);
GO

-- ----------------------------------------------------------------------------
-- THU TIỀN: chuyển PAID, ghi hình thức + giờ + người thu tiền, cộng dồn BC_MonNgay / BC_ToppingNgay.
-- KHÔNG trừ kho (chủ quán Q3: kho trừ lúc bắt đầu pha).
-- ----------------------------------------------------------------------------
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

-- ----------------------------------------------------------------------------
-- BẮT ĐẦU PHA + TRỪ KHO (chủ quán Q3): WAITING → PREPARING và trừ nguyên liệu theo công thức món + topping,
-- ghi LichSuKho 'TieuHaoTheoDon' — cùng một transaction. Thiếu nguyên liệu → lỗi 50001, không đổi trạng thái, không trừ gì.
-- Đơn đã bị trừ theo luật cũ (thu tiền trước khi pha) thì chỉ đổi trạng thái, không trừ lần hai.
-- ----------------------------------------------------------------------------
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
