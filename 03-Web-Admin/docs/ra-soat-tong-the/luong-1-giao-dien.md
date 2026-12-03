# Luồng rà soát 1 — Giao diện (03/12/2026)

> Phạm vi: toàn bộ web admin (Đăng nhập, Tổng quan, Đơn hàng, Món · Danh mục · Topping, Kho, Khuyến mãi, Tài khoản, hộp thoại, khung chung).
> Cách làm: đọc mã từng trang / component + chạy app thật (backend trên CSDL kiểm thử `QuanCaPheDB_KiemThu`), chụp ở 1366×768, 768×1024, 375×812.
> Ký hiệu: **[Đã thấy]** = đã chụp / đo trên app; **[Theo mã]** = đọc mã, chưa dựng lại trên app. Mức: **Cao** (sai / che chức năng), **TB** (nhìn sai, dễ hiểu nhầm), **Thấp** (chưa đồng bộ, thẩm mỹ).

## 1. Kết luận nhanh

| Câu hỏi | Kết quả |
|---|---|
| Có dùng thư viện chuẩn của Blazor / Bootstrap / Radzen không? | **Có.** Bảng = `RadzenDataGrid` (qua `DataTable`), nhãn = `RadzenBadge`, biểu đồ = `RadzenChart`, form = `EditForm` + `InputText/InputSelect/InputNumber/InputDate/InputFile`, nút / tab / alert / modal = class Bootstrap 5.1. |
| Có icon tự vẽ / SVG / emoji do AI sinh không? | **Không.** 24 icon, tất cả là Bootstrap Icons (`bi-*`). Không có `<svg>`, không có `style="..."` trong `.razor`. |
| Có tràn ngang trang không? | **Không** ở cả 3 khổ (đo `scrollWidth`). |
| Còn lỗi hiển thị? | **22 mục** (2 Cao, 8 TB, 12 Thấp — gồm GD-22 thấy khi thử lại; đã sửa GD-02, GD-03, GD-22 ngày 03/12/2026) + 3 mục vệ sinh mã — chủ yếu: kích thước hộp thoại, nút chính bị khuất, chữ tiếng Anh của điều khiển gốc, tiêu đề cột bị cắt, tiền ngắt dòng, màu trạng thái trùng, icon dùng sai nghĩa. |

## 2. Danh sách lỗi / chưa tối ưu

### 2.1. Khung chung & hộp thoại

