# 5. Trang Kho nguyên liệu (Nguyên liệu · Lịch sử kho)

← [Mục lục](README.md)

> **Viết 01/12/2026 (Module 7 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). **Cập nhật 04/12/2026** theo giao diện mới (tab `nav-tabs`, bảng `RadzenDataGrid`, khung cảnh báo `alert-warning`, nút Bootstrap + Bootstrap Icons, hỏi lại khi đóng form chưa lưu). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 5.7.

- **URL:** `/inventory` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện:** `Pages/Inventory/Inventory.razor` · **Logic:** `Pages/Inventory/Inventory.razor.cs` (`partial class Inventory`).
- **Model:** `Models/Kho.cs` (`NguyenLieu`, `LoNguyenLieu`, `LichSuKho`, `NguyenLieuForm`, `GiaoDichKhoForm`, `NhapKhoRequest` / `XuatHuyRequest`, `TinhTrangKho`, `TinhTrangHan`, `LocSuDung`, `LoaiGiaoDichKho`).
- **Service:** `InventoryService` — `nguyen-lieu` (danh sách / thêm / sửa / xóa), `nguyen-lieu/{id}/lo` (`GetLotsAsync`), `nguyen-lieu/{id}/nhap-kho` (`ImportAsync`) và `/xuat-huy` (`DisposeLotAsync`), `lich-su-kho` (có phân trang).
- **Dùng chung:** `Components/CrudActions`, `Components/DataTable` (RadzenDataGrid), `Components/StatusBadge`, `Components/RefreshButton`, `Components/Modal`, `Utilities/DatePresets`, `SearchText`, `SoGon`, `FormSnapshot`.

---

## 5.1. Hai tab

`transactionTab = false` → **Nguyên liệu**, `true` → **Lịch sử kho** (`SwitchTab`). Mỗi tab có bộ lọc riêng; nút Làm mới (`RefreshAll`) bỏ mọi bộ lọc của tab đang xem, về trang 1 và tải lại.

| Tab | Bộ lọc | Bảng |
|---|---|---|
| Nguyên liệu | Tìm theo tên / mã (không phân biệt dấu), Trạng thái sử dụng (`LocSuDung`), Tình trạng tồn (`TinhTrangKho`) | Mã NL · Tên · Trong kho · Ngày hết hạn · Mức cảnh báo · Tình trạng (Đủ dùng / Sắp hết / Hết hàng tính theo phần **dùng được** = Trong kho − hàng quá hạn). Bấm tiêu đề cột để sắp xếp (Radzen). 10 dòng / trang, lọc ở trình duyệt |
| Lịch sử kho | Thời gian (`DatePresets`, mặc định Hôm nay; "Chọn khoảng ngày…" chỉ lọc khi bấm Áp dụng), nguyên liệu, loại giao dịch | Mã · Thời gian · Nguyên liệu · Loại · Thay đổi · Đơn hàng · Ghi chú. Chỉ xem (không chọn dòng). Phân trang ở máy chủ: `DataTable` có `Count` + `LoadData="OnHistoryPage"` → `GetHistoryAsync` |

### Các nút trên trang

| Nút / ô | Thiết kế | Bấm thì chạy (`Inventory.razor.cs`) |
|---------|----------|--------------------------------------|
| Tab **Nguyên liệu · Lịch sử kho** | `nav nav-tabs` + `button.nav-link` | `SwitchTab` |
| Ô tìm, **Bộ lọc (n)**, Làm mới ⟳ | `input-group` + `bi-search`; `btn btn-outline-secondary filters-toggle` + `bi-funnel`; `Components/RefreshButton` | lọc ngay; mở / đóng lọc phụ; `RefreshAll` |
| Ô lọc | `form-select filter-half`; khoảng ngày = 2 ô `type="date"` + nút **Áp dụng** `btn btn-outline-secondary` | `ApplyIngredientFilter`, `ApplyHistoryFilter`, `OnDatePresetChanged`, `ApplyCustomRange` |
| **Thêm nguyên liệu** · **Sửa** · **Xóa** | `CrudActions` (`btn-primary` + `bi-plus-lg` · `btn-outline-secondary` + `bi-pencil-square` · `btn-outline-danger` + `bi-trash`). Nguyên liệu đã ngừng: Xóa khóa, dòng chữ "Không xóa được: Đã ngừng sử dụng — chọn Sửa để dùng lại" | `Add`, `Edit`, `AskDelete` |
| **Nhập / xuất hủy** | `btn btn-outline-secondary` + `bi-box-seam` (nằm trong thanh `CrudActions`) | `Transact` |
| **Lô hàng** | `btn btn-outline-secondary` + `bi-stack` (cuối thanh `CrudActions`, cần chọn một nguyên liệu) — hộp chỉ xem các lô còn hàng | `ShowLots` |
| **Lọc danh sách** (trong khung cảnh báo) | `btn btn-link` | `ShowNeedRestock` |
| Nút cuối hộp | **Hủy** `btn-outline-secondary` (`CancelDialog`) · **Thêm / Lưu / Lưu phiếu** `btn-primary` (submit) · hộp Xóa: **Xóa** `btn-danger` | `SaveIngredient`, `SaveTransaction`, `Delete` |

