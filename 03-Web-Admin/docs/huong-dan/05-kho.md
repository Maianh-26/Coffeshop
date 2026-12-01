# 5. Trang Kho nguyên liệu (Nguyên liệu · Lịch sử kho)

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 5.7.

- **URL:** `/inventory` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện:** `Pages/Inventory/Inventory.razor` · **Logic:** `Pages/Inventory/Inventory.razor.cs` (`partial class Inventory`).
- **Model:** `Models/Kho.cs` (`NguyenLieu`, `LichSuKho`, `NguyenLieuForm`, `GiaoDichKhoForm`, request DTO, `TinhTrangKho`, `LocSuDung`, `LoaiGiaoDichKho`).
- **Service:** `InventoryService` — `nguyen-lieu` (danh sách / thêm / sửa / xóa), `nguyen-lieu/{id}/nhap-kho` và `/xuat-huy`, `lich-su-kho` (có phân trang).
- **Dùng chung:** `CrudActions`, `SortHeader`, `EmptyRow`, `RefreshButton`, `Modal`, `Utilities/DatePresets`, `SearchText`, `SoGon`.

---

## 5.1. Hai tab

`transactionTab = false` → **Nguyên liệu**, `true` → **Lịch sử kho** (`SwitchTab`). Mỗi tab có bộ lọc riêng; nút Làm mới (`RefreshAll`) bỏ mọi bộ lọc của tab đang xem, về trang 1 và tải lại.

| Tab | Bộ lọc | Bảng |
|---|---|---|
| Nguyên liệu | Tìm theo tên / mã (không phân biệt dấu), Trạng thái sử dụng (`LocSuDung`), Tình trạng tồn (`TinhTrangKho`) | Mã NL · Tên · Tồn kho · Mức cảnh báo · Tình trạng. Sắp xếp theo mã / tồn. 10 dòng / trang, lọc ở trình duyệt |
| Lịch sử kho | Thời gian (`DatePresets`, mặc định Hôm nay; "Chọn khoảng ngày…" chỉ lọc khi bấm Áp dụng), nguyên liệu, loại giao dịch | Mã · Thời gian · Nguyên liệu · Loại · Thay đổi · Đơn hàng · Ghi chú. Phân trang ở máy chủ (`GetHistoryAsync`) |

Nguyên liệu ngừng sử dụng **không bị ẩn** (quyết định chủ quán). Màn hẹp: cột phụ gộp thành dòng nhỏ `.stock-sub` dưới tên; ghi chú dài xuống dòng (7.1).

## 5.2. Tình trạng tồn và cảnh báo cần nhập

- `TinhTrangKho.Of`: **Đủ dùng** · **Sắp hết** (tồn ≤ mức cảnh báo) · **Hết hàng** (tồn ≤ 0) · **Ngừng sử dụng**. Tồn âm (dữ liệu cũ) có thêm chữ đỏ "Tồn âm…".
- Khung "Cần nhập thêm n nguyên liệu" (vàng / đỏ) liệt kê từng nguyên liệu hết / sắp hết; "Lọc danh sách" (`ShowNeedRestock`) lọc đúng các nguyên liệu đó và đưa focus vào bảng.
- Sau khi thu tiền ở trang Đơn hàng **không** còn khung cảnh báo kho (chủ quán P19, 01/12) — xem sắp hết ở đây.

## 5.3. Thêm / Sửa nguyên liệu

- `Add` / `Edit` mở hộp `dialog = "ingredient"`, sửa một `NguyenLieuForm` riêng; `SaveIngredient` gửi `POST nguyen-lieu` hoặc `PATCH nguyen-lieu/{id}`.
- Thêm: tên, đơn vị, **tồn ban đầu** (backend ghi dòng lịch sử "Tồn kho ban đầu"), mức cảnh báo. Sửa: không sửa được tồn (tồn chỉ đổi qua nhập kho / xuất hủy), có ô **Trạng thái** (Đang sử dụng / Ngừng sử dụng).
- Ngừng sử dụng nguyên liệu còn trong công thức của món / topping đang bán → backend **409**, câu báo liệt kê món – size / topping cần sửa công thức trước (P7).

## 5.4. Xóa

- Xóa mềm: `DELETE nguyen-lieu/{id}` → nguyên liệu chuyển sang Ngừng sử dụng, dòng vẫn hiện để tra lịch sử.
- Đã ngừng sử dụng → nút Xóa khóa ("chọn Sửa để dùng lại").
- Bị chặn (409, như 5.3) → câu lỗi hiện trong hộp và **nút Xóa khóa lại** (`deleteBlocked`) — bấm lại chỉ ra cùng lỗi; lỗi mạng thì vẫn bấm lại được (7.1).

## 5.5. Nhập kho / Xuất hủy

- Nút **Nhập / xuất hủy** (`Transact`) bấm được ngay; đang chọn một nguyên liệu đang dùng thì điền sẵn.
- Phiếu: loại (`NhapHang` / `XuatHuy`), nguyên liệu (chỉ nguyên liệu đang dùng, kèm tồn hiện tại), số lượng, ghi chú ≤ 255 ký tự → `SaveTransaction` gọi `TransactAsync`.
- Xuất hủy quá tồn → backend **422** "Chỉ còn … không thể xuất hủy …" (trừ tồn có điều kiện, hai máy bấm cùng lúc không làm âm — 3.1).
- Lưu lỗi: hộp vẫn mở, focus được đưa về trong hộp (`Modal` theo dõi `Busy`, 7.1) nên Escape đóng được.

## 5.6. Lịch sử kho

| Loại (`LoaiGiaoDichKho`) | Khi nào |
|---|---|
| Nhập hàng | Phiếu nhập; tồn ban đầu khi thêm nguyên liệu |
| Xuất hủy | Phiếu xuất hủy |
| Tiêu hao theo đơn | Đơn bấm **Đang chuẩn bị** (trừ kho lúc bắt đầu pha — Q3) |
| Hoàn kho do hủy đơn | Hủy đơn Chờ phục vụ đã bị trừ kho theo luật cũ (Q4, P14) |

Đối soát: `tests/du-lieu-mau/doi-soat-kho.sql` — tồn mỗi nguyên liệu phải bằng tổng lịch sử kho (dòng cuối "KHỚP").

## 5.7. Tra nhanh theo tên hàm

| Việc | Hàm |
|---|---|
| Tải dữ liệu, đổi tab | `Load`, `LoadHistory`, `RunLoad`, `SwitchTab` |
| Lọc, sắp xếp, phân trang | `ApplyIngredientFilter`, `ApplyHistoryFilter`, `OnDatePresetChanged`, `ApplyCustomRange`, `ToggleSort`, `Move`, `RefreshAll` |
| Hộp thoại | `Add`, `Edit`, `Transact`, `AskDelete`, `Close` |
| Ghi dữ liệu | `Save` (khung chung: khóa nút, báo lỗi, tải lại), `SaveIngredient`, `SaveTransaction`, `Delete` |
