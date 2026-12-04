# 6. Trang Khuyến mãi

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). **Cập nhật 04/12/2026** theo giao diện mới (bảng `RadzenDataGrid`, danh sách món là `list-group` của Bootstrap, nút Bootstrap + Bootstrap Icons, hỏi lại khi đóng form chưa lưu). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 6.6.

- **URL:** `/promotions` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện + logic:** `Pages/Promotions/Promotions.razor` (khối `@code` trong cùng file).
- **Model:** `Models/KhuyenMai.cs` (`KhuyenMai`, `KhuyenMaiRequest`, `KhuyenMaiForm` + `Validate`, `TrangThaiKhuyenMai`).
- **Service:** `PromotionService` (`khuyen-mai`: danh sách / thêm / sửa / xóa), `ProductService` (danh sách món cho ô "Món áp dụng").
- **Dùng chung:** `Components/CrudActions`, `Components/DataTable` (RadzenDataGrid), `Components/StatusBadge`, `Components/RefreshButton`, `Components/Modal`, `SearchText`, `SoGon`, `FormSnapshot`.

### Các nút trên trang

| Nút / ô | Thiết kế | Bấm thì chạy |
|---------|----------|--------------|
| Ô tìm, **Bộ lọc (n)**, Làm mới ⟳ | `input-group` + `bi-search`; `btn btn-outline-secondary filters-toggle` + `bi-funnel`; `Components/RefreshButton` | lọc ngay (`Filter`); mở / đóng lọc phụ; `RefreshAll` |
| Lọc trạng thái | `form-select` | `Filter` |
| **Thêm khuyến mãi** · **Sửa** · **Xóa** | `CrudActions` (`btn-primary` + `bi-plus-lg` · `btn-outline-secondary` + `bi-pencil-square` · `btn-outline-danger` + `bi-trash`); Sửa / Xóa khóa khi chưa chọn dòng | `Add`, `Edit`, `AskDelete` |
| Ô tích món trong "Món áp dụng" | `list-group-item` + `form-check-input`, bấm cả dòng | `ToggleProduct` |
| Nút cuối form | **Hủy** `btn-outline-secondary` (`CancelDialog`) · **Thêm / Lưu** `btn-primary` (khóa khi đang tải danh sách món) | `Save` |
| Nút cuối hộp Xóa | **Hủy** · **Xóa** `btn-danger` | `Delete` |

Hộp Thêm / Sửa dùng `StaticBackdrop` (bấm nền tối không đóng); nhập dở mà bấm Hủy / × / Esc → hỏi "Bỏ dữ liệu đang nhập?" (`FormChanged`; khi Sửa, ảnh chụp form lấy sau khi tải xong danh sách món — `SnapshotAfterLoad`). Ô % để trống / sai → câu lỗi tiếng Việt.

---

## 6.1. Luật nghiệp vụ (chủ quán Q2, P2, P11, P12, P22)

- Khuyến mãi **chỉ theo ngày**, áp **cả ngày** trong khoảng ngày (đã bỏ giờ vàng 29/11). Lưu: ngày bắt đầu **00:00:00**, ngày kết thúc **23:59:59** — web gửi đúng như vậy, và từ 01/12 **backend tự chuẩn hóa** dù client gửi giờ nào (7.2, P22).
- **Mỗi ngày tối đa một khuyến mãi**: khoảng ngày chồng lên khuyến mãi khác → **409 `KHUYEN_MAI_TRUNG_NGAY`**, câu báo nêu mã + khoảng ngày bị trùng, hiện ngay dưới ô ngày (`dateError`). Khi Sửa, chỉ kiểm trùng nếu đổi ngày (P12).
- Món được chọn qua bảng nối `KhuyenMai_Mon` (`maTenMons`): một món nằm được trong nhiều khuyến mãi **khác ngày**. Giá sau giảm của món = khuyến mãi đang áp dụng hôm nay (`MonDto.khuyenMai`).
- Đơn đã đặt giữ giá lúc đặt; sửa / xóa khuyến mãi không đổi đơn cũ.

## 6.2. Bảng và bộ lọc

- Cột: Mã KM · Giảm giá · Bắt đầu · Kết thúc · Số món · Trạng thái. Bấm tiêu đề cột để sắp xếp theo mã / % / ngày (Radzen). Tìm theo mã (không phân biệt dấu), lọc theo trạng thái.
- Trạng thái (`TrangThaiKhuyenMai.Of`, nhãn `StatusBadge`): **Đang áp dụng** (lấy đúng `dangApDung` của backend) · **Chưa bắt đầu** · **Đã kết thúc**.
- Điện thoại (≤ 700px, `Narrow`): ẩn cột Bắt đầu và Số món, cột Giảm giá ghi "%", ngày kết thúc dạng `dd/MM/yy`; mã dài xuống dòng sau dấu `_` / `-` (`CodeParts` chèn `<wbr>`, 7.2).

## 6.3. Thêm / Sửa

- `Add` / `Edit` mở form `KhuyenMaiForm`: mã (3–20 ký tự chữ, số, `_`, `-`; lưu chữ hoa), % giảm (0,01–100), ngày bắt đầu, ngày kết thúc (`Validate`: kết thúc không trước bắt đầu), **Món áp dụng**.
- Ô **Món áp dụng** (`LoadProducts`): `list-group` của Bootstrap, một cột nhóm theo danh mục (dòng tiêu đề nhóm ghi số đã chọn / số món), mỗi dòng ô tích + tên + giá (`PriceRange`), bấm cả dòng (`ToggleProduct`), đầu khung ghi "Đã chọn n / m món" (4.8). Món ngừng bán đang gắn khuyến mãi được giữ lại khi lưu.
- Ngày trùng khuyến mãi khác → lỗi đỏ `invalid-feedback` ngay dưới 2 ô ngày (`dateError`); đổi ngày thì lỗi tự xóa (`ClearDateError`).
- `Save` → `POST khuyen-mai` / `PUT khuyen-mai/{id}`. Tải danh sách món lỗi → gửi `maTenMons = null` (giữ nguyên món đã gắn, không gỡ hết).

## 6.4. Xóa

- `AskDelete` → `Delete` → `DELETE khuyen-mai/{id}`: các dòng nối với món bị xóa theo, món về giá gốc.
- Khuyến mãi **đang áp dụng** có món: hộp xác nhận ghi thêm "Khuyến mãi đang áp dụng: n món của khuyến mãi về giá gốc ngay sau khi xóa. Đơn đã đặt giữ nguyên giá." (chữ thường, không khung màu — giao diện phẳng 02/12/2026).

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
| Lọc, phân trang | `Filter`, `RefreshAll` (sắp xếp, phân trang do `RadzenDataGrid` làm) |
| Hộp thoại | `Add`, `Edit`, `ToggleProduct`, `AskDelete`, `CancelDialog`, `Close`, `FormChanged`, `SnapshotAfterLoad` |
| Ghi dữ liệu | `Save`, `Delete` |
