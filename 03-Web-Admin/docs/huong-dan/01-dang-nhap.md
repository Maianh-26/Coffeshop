# 1. Đăng nhập · Đăng xuất · Phân quyền

← [Mục lục](README.md)

> **Cập nhật 04/12/2026:** viết lại theo giao diện sau đợt rà soát giao diện (02–04/12/2026): mọi nút dùng lớp **Bootstrap 5.1** (`btn btn-primary`, `btn-outline-secondary`…), biểu tượng dùng **Bootstrap Icons** (`<i class="bi bi-eye">`), hộp báo lỗi là `alert alert-danger`, nút **không có viền / quầng focus** khi bấm hoặc khi Tab. Số dòng đúng với code ngày 04/12/2026.
>
> Nhắc lại các quyết định cũ vẫn giữ: **không** có Quên mật khẩu, **không** có trang "Tài khoản của tôi", **không** có ô Email. Ai quên mật khẩu thì chủ quán đặt lại ở trang **Tài khoản** (Sửa → mật khẩu mới). Tên + vai trò trên header chỉ để hiển thị. Web luôn gọi backend thật tại `Api:BaseUrl` (`wwwroot/appsettings.json`, mặc định `http://localhost:3000/`), mọi route nằm dưới `api/v1/`.

Luồng: giao diện → service → HttpClient → `AuthHeaderHandler` → backend thật (`POST api/v1/auth/dang-nhap`).

Tài khoản mẫu do backend tạo sẵn trong CSDL `QuanCaPheDB`: `quanly` / `QuanLy@123` (Quản lý) · `nhanvien` / `NhanVien@123` (Nhân viên).

---

## 1.1. Bản đồ file

| Vai trò | File | Ghi chú |
|---------|------|---------|
| Giao diện đăng nhập | `Pages/Authentication/Login.razor` | Form, 2 ô nhập, nút mắt, nút Đăng nhập |
| Logic đăng nhập | `Pages/Authentication/Login.razor.cs` | `HandleLogin`, `ClearError`, chuyển trang sau đăng nhập |
| Khung trang (logo bên trái) | `Layout/AuthLayout.razor` + `Components/Brand.razor` | Logo `wwwroot/images/logo.png` |
| Dữ liệu form | `Models/AuthenticationModels.cs` | `LoginRequest` (+ câu lỗi), `LoginResponse` |
| Ô nhập cập nhật khi gõ | `Components/InputTextLive.razor` | Thay cho `InputText` thường |
| Gọi API | `Services/AuthenticationService.cs` | `LoginAsync`, `LogoutAsync` |
| Lưu phiên đăng nhập | `Services/Auth/TokenAuthenticationStateProvider.cs` | Lưu vào `sessionStorage` (`coffeeshop.session`) |
| Đọc vai trò / giờ hết hạn từ token | `Services/Auth/TokenClaims.cs` | Claim `role`, `exp` |
| Gắn token vào request | `Services/Auth/AuthHeaderHandler.cs` | Header `Authorization: Bearer …` |
| Báo sắp hết phiên | `Components/SessionExpiryNotice.razor` (đặt trong `MainLayout`) | Báo trước ≤ 10 phút, hết hạn thì tự đăng xuất |
| Trạng thái dùng chung | `Services/AppState.cs` | Token, họ tên, vai trò |
| API (backend) | `01-Backend-api` → `POST api/v1/auth/dang-nhap` | |
| Chặn trang khi chưa đăng nhập | `App.razor`, `Pages/_Imports.razor`, `Components/RedirectToLogin.razor` | |
| Vai trò | `Utilities/Roles.cs` | `QuanLy` / `NhanVien` (nhãn "Quản lý" / "Nhân viên"), `AfterLogin` chọn trang sau đăng nhập |
| CSS | `wwwroot/css/app.css` | `.auth-shell` 643, `.auth-card` 683, `.auth-submit` 709 |

---

## 1.2. Luồng bấm nút "Đăng nhập" (từ đầu đến cuối)

