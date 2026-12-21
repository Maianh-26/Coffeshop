# Quy trình demo hệ thống khi báo cáo

> Viết 19/12/2026. Áp dụng cho bản đang có trên nhánh `web-admin`: backend `01-Backend-api`, tablet `02-Flutter-Tablet`, web admin `03-Web-Admin`, landing `04-Landing-Page` (tách thành project riêng 21/12/2026).
>
> Mục đích: demo **đúng cấu trúc đã triển khai**, mỗi bước đều giải thích được "vì sao làm như vậy". Không dùng script gộp lệnh hay thủ thuật: mỗi thành phần được chạy riêng, đúng như cách nó sẽ được triển khai thật.

---

## 1. Hệ thống gồm những gì

```
                     ┌──────────────────────────────┐
                     │  SQL Server — CSDL QuanCaPheDB│   (dịch vụ Windows, instance ".")
                     └──────────────▲───────────────┘
                                    │ EF Core
                     ┌──────────────┴───────────────┐
                     │  Backend API — ASP.NET Core 8 │   http://localhost:3000
                     │  REST /api/v1 + SignalR       │   Swagger: /docs
                     └──▲───────────▲───────────▲───┘
            REST + JWT  │    REST   │    REST   │  (API công khai, không đăng nhập)
          + SignalR     │ (tablet)  │           │
┌───────────────────────┴──┐ ┌──────┴───────┐ ┌─┴────────────────────────┐
│ Web admin — Blazor WASM  │ │ App tablet — │ │ Landing page — HTML/CSS/JS│
│ chủ quán + nhân viên     │ │ Flutter      │ │ tĩnh, cho khách           │
│ http://localhost:5101    │ │ (LDPlayer)   │ │ http://localhost:5200     │
└──────────────────────────┘ └──────────────┘ └──────────────────────────┘
```

| Thành phần | Công nghệ | Ai dùng | Thư mục | Cổng khi demo |
|---|---|---|---|---|
| CSDL | SQL Server, tạo từ `database/CoffeeShopDB_Final.sql` | — | `01-Backend-api/database` | 1433 (mặc định) |
| Backend API | ASP.NET Core 8, EF Core, JWT, SignalR | Mọi phía còn lại | `01-Backend-api` | 3000 |
| Web admin | Blazor WebAssembly .NET 8, Radzen | Chủ quán, nhân viên | `03-Web-Admin` | 5101 |
| Landing page | HTML/CSS/JS tĩnh, gọi API công khai | Khách | `04-Landing-Page` (file trang ở `wwwroot`) | 5200 |
| App tablet | Flutter (Android) | Khách gọi món tại bàn | `02-Flutter-Tablet` | — (chạy trong máy ảo) |

**Nguyên tắc kiến trúc cần nói được khi báo cáo:**
- **Một backend, nhiều phía dùng (client).** Mọi dữ liệu đi qua API. Không phía nào đọc CSDL trực tiếp. Vì vậy khi đổi giá trên web admin, tablet và landing đều thấy ngay.
- **API-first.** Hợp đồng chung là `01-Backend-api/openapi/openapi.yaml`. Mỗi nhóm (backend, tablet, web admin) làm theo hợp đồng đó, nên các phần chạy độc lập.
- **Mỗi phần triển khai riêng.** Landing tách khỏi web admin vì khách cần trang mở nhanh, không cần đăng nhập. Web admin là ứng dụng có phân quyền, chỉ người của quán dùng.

---

## 2. Môi trường demo là môi trường nào

Dự án phần mềm thường có 3 môi trường: **phát triển (Development)**, **thử nghiệm (Staging / Test)** và **chạy thật (Production)**. Buổi báo cáo dùng **môi trường cục bộ trên một máy**: mọi thành phần chạy trên `localhost`, dùng chính mã nguồn và CSDL như khi phát triển.

| Thành phần | Khi demo (một máy) | Khi triển khai thật |
|---|---|---|
| CSDL | SQL Server trên máy | SQL Server trên máy chủ |
| API | `dotnet run`, máy chủ web Kestrel, cổng 3000 | Kestrel hoặc IIS trên máy chủ, tên miền riêng (ví dụ `api.quan.vn`), HTTPS |
| Web admin | `dotnet run`, cổng 5101 | `dotnet publish` ra file tĩnh, đặt trên IIS / hosting tĩnh (ví dụ `admin.quan.vn`) |
| Landing | `dotnet run` project `CoffeeShop.Landing` (chỉ phục vụ file tĩnh), cổng 5200 | Hosting tĩnh / CDN (GitHub Pages, Netlify, IIS) — `quan.vn` |
| Tablet | Máy ảo LDPlayer + `adb reverse` | Tablet thật trong Wi-Fi của quán, cấu hình địa chỉ API của máy chủ |

