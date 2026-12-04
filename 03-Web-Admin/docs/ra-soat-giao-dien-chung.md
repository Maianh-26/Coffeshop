# Rà soát thiết kế giao diện chung — Web Admin (02/12/2026)

Phạm vi: khung chung (layout, CSS, component dùng chung) của `03-Web-Admin`, không đổi nghiệp vụ.
Cách rà: đọc toàn bộ `wwwroot/css/app.css`, `wwwroot/index.html`, `Layout/`, `Components/`, đếm bằng script.

## 1. Kết luận ngắn

Giao diện **không dùng thiết kế chuẩn của Blazor** (Bootstrap 5 có sẵn trong template) mà là một **hệ giao diện tự chế**
viết tay trong một file CSS 4.909 dòng. File này lớn dần theo kiểu "vá chồng vá": mỗi đợt review lại dán thêm một khối
ở cuối file để ghi đè khối phía trên. Đó là dấu hiệu rõ nhất của code do AI sinh ra theo từng lượt, không theo một thiết kế.

Không có lỗi "AI hóa" kiểu hình thức (không gradient, không glassmorphism, không emoji làm icon, không text-shadow).
Vấn đề nằm ở **cấu trúc**: tự chế lại những thứ Bootstrap / Blazor đã có, và CSS chồng lớp khó bảo trì.

## 2. Số liệu

| Chỉ số | Giá trị | Ghi chú |
|---|---|---|
| `app.css` | **4.909 dòng** | template Blazor chuẩn ~100 dòng + Bootstrap |
| Bootstrap 5 | có file `wwwroot/css/bootstrap/bootstrap.min.css` nhưng **không được nạp** trong `index.html` | |
| Class CSS khai báo | 321 | |
| Class **không dùng ở đâu cả** | **~60** (≈ 20%) | xem mục 4 |
| Selector khai báo lặp lại (ghi đè nhau) | **63** | `.page-number` 5 lần, `input/select/textarea` 3–4 lần, `.auth-card`, `.detail-panel`, `.coffee-modal-close` 3 lần… |
| Khối "vá" dán cuối file | 14 khối | "SỬA LỖI SAU REVIEW" ×3, "chỉnh sau review lần 2", "chỉnh sau test v4", "[7]…[13]"… |
| Mốc màn hình (`max-width`) | 8 mốc khác nhau | 480 / 650 / 700 / 900 / 1000 / 1100 / 1200 / 1440 px |
| `box-shadow` | 43 chỗ | có khối thêm bóng rồi khối sau "Bề mặt phẳng: bỏ bóng" |
| Bộ icon SVG tự vẽ | 33 icon trong `Components/Icon.razor` | |
| Biến màu | 50+ biến, có nhóm "Tên cũ — giữ để không vỡ code" | |

## 3. Danh sách phần "tự chế" thay cho chuẩn Blazor / Bootstrap