| Mã | Mức | Vị trí | Hiện trạng | Đề xuất sửa |
|---|---|---|---|---|
| GD-01 | **Cao** | `Components/Modal.razor` (mọi hộp) | [Đã thấy] Mọi hộp đều `modal-lg` (800px): hộp **Xóa** chỉ một câu, **Thêm danh mục** một ô, **Định lượng topping** một ô chọn, **Xác nhận thu tiền** — để trống rất lớn, ô nhập dài ~770px, nhìn mất cân đối. | Thêm tham số `Size` cho `Modal` (`modal-sm` / mặc định / `modal-lg` của Bootstrap): xác nhận + form 1–2 ô dùng cỡ vừa; chỉ form Món, Tạo đơn, Khuyến mãi dùng `lg`. |
| GD-02 ✅ | **Cao** | `Modal` + `OrderFormModal`, form Sửa món | [Đã thấy] Ở 1366×768 nút **Tạo đơn hàng** / **Lưu thay đổi** nằm cuối phần cuộn của hộp — phải cuộn trong hộp mới thấy nút chính. `modal-footer` đang nằm **trong** `modal-body` nên cuộn theo nội dung. | Đưa `modal-footer` ra làm con trực tiếp của `modal-content` (đúng cấu trúc Bootstrap, `modal-dialog-scrollable` sẽ giữ footer dính đáy). Cần thêm `RenderFragment Footer` cho `Modal`. **Đã sửa 03/12/2026** bằng cách khác, chỉ sửa CSS (`app.css`): chân hộp vẫn nằm cuối `modal-body` nhưng dùng `position: sticky` dính đáy vùng cuộn, có nền trắng và đường kẻ trên. Không đổi markup của 16 hộp, thứ tự Tab giữ nguyên; thêm `scroll-padding-bottom` để ô đang focus không bị chân hộp che. Đã thử ở 1366×768 và 375×740. |
| GD-03 ✅ | TB | Form Nguyên liệu (`Tồn kho ban đầu`, `Mức cảnh báo`) — mọi `InputNumber` kiểu không-null | [Đã thấy] Xóa trống ô → câu **tiếng Anh** "The SoLuongTon field must be a number." / "The MucCanhBaoToiThieu field must be a number." (lộ cả tên biến). | Đặt `ParsingErrorMessage="Nhập số hợp lệ."` cho mọi `InputNumber`, hoặc đổi thuộc tính sang `decimal?` + `[Required]` tiếng Việt. **Đã sửa 03/12/2026 cùng CN-05.** |
| GD-04 | TB | `InputFile` (ảnh món), `InputDate` / `type="date"` (Khuyến mãi, bộ lọc ngày 3 trang) | [Đã thấy] Điều khiển gốc hiện theo ngôn ngữ trình duyệt: "**Choose File / No file chosen**"; ô ngày hiện **12/03/2026** (tháng/ngày) trên Chrome tiếng Anh trong khi bảng ghi 03/12/2026 → dễ nhầm ngày bắt đầu khuyến mãi. | Ảnh: nút Bootstrap "Chọn ảnh" (`btn btn-outline-secondary`) + `InputFile` ẩn (`visually-hidden`) + tên file đã chọn. Ngày: dùng `RadzenDatePicker DateFormat="dd/MM/yyyy"` (đã có Radzen) cho cả form KM và bộ lọc. |
| GD-05 | TB | `MainLayout` (điện thoại) | [Đã thấy] Thanh trên cùng có 3 phần tử khác cỡ: nút menu (viền, ~40px), biểu tượng người (không viền, **không bấm được**, chỉ có `title`), nút đăng xuất (viền, ~44px). Biểu tượng người nhìn như nút nhưng không làm gì. | Ẩn biểu tượng người ở ≤700px (tên + vai trò đã có ở cuối menu trượt) hoặc cho cùng cỡ không viền; nút menu và đăng xuất cùng kích thước. |
| GD-06 | Thấp | `Modal` (hộp "Bỏ dữ liệu đang nhập?") | [Đã thấy] Khung cảnh báo chèn lên đầu hộp → hộp đang căn giữa bị nhảy lên ~60px. | Chấp nhận được; nếu sửa: đặt khung hỏi lại ở `modal-footer` (thay 2 nút Hủy/Lưu) để hộp không đổi chiều cao. |
| GD-07 | Thấp | Pager của `DataTable` | [Đã thấy] `PagerHorizontalAlign.Justify`: nút « ‹ dạt trái, số trang giữa, › » dạt phải — trên màn rộng các nút cách nhau rất xa, nhìn rời rạc. | `HorizontalAlign.Right` (hoặc Center) — dòng "Trang 1/1 · n …" vẫn ở trái. |

### 2.2. Bảng danh sách

| Mã | Mức | Vị trí | Hiện trạng | Đề xuất sửa |
|---|---|---|---|---|
| GD-08 | TB | `Pages/Orders/OrderTable.razor` | [Đã thấy] Tiêu đề cột bị cắt: **"Mã đ…"**, **"Tổ… tiền"** (768px), **"Mã đ…"** (1366px khi mở khung chi tiết), **"Tha… toán"** (375px). Cột dùng `Width` theo % nên hẹp hơn chữ tiêu đề. | Cột Mã đơn `Width="90px"`/`min-width`; khi `Narrow` hoặc khi mở chi tiết dùng nhãn ngắn ("Mã", "Tiền", "TT"); ẩn "Thời gian tạo" khi khung chi tiết mở ở màn < 1400px. |
| GD-09 | TB | `Products.razor` dòng 190–198 (cột "Giá bán theo size") | [Đã thấy] Thiếu khoảng trắng: "32.000 đ**(thiếu nguyên liệu)**"; trên điện thoại giá bị ngắt giữa số và "đ" ("32.000 / đ"), một món 3 size chiếm 7 dòng. | Thêm khoảng trắng trước `<small>`; bọc giá trong `text-nowrap`; trên điện thoại rút "(thiếu nguyên liệu)" thành nhãn nhỏ `StatusBadge Note` hoặc dấu "!" có `title`. |
| GD-10 | TB | Mọi chỗ in tiền (`Money(...)`) | [Đã thấy] Giá / tồn kho dài ngắt dòng giữa số và đơn vị ("1.944,8 / gram", "41.975 / gram"). | Ghép đơn vị bằng khoảng trắng không ngắt (` `) trong `Money` / `Number` + đơn vị, hoặc `text-nowrap` cho ô số. |
| GD-11 | Thấp | Tên cột "mã" các trang | [Đã thấy] Không thống nhất: "Mã món", "Mã danh mục", "Mã" (topping, lịch sử kho), "Mã NL", "Mã KM", "Mã TK", "Mã đơn". Cột mã danh mục **không** ẩn trên điện thoại (Món / Topping thì ẩn). | Thống nhất một kiểu ("Mã" hoặc "Mã + tên đầy đủ"), ẩn cột mã ở `Narrow` cho mọi tab. |
| GD-12 | Thấp | Ngày giờ trong bảng / chi tiết | [Đã thấy] 4 kiểu: bảng đơn "13:09, 03/12" (không năm), chi tiết "13:09, 03/12/2026", lịch sử kho "03/12/2026 13:09", KM điện thoại "03/12/26". | Một định dạng chung trong `Utilities` (ví dụ `dd/MM/yyyy HH:mm`, bỏ năm chỉ khi cùng năm). |
| GD-13 | Thấp | `Accounts.razor` | [Đã thấy] Không có cột **Trạng thái** như các trang khác; nhãn "Bị khóa" chen vào cột **Vai trò**; vai trò là chữ thường. | Tách cột "Trạng thái" (`StatusBadge` Hoạt động / Bị khóa) cho giống Món / Kho / KM. |

