# 2. Trang Tổng quan (Dashboard)

← [Mục lục](README.md)

> **Cập nhật 04/12/2026:** viết lại theo giao diện mới — biểu đồ dùng **RadzenChart** (thư viện Radzen.Blazor) thay cho cột vẽ bằng CSS, 3 thẻ số liệu là `card` của Bootstrap, nút dùng lớp Bootstrap + Bootstrap Icons, bảng Món bán chạy là `DataTable` (RadzenDataGrid). Số dòng đúng với code ngày 04/12/2026.

- **URL:** `/` · **Quyền:** chỉ chủ quán (`[Authorize(Roles = Roles.Admin)]`). Nhân viên mở `/` sẽ được chuyển sang `/orders`.
- **Giao diện:** `Pages/Dashboard/Dashboard.razor` · **Logic:** `Pages/Dashboard/Dashboard.razor.cs` (partial class `Dashboard`).
- **Gọi API:** `Services/DashboardService.cs` → `api/v1/bao-cao/doanh-thu`, `mon-ban-chay`, `gio-cao-diem` (chỉ chủ quán, nhân viên bị 403).
- **Xuất Excel:** `Services/ReportExporter.cs` (nội dung 3 trang tính) + `Utilities/XlsxWriter.cs` (dựng file `.xlsx`) + `appHelpers.downloadFile` trong `wwwroot/js/app.js` (tải file).

---

## 2.1. Bố cục

```
┌─────────────────────────────────────────────────────────────┐
│ [Hôm nay ▾]  [⟳]  [⤓ Xuất Excel]                            │  bộ lọc (khung .filters-panel), dòng 7–72
├───────────────────┬───────────────────┬─────────────────────┤
│ Doanh thu thuần   │ Đơn đã thanh toán │ Giá trị đơn TB      │ Lãi gộp │  4 thẻ Bootstrap card (row-cols-md-2 row-cols-xl-4)
│ Tiền mặt · CK     │ Chờ TT · Đã hủy   │                     │
├───────────────────┴───────────────────┴─────────────────────┤
│ Biểu đồ doanh thu   Hôm nay, 23/11/2026                     │  RadzenChart (.chart-panel), dòng 150–207
├─────────────────────────────────────────────────────────────┤
│ Món bán chạy (top 5)                                        │  DataTable (.report-panel), dòng 209–228
└─────────────────────────────────────────────────────────────┘
```

### Các nút / ô trên trang

| Nút / ô | Dòng trong `Dashboard.razor` | Thiết kế | Bấm thì chạy (`Dashboard.razor.cs`) |
|---------|------------------------------|----------|-------------------------------------|
| Ô chọn khoảng thời gian | 11–19 | `<select class="form-select">`, danh sách `DatePresets.Options` | `OnDatePresetChanged` (dòng 137) |
| Nút Làm mới ⟳ | 21 | `Components/RefreshButton.razor`: `btn btn-outline-secondary`, biểu tượng `bi-arrow-clockwise`, đang tải thì thành vòng xoay `spinner-border` | `RefreshAll` (dòng 184) |
| Nút **Xuất Excel** | 24–31 | `btn btn-primary` + biểu tượng `bi-download`; khóa khi chưa có số liệu / đang tải / đang xuất, chữ đổi "Đang xuất…" | `ExportExcel` (dòng 334) |
| 2 ô Từ ngày / Đến ngày | 41–55 | `form-control type="date"` trong lưới `row g-2` (chỉ hiện khi chọn "Chọn khoảng ngày…") | — |
| Nút **Áp dụng** | 58 | `btn btn-outline-secondary` (nút submit của form) | `ApplyCustomRange` (dòng 166) |
| Hộp lỗi tải / lỗi xuất | 74–86 | `alert alert-danger` | — |

Trang **không** có bảng "Báo cáo theo ngày", bảng "Topping bán chạy" hay nút in PDF (đã bỏ theo yêu cầu chủ quán). Số liệu từng ngày xem bằng cách rê chuột vào cột biểu đồ hoặc trong file Excel.

---

## 2.2. Bộ lọc thời gian

Ô chọn dùng `DatePresets.Options` (`Utilities/DatePresets.cs`). Mốc nhanh áp dụng ngay; "Chọn khoảng ngày…" mở 2 ô Từ ngày / Đến ngày, chỉ lọc khi bấm **Áp dụng** (giống trang Đơn hàng, Kho).

