# 3. Trang Đơn hàng

← [Mục lục](README.md)

> **Viết lại 01/12/2026** theo code sau Module 5 (5B tách trang, 5C sửa nghiệp vụ). **Cập nhật 04/12/2026** theo giao diện mới: nút / ô / hộp thoại dùng lớp Bootstrap 5.1, biểu tượng Bootstrap Icons, bảng là `RadzenDataGrid`, nhãn trạng thái là `RadzenBadge`; thêm thông báo đơn mới ở mọi trang, sửa số lượng ngay tại dòng món, form đơn đổi theo kiểu món, nút In hóa đơn chỉ mở hộp xem. Tài liệu chủ yếu ghi **tên hàm / tên component** — tìm bằng Ctrl+Shift+F. Bản báo cáo có số dòng từng nút: [bao-cao-chi-tiet-trang-don-hang.md](bao-cao-chi-tiet-trang-don-hang.md).

- **URL:** `/orders` · **Quyền:** cả **Quản lý** và **Nhân viên** (chỉ cần đăng nhập — `[Authorize]` chung trong `Pages/_Imports.razor`). Nhân viên đăng nhập xong vào thẳng đây (`Utilities/Roles.cs` → `HomeUrl`).
- **Dữ liệu:** backend thật qua `Services/OrderService.cs` → các route `api/v1/don-hang/...`. **Model:** `Models/DonHang.cs` (`DonHang`, `ChiTietDon`, `DatMonRequest`, `ThanhToanResponse`…) cùng các lớp hằng `TrangThaiDon`, `TrangThaiPhucVus`, `PhuongThucThanhToans`.
- **Thư mục `Pages/Orders/`** (tách ở việc 5B.2) — trang giữ danh sách, bộ lọc, đơn đang chọn; mỗi component làm một việc:

| File | Việc |
|------|------|
| `Orders.razor` + `Orders.razor.cs` | Trang: tải danh sách (`LoadOrders`), nhận đơn trực tiếp + tự làm mới dự phòng (`OnBell`, `OnRefreshTick`, `AutoRefresh`), chọn đơn (`SelectOrder`), dò đơn mới (`CheckNewOrders`) / đơn treo (`CheckStalePending`), xử lý 409 một chỗ (`OnConflict`), mở / đóng các hộp thoại |
| `OrderFilters.cs`, `OrderFilterBar.razor` | Bộ lọc (tìm số, thời gian, trạng thái phục vụ, thanh toán, sắp xếp) và thanh lọc |
| `OrderTable.razor` | Bảng đơn, sắp xếp theo mã / tổng tiền, phân trang 20 đơn |
| `NewOrderBanner.razor`, `StaleOrdersBanner.razor` | Thanh vàng "đơn mới từ Tablet", thanh vàng "đơn treo" (cả hai `alert alert-warning`) |
| `OrderSummary.razor` | Phần món đã đặt, topping, ghi chú, tổng tiền trong khung chi tiết |
| `ServingPanel.razor` | Số nhận món + 3 bước phục vụ (Chờ phục vụ → Đang chuẩn bị → Đã phục vụ) |
| `PaymentBox.razor`, `PayConfirmModal.razor` | Khối chọn hình thức thu tiền + hộp hỏi lại trước khi ghi thu tiền |
| `OrderFormModal.razor` | Hộp Tạo đơn tại quầy / Sửa đơn |
| `CancelOrderModal.razor` | Hộp Hủy đơn (chỉ Quản lý) |
| `OrderReceipt.razor` | Mẫu hóa đơn K80 / K58 (ẩn) và hộp xem hóa đơn (`appHelpers.buildReceiptFrame`) — không in ra máy in |
| `ActionResult.razor` | Dòng kết quả thao tác (bản sao ở đầu khung chi tiết chỉ hiện khi nói về đơn đang xem — 7.3) |
| `Services/OrderRealtime.cs` | Kết nối SignalR tới `hubs/don-hang` (trang tạo khi mở, hủy khi rời trang; tự nối lại mãi) |
| `Components/NewOrderNotice.razor` + `Services/UnseenTabletOrders.cs` | Báo đơn mới từ Tablet khi đang ở **trang khác** trang Đơn hàng (đặt trong `MainLayout`, 04/12/2026) — mục 3.4 |

