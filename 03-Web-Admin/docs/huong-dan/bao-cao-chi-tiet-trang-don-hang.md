# Báo cáo chi tiết trang Quản lý đơn hàng (`/orders`)

← [Mục lục hướng dẫn](README.md) · Bản ngắn theo nghiệp vụ: [03-don-hang.md](03-don-hang.md)

> **Mục đích:** tài liệu dùng để **thuyết trình / bảo vệ** trang Đơn hàng: mô tả luồng hoạt động, giải thích **từng nút** (nằm ở file nào, dòng nào, thiết kế bằng gì, màu lấy từ đâu, bấm vào chạy hàm nào, gọi API nào, backend làm gì, lưu vào bảng nào trong CSDL).
>
> **Số dòng** ghi theo code ngày **04/12/2026** trên nhánh `web-admin` (cập nhật sau đợt đổi giao diện Bootstrap / Radzen, kiểu món theo danh mục 03/12, nút In hóa đơn chỉ mở hộp xem và thông báo đơn mới ở mọi trang 04/12). Nếu code đổi, tìm theo **tên hàm** (Ctrl+Shift+F trong Visual Studio / VS Code).
>
> Quy ước đường dẫn: web nằm trong `03-Web-Admin/`, backend nằm trong `01-Backend-api/`.

---

## Mục lục