| # | Phần | Hiện tại (tự chế) | Chuẩn tương ứng | Mức độ |
|---|---|---|---|---|
| 1 | Nền tảng CSS | 4.909 dòng CSS viết tay, Bootstrap bị bỏ | Bootstrap 5 + `app.css` nhỏ chỉ chứa màu thương hiệu | Cao |
| 2 | Nút | `.btn.primary`, `.btn.outline`, `.btn-compact`, `.icon-button`… (khai báo 2 lần) | `btn btn-primary`, `btn-outline-secondary`, `btn-sm` | Cao |
| 3 | Ô nhập | `input`, `select`, `textarea` style lại toàn cục 3–4 lần + `.field` | `form-control`, `form-select`, `form-label`, `form-check` | Cao |
| 4 | Bảng | `table`, `th` style toàn cục + 13 khối "bảng vừa màn hẹp" riêng từng trang | `table table-hover table-sm` + `table-responsive` | Cao |
| 5 | Hộp thoại | `Components/Modal.razor` + `.coffee-modal-*` (và còn bộ `.modal`/`.modal-head` cũ không dùng) | Giữ component Blazor nhưng dùng class `modal-dialog / modal-content / modal-header` của Bootstrap | Trung bình |
| 6 | Huy hiệu trạng thái | `.status`, `.badge.orange/.purple`, `.status-*` nhiều nơi | `badge text-bg-*` (giữ quy ước 4 màu của chủ quán) | Trung bình |
| 7 | Tab, phân trang | `.tab`, `.tabs`, `.page-button`, `.page-number` (5 lần khai báo) | `nav nav-tabs`, `pagination` | Trung bình |
| 8 | Thông báo | `.alert.error`, `.form-note`, `.invalid` tự viết | `alert alert-danger`, `invalid-feedback` (Blazor `ValidationMessage` đã có sẵn) | Trung bình |
| 9 | Khung sidebar / header | `admin-shell`, `sidebar`, `nav-item`, menu trượt điện thoại tự viết | Template Blazor `MainLayout` + `NavMenu` (Bootstrap navbar) | Trung bình |
| 10 | Biểu đồ doanh thu | Biểu đồ cột bằng CSS thuần ~230 dòng (tooltip, trục, canh mép "như mẫu Sapo") | Giữ được, nhưng gọn hơn; hoặc thư viện biểu đồ | Thấp |
| 11 | Ô chọn kiểu nút (`.choice-picker`), ô tick (`.checkbox-row`) | tự vẽ | `btn-group` + `btn-check`, `form-check` | Thấp |
| 12 | Icon | 33 path SVG tự vẽ trong `Icon.razor` | Bootstrap Icons (thư viện chuẩn, đi kèm template cũ) | Thấp — đang chạy ổn |
| 13 | Font | Google Fonts "Be Vietnam Pro" tải từ mạng | Font hệ thống của Bootstrap (Segoe UI trên Windows đủ dấu tiếng Việt) | Thấp |

Phần **dùng đúng chuẩn Blazor** (giữ nguyên): `EditForm` + `DataAnnotationsValidator` + `InputText/InputNumber/InputSelect/InputDate`
+ `ValidationMessage`, `NavLink`, `AuthorizeView`, `PageTitle`, component con theo trang (`Pages/Orders/*`).
Còn 19 `<input>` và 18 `<select>` thô (chủ yếu ô lọc/tìm — dùng `@bind` là hợp lệ, không bắt buộc đổi).

## 4. Phần thừa do AI sinh ra (code chết, không có chức năng tương ứng)

Class CSS khai báo nhưng không trang nào dùng — nhiều cái thuộc chức năng **chưa từng có**:

- Thanh toán QR / OTP: `qr-payment-box`, `qr-payment-info`, `qr-code-canvas`, `qr-code-svg`, `qr-listening-pulse` (+ `@keyframes live-pulse` nhấp nháy), `otp-grid`
- Tự cập nhật đã bỏ 25/11: `realtime-controls`, `realtime-pill`, `live-toggle`, `live-indicator`, `paused`
- Bố cục đơn hàng cũ: `order-item-card`, `order-items-list`, `order-items-section`, `order-meta-info`, `order-summary-box`, `meta-item/label/val`, `item-main-row`, `item-name`, `item-options`, `item-qty`, `item-total`, `item-unit-calc`, `opt-*`, `option-row`, `topping-pill`, `toppings-tags`, `summary-line`, `total-line`, `cash-payment-box/head`, `empty-detail-state`
- Hộp thoại cũ: `.modal`, `.modal-head` (thay bằng `.coffee-modal-*`)
- Khác: `placeholder-page`, `auth-checking`, `auth-divider`, `auth-finish`, `file-picker`, `native-file`, `target-picker`, `checkbox-row`, `actions`, `btn-success`, `btn-warning`, `.badge.orange/.purple`

Ngoài ra: 241 khối chú thích (322 dòng) — nhiều chú thích ghi lịch sử review ("SỬA LỖI SAU REVIEW", "lần 2", "v4", "5C.13", "giữ cho giai đoạn 3")
thay vì mô tả code; khối biến "Tên cũ — giữ để không vỡ code đang dùng".

## 5. Đề xuất hướng tinh chỉnh