Hộp có form (nguyên liệu, phiếu kho) dùng `StaticBackdrop` (bấm nền tối không đóng), nhập dở mà bấm Hủy / × / Esc → hỏi "Bỏ dữ liệu đang nhập?" (`FormChanged`). Ô số để trống / sai → câu lỗi tiếng Việt.

Nguyên liệu ngừng sử dụng **không bị ẩn** (quyết định chủ quán). Điện thoại (≤ 700px, `Narrow`): ẩn cột phụ (Mã NL, Mức cảnh báo, …); mọi cột tự xuống dòng (`WhiteSpace.Wrap`), ghi chú dài không tràn. Bảng trống vì đang lọc → có link **Bỏ lọc** (`ShowClear` + `OnClear="RefreshAll"`). Cột số căn phải; tình trạng là nhãn `StatusBadge`.

## 5.2. Tình trạng tồn và cảnh báo cần nhập

- `TinhTrangKho.Of`: **Đủ dùng** · **Sắp hết** (tồn ≤ mức cảnh báo) · **Hết hàng** (tồn ≤ 0) · **Ngừng sử dụng**. Tồn âm (dữ liệu cũ) có thêm chữ đỏ "Tồn âm…".
- Khung "Cần nhập thêm n nguyên liệu" (`alert alert-warning` của Bootstrap) liệt kê từng nguyên liệu hết / sắp hết; "Lọc danh sách" (`ShowNeedRestock`) lọc đúng các nguyên liệu đó và đưa focus vào bảng.
- Sau khi thu tiền ở trang Đơn hàng **không** còn khung cảnh báo kho (chủ quán P19, 01/12) — xem sắp hết ở đây.

## 5.3. Thêm / Sửa nguyên liệu

- `Add` / `Edit` mở hộp `dialog = "ingredient"`, sửa một `NguyenLieuForm` riêng; `SaveIngredient` gửi `POST nguyen-lieu` hoặc `PATCH nguyen-lieu/{id}`.
- **Loại hàng** (`LoaiHangKho`, 07/12/2026 — cột + bộ lọc "Loại hàng" trên bảng): **Nguyên liệu pha chế** (gam, ml, quả… — dùng trong công thức đồ uống và định lượng topping; không được dùng đơn vị "phần") · **Hàng bán sẵn** (bánh — đếm theo cái, gắn cho món bán sẵn). Đổi loại của hàng đang nằm trong công thức → backend 409.
- Thêm: tên, **loại hàng \*** (phải chọn), đơn vị, **tồn ban đầu** và **hạn sử dụng** (ô hạn luôn hiện: tồn ban đầu > 0 thì bắt buộc — thành lô đầu tiên, backend ghi dòng lịch sử "Tồn kho ban đầu"; tồn ban đầu = 0 thì để trống, hạn nhập ở lần Nhập kho đầu tiên), mức cảnh báo. Sửa: không sửa được tồn (tồn chỉ đổi qua nhập kho / xuất hủy), có ô **Loại hàng** và **Trạng thái** (Đang sử dụng / Ngừng sử dụng).
- Bốn thao tác khác nhau: **Thêm** = tạo mặt hàng mới trong danh mục kho (kèm lô đầu nếu có hàng sẵn); **Nhập kho** = thêm một lô mới (số lượng + hạn) cho mặt hàng đã có; **Xuất hủy** = bỏ một phần của một lô (hỏng, hết hạn — bắt buộc lý do); **Xóa** = bỏ mặt hàng khỏi danh sách (chỉ khi đã hết hàng — còn hàng thì xuất hủy hết trước; lịch sử kho giữ nguyên).
- Ngừng sử dụng nguyên liệu còn trong công thức của món / topping đang bán → backend **409**, câu báo liệt kê món – size / topping cần sửa công thức trước (P7).