**Vì sao demo trên một máy, không đưa lên mạng:**
- Không phụ thuộc internet ở phòng báo cáo. Mạng ở nơi khác không đáng tin cậy là lời khuyên chung của các hướng dẫn demo.
- Kiến trúc không đổi: chỉ đổi **địa chỉ** của từng thành phần (localhost → tên miền), không đổi code. Các địa chỉ nằm trong file cấu hình:
  - API: `appsettings.json` (`Urls`, chuỗi kết nối).
  - Web admin: `wwwroot/appsettings.json` (`Api:BaseUrl`).
  - Landing: `04-Landing-Page/wwwroot/js/cau-hinh.js` (`API_URL`).
  - Tablet: `--dart-define=API_BASE_URL=…` lúc build.

**Vì sao dùng máy ảo LDPlayer cho tablet:** nhóm không có tablet Android thật để mang theo. Máy ảo chạy đúng file APK như tablet thật, và màn hình hiện được ngay trên máy chiếu.

**Vì sao phải có `adb reverse`:** trong máy ảo, `127.0.0.1` là chính máy ảo, không phải máy tính đang chạy API. Lệnh `adb reverse tcp:3000 tcp:3000` (công cụ chính thức của Android) chuyển cổng 3000 của máy ảo sang cổng 3000 của máy tính. Nhờ vậy app gọi `http://127.0.0.1:3000` là tới được API. Đây là cách Android hướng dẫn để máy ảo hoặc điện thoại cắm USB truy cập server phát triển trên máy tính. Khi triển khai thật, tablet nằm cùng mạng với máy chủ và gọi thẳng địa chỉ máy chủ, nên không cần lệnh này. Đường chuyển cổng mất khi máy ảo khởi động lại, nên **mỗi lần bật LDPlayer phải chạy lại**.

---

## 3. Chuẩn bị trước buổi báo cáo

### 3.1. Một ngày trước (làm trên đúng máy sẽ mang đi)

| # | Việc | Cách làm / kiểm tra |
|---|---|---|
| 1 | Lấy mã mới nhất | `git pull`, đúng nhánh sẽ demo |
| 2 | CSDL đúng cấu trúc | `QuanCaPheDB` tạo từ `CoffeeShopDB_Final.sql`, có dữ liệu mẫu: 4 danh mục, ảnh món, kho còn hàng, hạn dùng chưa qua |
| 3 | Sao lưu CSDL trước demo | Xem mục 3.3. Để sau buổi demo khôi phục lại, và để làm lại từ đầu nếu dữ liệu bị lệch khi diễn tập |
| 4 | Build sẵn | `dotnet build` ở `01-Backend-api` và `03-Web-Admin/CoffeeShop.Admin.sln`, 0 lỗi. Lúc demo `dotnet run` sẽ khởi động nhanh hơn |
| 5 | Cài APK vào LDPlayer | Xem mục 3.2 |
| 6 | Diễn tập đủ kịch bản mục 5 | Ít nhất 2 lần, bấm giờ. Ghi lại thao tác nào hay sai |
| 7 | Quay video dự phòng | Quay một lượt demo đầy đủ (mục 5) và chụp ảnh từng bước. Dùng khi máy hỏng giữa buổi |
| 8 | Ghi lại thông tin đăng nhập | `quanly` / `QuanLy@123` (Quản lý), `nhanvien` / `NhanVien@123` (Nhân viên) |

### 3.2. Build và cài app tablet (một lần)

App chạy trong máy ảo là **bản phát hành (APK)**, giống bản cài lên tablet của quán, không chạy từ VS Code. Địa chỉ API được gắn lúc build:

```powershell
cd C:\dev\Coffeshop\02-Flutter-Tablet
```
```powershell
flutter build apk --release --dart-define=API_BASE_URL=http://127.0.0.1:3000/api/v1
```
Bật LDPlayer (đã bật "Gỡ lỗi ADB" trong Cài đặt → Khác), rồi cài:
```powershell
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" -s emulator-5554 install -r build\app\outputs\flutter-apk\app-release.apk
```
`adb` nằm trong Android SDK (`platform-tools`), chưa có trong PATH của máy nên lệnh ghi đủ đường dẫn. Dùng đúng bản này cho mọi lệnh `adb`; LDPlayer cũng có `adb.exe` riêng, dùng lẫn hai bản dễ làm mất kết nối.

