<#
.SYNOPSIS
  Việc 5D.3 + 5D.4 (Module 5): bắn các thao tác đơn hàng ĐỒNG THỜI vào API thật để kiểm tra tranh chấp và giờ đông.

.DESCRIPTION
  Chạy SAU tao-db-kiem-thu.ps1 + tao-don-mau.ps1, khi backend đang chạy trên CSDL kiểm thử (công cụ kiểm thử, không phải
  chức năng của web). Hai yêu cầu của một ca được gửi cùng lúc bằng HttpClient (không chờ nhau), lặp lại nhiều vòng.

  5D.3 — Tranh chấp (mỗi vòng một đơn mới, đơn đặt từ "tablet" không token, món không topping):
    TT-1 thu + thu          → đúng 1×200 + 1×409; hình thức là của lần thắng; thu tiền không trừ kho
    TT-2 hủy + hủy          → đúng 1×200 + 1×409
    TT-3 thu + hủy          → 1×200 + 1×409, hoặc 2×200 nối tiếp (thu trước, hủy sau có cờ hoàn tiền)
    TT-4 cùng số cho 2 đơn  → đúng 1×200 + 1×409 SO_NHAN_MON_DANG_DUNG
    TT-5 pha + pha          → đúng 1×200 + 1×409; kho trừ 1 lần
    TT-6 hủy + pha          → 1×200 + 1×409, hoặc 2×200 nối tiếp (pha trước, hủy sau không trả kho)
    TT-7 sửa + pha          → 1×200 + 1×409, hoặc 2×200 nối tiếp (sửa trước, kho trừ theo món mới)
    TT-8 sửa + thu          → 1×200 + 1×409, hoặc 2×200 nối tiếp (sửa trước, thu đúng tổng tiền mới)
  5D.4 — Giờ đông: đưa một nguyên liệu của món về tồn vừa đủ 10,5 ly, tạo 30 đơn cùng lúc, bắt đầu pha cả 30 cùng lúc
    → đúng 10×200 + 20×422 HET_NGUYEN_LIEU, tồn còn nửa ly (không âm); đặt thêm đơn → 422; thu + phục vụ 10 đơn, hủy 20 đơn.
  Cuối cùng kiểm tra bằng SQL trên các đơn script vừa tạo: không tồn âm; trạng thái tiền / phục vụ đúng luật (hủy sau khi
  thu có cờ hoàn tiền, đã phục vụ thì đã thu…); tổng tiền = tổng dòng; kho của từng đơn = công thức nếu đã bắt đầu pha,
  = 0 nếu chưa; đối soát kho khớp. Trước khi ghi gì, script dừng nếu backend không dùng đúng CSDL kiểm thử.
  Chạy lại nhiều lần trên cùng CSDL được (đầu script tự nhập bù kho).

.EXAMPLE
  ./thu-dong-thoi.ps1 -Api http://localhost:3100/api/v1/ -Vong 10
#>
param(
    [string]$Api = "http://localhost:3100/api/v1/",
    [ValidateRange(1, 10)][int]$Vong = 10,   # ≤ 10: TT-4 dùng số nhận món 41–50
    [string]$MayChu = ".",
    [string]$TenDb = "QuanCaPheDB_KiemThu",
    [string]$TenQuanLy = "quanly",        # tài khoản mẫu backend tự tạo (Data/SeedData.cs)
    [string]$MatKhauQuanLy = "QuanLy@123",
    [string]$TenNhanVien = "nhanvien",
    [string]$MatKhauNhanVien = "NhanVien@123"
)

$ErrorActionPreference = "Stop"
if ($TenDb -cnotmatch '^QuanCaPheDB_[A-Za-z0-9_]+$') { throw "Tên CSDL kiểm thử phải có dạng QuanCaPheDB_<tên> (chỉ chữ, số, _): '$TenDb'" }
$Api = $Api.TrimEnd('/') + '/'
Add-Type -AssemblyName System.Net.Http
# .NET Framework giới hạn 2 kết nối / máy chủ khi $Api là IP / tên máy LAN (localhost không bị giới hạn) → mở rộng để 30 yêu cầu vẫn đi cùng lúc
[Net.ServicePointManager]::DefaultConnectionLimit = 100
$http = New-Object System.Net.Http.HttpClient
$http.BaseAddress = [Uri]$Api