| Lựa chọn | Khoảng gửi lên API | Biểu đồ |
|----------|--------------------|---------|
| **Hôm nay** (mặc định) | 00:00 → 23:59:59 hôm nay | Theo giờ, 00:00 → giờ hiện tại |
| Trong 24 giờ qua | Đầu giờ của 23 giờ trước → hết giờ hiện tại (đúng 24 khung giờ) | Theo giờ, 24 cột; cột 00:00 ghi thêm ngày |
| Trong 7 / 30 ngày qua | 00:00 của 7 / 30 ngày lịch gần nhất (tính cả hôm nay) → nay | Theo ngày |
| Chọn khoảng ngày… | 00:00 ngày đầu → 23:59:59 ngày cuối | 1 ngày → theo giờ; ≤ 62 ngày → theo ngày; dài hơn → theo tháng |

- Vì sao mặc định **Hôm nay**: chủ quán mở trang để xem hôm nay bán được bao nhiêu (giống Sapo, KiotViet). "24 giờ qua" lúc 8 giờ sáng vẫn gồm doanh thu tối hôm trước.
- **Không có "Tất cả thời gian"** (chủ quán quyết định 23/11/2026: quá chung chung cho báo cáo); xem khoảng dài thì dùng "Chọn khoảng ngày…".
- Từ 25/11/2026 trang Đơn hàng và Lịch sử kho dùng **cùng bộ lựa chọn và cùng mặc định "Hôm nay"** (`DatePresets.Options`, `DatePresets.Default`); mốc 7 / 30 ngày ở mọi trang đều là **ngày lịch**, tính cả hôm nay.
- Nút **Làm mới** (⟳): tải lại; nếu đang lọc khác "Hôm nay" thì đưa về Hôm nay — chữ gợi ý khi rê chuột đổi thành "Làm mới và về hôm nay" (`RefreshTitle`, dòng 72).
- Khoảng đang xem ghi gọn cạnh tiêu đề biểu đồ (`Describe` trong `.razor.cs`): "Hôm nay, 23/11/2026", "17/11 – 23/11/2026", "Từ 15:00 22/11/2026 đến nay".

---

## 2.3. Ba thẻ số liệu — công thức

Tất cả lấy từ một lần gọi `GET api/v1/bao-cao/doanh-thu` (backend `BaoCaoController.DoanhThu`).

**Tiền một đơn** (lưu lúc đặt đơn): `Tổng tiền = Σ (giá món theo size sau khuyến mãi + giá topping) × số lượng`.

| Thẻ | Công thức | Dòng phụ |
|-----|-----------|----------|
| **Doanh thu thuần** | **Tiền đã thu** (Σ tổng tiền các đơn có **giờ thu tiền** trong khoảng, kể cả đơn sau đó bị hủy hoàn tiền) − **tiền hoàn** (Σ tổng tiền các đơn có **giờ hoàn tiền** trong khoảng) | Tiền mặt · Chuyển khoản (tiền đã thu chia theo cách trả); có hoàn tiền thì thêm dòng "Đã hoàn tiền: −X (n đơn)" |
| **Đơn đã thanh toán** | Số đơn có giờ thu tiền trong khoảng (kể cả đơn sau đó hoàn tiền) | "Đơn tạo trong kỳ: chờ thanh toán · đã hủy" — đếm theo **giờ tạo đơn** (không có cột giờ hủy — P18) |
| **Giá trị đơn trung bình** | Tiền đã thu ÷ số đơn đã thanh toán, làm tròn đồng (0 đơn → 0 đ) | Không có |
| **Lãi gộp** (10/12/2026, quy trình kho 3.8) | Doanh thu thuần − tiền nguyên liệu đã dùng (tiêu hao theo đơn − hoàn kho) − tiền hàng xuất hủy, cộng từ `LichSuKho.ThanhTien` trong khoảng | Tiền nguyên liệu · Xuất hủy; Tiền nhập hàng (tiền đã chi, không dùng tính lãi). Có dòng chưa có giá → "Chưa đủ giá" |

**Hoàn tiền trừ vào ngày hoàn** (chủ quán Q7, P16–P17, 01/12/2026): đơn thu hôm qua, hôm nay hủy hoàn tiền → báo cáo **hôm qua không đổi** (vẫn tính tiền đã thu, món bán chạy, giờ cao điểm), báo cáo **hôm nay** trừ khoản hoàn. Nhờ vậy số của ngày đã chốt sổ không tự thay đổi về sau. Biểu đồ, bảng theo ngày / giờ, món bán chạy và theo hình thức đều là **tiền đã thu** (không âm); chỉ thẻ Doanh thu thuần và trang Tổng hợp của file Excel trừ tiền hoàn.

