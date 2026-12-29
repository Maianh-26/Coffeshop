# Coffee Shop — Hệ thống đặt món và quản lý quán cà phê

Khách tự đặt món và quét mã QR trên tablet tại quán. Nhân viên nhận đơn, thu tiền, pha chế trên web quản trị. Chủ quán quản lý món, kho, khuyến mãi, tài khoản và xem báo cáo. Khách ở ngoài xem giới thiệu và menu trên trang landing.

## Các phần của hệ thống

| Thư mục | Vai trò | Công nghệ | Địa chỉ khi chạy |
|---|---|---|---|
| [`01-Backend-api`](01-Backend-api/README.md) | API và cơ sở dữ liệu, dùng chung cho cả 3 ứng dụng | ASP.NET Core 8, SQL Server, SignalR | http://localhost:3000 (Swagger: `/docs`) |
| [`02-Flutter-Tablet`](02-Flutter-Tablet/README.md) | App khách tự đặt món | Flutter | Windows, trình duyệt hoặc Android |
| `03-Web-Admin` | Web quản trị cho chủ quán và nhân viên | Blazor WebAssembly (.NET 8), Bootstrap, Radzen | http://localhost:5101 |
| [`04-Landing-Page`](04-Landing-Page/README.md) | Trang giới thiệu quán và menu | HTML / CSS / JavaScript | http://localhost:5200 |

```mermaid
flowchart LR
    T[Tablet khách] --> API[Backend API]
    W[Web quản trị] --> API
    L[Landing page] --> API
    API --> DB[(SQL Server<br/>QuanCaPheDB)]
    API -. SignalR báo đơn mới .-> W
```

## Chạy nhanh

Cần có: **.NET 8 SDK**, **SQL Server** (kèm `sqlcmd` hoặc SSMS), **Flutter 3.44** trở lên cho app tablet. Mọi lệnh dưới đây chạy bằng PowerShell tại thư mục gốc của repo, mỗi ứng dụng một cửa sổ.

**1. Tạo CSDL** (xóa và tạo lại `QuanCaPheDB` nếu đã có, kèm dữ liệu mẫu)

```powershell
sqlcmd -S .\SQLEXPRESS -E -C -I -i 01-Backend-api\database\CoffeeShopDB_Final.sql
```

SQL Server không phải bản Express: đổi `.\SQLEXPRESS` thành `.` và đặt lại chuỗi kết nối cho API:

```powershell
dotnet user-secrets set "ConnectionStrings:QuanCaPheDB" "Server=.;Database=QuanCaPheDB;Trusted_Connection=True;TrustServerCertificate=True" --project 01-Backend-api
```

**2. Chạy API** (phải chạy trước các ứng dụng khác)

```powershell
dotnet run --project 01-Backend-api
```

Mở http://localhost:3000/api/v1/health, thấy `"database":"connected"` là được.

**3. Chạy web quản trị**

```powershell
dotnet run --project 03-Web-Admin\CoffeeShop.Admin.csproj --launch-profile http
```

Mở http://localhost:5101 và đăng nhập bằng tài khoản mẫu:

| Tài khoản | Mật khẩu | Vai trò | Dùng được |
|---|---|---|---|
| `quanly` | `QuanLy@123` | Quản lý | Tất cả các trang |
| `nhanvien` | `NhanVien@123` | Nhân viên | Đơn hàng, Món (chỉ xem) |

**4. Chạy app tablet**

```powershell
cd 02-Flutter-Tablet
flutter pub get
flutter run -d chrome
```

Chạy trên Windows, LDPlayer hoặc tablet thật: xem [README của tablet](02-Flutter-Tablet/README.md).

**5. Chạy landing page**

```powershell
dotnet run --project 04-Landing-Page\CoffeeShop.Landing.csproj
```

Mở http://localhost:5200.

API chạy ở địa chỉ khác thì sửa `Api:BaseUrl` trong `03-Web-Admin/wwwroot/appsettings.json` và `API_URL` trong `04-Landing-Page/wwwroot/js/cau-hinh.js`; tablet truyền `--dart-define=API_BASE_URL=...`.

## Luồng chính của một đơn

1. Khách chọn món trên tablet, bấm **Thanh toán**, tablet tạo đơn và hiện mã VietQR.
2. Web quản trị báo đơn mới, đơn ở trạng thái Chưa thu.
3. Khách chuyển khoản hoặc trả tiền mặt. Nhân viên kiểm tra tiền rồi xác nhận đã thu, tablet báo thành công.
4. Nhân viên bấm **Bắt đầu chuẩn bị**: kho tự trừ nguyên liệu theo công thức. Thiếu nguyên liệu thì không bắt đầu được.
5. Nhân viên bấm **Đã phục vụ** (chỉ được khi đơn đã thu tiền).

Bước 3 và 4 làm theo thứ tự nào cũng được. Chỉ quản lý hủy được đơn, và phải ghi lý do. Đầy đủ quy tắc: mục 5 trong [README của API](01-Backend-api/README.md).

## Tài liệu

| Cần tìm | Xem ở |
|---|---|
| Cài đặt chi tiết, danh sách API, quy tắc nghiệp vụ, lỗi thường gặp | [01-Backend-api/README.md](01-Backend-api/README.md) |
| Hợp đồng API (nguồn chuẩn) | [openapi.yaml](01-Backend-api/openapi/openapi.yaml), xem bằng Swagger tại http://localhost:3000/docs |
| Chạy tablet trên từng loại máy, đổi tài khoản nhận tiền | [02-Flutter-Tablet/README.md](02-Flutter-Tablet/README.md) |
| Cấu hình và nội dung landing page | [04-Landing-Page/README.md](04-Landing-Page/README.md) |

## Quy ước làm việc

- Không đẩy thẳng lên `main`. Làm trên nhánh của từng phần rồi mở Pull Request: `web-admin` (web quản trị và API), `flutter-tablet`, `landing-page`.
- `01-Backend-api/database/CoffeeShopDB_Final.sql` là file CSDL gốc duy nhất, không tạo thêm file gốc khác.
- Đổi API thì sửa `openapi.yaml` trước, rồi mới sửa code và các ứng dụng gọi tới.
- Repo công khai: không commit mật khẩu, khóa thật hay chuỗi kết nối riêng của máy mình.