## 5.4. Xóa

- Xóa mềm: `DELETE nguyen-lieu/{id}` → nguyên liệu chuyển sang Ngừng sử dụng, dòng vẫn hiện để tra lịch sử.
- Đã ngừng sử dụng → nút Xóa khóa ("chọn Sửa để dùng lại").
- Bị chặn (409, như 5.3) → câu lỗi hiện trong hộp và **nút Xóa khóa lại** (`deleteBlocked`) — bấm lại chỉ ra cùng lỗi; lỗi mạng thì vẫn bấm lại được (7.1).

## 5.5. Nhập kho / Xuất hủy

- Nút **Nhập / xuất hủy** (`Transact`) bấm được ngay; đang chọn một nguyên liệu đang dùng thì điền sẵn.
- **Quản lý theo lô** (chủ quán chốt 06/12/2026, phương án A trong `docs/ke-hoach-sua-loi-06-12.md`): mỗi lần nhập = **một lô** có hạn sử dụng; Trong kho = tổng còn lại của các lô. Khi bắt đầu pha, backend trừ **lô hạn sớm nhất trước** (lô chưa có hạn — hàng có từ trước khi quản lý theo lô, điền hạn cho nó trong form Sửa — được trừ trước tiên) và **bỏ qua lô đã quá hạn**; đặt món cũng chỉ tính lô còn hạn. Lô quá hạn vẫn nằm trong kho cho tới khi xuất hủy (xuất hủy được cả khi nguyên liệu đã ngừng sử dụng).
- Phiếu: loại (`NhapHang` / `XuatHuy`), nguyên liệu (chỉ nguyên liệu đang dùng, kèm tồn hiện tại), rồi:
  - **Nhập hàng**: số lượng, **Hạn sử dụng \*** (`InputDate`, không trước hôm nay), ghi chú tùy chọn → `ImportAsync`.
  - **Xuất hủy**: ô **Lô \*** (tải `GetLotsAsync` khi đổi loại / nguyên liệu — `TransactionTargetChanged`; chữ mỗi lô "Lô #12 · HSD 08/12/2026 · còn 500 gram (Hết hạn)"), số lượng, **Lý do \*** (bắt buộc) → `DisposeLotAsync`.
  - Kiểm tra trên form: `GiaoDichKhoForm.Validate` (test `LoHangTests`); backend kiểm lại.
- Xuất hủy quá số còn của lô → backend **422** "Lô #… chỉ còn … không thể xuất hủy …" (trừ có điều kiện, hai máy bấm cùng lúc không làm âm). Nguyên liệu đã ngừng sử dụng → backend **409** (trước đây chỉ web chặn).
- Bảng nguyên liệu: nhãn thứ hai ở cột Tình trạng (không có cột hạn riêng — bảng bị bóp chữ ở máy tính bảng; xem hạn từng lô ở nút **Lô hàng**): **Có hàng quá hạn** (đỏ) / **Sắp hết hạn** (vàng, còn ≤ 3 ngày) — `TinhTrangHan`.
- Hộp **Lô hàng**: bảng Lô · Ngày nhập · Hạn sử dụng · Còn lại · Tình trạng, theo đúng thứ tự trừ kho.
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
| Lọc, phân trang | `ApplyIngredientFilter`, `ApplyHistoryFilter`, `OnDatePresetChanged`, `ApplyCustomRange`, `ResetPage`, `OnHistoryPage`, `RefreshAll` (sắp xếp do `RadzenDataGrid` làm) |
| Hộp thoại | `Add`, `Edit`, `Transact`, `AskDelete`, `CancelDialog`, `Close`, `FormChanged` |
| Ghi dữ liệu | `Save` (khung chung: khóa nút, báo lỗi, tải lại), `SaveIngredient`, `SaveTransaction`, `Delete` |