**Vì sao gọi là "doanh thu thuần"** (chủ quán xác nhận 23/11/2026): doanh thu bán hàng − các khoản giảm trừ (ở đây là tiền hoàn). Giá món đã trừ khuyến mãi, quán không thu thuế / phí dịch vụ, không giảm giá theo cả đơn. Đây **không** phải lợi nhuận (backend không có giá vốn nguyên liệu).

Ví dụ: hôm nay thu 6 đơn = 277.850 đ (tiền mặt 220.250 đ + chuyển khoản 57.600 đ), hoàn 1 đơn thu từ hôm qua 45.000 đ → doanh thu thuần 232.850 đ; trung bình 277.850 ÷ 6 = 46.308 đ.

---

## 2.4. Biểu đồ doanh thu

Vẽ bằng **`RadzenChart` + `RadzenColumnSeries`** của thư viện Radzen.Blazor (MIT) — `Dashboard.razor:179–203` (từ 02/12/2026, thay cho cột tự vẽ bằng CSS). Trục, lưới, nhãn và hộp số liệu khi rê chuột do thư viện vẽ. Tên cố định **"Biểu đồ doanh thu"** cho mọi khoảng lọc; có hoàn tiền thì cạnh tiêu đề ghi thêm "Tiền đã thu, chưa trừ hoàn tiền" (dòng 161–164).

| Thành phần | Cách hoạt động | Ở đâu |
|------------|----------------|-------|
| Dữ liệu | Danh sách `points` (`DongBaoCao`: `Moc`, `MocDayDu`, `DoanhThu`, `SoDon`), dựng trong `LoadAsync` bằng `HourPoints` / `DayOrMonthPoints` | `Dashboard.razor.cs:200, 264, 289` |
| Cột | `RadzenColumnSeries` `CategoryProperty="Moc"`, `ValueProperty="DoanhThu"`, rộng tối đa 28px (`RadzenColumnOptions MaxWidth="28"`), màu `#89543a` (= `--coffee-600`; thuộc tính SVG nên phải ghi mã màu) | dòng 180–194 |
| Hộp số liệu khi rê chuột | `TooltipTemplate`: mốc đầy đủ + doanh thu + số đơn; khung tooltip do `<RadzenChartTooltip />` trong `MainLayout` vẽ | dòng 186–192 |
| Trục tiền (trái) | `RadzenValueAxis Min=0 Max=axis.Top Step=axis.Step`, tiêu đề "Doanh thu (đ)". Mốc chia bằng `Utilities/AxisScale.For(max)` (có test `AxisScaleTests`): bước tròn 1 / 2 / 2,5 / 5 × 10ⁿ đ, tối đa 5 khoảng; nhãn gọn `200k đ`, `1,5tr đ` (`AxisLabel`, dòng 405) | dòng 198–201 |
| Trục thời gian | `RadzenCategoryAxis Formatter="CategoryLabel"`, tiêu đề "Thời gian". Giờ `HH:mm`, ngày `dd/MM`, tháng `MM/yyyy`; chữ **luôn nằm thẳng**; nhiều cột thì chỉ ghi khoảng 8 nhãn cách đều, **đếm ngược từ mốc cuối** nên giờ hiện tại / hôm nay luôn có chữ (04/12/2026) | dòng 195–197, `CategoryLabel` dòng 412 |
| Không có doanh thu | Không vẽ biểu đồ, chỉ hiện dòng "Chưa có doanh thu trong khoảng thời gian này" (đang tải lần đầu: "Đang tải biểu đồ…") | dòng 169–176 |
| Mốc 0 | Mọi giờ / ngày không bán vẫn có cột 0 để trục thời gian liền mạch | `HourPoints`, `DayOrMonthPoints` |
| Màu, phông | Biến Radzen trong khối `:root` "GIAO DIỆN RADZEN" đầu `app.css`; khung `.revenue-chart` | `app.css:480` |

---

## 2.5. Món bán chạy

Top 5 món (`mon-ban-chay?soLuong=5`), xếp theo số lượng. Cột Doanh thu = tiền món **gồm topping gọi kèm** (`TongDoanhThu`).

Bảng là `Components/DataTable` (bọc `RadzenDataGrid`) ở `Dashboard.razor:213–226`, chỉ để xem: `AllowPaging="false"`, `Selectable="false"`, không sắp xếp. Cột số căn phải; điện thoại (≤ 700px, `Narrow`) ẩn cột thứ hạng #.

---

## 2.6. Xuất Excel (.xlsx)