```
[Login.razor:66] <button type="submit" class="btn btn-primary auth-submit">Đăng nhập
      │  (nút submit nằm trong EditForm)
      ▼
[Login.razor:18] <EditForm Model="model" OnValidSubmit="HandleLogin" OnInvalidSubmit="ClearError" novalidate>
      │  DataAnnotationsValidator kiểm tra Models/AuthenticationModels.cs
      │  thiếu tên / mật khẩu → chữ đỏ dưới ô, gọi ClearError (bỏ hộp lỗi lần trước), KHÔNG gọi HandleLogin
      ▼
[Login.razor.cs:52] HandleLogin()
      │  loading = true → nút đổi thành "Đang đăng nhập…" và bị khóa
      ▼
[AuthenticationService.cs:32] LoginAsync(model)
      │  POST "api/v1/auth/dang-nhap"  { tenDangNhap, matKhau }   (dòng 39)
      ▼
[AuthHeaderHandler.cs:22] SendAsync — gắn token (lúc này chưa có) → chuyển tiếp
      ▼
[Backend] kiểm tra tài khoản + mật khẩu trong CSDL
      │  đúng → 200 { token, hetHan, nguoiDung { hoTen, vaiTro, … } }
      │  sai  → 401 { error: { code, message: "Sai tên đăng nhập hoặc mật khẩu…" } }
      ▼
[AuthenticationService.cs:75] thành công → _authState.SignInAsync(token, tên, vai trò)
      ▼
[TokenAuthenticationStateProvider.cs:61] SignInAsync
      │  ① vai trò + giờ hết hạn đọc lại từ chính token (TokenClaims)
      │  ② AppState.Login(...)                    → giữ token trong bộ nhớ
      │  ③ sessionStorage "coffeeshop.session"    → F5 không mất đăng nhập (dòng 76)
      │  ④ NotifyAuthenticationStateChanged       → toàn bộ giao diện biết đã đăng nhập (dòng 84)
      ▼
[Login.razor.cs:65] Navigation.NavigateTo(TargetAfterLogin(...))
         Quản lý → "/" (Tổng quan) · Nhân viên → "/orders"
```

### Trả lời khi thầy hỏi: *"Nút Đăng nhập em code ở đâu?"*
> "Nút nằm ở `Pages/Authentication/Login.razor` dòng 66, là nút `type="submit"` dùng lớp Bootstrap `btn btn-primary` trong `EditForm`. Khi bấm, `EditForm` kiểm tra dữ liệu theo các thuộc tính `[Required]` trong `Models/AuthenticationModels.cs`. Hợp lệ thì gọi hàm `HandleLogin` ở `Login.razor.cs` dòng 52. Hàm này gọi `AuthenticationService.LoginAsync`, service gửi `POST api/v1/auth/dang-nhap`. Thành công thì `TokenAuthenticationStateProvider.SignInAsync` lưu token vào `sessionStorage` và báo cho giao diện, rồi chuyển trang theo vai trò."

### Các chi tiết hay bị hỏi

