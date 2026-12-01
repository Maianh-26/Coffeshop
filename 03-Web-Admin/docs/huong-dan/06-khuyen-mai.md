# 6. Trang Khuyến mãi

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 6.6.

- **URL:** `/promotions` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện + logic:** `Pages/Promotions/Promotions.razor` (khối `@code` trong cùng file).
- **Model:** `Models/KhuyenMai.cs` (`KhuyenMai`, `KhuyenMaiRequest`, `KhuyenMaiForm` + `Validate`, `TrangThaiKhuyenMai`).
- **Service:** `PromotionService` (`khuyen-mai`: danh sách / thêm / sửa / xóa), `ProductService` (danh sách món cho ô "Món áp dụng").
- **Dùng chung:** `CrudActions`, `SortHeader`, `EmptyRow`, `RefreshButton`, `Modal`, `SearchText`, `SoGon`.

---

## 6.1. Luật nghiệp vụ (chủ quán Q2, P2, P11, P12, P22)

- Khuyến mãi **chỉ theo ngày**, áp **cả ngày** trong khoảng ngày (đã bỏ giờ vàng 29/11). Lưu: ngày bắt đầu **00:00:00**, ngày kết thúc **23:59:59** — web gửi đúng như vậy, và từ 01/12 **backend tự chuẩn hóa** dù client gửi giờ nào (7.2, P22).
- **Mỗi ngày tối đa một khuyến mãi**: khoảng ngày chồng lên khuyến mãi khác → **409 `KHUYEN_MAI_TRUNG_NGAY`**, câu báo nêu mã + khoảng ngày bị trùng, hiện ngay dưới ô ngày (`dateError`). Khi Sửa, chỉ kiểm trùng nếu đổi ngày (P12).
- Món được chọn qua bảng nối `KhuyenMai_Mon` (`maTenMons`): một món nằm được trong nhiều khuyến mãi **khác ngày**. Giá sau giảm của món = khuyến mãi đang áp dụng hôm nay (`MonDto.khuyenMai`).
- Đơn đã đặt giữ giá lúc đặt; sửa / xóa khuyến mãi không đổi đơn cũ.

## 6.2. Bảng và bộ lọc

- Cột: Mã KM · Giảm giá · Bắt đầu · Kết thúc · Số món · Trạng thái. Sắp xếp theo mã / % / ngày. Tìm theo mã (không phân biệt dấu), lọc theo trạng thái.
- Trạng thái (`TrangThaiKhuyenMai.Of`): **Đang áp dụng** (lấy đúng `dangApDung` của backend) · **Chưa bắt đầu** · **Đã kết thúc**.
- Màn hẹp: ngày và số món gộp dưới mã; mã dài xuống dòng sau dấu `_` / `-` (`CodeParts` chèn `<wbr>`, 7.2).

## 6.3. Thêm / Sửa

- `Add` / `Edit` mở form `KhuyenMaiForm`: mã (3–20 ký tự chữ, số, `_`, `-`; lưu chữ hoa), % giảm (0,01–100), ngày bắt đầu, ngày kết thúc (`Validate`: kết thúc không trước bắt đầu), **Món áp dụng**.
- Ô **Món áp dụng** (`LoadProducts`): danh sách một cột nhóm theo danh mục, mỗi dòng ô tích + tên + giá, bấm cả dòng (`ToggleProduct`), đầu khung ghi số món đã chọn (4.8). Món ngừng bán đang gắn khuyến mãi được giữ lại khi lưu.
- `Save` → `POST khuyen-mai` / `PUT khuyen-mai/{id}`. Tải danh sách món lỗi → gửi `maTenMons = null` (giữ nguyên món đã gắn, không gỡ hết).

## 6.4. Xóa

- `AskDelete` → `Delete` → `DELETE khuyen-mai/{id}`: các dòng nối với món bị xóa theo, món về giá gốc.
- Khuyến mãi **đang áp dụng**: hộp xác nhận có khung cảnh báo vàng "n món về giá gốc ngay; đơn đã đặt giữ giá" (4.4).

## 6.5. Gọi thẳng API (kiểm thử)

| Gửi | Kết quả |
|---|---|
| `ngayBatDau` 09:30, `ngayKetThuc` 09:30 cùng ngày | 201, lưu 00:00:00 – 23:59:59 |
| Ngày kèm múi giờ (`Z`, `+07:00`) | đổi về giờ Việt Nam rồi mới lấy ngày |
| Ngày kết thúc trước ngày bắt đầu | 400 "Ngày kết thúc không được trước ngày bắt đầu" |
| Trùng ngày khuyến mãi khác | 409 `KHUYEN_MAI_TRUNG_NGAY` |
| Mã trùng (không phân biệt hoa thường) | 409 |

## 6.6. Tra nhanh theo tên hàm

| Việc | Hàm |
|---|---|
| Tải dữ liệu | `Load`, `LoadProducts` |
| Lọc, sắp xếp, phân trang | `Filter`, `ToggleSort`, `Move`, `RefreshAll` |
| Hộp thoại | `Add`, `Edit`, `ToggleProduct`, `AskDelete`, `Close` |
| Ghi dữ liệu | `Save`, `Delete` |
