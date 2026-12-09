-- =====================================================================================================================
-- CSDL KIỂM THỬ QuanCaPheDB_KiemThu — FILE SINH TỰ ĐỘNG, KHÔNG SỬA TAY
-- Nguồn: 01-Backend-api/database/CoffeeShopDB_Final.sql (commit 3f90b0c 2026-12-08) + tests/du-lieu-mau/du-lieu-tien-dieu-kien.sql
-- Sinh lại: 03-Web-Admin/tests/du-lieu-mau/tao-db-kiem-thu.ps1 -TenDb QuanCaPheDB_KiemThu -ChiSinhFile
-- Chạy: sqlcmd -S . -E -C -I -b -f 65001 -i QuanCaPheDB_KiemThu.sql   (hoặc mở trong SSMS → Execute)
-- File XÓA và TẠO LẠI CSDL QuanCaPheDB_KiemThu; không đụng CSDL QuanCaPheDB thật.
-- =====================================================================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE [master]
GO
IF DB_ID('QuanCaPheDB_KiemThu') IS NOT NULL
BEGIN
    ALTER DATABASE [QuanCaPheDB_KiemThu] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [QuanCaPheDB_KiemThu];
END
GO
CREATE DATABASE [QuanCaPheDB_KiemThu]
GO
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [QuanCaPheDB_KiemThu].[dbo].[sp_fulltext_database] @action = 'enable'
end
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ANSI_NULL_DEFAULT OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ANSI_NULLS OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ANSI_PADDING OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ANSI_WARNINGS OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ARITHABORT OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET AUTO_CLOSE ON
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET AUTO_SHRINK OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET AUTO_UPDATE_STATISTICS ON
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET CURSOR_CLOSE_ON_COMMIT OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET CURSOR_DEFAULT  GLOBAL
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET CONCAT_NULL_YIELDS_NULL OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET NUMERIC_ROUNDABORT OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET QUOTED_IDENTIFIER OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET RECURSIVE_TRIGGERS OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET  ENABLE_BROKER
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET AUTO_UPDATE_STATISTICS_ASYNC OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET DATE_CORRELATION_OPTIMIZATION OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET TRUSTWORTHY OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET ALLOW_SNAPSHOT_ISOLATION OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET PARAMETERIZATION SIMPLE
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET READ_COMMITTED_SNAPSHOT OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET HONOR_BROKER_PRIORITY OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET RECOVERY SIMPLE
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET  MULTI_USER
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET PAGE_VERIFY CHECKSUM
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET DB_CHAINING OFF
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET FILESTREAM( NON_TRANSACTED_ACCESS = OFF )
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET TARGET_RECOVERY_TIME = 60 SECONDS
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET DELAYED_DURABILITY = DISABLED
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET QUERY_STORE = ON
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET QUERY_STORE (OPERATION_MODE = READ_WRITE, CLEANUP_POLICY = (STALE_QUERY_THRESHOLD_DAYS = 30), DATA_FLUSH_INTERVAL_SECONDS = 900, INTERVAL_LENGTH_MINUTES = 60, MAX_STORAGE_SIZE_MB = 1000, QUERY_CAPTURE_MODE = AUTO, SIZE_BASED_CLEANUP_MODE = AUTO, MAX_PLANS_PER_QUERY = 200, WAIT_STATS_CAPTURE_MODE = ON)
GO
USE [QuanCaPheDB_KiemThu]
GO
/****** Object:  Table [dbo].[DonHang]    Script Date: 12/8/2026 11:25:42 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DonHang](
	[MaDonHang] [int] IDENTITY(1,1) NOT NULL,
	[MaNguoiDung] [int] NULL,
	[TongTien] [decimal](18, 0) NOT NULL,
	[PhuongThucThanhToan] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[TrangThaiThanhToan] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ThoiGianTao] [datetime] NOT NULL,
	[LyDoHuy] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[DaHoanTien] [bit] NOT NULL,
	[GioHoanTien] [datetime] NULL,
	[SoNhanMon] [int] NULL,
	[TrangThaiPhucVu] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ThoiGianThanhToan] [datetime] NULL,
	[MaNguoiThu] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[MaDonHang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  View [dbo].[vw_BC_DoanhThuGio]    Script Date: 12/8/2026 11:25:42 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- ----------------------------------------------------------------------------
-- BÁO CÁO: indexed view giữ sẵn số đơn + tiền đã thu theo NGÀY, GIỜ THU TIỀN, hình thức (luật Q7); SQL Server tự cập nhật khi
-- thu tiền. Đọc bằng WITH (NOEXPAND). Mọi phiên ghi DonHang phải bật QUOTED_IDENTIFIER, ANSI_NULLS, ANSI_WARNINGS (EF đã bật;
-- sqlcmd cần -I). Chỉ một bảng, không nối: view nối ChiTietDonHang từng làm thu tiền chậm vài giây (ToiUuDuLieuLon_20261201.sql).
-- ----------------------------------------------------------------------------
CREATE VIEW [dbo].[vw_BC_DoanhThuGio] WITH SCHEMABINDING AS            -- doanh thu + giờ cao điểm
SELECT CAST(ThoiGianThanhToan AS date) AS Ngay, DATEPART(HOUR, ThoiGianThanhToan) AS Gio, PhuongThucThanhToan,
       COUNT_BIG(*) AS SoDon, SUM(TongTien) AS TongTien
FROM dbo.DonHang
WHERE ThoiGianThanhToan IS NOT NULL
GROUP BY CAST(ThoiGianThanhToan AS date), DATEPART(HOUR, ThoiGianThanhToan), PhuongThucThanhToan;
GO
SET ARITHABORT ON
SET CONCAT_NULL_YIELDS_NULL ON
SET QUOTED_IDENTIFIER ON
SET ANSI_NULLS ON
SET ANSI_PADDING ON
SET ANSI_WARNINGS ON
SET NUMERIC_ROUNDABORT OFF
GO
/****** Object:  Index [CX_vw_BC_DoanhThuGio]    Script Date: 12/8/2026 11:25:42 AM ******/
CREATE UNIQUE CLUSTERED INDEX [CX_vw_BC_DoanhThuGio] ON [dbo].[vw_BC_DoanhThuGio]
(
	[Ngay] ASC,
	[Gio] ASC,
	[PhuongThucThanhToan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[KichThuoc]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[KichThuoc](
	[MaKichThuoc] [varchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[TenKichThuoc] [nvarchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaKichThuoc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Topping]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Topping](
	[MaTopping] [int] IDENTITY(1,1) NOT NULL,
	[TenTopping] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[GiaThem] [decimal](18, 0) NOT NULL,
	[ConHang] [bit] NOT NULL,
	[NgungBan] [bit] NOT NULL,
	[DaXoa] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaTopping] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BC_ToppingNgay]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BC_ToppingNgay](
	[Ngay] [date] NOT NULL,
	[MaTopping] [int] NOT NULL,
	[SoLuong] [int] NOT NULL,
	[DoanhThu] [decimal](18, 0) NOT NULL,
 CONSTRAINT [PK_BC_ToppingNgay] PRIMARY KEY CLUSTERED 
(
	[Ngay] ASC,
	[MaTopping] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BC_MonNgay]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BC_MonNgay](
	[Ngay] [date] NOT NULL,
	[MaTenMon] [int] NOT NULL,
	[SoLuong] [int] NOT NULL,
	[DoanhThu] [decimal](18, 0) NOT NULL,
	[TienTopping] [decimal](18, 0) NOT NULL,
 CONSTRAINT [PK_BC_MonNgay] PRIMARY KEY CLUSTERED 
(
	[Ngay] ASC,
	[MaTenMon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[DanhMuc]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DanhMuc](
	[MaDanhMuc] [int] IDENTITY(1,1) NOT NULL,
	[TenDanhMuc] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[KieuMon] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[DaXoa] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaDanhMuc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[NguyenLieu]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[NguyenLieu](
	[MaNguyenLieu] [int] IDENTITY(1,1) NOT NULL,
	[TenNguyenLieu] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[DonViTinh] [nvarchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[SoLuongTon] [decimal](12, 2) NOT NULL,
	[MucCanhBaoToiThieu] [decimal](12, 2) NOT NULL,
	[DangSuDung] [bit] NOT NULL,
	[LoaiHang] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[DaXoa] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaNguyenLieu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[NguoiDung]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[NguoiDung](
	[MaNguoiDung] [int] IDENTITY(1,1) NOT NULL,
	[TenDangNhap] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[MatKhau] [varchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[HoTen] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[Email] [varchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[VaiTro] [nvarchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[TrangThai] [bit] NOT NULL,
	[DaXoa] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaNguoiDung] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[KhuyenMai]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[KhuyenMai](
	[MaKhuyenMai] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[PhanTramGiam] [decimal](5, 2) NOT NULL,
	[NgayBatDau] [datetime] NOT NULL,
	[NgayKetThuc] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaKhuyenMai] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[LoNguyenLieu]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[LoNguyenLieu](
	[MaLo] [int] IDENTITY(1,1) NOT NULL,
	[MaNguyenLieu] [int] NOT NULL,
	[NgayNhap] [datetime] NOT NULL,
	[HanSuDung] [date] NULL,
	[SoLuongNhap] [decimal](12, 2) NOT NULL,
	[SoLuongCon] [decimal](12, 2) NOT NULL,
	[GhiChu] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
PRIMARY KEY CLUSTERED 
(
	[MaLo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TenMon]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TenMon](
	[MaTenMon] [int] IDENTITY(1,1) NOT NULL,
	[MaDanhMuc] [int] NOT NULL,
	[TenMon] [nvarchar](150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[HinhAnh] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[ConHang] [bit] NOT NULL,
	[NgungBan] [bit] NOT NULL,
	[DaXoa] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaTenMon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[KhuyenMai_Mon]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[KhuyenMai_Mon](
	[MaKhuyenMai] [int] NOT NULL,
	[MaTenMon] [int] NOT NULL,
 CONSTRAINT [PK_KhuyenMai_Mon] PRIMARY KEY CLUSTERED 
(
	[MaKhuyenMai] ASC,
	[MaTenMon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[LichSuKho]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[LichSuKho](
	[MaLichSu] [int] IDENTITY(1,1) NOT NULL,
	[MaNguyenLieu] [int] NOT NULL,
	[MaDonHang] [int] NULL,
	[MaNguoiDung] [int] NULL,
	[LoaiGiaoDich] [nvarchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[SoLuongThayDoi] [decimal](12, 2) NOT NULL,
	[ThoiGian] [datetime] NOT NULL,
	[GhiChu] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[MaLo] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[MaLichSu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ChiTietMon]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChiTietMon](
	[MaChiTietMon] [int] IDENTITY(1,1) NOT NULL,
	[MaTenMon] [int] NOT NULL,
	[MaKichThuoc] [varchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[GiaBan] [decimal](18, 0) NOT NULL,
	[DangApDung] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaChiTietMon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ChiTietDonHang]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChiTietDonHang](
	[MaChiTietDon] [int] IDENTITY(1,1) NOT NULL,
	[MaDonHang] [int] NOT NULL,
	[MaChiTietMon] [int] NOT NULL,
	[TenMonLuu] [nvarchar](150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[DonGiaBan] [decimal](18, 0) NOT NULL,
	[SoLuong] [int] NOT NULL,
	[GhiChu] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
PRIMARY KEY CLUSTERED 
(
	[MaChiTietDon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CongThucMon]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CongThucMon](
	[MaCongThuc] [int] IDENTITY(1,1) NOT NULL,
	[MaChiTietMon] [int] NULL,
	[MaTopping] [int] NULL,
	[MaNguyenLieu] [int] NOT NULL,
	[LuongSuDung] [decimal](10, 2) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaCongThuc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ChiTietDonHang_Topping]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChiTietDonHang_Topping](
	[MaChiTietTopping] [int] IDENTITY(1,1) NOT NULL,
	[MaChiTietDon] [int] NOT NULL,
	[MaTopping] [int] NOT NULL,
	[TenToppingLuu] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[DonGiaTopping] [decimal](18, 0) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaChiTietTopping] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
INSERT [dbo].[KichThuoc] ([MaKichThuoc], [TenKichThuoc]) VALUES (N'L', N'Size L')
GO
INSERT [dbo].[KichThuoc] ([MaKichThuoc], [TenKichThuoc]) VALUES (N'M', N'Size M')
GO
SET IDENTITY_INSERT [dbo].[Topping] ON
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (1, N'Trân châu đen', CAST(5000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (2, N'Trân châu trắng (3Q)', CAST(6000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (3, N'Trân châu hoàng kim', CAST(6000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (4, N'Thạch đào giòn', CAST(7000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (5, N'Thạch vải', CAST(7000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (6, N'Thạch dừa sợi', CAST(5000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (7, N'Thạch cà phê', CAST(5000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (8, N'Pudding trứng', CAST(8000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (9, N'Kem cheese mặn', CAST(10000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (10, N'Kem trứng nướng', CAST(10000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (11, N'Củ năng giòn', CAST(8000 AS Decimal(18, 0)), 1, 0, 0)
GO
INSERT [dbo].[Topping] ([MaTopping], [TenTopping], [GiaThem], [ConHang], [NgungBan], [DaXoa]) VALUES (12, N'Hạt chia', CAST(5000 AS Decimal(18, 0)), 1, 0, 0)
GO
SET IDENTITY_INSERT [dbo].[Topping] OFF
GO
INSERT [dbo].[BC_MonNgay] ([Ngay], [MaTenMon], [SoLuong], [DoanhThu], [TienTopping]) VALUES (CAST(N'2026-12-03' AS Date), 7, 1, CAST(32000 AS Decimal(18, 0)), CAST(0 AS Decimal(18, 0)))
GO
INSERT [dbo].[BC_MonNgay] ([Ngay], [MaTenMon], [SoLuong], [DoanhThu], [TienTopping]) VALUES (CAST(N'2026-12-03' AS Date), 38, 1, CAST(25000 AS Decimal(18, 0)), CAST(0 AS Decimal(18, 0)))
GO
SET IDENTITY_INSERT [dbo].[DanhMuc] ON
GO
INSERT [dbo].[DanhMuc] ([MaDanhMuc], [TenDanhMuc], [KieuMon], [DaXoa]) VALUES (1, N'Cà phê', N'CONG_THUC_CO_DINH', 0)
GO
INSERT [dbo].[DanhMuc] ([MaDanhMuc], [TenDanhMuc], [KieuMon], [DaXoa]) VALUES (2, N'Trà sữa', N'THEO_SIZE', 0)
GO
INSERT [dbo].[DanhMuc] ([MaDanhMuc], [TenDanhMuc], [KieuMon], [DaXoa]) VALUES (3, N'Trà trái cây', N'THEO_SIZE', 0)
GO
INSERT [dbo].[DanhMuc] ([MaDanhMuc], [TenDanhMuc], [KieuMon], [DaXoa]) VALUES (4, N'Bánh ngọt', N'BAN_SAN', 0)
GO
SET IDENTITY_INSERT [dbo].[DanhMuc] OFF
GO
SET IDENTITY_INSERT [dbo].[NguyenLieu] ON
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (1, N'Hạt cà phê Robusta', N'gam', CAST(10000.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (2, N'Hạt cà phê Arabica', N'gam', CAST(7982.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (3, N'Sữa đặc Ngôi Sao Phương Nam', N'ml', CAST(12000.00 AS Decimal(12, 2)), CAST(1500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (4, N'Sữa tươi thanh trùng không đường', N'ml', CAST(15000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (5, N'Kem béo thực vật (Rich)', N'ml', CAST(6000.00 AS Decimal(12, 2)), CAST(800.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (6, N'Whipping Cream', N'ml', CAST(5000.00 AS Decimal(12, 2)), CAST(800.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (7, N'Hồng trà (Trà đen)', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (8, N'Trà Oolong lá', N'gam', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (9, N'Trà xanh lài', N'gam', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (10, N'Bột Matcha Nhật Bản', N'gam', CAST(2000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (11, N'Bột Cacao nguyên chất', N'gam', CAST(2500.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (12, N'Đường cát trắng', N'gam', CAST(15000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (13, N'Đường đen Hàn Quốc', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (14, N'Siro Đào', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (15, N'Siro Vải', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (16, N'Đào ngâm đóng hộp', N'gram', CAST(6000.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (17, N'Vải ngâm đóng hộp', N'gram', CAST(6000.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (18, N'Cốt dừa đóng lon', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (19, N'Đá viên', N'gram', CAST(9840.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (20, N'Bánh bông lan trứng muối', N'cái', CAST(24.00 AS Decimal(12, 2)), CAST(5.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (21, N'Bánh Tiramisu', N'cái', CAST(25.00 AS Decimal(12, 2)), CAST(5.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (22, N'Bánh Croissant bơ tỏi', N'cái', CAST(20.00 AS Decimal(12, 2)), CAST(5.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (23, N'Bánh Brownie socola', N'cái', CAST(20.00 AS Decimal(12, 2)), CAST(5.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (24, N'Bánh Matcha opera', N'cái', CAST(20.00 AS Decimal(12, 2)), CAST(5.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (25, N'Bánh Cheesecake dâu tây', N'cái', CAST(15.00 AS Decimal(12, 2)), CAST(3.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (26, N'Bánh Mousse chanh leo', N'cái', CAST(15.00 AS Decimal(12, 2)), CAST(3.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (27, N'Bánh su kem vỏ giòn', N'cái', CAST(40.00 AS Decimal(12, 2)), CAST(10.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (28, N'Bánh Red velvet', N'cái', CAST(15.00 AS Decimal(12, 2)), CAST(3.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (29, N'Bánh Tart trứng', N'cái', CAST(40.00 AS Decimal(12, 2)), CAST(10.00 AS Decimal(12, 2)), 1, N'BAN_SAN', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (30, N'Muối hồng Himalaya', N'gam', CAST(2000.00 AS Decimal(12, 2)), CAST(200.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (31, N'Trứng gà tươi', N'quả', CAST(200.00 AS Decimal(12, 2)), CAST(30.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (32, N'Sốt Caramel', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (33, N'Trà Hibiscus khô', N'gam', CAST(3000.00 AS Decimal(12, 2)), CAST(400.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (34, N'Bột Khoai môn', N'gam', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (35, N'Siro Thái xanh', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (36, N'Siro Thái đỏ', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (37, N'Siro Bạc hà', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (38, N'Siro Hạt dẻ nướng', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (39, N'Cam vàng tươi', N'gram', CAST(6000.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (40, N'Sả tươi', N'gram', CAST(2000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (41, N'Siro Dâu tằm', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (42, N'Siro Chanh leo', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (43, N'Siro Ổi hồng', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (44, N'Hạt sen tươi đóng lon', N'gram', CAST(5000.00 AS Decimal(12, 2)), CAST(800.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (45, N'Củ năng đóng lon', N'gram', CAST(5000.00 AS Decimal(12, 2)), CAST(800.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (46, N'Siro Mãng cầu', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (47, N'Siro Dứa', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (48, N'Siro Táo xanh', N'ml', CAST(4000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (49, N'Hạt chia khô', N'gam', CAST(2000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (50, N'Củ năng giòn', N'gam', CAST(3000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (51, N'Hạt chia', N'gam', CAST(1000.00 AS Decimal(12, 2)), CAST(100.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (52, N'Kem cheese mặn', N'ml', CAST(3000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (53, N'Kem trứng nướng', N'ml', CAST(3000.00 AS Decimal(12, 2)), CAST(300.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (54, N'Pudding trứng', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (55, N'Thạch cà phê', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (56, N'Thạch đào giòn', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (57, N'Thạch dừa sợi', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (58, N'Thạch vải', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (59, N'Trân châu đen', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (60, N'Trân châu hoàng kim', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
INSERT [dbo].[NguyenLieu] ([MaNguyenLieu], [TenNguyenLieu], [DonViTinh], [SoLuongTon], [MucCanhBaoToiThieu], [DangSuDung], [LoaiHang], [DaXoa]) VALUES (61, N'Trân châu trắng (3Q)', N'gam', CAST(5000.00 AS Decimal(12, 2)), CAST(500.00 AS Decimal(12, 2)), 1, N'PHA_CHE', 0)
GO
SET IDENTITY_INSERT [dbo].[NguyenLieu] OFF
GO
SET IDENTITY_INSERT [dbo].[NguoiDung] ON
GO
INSERT [dbo].[NguoiDung] ([MaNguoiDung], [TenDangNhap], [MatKhau], [HoTen], [Email], [VaiTro], [TrangThai], [DaXoa]) VALUES (1, N'quanly', N'$2a$12$3ag5Vo2uSHY8v4nY2pETsOkVuZjA5/A8if./5.7WO2/1U7M4Rd0Jy', N'Chủ quán', N'quanly@gmail.com', N'QuanLy', 1, 0)
GO
INSERT [dbo].[NguoiDung] ([MaNguoiDung], [TenDangNhap], [MatKhau], [HoTen], [Email], [VaiTro], [TrangThai], [DaXoa]) VALUES (2, N'nhanvien', N'$2a$12$EwkwXGWy0Ro0eYRHO/A15ebDrzFbBFx48THC/fKz3LHTM3lrWlwiC', N'Thu ngân', N'nhanvien@gmail.com', N'NhanVien', 1, 0)
GO
SET IDENTITY_INSERT [dbo].[NguoiDung] OFF
GO
SET IDENTITY_INSERT [dbo].[KhuyenMai] ON
GO
INSERT [dbo].[KhuyenMai] ([MaKhuyenMai], [Code], [PhanTramGiam], [NgayBatDau], [NgayKetThuc]) VALUES (0, N'SALE1212', CAST(15.00 AS Decimal(5, 2)), CAST(N'2026-12-11T00:00:00.000' AS DateTime), CAST(N'2026-12-12T23:59:59.000' AS DateTime))
GO
INSERT [dbo].[KhuyenMai] ([MaKhuyenMai], [Code], [PhanTramGiam], [NgayBatDau], [NgayKetThuc]) VALUES (1, N'KHAITRUONG10', CAST(10.00 AS Decimal(5, 2)), CAST(N'2026-12-04T00:00:00.000' AS DateTime), CAST(N'2026-12-07T23:59:59.000' AS DateTime))
GO
SET IDENTITY_INSERT [dbo].[KhuyenMai] OFF
GO
SET IDENTITY_INSERT [dbo].[DonHang] ON
GO
INSERT [dbo].[DonHang] ([MaDonHang], [MaNguoiDung], [TongTien], [PhuongThucThanhToan], [TrangThaiThanhToan], [ThoiGianTao], [LyDoHuy], [DaHoanTien], [GioHoanTien], [SoNhanMon], [TrangThaiPhucVu], [ThoiGianThanhToan], [MaNguoiThu]) VALUES (0, NULL, CAST(32000 AS Decimal(18, 0)), N'QR_TRANSFER', N'PAID', CAST(N'2026-12-03T22:17:38.010' AS DateTime), NULL, 0, NULL, 1, N'SERVED', CAST(N'2026-12-03T22:18:04.343' AS DateTime), 1)
GO
INSERT [dbo].[DonHang] ([MaDonHang], [MaNguoiDung], [TongTien], [PhuongThucThanhToan], [TrangThaiThanhToan], [ThoiGianTao], [LyDoHuy], [DaHoanTien], [GioHoanTien], [SoNhanMon], [TrangThaiPhucVu], [ThoiGianThanhToan], [MaNguoiThu]) VALUES (1, 1, CAST(25000 AS Decimal(18, 0)), N'CASH', N'PAID', CAST(N'2026-12-03T22:32:46.147' AS DateTime), NULL, 0, NULL, 2, N'SERVED', CAST(N'2026-12-03T22:32:58.930' AS DateTime), 1)
GO
INSERT [dbo].[DonHang] ([MaDonHang], [MaNguoiDung], [TongTien], [PhuongThucThanhToan], [TrangThaiThanhToan], [ThoiGianTao], [LyDoHuy], [DaHoanTien], [GioHoanTien], [SoNhanMon], [TrangThaiPhucVu], [ThoiGianThanhToan], [MaNguoiThu]) VALUES (2, NULL, CAST(54500 AS Decimal(18, 0)), N'QR_TRANSFER', N'PENDING', CAST(N'2026-12-04T09:45:29.793' AS DateTime), NULL, 0, NULL, NULL, N'WAITING', NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[DonHang] OFF
GO
SET IDENTITY_INSERT [dbo].[LoNguyenLieu] ON
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (1, 1, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(10000.00 AS Decimal(12, 2)), CAST(10000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (2, 2, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(7982.00 AS Decimal(12, 2)), CAST(7982.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (3, 3, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(12000.00 AS Decimal(12, 2)), CAST(12000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (4, 4, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(15000.00 AS Decimal(12, 2)), CAST(15000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (5, 5, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(6000.00 AS Decimal(12, 2)), CAST(6000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (6, 6, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (7, 7, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (8, 8, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (9, 9, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (10, 10, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(2000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (11, 11, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(2500.00 AS Decimal(12, 2)), CAST(2500.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (12, 12, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(15000.00 AS Decimal(12, 2)), CAST(15000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (13, 13, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (14, 14, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (15, 15, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (16, 16, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(6000.00 AS Decimal(12, 2)), CAST(6000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (17, 17, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(6000.00 AS Decimal(12, 2)), CAST(6000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (18, 18, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (19, 19, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(9840.00 AS Decimal(12, 2)), CAST(9840.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (20, 20, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(24.00 AS Decimal(12, 2)), CAST(24.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (21, 21, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(25.00 AS Decimal(12, 2)), CAST(25.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (22, 22, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(20.00 AS Decimal(12, 2)), CAST(20.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (23, 23, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(20.00 AS Decimal(12, 2)), CAST(20.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (24, 24, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(20.00 AS Decimal(12, 2)), CAST(20.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (25, 25, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(15.00 AS Decimal(12, 2)), CAST(15.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (26, 26, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(15.00 AS Decimal(12, 2)), CAST(15.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (27, 27, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(40.00 AS Decimal(12, 2)), CAST(40.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (28, 28, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(15.00 AS Decimal(12, 2)), CAST(15.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (29, 29, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(40.00 AS Decimal(12, 2)), CAST(40.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (30, 30, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(2000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (31, 31, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(200.00 AS Decimal(12, 2)), CAST(200.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (32, 32, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (33, 33, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(3000.00 AS Decimal(12, 2)), CAST(3000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (34, 34, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (35, 35, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (36, 36, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (37, 37, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (38, 38, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (39, 39, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(6000.00 AS Decimal(12, 2)), CAST(6000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (40, 40, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(2000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (41, 41, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (42, 42, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (43, 43, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (44, 44, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (45, 45, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (46, 46, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (47, 47, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (48, 48, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(4000.00 AS Decimal(12, 2)), CAST(4000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (49, 49, CAST(N'2026-12-07T16:02:11.417' AS DateTime), NULL, CAST(2000.00 AS Decimal(12, 2)), CAST(2000.00 AS Decimal(12, 2)), N'Tồn đầu kỳ (trước khi quản lý theo lô)')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (50, 50, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(3000.00 AS Decimal(12, 2)), CAST(3000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (51, 51, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(1000.00 AS Decimal(12, 2)), CAST(1000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (52, 52, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(3000.00 AS Decimal(12, 2)), CAST(3000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (53, 53, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(3000.00 AS Decimal(12, 2)), CAST(3000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (54, 54, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (55, 55, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (56, 56, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (57, 57, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (58, 58, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (59, 59, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (60, 60, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
INSERT [dbo].[LoNguyenLieu] ([MaLo], [MaNguyenLieu], [NgayNhap], [HanSuDung], [SoLuongNhap], [SoLuongCon], [GhiChu]) VALUES (61, 61, CAST(N'2026-12-07T16:02:11.760' AS DateTime), CAST(N'2027-01-06' AS Date), CAST(5000.00 AS Decimal(12, 2)), CAST(5000.00 AS Decimal(12, 2)), N'Tồn kho ban đầu')
GO
SET IDENTITY_INSERT [dbo].[LoNguyenLieu] OFF
GO
SET IDENTITY_INSERT [dbo].[TenMon] ON
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (1, 1, N'Cà phê đen đá', N'images/caphedenda.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (2, 1, N'Cà phê sữa đá', N'images/caphesuada.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (3, 1, N'Bạc xỉu đá', N'images/bacxiuda.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (4, 1, N'Cà phê muối', N'images/caphemuoi.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (5, 1, N'Cà phê cốt dừa', N'images/caphecotdua.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (6, 1, N'Cà phê trứng', N'images/caphetrung.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (7, 1, N'Americano đá', N'images/americano.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (8, 1, N'Latte nóng', N'images/lattenong.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (9, 1, N'Cappuccino', N'images/cappuccino.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (10, 1, N'Caramel Macchiato', N'images/caramelmachiato.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (11, 2, N'Trà sữa truyền thống', N'images/trasuatruyenthong.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (12, 2, N'Trà sữa trân châu đường đen', N'images/trasuatranchauduongden.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (13, 2, N'Trà sữa Matcha', N'images/trasuamatcha.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (14, 2, N'Trà sữa Oolong nướng', N'images/trasuaolongnuong.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (15, 2, N'Trà sữa Thái xanh', N'images/trasuathaixanh.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (16, 2, N'Trà sữa Thái đỏ', N'images/trasuathaido.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (17, 2, N'Trà sữa Socola kem cheese', N'images/trasuasocolakemchese.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (18, 2, N'Trà sữa Khoai môn', N'images/trasuakhoaimon.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (19, 2, N'Trà sữa Bạc hà', N'images/trasuabacha.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (20, 2, N'Trà sữa Hạt dẻ nướng', N'images/trasuahatdenuong.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (21, 3, N'Trà đào cam sả', N'images/tradaocamsa.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (22, 3, N'Trà vải hoa hồng', N'images/travaihoahong.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (23, 3, N'Trà dâu tằm pha lê', N'images/tradautamphale.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (24, 3, N'Trà chanh leo nhiệt đới', N'images/trachanhleonhietdoi.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (25, 3, N'Trà ổi hồng kem cheese', N'images/traoihongkemchese.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (26, 3, N'Trà sen vàng củ năng', N'images/trasenvangcunang.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (27, 3, N'Trà mãng cầu xiêm', N'images/tramangcauxiem.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (28, 3, N'Trà dứa bạc hà', N'images/traduabacha.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (29, 3, N'Trà táo xanh kiwi', N'images/trataoxanhkiwi.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (30, 3, N'Trà hibiscus hạt chia', N'images/trahibicushatchia.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (31, 4, N'Bánh Tiramisu', N'images/tiramisu.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (32, 4, N'Bánh Croissant bơ tỏi', N'images/croissantbotoi.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (33, 4, N'Bánh Red Velvet', N'images/redvelvet.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (34, 4, N'Bánh Mousse chanh leo', N'images/moussechanhleo.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (35, 4, N'Bánh Cheesecake dâu tây', N'images/chesecakedautay.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (36, 4, N'Bánh Brownie Socola', N'images/browniesocola.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (37, 4, N'Bánh Su kem vỏ giòn', N'images/sukemvogion.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (38, 4, N'Bánh Bông lan trứng muối', N'images/bonglantrungmuoi.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (39, 4, N'Bánh Matcha Opera', N'images/matchaopera.jpg', 1, 0, 0)
GO
INSERT [dbo].[TenMon] ([MaTenMon], [MaDanhMuc], [TenMon], [HinhAnh], [ConHang], [NgungBan], [DaXoa]) VALUES (40, 4, N'Bánh Tart trứng', N'images/tarttrung.jpg', 1, 0, 0)
GO
SET IDENTITY_INSERT [dbo].[TenMon] OFF
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 1)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 2)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 6)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 8)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 10)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 12)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 16)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 17)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 18)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 22)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 23)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 26)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 29)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 30)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 30)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 32)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 33)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (0, 38)
GO
INSERT [dbo].[KhuyenMai_Mon] ([MaKhuyenMai], [MaTenMon]) VALUES (1, 38)
GO
SET IDENTITY_INSERT [dbo].[LichSuKho] ON
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (0, 19, NULL, 1, N'NhapHang', CAST(10000.00 AS Decimal(12, 2)), CAST(N'2026-12-03T21:59:14.557' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (1, 20, NULL, 1, N'NhapHang', CAST(25.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:01:21.783' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (2, 21, NULL, 1, N'NhapHang', CAST(25.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:01:41.260' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (3, 22, NULL, 1, N'NhapHang', CAST(20.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:02:20.383' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (4, 23, NULL, 1, N'NhapHang', CAST(20.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:03:22.717' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (5, 24, NULL, 1, N'NhapHang', CAST(20.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:03:52.290' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (6, 25, NULL, 1, N'NhapHang', CAST(15.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:04:23.760' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (7, 26, NULL, 1, N'NhapHang', CAST(15.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:04:47.260' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (8, 27, NULL, 1, N'NhapHang', CAST(40.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:05:23.237' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (9, 28, NULL, 1, N'NhapHang', CAST(15.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:05:43.017' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (10, 29, NULL, 1, N'NhapHang', CAST(40.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:06:06.250' AS DateTime), N'Tồn kho ban đầu', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (11, 2, 0, NULL, N'TieuHaoTheoDon', CAST(-18.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:17:59.870' AS DateTime), N'Tự động trừ kho khi bắt đầu pha đơn hàng #0', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (12, 19, 0, NULL, N'TieuHaoTheoDon', CAST(-160.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:17:59.870' AS DateTime), N'Tự động trừ kho khi bắt đầu pha đơn hàng #0', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (13, 20, 1, NULL, N'TieuHaoTheoDon', CAST(-1.00 AS Decimal(12, 2)), CAST(N'2026-12-03T22:32:50.963' AS DateTime), N'Tự động trừ kho khi bắt đầu pha đơn hàng #1', NULL)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (14, 50, NULL, NULL, N'NhapHang', CAST(3000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 50)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (15, 51, NULL, NULL, N'NhapHang', CAST(1000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 51)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (16, 52, NULL, NULL, N'NhapHang', CAST(3000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 52)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (17, 53, NULL, NULL, N'NhapHang', CAST(3000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 53)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (18, 54, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 54)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (19, 55, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 55)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (20, 56, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 56)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (21, 57, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 57)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (22, 58, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 58)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (23, 59, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 59)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (24, 60, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 60)
GO
INSERT [dbo].[LichSuKho] ([MaLichSu], [MaNguyenLieu], [MaDonHang], [MaNguoiDung], [LoaiGiaoDich], [SoLuongThayDoi], [ThoiGian], [GhiChu], [MaLo]) VALUES (25, 61, NULL, NULL, N'NhapHang', CAST(5000.00 AS Decimal(12, 2)), CAST(N'2026-12-07T16:02:11.760' AS DateTime), N'Tồn kho ban đầu', 61)
GO
SET IDENTITY_INSERT [dbo].[LichSuKho] OFF
GO
SET IDENTITY_INSERT [dbo].[ChiTietMon] ON
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (1, 1, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (2, 2, N'M', CAST(29000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (3, 3, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (4, 4, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (5, 5, N'M', CAST(33000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (6, 6, N'M', CAST(30000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (7, 7, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (8, 8, N'M', CAST(39000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (9, 9, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (10, 10, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (11, 11, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (12, 12, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (13, 13, N'M', CAST(30000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (14, 14, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (15, 15, N'M', CAST(23000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (16, 16, N'M', CAST(23000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (17, 17, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (18, 18, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (19, 19, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (20, 20, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (21, 11, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (22, 12, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (23, 13, N'L', CAST(39000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (24, 14, N'L', CAST(37000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (25, 15, N'L', CAST(29000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (26, 16, N'L', CAST(29000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (27, 17, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (28, 18, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (29, 19, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (30, 20, N'L', CAST(40000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (31, 21, N'M', CAST(25000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (32, 22, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (33, 23, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (34, 24, N'M', CAST(29000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (35, 25, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (36, 26, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (37, 27, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (38, 28, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (39, 29, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (40, 30, N'M', CAST(38000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (41, 21, N'L', CAST(30000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (42, 22, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (43, 23, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (44, 24, N'L', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (45, 25, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (46, 26, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (47, 27, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (48, 28, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (49, 29, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (50, 30, N'L', CAST(45000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (51, 31, N'M', CAST(25000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (52, 32, N'M', CAST(22000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (53, 33, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (54, 34, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (55, 35, N'M', CAST(32000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (56, 36, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (57, 37, N'M', CAST(12000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (58, 38, N'M', CAST(25000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (59, 39, N'M', CAST(35000 AS Decimal(18, 0)), 1)
GO
INSERT [dbo].[ChiTietMon] ([MaChiTietMon], [MaTenMon], [MaKichThuoc], [GiaBan], [DangApDung]) VALUES (60, 40, N'M', CAST(15000 AS Decimal(18, 0)), 1)
GO
SET IDENTITY_INSERT [dbo].[ChiTietMon] OFF
GO
SET IDENTITY_INSERT [dbo].[ChiTietDonHang] ON
GO
INSERT [dbo].[ChiTietDonHang] ([MaChiTietDon], [MaDonHang], [MaChiTietMon], [TenMonLuu], [DonGiaBan], [SoLuong], [GhiChu]) VALUES (0, 0, 7, N'Americano đá - Mặc định', CAST(32000 AS Decimal(18, 0)), 1, N'Đá 100%, đường 30%')
GO
INSERT [dbo].[ChiTietDonHang] ([MaChiTietDon], [MaDonHang], [MaChiTietMon], [TenMonLuu], [DonGiaBan], [SoLuong], [GhiChu]) VALUES (1, 1, 58, N'Bánh Bông lan trứng muối - Mặc định', CAST(25000 AS Decimal(18, 0)), 1, NULL)
GO
INSERT [dbo].[ChiTietDonHang] ([MaChiTietDon], [MaDonHang], [MaChiTietMon], [TenMonLuu], [DonGiaBan], [SoLuong], [GhiChu]) VALUES (2, 2, 7, N'Americano đá - Mặc định', CAST(32000 AS Decimal(18, 0)), 1, N'Đá 50%, đường 50%')
GO
INSERT [dbo].[ChiTietDonHang] ([MaChiTietDon], [MaDonHang], [MaChiTietMon], [TenMonLuu], [DonGiaBan], [SoLuong], [GhiChu]) VALUES (3, 2, 58, N'Bánh Bông lan trứng muối - Mặc định', CAST(22500 AS Decimal(18, 0)), 1, NULL)
GO
SET IDENTITY_INSERT [dbo].[ChiTietDonHang] OFF
GO
SET IDENTITY_INSERT [dbo].[CongThucMon] ON
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (133, 1, NULL, 1, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (134, 1, NULL, 12, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (135, 1, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (136, 2, NULL, 1, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (137, 2, NULL, 3, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (138, 2, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (139, 3, NULL, 1, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (140, 3, NULL, 3, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (141, 3, NULL, 4, CAST(70.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (142, 3, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (143, 4, NULL, 1, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (144, 4, NULL, 5, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (145, 4, NULL, 3, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (146, 4, NULL, 30, CAST(2.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (147, 4, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (148, 5, NULL, 1, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (149, 5, NULL, 18, CAST(60.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (150, 5, NULL, 3, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (151, 5, NULL, 19, CAST(180.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (152, 6, NULL, 1, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (153, 6, NULL, 31, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (154, 6, NULL, 3, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (155, 7, NULL, 2, CAST(18.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (156, 7, NULL, 19, CAST(160.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (157, 8, NULL, 2, CAST(18.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (158, 8, NULL, 4, CAST(180.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (159, 9, NULL, 2, CAST(18.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (160, 9, NULL, 4, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (161, 9, NULL, 11, CAST(3.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (162, 10, NULL, 2, CAST(18.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (163, 10, NULL, 4, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (164, 10, NULL, 32, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (165, 10, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (166, 21, NULL, 7, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (167, 11, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (168, 21, NULL, 5, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (169, 11, NULL, 5, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (170, 21, NULL, 3, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (171, 11, NULL, 3, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (172, 21, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (173, 11, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (174, 21, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (175, 11, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (176, 22, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (177, 12, NULL, 7, CAST(8.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (178, 22, NULL, 4, CAST(170.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (179, 12, NULL, 4, CAST(130.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (180, 22, NULL, 13, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (181, 12, NULL, 13, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (182, 22, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (183, 12, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (184, 24, NULL, 8, CAST(16.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (185, 14, NULL, 8, CAST(12.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (186, 24, NULL, 5, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (187, 14, NULL, 5, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (188, 24, NULL, 12, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (189, 14, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (190, 24, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (191, 14, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (192, 25, NULL, 9, CAST(13.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (193, 15, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (194, 25, NULL, 35, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (195, 15, NULL, 35, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (196, 25, NULL, 3, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (197, 15, NULL, 3, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (198, 25, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (199, 15, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (200, 26, NULL, 7, CAST(13.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (201, 16, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (202, 26, NULL, 36, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (203, 16, NULL, 36, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (204, 26, NULL, 3, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (205, 16, NULL, 3, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (206, 26, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (207, 16, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (208, 27, NULL, 7, CAST(13.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (209, 17, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (210, 27, NULL, 11, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (211, 17, NULL, 11, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (212, 27, NULL, 4, CAST(130.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (213, 17, NULL, 4, CAST(100.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (214, 27, NULL, 6, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (215, 17, NULL, 6, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (216, 27, NULL, 30, CAST(2.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (217, 17, NULL, 30, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (218, 27, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (219, 17, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (220, 28, NULL, 7, CAST(13.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (221, 18, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (222, 28, NULL, 34, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (223, 18, NULL, 34, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (224, 28, NULL, 4, CAST(145.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (225, 18, NULL, 4, CAST(110.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (226, 28, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (227, 18, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (228, 28, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (229, 18, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (230, 29, NULL, 9, CAST(13.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (231, 19, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (232, 29, NULL, 37, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (233, 19, NULL, 37, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (234, 29, NULL, 4, CAST(145.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (235, 19, NULL, 4, CAST(110.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (236, 29, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (237, 19, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (238, 30, NULL, 8, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (239, 20, NULL, 8, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (240, 30, NULL, 38, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (241, 20, NULL, 38, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (242, 30, NULL, 5, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (243, 20, NULL, 5, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (244, 30, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (245, 20, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (246, 41, NULL, 7, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (247, 31, NULL, 7, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (248, 41, NULL, 14, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (249, 31, NULL, 14, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (250, 41, NULL, 16, CAST(60.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (251, 31, NULL, 16, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (252, 41, NULL, 39, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (253, 31, NULL, 39, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (254, 41, NULL, 40, CAST(8.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (255, 31, NULL, 40, CAST(5.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (256, 41, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (257, 31, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (258, 41, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (259, 31, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (260, 42, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (261, 32, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (262, 42, NULL, 15, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (263, 32, NULL, 15, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (264, 42, NULL, 17, CAST(60.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (265, 32, NULL, 17, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (266, 42, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (267, 32, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (268, 42, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (269, 32, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (270, 43, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (271, 33, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (272, 43, NULL, 41, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (273, 33, NULL, 41, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (274, 43, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (275, 33, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (276, 43, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (277, 33, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (278, 44, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (279, 34, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (280, 44, NULL, 42, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (281, 34, NULL, 42, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (282, 44, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (283, 34, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (284, 44, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (285, 34, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (286, 45, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (287, 35, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (288, 45, NULL, 43, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (289, 35, NULL, 43, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (290, 45, NULL, 6, CAST(40.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (291, 35, NULL, 6, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (292, 45, NULL, 30, CAST(2.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (293, 35, NULL, 30, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (294, 45, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (295, 35, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (296, 46, NULL, 8, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (297, 36, NULL, 8, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (298, 46, NULL, 44, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (299, 36, NULL, 44, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (300, 46, NULL, 45, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (301, 36, NULL, 45, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (302, 46, NULL, 6, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (303, 36, NULL, 6, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (304, 46, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (305, 36, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (306, 47, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (307, 37, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (308, 47, NULL, 46, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (309, 37, NULL, 46, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (310, 47, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (311, 37, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (312, 47, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (313, 37, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (314, 48, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (315, 38, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (316, 48, NULL, 47, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (317, 38, NULL, 47, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (318, 48, NULL, 37, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (319, 38, NULL, 37, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (320, 48, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (321, 38, NULL, 12, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (322, 48, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (323, 38, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (324, 49, NULL, 9, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (325, 39, NULL, 9, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (326, 49, NULL, 48, CAST(45.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (327, 39, NULL, 48, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (328, 49, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (329, 39, NULL, 12, CAST(15.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (330, 49, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (331, 39, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (332, 50, NULL, 33, CAST(14.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (333, 40, NULL, 33, CAST(10.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (334, 50, NULL, 49, CAST(8.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (335, 40, NULL, 49, CAST(5.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (336, 50, NULL, 12, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (337, 40, NULL, 12, CAST(20.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (338, 50, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (339, 40, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (340, 13, NULL, 10, CAST(8.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (341, 13, NULL, 4, CAST(130.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (342, 13, NULL, 3, CAST(25.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (343, 13, NULL, 19, CAST(150.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (344, 23, NULL, 10, CAST(11.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (345, 23, NULL, 4, CAST(170.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (346, 23, NULL, 3, CAST(35.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (347, 23, NULL, 19, CAST(200.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (348, 51, NULL, 21, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (349, 52, NULL, 22, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (350, 53, NULL, 28, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (351, 54, NULL, 26, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (352, 55, NULL, 25, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (353, 56, NULL, 23, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (354, 57, NULL, 27, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (355, 58, NULL, 20, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (356, 59, NULL, 24, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (357, 60, NULL, 29, CAST(1.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (358, NULL, 1, 59, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (359, NULL, 2, 61, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (360, NULL, 3, 60, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (361, NULL, 4, 56, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (362, NULL, 5, 58, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (363, NULL, 6, 57, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (364, NULL, 7, 55, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (365, NULL, 8, 54, CAST(50.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (366, NULL, 9, 52, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (367, NULL, 10, 53, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (368, NULL, 11, 50, CAST(30.00 AS Decimal(10, 2)))
GO
INSERT [dbo].[CongThucMon] ([MaCongThuc], [MaChiTietMon], [MaTopping], [MaNguyenLieu], [LuongSuDung]) VALUES (369, NULL, 12, 51, CAST(10.00 AS Decimal(10, 2)))
GO
SET IDENTITY_INSERT [dbo].[CongThucMon] OFF
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__NguoiDun__55F68FC0297B00F9]    Script Date: 12/8/2026 11:25:43 AM ******/
ALTER TABLE [dbo].[NguoiDung] ADD UNIQUE NONCLUSTERED 
(
	[TenDangNhap] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_NguoiDung_Email]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_NguoiDung_Email] ON [dbo].[NguoiDung]
(
	[Email] ASC
)
WHERE ([Email] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_NguoiDung_MotQuanLy]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_NguoiDung_MotQuanLy] ON [dbo].[NguoiDung]
(
	[VaiTro] ASC
)
WHERE ([VaiTro]=N'QuanLy' AND [DaXoa]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__KhuyenMa__A25C5AA78B23E74A]    Script Date: 12/8/2026 11:25:43 AM ******/
ALTER TABLE [dbo].[KhuyenMai] ADD UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_GioHoanTien]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_GioHoanTien] ON [dbo].[DonHang]
(
	[GioHoanTien] ASC
)
WHERE ([DaHoanTien]=(1) AND [GioHoanTien] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_SoNhanMon]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_SoNhanMon] ON [dbo].[DonHang]
(
	[SoNhanMon] ASC
)
WHERE ([SoNhanMon] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_ThoiGianTao]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_ThoiGianTao] ON [dbo].[DonHang]
(
	[ThoiGianTao] DESC,
	[MaDonHang] DESC
)
INCLUDE([TrangThaiThanhToan]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_ThoiGianThanhToan]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_ThoiGianThanhToan] ON [dbo].[DonHang]
(
	[ThoiGianThanhToan] ASC
)
INCLUDE([TrangThaiThanhToan],[PhuongThucThanhToan],[TongTien]) 
WHERE ([ThoiGianThanhToan] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_TongTien]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_TongTien] ON [dbo].[DonHang]
(
	[TongTien] ASC,
	[MaDonHang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_DonHang_TongTien_MaGiam]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_TongTien_MaGiam] ON [dbo].[DonHang]
(
	[TongTien] ASC,
	[MaDonHang] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_DonHang_TrangThai_ThoiGianTao]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_TrangThai_ThoiGianTao] ON [dbo].[DonHang]
(
	[TrangThaiThanhToan] ASC,
	[ThoiGianTao] DESC,
	[MaDonHang] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_DonHang_TrangThaiPhucVu]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_DonHang_TrangThaiPhucVu] ON [dbo].[DonHang]
(
	[TrangThaiPhucVu] ASC,
	[ThoiGianTao] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_DonHang_SoNhanMon_DangGiu]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_DonHang_SoNhanMon_DangGiu] ON [dbo].[DonHang]
(
	[SoNhanMon] ASC
)
WHERE ([SoNhanMon] IS NOT NULL AND ([TrangThaiPhucVu] IN ('WAITING', 'PREPARING')) AND [TrangThaiThanhToan]<>'CANCELLED')
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_LoNguyenLieu_ConHang]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_LoNguyenLieu_ConHang] ON [dbo].[LoNguyenLieu]
(
	[MaNguyenLieu] ASC,
	[HanSuDung] ASC
)
INCLUDE([SoLuongCon]) 
WHERE ([SoLuongCon]>(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_KhuyenMaiMon_TenMon]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_KhuyenMaiMon_TenMon] ON [dbo].[KhuyenMai_Mon]
(
	[MaTenMon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_LichSuKho_Loai_ThoiGian]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_LichSuKho_Loai_ThoiGian] ON [dbo].[LichSuKho]
(
	[LoaiGiaoDich] ASC,
	[ThoiGian] ASC
)
INCLUDE([MaNguyenLieu],[SoLuongThayDoi]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_LichSuKho_MaDonHang]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_LichSuKho_MaDonHang] ON [dbo].[LichSuKho]
(
	[MaDonHang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_LichSuKho_NguyenLieu_ThoiGian]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_LichSuKho_NguyenLieu_ThoiGian] ON [dbo].[LichSuKho]
(
	[MaNguyenLieu] ASC,
	[ThoiGian] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_LichSuKho_ThoiGian]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_LichSuKho_ThoiGian] ON [dbo].[LichSuKho]
(
	[ThoiGian] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_TenMon_KichThuoc]    Script Date: 12/8/2026 11:25:43 AM ******/
ALTER TABLE [dbo].[ChiTietMon] ADD  CONSTRAINT [UQ_TenMon_KichThuoc] UNIQUE NONCLUSTERED 
(
	[MaTenMon] ASC,
	[MaKichThuoc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_ChiTietDonHang_MaDonHang]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE NONCLUSTERED INDEX [IX_ChiTietDonHang_MaDonHang] ON [dbo].[ChiTietDonHang]
(
	[MaDonHang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_CongThuc_ChiTietMon]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_CongThuc_ChiTietMon] ON [dbo].[CongThucMon]
(
	[MaChiTietMon] ASC,
	[MaNguyenLieu] ASC
)
WHERE ([MaChiTietMon] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_CongThuc_Topping]    Script Date: 12/8/2026 11:25:43 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_CongThuc_Topping] ON [dbo].[CongThucMon]
(
	[MaTopping] ASC,
	[MaNguyenLieu] ASC
)
WHERE ([MaTopping] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_ChiTietDon_Topping]    Script Date: 12/8/2026 11:25:43 AM ******/
ALTER TABLE [dbo].[ChiTietDonHang_Topping] ADD  CONSTRAINT [UQ_ChiTietDon_Topping] UNIQUE NONCLUSTERED 
(
	[MaChiTietDon] ASC,
	[MaTopping] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Topping] ADD  DEFAULT ((0)) FOR [GiaThem]
GO
ALTER TABLE [dbo].[Topping] ADD  DEFAULT ((1)) FOR [ConHang]
GO
ALTER TABLE [dbo].[Topping] ADD  DEFAULT ((0)) FOR [NgungBan]
GO
ALTER TABLE [dbo].[Topping] ADD  CONSTRAINT [DF_Topping_DaXoa]  DEFAULT ((0)) FOR [DaXoa]
GO
ALTER TABLE [dbo].[DanhMuc] ADD  CONSTRAINT [DF_DanhMuc_KieuMon]  DEFAULT ('THEO_SIZE') FOR [KieuMon]
GO
ALTER TABLE [dbo].[DanhMuc] ADD  CONSTRAINT [DF_DanhMuc_DaXoa]  DEFAULT ((0)) FOR [DaXoa]
GO
ALTER TABLE [dbo].[NguyenLieu] ADD  DEFAULT ((0)) FOR [SoLuongTon]
GO
ALTER TABLE [dbo].[NguyenLieu] ADD  DEFAULT ((10)) FOR [MucCanhBaoToiThieu]
GO
ALTER TABLE [dbo].[NguyenLieu] ADD  DEFAULT ((1)) FOR [DangSuDung]
GO
ALTER TABLE [dbo].[NguyenLieu] ADD  CONSTRAINT [DF_NguyenLieu_LoaiHang]  DEFAULT ('PHA_CHE') FOR [LoaiHang]
GO
ALTER TABLE [dbo].[NguyenLieu] ADD  CONSTRAINT [DF_NguyenLieu_DaXoa]  DEFAULT ((0)) FOR [DaXoa]
GO
ALTER TABLE [dbo].[NguoiDung] ADD  DEFAULT (N'NhanVien') FOR [VaiTro]
GO
ALTER TABLE [dbo].[NguoiDung] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[NguoiDung] ADD  CONSTRAINT [DF_NguoiDung_DaXoa]  DEFAULT ((0)) FOR [DaXoa]
GO
ALTER TABLE [dbo].[DonHang] ADD  DEFAULT ((0)) FOR [TongTien]
GO
ALTER TABLE [dbo].[DonHang] ADD  DEFAULT ('PENDING') FOR [TrangThaiThanhToan]
GO
ALTER TABLE [dbo].[DonHang] ADD  CONSTRAINT [DF_DonHang_ThoiGianTao]  DEFAULT (dateadd(hour,(7),sysutcdatetime())) FOR [ThoiGianTao]
GO
ALTER TABLE [dbo].[DonHang] ADD  DEFAULT ((0)) FOR [DaHoanTien]
GO
ALTER TABLE [dbo].[DonHang] ADD  CONSTRAINT [DF_DonHang_TrangThaiPhucVu]  DEFAULT ('WAITING') FOR [TrangThaiPhucVu]
GO
ALTER TABLE [dbo].[LoNguyenLieu] ADD  CONSTRAINT [DF_LoNguyenLieu_NgayNhap]  DEFAULT (dateadd(hour,(7),sysutcdatetime())) FOR [NgayNhap]
GO
ALTER TABLE [dbo].[TenMon] ADD  DEFAULT ((1)) FOR [ConHang]
GO
ALTER TABLE [dbo].[TenMon] ADD  DEFAULT ((0)) FOR [NgungBan]
GO
ALTER TABLE [dbo].[TenMon] ADD  CONSTRAINT [DF_TenMon_DaXoa]  DEFAULT ((0)) FOR [DaXoa]
GO
ALTER TABLE [dbo].[LichSuKho] ADD  CONSTRAINT [DF_LichSuKho_ThoiGian]  DEFAULT (dateadd(hour,(7),sysutcdatetime())) FOR [ThoiGian]
GO
ALTER TABLE [dbo].[ChiTietMon] ADD  DEFAULT ((1)) FOR [DangApDung]
GO
ALTER TABLE [dbo].[DonHang]  WITH CHECK ADD  CONSTRAINT [FK_DonHang_NguoiDung] FOREIGN KEY([MaNguoiDung])
REFERENCES [dbo].[NguoiDung] ([MaNguoiDung])
GO
ALTER TABLE [dbo].[DonHang] CHECK CONSTRAINT [FK_DonHang_NguoiDung]
GO
ALTER TABLE [dbo].[DonHang]  WITH CHECK ADD  CONSTRAINT [FK_DonHang_NguoiThu] FOREIGN KEY([MaNguoiThu])
REFERENCES [dbo].[NguoiDung] ([MaNguoiDung])
GO
ALTER TABLE [dbo].[DonHang] CHECK CONSTRAINT [FK_DonHang_NguoiThu]
GO
ALTER TABLE [dbo].[LoNguyenLieu]  WITH CHECK ADD  CONSTRAINT [FK_LoNguyenLieu_NguyenLieu] FOREIGN KEY([MaNguyenLieu])
REFERENCES [dbo].[NguyenLieu] ([MaNguyenLieu])
GO
ALTER TABLE [dbo].[LoNguyenLieu] CHECK CONSTRAINT [FK_LoNguyenLieu_NguyenLieu]
GO
ALTER TABLE [dbo].[TenMon]  WITH CHECK ADD  CONSTRAINT [FK_TenMon_DanhMuc] FOREIGN KEY([MaDanhMuc])
REFERENCES [dbo].[DanhMuc] ([MaDanhMuc])
GO
ALTER TABLE [dbo].[TenMon] CHECK CONSTRAINT [FK_TenMon_DanhMuc]
GO
ALTER TABLE [dbo].[KhuyenMai_Mon]  WITH CHECK ADD  CONSTRAINT [FK_KhuyenMaiMon_KhuyenMai] FOREIGN KEY([MaKhuyenMai])
REFERENCES [dbo].[KhuyenMai] ([MaKhuyenMai])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[KhuyenMai_Mon] CHECK CONSTRAINT [FK_KhuyenMaiMon_KhuyenMai]
GO
ALTER TABLE [dbo].[KhuyenMai_Mon]  WITH CHECK ADD  CONSTRAINT [FK_KhuyenMaiMon_TenMon] FOREIGN KEY([MaTenMon])
REFERENCES [dbo].[TenMon] ([MaTenMon])
GO
ALTER TABLE [dbo].[KhuyenMai_Mon] CHECK CONSTRAINT [FK_KhuyenMaiMon_TenMon]
GO
ALTER TABLE [dbo].[LichSuKho]  WITH CHECK ADD  CONSTRAINT [FK_LichSuKho_DonHang] FOREIGN KEY([MaDonHang])
REFERENCES [dbo].[DonHang] ([MaDonHang])
GO
ALTER TABLE [dbo].[LichSuKho] CHECK CONSTRAINT [FK_LichSuKho_DonHang]
GO
ALTER TABLE [dbo].[LichSuKho]  WITH CHECK ADD  CONSTRAINT [FK_LichSuKho_Lo] FOREIGN KEY([MaLo])
REFERENCES [dbo].[LoNguyenLieu] ([MaLo])
GO
ALTER TABLE [dbo].[LichSuKho] CHECK CONSTRAINT [FK_LichSuKho_Lo]
GO
ALTER TABLE [dbo].[LichSuKho]  WITH CHECK ADD  CONSTRAINT [FK_LichSuKho_NguoiDung] FOREIGN KEY([MaNguoiDung])
REFERENCES [dbo].[NguoiDung] ([MaNguoiDung])
GO
ALTER TABLE [dbo].[LichSuKho] CHECK CONSTRAINT [FK_LichSuKho_NguoiDung]
GO
ALTER TABLE [dbo].[LichSuKho]  WITH CHECK ADD  CONSTRAINT [FK_LichSuKho_NguyenLieu] FOREIGN KEY([MaNguyenLieu])
REFERENCES [dbo].[NguyenLieu] ([MaNguyenLieu])
GO
ALTER TABLE [dbo].[LichSuKho] CHECK CONSTRAINT [FK_LichSuKho_NguyenLieu]
GO
ALTER TABLE [dbo].[ChiTietMon]  WITH CHECK ADD  CONSTRAINT [FK_ChiTietMon_KichThuoc] FOREIGN KEY([MaKichThuoc])
REFERENCES [dbo].[KichThuoc] ([MaKichThuoc])
GO
ALTER TABLE [dbo].[ChiTietMon] CHECK CONSTRAINT [FK_ChiTietMon_KichThuoc]
GO
ALTER TABLE [dbo].[ChiTietMon]  WITH CHECK ADD  CONSTRAINT [FK_ChiTietMon_TenMon] FOREIGN KEY([MaTenMon])
REFERENCES [dbo].[TenMon] ([MaTenMon])
GO
ALTER TABLE [dbo].[ChiTietMon] CHECK CONSTRAINT [FK_ChiTietMon_TenMon]
GO
ALTER TABLE [dbo].[ChiTietDonHang]  WITH CHECK ADD  CONSTRAINT [FK_ChiTietDon_ChiTietMon] FOREIGN KEY([MaChiTietMon])
REFERENCES [dbo].[ChiTietMon] ([MaChiTietMon])
GO
ALTER TABLE [dbo].[ChiTietDonHang] CHECK CONSTRAINT [FK_ChiTietDon_ChiTietMon]
GO
ALTER TABLE [dbo].[ChiTietDonHang]  WITH CHECK ADD  CONSTRAINT [FK_ChiTietDon_DonHang] FOREIGN KEY([MaDonHang])
REFERENCES [dbo].[DonHang] ([MaDonHang])
GO
ALTER TABLE [dbo].[ChiTietDonHang] CHECK CONSTRAINT [FK_ChiTietDon_DonHang]
GO
ALTER TABLE [dbo].[CongThucMon]  WITH CHECK ADD  CONSTRAINT [FK_CongThuc_ChiTietMon] FOREIGN KEY([MaChiTietMon])
REFERENCES [dbo].[ChiTietMon] ([MaChiTietMon])
GO
ALTER TABLE [dbo].[CongThucMon] CHECK CONSTRAINT [FK_CongThuc_ChiTietMon]
GO
ALTER TABLE [dbo].[CongThucMon]  WITH CHECK ADD  CONSTRAINT [FK_CongThuc_NguyenLieu] FOREIGN KEY([MaNguyenLieu])
REFERENCES [dbo].[NguyenLieu] ([MaNguyenLieu])
GO
ALTER TABLE [dbo].[CongThucMon] CHECK CONSTRAINT [FK_CongThuc_NguyenLieu]
GO
ALTER TABLE [dbo].[CongThucMon]  WITH CHECK ADD  CONSTRAINT [FK_CongThuc_Topping] FOREIGN KEY([MaTopping])
REFERENCES [dbo].[Topping] ([MaTopping])
GO
ALTER TABLE [dbo].[CongThucMon] CHECK CONSTRAINT [FK_CongThuc_Topping]
GO
ALTER TABLE [dbo].[ChiTietDonHang_Topping]  WITH CHECK ADD  CONSTRAINT [FK_CTDH_Topping_ChiTietDon] FOREIGN KEY([MaChiTietDon])
REFERENCES [dbo].[ChiTietDonHang] ([MaChiTietDon])
GO
ALTER TABLE [dbo].[ChiTietDonHang_Topping] CHECK CONSTRAINT [FK_CTDH_Topping_ChiTietDon]
GO
ALTER TABLE [dbo].[ChiTietDonHang_Topping]  WITH CHECK ADD  CONSTRAINT [FK_CTDH_Topping_Topping] FOREIGN KEY([MaTopping])
REFERENCES [dbo].[Topping] ([MaTopping])
GO
ALTER TABLE [dbo].[ChiTietDonHang_Topping] CHECK CONSTRAINT [FK_CTDH_Topping_Topping]
GO
ALTER TABLE [dbo].[Topping]  WITH CHECK ADD CHECK  (([GiaThem]>=(0)))
GO
ALTER TABLE [dbo].[DanhMuc]  WITH CHECK ADD  CONSTRAINT [CK_DanhMuc_KieuMon] CHECK  (([KieuMon]='BAN_SAN' OR [KieuMon]='CONG_THUC_CO_DINH' OR [KieuMon]='THEO_SIZE'))
GO
ALTER TABLE [dbo].[DanhMuc] CHECK CONSTRAINT [CK_DanhMuc_KieuMon]
GO
ALTER TABLE [dbo].[NguyenLieu]  WITH CHECK ADD  CONSTRAINT [CK_NguyenLieu_LoaiHang] CHECK  (([LoaiHang]='BAN_SAN' OR [LoaiHang]='PHA_CHE'))
GO
ALTER TABLE [dbo].[NguyenLieu] CHECK CONSTRAINT [CK_NguyenLieu_LoaiHang]
GO
ALTER TABLE [dbo].[NguyenLieu]  WITH CHECK ADD  CONSTRAINT [CK_NguyenLieu_SoLuongTon] CHECK  (([SoLuongTon]>=(0)))
GO
ALTER TABLE [dbo].[NguyenLieu] CHECK CONSTRAINT [CK_NguyenLieu_SoLuongTon]
GO
ALTER TABLE [dbo].[KhuyenMai]  WITH CHECK ADD CHECK  (([PhanTramGiam]>(0) AND [PhanTramGiam]<=(100)))
GO
ALTER TABLE [dbo].[DonHang]  WITH CHECK ADD  CONSTRAINT [CK_DonHang_SoNhanMon] CHECK  (([SoNhanMon] IS NULL OR [SoNhanMon]>=(1) AND [SoNhanMon]<=(50)))
GO
ALTER TABLE [dbo].[DonHang] CHECK CONSTRAINT [CK_DonHang_SoNhanMon]
GO
ALTER TABLE [dbo].[DonHang]  WITH CHECK ADD  CONSTRAINT [CK_DonHang_TrangThaiPhucVu] CHECK  (([TrangThaiPhucVu]='SERVED' OR [TrangThaiPhucVu]='PREPARING' OR [TrangThaiPhucVu]='WAITING'))
GO
ALTER TABLE [dbo].[DonHang] CHECK CONSTRAINT [CK_DonHang_TrangThaiPhucVu]
GO
ALTER TABLE [dbo].[LoNguyenLieu]  WITH CHECK ADD  CONSTRAINT [CK_LoNguyenLieu_SoLuong] CHECK  (([SoLuongNhap]>(0) AND [SoLuongCon]>=(0) AND [SoLuongCon]<=[SoLuongNhap]))
GO
ALTER TABLE [dbo].[LoNguyenLieu] CHECK CONSTRAINT [CK_LoNguyenLieu_SoLuong]
GO
ALTER TABLE [dbo].[ChiTietMon]  WITH CHECK ADD CHECK  (([GiaBan]>=(0)))
GO
ALTER TABLE [dbo].[ChiTietDonHang]  WITH CHECK ADD CHECK  (([SoLuong]>(0)))
GO
ALTER TABLE [dbo].[CongThucMon]  WITH CHECK ADD CHECK  (([LuongSuDung]>(0)))
GO
ALTER TABLE [dbo].[CongThucMon]  WITH CHECK ADD  CONSTRAINT [CK_CongThuc_DoiTuong] CHECK  (([MaChiTietMon] IS NOT NULL AND [MaTopping] IS NULL OR [MaChiTietMon] IS NULL AND [MaTopping] IS NOT NULL))
GO
ALTER TABLE [dbo].[CongThucMon] CHECK CONSTRAINT [CK_CongThuc_DoiTuong]
GO
/****** Object:  StoredProcedure [dbo].[sp_ThanhToan]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- ---------------------------------------------------------------------------- Thu tiền + cộng dồn bảng tổng hợp
CREATE   PROCEDURE [dbo].[sp_ThanhToan]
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
/****** Object:  StoredProcedure [dbo].[sp_BatDauPhaVaTruKho]    Script Date: 12/8/2026 11:25:43 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- ---------------------------------------------------------------- 4. Trừ kho theo lô khi bắt đầu pha
CREATE   PROCEDURE sp_BatDauPhaVaTruKho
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
USE [master]
GO
ALTER DATABASE [QuanCaPheDB_KiemThu] SET  READ_WRITE 
GO
GO

USE [QuanCaPheDB_KiemThu]
GO
-- =====================================================================================================================
-- DỮ LIỆU TIỀN ĐIỀU KIỆN cho file test case docs/kiem-thu/test-case-web-admin-08-12-2026.xlsx
-- Chỉ chạy SAU dữ liệu gốc CoffeeShopDB_Final.sql, chỉ trên CSDL kiểm thử. Không sửa dữ liệu gốc, chỉ THÊM:
--   1. Danh mục trống "Sinh tố"                               → DM-04
--   2. Hai nguyên liệu không nằm trong công thức: "Bột Vani"   → KHO-14 (xóa), "Bột Quế" → KHO-15 (ngừng sử dụng)
--   3. Siro Hạt dẻ nướng tồn 0 (xuất hủy hết)                  → MON-09, MON-10 (Trà sữa Hạt dẻ nướng thiếu nguyên liệu)
--   4. Lô Bột Matcha Nhật Bản hết hạn sau 2 ngày               → KHO-07, KHO-10
--   5. Lô Đào ngâm đóng hộp đã hết hạn hôm qua, còn hàng       → KHO-08
--      Lô Vải ngâm đóng hộp đã hết hạn 2 ngày trước, còn hàng   → KHO-10 (vẫn còn sau khi KHO-08 xuất hủy lô Đào ngâm)
--   6. Đơn hôm nay đã thu, đã phục vụ: 2 Cà phê sữa đá         → MON-13 (món đã bán, không còn trong đơn chưa xong)
--   7. Đơn hôm nay chưa thu, chờ phục vụ: Trà sữa truyền thống
--      size M + Trân châu đen + Trân châu trắng (3Q)            → DON-05, MON-14
-- Mọi ngày tính theo giờ Việt Nam lúc chạy script (giống sp_ThanhToan / backend). Giá món trong đơn = giá sau khuyến mãi
-- đang chạy lúc tạo (giống backend Mapping.GiaSauGiam).
-- Kiểm tra sai → SET NOEXEC ON: mọi batch sau đều bị bỏ qua (kể cả chạy riêng file này trong SSMS / sqlcmd không có -b).
-- Không có câu USE: tao-db-kiem-thu.ps1 gắn file này sau dữ liệu gốc kèm USE đúng CSDL kiểm thử.
-- =====================================================================================================================
IF DB_NAME() NOT LIKE 'QuanCaPheDB[_]%'
BEGIN
    RAISERROR(N'Chỉ chạy trên CSDL kiểm thử QuanCaPheDB_<tên>, không chạy trên QuanCaPheDB thật. Không có gì được ghi.', 16, 1);
    SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF EXISTS (SELECT 1 FROM DanhMuc WHERE TenDanhMuc = N'Sinh tố')
BEGIN
    RAISERROR(N'CSDL này đã có dữ liệu tiền điều kiện. Tạo lại CSDL kiểm thử từ đầu rồi chạy lại. Không có gì được ghi.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @HomNay DATE = CAST(@Now AS DATE);
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaNL INT, @MaLo INT, @SoLuong DECIMAL(12, 2);

BEGIN TRANSACTION;

-- 1. Danh mục trống (không có món) → xóa được
INSERT INTO DanhMuc (TenDanhMuc, KieuMon, DaXoa) VALUES (N'Sinh tố', 'CONG_THUC_CO_DINH', 0);

-- 2. Hai nguyên liệu pha chế không có trong công thức nào, mỗi cái một lô 500 g còn hạn
DECLARE @MoiNL TABLE (Ten NVARCHAR(100) PRIMARY KEY);
INSERT INTO @MoiNL (Ten) VALUES (N'Bột Vani'), (N'Bột Quế');
DECLARE @Ten NVARCHAR(100) = (SELECT MIN(Ten) FROM @MoiNL);
WHILE @Ten IS NOT NULL
BEGIN
    INSERT INTO NguyenLieu (TenNguyenLieu, DonViTinh, SoLuongTon, MucCanhBaoToiThieu, DangSuDung, LoaiHang, DaXoa)
    VALUES (@Ten, N'gam', 500, 100, 1, 'PHA_CHE', 0);
    SET @MaNL = SCOPE_IDENTITY();
    INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
    VALUES (@MaNL, @Now, DATEADD(DAY, 60, @HomNay), 500, 500, NULL);
    SET @MaLo = SCOPE_IDENTITY();
    INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
    VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', 500, @Now, NULL, @MaLo);
    SET @Ten = (SELECT MIN(Ten) FROM @MoiNL WHERE Ten > @Ten);
END

-- 3. Siro Hạt dẻ nướng: xuất hủy hết từng lô → tồn 0, Trà sữa Hạt dẻ nướng thiếu nguyên liệu
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Siro Hạt dẻ nướng');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Siro Hạt dẻ nướng" trong dữ liệu gốc.', 1;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
SELECT MaNguyenLieu, NULL, @QuanLy, N'XuatHuy', -SoLuongCon, @Now, N'Đổ vỡ', MaLo
FROM LoNguyenLieu WHERE MaNguyenLieu = @MaNL AND SoLuongCon > 0;
UPDATE LoNguyenLieu SET SoLuongCon = 0 WHERE MaNguyenLieu = @MaNL;
UPDATE NguyenLieu SET SoLuongTon = 0 WHERE MaNguyenLieu = @MaNL;

-- 4. Bột Matcha Nhật Bản: thêm lô 500 g hết hạn sau 2 ngày (≤ 3 ngày → "Sắp hết hạn")
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Bột Matcha Nhật Bản');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Bột Matcha Nhật Bản" trong dữ liệu gốc.', 1;
SET @SoLuong = 500;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -5, @Now), DATEADD(DAY, 2, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -5, @Now), NULL, @MaLo);

-- 5. Đào ngâm đóng hộp: thêm lô 1.000 gram đã hết hạn hôm qua, còn nguyên → "Có hàng hết hạn", xuất hủy được
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Đào ngâm đóng hộp');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Đào ngâm đóng hộp" trong dữ liệu gốc.', 1;
SET @SoLuong = 1000;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -10, @Now), DATEADD(DAY, -1, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -10, @Now), NULL, @MaLo);

-- Vải ngâm đóng hộp: thêm lô 500 gram đã hết hạn 2 ngày trước, còn nguyên → lọc "Có hàng hết hạn" vẫn có dữ liệu sau KHO-08
SET @MaNL = (SELECT MaNguyenLieu FROM NguyenLieu WHERE TenNguyenLieu = N'Vải ngâm đóng hộp');
IF @MaNL IS NULL THROW 50000, N'Không thấy nguyên liệu "Vải ngâm đóng hộp" trong dữ liệu gốc.', 1;
SET @SoLuong = 500;
INSERT INTO LoNguyenLieu (MaNguyenLieu, NgayNhap, HanSuDung, SoLuongNhap, SoLuongCon, GhiChu)
VALUES (@MaNL, DATEADD(DAY, -12, @Now), DATEADD(DAY, -2, @HomNay), @SoLuong, @SoLuong, NULL);
SET @MaLo = SCOPE_IDENTITY();
UPDATE NguyenLieu SET SoLuongTon = SoLuongTon + @SoLuong WHERE MaNguyenLieu = @MaNL;
INSERT INTO LichSuKho (MaNguyenLieu, MaDonHang, MaNguoiDung, LoaiGiaoDich, SoLuongThayDoi, ThoiGian, GhiChu, MaLo)
VALUES (@MaNL, NULL, @QuanLy, N'NhapHang', @SoLuong, DATEADD(DAY, -12, @Now), NULL, @MaLo);

COMMIT TRANSACTION;
GO

-- 6. Đơn hôm nay: 2 Cà phê sữa đá → bắt đầu pha (trừ kho theo lô) → thu tiền mặt (cộng bảng tổng hợp) → đã phục vụ
DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaCtm INT, @Gia DECIMAL(18, 0), @MaDon INT;

SELECT @MaCtm = ct.MaChiTietMon, @Gia = ct.GiaBan
FROM ChiTietMon ct JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
WHERE m.TenMon = N'Cà phê sữa đá' AND ct.DangApDung = 1;
IF @MaCtm IS NULL THROW 50000, N'Không thấy giá đang áp dụng của "Cà phê sữa đá".', 1;
-- Giá sau khuyến mãi đang chạy (giống Mapping.GiaSauGiam: làm tròn tới đồng)
SELECT TOP 1 @Gia = ROUND(@Gia * (100 - km.PhanTramGiam) / 100, 0)
FROM KhuyenMai km JOIN KhuyenMai_Mon kmm ON kmm.MaKhuyenMai = km.MaKhuyenMai
JOIN ChiTietMon ct ON ct.MaTenMon = kmm.MaTenMon
WHERE ct.MaChiTietMon = @MaCtm AND @Now BETWEEN km.NgayBatDau AND km.NgayKetThuc;

BEGIN TRANSACTION;
INSERT INTO DonHang (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao, DaHoanTien, TrangThaiPhucVu)
VALUES (@QuanLy, @Gia * 2, 'CASH', 'PENDING', DATEADD(MINUTE, -30, @Now), 0, 'WAITING');
SET @MaDon = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
VALUES (@MaDon, @MaCtm, N'Cà phê sữa đá', @Gia, 2, NULL);
COMMIT TRANSACTION;

EXEC sp_BatDauPhaVaTruKho @MaDonHang = @MaDon;
EXEC sp_ThanhToan @MaDonHang = @MaDon, @MaNguoiThu = @QuanLy, @PhuongThucThanhToan = 'CASH';
UPDATE DonHang SET TrangThaiPhucVu = 'SERVED' WHERE MaDonHang = @MaDon;
GO

-- 7. Đơn hôm nay chưa thu, chờ phục vụ: Trà sữa truyền thống size M + Trân châu đen + Trân châu trắng (3Q)
DECLARE @Now DATETIME = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @QuanLy INT = (SELECT MaNguoiDung FROM NguoiDung WHERE TenDangNhap = 'quanly');
DECLARE @MaCtm INT, @Gia DECIMAL(18, 0), @MaDon INT, @MaCtd INT;
DECLARE @Tp1 INT, @GiaTp1 DECIMAL(18, 0), @Tp2 INT, @GiaTp2 DECIMAL(18, 0);

SELECT @MaCtm = ct.MaChiTietMon, @Gia = ct.GiaBan
FROM ChiTietMon ct JOIN TenMon m ON m.MaTenMon = ct.MaTenMon
WHERE m.TenMon = N'Trà sữa truyền thống' AND ct.MaKichThuoc = 'M' AND ct.DangApDung = 1;
SELECT @Tp1 = MaTopping, @GiaTp1 = GiaThem FROM Topping WHERE TenTopping = N'Trân châu đen';
SELECT @Tp2 = MaTopping, @GiaTp2 = GiaThem FROM Topping WHERE TenTopping = N'Trân châu trắng (3Q)';
IF @MaCtm IS NULL OR @Tp1 IS NULL OR @Tp2 IS NULL
    THROW 50000, N'Không thấy "Trà sữa truyền thống" size M hoặc topping Trân châu đen / Trân châu trắng (3Q).', 1;
-- Giá sau khuyến mãi đang chạy (giống Mapping.GiaSauGiam: làm tròn tới đồng)
SELECT TOP 1 @Gia = ROUND(@Gia * (100 - km.PhanTramGiam) / 100, 0)
FROM KhuyenMai km JOIN KhuyenMai_Mon kmm ON kmm.MaKhuyenMai = km.MaKhuyenMai
JOIN ChiTietMon ct ON ct.MaTenMon = kmm.MaTenMon
WHERE ct.MaChiTietMon = @MaCtm AND @Now BETWEEN km.NgayBatDau AND km.NgayKetThuc;

BEGIN TRANSACTION;
INSERT INTO DonHang (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao, DaHoanTien, TrangThaiPhucVu)
VALUES (@QuanLy, @Gia + @GiaTp1 + @GiaTp2, 'CASH', 'PENDING', DATEADD(MINUTE, -10, @Now), 0, 'WAITING');
SET @MaDon = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
VALUES (@MaDon, @MaCtm, N'Trà sữa truyền thống - Size M', @Gia, 1, N'Ít đá');
SET @MaCtd = SCOPE_IDENTITY();
INSERT INTO ChiTietDonHang_Topping (MaChiTietDon, MaTopping, TenToppingLuu, DonGiaTopping)
VALUES (@MaCtd, @Tp1, N'Trân châu đen', @GiaTp1), (@MaCtd, @Tp2, N'Trân châu trắng (3Q)', @GiaTp2);
COMMIT TRANSACTION;
GO

PRINT N'Đã thêm dữ liệu tiền điều kiện cho file test case 08/12.';
GO
SET NOEXEC OFF;
GO