Nút **Xuất Excel** tải ngay file báo cáo cho **đúng khoảng đang xem** (không có hộp thoại, không còn CSV / PDF). Tên file theo kỳ báo cáo: `BaoCaoDoanhThu_20261123.xlsx` (một ngày) hoặc `BaoCaoDoanhThu_20261117-20261123.xlsx`. Lúc bấm, trang tải lại toàn bộ số liệu của khoảng đó (cả top 50 món) để mọi trang tính tính tới cùng một thời điểm.

File là **báo cáo số liệu** — không có chữ giải thích cách tính (chủ quán yêu cầu 23/11/2026). Nội dung file do `ReportExporter.Build` quyết định hoàn toàn; muốn đổi cấu trúc thì sửa ở đó.

Đầu mỗi trang tính: tên quán (+ địa chỉ, điện thoại nếu có — lấy từ mục `Receipt` trong `wwwroot/appsettings.json`, giống hóa đơn), tiêu đề, **Kỳ báo cáo: từ 00:00 17/11/2026 đến 15:02 23/11/2026** (mốc cuối không vượt quá lúc xuất), **Ngày lập**.

| Trang tính | Cột / nội dung |
|------------|----------------|
| Tổng hợp | **1. Doanh thu**: Khoản mục · Số tiền · Tỷ trọng — Tiền mặt, Chuyển khoản, **Tổng tiền đã thu** (dòng tổng), Tiền hoàn, **Doanh thu thuần** (= đã thu − hoàn), Giá trị trung bình / đơn. **2. Lãi gộp**: Trừ: tiền nguyên liệu đã dùng, Trừ: tiền hàng xuất hủy, **Lãi gộp**, Tiền nhập hàng (thiếu giá → "Chưa đủ giá"). **3. Đơn hàng**: đã thanh toán, chờ thanh toán (tạo trong kỳ), đã hủy (tạo trong kỳ), hoàn tiền trong kỳ |
| Doanh thu theo ngày | Ngày · Thứ · Số đơn · Tiền đã thu · Trung bình / đơn + dòng Tổng |
| Doanh thu theo giờ | Ngày · Khung giờ (09:00 – 10:00) · Số đơn · Tiền đã thu · Trung bình / đơn + dòng Tổng |
| Doanh thu theo tháng | Tháng · Số đơn · Tiền đã thu · Trung bình / đơn + dòng Tổng |
| Món bán chạy | Hạng · Tên món · Số lượng · Doanh thu món · Doanh thu topping kèm · Tổng doanh thu · Tỷ trọng (so với tổng tiền đã thu cả kỳ) + dòng Tổng |

- Số tiền là **số thật** (`#,##0 đ`), ngày / tháng là **ô ngày thật** (`dd/mm/yyyy`, `mm/yyyy`) → lọc, sắp xếp, vẽ biểu đồ trong Excel được.
- **Tỷ trọng** (`0.0%`) chỉ có ở Tổng hợp (cơ cấu tiền mặt / chuyển khoản) và Món bán chạy (món đóng góp bao nhiêu % tiền đã thu). Không có ở trang theo giờ / ngày / tháng (cột doanh thu đã đủ so sánh, 24 giờ / 30 ngày toàn "0,0%" gây rối) — chủ quán chọn 23/11/2026.
- Dòng Tổng, cột Trung bình / đơn ở trang theo mốc và tỷ trọng ở Tổng hợp là **công thức** (`SUM`, `ROUND`, `IF`) → sửa số thì Excel tự tính lại.
- Dòng tiêu đề cột được cố định khi cuộn.
- `XlsxWriter` tự dựng file Office Open XML bằng `System.IO.Compression` (không thêm thư viện). Đã kiểm tra: `OpenXmlValidator` của Microsoft 0 lỗi, mở đúng trong WPS Spreadsheets và Microsoft Excel (chủ quán mở thử bản báo cáo số liệu 23/11/2026).

---

## 2.7. Tìm nhanh

| Muốn tìm | Gõ Ctrl+Shift+F |
|----------|-----------------|
| Mốc mặc định / danh sách lựa chọn | `DefaultPreset` (= `DatePresets.Default`), `DatePresets.Options` |
| Khoảng thời gian của từng mốc | `RangeOf` |
| Chữ khoảng ngày cạnh tiêu đề biểu đồ | `Describe` |
| Trục tiền | `Utilities/AxisScale` (`For`, `Compact`, `Label`) |
| Biểu đồ | `RadzenChart`, `RadzenColumnSeries`, `CategoryLabel`, `AxisLabel` |
| Nút Làm mới dùng chung | `Components/RefreshButton.razor` |
| Xuất Excel | `ExportExcel`, `ReportExporter.Build`, `XlsxWriter` |