Các component **gọi API thì tự gọi** (`ServingPanel`, `PayConfirmModal`, `OrderFormModal`, `CancelOrderModal`) với `PageToken` của trang, rồi báo về trang qua `EventCallback` (`OnChanged`, `OnPaid`, `OnSaved`, `OnCancelled`, `OnConflict`). Các component còn lại chỉ vẽ.

---

## 3.1. Luật nghiệp vụ (chủ quán chốt 28–30/11/2026)

Đơn có **hai trạng thái độc lập**:
- **Thanh toán** (`TrangThaiDon`): Chưa thu `PENDING` → Đã thu `PAID`, hoặc Đã hủy `CANCELLED`.
- **Phục vụ** (`TrangThaiPhucVus`): Chờ phục vụ `WAITING` → Đang chuẩn bị `PREPARING` → Đã phục vụ `SERVED` (không bỏ bước, không lùi).

| Luật | Ở web | Ở backend |
|------|-------|-----------|
| **Kho trừ lúc bấm "Bắt đầu chuẩn bị"** (Q3) | Thiếu nguyên liệu → khung đỏ liệt kê "Tên: cần a, còn b" dưới nút | `sp_BatDauPhaVaTruKho`; thiếu → 422 `HET_NGUYEN_LIEU`; tồn không bao giờ âm (`CHECK`) |
| **Thu tiền không trừ kho**, chỉ ghi một lần (5C.1) | Hộp hỏi lại trước khi ghi (Q6) | `sp_ThanhToan` đổi PAID có điều kiện; lần thứ hai → 409 |
| **Phải thu tiền trước khi "Đã phục vụ"** (Q5) | Nút khóa + dòng hướng dẫn thứ tự dưới khối phục vụ (7.3) | 409 |
| **Đơn đã phục vụ không hủy được** (Q5) | Nút Hủy đơn khóa | 409 |
| **Chỉ sửa đơn chưa thu và Chờ phục vụ** (P15) | Nút Sửa đơn khóa, lý do hiện thành dòng chữ dưới nhóm nút (`ActionBlockedReason`, 7.3) | 409 |
| Hủy đơn Chờ phục vụ đã bị trừ kho theo luật cũ → **tự trả kho** (Q4, P14) | Hộp hủy giải thích ảnh hưởng kho theo từng trường hợp | Lịch sử kho loại "Hoàn kho do hủy đơn" |
| Hủy đơn đã thu → đánh dấu **hoàn tiền** | Khung đỏ trong hộp hủy | `DaHoanTien`, `GioHoanTien` |
| Đơn khách chưa chọn hình thức → lưu **trống** (5C.10) | Khối thu tiền gợi ý Tiền mặt | `PhuongThucThanhToan = null` |
| **Hủy đơn chỉ Quản lý** | Nút chỉ hiện với Quản lý | 403 với Nhân viên |

### 3.1a. Thứ tự bấm các nút của khung chi tiết (phân tích 01/12/2026, việc 7.3)

**Thứ tự đúng:** *thu tiền* và *bắt đầu chuẩn bị* làm **trước sau đều được**; **phải thu tiền xong** mới bấm *Xác nhận đã phục vụ*.
Hai thứ tự hợp lệ: **thu → pha → phục vụ** (khách trả trước) và **pha → thu → phục vụ** (pha trước, thu khi đưa món).
**Không có "thu tiền sau khi phục vụ"**: đơn Đã phục vụ luôn đã thu (backend chặn phục vụ khi chưa thu — Q5). Giao diện ghi rõ ngay dưới
khối phục vụ của đơn chưa thu: Chờ phục vụ → "Thu tiền trước hay sau khi bắt đầu chuẩn bị đều được; phải thu tiền xong mới xác nhận
đã phục vụ."; Đang chuẩn bị → "Thu tiền trước khi xác nhận đã phục vụ." (nút Đã phục vụ khóa, `aria-describedby` trỏ vào dòng này).

**Bảng trạng thái** (thanh toán × phục vụ). Ô "—" là tổ hợp không thể có với luật hiện tại.