**Phương án A — Dọn và gộp CSS tự chế (khuyến nghị làm trước, rủi ro thấp, không đổi giao diện):**
1. Xóa ~60 class chết + keyframes `live-pulse`.
2. Gộp 63 selector lặp về một chỗ, bỏ 14 khối vá cuối file (chuyển nội dung về đúng phần của nó).
3. Chuẩn hóa mốc màn hình còn 3: 480 / 768 / 1024 px.
4. Gọn biến: bỏ nhóm "tên cũ", bỏ `--live-*`, giảm bóng còn 1 mức (hộp thoại).
5. Chú thích chỉ mô tả "vì sao", bỏ lịch sử review.
Mục tiêu: `app.css` còn khoảng 2.000–2.500 dòng, nhìn trên trình duyệt **không đổi**.

**Phương án B — Chuyển sang Bootstrap 5 như template Blazor (thay đổi lớn):**
nạp `bootstrap.min.css`, đổi class trong toàn bộ ~40 file `.razor` (`btn btn-primary`, `form-control`, `table`, `badge`, `modal-*`, `nav-tabs`, `pagination`),
`app.css` chỉ còn màu thương hiệu nâu + 4 màu trạng thái + biểu đồ + hóa đơn K80 (~600–800 dòng).
Giao diện sẽ **đổi nhìn** (giống trang quản trị Bootstrap phổ thông), phải kiểm lại từng trang ở 3 khổ màn hình.

**Thứ tự đề xuất:** A trước (an toàn, commit từng bước), sau đó nếu muốn đúng "chuẩn Blazor" thì làm B theo từng trang
(Tài khoản → Khuyến mãi → Kho → Món → Tổng quan → Đơn hàng cuối cùng vì phức tạp nhất).

Giữ nguyên các quyết định của chủ quán: 4 màu trạng thái đơn hàng, ô tròn số nhận món, hóa đơn K80, mẫu Thêm · Sửa · Xóa.

## 6. Phương án đã chốt (02/12/2026) — làm A + 5 yêu cầu thêm của người dùng

