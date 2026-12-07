# Hướng dẫn đọc code — Web Admin Coffee Shop

Bộ tài liệu này giúp trả lời nhanh câu hỏi kiểu **"Nút này em code ở đâu, gọi tới đâu, tham chiếu đến đâu?"** cho từng màn hình của web admin (Blazor WebAssembly, .NET 8).

> **Cập nhật 04/12/2026:** toàn bộ tài liệu đã đọc lại theo giao diện mới sau đợt rà soát giao diện 02–04/12/2026 — nút / ô / hộp thoại / tab / thông báo dùng lớp **Bootstrap 5.1**, biểu tượng **Bootstrap Icons**, bảng là **RadzenDataGrid** (`Components/DataTable`), nhãn trạng thái là **RadzenBadge** (`Components/StatusBadge`), biểu đồ Tổng quan là **RadzenChart**; nút không còn viền / quầng focus khi bấm hoặc khi Tab. Mỗi tài liệu có bảng **"Các nút trên trang"** (nút → lớp Bootstrap + biểu tượng → hàm xử lý).
>
> Số dòng (ví dụ `Login.razor.cs:52`) đúng với code ngày 04/12/2026. Nếu code bị sửa, số dòng có thể lệch vài dòng — khi đó **tìm theo tên hàm** (ví dụ `HandleLogin`), tên hàm thì không đổi.

## Mục lục

| # | Tài liệu | Màn hình | Trạng thái |
|---|----------|----------|------------|
| 1 | [01-dang-nhap.md](01-dang-nhap.md) | Đăng nhập, Đăng xuất, phân quyền — cập nhật 04/12/2026 | ✅ |
| 2 | [02-tong-quan.md](02-tong-quan.md) | Tổng quan (bộ lọc ngày, doanh thu thuần, biểu đồ RadzenChart, xuất Excel) — cập nhật 04/12/2026 | ✅ |
| 3 | [03-don-hang.md](03-don-hang.md) | Đơn hàng (lọc, số nhận món, phục vụ, thu tiền, xem hóa đơn, tạo/sửa/hủy, báo đơn Tablet ở mọi trang) — cập nhật 04/12/2026 | ✅ |
| 3b | [bao-cao-chi-tiet-trang-don-hang.md](bao-cao-chi-tiet-trang-don-hang.md) | Bản báo cáo / thuyết trình: từng nút → file, dòng, màu, hàm, API, bảng CSDL — số dòng cập nhật 04/12/2026 | ✅ |
| 4 | [04-mon.md](04-mon.md) | Món (Món / Danh mục / Topping, kiểu món theo danh mục, ảnh món, giá + công thức) — cập nhật 04/12/2026 | ✅ |
| 5 | [05-kho.md](05-kho.md) | Kho nguyên liệu (nguyên liệu, nhập / xuất hủy, lịch sử kho) — cập nhật 04/12/2026 | ✅ |
| 6 | [06-khuyen-mai.md](06-khuyen-mai.md) | Khuyến mãi (theo ngày, mỗi ngày một khuyến mãi, món áp dụng) — cập nhật 04/12/2026 | ✅ |
| 7 | [07-tai-khoan.md](07-tai-khoan.md) | Tài khoản (thêm / sửa / xóa, mở khóa, đặt lại mật khẩu, nhập lại mật khẩu) — cập nhật 04/12/2026 | ✅ |
| 8–9 | *(chưa viết)* | Khung trang (sidebar/header), CSS & giao diện | ⏳ |

---

## Kiến trúc trong 30 giây

```
Trình duyệt (Blazor WASM)
 ├─ Pages/<Tính năng>/<Trang>.razor        ← giao diện (HTML + @onclick, @bind)
 │   └─ <Trang>.razor.cs  hoặc  @code {}   ← logic C# của trang (hàm xử lý nút bấm)
 ├─ Models/*.cs                            ← dữ liệu + quy tắc kiểm tra ([Required], [Range]…)
 ├─ Services/*Service.cs                   ← gọi API "api/..." qua HttpClient
 │   └─ Services/Auth/AuthHeaderHandler.cs ← gắn token vào MỌI request
 ├─ Components/*.razor                     ← mảnh giao diện dùng chung (Modal, DataTable, StatusBadge, CrudActions, RefreshButton, NewOrderNotice, Brand…)
 ├─ Layout/MainLayout.razor, AuthLayout    ← khung trang: sidebar + header / trang đăng nhập
 └─ wwwroot/css/app.css, js/app.js         ← CSS bố cục + tô màu lại lớp Bootstrap / biến Radzen, vài hàm JavaScript nhỏ
    (thư viện: css/bootstrap (Bootstrap 5.1), lib/bootstrap-icons, gói Radzen.Blazor)
```

- **`Program.cs`** đăng ký mọi service (dòng 36–60, gồm `AddRadzenComponents()` dòng 39) và tạo `HttpClient` gọi backend tại `Api:BaseUrl` (`wwwroot/appsettings.json`).
- **Bấm nút** trong `.razor` → gọi **hàm C#** (cùng tên trong `@code` hoặc `.razor.cs`) → (nếu có) gọi **Service** → **HttpClient** → `AuthHeaderHandler` → **backend thật**.