# Chạy một câu SQL trên CSDL kiểm thử, trả về kết quả dạng chuỗi
function Invoke-Sql([string]$Cau) {
    $ketQua = & sqlcmd -S $MayChu -E -C -I -b -h -1 -W -d $TenDb -Q "SET NOCOUNT ON; $Cau"
    if ($LASTEXITCODE -ne 0) { $ketQua | Write-Host; throw "sqlcmd lỗi: $Cau" }
    "$ketQua".Trim()
}

# Một yêu cầu API (chưa gửi): phương thức, đường dẫn, thân JSON, token
function New-Yc([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $yc = New-Object System.Net.Http.HttpRequestMessage ([System.Net.Http.HttpMethod]::new($Method)), $Path
    if ($Token) { $yc.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue "Bearer", $Token }
    if ($null -ne $Body) {
        $yc.Content = New-Object System.Net.Http.StringContent (($Body | ConvertTo-Json -Depth 5 -Compress), [Text.Encoding]::UTF8, "application/json")
    }
    $yc
}

# Gửi CÙNG LÚC mọi yêu cầu (không chờ nhau), trả về [{ Ma = mã HTTP; Body = đối tượng JSON }] đúng thứ tự gửi
function Send-CungLuc([object[]]$DsYc) {
    $viec = @($DsYc | ForEach-Object { $http.SendAsync($_) })
    [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$viec)
    foreach ($v in $viec) {
        $chu = $v.Result.Content.ReadAsStringAsync().Result
        [pscustomobject]@{ Ma = [int]$v.Result.StatusCode; Body = $(if ($chu) { $chu | ConvertFrom-Json } else { $null }) }
    }
}

# Gửi một yêu cầu, lỗi (khác 2xx) thì dừng script
function Invoke-Api([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $kq = Send-CungLuc @(New-Yc $Method $Path $Body $Token)
    if ($kq.Ma -ge 300) { throw "$Method $Path → $($kq.Ma) $($kq.Body | ConvertTo-Json -Depth 5 -Compress)" }
    $kq.Body
}

$script:loi = 0
# Ghi một kiểm tra: đạt / không đạt
function Test-Dung([string]$Ten, [bool]$Dat, [string]$ChiTiet = "") {
    if ($Dat) { Write-Host "  [ĐẠT] $Ten $ChiTiet" -ForegroundColor Green }
    else { Write-Host "  [SAI] $Ten $ChiTiet" -ForegroundColor Red; $script:loi++ }
}

# Mã HTTP của một ca, sắp tăng dần: "200,409"
function Format-Ma($KetQua) { (@($KetQua | ForEach-Object { $_.Ma }) | Sort-Object) -join "," }

# ------------------------------------------------------------------ CHUẨN BỊ
$ql = (Invoke-Api POST "auth/dang-nhap" @{ tenDangNhap = $TenQuanLy; matKhau = $MatKhauQuanLy }).token
$nv = (Invoke-Api POST "auth/dang-nhap" @{ tenDangNhap = $TenNhanVien; matKhau = $MatKhauNhanVien }).token

# Backend phải đang dùng đúng CSDL kiểm thử (mọi thao tác ghi đi qua API): tồn kho đọc qua API phải trùng tồn kho đọc bằng SQL.
# Lệch → backend đang nối CSDL khác (quên ConnectionStrings__QuanCaPheDB / gọi nhầm cổng) → dừng trước khi ghi gì.
$khoApi = (@(Invoke-Api GET "nguyen-lieu" -Token $ql) | Sort-Object maNguyenLieu | ForEach-Object { "$($_.maNguyenLieu):$([decimal]$_.soLuongTon)" }) -join " "
$khoSql = Invoke-Sql "SELECT STRING_AGG(CONCAT(MaNguyenLieu, ':', CAST(SoLuongTon AS decimal(12,2))), ' ') WITHIN GROUP (ORDER BY MaNguyenLieu) FROM NguyenLieu"
if ($khoApi -ne $khoSql) { throw "Backend ở $Api không dùng $TenDb (tồn kho API khác SQL) — kiểm tra ConnectionStrings__QuanCaPheDB của backend. Chưa ghi gì." }
$mon = (Invoke-Api GET "mon?limit=100" -Token $ql).data
function Get-Size([string]$TenMon, [string]$Size) {
    (($mon | Where-Object { $_.tenMon -eq $TenMon }).kichThuoc | Where-Object { $_.maKichThuoc -eq $Size }).maChiTietMon
}
$ctmChinh = Get-Size "Cà phê sữa đá" "M"
$ctmSua = Get-Size "Bạc xỉu" "L"
if (-not $ctmChinh -or -not $ctmSua) { throw "Không thấy món mẫu Cà phê sữa đá M / Bạc xỉu L — CSDL chưa có thực đơn mẫu?" }
$monChinh = @{ chiTiet = @(@{ maChiTietMon = $ctmChinh; soLuong = 1 }) }
$monSua = @{ chiTiet = @(@{ maChiTietMon = $ctmSua; soLuong = 2 }) }

# Nhập bù mọi nguyên liệu trong công thức của món-size cho đủ $SoLy ly (lần chạy trước có thể đã để kho gần cạn)
function Set-DuKho([int]$Ctm, [int]$SoLy, [int[]]$TruNguyenLieu = @()) {
    $kho = @(Invoke-Api GET "nguyen-lieu" -Token $ql)
    foreach ($dong in @(Invoke-Api GET "chi-tiet-mon/$Ctm/cong-thuc" -Token $ql) | Where-Object { $_.maNguyenLieu -notin $TruNguyenLieu }) {
        $ton = ($kho | Where-Object { $_.maNguyenLieu -eq $dong.maNguyenLieu }).soLuongTon
        $can = $dong.luongSuDung * $SoLy
        if ($ton -lt $can) { Invoke-Api POST "nguyen-lieu/$($dong.maNguyenLieu)/nhap-kho" @{ soLuong = $can - $ton; ghiChu = "Kiểm thử đồng thời: nhập bù" } $ql | Out-Null }
    }
}
Set-DuKho $ctmChinh 100   # 5D.3 dùng khoảng 70 ly Cà phê sữa đá M
Set-DuKho $ctmSua 60      # và tối đa 2 × 20 ly Bạc xỉu L (TT-7, TT-8)

$maDau = [int](Invoke-Sql "SELECT ISNULL(MAX(MaDonHang), 0) FROM DonHang")   # các kiểm tra SQL chỉ xét đơn > mã này
function New-Don { (Invoke-Api POST "don-hang" $monChinh).maDonHang }          # đặt từ tablet: không token
function Pay([int]$Id, [string]$Pt, [string]$Tk = $nv) { New-Yc POST "don-hang/$Id/thanh-toan" @{ phuongThucThanhToan = $Pt } $Tk }
function Cancel([int]$Id, [string]$LyDo) { New-Yc POST "don-hang/$Id/huy" @{ lyDoHuy = $LyDo } $ql }
function Step([int]$Id, [string]$Tt, [string]$Tk = $nv) { New-Yc PUT "don-hang/$Id/trang-thai-phuc-vu" @{ trangThaiPhucVu = $Tt } $Tk }

# Chạy một ca $Vong vòng, đếm các kiểu kết quả; $Dung = các kiểu kết quả chấp nhận được
function Invoke-Ca([string]$Ten, [string[]]$Dung, [scriptblock]$MotVong) {
    Write-Host "$Ten"
    $dem = @{}
    for ($v = 1; $v -le $Vong; $v++) {
        $kieu = & $MotVong $v
        $dem[$kieu] = 1 + [int]$dem[$kieu]
    }
    $moTa = ($dem.GetEnumerator() | Sort-Object Name | ForEach-Object { "$($_.Name) ×$($_.Value)" }) -join "; "
    Test-Dung "kết quả" (@($dem.Keys | Where-Object { $_ -notin $Dung }).Count -eq 0) "($moTa)"
}

# ------------------------------------------------------------------ 5D.3 TRANH CHẤP
Write-Host "=== 5D.3 Tranh chấp ($Vong vòng mỗi ca) ===" -ForegroundColor Cyan

Invoke-Ca "TT-1 thu + thu (tiền mặt / chuyển khoản)" @("200,409 đúng hình thức") {
    $id = New-Don
    $kq = Send-CungLuc @((Pay $id "CASH" $nv), (Pay $id "QR_TRANSFER" $ql))
    $thang = @("CASH", "QR_TRANSFER")[[array]::FindIndex([object[]]$kq, [Predicate[object]] { $args[0].Ma -eq 200 })]
    $luu = Invoke-Sql "SELECT PhuongThucThanhToan FROM DonHang WHERE MaDonHang = $id"
    if ((Format-Ma $kq) -eq "200,409" -and $luu -eq $thang) { "200,409 đúng hình thức" } else { "$(Format-Ma $kq) lưu $luu" }
}

Invoke-Ca "TT-2 hủy + hủy" @("200,409") {
    $id = New-Don
    Format-Ma (Send-CungLuc @((Cancel $id "thử A"), (Cancel $id "thử B")))
}

Invoke-Ca "TT-3 thu + hủy" @("200,409", "200,200 thu trước, có hoàn tiền") {
    $id = New-Don
    $kq = Send-CungLuc @((Pay $id "CASH"), (Cancel $id "thử thu + hủy"))
    if ((Format-Ma $kq) -ne "200,200") { return Format-Ma $kq }
    $hoan = Invoke-Sql "SELECT CONCAT(TrangThaiThanhToan, '|', DaHoanTien) FROM DonHang WHERE MaDonHang = $id"
    if ($hoan -eq "CANCELLED|1") { "200,200 thu trước, có hoàn tiền" } else { "200,200 nhưng $hoan" }
}

Invoke-Ca "TT-4 cùng một số nhận món cho 2 đơn" @("200,409 SO_NHAN_MON_DANG_DUNG") {
    param($v)
    $a = New-Don; $b = New-Don; $so = 40 + $v
    $kq = Send-CungLuc @((New-Yc PUT "don-hang/$a/so-nhan-mon" @{ soNhanMon = $so } $nv), (New-Yc PUT "don-hang/$b/so-nhan-mon" @{ soNhanMon = $so } $ql))
    $thua = $kq | Where-Object { $_.Ma -ne 200 }
    $giu = [int](Invoke-Sql "SELECT COUNT(*) FROM DonHang WHERE SoNhanMon = $so AND MaDonHang IN ($a, $b)")
    $kieu = if ((Format-Ma $kq) -eq "200,409" -and $thua.Body.error.code -eq "SO_NHAN_MON_DANG_DUNG" -and $giu -eq 1) { "200,409 SO_NHAN_MON_DANG_DUNG" } else { "$(Format-Ma $kq) $($thua.Body.error.code) giữ số: $giu đơn" }
    Send-CungLuc @((Cancel $a "trả số"), (Cancel $b "trả số")) | Out-Null   # trả số cho lần chạy sau
    $kieu
}

Invoke-Ca "TT-5 bắt đầu pha + bắt đầu pha" @("200,409") {
    $id = New-Don
    Format-Ma (Send-CungLuc @((Step $id "PREPARING" $nv), (Step $id "PREPARING" $ql)))
}

Invoke-Ca "TT-6 hủy + bắt đầu pha" @("200,409", "200,200 pha trước, hủy sau") {
    $id = New-Don
    $kq = Send-CungLuc @((Cancel $id "thử hủy + pha"), (Step $id "PREPARING"))
    if ((Format-Ma $kq) -ne "200,200") { return Format-Ma $kq }
    $tt = Invoke-Sql "SELECT CONCAT(TrangThaiThanhToan, '|', TrangThaiPhucVu) FROM DonHang WHERE MaDonHang = $id"
    if ($tt -eq "CANCELLED|PREPARING") { "200,200 pha trước, hủy sau" } else { "200,200 nhưng $tt" }
}

Invoke-Ca "TT-7 sửa đơn + bắt đầu pha" @("200,409", "200,200 sửa trước, pha món mới") {
    $id = New-Don
    $kq = Send-CungLuc @((New-Yc PUT "don-hang/$id" $monSua $ql), (Step $id "PREPARING"))
    if ((Format-Ma $kq) -ne "200,200") { return Format-Ma $kq }
    $ctm = Invoke-Sql "SELECT MAX(MaChiTietMon) FROM ChiTietDonHang WHERE MaDonHang = $id"
    if ([int]$ctm -eq $ctmSua) { "200,200 sửa trước, pha món mới" } else { "200,200 nhưng món $ctm" }
}

Invoke-Ca "TT-8 sửa đơn + thu tiền" @("200,409", "200,200 sửa trước, thu tổng mới") {
    $id = New-Don
    $kq = Send-CungLuc @((New-Yc PUT "don-hang/$id" $monSua $ql), (Pay $id "CASH"))
    if ((Format-Ma $kq) -ne "200,200") { return Format-Ma $kq }
    # Phản hồi thu tiền đọc lại đơn sau khi thu: sửa trước thì tổng trong phản hồi = tổng mới đang lưu.
    # Thu trước rồi sửa sau (lỗi: sửa được đơn đã thu) thì phản hồi mang tổng cũ → bị bắt ở đây.
    $luu = Invoke-Sql "SELECT CONCAT(MAX(c.MaChiTietMon), '|', MAX(d.TongTien)) FROM DonHang d JOIN ChiTietDonHang c ON c.MaDonHang = d.MaDonHang WHERE d.MaDonHang = $id"
    $phanHoi = "$ctmSua|$([decimal]$kq[1].Body.donHang.tongTien)"
    if ($luu -eq $phanHoi -and $kq[1].Body.donHang.trangThaiThanhToan -eq "PAID") { "200,200 sửa trước, thu tổng mới" }
    else { "200,200 nhưng lưu (món|tổng) $luu, phản hồi thu $phanHoi $($kq[1].Body.donHang.trangThaiThanhToan)" }
}

# ------------------------------------------------------------------ 5D.4 GIỜ ĐÔNG
Write-Host "=== 5D.4 Giờ đông (30 đơn, nguyên liệu vừa đủ 10,5 ly) ===" -ForegroundColor Cyan
$congThuc = @(Invoke-Api GET "chi-tiet-mon/$ctmChinh/cong-thuc" -Token $ql)
$han = $congThuc[0]   # nguyên liệu bị giới hạn; các nguyên liệu khác phải dư cho 30 ly
Set-DuKho $ctmChinh 31 @($han.maNguyenLieu)
$kho = @(Invoke-Api GET "nguyen-lieu" -Token $ql)
$tonHan = ($kho | Where-Object { $_.maNguyenLieu -eq $han.maNguyenLieu }).soLuongTon
$dich = $han.luongSuDung * 10.5
# Tồn kho là DECIMAL(12,2): số lẻ hơn 2 chữ số sẽ bị làm tròn và các phép so phía dưới sai giả
if ($dich -ne [math]::Round($dich, 2)) { throw "Định mức $($han.luongSuDung) của $($han.tenNguyenLieu) × 10,5 có hơn 2 chữ số lẻ — chọn món khác cho 5D.4" }
if ($tonHan -gt $dich) { Invoke-Api POST "nguyen-lieu/$($han.maNguyenLieu)/xuat-huy" @{ soLuong = $tonHan - $dich; ghiChu = "5D.4 đưa tồn về 10,5 ly" } $ql | Out-Null }
elseif ($tonHan -lt $dich) { Invoke-Api POST "nguyen-lieu/$($han.maNguyenLieu)/nhap-kho" @{ soLuong = $dich - $tonHan; ghiChu = "5D.4 đưa tồn về 10,5 ly" } $ql | Out-Null }
Write-Host "  $($han.tenNguyenLieu): tồn $dich $($han.donViTinh), mỗi ly cần $($han.luongSuDung)"

$taoDon = Send-CungLuc @(1..30 | ForEach-Object { New-Yc POST "don-hang" $monChinh })
$ids = @($taoDon | Where-Object { $_.Ma -eq 201 } | ForEach-Object { $_.Body.maDonHang })
Test-Dung "tạo 30 đơn cùng lúc (đặt món chỉ kiểm tra tồn, chưa trừ kho)" ($ids.Count -eq 30) "(201×$($ids.Count))"
if ($ids.Count -ne 30) { throw "Không tạo đủ 30 đơn — các bước giờ đông phía sau cần đủ 30 đơn: $(Format-Ma $taoDon)" }

$pha = Send-CungLuc @($ids | ForEach-Object { Step $_ "PREPARING" })
$daPha = @(for ($i = 0; $i -lt $ids.Count; $i++) { if ($pha[$i].Ma -eq 200) { $ids[$i] } })
$het = @($pha | Where-Object { $_.Ma -eq 422 -and $_.Body.error.code -eq "HET_NGUYEN_LIEU" })
Test-Dung "bắt đầu pha 30 đơn cùng lúc → 10 pha được, 20 báo HET_NGUYEN_LIEU" ($daPha.Count -eq 10 -and $het.Count -eq 20) "(200×$($daPha.Count), 422×$($het.Count), khác×$($pha.Count - $daPha.Count - $het.Count))"
$tonSau = [decimal](Invoke-Sql "SELECT SoLuongTon FROM NguyenLieu WHERE MaNguyenLieu = $($han.maNguyenLieu)")
Test-Dung "tồn còn nửa ly, không âm" ($tonSau -eq $han.luongSuDung * 0.5) "($tonSau $($han.donViTinh))"
$conCho = [int](Invoke-Sql "SELECT COUNT(*) FROM DonHang WHERE MaDonHang IN ($($ids -join ',')) AND TrangThaiPhucVu = 'WAITING'")
Test-Dung "20 đơn thiếu nguyên liệu vẫn Chờ phục vụ" ($conCho -eq 20) "($conCho đơn)"

$datThem = Send-CungLuc @(New-Yc POST "don-hang" $monChinh)
Test-Dung "đặt thêm đơn khi không đủ 1 ly → 422 HET_NGUYEN_LIEU" ($datThem.Ma -eq 422 -and $datThem.Body.error.code -eq "HET_NGUYEN_LIEU")

$thu = Send-CungLuc @($daPha | ForEach-Object { Pay $_ "CASH" })
Test-Dung "thu tiền 10 đơn đã pha cùng lúc" ((@($thu | Where-Object { $_.Ma -eq 200 })).Count -eq 10)
$phucVu = Send-CungLuc @($daPha | ForEach-Object { Step $_ "SERVED" })
Test-Dung "phục vụ 10 đơn cùng lúc" ((@($phucVu | Where-Object { $_.Ma -eq 200 })).Count -eq 10)
$huy = Send-CungLuc @($ids | Where-Object { $_ -notin $daPha } | ForEach-Object { Cancel $_ "5D.4 hết nguyên liệu" })
Test-Dung "hủy 20 đơn không pha được" ((@($huy | Where-Object { $_.Ma -eq 200 })).Count -eq 20)

# ------------------------------------------------------------------ KIỂM TRA BẰNG SQL
Write-Host "=== Kiểm tra CSDL (đơn > #$maDau) ===" -ForegroundColor Cyan
Test-Dung "không nguyên liệu nào tồn âm" ((Invoke-Sql "SELECT COUNT(*) FROM NguyenLieu WHERE SoLuongTon < 0") -eq "0")
# Trạng thái tiền / phục vụ đúng luật (chủ quán Q5): mỗi câu đếm số đơn vi phạm, phải bằng 0
$batBien = [ordered]@{
    "không có đơn Đã hủy có giờ thu mà thiếu cờ hoàn tiền" = "TrangThaiThanhToan = 'CANCELLED' AND ThoiGianThanhToan IS NOT NULL AND DaHoanTien = 0"
    "không hoàn tiền cho đơn chưa thu"                       = "DaHoanTien = 1 AND ThoiGianThanhToan IS NULL"
    "đơn Đã phục vụ luôn Đã thu (không chưa thu, không bị hủy)" = "TrangThaiPhucVu = 'SERVED' AND TrangThaiThanhToan <> 'PAID'"
    "đơn Đã thu có giờ thu và hình thức thanh toán"          = "TrangThaiThanhToan = 'PAID' AND (ThoiGianThanhToan IS NULL OR PhuongThucThanhToan IS NULL)"
}
foreach ($bb in $batBien.GetEnumerator()) {
    Test-Dung $bb.Key ((Invoke-Sql "SELECT COUNT(*) FROM DonHang WHERE MaDonHang > $maDau AND $($bb.Value)") -eq "0")
}
Test-Dung "tổng tiền mỗi đơn = tổng dòng món + topping" ((Invoke-Sql @"
WITH Dong AS (
    SELECT c.MaDonHang, (c.DonGiaBan + ISNULL(tp.Gia, 0)) * c.SoLuong AS ThanhTien
    FROM ChiTietDonHang c
    LEFT JOIN (SELECT MaChiTietDon, SUM(DonGiaTopping) AS Gia FROM ChiTietDonHang_Topping GROUP BY MaChiTietDon) tp
        ON tp.MaChiTietDon = c.MaChiTietDon)
SELECT COUNT(*) FROM DonHang d
WHERE d.MaDonHang > $maDau AND d.TongTien <> (SELECT SUM(ThanhTien) FROM Dong WHERE Dong.MaDonHang = d.MaDonHang)
"@) -eq "0")
# Đơn đã bắt đầu pha (Đang chuẩn bị / Đã phục vụ, kể cả bị hủy sau khi pha): kho trừ đúng công thức món - size + topping
# × số lượng, một lần. Đơn chưa pha: không bị trừ (hoặc trừ rồi trả lại). Cùng cách tính với sp_BatDauPhaVaTruKho.
$lechKho = Invoke-Sql @"
WITH DongCan AS (
    SELECT c.MaDonHang, ct.MaNguyenLieu, ct.LuongSuDung * c.SoLuong AS Luong
    FROM ChiTietDonHang c JOIN CongThucMon ct ON ct.MaChiTietMon = c.MaChiTietMon
    UNION ALL
    SELECT c.MaDonHang, ct.MaNguyenLieu, ct.LuongSuDung * c.SoLuong
    FROM ChiTietDonHang c JOIN ChiTietDonHang_Topping t ON t.MaChiTietDon = c.MaChiTietDon
    JOIN CongThucMon ct ON ct.MaTopping = t.MaTopping),
Can AS (
    SELECT x.MaDonHang, x.MaNguyenLieu, SUM(x.Luong) AS Luong
    FROM DongCan x JOIN DonHang d ON d.MaDonHang = x.MaDonHang
    WHERE d.MaDonHang > $maDau AND d.TrangThaiPhucVu IN ('PREPARING', 'SERVED')
    GROUP BY x.MaDonHang, x.MaNguyenLieu),
DaTru AS (
    SELECT MaDonHang, MaNguyenLieu, -SUM(SoLuongThayDoi) AS Luong
    FROM LichSuKho WHERE MaDonHang > $maDau GROUP BY MaDonHang, MaNguyenLieu)
SELECT COUNT(*) FROM Can FULL JOIN DaTru ON DaTru.MaDonHang = Can.MaDonHang AND DaTru.MaNguyenLieu = Can.MaNguyenLieu
WHERE ISNULL(Can.Luong, 0) <> ISNULL(DaTru.Luong, 0)
"@
Test-Dung "kho của từng đơn: đã pha = trừ đúng 1 lần theo món cuối cùng, chưa pha = 0" ($lechKho -eq "0") "(lệch: $lechKho dòng)"
Test-Dung "đối soát kho (tồn = tổng lịch sử kho)" ((Invoke-Sql @"
SELECT COUNT(*) FROM NguyenLieu nl
WHERE nl.SoLuongTon <> ISNULL((SELECT SUM(l.SoLuongThayDoi) FROM LichSuKho l WHERE l.MaNguyenLieu = nl.MaNguyenLieu), 0)
"@) -eq "0")

$http.Dispose()
if ($script:loi -gt 0) { Write-Host "CÓ $($script:loi) KIỂM TRA SAI" -ForegroundColor Red; exit 1 }
Write-Host "TẤT CẢ ĐẠT" -ForegroundColor Green
