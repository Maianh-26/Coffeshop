-- ============================================================================
-- HỆ QUẢN TRỊ CSDL: Microsoft SQL Server
-- CƠ SỞ DỮ LIỆU: QuanCaPheDB (Cập nhật: KhuyenMai nối với TenMon qua bảng KhuyenMai_Mon)
-- ============================================================================

-- Bắt buộc cho index lọc của DonHang (và CongThucMon nếu đã chạy FixCongThucUnique.sql)
-- và để sp_ThanhToanVaTruKho được tạo với QUOTED_IDENTIFIER ON.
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
-- DB tạo mới không có tài khoản "xóa tạm" cũ → đánh dấu sẵn để patch DongBoWebAdmin_20261118.sql
-- không bao giờ chuyển tài khoản bị khóa (PATCH trangThai=false) thành đã xóa.
EXEC sys.sp_addextendedproperty @name = N'DongBo_Dot3_DaChuyenTaiKhoanKhoa', @value = N'DB tạo mới — không cần chuyển',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'NguoiDung';

-- ----------------------------------------------------------------------------
-- KHỐI 2: DANH MỤC, TÊN MÓN, KÍCH CỠ, TOPPING & KHUYẾN MÃI
-- ----------------------------------------------------------------------------
CREATE TABLE DanhMuc (
    MaDanhMuc INT IDENTITY(1,1) PRIMARY KEY,
    TenDanhMuc NVARCHAR(100) NOT NULL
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
    MaKichThuoc VARCHAR(10) PRIMARY KEY, -- 'S', 'M', 'L'
    TenKichThuoc NVARCHAR(50) NOT NULL   -- Nhỏ, Vừa, Lớn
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
    PhuongThucThanhToan VARCHAR(20) NULL, -- 'CASH', 'QR_TRANSFER'; NULL = khách chưa chọn (đơn chưa thu). Thu tiền luôn ghi hình thức thực thu[cite: 1]
    TrangThaiThanhToan VARCHAR(20) NOT NULL DEFAULT 'PENDING', -- 'PENDING', 'PAID', 'CANCELLED'[cite: 1]
    ThoiGianTao DATETIME NOT NULL CONSTRAINT DF_DonHang_ThoiGianTao DEFAULT (DATEADD(HOUR, 7, SYSUTCDATETIME())), -- giờ Việt Nam, không theo múi giờ máy chủ
    LyDoHuy NVARCHAR(255) NULL,   -- Quản lý hủy đơn[cite: 6]
    DaHoanTien BIT NOT NULL DEFAULT 0, --[cite: 6]
    GioHoanTien DATETIME NULL,    --[cite: 6]
    SoNhanMon INT NULL,           -- Số trên bảng gỗ đưa khách (1–50), NULL = chưa nhập
    TrangThaiPhucVu VARCHAR(20) NOT NULL CONSTRAINT DF_DonHang_TrangThaiPhucVu DEFAULT 'WAITING', -- 'WAITING' → 'PREPARING' → 'SERVED' (độc lập với thanh toán)
    ThoiGianThanhToan DATETIME NULL, -- Lúc chuyển PAID (sp_ThanhToanVaTruKho ghi); NULL khi chưa thu. Báo cáo doanh thu lọc theo cột này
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
CREATE NONCLUSTERED INDEX IX_DonHang_ThoiGianTao ON DonHang (ThoiGianTao DESC, MaDonHang DESC);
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
    DangSuDung BIT NOT NULL DEFAULT 1 --[cite: 6]
);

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
    LoaiGiaoDich NVARCHAR(50) NOT NULL, -- 'NhapHang', 'XuatHuy', 'TieuHaoTheoDon'[cite: 6]
    SoLuongThayDoi DECIMAL(12, 2) NOT NULL, -- (+) khi nhập, (-) khi tiêu hao[cite: 6]
    ThoiGian DATETIME NOT NULL CONSTRAINT DF_LichSuKho_ThoiGian DEFAULT (DATEADD(HOUR, 7, SYSUTCDATETIME())), -- giờ Việt Nam
    GhiChu NVARCHAR(255) NULL,
    CONSTRAINT FK_LichSuKho_NguyenLieu FOREIGN KEY (MaNguyenLieu) REFERENCES NguyenLieu(MaNguyenLieu),
    CONSTRAINT FK_LichSuKho_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang),
    CONSTRAINT FK_LichSuKho_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung)
);
GO

-- ----------------------------------------------------------------------------
-- STORED PROCEDURE TỰ ĐỘNG TRỪ KHO KHI ĐƠN HÀNG THANH TOÁN (PAID)
-- ----------------------------------------------------------------------------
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