> Từ 24/11/2026 mọi trang đều gọi Service → backend thật (đã bỏ dữ liệu mẫu trong trang và API giả). Tài liệu nào còn nhắc "dữ liệu mẫu" là viết cho bản cũ — tra lại theo tên hàm.

---

## Cách tìm code nhanh nhất (áp dụng cho mọi nút / mọi chữ trên màn hình)

### Cách 1 — Tìm theo chữ hiện trên màn hình (nhanh nhất)
1. Nhìn chữ trên nút / tiêu đề, ví dụ **"Xuất Excel"**.
2. Visual Studio: **Ctrl + Shift + F** (Find in Files) → gõ `Xuất Excel` → phạm vi *Entire solution*.
   (VS Code: **Ctrl + Shift + F**; dòng lệnh: `git grep -n "Xuất Excel"`.)
3. Kết quả trỏ tới file `.razor`, ví dụ `Dashboard.razor:30`. Nhìn thuộc tính `@onclick="ExportExcel"` (dòng 28) → biết hàm xử lý tên là `ExportExcel`.
4. Đặt con trỏ vào chữ `ExportExcel` → **F12** (Go To Definition) → nhảy sang `Dashboard.razor.cs:334`.
5. Trong hàm, gặp tên service (ví dụ `AuthService.LoginAsync`) → **F12** tiếp để đi sâu vào service.

### Cách 2 — Tìm theo đường dẫn (URL)
URL `/orders` → tìm `@page "/orders"` → ra `Pages/Orders/Orders.razor`. Bảng tra nhanh:

| URL | File giao diện | File logic | Quyền |
|-----|----------------|-----------|-------|
| `/login` | `Pages/Authentication/Login.razor` | `Login.razor.cs` | Ai cũng vào |
| `/` | `Pages/Dashboard/Dashboard.razor` | `Dashboard.razor.cs` | Admin |
| `/orders` | `Pages/Orders/Orders.razor` | `Orders.razor.cs` + các component trong `Pages/Orders/` | Admin + Nhân viên |
| `/products` | `Pages/Products/Products.razor` | `Products.razor.cs` | Admin |
| `/inventory` | `Pages/Inventory/Inventory.razor` | `Inventory.razor.cs` | Admin |
| `/promotions` | `Pages/Promotions/Promotions.razor` | khối `@code` trong cùng file | Admin |
| `/accounts` | `Pages/Accounts/Accounts.razor` | khối `@code` trong cùng file | Admin |

### Cách 3 — Tìm theo giao diện (CSS)
Chuột phải vào phần tử trên trình duyệt → **Inspect** (F12) → xem `class`, ví dụ `class="detail-section"` → tìm `.detail-section` trong `wwwroot/css/app.css`. CSS riêng của dự án nằm trong **một file** này (không có file `.razor.css`).

- Lớp bắt đầu bằng `btn`, `form-`, `alert`, `nav-`, `card`, `toast`, `modal`, `table` là của **Bootstrap 5.1** (`wwwroot/css/bootstrap/bootstrap.min.css`); `app.css` chỉ **tô lại màu** cho một số lớp (ví dụ `.btn-primary` thành nâu cà phê).
- Lớp `bi bi-…` là biểu tượng **Bootstrap Icons** (`wwwroot/lib/bootstrap-icons`) — tra tên ở icons.getbootstrap.com.
- Lớp `rz-…` là của **Radzen** (bảng, nhãn, biểu đồ) — không sửa trực tiếp; màu đổi bằng biến `--rz-…` trong khối "GIAO DIỆN RADZEN" đầu `app.css`.
- Màu dùng biến (design token) khai báo một lần ở khối `:root` đầu `app.css` (`--coffee-600`, `--success`…).

### Cách 4 — Ai đang dùng hàm / class này?
Con trỏ vào tên → **Shift + F12** (Find All References) → liệt kê mọi nơi gọi tới.

### Mẹo đọc file `.razor`
| Cú pháp | Ý nghĩa |
|---------|---------|
| `@onclick="TenHam"` | Bấm → chạy hàm C# `TenHam` |
| `@bind="bien"` | Ô nhập ↔ biến C# (2 chiều; cập nhật khi rời ô / đổi lựa chọn) |
| `@bind:event="oninput"` | Cập nhật biến **ngay khi gõ** |
| `@if (...) { ... }` | Chỉ vẽ phần này khi điều kiện đúng |
| `@foreach (...)` | Lặp để vẽ danh sách (dòng bảng, option…) |
| `<EditForm OnValidSubmit="X">` | Form có kiểm tra dữ liệu; hợp lệ mới gọi `X` |
| `[Inject]` / `@inject` | Lấy service đã đăng ký trong `Program.cs` |
| `@attribute [Authorize(Roles = Roles.Admin)]` | Chỉ tài khoản Quản lý vào được trang |
| `class="btn btn-primary"`, `<i class="bi bi-plus-lg">` | Nút và biểu tượng lấy từ Bootstrap / Bootstrap Icons, không tự vẽ |
| `<RadzenDataGridColumn Property="…" Title="…">` | Một cột của bảng Radzen (bọc trong `Components/DataTable`) |
