# Coffee Shop — App tablet (Flutter)

App khách tự đặt món trên tablet tại quán: xem menu → chọn món (size và topping với trà sữa, trà trái cây; mức đá, đường với đồ uống) → giỏ hàng → **Thanh toán** → quét mã **VietQR**. Khách muốn trả tiền mặt thì trả tại quầy. Nhân viên xác nhận đã thu tiền trên web admin, tablet tự báo thanh toán thành công.

## Cần cài trước

| Công cụ | Ghi chú |
|---|---|
| [Flutter](https://docs.flutter.dev/get-started/install) **3.44** trở lên (Dart ≥ 3.12) | Kiểm tra: `flutter --version`, `flutter doctor` |
| Visual Studio có workload **"Desktop development with C++"** | Chỉ cần nếu chạy trên **Windows** |
| Android Studio + máy ảo hoặc tablet thật | Chỉ cần nếu chạy trên **Android** |
| Backend `01-Backend-api` đang chạy | Xem mục 2 |

## 1. Tải code

```bash
git clone https://github.com/Maianh-26/Coffeshop.git
cd Coffeshop
git pull origin main
```

## 2. Chạy backend trước

Làm theo [01-Backend-api/README.md](../01-Backend-api/README.md) để tạo CSDL và chạy API, rồi mở thử http://localhost:3000/api/v1/health, thấy `"database":"connected"` là được.

Địa chỉ API mặc định của app:

| Chạy trên | Địa chỉ |
|---|---|
| Windows, trình duyệt | `http://127.0.0.1:3000/api/v1` |
| Android | `http://10.0.2.2:3000/api/v1` (chỉ đúng với máy ảo của Android Studio) |

LDPlayer và tablet thật phải truyền địa chỉ bằng `--dart-define=API_BASE_URL=...` như mục 3.

## 3. Chạy app

```bash
cd 02-Flutter-Tablet
flutter pub get
flutter run -d windows        # chạy trên Windows
flutter run -d chrome         # hoặc trên trình duyệt
flutter run                   # hoặc trên máy ảo của Android Studio
```

**LDPlayer 9**: bật gỡ lỗi ADB trong Cài đặt → Khác, rồi chạy (PowerShell):

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" -s emulator-5554 reverse tcp:3000 tcp:3000
flutter run -d emulator-5554 --release --dart-define=API_BASE_URL=http://127.0.0.1:3000/api/v1
```

Lệnh `adb reverse` mất tác dụng khi tắt LDPlayer, mỗi lần mở lại phải chạy lại. App đã cài thì chỉ cần lệnh đó rồi mở app, không phải build lại.

**Tablet thật** (cùng Wi-Fi với máy chạy API): lấy IPv4 của máy chạy API bằng `ipconfig`, chạy API ở chế độ nghe mạng LAN (tại `01-Backend-api`):

```bash
dotnet run --urls http://0.0.0.0:3000
```

rồi chạy app với địa chỉ đó:

```bash
flutter run --dart-define=API_BASE_URL=http://192.168.1.10:3000/api/v1
```

Máy chạy API phải mở cổng 3000 trên Windows Firewall.

**Tài khoản nhận tiền QR** mặc định là tài khoản của quán (MB Bank). Đổi khi build:

```bash
flutter run --dart-define=BANK_BIN=970422 --dart-define=BANK_ACCOUNT=<số tài khoản>
```

## 4. Thử luồng thanh toán

1. Tablet: chọn món → **Giỏ hàng** → **Thanh toán** → hiện mã VietQR, có sẵn số tiền và nội dung `DH{mã đơn}`.
2. Web admin (http://localhost:5101) → **Đơn hàng** → chọn đơn → chọn hình thức **Chuyển khoản** hoặc **Tiền mặt** → xác nhận đã thu tiền.
3. Trong khoảng 3 giây tablet hiện "Thanh toán thành công" (hoặc "Đã thanh toán bằng tiền mặt") → bấm **X** để về Danh mục.

Các trường hợp khác:

| Trường hợp | Tablet làm gì |
|---|---|
| Khách quay lại đổi giỏ sau khi đã hiện QR, rồi bấm Thanh toán | Hỏi "Bạn đã chuyển khoản … cho đơn DH… chưa?". **Đã chuyển khoản** → giữ đơn cũ, chờ nhân viên xác nhận, món thêm ở lại giỏ để trả riêng. **Chưa chuyển khoản** → hủy đơn cũ, tạo đơn mới |
| Đơn 0 đ (khuyến mãi 100%) | Không hiện mã QR, vẫn chờ nhân viên xác nhận |
| Mất mạng lúc đặt đơn | Báo lỗi và hiện nút **Thử lại**; thử lại không tạo đơn trùng |

## 5. Kiểm tra code

```bash
flutter analyze
flutter test
```

## Cấu trúc thư mục

```
lib/
├── main.dart                 Khung app, điều hướng, luồng thanh toán
├── cart.dart                 Giỏ hàng + tạo đơn (CartStore)
├── data.dart                 Mức đá / đường, định dạng số, giới hạn số phần
├── theme.dart                Màu và kiểu chữ
├── config/api_config.dart    Địa chỉ backend
├── models/                   Món, size, topping, danh mục (từ API)
├── pages/                    Danh mục, Giỏ hàng
├── payment/vietqr.dart       Sinh mã VietQR động (chuẩn EMVCo/NAPAS)
├── providers/                Tải menu từ API
├── services/                 Gọi API (menu, đơn hàng)
└── widgets/                  Header, popup thanh toán, thành phần dùng chung
test/                         Test: menu, giỏ hàng, VietQR, luồng thanh toán
```

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| "Không kết nối được máy chủ" | Backend chưa chạy, sai IP / cổng, tường lửa chặn cổng 3000, hoặc mở lại LDPlayer mà chưa chạy `adb reverse` |
| Tablet chờ mãi không báo thành công | Đơn chưa được xác nhận thu tiền trên web admin, hoặc web admin và tablet đang trỏ hai backend khác nhau |
| `Unable to generate build files` khi chạy Windows | Cài workload "Desktop development with C++" trong Visual Studio; không để project trong thư mục Temp |
| App ngân hàng báo mã QR không hợp lệ | Kiểm tra `BANK_BIN` / `BANK_ACCOUNT` |