0. [Kịch bản báo cáo từng bước (gợi ý thuyết trình)](#0-kịch-bản-báo-cáo-từng-bước)
1. [Kiến trúc tổng quan — dữ liệu đi qua những đâu](#1-kiến-trúc-tổng-quan)
2. [Các luồng hoạt động của trang](#2-các-luồng-hoạt-động)
3. [Bản đồ màn hình — danh sách toàn bộ nút](#3-bản-đồ-màn-hình--danh-sách-toàn-bộ-nút)
4. [Phân tích sâu nút "Tạo đơn tại quầy" (nút thêm đơn)](#4-phân-tích-sâu-nút-tạo-đơn-tại-quầy)
5. [Giải thích chi tiết các nút còn lại](#5-giải-thích-chi-tiết-các-nút-còn-lại)
6. [Vì sao hiển thị được danh sách đơn — kết nối với bảng `DonHang` trong CSDL](#6-vì-sao-hiển-thị-được-danh-sách-đơn)
7. [Các thành phần dùng chung (hộp thoại, nhãn màu, bảng, lớp gọi API)](#7-các-thành-phần-dùng-chung)
8. [Câu hỏi thường gặp khi bảo vệ](#8-câu-hỏi-thường-gặp-khi-bảo-vệ)
9. [Phụ lục: bảng API đơn hàng](#9-phụ-lục-bảng-api-đơn-hàng)

---

## 0. Kịch bản báo cáo từng bước

Gợi ý trình tự nói + thao tác (khoảng 15–20 phút). Mỗi bước ghi mục cần mở trong tài liệu này.

| Bước | Nói gì | Thao tác demo | Mở code / mục |
|---|---|---|---|
| 1 | Hệ thống có 3 phần: Tablet (khách đặt) → Backend API + SQL Server → Web admin (quầy xử lý). Trang Đơn hàng là nơi nhân viên nhận và xử lý đơn. | Đăng nhập `quanly`, vào **Đơn hàng** | Mục 1 |
| 2 | Một đơn có **2 trạng thái độc lập**: thanh toán và phục vụ. | Chỉ vào cột Trạng thái, cột Thanh toán | Mục 2.1 |
| 3 | Danh sách lấy từ bảng `DonHang` qua API, phân trang 20 đơn/trang ở máy chủ. | Đổi trang, bấm tiêu đề cột Tổng tiền | Mục 6 |
| 4 | **Tạo đơn tại quầy** — phân tích kỹ một nút từ giao diện đến CSDL. | Bấm nút → chọn món, size, số lượng, topping → "Thêm món này vào đơn" → sửa SL → "Tạo đơn hàng" | Mục 4 (phần chính) |
| 5 | Chứng minh dữ liệu đã vào CSDL. | Mở SSMS chạy `SELECT TOP 5 * FROM DonHang ORDER BY MaDonHang DESC` | Mục 6.5 |
| 6 | Xử lý một đơn: gán số nhận món → Bắt đầu chuẩn bị (trừ kho) → Thu tiền → Đã phục vụ. | Làm lần lượt trên đơn vừa tạo | Mục 5.14 → 5.18 |
| 7 | Sửa đơn / Hủy đơn và luật khóa nút. | Chọn đơn đã thu → nút Sửa bị khóa + dòng lý do | Mục 5.1, 5.2, 5.20 |
| 8 | Lọc, tìm kiếm, làm mới. | Gõ mã đơn, chọn "7 ngày qua", lọc "Chưa thu" | Mục 5.4 → 5.10 |
| 9 | Đơn mới từ tablet tự hiện (SignalR + âm báo). | Đặt 1 đơn từ tablet (hoặc Swagger `POST api/v1/don-hang`) | Mục 5.11, 6.6 |
| 10 | Xem hóa đơn (không in ra máy in), kết luận. | Bấm In hóa đơn → hộp xem hóa đơn K80 | Mục 5.19 |

---

## 1. Kiến trúc tổng quan

### 1.1. Ba tầng

```
┌──────────────────────────────┐    HTTP JSON (REST)      ┌──────────────────────────────┐   EF Core / SQL   ┌──────────────────────┐
│ WEB ADMIN (Blazor WebAssembly)│ ───────────────────────▶ │ BACKEND (ASP.NET Core 8 API)  │ ────────────────▶ │ SQL SERVER           │
│ chạy trong trình duyệt        │  api/v1/don-hang/...     │ http://localhost:3000          │                   │ CSDL QuanCaPheDB     │
│ 03-Web-Admin/                 │ ◀─────────────────────── │ 01-Backend-api/                │ ◀──────────────── │ bảng DonHang,        │
│                               │   SignalR "chuông"       │ DonHangController → Service    │                   │ ChiTietDonHang,      │
│                               │   hubs/don-hang          │                                │                   │ ChiTietDonHang_Topping│
└──────────────────────────────┘                          └──────────────────────────────┘                   └──────────────────────┘
```

- **Web không kết nối thẳng CSDL.** Web chỉ gọi API; API mới đọc/ghi SQL Server. Lý do: bảo mật (chuỗi kết nối không nằm trong trình duyệt), một chỗ kiểm tra luật nghiệp vụ dùng chung cho cả Tablet và Web.
- Địa chỉ API cấu hình ở [`wwwroot/appsettings.json`](../../wwwroot/appsettings.json) dòng 3: `"BaseUrl": "http://localhost:3000/"`, được nạp trong [`Program.cs`](../../Program.cs) dòng 17–33 (tạo `HttpClient` có `BaseAddress` = địa chỉ đó).
- Chuỗi kết nối CSDL nằm ở backend: [`01-Backend-api/appsettings.json`](../../../01-Backend-api/appsettings.json) dòng 4 (`Server=.\SQLEXPRESS;Database=QuanCaPheDB;…`).

### 1.2. Đường đi chung của MỌI thao tác trên trang

```
Người dùng bấm nút (file .razor, @onclick="TenHam")
   → Hàm C# trong trang/component (Orders.razor.cs hoặc @code của component)
      → OrderService (Services/OrderService.cs) — mỗi hàm = 1 route API
         → ApiClient (Services/ApiClient.cs) — gửi JSON, đổi lỗi thành ApiException tiếng Việt
            → AuthHeaderHandler (Services/Auth/AuthHeaderHandler.cs dòng 30) — gắn "Authorization: Bearer <token>"
               → HTTP tới backend: DonHangController (01-Backend-api/Controllers/DonHangController.cs)
                  → DonHangService (01-Backend-api/Services/DonHangService.cs) — kiểm tra luật, tính tiền
                     → AppDbContext (EF Core) / stored procedure → SQL Server, bảng DonHang…
                  → DonHangNotifier: rung "chuông" SignalR cho mọi máy đang mở trang
               ← JSON đơn hàng mới nhất
   ← Trang thay dữ liệu, Blazor tự vẽ lại giao diện
```

### 1.3. Các file của trang (thư mục [`Pages/Orders/`](../../Pages/Orders/))

| File | Vai trò |
|---|---|
| [`Orders.razor`](../../Pages/Orders/Orders.razor) | **Giao diện** trang: thanh công cụ, các nút Tạo / Sửa / Hủy, bảng, khung chi tiết, nơi đặt các hộp thoại |
| [`Orders.razor.cs`](../../Pages/Orders/Orders.razor.cs) | **Logic** trang (partial class): tải danh sách, lọc, chọn đơn, nhận đơn mới, mở/đóng hộp thoại, xử lý kết quả |
| [`OrderFilterBar.razor`](../../Pages/Orders/OrderFilterBar.razor) + [`OrderFilters.cs`](../../Pages/Orders/OrderFilters.cs) | Thanh tìm kiếm + bộ lọc; đối tượng giữ giá trị lọc |
| [`OrderTable.razor`](../../Pages/Orders/OrderTable.razor) | Bảng danh sách đơn (RadzenDataGrid) |
| [`OrderFormModal.razor`](../../Pages/Orders/OrderFormModal.razor) | **Hộp Tạo đơn tại quầy / Sửa đơn** |
| [`OrderSummary.razor`](../../Pages/Orders/OrderSummary.razor) | Phiếu món đã đặt trong khung chi tiết |
| [`ServingPanel.razor`](../../Pages/Orders/ServingPanel.razor) | Số nhận món + nút Bắt đầu chuẩn bị / Xác nhận đã phục vụ |
| [`PaymentBox.razor`](../../Pages/Orders/PaymentBox.razor) + [`PayConfirmModal.razor`](../../Pages/Orders/PayConfirmModal.razor) | Khối thu tiền + hộp hỏi lại trước khi ghi thu tiền |
| [`CancelOrderModal.razor`](../../Pages/Orders/CancelOrderModal.razor) | Hộp Hủy đơn (chỉ Quản lý) |
| [`OrderReceipt.razor`](../../Pages/Orders/OrderReceipt.razor) | Mẫu hóa đơn (ẩn trên trang) + hộp **xem** hóa đơn — không in ra máy in (chủ quán 04/12/2026) |
| [`NewOrderBanner.razor`](../../Pages/Orders/NewOrderBanner.razor), [`StaleOrdersBanner.razor`](../../Pages/Orders/StaleOrdersBanner.razor) | Thông báo đơn mới từ Tablet, thông báo đơn treo |
| [`ActionResult.razor`](../../Pages/Orders/ActionResult.razor) | Dòng báo kết quả thao tác |
| [`OrderFormat.cs`](../../Pages/Orders/OrderFormat.cs) | Định dạng tiền `29.000 đ` |
| [`ShortageReader.cs`](../../Pages/Orders/ShortageReader.cs) | Đọc danh sách nguyên liệu thiếu từ lỗi 422 |
| [`Services/OrderService.cs`](../../Services/OrderService.cs) | Các hàm gọi API đơn hàng |
| [`Services/OrderRealtime.cs`](../../Services/OrderRealtime.cs) | Kết nối SignalR nhận "chuông" đơn mới / đơn đổi |
| [`Components/NewOrderNotice.razor`](../../Components/NewOrderNotice.razor) + [`Services/UnseenTabletOrders.cs`](../../Services/UnseenTabletOrders.cs) | Báo đơn mới từ Tablet khi đang ở **trang khác** (đặt trong `MainLayout`) — mục 5.11 |
| [`Models/DonHang.cs`](../../Models/DonHang.cs) | Lớp dữ liệu `DonHang`, `ChiTietDon`, các request, các hằng trạng thái |

**Nguyên tắc chia:** component nào **gọi API** thì tự gọi (`OrderFormModal`, `ServingPanel`, `PayConfirmModal`, `CancelOrderModal`) rồi báo kết quả về trang qua `EventCallback` (`OnSaved`, `OnChanged`, `OnPaid`, `OnCancelled`, `OnConflict`). Component còn lại chỉ vẽ.

---

## 2. Các luồng hoạt động

### 2.1. Hai trạng thái độc lập của một đơn

| Loại | Cột trong bảng `DonHang` | Giá trị | Hiển thị (Models/DonHang.cs) |
|---|---|---|---|
| **Thanh toán** | `TrangThaiThanhToan` | `PENDING` → `PAID`, hoặc `CANCELLED` | Chưa thu · Đã thu · Đã hủy (`TrangThaiDon.Label`, dòng 156) |
| **Phục vụ** | `TrangThaiPhucVu` | `WAITING` → `PREPARING` → `SERVED` (không bỏ bước, không lùi) | Chờ phục vụ · Đang chuẩn bị · Đã phục vụ (`TrangThaiPhucVus.Label`, dòng 225) |

Ngoài ra: `SoNhanMon` (số trên bảng gỗ đưa khách, 1–50), `PhuongThucThanhToan` (`CASH` / `QR_TRANSFER` / `NULL` = chưa chọn).

### 2.2. Luồng 1 — Đơn từ Tablet (khách tự đặt)

1. Khách chọn món trên tablet → tablet gọi `POST api/v1/don-hang` (không cần đăng nhập — `[AllowAnonymous]`, DonHangController dòng 26).
2. Backend lưu đơn `PENDING` + `WAITING`, `MaNguoiDung = NULL` (nghĩa là đơn từ tablet), rồi rung chuông SignalR `ReceiveNewOrder`.
3. Web đang mở trang nghe chuông → tải lại danh sách → phát hiện mã đơn lớn hơn mã đã thấy và `MaNguoiDung == null` → hiện **thanh vàng "Đơn mới"**, **thông báo nổi 5 giây**, **âm báo "tinh tinh"**, nhãn **"Mới"** trên dòng.
4. Nhân viên bấm **Xem** → xử lý như Luồng 3.
5. Nếu lúc đó máy đang mở **trang khác** (Tổng quan, Món, Kho…): `Components/NewOrderNotice` (nằm trong `MainLayout`) nghe chuông, hiện thông báo nổi "Đơn mới #… từ Tablet" có nút **Xem** và phát âm báo; bấm Xem → mở `/orders?don=…` đúng đơn đó.

### 2.3. Luồng 2 — Đơn tạo tại quầy (khách gọi trực tiếp)

Nhân viên bấm **Tạo đơn tại quầy** → chọn món → **Tạo đơn hàng** → backend lưu đơn (có `MaNguoiDung` = nhân viên đang đăng nhập) → trang mở luôn khung chi tiết đơn đó. Phân tích đầy đủ ở **Mục 4**.

### 2.4. Luồng 3 — Xử lý một đơn tại quầy

```
           ┌─────────── (có thể làm trước hoặc sau) ──────────┐
           ▼                                                   ▼
[Gán số nhận món] → [Bắt đầu chuẩn bị] ──(kho bị trừ)──▶ [Xác nhận đã thu tiền] → [Xác nhận đã phục vụ]
   PUT so-nhan-mon    PUT trang-thai-phuc-vu = PREPARING     POST thanh-toan            PUT trang-thai-phuc-vu = SERVED
                      sp_BatDauPhaVaTruKho                   sp_ThanhToan               (bắt buộc đã PAID; giải phóng số)
```

- **Thu tiền** và **Bắt đầu chuẩn bị** làm trước sau đều được.
- **Phải thu tiền xong mới được "Đã phục vụ"** (nút bị khóa kèm dòng hướng dẫn; backend cũng chặn bằng 409).
- **Kho trừ lúc bấm "Bắt đầu chuẩn bị"**, không trừ lúc thu tiền. Thiếu nguyên liệu → báo đỏ, liệt kê "Tên: cần a, còn b", đơn giữ nguyên "Chờ phục vụ".

### 2.5. Luồng 4 — Sửa và Hủy

- **Sửa đơn:** chỉ đơn **chưa thu tiền và còn "Chờ phục vụ"** (`DonHang.CoTheSua`, Models/DonHang.cs dòng 58).
- **Hủy đơn:** chỉ **Quản lý**, cần lý do; đơn đã phục vụ không hủy được; đơn đã thu → tự đánh dấu hoàn tiền; đơn đang chuẩn bị → nguyên liệu đã trừ không cộng lại.

### 2.6. Bảng nút theo trạng thái đơn

| Trạng thái đơn | Sửa đơn | Hủy đơn (QL) | Số nhận món | Nút phục vụ | Khối thu tiền | In hóa đơn |
|---|---|---|---|---|---|---|
| Chưa thu + Chờ phục vụ | ✅ | ✅ | nhập/đổi | **Bắt đầu chuẩn bị** | ✅ | ✅ |
| Chưa thu + Đang chuẩn bị | ❌ | ✅ (không trả kho) | nhập/đổi | Xác nhận đã phục vụ (**khóa**, cần thu tiền) | ✅ | ✅ |
| Đã thu + Chờ phục vụ | ❌ | ✅ (hoàn tiền) | nhập/đổi | Bắt đầu chuẩn bị | ẩn | ✅ |
| Đã thu + Đang chuẩn bị | ❌ | ✅ (hoàn tiền) | nhập/đổi | **Xác nhận đã phục vụ** | ẩn | ✅ |
| Đã phục vụ | ❌ | ❌ | chỉ xem | không có | ẩn | ✅ |
| Đã hủy | ❌ | ❌ | chỉ xem | không có | ẩn | ❌ |

---

## 3. Bản đồ màn hình — danh sách toàn bộ nút

```
┌─ Thanh vàng "Đơn mới #… từ Tablet" [Xem] [×]                       (NewOrderBanner)      → 5.11
├─ Thanh vàng "Còn n đơn chưa thu từ trước hôm nay" [Xem các đơn này] (StaleOrdersBanner)  → 5.12
├─ THANH CÔNG CỤ ─────────────────────────────────────────────────────────────────────────
│  [🔍 Tìm mã đơn, số nhận món…] [Bộ lọc (n)] [⟳]                                          → 5.4, 5.5, 5.9
│  [Hôm nay ▾] (Từ ngày)(Đến ngày)[Áp dụng] [Tất cả trạng thái ▾] [Tất cả thanh toán ▾]     → 5.6, 5.7, 5.8
│  ─────────────────────────────────────────
│  [+ Tạo đơn tại quầy] [✎ Sửa đơn] [🗑 Hủy đơn]        "Nhận đơn trực tiếp" [🔊]          → 4, 5.1, 5.2, 5.3
│  Dòng lý do nút khóa · Dòng kết quả thao tác
├─ BẢNG ĐƠN: Mã đơn ▲▼ | Số nhận món | Trạng thái | Tổng tiền ▲▼ | Thanh toán | Thời gian tạo → 5.10
│  « ‹ 1 2 3 › »
└─ KHUNG CHI TIẾT (bên phải, khi chọn 1 đơn)                                                → 5.13
     Đơn hàng #123  [Chờ phục vụ] [Chưa thu]                       [×]
     Tạo lúc / Thanh toán / Thu tiền lúc / Lý do hủy
     Món đã đặt (phiếu)
     Số nhận món [ô số][Lưu số]                                                            → 5.14
     [☕ Bắt đầu chuẩn bị]  hoặc  [✓ Xác nhận đã phục vụ]                                    → 5.15, 5.16
     Cần thu 59.000 đ  [Tiền mặt|Chuyển khoản]  [Xác nhận đã thu tiền mặt]                 → 5.17, 5.18
     [🖨 In hóa đơn]                                                                         → 5.19
Hộp thoại: Tạo/Sửa đơn (4), Xác nhận thu tiền (5.18), Hủy đơn (5.20)
```

---

## 4. Phân tích sâu nút "Tạo đơn tại quầy"

> Trên giao diện nút "thêm đơn" có chữ **"Tạo đơn tại quầy"** (dấu `+`). Đây là nút tạo đơn khi khách gọi trực tiếp ở quầy (đơn từ tablet thì tự vào, không cần nút).

### 4.1. Nút nằm ở đâu trong code?

[`Pages/Orders/Orders.razor`](../../Pages/Orders/Orders.razor) **dòng 34–41**:

```razor
<button type="button" class="btn btn-primary"
        @ref="createButtonRef"
        @onclick="OpenCreateOrder">

    <i class="bi bi-plus-lg" aria-hidden="true"></i>
    Tạo đơn tại quầy

</button>
```

Nút nằm trong khối `<div class="action-bar action-bar-split toolbar-actions">` (dòng 30) → `<div class="action-group">` (dòng 32), cùng hàng với **Sửa đơn** và **Hủy đơn**. Khối này nằm trong `<section class="panel orders-toolbar">` (dòng 19) — tức phần thanh công cụ phía trên bảng.

### 4.2. Làm sao thiết kế được nút như thế này?

Nút được ghép từ **4 phần**, không tự vẽ bằng CSS (quy định của dự án: chỉ dùng thư viện chuẩn):

| Phần | Code | Từ đâu ra | Tác dụng |
|---|---|---|---|
| Thẻ nút | `<button type="button">` | HTML chuẩn | `type="button"` để không vô tình submit form |
| Kiểu dáng | `class="btn btn-primary"` | **Bootstrap 5.1** — file `wwwroot/css/bootstrap/bootstrap.min.css`, nạp ở [`wwwroot/index.html`](../../wwwroot/index.html) dòng 23 | `btn` = bo góc, đệm, cỡ chữ của nút; `btn-primary` = nút chính (nền đặc) |
| Biểu tượng `+` | `<i class="bi bi-plus-lg" aria-hidden="true"></i>` | **Bootstrap Icons 1.13.2** — `wwwroot/lib/bootstrap-icons/`, nạp ở `index.html` dòng 25 | Vẽ dấu cộng bằng font icon; `aria-hidden` để trình đọc màn hình không đọc icon |
| Hành vi | `@onclick="OpenCreateOrder"` | Cú pháp **Blazor** | Bấm → gọi hàm C# `OpenCreateOrder` |
| Tham chiếu | `@ref="createButtonRef"` | Blazor `ElementReference` | Để code đưa con trỏ (focus) trở lại nút này khi cần (`Orders.razor.cs` dòng 1021–1025, `focusCreateButton`) |

Muốn làm một nút tương tự: chép đúng mẫu trên, đổi chữ, đổi icon (tra tên ở icons.getbootstrap.com), đổi hàm trong `@onclick`.

### 4.3. Màu của nút làm ở đâu? Làm sao ra được màu nâu này?

1. Bootstrap gốc cho `btn-primary` màu **xanh dương** `#0d6efd`.
2. Dự án **tô lại** lớp này bằng màu thương hiệu cà phê trong [`wwwroot/css/app.css`](../../wwwroot/css/app.css) **dòng 229–242**:

```css
.btn-primary,
.btn-primary:focus,
.btn-primary:disabled {
    color: var(--surface);              /* chữ trắng  #ffffff */
    background-color: var(--coffee-600); /* nền nâu    #89543a */
    border-color: var(--coffee-600);
}
    .btn-primary:hover:not(:disabled),
    .btn-primary:active:not(:disabled) {
        color: var(--surface);
        background-color: var(--coffee-700); /* rê chuột / bấm: nâu đậm hơn #6e412c */
        border-color: var(--coffee-700);
    }
```

3. Các biến màu (**design token**) khai báo một lần ở đầu `app.css`, khối `:root` **dòng 6–14** (`--coffee-50` … `--coffee-800`) và `--surface: #ffffff` (dòng 21).
4. **Không có viền / quầng sáng khi bấm hay khi Tab** (chủ quán 04/12/2026): `app.css` dòng 212–227 tắt `outline` và `box-shadow` của `.btn:focus`, `.btn-close:focus`, nhãn `.btn-check`, tab `.nav-link`, phân trang `.page-link`; Radzen tắt bằng biến `--rz-outline-focus: none`.
5. **Vì sao màu của dự án thắng màu Bootstrap?** Thứ tự nạp CSS ở `index.html`: Bootstrap (dòng 23) → Bootstrap Icons → Radzen → **app.css (dòng 29)**. Cùng một selector `.btn-primary`, file nạp **sau** sẽ ghi đè.
6. `app.css?v=164`: số phiên bản để trình duyệt tải bản CSS mới (sửa CSS thì tăng số này).

> Cách "ra" được màu: chọn tông nâu cà phê làm thương hiệu → đặt thành biến `--coffee-600` → mọi nút chính, menu, bảng (biến Radzen `--rz-primary`, dòng 83) cùng dùng biến này nên toàn web đồng bộ một màu; đổi một chỗ là đổi cả web.

### 4.4. Bấm nút thì chương trình chạy những gì?

**Bước 1 — Hàm xử lý bấm:** [`Orders.razor.cs`](../../Pages/Orders/Orders.razor.cs) **dòng 864–869**

```csharp
private void OpenCreateOrder()
{
    ClearAlert();          // xóa dòng thông báo của thao tác trước
    editingOrder = null;   // null = TẠO MỚI (khác null = đang SỬA đơn đó)
    isOrderModalOpen = true; // bật cờ "đang mở hộp"
}
```

**Bước 2 — Blazor tự vẽ lại trang.** Sau mỗi sự kiện `@onclick`, Blazor gọi lại phần giao diện. Ở [`Orders.razor`](../../Pages/Orders/Orders.razor) **dòng 189–192**:

```razor
@if (isOrderModalOpen)
{
    <OrderFormModal PageToken="pageCts.Token" EditOrder="editingOrder"
                    OnSaved="OnOrderSaved" OnClose="CloseOrderModal" OnConflict="OnConflict" />
}
```

Cờ `isOrderModalOpen` vừa thành `true` → điều kiện đúng → component **`OrderFormModal`** được tạo ra và hiện lên. Đóng hộp = đặt cờ về `false` → component bị gỡ khỏi trang.

**Bước 3 — Truyền tham số vào hộp:**

| Tham số | Giá trị | Ý nghĩa |
|---|---|---|
| `EditOrder` | `null` | Hộp hiểu là "Tạo đơn hàng tại quầy" (tiêu đề, chữ nút đổi theo) |
| `PageToken` | token của trang | Rời trang giữa chừng thì hủy các request đang chạy |
| `OnSaved` | `OnOrderSaved` | Hộp lưu xong gọi hàm này của trang |
| `OnClose` | `CloseOrderModal` | Bấm Đóng / × / Esc |
| `OnConflict` | `OnConflict` | Lỗi 409 (đơn bị đổi ở máy khác) |

### 4.5. Vì sao bấm vào lại hiện ra một hộp (form) có các ô nhập?

`OrderFormModal` ([`OrderFormModal.razor`](../../Pages/Orders/OrderFormModal.razor)) bọc toàn bộ nội dung trong component dùng chung **`<Modal>`** (dòng 8–13):

```razor
<Modal Title="@(EditOrder is { } editing ? $"Sửa đơn hàng #{editing.MaDonHang}" : "Tạo đơn hàng tại quầy")"
       StaticBackdrop="true"  OnClose="Close"  HasChanges="@FormChanged"  @ref="modal"  Busy="@saving">
    ...các ô nhập...
</Modal>
```

`Modal` ([`Components/Modal.razor`](../../Components/Modal.razor)) vẽ đúng cấu trúc hộp thoại của Bootstrap:

```html
<div class="modal-backdrop show"></div>          <!-- lớp nền tối phủ trang -->
<div class="modal d-block">                      <!-- d-block: hiện ra (Bootstrap mặc định ẩn) -->
  <div class="modal-dialog modal-dialog-centered modal-dialog-scrollable modal-lg">
    <section class="modal-content" role="dialog" aria-modal="true">
      <header class="modal-header"><h2 class="modal-title">Tiêu đề</h2><button class="btn-close">×</button></header>
      <div class="modal-body"> @ChildContent </div>   <!-- nội dung OrderFormModal đặt vào đây -->
```

- Không dùng `bootstrap.js`: **Blazor tự vẽ/gỡ** hộp bằng `@if`.
- `StaticBackdrop="true"`: bấm ra ngoài **không** đóng hộp (tránh lỡ tay mất đơn đang lên).
- `HasChanges`: đã thêm món mà bấm Đóng/×/Esc → hiện câu hỏi **"Bỏ dữ liệu đang nhập?"** với 2 nút **Tiếp tục nhập** / **Bỏ và đóng** (Modal.razor dòng 33–45, hàm `RequestCloseAsync` dòng 167).
- Giữ con trỏ trong hộp khi bấm Tab, Esc để đóng (Modal.razor dòng 9–22).
- Hai nút cuối hộp (`modal-footer`) dính đáy hộp, không bị cuộn khuất khi danh sách món dài hay khi hiện lỗi.

**Khi hộp vừa mở** — `OnInitializedAsync` ([`OrderFormModal.razor`](../../Pages/Orders/OrderFormModal.razor) dòng 321–333) chạy:
1. Nếu là sửa đơn: nạp các dòng món cũ vào `draftLines`.
2. `ResetBuilder()` đặt các ô về mặc định.
3. Chụp `snapshot` (để biết sau này form có thay đổi không).
4. **`LoadMenu()`** (dòng 350–381) tải thực đơn **song song** 2 request:
   - `ProductApi.GetSellableAsync` → `GET api/v1/mon?coTheBan=true` (chỉ món còn bán, đủ nguyên liệu — [`Services/ProductService.cs`](../../Services/ProductService.cs) dòng 23)
   - `ToppingApi.GetAllAsync` → `GET api/v1/topping`, rồi lọc topping `ConHang && !NgungBan && DuNguyenLieu`.
   - Món sắp xếp theo danh mục rồi theo tên. Không có món nào → báo "Hiện không có món nào bán được…".

### 4.6. Các ô nhập liệu — thiết kế từ đâu, như thế nào?

Tất cả là **ô HTML chuẩn + lớp Bootstrap** (`form-select`, `form-control`, `form-check`, `form-label`), xếp bằng lưới CSS **`.form-grid`** (2 cột, [`app.css`](../../wwwroot/css/app.css) dòng 542) và **`.field`** (nhãn trên, ô dưới — dòng 553).

**Form đổi theo kiểu món của danh mục** (chủ quán 03/12/2026, `Models/Menu.cs` → `KieuMons`): món **trà sữa** (`THEO_SIZE`) có ô **Kích cỡ** + **Topping**; món **cà phê, trà** (`CONG_THUC_CO_DINH`) và **bánh** (`BAN_SAN`) chỉ có một giá → thay ô Kích cỡ bằng ô **Giá** chỉ đọc và **ẩn** khung Topping (`BuilderOneSize` dòng 319, `KieuMons.ChoTopping`). Backend cũng chặn topping cho các món này (422 `TOPPING_KHONG_AP_DUNG`).

| Ô | Vị trí (OrderFormModal.razor) | Thiết kế | Gắn với biến | Dữ liệu lấy từ |
|---|---|---|---|---|
| **Hình thức thanh toán** | dòng 23–29 | `<select class="form-select">` 2 lựa chọn | `@bind="paymentMethod"` (mặc định `CASH`) | Hằng `PhuongThucThanhToans.Cash` / `QrTransfer` (Models/DonHang.cs dòng 165–175) |
| **Chọn món** | dòng 36–47 | `<select>` + `@foreach (var prod in menu)` sinh từng `<option>` | `@bind="builderProductId"` `@bind:after="OnBuilderProductChanged"` | Danh sách `menu` vừa tải từ API |
| **Giá** (món một giá) | dòng 50–58 | `<input class="form-control-plaintext" readonly>`: "29.000 đ (gốc …)" | — | Dòng giá duy nhất (size M) của món |
| **Kích cỡ** (trà sữa) | dòng 60–72 | `<select>`; mỗi option ghi "Size — giá (gốc …)" | `@bind="builderSizeId"` | `BuilderSizes` (dòng 313): các size của món đang chọn **đang áp dụng và đủ nguyên liệu** |
| **Số lượng** | dòng 75–86 | `<input type="number" min="1" max="50" inputmode="numeric">` + dòng báo lỗi `invalid-feedback` | `@bind="builderQuantity"` `@bind:event="oninput"` | Người dùng gõ (mặc định 1) |
| **Ghi chú món** | dòng 88–91 | `<input class="form-control" maxlength="255">`, gợi ý "70% đường, ít đá…" (bánh: "Mang về, cắt sẵn…") | `@bind="builderNote"` | Người dùng gõ |
| **Topping thêm** (chỉ trà sữa) | dòng 94–112 | `<fieldset>` + mỗi topping 1 `form-check` checkbox, nhãn "Tên (+giá)" | `selectedToppingIds` (HashSet) qua `ToggleTopping` (dòng 436) | `availableToppings` từ API |

**Giải thích `@bind` (ràng buộc 2 chiều):** giá trị trong ô và biến C# luôn bằng nhau. Người dùng chọn món khác → biến `builderProductId` đổi → `@bind:after` gọi `OnBuilderProductChanged()` (dòng 430) → chọn sẵn Size M của món mới → ô Kích cỡ tự đổi danh sách (hoặc đổi thành ô Giá nếu món mới là cà phê / trà / bánh). Đó là lý do **đổi món thì ô Kích cỡ tự thay** mà không cần viết JavaScript.

### 4.7. Vì sao ô số lượng tăng/giảm được, và vì sao giá thay đổi theo?

**a) Mũi tên tăng/giảm:** ô dùng `type="number"` → trình duyệt **tự vẽ nút ▲▼** (spinner). `min="1"` và `max="50"` (hằng `SoLuongToiDa = 50`, dòng 265 — khớp luật backend mỗi dòng 1–50 ly) giới hạn mũi tên trong khoảng 1–50.

**b) Giá thay đổi:** không có ô "giá" để gõ — **giá được TÍNH**. Mỗi dòng món là một `record DraftLine` (dòng 291–302):

```csharp
private sealed record DraftLine(int MaChiTietMon, string TenMon, string TenKichThuoc,
                                decimal GiaSize, int SoLuong, string? GhiChu, List<Topping> Toppings)
{
    public decimal DonGia   => GiaSize + Toppings.Sum(t => t.GiaThem);  // giá size + tiền topping
    public decimal ThanhTien => DonGia * SoLuong;                       // × số lượng
}
```

`DonGia`, `ThanhTien` là **thuộc tính tính toán** (`=>`): mỗi lần Blazor vẽ lại, giá trị được tính lại từ `SoLuong`. Vì vậy:
- Đổi số lượng **ngay tại dòng** trong bảng (ô SL `line-qty`, dòng 174–180) → `@onchange` gọi `ChangeLineQuantity` (dòng 384–403) → kiểm 1–50 → thay dòng bằng bản mới `line with { SoLuong = quantity }` → Blazor vẽ lại → **Thành tiền** và **Tạm tính** (`draftLines.Sum(l => l.ThanhTien)`, dòng 207) tự đổi.
- Nhập sai (0, 51, chữ) → giữ số cũ, hiện lỗi đỏ phía trên bảng (dòng 127–130), đưa con trỏ về lại ô (dòng 399–402 và `OnAfterRenderAsync` dòng 405–412).

**c) Giá size lấy ở đâu?** `GiaSize = size.GiaSauGiam` — giá **đã trừ khuyến mãi** do API trả về; nếu đang khuyến mãi, ô Kích cỡ / ô Giá hiện thêm "(gốc …)" (dòng 68 / 57).

> Lưu ý khi báo cáo: giá trên form là **tạm tính để nhân viên đọc cho khách**. **Tổng tiền chính thức do backend tính lại** khi lưu (`TinhTongTien`, DonHangService dòng 51) — web không gửi giá lên, nên không ai sửa được giá từ trình duyệt.

### 4.8. Vì sao bấm "Thêm món này vào đơn" thì món xuống danh sách bên dưới?

**Nút:** dòng 114–119

```razor
<button type="button" class="btn btn-outline-secondary" disabled="@(BuilderSize is null)" @onclick="AddItemToDraft">
    <i class="bi bi-plus-lg" aria-hidden="true"></i> Thêm món này vào đơn
</button>
```
(`btn-outline-secondary` = nút viền xám, màu chữ tô lại ở app.css dòng 245–260; khóa khi chưa có size hợp lệ.)

**Hàm `AddItemToDraft`** (dòng 446–492) làm:
1. Kiểm tra số lượng 1–50; sai → `quantityError` hiện dưới ô Số lượng, dừng.
2. Chuẩn hóa ghi chú (bỏ khoảng trắng, rỗng → `null`), lấy danh sách topping đã tick (món không theo size thì không lấy topping).
3. **Tìm dòng trùng** (cùng size, cùng ghi chú không phân biệt hoa thường, cùng bộ topping) → nếu có thì **cộng dồn số lượng** vào dòng đó (không tạo dòng trùng; tổng > 50 thì báo lỗi).
4. Không trùng → `draftLines.Add(new DraftLine(...))` (món một giá không ghi tên size) — **thêm một phần tử vào danh sách trong bộ nhớ**.
5. Đặt lại số lượng = 1, xóa ghi chú, bỏ tick topping (giữ nguyên món đang chọn để gọi tiếp nhiều ly).

**Bảng bên dưới** (dòng 132–212) là `<table class="table table-sm">` của Bootstrap trong `table-responsive` (cột căn đều, không tràn ngang trên máy tính bảng), phần thân sinh bằng vòng lặp:

```razor
@for (int i = 0; i < draftLines.Count; i++)
{
    int index = i;           // biến riêng cho lambda
    var line = draftLines[index];
    <tr> ...tên món, size, topping, đơn giá, ô SL, thành tiền, nút × ... </tr>
}
```

**Cơ chế:** danh sách `draftLines` thay đổi → Blazor vẽ lại → vòng `@for` sinh thêm 1 thẻ `<tr>`. Đó là toàn bộ "bí mật": **giao diện là hình chiếu của dữ liệu**; thêm dữ liệu thì có thêm dòng.

- Tiêu đề "Các món trong đơn (n)" đếm `draftLines.Count` (dòng 124).
- Chưa có món → dòng "Chưa có món nào." (dòng 191–198).
- Nút **×** cuối dòng (`btn btn-sm btn-outline-secondary` + `bi-x-lg`, dòng 184–186) → `RemoveLine(index)` (dòng 414) → `draftLines.RemoveAt(index)` → dòng biến mất.
- Màn hẹp: ẩn cột Topping/Đơn giá, topping hiện dưới tên món (`draft-topping-inline`). Món không có topping ghi "—".
- **Lưu ý:** tới đây **chưa có gì gửi lên máy chủ** — `draftLines` chỉ nằm trong bộ nhớ trình duyệt. Đóng hộp là mất.

### 4.9. Bấm "Tạo đơn hàng" — dữ liệu gửi đi đâu, lưu vào đâu?

**Nút** (dòng 242–246): `btn btn-primary` (màu nâu như 4.3), khóa khi đang lưu hoặc chưa có món, chữ đổi thành "Đang tạo đơn…" trong lúc chờ.

**(1) Web dựng request** — hàm `Save()` dòng 494–544:

```csharp
var request = new DatMonRequest
{
    PhuongThucThanhToan = HinhThucGuiDi,
    ChiTiet = draftLines.Select(l => new DongDatMonRequest
    {
        MaChiTietMon = l.MaChiTietMon,   // mã món-size
        SoLuong = l.SoLuong,
        GhiChu = l.GhiChu,
        Toppings = l.Toppings.Count == 0 ? null : l.Toppings.Select(t => t.MaTopping).ToList()
    }).ToList()
};
var saved = await OrderApi.CreateAsync(request, PageToken);   // tạo mới
```

Lớp `DatMonRequest`, `DongDatMonRequest` khai báo ở [`Models/DonHang.cs`](../../Models/DonHang.cs) dòng 88–102 — **khớp 1-1 với DTO backend** (backend từ chối trường lạ bằng lỗi 400).

**(2) Gửi HTTP** — `OrderService.CreateAsync` ([`Services/OrderService.cs`](../../Services/OrderService.cs) dòng 56–57) → `ApiClient.PostAsync` → `AuthHeaderHandler` gắn token. Request thực tế:

```http
POST http://localhost:3000/api/v1/don-hang
Authorization: Bearer eyJhbGciOi...
Content-Type: application/json

{
  "phuongThucThanhToan": "CASH",
  "chiTiet": [
    { "maChiTietMon": 12, "soLuong": 2, "ghiChu": "ít đá", "toppings": [3] },
    { "maChiTietMon": 7,  "soLuong": 1, "ghiChu": null,    "toppings": null }
  ]
}
```

**(3) Backend nhận** — [`01-Backend-api/Controllers/DonHangController.cs`](../../../01-Backend-api/Controllers/DonHangController.cs) dòng 26–32:

```csharp
[HttpPost, AllowAnonymous]
public async Task<IActionResult> DatMon(DatMonRequest req)
{
    var don = await service.DatMon(req, User.MaNguoiDung()); // lấy mã nhân viên từ token (tablet: null)
    await notifier.DonMoi(don);                               // rung chuông SignalR
    return StatusCode(201, don.ToDto());                      // trả về đơn vừa tạo
}
```

**(4) Backend kiểm tra và tính tiền** — [`DonHangService.DatMon`](../../../01-Backend-api/Services/DonHangService.cs) (dòng 33) và `DungChiTiet`:
- Món/size/topping còn bán? Sai → **422** (`MON_NGUNG_BAN`, `MON_HET_HANG`, `SIZE_KHONG_AP_DUNG`, `TOPPING_HET_HANG`).
- Áp **khuyến mãi** của món tại thời điểm đặt → lưu vào `DonGiaBan`.
- Cộng nguyên liệu cần theo bảng **`CongThucMon`** × số lượng, so với tồn `NguyenLieu.SoLuongTon` → thiếu → **422 `HET_NGUYEN_LIEU`** kèm danh sách thiếu (web hiện danh sách trong hộp, dòng 223–237). *Chưa trừ kho* — kho trừ lúc bắt đầu chuẩn bị.
- **Chụp lại (snapshot)** tên món + size (`TenMonLuu = "Cà phê sữa - M"`), tên & giá topping — sau này món đổi tên/giá thì đơn cũ vẫn đúng.
- `TongTien = Σ (DonGiaBan + Σ giá topping) × SoLuong`.

**(5) Lưu vào CSDL** — EF Core: `db.DonHangs.Add(donHang); await db.SaveChangesAsync();` → sinh câu SQL tương đương:

```sql
INSERT INTO DonHang (MaNguoiDung, TongTien, PhuongThucThanhToan, TrangThaiThanhToan, ThoiGianTao)
VALUES (1, 69000, 'CASH', 'PENDING', '2026-12-02 09:15:00');      -- MaDonHang tự tăng (IDENTITY)
-- TrangThaiPhucVu lấy mặc định 'WAITING', SoNhanMon = NULL

INSERT INTO ChiTietDonHang (MaDonHang, MaChiTietMon, TenMonLuu, DonGiaBan, SoLuong, GhiChu)
VALUES (@MaDonHangMoi, 12, N'Cà phê sữa - M', 29000, 2, N'ít đá');

INSERT INTO ChiTietDonHang_Topping (MaChiTietDon, MaTopping, TenToppingLuu, DonGiaTopping)
VALUES (@MaChiTietDonMoi, 3, N'Trân châu', 5000);
```

Ba bảng được ghi **trong cùng một lần `SaveChanges`** (một transaction) → hoặc lưu đủ cả 3, hoặc không lưu gì.

**(6) Trả về web** — JSON đơn đầy đủ (mã đơn mới, tổng tiền chính thức, chi tiết). Web nhận ở `OnSaved` → trang chạy `OnOrderSaved` ([`Orders.razor.cs`](../../Pages/Orders/Orders.razor.cs) dòng 887–908):
1. `CloseOrderModal()` → đóng hộp.
2. Hiện dòng **"Đã tạo đơn #123 — tổng 69.000 đ."**
3. Về trang 1, `LoadOrders()` tải lại danh sách → đơn mới nằm đầu bảng.
4. `SelectOrder(saved.MaDonHang)` → **mở luôn khung chi tiết** để gán số nhận món / thu tiền.

Các máy khác đang mở trang nhận chuông SignalR → tự tải lại → cũng thấy đơn mới (đơn tại quầy có `MaNguoiDung` nên **không** bật âm báo "đơn mới từ Tablet").

### 4.10. Lỗi có thể xảy ra khi tạo đơn và cách web xử lý

| Tình huống | Ai chặn | Hiển thị |
|---|---|---|
| Chưa thêm món nào | Web: nút "Tạo đơn hàng" bị khóa; `Save` kiểm lại (dòng 498) | "Vui lòng thêm ít nhất một món…" |
| Số lượng ngoài 1–50 | Web (`AddItemToDraft`, `ChangeLineQuantity`) + backend | Chữ đỏ dưới ô |
| Món vừa hết / ngừng bán | Backend 422 | Ô đỏ `alert alert-danger` cuối hộp với câu tiếng Việt của backend |
| Thêm topping cho cà phê / bánh (gọi thẳng API) | Web ẩn ô topping; backend 422 `TOPPING_KHONG_AP_DUNG` | Ô đỏ cuối hộp |
| Thiếu nguyên liệu | Backend 422 `HET_NGUYEN_LIEU` | Ô đỏ + danh sách "Sữa đặc: cần 60 ml, còn 20 ml" (`ShortageReader`) |
| Mất mạng / API tắt | `ApiClient` (dòng 126–130) | "Không thể kết nối máy chủ…" |
| Hết phiên đăng nhập | `AuthHeaderHandler` (401) | Tự đăng xuất về trang đăng nhập |

---

## 5. Giải thích chi tiết các nút còn lại

Mỗi nút trình bày theo cùng khuôn: **Vị trí · Thiết kế/màu · Khi nào khóa · Bấm → hàm · API → Backend → CSDL · Kết quả**.

### 5.1. Nút "Sửa đơn"

- **Vị trí:** [`Orders.razor`](../../Pages/Orders/Orders.razor) dòng 43–57.
- **Thiết kế:** `btn btn-outline-secondary` (viền xám, chữ `--ink-soft`, app.css dòng 245) + icon `bi-pencil-square`.
- **Khóa khi:** chưa chọn đơn, hoặc đơn không `CoTheSua` (đã thu tiền hoặc đã bắt đầu chuẩn bị/đã phục vụ/đã hủy). `title` giải thích khi rê chuột; dòng chữ lý do hiện dưới nhóm nút (`ActionBlockedReason`, Orders.razor.cs dòng 917–929; hiển thị ở Orders.razor dòng 99–102).
- **Bấm →** `OpenEditOrder` (Orders.razor.cs dòng 872–879): `editingOrder = order; isOrderModalOpen = true;` → **mở lại đúng hộp `OrderFormModal`** của mục 4 nhưng có `EditOrder` ≠ null → tiêu đề "Sửa đơn hàng #…", các món cũ được nạp sẵn (`ToDraftLine`, OrderFormModal dòng 336–347 — tách "Tên món - Size"), nút cuối đổi thành **"Lưu thay đổi"**.
- **API:** `PUT api/v1/don-hang/{id}` (`OrderService.UpdateAsync` dòng 68) với cùng dạng JSON như tạo đơn.
- **Backend:** `DonHangService.SuaMon` — chỉ đơn `PENDING` + `WAITING` (sai → 409); giá khuyến mãi tính theo **giờ tạo đơn**; phần món đã có sẵn không kiểm lại tồn kho (luật D4). Trong **một transaction**: cập nhật có điều kiện `DonHang.TongTien`, xóa `ChiTietDonHang_Topping` + `ChiTietDonHang` cũ, thêm dòng mới.
- **Kết quả:** `OnOrderSaved` (nhánh `edited`) thay bản đơn trong bảng + khung chi tiết, báo "Đã cập nhật đơn #… — tổng mới …". Nếu máy khác vừa thu tiền/bắt đầu pha → 409 → `OnConflict`.

### 5.2. Nút "Hủy đơn" (chỉ Quản lý)

- **Vị trí:** Orders.razor dòng 59–72, bọc trong `@if (isAdmin)` → **nhân viên không thấy nút**. `isAdmin` đọc từ token khi mở trang (Orders.razor.cs dòng 118, vai trò `QuanLy`).
- **Thiết kế:** `btn btn-outline-danger` (viền đỏ Bootstrap `#dc3545`) + icon `bi-trash`.
- **Khóa khi:** không có đơn, đơn đã hủy, hoặc đơn **đã phục vụ** (`CoTheHuy`, dòng 911).
- **Bấm →** `OpenCancelOrder` (dòng 931) → `isCancelModalOpen = true` → Orders.razor dòng 200–203 vẽ `CancelOrderModal` → xem **5.20**.
- **Bảo mật 2 lớp:** web ẩn nút + backend `[Authorize(Roles = VaiTros.QuanLy)]` (DonHangController dòng 106) → nhân viên gọi thẳng API vẫn nhận 403.

### 5.3. Dòng "Nhận đơn trực tiếp" và nút loa 🔊

- **Vị trí:** Orders.razor dòng 77–94.
- **Dòng chữ trạng thái:** "Nhận đơn trực tiếp" (đã nối SignalR) / "Đang kết nối…" / "Đang nối lại…" — đọc từ `liveConnected`, `liveEverConnected` (cập nhật trong `OnLiveStateChanged`, dòng 179).
- **Nút loa:** `btn btn-outline-secondary`, icon `bi-volume-up` / `bi-volume-mute`, thêm lớp `active` khi tắt tiếng; `aria-pressed` cho trình đọc màn hình.
- **Bấm →** `ToggleSound` (dòng 735–747): đảo `soundMuted`, gọi JavaScript `appHelpers.setNewOrderSoundMuted` lưu vào **`localStorage`** (khóa `coffeeshop.newOrderSoundMuted` — [`wwwroot/js/app.js`](../../wwwroot/js/app.js) dòng 228–232). Bật lại thì kêu thử một lần.
- **Không gọi API, không vào CSDL** — chỉ là tùy chọn của trình duyệt. Tắt tiếng **không** tắt việc nhận đơn. Thông báo đơn mới ở trang khác (`NewOrderNotice`) cũng đọc cùng khóa này nên tắt ở đây là tắt ở mọi trang.
- **Âm thanh tạo ra thế nào:** `playNewOrderSound` (app.js dòng 239) dùng **Web Audio API** phát 2 nốt sóng sin 1318 Hz và 1760 Hz — không cần file âm thanh.

### 5.4. Ô tìm kiếm

- **Vị trí:** [`OrderFilterBar.razor`](../../Pages/Orders/OrderFilterBar.razor) dòng 5–29; `input-group` Bootstrap + icon `bi-search`.
- **Chỉ nhận chữ số:** `@oninput="OnSearchInput"` → trang `OnSearchInput` (Orders.razor.cs dòng 201–227) lọc chỉ giữ số, tối đa 10 ký tự; gõ chữ cái → hiện gợi ý "Chỉ nhập số: mã đơn hoặc số nhận món".
- **Lọc ngay tại chỗ** trên trang đang xem (`VisibleOrders`, dòng 95–101): mã đơn **bắt đầu bằng** số đã gõ, hoặc số nhận món **bằng đúng**.
- **Rồi hỏi máy chủ:** sau khi ngừng gõ **350 ms** (debounce, `ReloadForSearch` dòng 236–255) → `LoadOrders()` gửi `timKiem=…` → backend lọc toàn bộ CSDL (`TimKiemDonHang.DieuKien`, DonHangController dòng 45).

### 5.5. Nút "Bộ lọc (n)" (màn hình hẹp)

- OrderFilterBar.razor dòng 31–38. Chỉ hiện khi màn ≤ 1000px (CSS). Bấm → đảo `filtersOpen` → thêm lớp `open` cho khung `#order-filters` để hiện/ẩn các ô lọc. `(n)` = số bộ lọc khác mặc định (`ActiveFilterCount`, OrderFilters.cs dòng 53). Không gọi API.

### 5.6. Ô lọc thời gian + "Chọn khoảng ngày…" + nút "Áp dụng"

- **Ô chọn:** OrderFilterBar.razor dòng 50–58, các lựa chọn từ `DatePresets.Options`: **Hôm nay (mặc định)** · 24 giờ qua · 7 ngày qua · 30 ngày qua · Chọn khoảng ngày…
- **Chọn mốc nhanh** → `@bind:after` → trang `OnDatePresetChanged` (Orders.razor.cs dòng 478–492) → `ApplyFilter` → tải lại ngay, gửi `tuNgay=…`.
- **Chọn "Chọn khoảng ngày…"** → hiện 2 ô `type="date"` (Từ ngày / Đến ngày, dòng 60–94); `max`/`min` không cho chọn ngày tương lai hay đến < từ.
- **Nút "Áp dụng"** (`type="submit"` trong `<form>`) → `ApplyCustomRange` (dòng 507–524): kiểm tra hợp lệ (`DatePresets.ValidateCustom`) → sai thì báo đỏ; đúng thì gửi `tuNgay` = 00:00 ngày đầu, `denNgay` = 23:59:59.997 ngày cuối (`Query.EndOfDay`).
- **Backend:** `WHERE ThoiGianTao >= @tuNgay AND ThoiGianTao <= @denNgay` (DonHangController dòng 43–44), dùng index `IX_DonHang_ThoiGianTao`.
- Dòng chữ "Đang xem đơn tạo …" dưới thanh lọc (dòng 118–141) nói rõ khoảng đang xem.

### 5.7. Lọc trạng thái phục vụ

- OrderFilterBar.razor dòng 96–102: Tất cả · Chờ phục vụ · Đang chuẩn bị · Đã phục vụ · Đã hủy.
- Đổi → `ApplyFilter` (dòng 543–550) → về trang 1, tải lại.
- **Cách gửi:** "Đã hủy" thật ra là trạng thái **thanh toán** `CANCELLED` → gửi `trangThai=CANCELLED`; còn lại gửi `trangThaiPhucVu=WAITING|PREPARING|SERVED` (Orders.razor.cs dòng 337–338). Backend lọc phục vụ luôn loại đơn đã hủy (DonHangController dòng 41–42).

### 5.8. Lọc thanh toán

- OrderFilterBar.razor dòng 104–112: Tất cả · Chưa thu (`PENDING`) · Đã thu (`PAID`). Gửi `trangThai=…`.
- Bị **khóa** khi đang lọc "Đã hủy" (đơn hủy không còn chưa/đã thu).

### 5.9. Nút "Làm mới" ⟳

- Component dùng chung [`Components/RefreshButton.razor`](../../Components/RefreshButton.razor): `btn btn-outline-secondary`, icon `bi-arrow-clockwise`; đang tải thì thay bằng vòng xoay `spinner-border` của Bootstrap.
- **Bấm →** `RefreshAll` (Orders.razor.cs dòng 553–565): bỏ ô tìm, `filters.Reset()` (về Hôm nay, bỏ sắp xếp, bỏ lọc), về trang 1, đếm lại đơn treo, tải lại. Không hiện thông báo "đã tải lại" (yêu cầu chủ quán).

### 5.10. Bảng đơn: chọn dòng, sắp xếp cột, phân trang

- **Vị trí:** [`OrderTable.razor`](../../Pages/Orders/OrderTable.razor), dùng `DataTable` → **RadzenDataGrid** (thư viện Radzen.Blazor).
- **Cột:** Mã đơn (kèm nhãn vàng "Mới") · Số nhận món · Trạng thái (nhãn màu) · Tổng tiền · Thanh toán (nhãn + hình thức) · Thời gian tạo. Điện thoại ẩn cột phụ (`Visible="@(!Narrow)"`).
- **Dòng đang chọn** chỉ có nền xám nhạt (biến Radzen `--rz-grid-selected-background-color`), không tô màu, không viền focus.
- **Chọn dòng** (click / Enter) → `SelectedChanged="Select"` → `OnSelect` → trang `SelectOrder(id)` (Orders.razor.cs dòng 574–588): lưu `selectedId`, `selectedOrder`, xóa nhãn "Mới" → khung chi tiết hiện (Orders.razor dòng 136). Không gọi API — dùng dữ liệu đã có.
- **Sắp xếp:** bấm tiêu đề **Mã đơn** hoặc **Tổng tiền** (lần 1 tăng, lần 2 giảm, lần 3 bỏ) → `OnLoadData` (OrderTable dòng 133–147) → `OnTableRequest` (Orders.razor.cs dòng 530–541) → gửi `sapXep=maDonHang | -maDonHang | tongTien | -tongTien`. Backend `ORDER BY` trên **toàn bộ** dữ liệu rồi mới cắt trang (DonHangController dòng 49–56).
- **Phân trang:** 20 đơn/trang (`PageSize = 20`, Orders.razor.cs dòng 29). Bấm số trang → `page=n` → backend `Skip/Take` (`OFFSET … FETCH`).

### 5.11. Thông báo đơn mới: nút "Xem", nút ×, thông báo nổi

- **Thanh vàng** [`NewOrderBanner.razor`](../../Pages/Orders/NewOrderBanner.razor): `alert alert-warning` Bootstrap, nằm trên cùng (Orders.razor dòng 11). 1 đơn: "Đơn mới #… từ Tablet, n phần, tiền"; nhiều đơn: "Có n đơn mới".
- **Nút "Xem"** (`btn-outline-secondary btn-sm`) → `OpenFromBanner(id)` (Orders.razor.cs dòng 760) → `SelectOrder` + đưa con trỏ vào tiêu đề khung chi tiết. Mở được cả khi đơn không nằm ở trang đang xem (lấy từ `newOrderCache`).
- **Nút ×** (`btn-close`) → `HideNewBanner` (dòng 767): ẩn tới khi có đơn mới nữa.
- **Phát hiện đơn mới thế nào:** `CheckNewOrders` (dòng 639–689) lấy 30 đơn mới nhất từ 00:00 hôm qua; đơn có `MaDonHang > lastSeenOrderId` **và** `MaNguoiDung == null` (đơn tablet) là "mới". Lần mở trang đầu tiên chỉ ghi nhận mốc, không báo — trừ các đơn đã được báo ở trang khác (xem dưới): `OnInitializedAsync` lấy chúng từ `UnseenTabletOrders.TakeAll()` (dòng 123) nên vẫn hiện thanh vàng + nhãn "Mới".
- **Thông báo nổi** (toast, Orders.razor dòng 212–219, CSS `.order-toast` app.css dòng 1644): tự ẩn sau **5 giây** (`HideToastLater`, dòng 718), kèm âm báo nếu không tắt tiếng.
- **Đang ở trang khác** (04/12/2026): [`Components/NewOrderNotice.razor`](../../Components/NewOrderNotice.razor) nằm trong `MainLayout`, chỉ tự nối SignalR khi **không** ở `/orders` (ở `/orders` trang tự nối — mỗi tab một kết nối). Có đơn Tablet → thông báo nổi `toast` (`.order-toast-action`, app.css dòng 1668) "Đơn mới #… từ Tablet" với nút **Xem** (`btn btn-outline-secondary btn-sm`) và **×** (`btn-close`), kèm âm báo (nếu không tắt tiếng). Thông báo **không tự ẩn**. Xem → `NavigateTo("orders?don=N")` → trang Đơn hàng đọc tham số `don` (`[SupplyParameterFromQuery]`, Orders.razor.cs dòng 64) và mở đúng đơn. Mã đơn chờ xem giữ trong [`Services/UnseenTabletOrders.cs`](../../Services/UnseenTabletOrders.cs) (đăng ký `Scoped` ở `Program.cs`).

### 5.12. Thông báo đơn treo: nút "Xem các đơn này"

- [`StaleOrdersBanner.razor`](../../Pages/Orders/StaleOrdersBanner.razor): "Còn n đơn chưa thu từ trước hôm nay (cũ nhất ngày …)".
- **Đếm:** `CheckStalePending` (Orders.razor.cs dòng 786–806) gọi `GET don-hang?page=1&limit=1&trangThai=PENDING&denNgay=<hôm qua>&sapXep=maDonHang` — chỉ cần `meta.total` và đơn cũ nhất; tối đa mỗi 60 giây.
- **Bấm "Xem các đơn này"** → `ShowStalePending` (dòng 809–821) → đặt bộ lọc "Chưa thu" + khoảng ngày từ đơn cũ nhất đến hết hôm qua → tải lại.

### 5.13. Nút × đóng khung chi tiết

- Orders.razor dòng 149–153 (`btn-close`). Bấm → `CloseDetail` (dòng 599–605): `selectedId = null` → khung biến mất, lớp `has-detail` bỏ → bảng giãn hết bề ngang (CSS `.master-detail-layout.has-detail` 2 cột, app.css dòng 898–914). Con trỏ quay về bảng.

### 5.14. Ô "Số nhận món" + nút "Lưu số" / "Đổi số" (nhập số chọn món)

- **Vị trí:** [`ServingPanel.razor`](../../Pages/Orders/ServingPanel.razor) dòng 5–54. Chỉ hiện ô khi đơn còn đang phục vụ; đơn xong/hủy chỉ hiện số.
- **Thiết kế:** `input-group` Bootstrap = `<input type="number" min="1" max="50">` dính liền nút `btn-outline-secondary`. Chữ nút: "Lưu số" (chưa có số) / "Đổi số". Khóa khi số trong ô = số đang lưu.
- **Gõ** → `OnPickupInput` (dòng 252) đọc số; **Enter** (`PickupKeyDown` dòng 261) hoặc bấm nút → `SavePickupNumber` (dòng 267–306):
  1. Kiểm 1–50 (`SoNhanMons.KiemTra`, Models/DonHang.cs dòng 256).
  2. `PUT api/v1/don-hang/{id}/so-nhan-mon` body `{ "soNhanMon": 7 }` (để trống = bỏ số → `null`).
- **Backend** `GanSoNhanMon`: đơn đã phục vụ/hủy → 409; số đang được **đơn khác chưa phục vụ** giữ → **409 `SO_NHAN_MON_DANG_DUNG`** "Số 7 đang được dùng cho đơn #…". Ghi `UPDATE DonHang SET SoNhanMon = 7 WHERE …` có điều kiện.
- **CSDL bảo vệ thêm:** chỉ mục duy nhất có lọc `UX_DonHang_SoNhanMon_DangGiu` (QuanCaPheDB.sql, ngay dưới bảng `DonHang`): mỗi số chỉ thuộc **một** đơn đang chờ/đang pha → hai máy gán cùng số cùng lúc thì máy sau bị chặn. Đơn `SERVED`/`CANCELLED` ra khỏi điều kiện lọc → số **tự giải phóng**.
- **Kết quả:** `OnChanged` → trang `OnServingChanged` (Orders.razor.cs dòng 827) thay đơn + báo "Đã gán số nhận món 7 cho đơn #…". Lỗi số trùng hiện đỏ ngay dưới ô.

### 5.15. Nút "Bắt đầu chuẩn bị" (và hộp hỏi lại khi chưa có số)

- **Vị trí:** ServingPanel.razor dòng 79–88; `btn btn-outline-secondary` + icon `bi-cup-hot`. Chỉ hiện khi đơn đang **Chờ phục vụ**.
- **Bấm →** `SetServing(Order, PREPARING)` (dòng 308–375):
  1. Ô số đã gõ mà chưa lưu → **tự lưu số trước** (đỡ một lần bấm).
  2. Đơn chưa có số → hiện **hộp hỏi lại** (dòng 56–73) "Đơn #… chưa có số nhận món" với 2 nút: **"Nhập số nhận món"** (đưa con trỏ vào ô số) / **"Vẫn bắt đầu (khách mang đi)"** (gọi lại `SetServing` với `confirmed: true`). Esc = quay lại.
  3. Gọi `PUT api/v1/don-hang/{id}/trang-thai-phuc-vu` body `{ "trangThaiPhucVu": "PREPARING" }`.
- **Backend** `DoiTrangThaiPhucVu` → `BatDauPha` → **stored procedure `sp_BatDauPhaVaTruKho`** (QuanCaPheDB.sql dòng 347), trong **một transaction**:
  1. `UPDATE DonHang SET TrangThaiPhucVu='PREPARING' WHERE MaDonHang=@id AND TrangThaiPhucVu='WAITING' AND TrangThaiThanhToan<>'CANCELLED'` — 0 dòng → lỗi "đơn vừa đổi ở máy khác" (409).
  2. Tính nguyên liệu cần = `CongThucMon` của món-size × số lượng + `CongThucMon` của topping × số lượng.
  3. `UPDATE NguyenLieu SET SoLuongTon = SoLuongTon - cần WHERE SoLuongTon >= cần` — thiếu dù một loại → **hủy cả lần pha** (lỗi 50001 → API **422 `HET_NGUYEN_LIEU`**). Tồn kho **không bao giờ âm**.
  4. Ghi lịch sử kho: `INSERT LichSuKho (…, LoaiGiaoDich='TieuHaoTheoDon', SoLuongThayDoi = -cần)`.
- **Kết quả:** nhãn chuyển "Đang chuẩn bị" (xanh dương), nút đổi thành "Xác nhận đã phục vụ"; thiếu nguyên liệu → khung đỏ liệt kê từng nguyên liệu (dòng 103–119).

### 5.16. Nút "Xác nhận đã phục vụ"

- **Vị trí:** ServingPanel.razor dòng 89–100; icon `bi-check-lg`.
- **Khóa khi đơn chưa thu tiền** (`ChuaThu`, dòng 170) + dòng hướng dẫn "Thu tiền trước khi xác nhận đã phục vụ" (dòng 123–130).
- **Bấm →** `SetServing(Order, SERVED)` → `PUT …/trang-thai-phuc-vu` `{ "trangThaiPhucVu": "SERVED" }`.
- **Backend** `XacNhanDaPhucVu`: chưa `PAID` → 409; cập nhật có điều kiện `PREPARING && PAID` → `SERVED`.
- **Kết quả:** "Đơn #… đã phục vụ. Số 7 đã được giải phóng." Đơn khóa mọi thao tác trừ In hóa đơn.

### 5.17. Chọn hình thức + nút "Xác nhận đã thu tiền"

- **Vị trí:** [`PaymentBox.razor`](../../Pages/Orders/PaymentBox.razor); chỉ hiện khi đơn **Chưa thu** (Orders.razor dòng 168–171).
- **"Cần thu 59.000 đ"** = `Order.TongTien` do backend tính.
- **Nhóm nút Tiền mặt | Chuyển khoản** (dòng 11–24, nhãn đang chọn không có viền / quầng focus): kỹ thuật **radio Bootstrap** `btn-group` + `<input type="radio" class="btn-check">` + `<label class="btn btn-outline-secondary">` — trông như nút bấm nhưng thực chất là radio (chọn 1 trong 2). Mặc định = hình thức khách chọn lúc đặt (`OnParametersSet` dòng 47–54).
- **Nút xác nhận** (dòng 26–31): **`btn btn-success`** — màu **xanh lá mặc định của Bootstrap** (`#198754`, app.css không tô lại). Chủ quán chọn xanh lá vì cam trùng màu "đơn mới". Chữ đổi theo hình thức: "Xác nhận đã thu tiền mặt" / "Xác nhận đã nhận chuyển khoản".
- **Bấm →** `OnPayRequested` → trang `OpenPayConfirm(method)` (Orders.razor.cs dòng 835) → **chưa ghi gì**, chỉ mở hộp hỏi lại (5.18). Đây là quyết định của chủ quán: tránh bấm nhầm ghi thu tiền.

### 5.18. Hộp "Xác nhận thu tiền"

- **Vị trí:** [`PayConfirmModal.razor`](../../Pages/Orders/PayConfirmModal.razor), vẽ ở cấp trang (Orders.razor dòng 195–198) để lớp nền tối phủ cả trang.
- Câu hỏi: "Xác nhận đã thu **59.000 đ** tiền mặt cho đơn **#123**?" (chuyển khoản: "Đã kiểm tra tài khoản nhận được…").
- **Nút "Đóng"** → không ghi gì, con trỏ về nút thu tiền. **Nút "Đã thu tiền mặt" / "Đã nhận chuyển khoản"** (`btn-success`) → `Pay()` (dòng 60–88):
  - `POST api/v1/don-hang/{id}/thanh-toan` body `{ "phuongThucThanhToan": "CASH", "tienKhachDua": null }`.
- **Backend** `ThanhToan` → **stored procedure `sp_ThanhToan`** (QuanCaPheDB.sql dòng 278), trong một transaction:
  1. `UPDATE DonHang SET TrangThaiThanhToan='PAID', PhuongThucThanhToan=@pt, ThoiGianThanhToan=@Now, MaNguoiThu=@nv WHERE MaDonHang=@id AND TrangThaiThanhToan='PENDING'` — 0 dòng (đã thu/đã hủy) → lỗi → **409**. Hai máy bấm cùng lúc chỉ một máy thành công.
  2. Cộng dồn số liệu bán hàng trong ngày vào bảng tổng hợp **`BC_MonNgay`**, **`BC_ToppingNgay`** (để báo cáo nhanh).
  3. **Không trừ kho** (kho đã trừ lúc bắt đầu chuẩn bị).
- **Kết quả:** `OnPaid` (Orders.razor.cs dòng 847–862): khối thu tiền biến mất, nhãn "Đã thu" (xanh lá), báo "Đơn #… đã thanh toán 59.000 đ (Tiền mặt)."; chi tiết hiện thêm "Thu tiền lúc …". SignalR gửi `OrderPaymentConfirmed` tới các máy khác và **tablet** đang chờ đơn đó.

### 5.19. Nút "In hóa đơn"

- **Vị trí:** Orders.razor dòng 173–182; `btn btn-outline-secondary w-100` + icon `bi-printer`. Khóa khi đơn đã hủy.
- **Bấm →** đặt `receiptOrderId` → [`OrderReceipt.razor`](../../Pages/Orders/OrderReceipt.razor) mở hộp "Hóa đơn đơn #N" → JavaScript `appHelpers.buildReceiptFrame("#receipt-source", 80, khung)` chép mẫu hóa đơn **ẩn** trên trang vào một `iframe` khổ giấy nhiệt **K80** (hoặc K58) nằm trong hộp. Chủ quán 04/12/2026: **không in ra máy in** — chỉ hiện thiết kế + nội dung hóa đơn, không mở hộp thoại in.
- Hàm JS ở [`wwwroot/js/app.js`](../../wwwroot/js/app.js) dòng 44; khổ giấy đọc từ `Receipt:PaperWidthMm` trong `wwwroot/appsettings.json`. Đơn tự làm mới trong lúc hộp mở thì hóa đơn dựng lại.
- **Không gọi API** — hóa đơn dựng từ dữ liệu đơn đang xem. Tiêu đề luôn "HÓA ĐƠN THANH TOÁN" (quyết định của chủ quán).

### 5.20. Hộp "Hủy đơn hàng"

- **Vị trí:** [`CancelOrderModal.razor`](../../Pages/Orders/CancelOrderModal.razor).
- **Nội dung tự đổi theo tình huống** (dòng 13–24): đơn đã thu → "hệ thống sẽ đánh dấu **hoàn tiền**"; đơn chờ phục vụ → "kho không bị trừ"; đơn đang chuẩn bị → "nguyên liệu đã trừ **không được cộng lại kho**".
- **Ô "Lý do hủy *"**: `<textarea class="form-control" maxlength="255">`, `@bind:event="oninput"` (cập nhật từng phím) → nút xác nhận chỉ bật khi đã gõ lý do.
- **Nút "Xác nhận hủy đơn"**: `btn btn-danger` (đỏ đặc Bootstrap `#dc3545`). Bấm → `Confirm` (dòng 77–113):
  1. **Hỏi lại máy chủ** `GET don-hang/{id}`: nếu trạng thái khác lúc mở hộp (máy khác vừa thu tiền / bắt đầu pha) → coi là xung đột, không hủy.
  2. `POST api/v1/don-hang/{id}/huy` body `{ "lyDoHuy": "Khách đổi ý" }`.
- **Backend** `Huy` (transaction): `UPDATE DonHang SET TrangThaiThanhToan='CANCELLED', LyDoHuy=…, DaHoanTien=(đã thu?), GioHoanTien=(đã thu? giờ hiện tại : NULL)` có điều kiện; đơn chờ phục vụ mà đã bị trừ kho theo luật cũ → **trả lại kho** + ghi `LichSuKho` loại `HoanKhoHuyDon`.
- **Kết quả:** `OnOrderCancelled` (Orders.razor.cs dòng 945–954): nhãn "Đã hủy" (đỏ), thanh toán "Đã hoàn tiền" hoặc "Không thu", báo kết quả.
- Nút **Đóng** / × / Esc khi đã gõ lý do → hỏi "Bỏ dữ liệu đang nhập?" (cơ chế `HasChanges` của `Modal`).

---

## 6. Vì sao hiển thị được danh sách đơn

### 6.1. Chuỗi tải danh sách từ lúc mở trang

1. Mở `/orders` → Blazor tạo trang `Orders` (dòng 1 của Orders.razor: `@page "/orders"`).
2. `OnInitializedAsync` (Orders.razor.cs dòng 114–163): đọc quyền (`isAdmin`) → nhận các đơn đã báo ở trang khác (`UnseenTabletOrders`) → **`LoadOrders()`** → bật đồng hồ 3 giây → bật kết nối SignalR.
3. `LoadOrders` (dòng 274–409):
   - Tính mốc thời gian (mặc định 00:00 hôm nay theo giờ Việt Nam — `GioViet.Now`).
   - Gọi `OrderApi.GetPageAsync(page, 20, trangThai, trangThaiPhucVu, tuNgay, denNgay, sapXep, timKiem)`.
   - `Query.Build` ghép thành URL, ví dụ:
     `GET api/v1/don-hang?page=1&limit=20&tuNgay=2026-12-02T00:00:00`
   - Nhận JSON dạng **phân trang**:
     ```json
     {
       "data": [ { "maDonHang": 123, "tongTien": 69000, "trangThaiThanhToan": "PENDING",
                   "trangThaiPhucVu": "WAITING", "soNhanMon": null, "thoiGianTao": "2026-12-02T09:15:00",
                   "chiTiet": [ { "tenMonLuu": "Cà phê sữa - M", "donGiaBan": 29000, "soLuong": 2, "toppings": [...] } ] } ],
       "meta": { "page": 1, "limit": 20, "total": 57, "totalPages": 3 }
     }
     ```
   - `ApiClient` dùng `ReadFromJsonAsync<PagedResult<DonHang>>` **tự đổi JSON thành đối tượng C#** `DonHang` (tên trường camelCase `maDonHang` ↔ thuộc tính `MaDonHang`).
   - Gán `orders = result.Data; totalOrders = result.Meta.Total;`.
4. Blazor vẽ lại → `<OrderTable Orders="VisibleOrders" …>` (Orders.razor dòng 120–131) → RadzenDataGrid vẽ mỗi đơn một dòng, mỗi cột dùng `<Template>` để định dạng (tiền `29.000 đ`, giờ `HH:mm, dd/MM`, nhãn màu).

**Vì sao chỉ tải 20 đơn?** Lọc, tìm, sắp xếp, phân trang đều do **máy chủ** làm trên toàn bộ dữ liệu; web chỉ nhận đúng 1 trang. Đã đo với **1 triệu đơn** vẫn nhanh (tài liệu `docs/do-hieu-nang`).

### 6.2. Backend truy vấn CSDL thế nào?

[`DonHangController.DanhSach`](../../../01-Backend-api/Controllers/DonHangController.cs) dòng 36–67, viết bằng **LINQ** (EF Core dịch sang SQL):

```csharp
var query = service.DonHangs();                                   // FROM DonHang
if (q.TrangThai is not null) query = query.Where(d => d.TrangThaiThanhToan == q.TrangThai);
if (q.TuNgay is { } tu)      query = query.Where(d => d.ThoiGianTao >= tu);
...
var total = await query.CountAsync();                             // SELECT COUNT(*)
var ids = await sorted.Select(d => d.MaDonHang).Skip(q.Skip).Take(q.Limit).ToListAsync();   // bước 1: lấy 20 mã
var rows = await service.Query().Where(d => ids.Contains(d.MaDonHang)).ToListAsync();      // bước 2: nạp món + topping
```

SQL tương đương:

```sql
SELECT COUNT(*) FROM DonHang WHERE ThoiGianTao >= '2026-12-02';
SELECT MaDonHang FROM DonHang WHERE ThoiGianTao >= '2026-12-02'
ORDER BY ThoiGianTao DESC, MaDonHang DESC OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY;
-- rồi nạp ChiTietDonHang + ChiTietDonHang_Topping của 20 mã đó
```

### 6.3. Làm sao biết danh sách này đúng là bảng `DonHang` trong CSDL? (chuỗi kết nối)

| Mắt xích | Ở đâu | Nội dung |
|---|---|---|
| 1. Chuỗi kết nối | `01-Backend-api/appsettings.json` dòng 4 | `Server=.\SQLEXPRESS;Database=QuanCaPheDB;Trusted_Connection=True` |
| 2. Đăng ký CSDL | `01-Backend-api/Program.cs` dòng 22–24 | `UseSqlServer(config.GetConnectionString("QuanCaPheDB"))` |
| 3. Tập bản ghi | `01-Backend-api/Data/AppDbContext.cs` dòng 18–20 | `DbSet<DonHang> DonHangs`, `ChiTietDonHangs`, `ChiTietDonHangToppings` |
| 4. Ánh xạ bảng | `AppDbContext.cs` dòng 89, 105, 112 | `ToTable("DonHang")`, `ToTable("ChiTietDonHang")`, `ToTable("ChiTietDonHang_Topping")` |
| 5. Tạo bảng | `01-Backend-api/database/QuanCaPheDB.sql` dòng 122, 159, 173 | `CREATE TABLE DonHang (…)` … |
| 6. API trả JSON | `DonHangDto` (`ToDto()`) | Tên trường = tên cột, viết camelCase |
| 7. Web nhận | `03-Web-Admin/Models/DonHang.cs` | Lớp `DonHang` có thuộc tính trùng tên cột: `MaDonHang`, `TongTien`, `TrangThaiThanhToan`, `SoNhanMon`… |

→ **Mỗi dòng trên bảng web = một dòng trong bảng `DonHang`**; mỗi món trong phiếu = một dòng `ChiTietDonHang`; mỗi topping = một dòng `ChiTietDonHang_Topping`.

### 6.4. Cấu trúc 3 bảng đơn hàng

```
NguoiDung (1) ──< DonHang (1) ──< ChiTietDonHang (1) ──< ChiTietDonHang_Topping >── (1) Topping
                                         │
                                         └──> ChiTietMon (món - size) ──< CongThucMon >── NguyenLieu
```

**`DonHang`** (đơn):

| Cột | Kiểu | Ý nghĩa / ràng buộc |
|---|---|---|
| `MaDonHang` | INT IDENTITY, khóa chính | Mã đơn tự tăng |
| `MaNguoiDung` | INT NULL, FK → NguoiDung | Nhân viên tạo; **NULL = đơn từ Tablet** |
| `TongTien` | DECIMAL(18,0) | Tổng do backend tính |
| `PhuongThucThanhToan` | VARCHAR(20) NULL | `CASH` / `QR_TRANSFER` / NULL = chưa chọn |
| `TrangThaiThanhToan` | VARCHAR(20), mặc định `PENDING` | `PENDING` / `PAID` / `CANCELLED` |
| `ThoiGianTao` | DATETIME, mặc định giờ VN | Lọc thời gian dùng cột này |
| `LyDoHuy`, `DaHoanTien`, `GioHoanTien` | | Ghi khi hủy |
| `SoNhanMon` | INT NULL, CHECK 1–50 | Số bảng gỗ |
| `TrangThaiPhucVu` | VARCHAR(20), mặc định `WAITING`, CHECK | `WAITING` / `PREPARING` / `SERVED` |
| `ThoiGianThanhToan`, `MaNguoiThu` | | Ghi khi thu tiền (báo cáo doanh thu lọc theo giờ thu) |

**`ChiTietDonHang`** (mỗi dòng món): `MaChiTietDon` (PK), `MaDonHang` (FK), `MaChiTietMon` (FK món-size), `TenMonLuu`, `DonGiaBan` (giá đã trừ KM, **chụp lúc đặt**), `SoLuong` (CHECK > 0), `GhiChu`.

**`ChiTietDonHang_Topping`**: `MaChiTietTopping` (PK), `MaChiTietDon` (FK), `MaTopping` (FK), `TenToppingLuu`, `DonGiaTopping`; `UNIQUE (MaChiTietDon, MaTopping)` = mỗi topping tối đa 1 phần/ly.

**Chỉ mục (index) giúp danh sách nhanh:** `IX_DonHang_ThoiGianTao` (mặc định mới nhất trước), `IX_DonHang_TongTien` (sắp xếp tổng tiền), `IX_DonHang_TrangThai_ThoiGianTao` (lọc thanh toán), `IX_DonHang_TrangThaiPhucVu`, và `UX_DonHang_SoNhanMon_DangGiu` (chống trùng số).

### 6.5. Cách chứng minh khi báo cáo

1. Tạo một đơn tại quầy trên web (mục 4) → ghi lại mã, ví dụ `#123`.
2. Mở **SQL Server Management Studio** → CSDL `QuanCaPheDB` → chạy:
   ```sql
   SELECT * FROM DonHang WHERE MaDonHang = 123;
   SELECT * FROM ChiTietDonHang WHERE MaDonHang = 123;
   SELECT t.* FROM ChiTietDonHang_Topping t
   JOIN ChiTietDonHang c ON c.MaChiTietDon = t.MaChiTietDon WHERE c.MaDonHang = 123;
   ```
3. Trên web bấm **Bắt đầu chuẩn bị** → chạy lại câu 1: `TrangThaiPhucVu` đổi thành `PREPARING`; xem `SELECT * FROM LichSuKho WHERE MaDonHang = 123` thấy dòng trừ kho.
4. Bấm **Thu tiền** → `TrangThaiThanhToan = 'PAID'`, `ThoiGianThanhToan` có giá trị.
5. Ngược lại: sửa thẳng trong SQL (ví dụ `UPDATE DonHang SET SoNhanMon = 9 WHERE MaDonHang = 123`) → chờ tối đa 30 giây (hoặc bấm Làm mới) → web hiện số 9.
6. Có thể mở **F12 → Network** trên trình duyệt để chỉ các request `don-hang?page=1&limit=20…` và JSON trả về; hoặc Swagger `http://localhost:3000/docs`.

### 6.6. Danh sách tự cập nhật (quản lý đơn theo thời gian thực)

- **SignalR** ([`Services/OrderRealtime.cs`](../../Services/OrderRealtime.cs)): kết nối `hubs/don-hang` trên API (token qua `?access_token=`), tự nối lại mãi mãi. Backend gửi 3 loại "chuông" sau mỗi lần ghi đơn thành công ([`Hubs/DonHangNotifier.cs`](../../../01-Backend-api/Hubs/DonHangNotifier.cs)): `ReceiveNewOrder`, `OrderPaymentConfirmed`, `OrderUpdated`.
- Chuông **không mang dữ liệu đơn** — chỉ báo "có thay đổi"; web nhận chuông → `OnBell` (Orders.razor.cs dòng 173) → `AutoRefresh` → tải lại qua REST. Dữ liệu luôn lấy từ API ⇒ luôn đúng với CSDL.
- **Dự phòng:** đồng hồ 3 giây (`OnRefreshTick`, dòng 187): đang có SignalR thì 30 giây tải bù một lần; mất kết nối thì tải mỗi 3 giây.
- **Không làm phiền người dùng:** đang mở hộp thoại, đang gõ tìm kiếm, đang lưu số… thì **tạm không tự tải** (`AutoRefresh`, dòng 444–457) để danh sách không nhảy dưới tay.
- Đơn đang xem trôi sang trang khác vẫn giữ khung chi tiết (`RefreshSelected`, dòng 414–442 — hỏi riêng `GET don-hang/{id}`).

### 6.7. Nhiều máy cùng thao tác một đơn (xung đột 409)

- Backend dùng **cập nhật có điều kiện** (`CapNhatCoDieuKien` — `UPDATE … WHERE MaDonHang=@id AND <trạng thái mong đợi>`): nếu máy khác đã đổi đơn trước, câu UPDATE khớp 0 dòng → trả **409**.
- Web xử lý 409 ở **một chỗ duy nhất**: `OnConflict` (Orders.razor.cs dòng 463–472): đóng hộp đang mở, báo "Đơn #… vừa được thay đổi ở máy khác…", tải lại.

---

## 7. Các thành phần dùng chung

| Thành phần | File | Dùng ở trang Đơn hàng để |
|---|---|---|
| `Modal` | [`Components/Modal.razor`](../../Components/Modal.razor) | Khung mọi hộp thoại; hỏi "Bỏ dữ liệu đang nhập?"; giữ focus |
| `StatusBadge` | [`Components/StatusBadge.razor`](../../Components/StatusBadge.razor) | Nhãn màu trạng thái (RadzenBadge, nền nhạt) |
| `DataTable` | [`Components/DataTable.razor`](../../Components/DataTable.razor) | Bảng RadzenDataGrid: chọn 1 dòng, sắp xếp, phân trang máy chủ |
| `RefreshButton` | [`Components/RefreshButton.razor`](../../Components/RefreshButton.razor) | Nút Làm mới |
| `NewOrderNotice` | [`Components/NewOrderNotice.razor`](../../Components/NewOrderNotice.razor) | Báo đơn Tablet mới khi đang ở trang khác (trong `MainLayout`) |
| `ApiClient` | [`Services/ApiClient.cs`](../../Services/ApiClient.cs) | Gửi/nhận JSON; đổi mọi lỗi thành câu tiếng Việt (`MessageFor`, dòng 187) |
| `AuthHeaderHandler` | [`Services/Auth/AuthHeaderHandler.cs`](../../Services/Auth/AuthHeaderHandler.cs) | Gắn token; 401 thì đăng xuất |

**Màu nhãn trạng thái từ đâu ra?** Lớp Model trả về một "tông" (`TrangThaiPhucVus.Tone`, `PhuongThucThanhToans.Tone` — Models/DonHang.cs dòng 186, 240), `StatusBadge` đổi tông thành kiểu Radzen:

| Tông | Kiểu Radzen | Màu | Dùng cho |
|---|---|---|---|
| `waiting`, `due` | Warning | Vàng | Chờ phục vụ, Chưa thu |
| `preparing` | Info | Xanh dương | Đang chuẩn bị |
| `served`, `paid` | Success | Xanh lá | Đã phục vụ, Đã thu |
| `cancelled`, `refund` | Danger | Đỏ | Đã hủy, Đã hoàn tiền |
| `void` | Base | Xám | Không thu |

Màu thật của các kiểu Radzen đặt bằng biến `--rz-…` trong khối "GIAO DIỆN RADZEN" ở đầu `app.css` (từ dòng 70), trỏ về các token `--success`, `--warning`, `--danger`, `--info`.

**Bố cục hai cột** (danh sách | chi tiết): `<div class="orders-page master-detail-layout has-detail">` (Orders.razor dòng 6) → CSS grid `minmax(0,1fr) 500px` (app.css dòng 905); ≤1200px cột phải 420px; ≤1000px xếp chồng (chi tiết nằm dưới, tự cuộn tới bằng `appHelpers.scrollIntoViewOnNarrow`). Khung chi tiết `position: sticky` để luôn thấy khi cuộn bảng (app.css dòng 927). Các phần trong khung chỉ cách nhau một đường kẻ mảnh (`.detail-section`) — giao diện phẳng, không khối nổi / tô màu (chủ quán 02/12/2026).

---

## 8. Câu hỏi thường gặp khi bảo vệ

**Hỏi: Web có kết nối trực tiếp SQL Server không?**
Không. Web (chạy trong trình duyệt) chỉ gọi REST API; API dùng EF Core + stored procedure để đọc/ghi SQL Server. Tránh lộ chuỗi kết nối và dùng chung luật cho Tablet và Web.

**Hỏi: Giá tiền tính ở đâu? Người dùng sửa giá trên trình duyệt được không?**
Web chỉ tính **tạm** để hiển thị. Request gửi lên **không có giá** — chỉ mã món-size, số lượng, topping. Backend tự lấy giá trong CSDL, áp khuyến mãi, tính `TongTien`. Nên không sửa giá từ trình duyệt được.

**Hỏi: Vì sao lưu `TenMonLuu`, `DonGiaBan` trong chi tiết đơn mà không chỉ lưu mã món?**
Để **chụp lại** tên và giá lúc bán. Sau này món đổi giá/đổi tên, hóa đơn và báo cáo cũ vẫn đúng.

**Hỏi: Hai nhân viên cùng bấm thu tiền một đơn thì sao?**
`sp_ThanhToan` dùng `UPDATE … WHERE TrangThaiThanhToan = 'PENDING'` trong transaction: chỉ một lần thành công, lần kia 0 dòng → 409 → web báo và tải lại.

**Hỏi: Hai đơn bắt đầu pha cùng lúc khi kho chỉ đủ cho một đơn?**
`sp_BatDauPhaVaTruKho` trừ có điều kiện `WHERE SoLuongTon >= cần`; thiếu dù một nguyên liệu thì rollback cả lần pha → tồn không âm, đơn sau nhận 422 kèm danh sách thiếu.

**Hỏi: Vì sao kho trừ lúc "Bắt đầu chuẩn bị" chứ không phải lúc đặt hay lúc thu tiền?**
Quyết định của chủ quán (Q3): lúc bắt đầu pha mới thật sự dùng nguyên liệu. Lúc đặt chỉ **kiểm tra đủ** để chặn đơn không làm được.

**Hỏi: Đơn mới từ tablet hiện lên thế nào?**
Backend rung chuông SignalR sau khi lưu → web tải lại qua API → so mã đơn với mốc đã thấy → hiện thông báo + âm báo. Mất SignalR thì đồng hồ 3 giây tải bù. Đang ở trang khác thì `NewOrderNotice` báo, bấm Xem mở đúng đơn.

**Hỏi: Nút In hóa đơn có in ra máy in không?**
Không (chủ quán 04/12/2026). Nút chỉ mở hộp xem hóa đơn đúng khổ giấy K80 / K58 để xem thiết kế và nội dung, không mở hộp thoại in.

**Hỏi: Phân quyền nhân viên / quản lý trên trang này?**
Cả hai vào được. Chỉ quản lý thấy nút Hủy đơn (`@if (isAdmin)`), và API hủy đơn có `[Authorize(Roles = QuanLy)]` → nhân viên gọi trực tiếp vẫn bị 403.

**Hỏi: Blazor cập nhật giao diện thế nào mà không cần JavaScript?**
Giao diện `.razor` là hàm của dữ liệu. Sau mỗi sự kiện (`@onclick`, `@bind`) hoặc `StateHasChanged()`, Blazor vẽ lại, so sánh với lần trước và chỉ sửa phần DOM thay đổi. Thêm phần tử vào `draftLines` → vòng `@for` sinh thêm `<tr>`.

**Hỏi: Ô số lượng có kiểm tra ở backend không, hay chỉ web?**
Cả hai: web chặn 1–50 để báo ngay; backend kiểm lại (DTO + CHECK `SoLuong > 0` trong bảng).

---

## 9. Phụ lục: bảng API đơn hàng

| Nút / thao tác | Hàm web (`OrderService`) | Method + route | Backend | CSDL |
|---|---|---|---|---|
| Tải danh sách, lọc, tìm, sắp xếp, phân trang | `GetPageAsync` | `GET api/v1/don-hang?page&limit&trangThai&trangThaiPhucVu&tuNgay&denNgay&sapXep&timKiem` | `DanhSach` | SELECT `DonHang` (+ chi tiết) |
| Xem một đơn | `GetAsync` | `GET api/v1/don-hang/{id}` | `ChiTiet` | SELECT |
| Tạo đơn tại quầy (Tablet cũng dùng) | `CreateAsync` | `POST api/v1/don-hang` | `DatMon` | INSERT 3 bảng |
| Sửa đơn | `UpdateAsync` | `PUT api/v1/don-hang/{id}` | `SuaMon` | UPDATE `DonHang`, DELETE + INSERT chi tiết |
| Lưu / đổi / bỏ số nhận món | `SetPickupNumberAsync` | `PUT api/v1/don-hang/{id}/so-nhan-mon` | `GanSoNhanMon` | UPDATE `DonHang.SoNhanMon` |
| Bắt đầu chuẩn bị / Đã phục vụ | `SetServingStatusAsync` | `PUT api/v1/don-hang/{id}/trang-thai-phuc-vu` | `DoiTrangThaiPhucVu` → `sp_BatDauPhaVaTruKho` | UPDATE `DonHang`, `NguyenLieu`; INSERT `LichSuKho` |
| Xác nhận thu tiền | `PayAsync` | `POST api/v1/don-hang/{id}/thanh-toan` | `ThanhToan` → `sp_ThanhToan` | UPDATE `DonHang`; cộng `BC_MonNgay`, `BC_ToppingNgay` |
| Hủy đơn (Quản lý) | `CancelAsync` | `POST api/v1/don-hang/{id}/huy` | `Huy` | UPDATE `DonHang`; có thể hoàn kho |
| Thực đơn trong hộp tạo đơn | `ProductService.GetSellableAsync`, `ToppingService.GetAllAsync` | `GET api/v1/mon?coTheBan=true`, `GET api/v1/topping` | | SELECT `Mon`, `ChiTietMon`, `Topping` |
| Nhận chuông | `OrderRealtime` | WebSocket `hubs/don-hang` | `DonHangNotifier` | — |
| Xem hóa đơn (nút In hóa đơn), tắt tiếng, bộ lọc (màn hẹp), đóng chi tiết | — (chỉ phía web / JavaScript) | — | — | — |

**Mã lỗi hay gặp:** 400 dữ liệu sai dạng · 401 hết phiên · 403 không đủ quyền · 404 không thấy đơn · **409** đơn vừa đổi ở máy khác / số nhận món đang dùng / chưa thu tiền mà xác nhận phục vụ · **422** món hết / thiếu nguyên liệu (`HET_NGUYEN_LIEU`, kèm danh sách).