Tài liệu tham khảo trước khi làm:
- Microsoft Learn — cấu trúc dự án Blazor: template `blazorwasm` đi kèm **Bootstrap** (bản .NET 8 là Bootstrap 5.1.0 — đúng file đang có trong `wwwroot/css/bootstrap/`), bản `blazorwasm-empty` thì không. https://learn.microsoft.com/aspnet/core/blazor/project-structure · https://learn.microsoft.com/aspnet/core/blazor/tooling
- Bootstrap Icons (MIT, v1.13.2, bộ icon chính thức của Bootstrap): https://icons.getbootstrap.com/ · https://github.com/twbs/icons
- Radzen Blazor Chart (MIT, component Blazor viết bằng C#, vẽ SVG, không cần thư viện JS): https://blazor.radzen.com/column-chart · https://www.nuget.org/packages/Radzen.Blazor — bản mới nhất 13.x chỉ hỗ trợ .NET 9+, nên dùng **11.5.2** (bản cuối hỗ trợ net8.0, đã kiểm tra nuspec).
- Flaticon: bản miễn phí bắt buộc ghi nguồn từng tác giả và tải lẻ từng icon → không phù hợp làm bộ icon cho cả ứng dụng; chọn Bootstrap Icons (cùng hệ với Bootstrap của template, giấy phép MIT, không cần ghi nguồn trên giao diện).

| Yêu cầu | Cách làm | Giải thích khi báo cáo |
|---|---|---|
| Bỏ viền nâu khi chọn ô / mục | Focus của ô nhập chỉ đổi màu viền xám đậm hơn, không quầng màu; nút / liên kết không còn viền nâu khi bấm chuột, chỉ giữ viền mặc định của trình duyệt khi dùng phím Tab (`:focus-visible`, yêu cầu tối thiểu WCAG 2.4.7). **Đổi 04/12/2026 (chủ quán):** nút không còn viền / quầng nào, kể cả khi dùng phím Tab | Hành vi mặc định của trình duyệt |
| Icon | Xóa 33 icon SVG tự vẽ trong `Icon.razor`; component `Icon` chỉ còn ánh xạ tên → class `bi bi-*` của Bootstrap Icons (thư viện đặt trong `wwwroot/lib/bootstrap-icons`) | Thư viện icon chuẩn của Bootstrap |
| Nút thống nhất | Nạp Bootstrap 5.1 của template; mọi nút dùng `btn btn-primary` / `btn-outline-secondary` / `btn-danger` / `btn-outline-danger` / `btn-success` / `btn-sm`; xóa bộ CSS nút tự viết; màu chính đổi sang nâu thương hiệu bằng cách ghi đè đúng biến của Bootstrap | Bootstrap của template Blazor |
| Biểu đồ doanh thu | Thay ~230 dòng CSS vẽ cột bằng `RadzenChart` + `RadzenColumnSeries` (trục, lưới, tooltip của thư viện) | Thư viện biểu đồ Blazor (C#) |
| Đơn giản hóa | Dọn ~60 class chết, gộp selector lặp, bỏ bóng đổ trang trí, bỏ hiệu ứng thừa | |

## 7. Kết quả đã làm (02/12/2026)

| Mã | Việc | Kết quả |
|---|---|---|
| GD-1 | Bỏ viền / quầng nâu khi chọn | Ô nhập chỉ đổi viền xám đậm; dòng bảng, mục chọn khuyến mãi chỉ đổi nền xám nhạt; bỏ 9 quy tắc viền nâu riêng lẻ (bảng đơn, nút sắp xếp, nút thu tiền, ô chọn thanh toán, ô tick…) |
| GD-2 | Icon | Xóa `Components/Icon.razor` (33 icon tự vẽ); 71 chỗ dùng `<i class="bi bi-*">` của Bootstrap Icons 1.13.2 (đặt tại `wwwroot/lib/bootstrap-icons`, có file LICENSE MIT); mũi tên sắp xếp dùng `bi-arrow-down-up / bi-arrow-up / bi-arrow-down` |
| GD-3 | Nút thống nhất | Nạp Bootstrap 5.1 của template; mọi nút dùng `btn btn-*`; 5 khối phân trang chép tay thay bằng component `Pager` (Bootstrap `.pagination`); nút đóng hộp thoại / khung chi tiết / thông báo dùng `btn-close`; xóa 59 quy tắc CSS nút tự viết |
| GD-4 | Biểu đồ doanh thu | `RadzenChart` + `RadzenColumnSeries` (Radzen.Blazor 11.5.2), trục tiền chia mốc tròn bằng `AxisScale`, nhãn thời gian thưa dần (khoảng 8 nhãn, đếm từ mốc cuối, luôn nằm thẳng — 04/12/2026), chú thích khi rê chuột của Radzen; xóa ~200 dòng CSS và ~80 dòng C# tự vẽ cột |
| GD-5 | Đơn giản hóa | Xóa 71 quy tắc CSS chết (QR/OTP, tự cập nhật cũ, bố cục đơn cũ…), 16 biến màu không dùng, nhóm biến "tên cũ", hiệu ứng nhấp nháy / trượt, 10 bóng đổ trang trí, vòng tròn icon ở thẻ số liệu |
| GD-6 | Gộp CSS | 32 selector khai báo nhiều lần gộp về một chỗ — so ảnh chụp trước / sau ở 3 khổ màn hình: không đổi giao diện |
| GD-7 | Chú thích | Đổi tên các khối "SỬA LỖI SAU REVIEW", "lần 2", "v4", "[7]…[13]" theo nội dung; ghi quy ước mới vào `CLAUDE.md` |
| GD-8, GD-9 | Sửa sau review | Viền focus phím Tab trung tính, nút viền xám chữ đậm, ô tick, lề alert / modal-footer |
| GD-10 | Dùng thư viện thay CSS tự vẽ (yêu cầu chủ quán 02/12) | Mọi bảng danh sách (Đơn hàng, Món, Danh mục, Topping, Kho, Lịch sử kho, Khuyến mãi, Tài khoản, Món bán chạy) dùng `RadzenDataGrid` qua `Components/DataTable` (chọn dòng, sắp xếp, phân trang của Radzen; Đơn hàng và Lịch sử kho phân trang phía máy chủ); nhãn trạng thái dùng `RadzenBadge` qua `Components/StatusBadge`; hộp thoại dùng khung modal Bootstrap; thông báo dùng `alert-*`; tab dùng `nav-tabs`; bảng trong form dùng `table table-sm`; xóa `Pager`, `EmptyRow`, `SortHeader`, `SortIcon`, `ColumnSort` |
| GD-10 | Chi tiết đơn phẳng | Bỏ khối nổi quanh phần thanh toán / phục vụ: các phần chỉ cách nhau bằng đường kẻ mảnh; phương thức thanh toán là nhóm nút `btn-group` của Bootstrap; số nhận món chỉ in đậm, không tô nền; bỏ thanh bước phục vụ; bỏ nền tô màu ở khối chọn cỡ / topping |
| GD-10 | Điện thoại | `RadzenMediaQuery` (≤700px) ẩn cột phụ của bảng thay vì gập dòng bằng CSS |
| GD-11 | Sửa sau review | Bảng rỗng vì lọc có lại nút "Bỏ lọc"; sắp xếp cột thì bỏ chọn dòng; dòng vừa thêm / vừa sửa nằm trang khác thì bảng tự chuyển tới trang đó; Lịch sử kho bấm Làm mới về đúng trang 1; form Tạo đơn bỏ khung lồng khung, topping là ô tick `form-check` của Bootstrap; form Sửa món các size cách nhau bằng đường kẻ thay vì khung; chọn món khuyến mãi dùng `list-group` của Bootstrap; thông báo đơn mới là `alert-warning` thường (bỏ viền cam 5px); số tiền trong form không tô màu; gợi ý ô tìm kiếm là chữ nhỏ thay ô nền đen; viền ô nhập đậm hơn (tương phản 3,4:1); điện thoại: bảng đơn chỉ hiện nhãn, ô chưa có số nhận món hiện "—"; xóa CSS chết (`.account`, `.pickup-number`, `.pay-method`, `.promo-picker-*`, `.grand-total`…) |
| GD-12 | Rà soát lại từng trang | Bỏ highlight còn sót: màu bôi chọn chữ nâu (`::selection`), nút trang đang xem / tiêu đề cột đang sắp xếp của bảng tô be, nút bước phục vụ màu xanh lam / xanh lá (nay `btn-outline-secondary`), khung "chưa có số nhận món" tô nền; bảng Đơn hàng chia cột theo % nên kín bề ngang (hết khoảng trống bên phải), tiền và "Chưa nhập" không xuống dòng; mọi ô nhập / ô chọn dùng `form-control` / `form-select`, nhãn `form-label`, gợi ý `form-text`, lỗi `invalid-feedback`; ô tìm kiếm là `input-group`; khoảng ngày dùng `row g-2`; nút Làm mới hiện `spinner-border` khi đang tải (bỏ chấm báo lọc); thẻ số liệu Tổng quan là `card`; phiếu món trong chi tiết đơn là `table table-sm` + `<dl class="row">`; `sr-only` → `visually-hidden`, `.muted` → `text-muted`; mọi `<button>` có `type`; xóa ~60 khối CSS tự viết không còn dùng. Sau review: tiêu đề cột thẳng hàng với dữ liệu (`--rz-grid-header-title-padding-inline`), nhãn trạng thái không gãy dòng trên máy tính, cột số căn phải ở mọi bảng, thông báo thành công các trang là một dòng chữ (bỏ ô nền xanh), ô bị khóa cùng một màu nền, màu đỏ báo lỗi thống nhất, thêm `.fw-semibold` (Bootstrap 5.1 chưa có), ô mật khẩu đăng nhập là `input-group`, điện thoại: nút Thêm chiếm cả hàng không gãy chữ, bảng Món bán chạy / Khuyến mãi không tràn ngang |

`app.css`: 4.909 → khoảng 3.600 dòng (GD-7) → khoảng 2.530 dòng (GD-10).
