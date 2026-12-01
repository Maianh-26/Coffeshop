# 7. Trang Tài khoản

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 7.5.

- **URL:** `/accounts` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện + logic:** `Pages/Accounts/Accounts.razor` (khối `@code` trong cùng file).
- **Model:** `Models/NguoiDung.cs` (`NguoiDung`, `NguoiDungTaoRequest`, `NguoiDungCapNhatRequest`, `NguoiDungForm`, `RequiredWhenNew`), `Utilities/Roles.cs`.
- **Service:** `AccountService` — `nguoi-dung` (danh sách / thêm / sửa / xóa), `auth/toi` (`GetMeAsync`: biết tài khoản đang đăng nhập).
- Không có trang "tài khoản của tôi", không quên mật khẩu, không ô Email (quyết định 18/11/2026) — mật khẩu do chủ quán đặt lại ở đây.

---

## 7.1. Bảng và bộ lọc

- Cột: Mã TK · Họ tên · Tên đăng nhập · Vai trò (`Roles.Label`: Quản lý / Nhân viên). Tìm không phân biệt dấu theo họ tên, tên đăng nhập, mã; lọc theo vai trò; sắp xếp theo mã.
- Tài khoản bị khóa từ trước (`trangThai = false`) vẫn hiện, kèm nhãn xám **"Bị khóa"**. Web không có nút khóa — muốn chặn đăng nhập thì Xóa.

## 7.2. Thêm / Sửa

- `Add` / `Edit` mở `NguoiDungForm`: tên đăng nhập, họ tên, vai trò, mật khẩu (bắt buộc khi thêm, ≥ 6 ký tự — `RequiredWhenNew`; khi sửa để trống = giữ mật khẩu cũ).
- Thêm → `POST nguoi-dung` (gửi `email: null`). Trùng tên đăng nhập → 409, câu báo gợi ý có thể bị một tài khoản đã xóa trước đây giữ tên.
- Sửa → `PATCH nguoi-dung/{id}` (không gửi `email`):
  - **Sửa chính mình** (`editingSelf`): ô Vai trò bị khóa (không tự hạ quyền); đổi mật khẩu của chính mình → lưu xong **đăng xuất gọn** vì token cũ hết hiệu lực ngay (1.2).
  - Tài khoản đang **Bị khóa**: form có ô **Trạng thái** để mở khóa; chỉ gửi `trangThai: true` khi mở khóa.
- Đặt lại mật khẩu cho người khác → token của người đó hết hiệu lực, máy của họ bị đăng xuất ở lần gọi API kế tiếp.

## 7.3. Xóa

- `AskDelete` → `Delete` → `DELETE nguoi-dung/{id}`: backend xóa mềm và giải phóng tên đăng nhập.
- Không xóa được tài khoản đang đăng nhập (nút Xóa khóa, lý do "Không thể xóa tài khoản đang đăng nhập"). Backend chặn thêm: không xóa / hạ quyền Quản lý cuối cùng (409).

## 7.4. Phân quyền liên quan

Quản lý thấy mọi trang; Nhân viên chỉ thấy **Đơn hàng**. Vai trò và hạn token đọc từ JWT (`TokenClaims`), không từ `sessionStorage` — xem [01-dang-nhap.md](01-dang-nhap.md).

## 7.5. Tra nhanh theo tên hàm

| Việc | Hàm |
|---|---|
| Tải dữ liệu | `OnInitializedAsync` (gọi `GetMeAsync` để biết `myId`), `Load` |
| Lọc, sắp xếp, phân trang | `Filter`, `ToggleSort`, `Move`, `RefreshAll` |
| Hộp thoại | `Add`, `Edit`, `AskDelete`, `Close`, `IsMe` |
| Ghi dữ liệu | `Save`, `Delete` |