App hiện trong LDPlayer với tên **Coffee Shop**. Đổi code tablet thì build và cài lại.

### 3.3. Sao lưu và khôi phục CSDL

Sao lưu trước buổi demo:
```powershell
sqlcmd -S . -E -C -Q "BACKUP DATABASE QuanCaPheDB TO DISK = N'QuanCaPheDB_truoc_demo.bak' WITH INIT"
```
Khôi phục sau buổi demo (tắt API trước):
```powershell
sqlcmd -S . -E -C -Q "ALTER DATABASE QuanCaPheDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE QuanCaPheDB FROM DISK = N'QuanCaPheDB_truoc_demo.bak' WITH REPLACE; ALTER DATABASE QuanCaPheDB SET MULTI_USER"
```
File `.bak` nằm trong thư mục Backup mặc định của SQL Server.

### 3.4. Ba mươi phút trước khi lên

- Cắm sạc, tắt thông báo Windows / Zalo / Messenger, tắt cập nhật tự động.
- Đặt độ phân giải và tỉ lệ zoom để máy chiếu đọc được chữ.
- Đóng các cửa sổ không liên quan. Mở sẵn tài liệu này và video dự phòng.
- Chạy mục 4 trước giờ lên, kiểm tra xong mọi đèn "sẵn sàng", rồi để chờ.

---

## 4. Khởi động hệ thống

Khởi động **theo thứ tự phụ thuộc**: thành phần được dùng chạy trước, thành phần dùng nó chạy sau. Đó là CSDL → API → các phía dùng API. Mỗi thành phần chạy trong **một cửa sổ PowerShell riêng**, để nhìn được nhật ký (log) của từng phần và tắt riêng từng phần.

| Bước | Thành phần | Lệnh | Kiểm tra đã sẵn sàng |
|---|---|---|---|
| 0 | SQL Server | Dịch vụ `MSSQLSERVER` tự chạy cùng Windows | `sqlcmd -S . -E -C -Q "SELECT COUNT(*) FROM QuanCaPheDB.dbo.TenMon"` ra số món |
| 1 | Backend API | Cửa sổ 1 (lệnh bên dưới) | Mở http://localhost:3000/api/v1/health báo kết nối CSDL tốt. Swagger ở http://localhost:3000/docs |
| 2 | Web admin | Cửa sổ 2 | Mở http://localhost:5101, đăng nhập `quanly` |
| 3 | Landing | Cửa sổ 3 | Mở http://localhost:5200, thấy khối "Món best seller của quán" |
| 4 | Máy ảo + kết nối | Bật LDPlayer, cửa sổ 4 chạy `adb reverse` | Lệnh `adb … reverse --list` có dòng `tcp:3000 tcp:3000` |
| 5 | App tablet | Bấm biểu tượng **Coffee Shop** trong LDPlayer | Thấy menu có ảnh và giá |

Lệnh từng cửa sổ:

**Cửa sổ 1 — API.** Chuỗi kết nối tới `.` (instance mặc định) đã đặt bằng user-secrets của backend.
```powershell
cd C:\dev\Coffeshop\01-Backend-api
```
```powershell
dotnet run
```

**Cửa sổ 2 — Web admin**
```powershell
cd C:\dev\Coffeshop\03-Web-Admin
```
```powershell
dotnet run --project CoffeeShop.Admin.csproj
```

**Cửa sổ 3 — Landing**
```powershell
dotnet run --project C:\dev\Coffeshop\04-Landing-Page\CoffeeShop.Landing.csproj
```

**Cửa sổ 4 — Nối máy ảo với API** (sau khi LDPlayer đã bật xong)
```powershell
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" -s emulator-5554 reverse tcp:3000 tcp:3000
```

**Vì sao chạy bằng `dotnet run`, không bấm F5 trong Visual Studio / VS Code:**
- F5 là **chế độ gỡ lỗi**: gắn trình gỡ lỗi, chậm hơn, tốn RAM, dễ dừng giữa chừng ở breakpoint.
- `dotnet run` chạy ứng dụng bằng máy chủ web Kestrel, đúng cách ASP.NET Core chạy khi triển khai.
- IDE là công cụ phát triển, không phải một phần của hệ thống.