| Thanh toán \ Phục vụ | Chờ phục vụ `WAITING` | Đang chuẩn bị `PREPARING` | Đã phục vụ `SERVED` |
|---|---|---|---|
| **Chưa thu `PENDING`** | **Bật:** Thu tiền, Bắt đầu chuẩn bị (chưa có số → hỏi lại), Lưu / Đổi số, Sửa đơn, Hủy đơn (QL), In. **Kho:** chưa trừ | **Bật:** Thu tiền, Đổi số, Hủy đơn (QL), In. **Khóa:** Đã phục vụ (chưa thu → 409), Sửa đơn (đã pha → 409). **Kho:** đã trừ lúc bắt đầu pha | — (phục vụ đòi đã thu). Dữ liệu cũ trước 30/11 nếu còn: khối Thu tiền vẫn hiện, thu được; kho đã trừ bù bằng script P13 |
| **Đã thu `PAID`** | **Bật:** Bắt đầu chuẩn bị, Lưu / Đổi số, Hủy đơn (QL → cờ hoàn tiền), In. **Khóa:** Sửa đơn (đã thu → 409). Thu tiền không còn (thu lại → 409). **Kho:** chưa trừ (đơn trừ theo luật cũ thì hủy sẽ tự trả kho) | **Bật:** Xác nhận đã phục vụ, Đổi số, Hủy đơn (QL → hoàn tiền, kho **không** trả), In. **Khóa:** Sửa đơn. **Kho:** đã trừ | **Chỉ còn:** In hóa đơn. **Khóa:** Hủy đơn (409 "Đơn đã phục vụ, không hủy được"), Sửa đơn, số nhận món chỉ xem (đổi → 409), không lùi bước (409) |
| **Đã hủy `CANCELLED`** | **Chỉ xem.** Khóa: In, Sửa, Hủy; không có khối thu tiền, khối phục vụ chỉ còn số nhận món (chỉ xem) (backend: thu, pha, đổi số → 409). Có cờ hoàn tiền nếu hủy sau khi thu. **Kho:** không đổi | **Chỉ xem**, như cột bên. **Kho:** giữ phần đã trừ (đã tiêu hao) | — (đơn đã phục vụ không hủy được) |

"Hủy đơn (QL)": chỉ Quản lý thấy nút; Nhân viên gọi API → 403. Lý do khóa Sửa / Hủy hiện thành dòng chữ dưới nhóm nút (`ActionBlockedReason`).