### 2.3. Màu, icon, chữ

| Mã | Mức | Vị trí | Hiện trạng | Đề xuất sửa |
|---|---|---|---|---|
| GD-14 | TB | Khung chi tiết đơn, `OrderTable` | [Đã thấy] **"Chờ phục vụ"** và **"Chưa thu"** cùng màu vàng, đứng cạnh nhau ở đầu khung chi tiết → không phân biệt được 2 trạng thái. Nhãn **"Mới"** (đơn tablet chưa xem) cũng vàng — trái quyết định chủ quán (cam = đơn mới, vàng = chờ / chưa thu). "Hết nguyên liệu" (Món) cũng vàng. | Cần chủ quán chốt lại bảng màu cho `RadzenBadge`: ví dụ "Mới" = `BadgeStyle.Secondary`/cam (đặt `--rz-secondary` = cam), "Chưa thu" = viền (`Variant.Outlined`) để khác "Chờ phục vụ". |
| GD-15 | Thấp | Nút "Hủy đơn" (`Orders.razor`) | [Đã thấy] Dùng **`bi-trash`** (thùng rác = xóa) nhưng hủy đơn không xóa đơn (đơn vẫn nằm trong danh sách, có lý do hủy). | `bi-x-circle`. |
| GD-16 | Thấp | Bộ icon | [Theo mã] Một icon hai nghĩa: `bi-cup-hot` = menu **Món** và nút **Bắt đầu chuẩn bị**; `bi-person` = menu **Tài khoản** và chip **người đang đăng nhập**; `bi-box-seam` = menu **Kho** và nút **Nhập / xuất hủy**. Nút **Xác nhận đã thu** là nút duy nhất trong khung không có icon. | Bảng icon: Tài khoản → `bi-people`; Bắt đầu chuẩn bị → `bi-play-circle`; Nhập / xuất hủy → `bi-arrow-left-right`; Thu tiền → `bi-cash-coin` / `bi-bank`. |
| GD-17 | Thấp | Hai nút hiện mật khẩu | [Theo mã] Đăng nhập: `aria-label` đổi theo trạng thái; Tài khoản: `aria-label` cố định + `aria-pressed`. | Dùng một kiểu (đề xuất kiểu của trang Tài khoản) cho cả hai. |

### 2.4. Form