**Landing chạy thế nào:** landing chỉ gồm file HTML/CSS/JS/ảnh trong `wwwroot`. Project `CoffeeShop.Landing` là một server ASP.NET Core tối giản chỉ phục vụ các file đó (cổng 5200), đóng vai hosting tĩnh / CDN khi triển khai thật; triển khai thật có thể chép nguyên `wwwroot` lên hosting tĩnh. Không mở thẳng file `index.html` bằng đường dẫn `file://`, vì trình duyệt chặn gọi API từ trang `file://`.

---

## 5. Kịch bản demo (khoảng 12–15 phút)

Demo theo **đường đi của một đơn hàng thật trong quán**, từ khách tới chủ quán. Mỗi bước nêu ai làm, làm gì, và điểm cần nói.

| # | Vai | Màn hình | Thao tác | Điểm cần nói |
|---|---|---|---|---|
| 1 | Khách | Landing (trình duyệt, chế độ điện thoại F12) | Xem đầu trang → Giới thiệu → Món best seller → bấm "Xem toàn bộ menu", chọn tab danh mục | Trang tĩnh tách riêng, lấy món và giá thật từ API công khai, không cần đăng nhập |
| 2 | Khách | Tablet | Chọn món, chọn size / topping (trà sữa), thêm vào giỏ, đặt đơn | Tablet gọi `POST /api/v1/don-hang`; kiểu món quyết định có size / topping hay không |
| 3 | Nhân viên | Web admin → Đơn hàng | Đơn mới hiện trong khoảng 1 giây, có thông báo và âm thanh | SignalR: backend "rung chuông" khi có đơn, web tải lại qua REST; mất kết nối thì tự hỏi lại mỗi 3 giây |
| 4 | Nhân viên | Web admin → Đơn hàng | Bắt đầu chuẩn bị → hệ thống trừ kho | Kho trừ lúc bắt đầu pha (thủ tục `sp_BatDauPhaVaTruKho`), thiếu nguyên liệu thì báo, tồn không bao giờ âm |
| 5 | Nhân viên | Web admin → Đơn hàng | Thu tiền (tiền mặt hoặc QR) → Đã phục vụ | Phải thu tiền trước khi phục vụ; trạng thái thanh toán và trạng thái phục vụ tách riêng |
| 6 | Chủ quán | Web admin → Kho | Xem tồn và lịch sử kho vừa trừ theo đơn | Mỗi dòng lịch sử ghi lượng và thành tiền |
| 7 | Chủ quán | Web admin → Tổng quan | Xem doanh thu, lãi gộp, giờ cao điểm, món bán chạy; xuất Excel | Doanh thu tính theo giờ thu tiền |
| 8 | Chủ quán | Web admin → Món | Đổi giá hoặc tạm hết một món | — |
| 9 | Khách | Landing + Tablet | Tải lại: giá mới / "Tạm hết" hiện ngay | Một nguồn dữ liệu duy nhất: API |
| 10 | Nhân viên | Đăng nhập `nhanvien` | Chỉ thấy Đơn hàng và Món (chỉ xem) | Phân quyền theo vai trò, kiểm tra cả ở API (403) |

Nếu bị giới hạn thời gian, bỏ bước 8–10 trước. Bước 1–5 là luồng chính.

---

## 6. Khi có sự cố

| Hiện tượng | Nguyên nhân hay gặp | Cách xử lý |
|---|---|---|
| Cửa sổ API báo lỗi kết nối CSDL | Dịch vụ SQL Server chưa chạy | Bật dịch vụ `MSSQLSERVER` (services.msc), chạy lại API |
| `dotnet run` báo cổng đang bị dùng | Còn bản chạy cũ (hoặc F5 từ IDE) | Đóng cửa sổ / IDE cũ rồi chạy lại |
| Tablet báo "Không kết nối được máy chủ" | LDPlayer khởi động lại nên mất `adb reverse`, hoặc API chưa chạy | Chạy lại lệnh cửa sổ 4, rồi mở lại app |
| `adb` báo không thấy thiết bị | Chưa bật "Gỡ lỗi ADB" trong LDPlayer | Bật trong Cài đặt → Khác, chạy `adb … devices` (đường dẫn như mục 3.2) |
| Landing báo "Chưa tải được menu…" | API chưa chạy xong | Chờ: trang tự thử lại mỗi 5 giây trong 2 phút |
| Landing / web admin hiện bản cũ | Trình duyệt dùng bộ nhớ đệm | Ctrl+F5 |
| Đơn mới không hiện ngay | Mất kết nối SignalR | Vẫn hiện sau tối đa 3 giây nhờ cơ chế dự phòng; bấm Làm mới nếu cần |
| Hỏng nặng, không sửa kịp | — | Chuyển sang video dự phòng, nói tiếp theo kịch bản |

