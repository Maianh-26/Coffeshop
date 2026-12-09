<#
.SYNOPSIS
  Sinh file QuanCaPheDB_KiemThu.sql (bản sao dữ liệu gốc + dữ liệu tiền điều kiện của test case) rồi tạo lại CSDL kiểm thử
  từ file đó — KHÔNG đụng QuanCaPheDB thật.

.DESCRIPTION
  QuanCaPheDB_KiemThu.sql = 01-Backend-api/database/CoffeeShopDB_Final.sql (cấu trúc + dữ liệu gốc, đổi tên CSDL thành $TenDb)
  + du-lieu-tien-dieu-kien.sql (dữ liệu tiền điều kiện của docs/kiem-thu/test-case-web-admin-08-12-2026.xlsx).
  File sinh ra nằm cạnh script này, chạy được bằng sqlcmd hoặc mở trong SSMS rồi Execute. Không sửa tay file sinh ra:
  sửa Final / du-lieu-tien-dieu-kien.sql rồi chạy lại script này.

.EXAMPLE
  ./tao-db-kiem-thu.ps1              # sinh file + tạo lại CSDL QuanCaPheDB_KiemThu
  ./tao-db-kiem-thu.ps1 -ChiSinhFile # chỉ sinh lại file QuanCaPheDB_KiemThu.sql, không chạy
#>
param(
    [string]$MayChu = ".",
    [string]$TenDb = "QuanCaPheDB_KiemThu",
    [switch]$ChiSinhFile
)

$ErrorActionPreference = "Stop"
# Chỉ nhận tên CSDL kiểm thử dạng QuanCaPheDB_<chữ/số/_> — chặn mọi cách gõ trùng / chèn lệnh vào tên CSDL thật
if ($TenDb -cnotmatch '^QuanCaPheDB_[A-Za-z0-9_]+$') { throw "Tên CSDL kiểm thử phải có dạng QuanCaPheDB_<tên> (chỉ chữ, số, _): '$TenDb'" }

$fileGoc = Join-Path $PSScriptRoot "..\..\..\01-Backend-api\database\CoffeeShopDB_Final.sql"
$fileTienDieuKien = Join-Path $PSScriptRoot "du-lieu-tien-dieu-kien.sql"
$fileKiemThu = Join-Path $PSScriptRoot "$TenDb.sql"

# Đổi đúng tên CSDL (\b: không đụng tên khác bắt đầu bằng QuanCaPheDB). Final xuất từ SSMS là UTF-16: ReadAllText tự nhận theo BOM
$goc = [IO.File]::ReadAllText((Resolve-Path $fileGoc))
$goc = [regex]::Replace($goc, '\bQuanCaPheDB\b', $TenDb)
$tienDieuKien = [IO.File]::ReadAllText((Resolve-Path $fileTienDieuKien))
# Commit của Final chỉ để ghi vào phần đầu file; máy không có git / thư mục không phải repo thì ghi "?"
$commitGoc = "?"
try {
    $ErrorActionPreference = "Continue"
    $kq = & git -C $PSScriptRoot log -1 --format="%h %ad" --date=short -- "../../../01-Backend-api/database/CoffeeShopDB_Final.sql" 2>$null
    if ($LASTEXITCODE -eq 0 -and $kq) { $commitGoc = "$kq" }
} catch { } finally { $ErrorActionPreference = "Stop" }

$dauFile = @"
-- =====================================================================================================================
-- CSDL KIỂM THỬ $TenDb — FILE SINH TỰ ĐỘNG, KHÔNG SỬA TAY
-- Nguồn: 01-Backend-api/database/CoffeeShopDB_Final.sql (commit $commitGoc) + tests/du-lieu-mau/du-lieu-tien-dieu-kien.sql
-- Sinh lại: 03-Web-Admin/tests/du-lieu-mau/tao-db-kiem-thu.ps1 -TenDb $TenDb -ChiSinhFile
-- Chạy: sqlcmd -S . -E -C -I -b -f 65001 -i $TenDb.sql   (hoặc mở trong SSMS → Execute)
-- File XÓA và TẠO LẠI CSDL $TenDb; không đụng CSDL QuanCaPheDB thật.
-- =====================================================================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

"@
$noiDung = $dauFile + $goc.TrimEnd() + "`r`nGO`r`n`r`nUSE [$TenDb]`r`nGO`r`n" + $tienDieuKien
# UTF-8 có BOM: SSMS và sqlcmd -f 65001 đều đọc đúng tiếng Việt
[IO.File]::WriteAllText($fileKiemThu, $noiDung, (New-Object Text.UTF8Encoding $true))
Write-Host "Đã sinh $fileKiemThu"
if ($ChiSinhFile) { return }

Write-Host "Chạy $TenDb.sql trên máy chủ $MayChu ..."
# -I: bật QUOTED_IDENTIFIER (index có lọc); -b: dừng khi lỗi; -f 65001: đọc file UTF-8
$ketQua = & sqlcmd -S $MayChu -E -C -I -b -f 65001 -i $fileKiemThu
if ($LASTEXITCODE -ne 0) { $ketQua | Write-Host; throw "sqlcmd lỗi khi chạy $TenDb.sql (xem thông báo phía trên)" }
$ketQua | Select-Object -Last 1 | Write-Host

Write-Host "Xong. Chuỗi kết nối cho backend:"
Write-Host "Server=$MayChu;Database=$TenDb;Trusted_Connection=True;TrustServerCertificate=True"