| Mã | Mức | Vị trí | Hiện trạng | Đề xuất sửa |
|---|---|---|---|---|
| GD-18 | Thấp | Form Nguyên liệu, Tài khoản | [Đã thấy] Form 1 cột (`form-stack`) trong hộp 800px → ô nhập dài cả hộp; Món / Topping / KM lại dùng lưới 2 cột. "Tồn kho ban đầu", "Mức cảnh báo" bắt buộc (để trống không lưu được) nhưng **không có dấu \***. Không ghi đơn vị cạnh ô số. | Làm cùng GD-01 (hộp cỡ vừa) hoặc chuyển sang `form-grid` 2 cột; thêm `*`; hiện đơn vị (`input-group-text`) theo ô "Đơn vị tính". |
| GD-19 | Thấp | Form Món — khối giá theo size | [Đã thấy] Ô giá hiện "32000" (không dấu chấm nghìn, không "đ") trong khi bảng ghi 32.000 đ; ô tick size và ô giá cách nhau ~500px; tiêu đề "Giá bán (giá gốc) và công thức theo kích thước *" dài. | `input-group` với hậu tố "đ"; đặt ô giá sát nhãn size; rút tiêu đề ("Giá và công thức theo size *"). |
| GD-22 ✅ | TB | Mọi form trong hộp thoại (thấy rõ ở form Món) | [Đã thử 03/12] Gõ sai một ô rồi bấm **Lưu** ngay: ô mất focus → dòng báo lỗi dưới ô hiện ra → nút Lưu bị đẩy xuống ~26px giữa lúc bấm → **cú bấm trượt**, phải bấm lần hai. Do nút nằm trong vùng cuộn của hộp (cùng gốc GD-02). | Làm cùng GD-02: đưa nút ra `modal-footer` cố định ngoài vùng cuộn để vị trí nút không đổi. **Đã sửa 03/12/2026 cùng GD-02:** form dài (Món, Tạo đơn) thì nút đứng yên (lệch 0px). Form ngắn thì hộp được căn giữa và cao thêm nên nút chỉ lệch nửa dòng lỗi (~13px, vẫn trong nút cao 40px), nên bấm không còn trượt. |
| GD-20 | Thấp | Khung chi tiết đơn (1366×768) | [Đã thấy] Trang và khung chi tiết **mỗi bên một thanh cuộn**; nút **In hóa đơn** khuất dưới đáy khung (đã có câu hỏi 7.3 trong Sổ việc phát sinh — chờ chủ quán chọn A/B/C). | Theo phương án chủ quán chọn ở 7.3. |
| GD-21 | Thấp | Thứ bậc tiêu đề | [Theo mã] Trang `h1` → khung chi tiết đơn `h3` → các mục `h4` (bỏ cấp `h2`); hộp thoại `h2`. Trình đọc màn hình đọc lệch cấp. | Khung chi tiết `h2`, các mục `h3` (giữ cỡ chữ bằng class `h5`/`h6`). |

## 3. Vệ sinh mã giao diện (dấu vết sinh tự động)

| Mã | Vị trí | Hiện trạng | Đề xuất |
|---|---|---|---|
| GD-M1 | Ô tìm kiếm ở Products, Inventory, Promotions, Accounts, OrderFilterBar | `<input>` thụt lệch so với `input-group` chứa nó (dán vào sau khi bọc). | Định dạng lại. |
| GD-M2 | `Orders.razor`, `OrderFormModal.razor` | Trộn chú thích HTML `<!-- -->` với `@* *@`. | Dùng một kiểu `@* *@` (không gửi xuống trình duyệt). |
| GD-M3 | Hầu hết `.razor` / `.razor.cs` | Chú thích rất dài, lặp lại điều mã đã nói, kèm mã câu hỏi (Q1, P4, DH-50…) — đúng là có ích khi lần dấu, nhưng trái mục 1.5 của kế hoạch ("không chú thích lặp lại điều code đã nói rõ"). | Rút gọn khi chạm tới file, giữ phần "vì sao". |

## 4. Đã đạt (không cần sửa)

- Bố cục 3 khổ không tràn ngang; menu trượt điện thoại có lớp phủ, Esc đóng được.
- Thanh lọc thống nhất: ô tìm (có icon) + "Bộ lọc (n)" ở màn hẹp + nút Làm mới (vòng xoay Bootstrap khi tải).
- Thanh nút Thêm · Sửa · Xóa giống nhau ở 5 trang quản lý, nút khóa có lý do hiện chữ.
- Hộp có form chặn bấm ra nền, hỏi "Bỏ dữ liệu đang nhập?" khi có thay đổi; focus giữ trong hộp.
- Cảnh báo kho, banner đơn treo, toast đơn mới dùng `alert` / `toast` của Bootstrap.
- Biểu đồ, bảng, nhãn đều của Radzen; không còn CSS tự vẽ bảng / nhãn.

## 5. Thứ tự sửa đề xuất

1. ~~GD-02~~ (đã sửa 03/12/2026), GD-01 (cỡ hộp) — ảnh hưởng mọi trang.
2. GD-03, GD-04 (chữ tiếng Anh, ngày tháng dễ nhầm).
3. GD-08, GD-09, GD-10 (bảng: cắt tiêu đề, tiền ngắt dòng).
4. GD-14 (cần chủ quán chốt màu) → GD-15, GD-16.
5. Các mục Thấp còn lại gom một lượt "đồng bộ giao diện".