| Câu hỏi | Trả lời ngắn | Ở đâu |
|---------|--------------|-------|
| Bỏ trống ô thì sao? | `[Required]` báo "Vui lòng nhập tên đăng nhập." / "…mật khẩu." ngay dưới ô (`ValidationMessage`), hộp lỗi đỏ của lần trước bị xóa (`ClearError`) | `AuthenticationModels.cs:7–11`, `Login.razor:33, 60`, `Login.razor.cs:36` |
| Sai mật khẩu thì sao? | Hiện hộp `alert alert-danger`, xóa ô mật khẩu để gõ lại | `Login.razor.cs:67–73`, `Login.razor:11–16` |
| Mất mạng / máy chủ lỗi? | Service bắt lỗi, trả câu tiếng Việt cố định (không lộ lỗi kỹ thuật) | `AuthenticationService.cs:85–100` |
| Bấm 2 lần liên tiếp? | `if (loading) return;` + nút bị `disabled` | `Login.razor.cs:54`, `Login.razor:68` |
| Tại sao gõ xong bấm Enter vẫn nhận? | Dùng `InputTextLive` (cập nhật theo `oninput`) thay vì `InputText` (chỉ cập nhật khi rời ô) | `Components/InputTextLive.razor` |
| Nút con mắt ẩn/hiện mật khẩu? | Nút `btn btn-outline-secondary` trong `input-group` của Bootstrap; đổi `type` giữa `password`/`text` theo biến `showPassword`, biểu tượng đổi `bi-eye` ↔ `bi-eye-slash` | `Login.razor:41–58`, biến ở `Login.razor.cs:31` |
| Sao chỉ có 1 con mắt? | Edge tự chèn nút mắt riêng, đã ẩn bằng CSS `input::-ms-reveal` | `app.css:1044` |
| Đã đăng nhập mà mở lại `/login`? | Tự chuyển vào trang chính | `Login.razor.cs:38–50` |
| `returnUrl` là gì? | Đang ở trang X thì hết phiên → về `/login?returnUrl=X`, đăng nhập xong quay lại X. Chỉ nhận đường dẫn nội bộ (danh sách ký tự cho phép + kiểm tra cùng gốc), nhân viên có `returnUrl` tới trang quản lý thì vẫn về `/orders` | `RedirectToLogin.razor`, `Login.razor.cs:86–117`, `Utilities/Roles.cs` (`AfterLogin`) |
| Mật khẩu có lưu ở trình duyệt không? | Không. Chỉ lưu **token, họ tên, vai trò, giờ hết hạn** trong `sessionStorage` (đóng tab là mất) | `TokenAuthenticationStateProvider.cs:73–77` |
| Sửa vai trò trong `sessionStorage` có lên Quản lý được không? | Không. Vai trò luôn đọc lại từ token (máy chủ ký), và API vẫn kiểm tra quyền | `TokenAuthenticationStateProvider.cs:120`, `TokenClaims.cs` |

---

## 1.3. Phân quyền: chưa đăng nhập / nhân viên mở trang của chủ quán

```
Pages/_Imports.razor:3        @attribute [Authorize]                 → MỌI trang trong Pages/ đều cần đăng nhập
Login.razor:3                 @attribute [AllowAnonymous]            → trang công khai duy nhất
Dashboard / Products / Inventory / Promotions / Accounts .razor:2
                              @attribute [Authorize(Roles = Roles.Admin)] → chỉ chủ quán
```

- `App.razor:7` dùng `AuthorizeRouteView`:
  - Chưa đăng nhập → `<RedirectToLogin />` (dòng 17).
  - Nhân viên mở `/` → chuyển sang `/orders` (dòng 19–23).
  - Nhân viên mở trang quản lý khác → khung "Không có quyền truy cập" có biểu tượng `bi-lock` và nút `btn btn-primary` "Về trang chính" (dòng 24–32).
  - Đường dẫn không tồn tại → "Không tìm thấy trang" (dòng 40–57).
- Menu khác nhau theo vai trò: `Layout/MainLayout.razor:25`, khối `@if (auth.User.IsInRole(Roles.Admin))` — Quản lý thấy 6 mục (Tổng quan, Đơn hàng, Món, Kho, Khuyến mãi, Tài khoản; dòng 28–56), Nhân viên thấy Đơn hàng và Món (dòng 61–69; trang Món chỉ xem — không Thêm / Sửa / Xóa, chỉ còn nút Công thức / Định lượng để tra công thức lúc pha chế). Mỗi mục là `NavLink class="side-link"` kèm biểu tượng Bootstrap Icons (`bi-house`, `bi-receipt`, `bi-cup-hot`, `bi-box-seam`, `bi-tag`, `bi-person`).
- **Máy chủ cũng chặn** (không chỉ giao diện): backend trả 403 nếu nhân viên gọi API chỉ dành cho Quản lý (hủy đơn, tài khoản, kho, báo cáo, sửa thực đơn).

> Thầy hỏi *"Ẩn menu thì nhân viên gõ URL vẫn vào được à?"*: "Không ạ. Trang có `[Authorize(Roles = Roles.Admin)]` nên `AuthorizeRouteView` chặn. API phía máy chủ cũng kiểm tra vai trò và trả 403."

---