**Đã thử bằng backend thật (01/12, đơn #152–#165, món Bạc xỉu M):**

| Thứ tự bấm | Kết quả |
|---|---|
| thu → pha → phục vụ | 200 · 200 · 200; kho trừ đúng 1 lần lúc pha |
| pha → thu → phục vụ | 200 · 200 · 200; kho trừ lúc pha, thu không trừ thêm |
| pha → phục vụ khi chưa thu | 409 "Đơn chưa thu tiền: hãy thu tiền trước khi xác nhận đã phục vụ"; Sửa → 409; Hủy → 200, kho giữ phần đã trừ |
| Chờ → phục vụ (bỏ bước) | 409 "Đơn chưa bắt đầu chuẩn bị…"; Sửa, đổi số vẫn 200 |
| thu (chờ) → Sửa / Hủy | Sửa 409; Nhân viên hủy 403; Quản lý hủy 200 + hoàn tiền, kho không đổi; sau đó thu / pha / đổi số đều 409 |
| đã phục vụ → thu lại / hủy / đổi số / lùi bước | đều 409 |
| pha → thu → hủy | 200, hoàn tiền, kho không trả |

Không thấy chỗ nào chạy sai luật đã chốt (Q3–Q5, P15).

**Hai máy cùng thao tác một đơn:** backend cập nhật có điều kiện (`CapNhatCoDieuKien`) → chỉ một máy thắng, máy kia nhận 409. Web xử lý mọi 409 "đơn đổi ở máy khác" **một chỗ** — `Orders.OnConflict`: đóng hộp đang mở, hiện dòng đỏ "Đơn #N vừa được thay đổi ở máy khác…", tải lại đơn. Riêng số nhận món trùng thì báo ngay dưới ô số. Đã thử bằng `tests/du-lieu-mau/thu-dong-thoi.ps1` (5D.3, 5D.4).

---

## 3.2. Bố cục

```
┌──────────────── danh sách ─────────────────────┐┌──── khung chi tiết ──┐
│ [Đơn mới #40 từ Tablet… Xem ×]  (NewOrderBanner)││ Đơn hàng #40       × │
│ [Còn 3 đơn chưa thu từ trước hôm nay…] (Stale…) ││ OrderSummary         │
│ [Tìm số] [Thời gian▾] [Trạng thái▾] [TT▾] [↻]   ││ ServingPanel         │
│ [+ Tạo đơn tại quầy] [Sửa đơn] [Hủy đơn]        ││ PaymentBox (chưa thu)│
│ ActionResult (dòng kết quả thao tác)            ││ [In hóa đơn]         │
│ OrderTable — 20 đơn / trang                     ││                      │
└─────────────────────────────────────────────────┘└──────────────────────┘
```

- Khung chi tiết chỉ hiện khi đã chọn đơn. Màn ≤ 1000px: khung nằm **dưới** danh sách, bấm đơn thì trang tự cuộn xuống (`OnAfterRenderAsync` → JS `appHelpers.scrollIntoViewOnNarrow`). Đóng khung thì focus về đúng dòng vừa xem.
- Màu: vàng = đơn mới (thanh `alert-warning`, nhãn **Mới**) và chờ / chưa thu, xanh dương = đang chuẩn bị, xanh lá = đã phục vụ / đã thu, đỏ = hủy / hoàn tiền. Nhãn màu là `Components/StatusBadge` (`RadzenBadge`, `Shade.Lighter`); màu lấy từ `Tone` của model (`TrangThaiPhucVus.Tone`, `PhuongThucThanhToans.Tone`).
- Giao diện phẳng (chủ quán 02/12/2026): trong khung chi tiết các phần chỉ cách nhau bằng một đường kẻ mảnh (`.detail-section`), không khối nổi / tô màu; dòng đang chọn chỉ có nền xám nhạt; số nhận món là số in đậm. Nút **không có viền / quầng focus** khi bấm hoặc khi Tab (04/12/2026).

### 3.2a. Các nút trên trang — thiết kế và hàm xử lý

| Nút / ô | File | Thiết kế (lớp Bootstrap + biểu tượng) | Bấm thì chạy |
|---------|------|----------------------------------------|--------------|
| **Tạo đơn tại quầy** | `Orders.razor` | `btn btn-primary` (nâu) + `bi-plus-lg` | `OpenCreateOrder` |
| **Sửa đơn** | `Orders.razor` | `btn btn-outline-secondary` + `bi-pencil-square`; khóa khi chưa chọn đơn / `CoTheSua = false`, lý do hiện thành dòng chữ dưới nhóm nút | `OpenEditOrder` |
| **Hủy đơn** (chỉ Quản lý) | `Orders.razor` | `btn btn-outline-danger` + `bi-trash`; khóa khi `!CoTheHuy` | `OpenCancelOrder` |
| Chữ trạng thái kết nối + nút loa | `Orders.razor` | `small text-muted` + `btn btn-outline-secondary` (`bi-volume-up` / `bi-volume-mute`, `active` khi tắt tiếng) | `ToggleSound` |
| Ô tìm | `OrderFilterBar.razor` | `input-group` (biểu tượng `bi-search`) + `form-control` | `OnSearchInput` |
| **Bộ lọc (n)** (màn ≤ 1000px) | `OrderFilterBar.razor` | `btn btn-outline-secondary filters-toggle` + `bi-funnel` | mở / đóng hàng lọc phụ |
| Làm mới ⟳ | `OrderFilterBar.razor` → `Components/RefreshButton` | `btn btn-outline-secondary` + `bi-arrow-clockwise`, đang tải thì `spinner-border` | `RefreshAll` |
| Thời gian / Trạng thái / Thanh toán | `OrderFilterBar.razor` | `form-select`; khoảng ngày = 2 ô `form-control type="date"` + nút **Áp dụng** `btn btn-outline-secondary` | `OnDatePresetChanged`, `ApplyCustomRange`, `ApplyFilter` |
| Thanh vàng "Đơn mới…": **Xem**, × | `NewOrderBanner.razor` | `btn btn-outline-secondary btn-sm`, `btn-close` | `OpenFromBanner`, `HideNewBanner` |
| Thanh vàng: **Xem các đơn này** | `StaleOrdersBanner.razor` | `btn btn-outline-secondary btn-sm` | `ShowStalePending` |
| Bảng đơn (chọn dòng, sắp xếp, phân trang) | `OrderTable.razor` → `Components/DataTable` | `RadzenDataGrid`, 20 đơn / trang, phân trang ở máy chủ | `SelectOrder`, `OnTableRequest` |
| × đóng khung chi tiết | `Orders.razor` | `btn-close` | `CloseDetail` |
| **Lưu số / Đổi số** | `ServingPanel.razor` | ô số + `btn btn-outline-secondary` | `SavePickupNumber` |
| **Bắt đầu chuẩn bị** | `ServingPanel.razor` | `btn btn-outline-secondary` + `bi-cup-hot` | `SetServing(…Preparing)` |
| Hỏi lại khi chưa có số: **Nhập số nhận món** / **Vẫn bắt đầu (khách mang đi)** | `ServingPanel.razor` | 2 nút `btn btn-outline-secondary` | `FocusPickupInput` / `SetServing(…, confirmed: true)` |
| **Xác nhận đã phục vụ** | `ServingPanel.razor` | `btn btn-outline-secondary` + `bi-check-lg`; khóa khi chưa thu | `SetServing(…Served)` |
| Tiền mặt / Chuyển khoản | `PaymentBox.razor` | nhóm nút chọn `btn-group` + `btn-check` (radio) + `btn btn-outline-secondary` | chọn hình thức |
| **Xác nhận đã thu tiền** | `PaymentBox.razor` | `btn btn-success w-100` (xanh lá — chủ quán giữ màu này) | `OnPayRequested` → `OpenPayConfirm` |
| Hộp hỏi lại thu tiền: Đóng / **Đã thu tiền mặt** hoặc **Đã nhận chuyển khoản** | `PayConfirmModal.razor` | `btn btn-outline-secondary` / `btn btn-success` | `Close` / `Pay` |
| **In hóa đơn** | `Orders.razor` | `btn btn-outline-secondary w-100` + `bi-printer`; khóa với đơn đã hủy | gán `receiptOrderId` → `OrderReceipt` mở hộp xem |
| Hộp Hủy đơn: Đóng / **Xác nhận hủy đơn** | `CancelOrderModal.razor` | `btn btn-outline-secondary` / `btn btn-danger` (khóa khi chưa nhập lý do) | `RequestCloseAsync` / `Confirm` |
| Hộp Tạo / Sửa đơn | `OrderFormModal.razor` | xem mục 3.6 | |

---

## 3.3. Lọc, tìm, sắp xếp (`OrderFilters` + `OrderFilterBar`)

| Ô | Gửi lên máy chủ | Ghi chú |
|---|-----------------|---------|
| Tìm | `timKiem` | **Chỉ nhập số**: mã đơn bắt đầu bằng số đó, hoặc số nhận món bằng số đó. Chờ 350 ms sau phím cuối (`OnSearchInput` → `ReloadForSearch`) |
| Thời gian | `tuNgay`, `denNgay` | Hôm nay (mặc định) · 24 giờ · 7 ngày · 30 ngày · Chọn khoảng ngày (bấm Áp dụng) — dùng chung `DatePresets` với Tổng quan |
| Trạng thái | `trangThaiPhucVu` / đã hủy | Tất cả · Chờ phục vụ · Đang chuẩn bị · Đã phục vụ · Đã hủy |
| Thanh toán | `trangThai` | Tất cả · Chưa thu · Đã thu |
| Tiêu đề cột Mã / Tiền | `sapXep` (`maDonHang`, `-tongTien`…) | RadzenDataGrid báo về `OnTableRequest`; mặc định mới nhất trước |
| Nút ⟳ | — | `RefreshAll`: bỏ mọi lọc / tìm / sắp xếp và tải lại; đang lọc thì chữ gợi ý khi rê chuột đổi theo |

Lọc và phân trang làm **ở máy chủ** (`GET api/v1/don-hang`, trả `{ data, meta }`); trang chỉ giữ một trang 20 đơn.

---

## 3.4. Nhận đơn trực tiếp, đơn mới, đơn treo

> **Từ 01/12/2026 (Tuần 8, bản gọn):** backend rung "chuông" qua SignalR (`hubs/don-hang`) ngay sau mỗi lần lưu đơn; trang nghe chuông thì **tải lại qua REST** (dữ liệu vẫn đọc từ API, chuông chỉ báo "có đổi"). Không đổi CSDL, không có API mới. Bản đầy đủ (con trỏ `rowversion`, `GET don-hang/thay-doi`, khóa chống trùng) trong `docs/ke-hoach-dong-bo-thoi-gian-thuc.md` **không làm**.

| Thành phần | Hàm | Làm gì |
|------------|-----|--------|
| Kênh trực tiếp | `OrderRealtime`, `OnBell`, `OnLiveStateChanged` | Nối khi mở trang (token gửi qua `?access_token=`), tự nối lại mãi. Chuông `ReceiveNewOrder` / `OrderPaymentConfirmed` / `OrderUpdated` → tải lại ngay (đơn mới hiện **dưới 1 giây**, kể cả thay đổi do máy khác làm). Chữ trạng thái bên phải thanh nút: **Đang kết nối… → Nhận đơn trực tiếp**, mất kết nối thì **Đang nối lại…** |
| Làm mới dự phòng | `OnRefreshTick` (đồng hồ 3 giây), `AutoRefresh` | Luôn bật, không có nút tắt. Đang nối kênh trực tiếp: chỉ tải khi có chuông hoặc đã quá **30 giây** (bù chuông rơi); mất kết nối: tải **mỗi 3 giây** như trước. **Bỏ lượt** khi đang tải, đang mở hộp thoại, đang lưu / thu tiền / đổi bước, đang chờ ô tìm — chuông rơi vào lúc đó được tải ở lượt 3 giây kế tiếp |
| Đơn mới từ Tablet | `CheckNewOrders`, `AnnounceNewOrders` | Xem lại 30 đơn mới nhất; đơn mới (tạo không token, `MaNguoiDung = null`) → thanh vàng + nhãn **Mới** trên dòng + **thông báo nổi** (`toast` của Bootstrap, lớp `.order-toast`) giữa thanh tiêu đề 5 giây + **âm báo "tinh tinh"**. Bấm Xem trên thanh vàng → `OpenFromBanner` |
| Đơn mới khi đang ở **trang khác** (04/12/2026) | `Components/NewOrderNotice`, `Services/UnseenTabletOrders` | `NewOrderNotice` nằm trong `MainLayout`, chỉ tự nối SignalR khi **không** ở `/orders` (ở `/orders` trang tự nối — mỗi tab chỉ 1 kết nối). Đơn Tablet mới → thông báo nổi có nút **Xem** + × và âm báo (tôn trọng nút tắt tiếng). Thông báo **không tự ẩn**. Xem → mở `/orders?don=N` (trang Đơn hàng mở đúng đơn đó); × → chỉ ẩn thông báo. Mã đơn được giữ trong `UnseenTabletOrders` (Scoped); trang Đơn hàng mở lên gọi `TakeAll()` để các đơn này vẫn hiện thanh vàng + nhãn **Mới** |
| Âm báo | `ToggleSound`, `appHelpers.playNewOrderSound` | Nút loa cạnh chữ trạng thái: tắt / bật tiếng (nhớ theo **trình duyệt của máy đó**, dùng chung cho mọi tài khoản đăng nhập trên máy — phù hợp máy quầy). Chỉ tắt **tiếng**, không tắt việc nhận đơn. Trình duyệt chỉ cho phát âm sau lần bấm / chạm đầu tiên trên trang (mở trang bằng F5 thì bấm một chỗ bất kỳ trước) |
| Đơn treo | `CheckStalePending` (tối đa 60 giây / lần) | Đơn **chưa thu tạo trước hôm nay** → thanh vàng; "Xem các đơn này" → `ShowStalePending` lọc đúng các đơn đó |
| Rời trang | `DisposeAsync` | Hủy timer, `CancellationTokenSource` của trang và đóng kết nối trực tiếp |

Thử không cần tablet: gửi `POST api/v1/don-hang` **không kèm token** (Swagger `http://localhost:3000/docs`).

---

## 3.5. Khung chi tiết

**Số nhận món** (`ServingPanel` → `SavePickupNumber` → `PUT don-hang/{id}/so-nhan-mon`): số 1–50, gõ rồi Enter hoặc Lưu số; số đang được đơn chưa phục vụ khác giữ → lỗi dưới ô.

**Phục vụ** (`ServingPanel.SetServing` → `PUT don-hang/{id}/trang-thai-phuc-vu`):

| Nút | Hiện / bật khi | Kết quả |
|-----|----------------|---------|
| Bắt đầu chuẩn bị | Chờ phục vụ, chưa hủy | Đang chuẩn bị + **trừ kho**; thiếu nguyên liệu → danh sách thiếu (`ShortageReader`), đơn giữ nguyên |
| Xác nhận đã phục vụ | Đang chuẩn bị; **khóa** nếu chưa thu | Đã phục vụ |

**Thu tiền** (đơn chưa thu, chưa hủy): `PaymentBox` cho chọn Tiền mặt / Chuyển khoản (mặc định = lựa chọn của khách, chưa chọn → gợi ý Tiền mặt) → `OpenPayConfirm` mở `PayConfirmModal` ("Xác nhận đã thu X tiền mặt…?" / "Đã kiểm tra tài khoản nhận được X…?") → `POST don-hang/{id}/thanh-toan` → `OnPaid`: dòng kết quả. Không còn khung cảnh báo kho (chủ quán P19, 01/12 — thu tiền không trừ kho; API vẫn trả `canhBaoKho`, web bỏ qua). Không có ô "tiền khách đưa".

**In hóa đơn** (chủ quán 04/12/2026: **không làm phần in ra máy in** — bấm nút chỉ hiện thiết kế + nội dung hóa đơn, không mở hộp thoại máy in): `receiptOrderId` → `OrderReceipt` mở hộp "Hóa đơn đơn #N", JS `appHelpers.buildReceiptFrame` dựng hóa đơn đúng khổ giấy (`Receipt:PaperWidthMm` = 80 hoặc 58 trong `wwwroot/appsettings.json`) trong khung của hộp; đơn tự làm mới thì hóa đơn trong hộp dựng lại. Luôn tiêu đề **"HÓA ĐƠN THANH TOÁN"** (cả đơn chưa thu); bảng TÊN HÀNG | SL | Đ.GIÁ | T.TIỀN, món đánh số, topping thụt vào, ghi chú in nghiêng; T.CỘNG; tổng + số tiền bằng chữ (`DocSoTien`); hình thức chỉ in khi đã thu; không in tên nhân viên. Header / footer của trình duyệt tắt bằng `@page { margin: 0 }`.

---

## 3.6. Tạo / Sửa / Hủy đơn

**Tạo đơn tại quầy** (`OpenCreateOrder` → `OrderFormModal`): tải thực đơn (`LoadMenu`: món còn bán, size, topping, giá sau khuyến mãi), chọn món – size – số lượng – topping – ghi chú (ô một dòng ≤ 255 ký tự) → **Thêm món này vào đơn** (`AddItemToDraft`) → **Tạo đơn hàng** (`Save` → `POST api/v1/don-hang`). Tổng chính thức do backend tính.

Chi tiết hộp Tạo / Sửa đơn (`OrderFormModal.razor`):

| Phần | Cách hoạt động |
|------|----------------|
| Khung hộp | `Components/Modal` với `StaticBackdrop="true"` (bấm nền tối **không** đóng) và `HasChanges` = `FormChanged` (so ảnh chụp `Utilities/FormSnapshot`): đã thêm / đổi món mà bấm Đóng / × / Esc → hỏi "Bỏ dữ liệu đang nhập?" (Tiếp tục nhập / Bỏ và đóng) |
| Hình thức thanh toán | `form-select` (Tiền mặt / Chuyển khoản). Sửa đơn khách chưa chọn hình thức mà không đổi ô này thì vẫn giữ trống (5C.10) |
| Chọn món | `form-select` liệt kê món còn bán; đổi món → `OnBuilderProductChanged` đặt lại size / topping |
| Theo **kiểu món** của danh mục (03/12/2026) | Trà sữa (`THEO_SIZE`): ô **Kích cỡ** (chọn sẵn Size M) + danh sách **topping** (`form-check`). Cà phê, trà (`CONG_THUC_CO_DINH`) và bánh (`BAN_SAN`): không có Kích cỡ, chỉ hiện **Giá** (`form-control-plaintext`), không có topping (`KieuMons.MotGia`, `KieuMons.ChoTopping`) |
| Số lượng | `form-control type="number"`; phải là số 1–50 — sai thì báo lỗi đỏ ngay dưới ô (`is-invalid`), **không tự đổi** số đã gõ |
| **Thêm món này vào đơn** | `btn btn-outline-secondary` + `bi-plus-lg`. Món trùng (cùng món, size, topping, ghi chú) → **cộng dồn** vào dòng cũ thay vì thêm dòng mới |
| Bảng món trong đơn | `table table-sm` trong `table-responsive`, cột căn đều, không tràn ngang trên máy tính bảng. **Sửa số lượng ngay tại dòng** (ô `line-qty`, `ChangeLineQuantity`, 02/12/2026); nhập sai → báo lỗi, giữ số cũ. Nút **×** (`btn btn-sm btn-outline-secondary` + `bi-x-lg`) → `RemoveLine`. Màn hẹp: cột Topping ẩn, topping hiện dưới tên món |
| Nút cuối hộp | **Đóng** (`btn btn-outline-secondary` → `RequestCloseAsync`) · **Tạo đơn hàng** / **Lưu thay đổi** (`btn btn-primary`, khóa khi đang lưu hoặc chưa có món). Hai nút dính đáy hộp, không bị cuộn khuất |

**Sửa đơn** (`OpenEditOrder`): chỉ đơn chưa thu và Chờ phục vụ. Thay toàn bộ món (`PUT api/v1/don-hang/{id}`); giá khuyến mãi tính theo giờ tạo đơn.

**Hủy đơn** (`OpenCancelOrder` → `CancelOrderModal`, chỉ Quản lý): bắt buộc lý do; hộp nói rõ ảnh hưởng kho và hoàn tiền theo trạng thái đơn. Bấm xác nhận thì hộp **hỏi lại máy chủ** trạng thái đơn trước khi hủy — đơn vừa được thu / vừa bắt đầu pha ở máy khác thì không hủy, báo 409 như mục 3.1. Đơn không bị xóa, chỉ đổi Đã hủy + lý do.

| Trạng thái khi hủy | Kho | Tiền |
|---|---|---|
| Chưa thu · Chờ phục vụ | không đổi (đơn trừ theo luật cũ thì trả lại) | không thu |
| Chưa thu · Đang chuẩn bị | đã trừ lúc bắt đầu pha — không trả | không thu |
| Đã thu · Chờ phục vụ | như dòng đầu | đánh dấu hoàn tiền |
| Đã thu · Đang chuẩn bị | đã tiêu hao — không trả | đánh dấu hoàn tiền |
| Đã phục vụ | **không hủy được** | — |

---

## 3.7. Bảng route

| Thao tác | `OrderService` | API |
|----------|----------------|-----|
| Danh sách (mở trang, lọc, khi có chuông / làm mới dự phòng) | `GetPageAsync` | `GET api/v1/don-hang?page&limit&trangThai&trangThaiPhucVu&tuNgay&denNgay&sapXep&timKiem` |
| Một đơn | `GetAsync` | `GET api/v1/don-hang/{id}` |
| Tạo đơn | `CreateAsync` | `POST api/v1/don-hang` |
| Sửa món | `UpdateAsync` | `PUT api/v1/don-hang/{id}` |
| Số nhận món | `SetPickupNumberAsync` | `PUT api/v1/don-hang/{id}/so-nhan-mon` |
| Bước phục vụ | `SetServingStatusAsync` | `PUT api/v1/don-hang/{id}/trang-thai-phuc-vu` |
| Thu tiền | `PayAsync` | `POST api/v1/don-hang/{id}/thanh-toan` |
| Hủy | `CancelAsync` | `POST api/v1/don-hang/{id}/huy` |
| Nhận chuông "đơn vừa đổi" | `OrderRealtime` | SignalR `hubs/don-hang` (ngoài `api/v1`): `ReceiveNewOrder`, `OrderPaymentConfirmed`, `OrderUpdated` |

---

## 3.8. Tìm nhanh

| Muốn tìm | Gõ Ctrl+Shift+F |
|----------|-----------------|
| Xử lý 409 "đổi ở máy khác" | `OnConflict` |
| Bắt đầu chuẩn bị / Đã phục vụ | `SetServing` |
| Thu tiền | `PayConfirmModal`, `OnPaid` |
| Điều kiện khóa nút Sửa / Hủy | `CoTheSua` (model `DonHang`), `CoTheHuy` (trang) |
| Lọc / sắp xếp | `OrderFilters`, `OnTableRequest` |
| Nhận đơn trực tiếp / tự làm mới | `OrderRealtime`, `OnBell`, `OnRefreshTick`, `AutoRefresh` |
| Thông báo nổi / âm báo | `AnnounceNewOrders`, `ToggleSound`, `.order-toast` |
| Báo đơn mới ở trang khác | `NewOrderNotice`, `UnseenTabletOrders` |
| Sửa số lượng tại dòng | `ChangeLineQuantity`, `line-qty` |
| Đơn mới / đơn treo | `CheckNewOrders`, `CheckStalePending` |
| Mẫu hóa đơn / in | `OrderReceipt`, `buildReceiptFrame` |
| Kịch bản kiểm thử tay | `docs/kiem-thu/kich-ban-don-hang.md` |
