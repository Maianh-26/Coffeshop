# Landing page Coffee Shop

Trang giới thiệu quán cho khách: trang chủ (`index.html`) và trang Menu (`menu.html`).
Trang chỉ **đọc** dữ liệu qua API công khai của `CoffeeShop.Api` (`01-Backend-api`), không cần đăng nhập.
Project này tách riêng khỏi web admin (`03-Web-Admin`) từ 21/12/2026; hai bên không dùng chung code, chỉ chung API.

## Cấu trúc

```
04-Landing-Page/
  CoffeeShop.Landing.sln      ← mở bằng Visual Studio
  CoffeeShop.Landing.csproj   ← ASP.NET Core tối giản, chỉ phục vụ file tĩnh
  Program.cs
  Properties/launchSettings.json   ← cổng 5200
  wwwroot/                    ← toàn bộ trang: index.html, menu.html, css/, js/, images/, lib/
  docs/                       ← tài liệu thiết kế, nghiên cứu landing
```

## Chạy

1. Chạy backend trước (`01-Backend-api`, cổng 3000), nếu không trang Menu báo "Chưa tải được menu…" và tự thử lại.
2. Mở `CoffeeShop.Landing.sln` trong Visual Studio rồi bấm F5, hoặc:

```powershell
dotnet run --project C:\dev\Coffeshop\04-Landing-Page\CoffeeShop.Landing.csproj
```

3. Mở http://localhost:5200

## Cấu hình (`wwwroot/js/cau-hinh.js`)

- `API_URL`: địa chỉ backend.
- `QUAN`, `GIOI_THIEU`: thông tin quán, món ở đầu trang và món nổi bật.
- `TET`: bật / tắt trang trí Tết.

Sửa CSS / JS thì tăng số `?v=N` ở cả `index.html` và `menu.html` để trình duyệt tải bản mới.

## Triển khai thật

Chép nguyên thư mục `wwwroot` lên hosting tĩnh (hoặc `dotnet publish -c Release` rồi chạy như một web ASP.NET Core).
Đổi `API_URL` sang địa chỉ backend thật.