## 1.4. Token đi theo mọi request & tự đăng xuất khi hết hạn

`Program.cs:25–33` tạo `HttpClient` bọc bằng `AuthHeaderHandler`. Nhờ vậy **mọi** service đều tự gắn token, không cần viết lại ở từng service.

`AuthHeaderHandler.cs`:
- Dòng 28–31: có token thì thêm `Authorization: Bearer <token>`.
- Dòng 37–43: máy chủ trả **401** cho đúng token đang dùng thì gọi `SignOutAsync(byUser: false)` để về trang đăng nhập, có kèm `returnUrl`.

`Components/SessionExpiryNotice.razor` (trong `MainLayout.razor:129`): còn ≤ 10 phút thì báo, hết hạn thì tự đăng xuất và nhớ trang đang mở.

---

## 1.5. Đăng xuất

| Bước | Ở đâu |
|------|-------|
| Nút "Đăng xuất" trên header: `btn btn-outline-secondary btn-sm logout-button`, biểu tượng `bi-box-arrow-right` (màn hẹp chỉ còn biểu tượng) | `Layout/MainLayout.razor:115–122` → `@onclick="Logout"` |
| Hàm `Logout()` (khóa nút bằng `loggingOut` để không bấm 2 lần) | `MainLayout.razor:210` → `AuthService.LogoutAsync()` |
| Xóa phiên | `TokenAuthenticationStateProvider.cs:91` `SignOutAsync`: xóa `AppState`, xóa `sessionStorage`, báo giao diện |
| Về trang đăng nhập | Tự động: `AuthorizeRouteView` thấy chưa đăng nhập → `RedirectToLogin`. Vì người dùng tự bấm nên **không** nhớ `returnUrl` (`RedirectToLogin.razor:21–24`) |

---

## 1.6. Khôi phục đăng nhập khi F5

`Program.cs:70` gọi `InitializeAsync()` **trước** khi vẽ giao diện. Hàm này đọc `sessionStorage` (`TokenAuthenticationStateProvider.cs:112`), token đã hết hạn thì bỏ luôn, nên sau F5 không bị chớp về trang đăng nhập.

---

## 1.7. Giao diện (CSS) của trang đăng nhập

| Phần | Class | Dòng trong `app.css` |
|------|-------|----------------------|
| Bố cục 2 cột (logo / form) | `.auth-shell` | 643 |
| Cột logo nền kem | `.auth-brand` | 650 |
| Logo to + chữ "Quản lý quán cà phê" | `.brand.large`, `.brand-caption` | 658, 670 |
| Thẻ trắng chứa form | `.auth-card` | 683 |
| Ô nhập | `form-control` của Bootstrap; khi chọn ô chỉ đậm viền (`--input-focus`), không có quầng màu | — |
| Ô mật khẩu + nút mắt | `input-group` + `btn btn-outline-secondary` của Bootstrap | 703–704 (chỉnh cao bằng ô nhập) |
| Hộp báo sai mật khẩu | `alert alert-danger` của Bootstrap | — |
| Nút Đăng nhập rộng hết thẻ | `btn btn-primary` + `.auth-submit` | 709 |
| Ẩn nút mắt của Edge / nền khi tự điền | `input::-ms-reveal`, `input:-webkit-autofill` | 1044, 1051 |
| Điện thoại: logo thành dải ngang phía trên | `@media (max-width: 650px)` | tìm `.auth-shell` trong khối media |

> Màu nâu của `btn-primary` không nằm trong Bootstrap gốc: `app.css` tô lại lớp này bằng biến màu `--coffee-*` trong khối `:root` đầu file.

---

## 1.8. Tìm nhanh

| Muốn tìm | Gõ Ctrl+Shift+F |
|----------|-----------------|
| Chữ trên nút | `Đăng nhập`, `Đăng xuất` |
| Hàm xử lý | `HandleLogin`, `ClearError`, `Logout` |
| API | `api/v1/auth/dang-nhap` |
| Câu báo lỗi | `Sai tên đăng nhập hoặc mật khẩu` (do backend trả về, service hiện nguyên câu) |
