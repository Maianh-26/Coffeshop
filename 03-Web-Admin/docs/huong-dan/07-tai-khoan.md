# 7. Trang Tài khoản

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). **Cập nhật 04/12/2026** theo giao diện mới (bảng `RadzenDataGrid`, nhãn `RadzenBadge`, nút Bootstrap + Bootstrap Icons) và các thay đổi 02/12: ô **Nhập lại mật khẩu** + nút **hiện mật khẩu**, hỏi lại khi đóng form chưa lưu, dòng lý do khi nút Xóa bị khóa. Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 7.5.

- **URL:** `/accounts` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện + logic:** `Pages/Accounts/Accounts.razor` (khối `@code` trong cùng file).
- **Model:** `Models/NguoiDung.cs` (`NguoiDung`, `NguoiDungTaoRequest`, `NguoiDungCapNhatRequest`, `NguoiDungForm`, `RequiredWhenNew`), `Utilities/Roles.cs`.
- **Service:** `AccountService` — `nguoi-dung` (danh sách / thêm / sửa / xóa), `auth/toi` (`GetMeAsync`: biết tài khoản đang đăng nhập).
- **Dùng chung:** `Components/CrudActions`, `Components/DataTable`, `Components/StatusBadge`, `Components/RefreshButton`, `Components/Modal`, `Components/InputTextLive`, `FormSnapshot`.
- Không có trang "tài khoản của tôi", không quên mật khẩu, không ô Email (quyết định 18/11/2026) — mật khẩu do chủ quán đặt lại ở đây.

---

## 7.0. Các nút trên trang

| Nút / ô | Thiết kế | Bấm thì chạy |
|---------|----------|--------------|
| Ô tìm, **Bộ lọc (n)**, Làm mới ⟳ | `input-group` + `bi-search`; `btn btn-outline-secondary filters-toggle` + `bi-funnel`; `Components/RefreshButton` | lọc ngay (`Filter`); mở / đóng lọc phụ; `RefreshAll` |
| Lọc vai trò | `form-select` | `Filter` |
| **Thêm tài khoản** · **Sửa** · **Xóa** | `CrudActions` (`btn-primary` + `bi-plus-lg` · `btn-outline-secondary` + `bi-pencil-square` · `btn-outline-danger` + `bi-trash`). Chọn dòng Quản lý (chủ quán): Xóa khóa và hiện dòng "Không xóa được: đây là tài khoản Quản lý (chủ quán)" | `Add`, `Edit`, `AskDelete` |
| Nút mắt cạnh ô mật khẩu | `input-group` + `btn btn-outline-secondary pw-toggle`, biểu tượng `bi-eye` / `bi-eye-slash`; hiện / ẩn **cả hai** ô mật khẩu (`aria-pressed`) | đổi `showPassword` |
| Nút cuối form | **Hủy** `btn-outline-secondary` (`CancelDialog`) · **Thêm / Lưu** `btn-primary` | `Save` |
| Nút cuối hộp Xóa | **Hủy** · **Xóa** `btn-danger` | `Delete` |

Hộp Thêm / Sửa dùng `StaticBackdrop` (bấm nền tối không đóng); nhập dở mà bấm Hủy / × / Esc → hỏi "Bỏ dữ liệu đang nhập?" (`FormChanged`).

## 7.1. Bảng và bộ lọc

- Cột: Mã TK · Họ và tên · Tên đăng nhập · Vai trò (`Roles.Label`: Quản lý / Nhân viên). Tìm không phân biệt dấu theo họ tên, tên đăng nhập, mã; lọc theo vai trò; bấm tiêu đề cột Mã TK để sắp xếp. Điện thoại (≤ 700px): ẩn cột Mã TK và Tên đăng nhập.
- Tài khoản bị khóa từ trước (`trangThai = false`) vẫn hiện, kèm nhãn xám **"Bị khóa"** (`StatusBadge Tone="gray"`). Web không có nút khóa — muốn chặn đăng nhập thì Xóa.

## 7.2. Thêm / Sửa

- **Chỉ một tài khoản Quản lý — chủ quán** (chủ quán chốt 06/12/2026). Form không có ô Vai trò: tài khoản mới luôn là **Nhân viên**, sửa không đổi vai trò. Backend chặn thêm (409): tạo / nâng lên Quản lý, sửa / xóa Quản lý khác; CSDL có index `UX_NguoiDung_MotQuanLy` (script `01-Backend-api/database/MotQuanLy_20261206.sql` hạ các Quản lý thừa xuống Nhân viên).

- `Add` / `Edit` mở `NguoiDungForm`: tên đăng nhập, họ tên, mật khẩu (bắt buộc khi thêm, ≥ 6 ký tự — `RequiredWhenNew`; khi sửa ô tên là "Đặt lại mật khẩu", để trống = giữ mật khẩu cũ).
- Ô **Nhập lại mật khẩu** (02/12/2026, T1): phải gõ giống ô mật khẩu, sai thì báo lỗi dưới ô. Ô này dùng `InputTextLive` nên lỗi "chưa giống nhau" mất ngay khi gõ khớp; sửa ô mật khẩu thì ô nhập lại được kiểm lại (`RecheckConfirm`). Có test `NguoiDungFormTests`.
- Thêm → `POST nguoi-dung` (gửi `email: null`). Trùng tên đăng nhập → 409, câu báo gợi ý có thể bị một tài khoản đã xóa trước đây giữ tên.
- Sửa → `PATCH nguoi-dung/{id}` (không gửi `email`):
  - **Sửa chính mình** (`editingSelf`) — cách chủ quán tự đổi mật khẩu: đổi họ tên / mật khẩu; đổi mật khẩu của chính mình → lưu xong **đăng xuất gọn** vì token cũ hết hiệu lực ngay (1.2).
  - Tài khoản đang **Bị khóa**: form có ô **Trạng thái** để mở khóa; chỉ gửi `trangThai: true` khi mở khóa.
- Đặt lại mật khẩu cho người khác → token của người đó hết hiệu lực, máy của họ bị đăng xuất ở lần gọi API kế tiếp.

## 7.3. Xóa

- `AskDelete` → `Delete` → `DELETE nguoi-dung/{id}`: backend xóa mềm và giải phóng tên đăng nhập.
- Không xóa được tài khoản Quản lý — cũng là tài khoản đang đăng nhập (nút Xóa khóa, lý do "đây là tài khoản Quản lý (chủ quán)"). Backend cũng chặn (409).

## 7.4. Phân quyền liên quan

Quản lý thấy mọi trang; Nhân viên thấy **Đơn hàng** và **Món** (chỉ xem món và công thức). Vai trò và hạn token đọc từ JWT (`TokenClaims`), không từ `sessionStorage` — xem [01-dang-nhap.md](01-dang-nhap.md).

## 7.5. Tra nhanh theo tên hàm

| Việc | Hàm |
|---|---|
| Tải dữ liệu | `OnInitializedAsync` (gọi `GetMeAsync` để biết `myId`), `Load` |
| Lọc, phân trang | `Filter`, `RefreshAll` (sắp xếp, phân trang do `RadzenDataGrid` làm) |
| Hộp thoại | `Add`, `Edit`, `AskDelete`, `CancelDialog`, `Close`, `FormChanged`, `RecheckConfirm`, `IsMe` |
| Ghi dữ liệu | `Save`, `Delete` |