---

## 7. Câu hỏi có thể bị hỏi

**Vì sao phải chạy nhiều thứ như vậy?**
Mỗi cửa sổ là một thành phần độc lập trong kiến trúc. Hệ thống thật cũng chạy riêng: CSDL và API trên máy chủ, web admin trên hosting, landing trên hosting tĩnh, app trên tablet. Gộp lại chỉ đổi cách bấm, không đổi kiến trúc.

**Vì sao không deploy lên mạng để demo?**
Để không phụ thuộc internet nơi báo cáo. Code không đổi khi triển khai, chỉ đổi địa chỉ trong file cấu hình (mục 2).

**`adb reverse` có phải mẹo để chạy được không?**
Không. Đây là công cụ chính thức của Android để máy ảo hoặc máy cắm USB gọi server phát triển trên máy tính. Khi chạy thật, tablet gọi địa chỉ máy chủ trong mạng của quán.

**Vì sao landing tách khỏi web admin?**
Khách cần trang mở nhanh trên điện thoại, không cần đăng nhập. Web admin là ứng dụng Blazor WASM có phân quyền, phải tải vài MB trước khi chạy. Hai phần chỉ chung API, đúng cách các nền tảng thường làm.

**Dữ liệu trên landing và tablet có đồng bộ với web admin không?**
Có. Cả ba đều đọc từ một API và một CSDL (bước 8–9 của kịch bản). Riêng trang đơn hàng của web admin còn nhận "chuông" SignalR để cập nhật gần như ngay lập tức.

**Hai đơn đặt cùng lúc có làm kho âm không?**
Không. Kho chỉ trừ lúc bắt đầu pha, trong một giao dịch có điều kiện. CSDL có ràng buộc tồn không âm, thiếu thì trả lỗi `HET_NGUYEN_LIEU`.

**Bảo mật thế nào?**
Đăng nhập trả JWT, API kiểm tra vai trò ở từng đường dẫn. Chỉ các API đọc menu và đặt đơn từ tablet là công khai. Toàn bộ phần quản lý chỉ dành cho người đã đăng nhập, phần chỉ Quản lý được làm thì API trả 403 với nhân viên.

---

## 8. Kết thúc

1. Bấm Ctrl+C ở cửa sổ 3, 2, 1 (ngược thứ tự khởi động), rồi đóng LDPlayer.
2. Khôi phục CSDL từ bản sao lưu (mục 3.3) nếu muốn bỏ các đơn tạo trong buổi demo.

---

## Nguồn tham khảo

- Android Developers, [Access a local development server](https://developer.android.com/develop/ui/views/layout/webapps/access-local-server) và [Set up Android Emulator networking](https://developer.android.com/studio/run/emulator-networking.html) — `adb reverse`, mạng của máy ảo.
- Wikipedia, [Deployment environment](https://en.wikipedia.org/wiki/Deployment_environment); GOV.UK Service Manual, [Working in pre-production environments](https://www.gov.uk/service-manual/making-software/development-environment.html) — các môi trường development / staging / production.
- University of Washington CSE 403, [How to give a demo presentation](https://courses.cs.washington.edu/courses/cse403/25au/project/demo.html); UNT, [Software Engineering Workbook — Demos](https://openbooks.library.unt.edu/seworkbook/chapter/chapter-11-demos); Columbia, [Hints for Presenting Demos](https://www.cs.columbia.edu/~hgs/etc/demo-hints.html) — kịch bản, diễn tập, video dự phòng.
- Martin Kleppmann, [How to pull off a slick tech demo](https://martin.kleppmann.com/2009/09/12/how-to-pull-off-a-slick-tech-demo-in-5-easy-steps.html); Atomic Object, [Best practices for an app demo](https://spin.atomicobject.com/remote-app-demo/) — chuẩn bị môi trường, tắt thông báo, dữ liệu demo riêng.
