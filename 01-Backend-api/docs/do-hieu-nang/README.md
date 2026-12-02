# Đo hiệu năng với 1 triệu đơn hàng (23/11/2026)

Mục đích: kiểm chứng hệ thống chạy thế nào khi quán hoạt động khoảng 1 năm. Đo trên **bản sao** `QuanCaPheDB_Bench`, không đụng DB thật.

## Dữ liệu thử
- **1.000.010 đơn**, trải đều 365 ngày (khoảng 2.740 đơn mỗi ngày, 07:00–21:30). 95% đã thu tiền, 5% đã hủy.
- **2.500.012 dòng món** (1–4 món mỗi đơn) và **1.000.007 dòng topping** (khoảng 40% số ly có topping).
- Dung lượng: DonHang 129 MB, ChiTietDonHang 164 MB, ChiTietDonHang_Topping 77 MB. Tổng khoảng 480 MB tính cả index.
- Máy: laptop, SQL Server 2022 Developer, API chạy Release. Mỗi thao tác gọi 1 lần làm nóng rồi 5 lần, lấy trung vị.

## Kết quả (ms, trung vị)

| Thao tác | Ban đầu | + index | + index + sửa code |
|---|---:|---:|---:|
| Danh sách trang 1 (mới nhất) | 2.550 | 255 | 276 |
| Sắp xếp tổng tiền cao → thấp | 4.152 | 249 | 266 |
| Sắp xếp tổng tiền thấp → cao | 4.267 | 2.917 | 265 |
| Sắp xếp mã đơn giảm dần | 1.103 | 165 | 265 |
| Trang 25.000 (rất xa) | 3.663 | 3.296 | 898 |
| Lọc hôm nay | 1.308 | 10 | 11 |
| Lọc đã thu trong 7 ngày | 1.281 | 13 | 19 |
| Tìm mã đơn 523456 | 2.088 | **12.979** | **22** |
| Trang 100 đơn | 2.461 | 353 | 302 |
| Chi tiết 1 đơn | 284 | 17 | 6 |
| Báo cáo doanh thu hôm nay | 169 | 294 | 197 |
| Báo cáo doanh thu cả năm | 4.734 | 5.280 | 882 |
| Món bán chạy cả năm | 1.645 | 1.851 | 1.559 |
| Topping bán chạy cả năm | 838 | 887 | 826 |
| Giờ cao điểm cả năm | 291 | 567 | 219 |

Dữ liệu trả về web luôn chỉ khoảng 0,5–82 KB mỗi lần gọi; không có request nào lỗi.

## Nguyên nhân và cách sửa
1. **Thiếu index** (sửa bằng `database/ToiUuHieuNang_20261123.sql`). SQL Server không tự tạo index cho khóa ngoại `ChiTietDonHang.MaDonHang`, nên mỗi lần nạp món của một đơn phải quét 2,5 triệu dòng. Lọc theo thời gian và sắp xếp theo tổng tiền cũng quét cả bảng.
2. **Tìm kiếm `MaDonHang.ToString().StartsWith()`**: không dùng được index. Thêm index còn làm kế hoạch thực thi tệ đi (2 giây lên 13 giây). Viết lại thành các khoảng số (`Common/TimKiemDonHang.cs`), giữ nguyên nghĩa "mã bắt đầu bằng".
3. **Sắp xếp hai cột ngược chiều** (`TongTien ASC, MaDonHang DESC`) cần index riêng, `IX_DonHang_TongTien_MaGiam`.
4. **`Include` + `AsSplitQuery` lặp lại lọc / sắp xếp / OFFSET ở mỗi bảng con.** Sửa thành 2 bước: lấy mã đơn của trang trước, rồi mới nạp chi tiết theo khóa chính.
5. **Báo cáo doanh thu tải mọi đơn đã thu về RAM của API.** Sửa thành `GROUP BY` ngày và hình thức thanh toán ngay trong SQL.
6. **Web Admin** bỏ nhánh tự tải tới 2.000 đơn để sắp xếp ở trình duyệt.

## Giới hạn còn lại
- Không lọc gì thì `COUNT(*)` trên 1 triệu dòng mất khoảng 190 ms trên máy này, nên danh sách mặc định vẫn ở khoảng 250 ms.
- Báo cáo cả năm, món và topping bán chạy phải cộng gần 1 triệu dòng mỗi lần mở (0,8–1,6 giây). Muốn nhanh hơn thì cần bảng tổng hợp theo ngày, cập nhật khi thanh toán.
- Trang rất xa (OFFSET lớn) khoảng 0,9 giây; phân trang keyset sẽ xử lý, nhưng đổi hợp đồng API (không nhảy thẳng được tới trang N).

## Đợt 3 — mốc đo theo luật hiện tại (01/12/2026, việc T0.1)

Đợt 23/11 đo trên code trước Module 5 (trừ kho lúc thu tiền). Từ 01/12, DB thử được dựng lại theo schema hiện tại để làm **mốc** cho kế hoạch `03-Web-Admin/docs/ke-hoach-toi-uu-du-lieu-lon.md`.

**Dữ liệu:** bản sao `QuanCaPheDB` (đã có Module 5) + `ToiUuHieuNang_20261123.sql`, **không** có index phụ của `LichSuKho`, RCSI tắt (đúng như DB thật sẽ có khi chạy đủ script chính thức). Sinh 999.708 đơn trong 365 ngày tới lúc chạy theo luật mới: trừ kho lúc bắt đầu pha; 90% thu + phục vụ, 2% thu rồi hủy hoàn tiền (một nửa hoàn sang hôm sau), 5% hủy chưa thu (40% trong số đó đã pha), đơn chờ trong 2 ngày gần nhất. 2.499.333 dòng món, 999.717 dòng topping, khoảng 5,12 triệu dòng lịch sử kho, khoảng 1,4 GB. Sinh mất ~10 phút.

**Đối soát trên DB thử:** `doi-soat-kho.sql` KHỚP; `doi-soat-bao-cao.sql` ngày 30/11 = API từng số (doanh thu thuần 294.403.400 đ, hoàn 6.863.000 đ, 2.524 đơn đã thu, 59 đơn hoàn).

**Kết quả** (ms trung vị của 5 lần, API Release cổng 3100; mốc `ket-qua-moc-20261201.tsv`, sau từng việc `ket-qua-sau-<việc>.tsv`):

| Thao tác | Mốc | Sau T1.1 | Việc xử lý |
|---|---:|---:|---|
| Bắt đầu pha (trừ kho) | 426 | **19** | T1.1 (tra `LichSuKho` theo mã đơn) |
| Hủy đơn chờ phục vụ | 410 | **13** | T1.1 (như trên, trong `HoanKho`) |
| Nhập kho 1 nguyên liệu | 572 | **110** | T1.1, còn T2.1 (`Mot` tính cả kho) |
| Kho: danh sách nguyên liệu / 1 nguyên liệu | 617 / 572 | **95 / 102** | T1.1, còn T2.1 |
| Lịch sử kho Hôm nay / 30 ngày (trang 1) | 799 / 1.320 | **10 / 103** | T1.1 |
| Lịch sử kho 1 năm trang 1 / trang 10.000 | 3.736 / 3.929 | 1.304 / 1.664 | T2.2 |
| Lịch sử kho 1 nguyên liệu 30 ngày / xuất hủy 1 năm | 885 / 1.811 | **24 / 8** | T1.1 |
| Dò đơn mới không lọc → lọc từ hôm qua | 259 → 17 | 174 → 23 | T4.1 |
| Tablet: thực đơn sắp bán chạy 30 ngày | 355 | 334 | Xem dưới |
| Đơn: chờ phục vụ | 91 | 110 | Theo dõi |
| Báo cáo doanh thu 1 năm / món 1 năm / topping 1 năm | 2.403 / 1.394 / 755 | 2.550 / 1.394 / 779 | T3 |
| Báo cáo doanh thu Hôm nay / 30 ngày, giờ cao điểm 1 năm | 196 / 373 / 156 | 203 / 381 / 152 | — |
| Đơn: trang 1 Hôm nay, lọc 7 ngày, tìm mã, chi tiết | 7–20 | 8–28 | Tốt (chênh lệch là nhiễu đo) |
| Đơn: trang 25.000 | 897 | 853 | Chấp nhận (OFFSET) |

**T2.1 — `KhoService.Mot` chỉ tính 1 nguyên liệu** (trung vị 5 lần, API Release; DB thử sau T1.2): xem 1 nguyên liệu 102 → **39 ms**, nhập kho 1 nguyên liệu 110 → **51 ms**; danh sách cả kho không đổi đường code (~95–117 ms). Đích ≤ 30 ms chưa đạt: phần còn lại là truy vấn tiêu hao 7 ngày của nguyên liệu đó (~29 ms SQL) — chấp nhận, không thêm index (xem INCLUDE đã loại ở T1.1). JSON `GET nguyen-lieu/{id}` khớp dòng tương ứng của `GET nguyen-lieu` 9/9; tiêu hao trung bình ngày khớp SQL tính lại 9/9.

**T2.2 — lịch sử kho khoảng dài: plan của câu đếm bị dùng lại.** EF 8 đã cắt trang trước khi nối bảng nên tải 2 bước không giúp. Chỗ chậm là `COUNT(*)` (5,1 triệu dòng): plan lập cho "Hôm nay" bị dùng lại cho "1 năm" → 1.250 ms, plan đúng → 226 ms (`sys.dm_exec_query_stats`). Sửa: `Common/RecompileInterceptor.cs` + `TagWith` cho câu đếm. Sau sửa (xóa bộ đệm plan, mở Hôm nay trước): 1 năm trang 1 1.184–1.282 → **250 ms**, trang 10.000 1.567 → 614 ms, Hôm nay 10–14 → 19–24 ms (lập plan mỗi lần).

**T3.1 / T3.2 — indexed view cho báo cáo. Kết quả cuối (Q-10 = B): chỉ giữ `vw_BC_DoanhThuGio`** (xem cuối mục). Diễn biến:

**T3.1 — lần đầu 3 view (`vw_BC_DoanhThuGio`, `vw_BC_MonNgay`, `vw_BC_ToppingNgay`).** Khớp bảng gốc từng dòng (0 lệch, cả trước và sau thử tải), dựng 9 s, cả 3 view ~1,3 MB.
- Lần đầu thử tải (`thu-tai-view-*.tsv`): thu tiền p50 127 ms → **12–20 s**, dashboard năm → 16–24 s; RCSI không chữa (thu tiền vẫn ~20–22 s) (`thu-tai-view-rcsi-*.tsv`). Nguyên nhân: khi biết mã đơn cụ thể (tham số của `sp_ThanhToan`), plan cập nhật view nối toàn bộ `ChiTietDonHang` × `ChiTietDonHang_Topping` rồi mới lọc → ~2,6 s mỗi lần thu (lần thử lúc lập kế hoạch dùng biến cục bộ nên không lộ). Cập nhật thống kê / thêm INCLUDE không chữa.
- Sửa (người dùng chọn Q-9 = A): `OPTION (LOOP JOIN)` cho câu UPDATE của `sp_ThanhToan` → thu tiền 1–2 ms (không tải, plan đã có; lần đầu ~100 ms do biên dịch); sửa món / đặt món / hủy / hoàn tiền đo với tham số cụ thể: 0–2 ms.
- Thử tải sau sửa (`thu-tai-view-loop-*.tsv`), p50 ms, so với T1.2 chưa có view: áp lực — đặt món 161 → 165, pha 134 → 142, **thu tiền 127 → 224**, 1.173 → 958 vòng; quán đông — 104 → 118, 59 → 67, **56 → 101**, 264 → 262 vòng; 0 lỗi, 0 deadlock. Dưới áp lực các báo cáo năm (vẫn đọc bảng gốc tới T3.2) cũng chậm thêm: món 3.898 → 4.138, topping 1.936 → 2.083, lịch sử kho 514 → 637 ms. Thu tiền dưới tải chậm hơn ~45–100 ms — **chưa đạt đích "không chậm hơn mốc quá 10%"**, chấp nhận theo Q-9 do các lần thu cùng giờ cập nhật chung một dòng tổng của view; đo lại ở T5 sau khi báo cáo chuyển sang đọc view (T3.2).
- **T3.2, thử tải lộ ra `LOOP JOIN` không ổn định** (`thu-tai-t32-*.tsv`): plan của `sp_ThanhToan` do API biên dịch với mã đơn mới nhất quét toàn bộ `ChiTietDonHang` cho view topping và ước lượng 1,3 triệu dòng món cho 1 đơn → mỗi lần thu 7–30 s (trung bình 17,6 s, 5 triệu trang). Gợi ý chỉ ép kiểu nối, không ép cách tìm dòng. → **Bỏ 2 view có nối bảng và gợi ý** (Q-10 = B); script vá xóa 2 view nếu đã có.
- **Kết quả cuối (B):** `sp_ThanhToan` bản gốc ổn định — buộc biên dịch lại với 5 mã đơn khác nhau (3 mới nhất, 2 cũ nhất): lần đầu 31–37 ms, dùng lại 0–1 ms; sau 90 s tải: trung bình 12 ms, 33 trang / lần. Thử tải (`thu-tai-t32b-*.tsv`) p50: áp lực — thu tiền **133 ms** (chưa có view 127), giờ cao điểm năm 28 ms (trước ~500); quán đông — thu tiền **75 ms** (56), giờ cao điểm năm 42 ms; 0 lỗi, 0 deadlock. Báo cáo không tải: giờ cao điểm năm ~31 ms, doanh thu năm 460–770 ms (còn phần đếm đơn theo giờ tạo đọc bảng gốc, xem kế hoạch Q-11).
- **Đúng số liệu T3.2:** 15 khoảng × 4 API so với code cũ: 60/60 giống hệt (lúc chưa có đơn mới); sau thử tải, 39 kết quả của khoảng quá khứ vẫn khớp, 21 của khoảng có hôm nay khác do đơn mới — doanh thu + giờ cao điểm 15/15 khoảng khớp SQL tính trực tiếp trên bảng gốc. Đơn thu đúng 00:00:00.000: mốc `.999` tính đơn đó, `.997` không — khớp SQL.
- **Chưa thể nói báo cáo năm dưới tải đã tốt hơn.** So với bản 3 view có gợi ý (`thu-tai-view-loop-*`), p50 dưới tải của các báo cáo vẫn đọc bảng gốc lại chậm hơn:

| Báo cáo 1 năm (p50 ms) | Áp lực: 3 view → B | Quán đông: 3 view → B |
|---|---:|---:|
| Doanh thu | 1.290 → 1.549 (p95 1.861 → 6.382) | 475 → 773 |
| Món bán chạy | 4.138 → 10.942 | 1.401 → 3.701 |
| Topping bán chạy | 2.083 → 2.772 | 783 → 1.070 |
| Giờ cao điểm | 596 → **28** | 176 → **42** |

  Nguyên nhân khả dĩ: món / topping không còn view nên đọc bảng gốc như trước 3 view, cộng với plan bị dùng lại (số 3.701 ms trùng đúng số "plan lập cho Hôm nay" ở dưới); doanh thu còn phần đếm đơn theo giờ tạo (Q-11 — đã xử lý 02/12, xem mục Q-11). Món / topping đo lại ở T5 sau khi gắn RECOMPILE.
- **Plan dùng lại ở món / topping bán chạy (có từ trước, để T5):** 1 năm khi plan lập cho 1 năm: món 1,35–1,4 s, topping 0,66–0,83 s; khi plan lập cho "Hôm nay" rồi dùng lại: món 3,7 s, topping 1,0–1,1 s.

**Q-11 (02/12) — đếm đơn theo giờ tạo trong báo cáo doanh thu.** `IX_DonHang_ThoiGianTao` thêm INCLUDE `(TrangThaiThanhToan)` + `TagWith(RecompileInterceptor.Tag)` cho câu đếm. Câu đếm (SQL, tốt nhất 3 lần) 1 / 7 / 30 / 365 ngày: trước 157 / 154 / 174 / 435 ms (plan lập cho 1 ngày, trường hợp thường gặp) → sau **8 / 15 / 48 / 172 ms**. Chỉ INCLUDE mà không RECOMPILE thì 1 năm chậm đi (761 ms) → bắt buộc đi kèm. API doanh thu: 1 ngày 228 → 22 ms, 7 ngày → 29, 30 ngày 243 → 71, 1 năm 731 → **265 ms**. Index 17,8 → 25,9 MB. Thu tiền: 0,69 vs 0,77 ms / lần (SQL, có / không INCLUDE — như nhau); dưới tải quán đông p50 123 ms rồi 70 ms ở lượt lặp lại (`thu-tai-q11-thuc*.tsv`) → nhiễu. Đối chiếu: 59/60 báo cáo giống hệt trước, 1 khác thứ tự 2 topping bằng nhau tuyệt đối; danh sách đơn (lọc ngày, lọc trạng thái) và thực đơn tablet "bán chạy" giống hệt. Dashboard năm (4 API gọi song song bằng curl, không tải, ngay sau bước đối chiếu gọi khoảng nhỏ trước) còn ~4,8 s: gần hết là món bán chạy chạy với plan lập cho khoảng nhỏ (3,7 s — xem "Plan dùng lại" ở trên); con số ~0,9 s ở câu Q-11 của kế hoạch là lúc plan món lập cho 1 năm. Dưới tải quán đông, món bán chạy năm p50 3.488 ms (lượt 1) / 1.411 ms (lượt 2) — cũng tùy plan. Xử lý ở T5.

**T5 (02/12) — plan dùng lại ở các truy vấn theo khoảng ngày.** Đo qua API (DB thử, Release): xóa bộ đệm plan (`DBCC FREEPROCCACHE`), gọi khoảng nhỏ (1 ngày 01/12) 2 lần rồi 1 năm 5 lần, và ngược lại; mỗi bản 2 lượt. Số API dao động mạnh vì CPU máy (plan song song 12 luồng) nên kết luận theo Query Store (thời gian SQL trung bình mỗi plan).
- **Món / topping bán chạy — gắn `TagWith(RecompileInterceptor.Tag)`** cho 3 truy vấn (món, tiền topping theo món, topping). Trước: món 1 năm (API) 3,0–4,4 s khi plan lập cho 1 ngày, 1,0–1,5 s khi lập cho 1 năm; ngược lại 1 ngày 0,84–1,06 s khi dùng plan 1 năm (0,39–0,44 s khi đúng plan); topping 1 năm 0,72–1,1 s ↔ 0,5–0,87 s. Query Store: câu món 1 năm plan dùng lại 1.845 ms trung bình (tối đa 5,4 s), plan đúng 686 ms. Sau: không còn phụ thuộc thứ tự — câu món 1 năm 598 ms, tiền topping 710 ms, topping 723 ms; 1 ngày 150 / 299 / 308 ms (SQL); API món 1 năm 1,3–1,9 s, topping 0,65–1,1 s. Kết quả API khớp SQL tính trực tiếp 8/8 (1 ngày, 30 ngày, 1 năm, khoảng giữa giờ × 2 API).
- **Còn chưa đạt:** món / topping 1 ngày vẫn ~0,15–0,3 s SQL vì kế hoạch chọn quét cả `ChiTietDonHang` (~21–29 nghìn trang) thay vì tìm theo `IX_ChiTietDonHang_MaDonHang` (index không có cột món / số lượng → tra ngược từng dòng). Muốn hết phải thêm index phủ hoặc tổng hợp theo ngày → đổi hướng, cần hỏi; chưa làm.
- **Danh sách đơn (`DonHangController.DanhSach`) — không gắn.** Câu đếm theo `ThoiGianTao` (1 luồng), Query Store: plan lập cho 1 ngày trung bình 143 ms / tối đa 253 ms, plan lập cho 1 năm 78 / 136 ms (trung bình gồm cả các lần gọi 1 ngày, 1–2 ms ở cả hai plan); API 1 năm 131–285 ↔ 97–229 ms. Lệch ~60–100 ms chỉ ở khoảng 1 năm (hiếm), còn đây là đường nóng (trang mặc định Hôm nay + dò đơn mới mỗi chuông) — `OPTION (RECOMPILE)` sẽ thêm chi phí biên dịch cho mọi lượt dò → giữ nguyên. Lọc `PAID` tương tự (128 / 220 ↔ 81 / 131 ms).
- **Thực đơn tablet bán chạy (`MenuService.SoLuongDaBan`) — không gắn.** Chỉ được gọi với đúng 30 ngày gần nhất (`MonController`), độ rộng khoảng không đổi → không có lệch giữa khoảng nhỏ / lớn. Chậm (~330 ms) là do phải cộng 30 ngày chi tiết đơn (Q-7, chưa trả lời).

**T5 (02/12) — đo lại toàn bộ trên DB thử dựng mới.** Dựng lại từ DB thật (sao `COPY_ONLY`) + `ToiUuHieuNang_20261123.sql` + `ToiUuDuLieuLon_20261201.sql` (đủ schema sẽ chạy lên DB thật ở T1.3), rồi sinh 997.873 đơn, 2.494.591 dòng món, 5.271.276 dòng kho (13,5 phút). Đối soát: `doi-soat-kho.sql` KHỚP; ngày 01/12 API = `doi-soat-bao-cao.sql` từng số (doanh thu thuần 298.399.600 đ, hoàn 4.669.000 đ, 2.530 đơn đã thu, 59 đơn hoàn, 6 món, 3 topping). Kết quả `ket-qua-t5.tsv` (trung vị 5 lần, ms):

| Thao tác | Mốc T0.1 | Sau T1.1 | **T5** |
|---|---:|---:|---:|
| Bắt đầu pha / hủy đơn chờ / nhập kho 1 nguyên liệu | 426 / 410 / 572 | 19 / 13 / 110 | **16 / 13 / 62** |
| Kho: danh sách / 1 nguyên liệu | 617 / 572 | 95 / 102 | **111 / 42** |
| Lịch sử kho Hôm nay / 30 ngày / 1 nguyên liệu 30 ngày / xuất hủy 1 năm | 799 / 1.320 / 885 / 1.811 | 10 / 103 / 24 / 8 | **9 / 109 / 26 / 14** |
| Lịch sử kho 1 năm trang 1 / trang 10.000 | 3.736 / 3.929 | 1.304 / 1.664 | **297 / 648** |
| Báo cáo doanh thu Hôm nay / 30 ngày / 1 năm | 196 / 373 / 2.403 | 203 / 381 / 2.550 | **25 / 104 / 762** |
| Giờ cao điểm 1 năm | 156 | 152 | **22** |
| Món / topping bán chạy 1 năm (top 50) | 1.394 / 755 | 1.394 / 779 | **2.159 / 943** (xem dưới) |
| Đơn: dò đơn mới (từ hôm qua) / trang 1 Hôm nay / lọc PAID 7 ngày / tìm mã / chi tiết | 17 / 16 / 20 / 15 / 7 | 23 / 28 / 17 / 13 / 8 | 18 / 20 / 19 / 12 / 7 |
| Đơn: trang 1 không lọc / trang 25.000 / chờ phục vụ | 265 / 897 / 91 | 250 / 853 / 110 | 275 / 919 / 94 (không đổi, ngoài phạm vi) |
| Tablet: thực đơn bán chạy 30 ngày | 355 | 334 | 325 (Q-7) |

- **Món / topping 1 năm chậm hơn mốc khi đo không tải** (1.394 → 2.159 ms): mốc đo với plan đã lập sẵn đúng cho 1 năm; giờ mỗi lần lập plan mới. Đo SQL câu món 1 năm: RECOMPILE 1,25–1,33 s (trong đó ~0,3 s lập plan), plan lập sẵn cho 1 năm 0,95–1,05 s, plan 1 ngày bị dùng lại **4,7–6,0 s**. API món chạy 2 câu (món + tiền topping) nên chịu ~2 lần chi phí lập plan. Đổi ~0,3–0,7 s ở trường hợp tốt lấy việc bỏ trường hợp xấu 3–6 s.
- **Doanh thu 1 năm 762 ms (Q-11 đo 265 ms) — chưa đạt.** Câu đếm đơn theo giờ tạo: plan quét `IX_DonHang_TrangThai_ThoiGianTao` (đã sắp theo trạng thái → gộp không cần sắp), chi phí ước lượng **4,99 — ngay dưới ngưỡng song song 5** → chạy 1 luồng 0,48–0,83 s (3.287 trang). Lúc đo Q-11 ước lượng nằm trên ngưỡng nên chạy song song (172 ms). Kết quả phụ thuộc thống kê → không ổn định; chưa sửa (cần hỏi). Phần tiền hoàn (~20 nghìn đơn hoàn / năm) 70–120 ms tùy plan (quét song song 11,5 nghìn trang hoặc tra ngược 20 nghìn dòng): index lọc `IX_DonHang_GioHoanTien` không có `TongTien`.
- **Dashboard năm (4 API song song, không tải): 4,1–6,8 s — chưa đạt đích ≤ 300 ms.** Món / topping đọc bảng gốc (Q-10 = B) mỗi câu ~1 s và 4 API cùng chạy song song 12 luồng tranh CPU. Đích 300 ms không đạt được nếu món / topping còn đọc bảng gốc.

Thử tải 90 s (p50 ms; `thu-tai-t5-*.tsv`), 0 lỗi, 0 deadlock mọi lượt:

| Thao tác | Áp lực (6 quầy + 3 dashboard) T1.2 → T5 | Quán đông (10 quầy nghỉ 0–6 s + 1 dashboard) T1.2 → T5 lượt 1 / 2 / 3 |
|---|---:|---:|
| Đặt món | 161 → 97 | 104 → 126 / 200 / 117 |
| Bắt đầu pha | 134 → 82 | 59 → 64 / 122 / 75 |
| **Thu tiền** | 127 → **78** | 56 → **47 / 120 / 72** |
| Doanh thu 1 năm | 1.189 → 1.412 | 447 → 389 / 650 / 454 |
| Món bán chạy 1 năm | 3.898 → 4.964 | 1.397 → 2.099 / 3.654 / 2.521 |
| Topping 1 năm | 1.936 → 2.541 | 761 → 1.062 / 1.940 / 1.319 |
| Giờ cao điểm 1 năm | 508 → 172 | 153 → 36 / 101 / 72 |
| Lịch sử kho 1 năm | 514 → 514 | 257 → 307 / 485 / 320 |

- Thu tiền quán đông: 3 lượt liền nhau cho 47 / 120 / 72 ms; lượt 2 chậm gấp ~2 mọi thao tác (kể cả đặt món, không liên quan view) → nhiễu của máy. Trung vị 72 ms so với mốc 56 ms (+29%) → **chưa thể nói đạt đích ≤ +10%**; với nhiễu này máy đo không phân biệt được chênh lệch 10%. Áp lực thu tiền 127 → 78 ms (tốt hơn mốc; DB mới dựng nhỏ hơn DB T1.2 vài nghìn đơn). Món / topping năm dưới tải chậm hơn T1.2 (quán đông 1.397 → 2.099–3.654 ms) do chi phí lập plan mỗi lần (xem trên) cộng tranh CPU.

**Q-13 (02/12) — bảng tổng hợp món / topping theo ngày thu tiền** (người dùng giao tự chọn hướng "tối ưu và dễ quản lý nhất"). `database/TongHopBanChay_20261202.sql`: `BC_MonNgay` (ngày, món), `BC_ToppingNgay` (ngày, topping); `sp_ThanhToan` cộng dồn đơn vừa thu trong cùng transaction; chạy lại script = dựng lại từ bảng gốc (3 s cho 1 triệu đơn; 2.190 + 1.095 dòng / năm, ~330 KB). API đọc ngày trọn từ bảng, giờ lẻ từ bảng gốc (`KhoangBaoCao`); bỏ RECOMPILE ở món / topping (bảng gốc giờ chỉ còn phần < 1 ngày).
- **Tốc độ (API, không tải):** món 1 năm (top 50) 2.159 → **7–26 ms**, topping 1 năm 943 → **5 ms**, món Hôm nay / 30 ngày 4–8 ms; "24 giờ" (2 phần giờ lẻ, đọc bảng gốc) món ~0,2 s, topping ~0,13 s. **Dashboard năm 4 API song song 4,1–6,8 s → 0,43–0,55 s** (còn lại chủ yếu là câu đếm đơn theo giờ tạo, Q-12 — chưa đạt đích 0,3 s); dashboard 30 ngày 0,28–0,31 s.
- **Thu tiền:** SQL 0–2 ms / lần như trước (20 đơn, lần đầu có lập plan 60–95 ms như trước). Thử tải chỉ ghi 60 s (6 quầy, xen kẽ thủ tục cũ / mới / cũ / mới): thu tiền p50 26 / **23** / 23 / **25** ms → không chậm thêm. 10 quầy liên tục 60 s: 2.030 lần thu, 0 lỗi, 0 deadlock, bảng tổng hợp vẫn khớp bảng gốc.
- Thử tải 90 s (`thu-tai-q13-*.tsv`): quán đông thu tiền p50 59 / 86 ms (T5: 47 / 120 / 72), món năm 21 ms, topping năm 14–15 ms, 0 lỗi / 0 deadlock. Áp lực: thu tiền 199 ms (T5 78) vì dashboard nhanh nên 3 luồng đọc chạy 160 vòng thay vì 27 (CPU bão hòa, mọi thao tác chậm theo) — kịch bản chỉ ghi ở trên cho thấy thủ tục mới không thêm chi phí.
- **Đúng số liệu:** API = SQL tính trực tiếp 28/28 (14 khoảng: ngày trọn, giờ lẻ, `.999` / `.001`, chỉ đầu / chỉ cuối, không lọc × 2 API); `doi-soat-bao-cao.sql` thêm mục kiểm bảng tổng hợp = bảng gốc mọi ngày (10 s trên 1 triệu đơn). CSDL kiểm thử tạo mới từ `QuanCaPheDB.sql`: 30 đơn mẫu, `thu-dong-thoi.ps1` TẤT CẢ ĐẠT, báo cáo hôm nay API = SQL, bảng tổng hợp KHỚP.
- Quy tắc vận hành: script hay công cụ nào ghi thẳng đơn đã thu vào bảng gốc (không qua `sp_ThanhToan`) thì sau đó chạy lại script vá để dựng lại; đối soát lệch cũng vậy.

**T1.1 — các phương án đã đo rồi loại (SQL trên DB thử):**
- `IX_LichSuKho_NguyenLieu_ThoiGian` có INCLUDE `(LoaiGiaoDich, SoLuongThayDoi)`: dự báo 1 nguyên liệu 29 → 13 ms nhưng index 108 → 314 MB/năm → không dùng.
- `IX_ChiTietDonHang_MaDonHang` INCLUDE `(MaChiTietMon, SoLuong)` cho thực đơn tablet "bán chạy": trang đọc 21.082 → 6.819 nhưng thời gian không đổi (~860 ms SQL, CPU): kế hoạch nối băm cả 2,5 triệu dòng món → không dùng. Cách đúng là tổng hợp theo ngày tạo (đề xuất Q-7 trong kế hoạch).

**T1.2 — thử `READ_COMMITTED_SNAPSHOT` (RCSI): không bật.** `thu-tai.py` chạy 90 giây, đọc và ghi cùng lúc trên DB thử đã có index T1.1 (`thu-tai-rcsi-*.tsv`). Số liệu p50 (ms), tắt → bật:

| Kịch bản | Đặt món | Bắt đầu pha | Thu tiền | Dashboard doanh thu năm | Deadlock |
|---|---|---|---|---|---|
| Áp lực: 6 quầy liên tục + 3 người xem dashboard năm | 161 → 189 | 134 → 160 | 127 → 149 | 1.189 → 1.394 | 0 / 0 |
| Quán đông: 10 quầy nghỉ 0–6 s + 1 người xem dashboard năm | 104 → 120 | 59 → 63 | 56 → 67 | 447 → 532 | 0 / 0 |

- Không lỗi, không deadlock ở cả hai chế độ. Deadlock của đợt 23/11 (code trước Module 5) **không tái hiện được** trên schema hiện tại (index 23/11 + T1.1); nguyên nhân gốc lúc đó chưa xác định rõ.
- Lượt bật chậm hơn lượt tắt khoảng 7–20% (lịch sử kho ~40%). Mỗi chế độ chỉ một lượt, chạy nối tiếp, DB lớn dần qua các lượt → chênh lệch này chưa tách khỏi nhiễu; kết luận chắc chắn là **không thấy lợi** → không đưa vào script vá.
- Giới hạn: ở kịch bản áp lực CPU máy đã bão hòa (bắt đầu pha 134 ms so với 19 ms khi chạy một mình) nên chờ khóa có thể bị CPU che. **Xem lại RCSI khi:** log backend có lỗi deadlock (SQL 1205) / hết giờ chờ, đơn hàng chậm rõ lúc chủ quán mở báo cáo dài, hoặc báo cáo vượt ~5 s (dữ liệu nhiều năm). Đo lại thì chạy xen kẽ tắt / bật / tắt.
- Sau T1.2 DB thử đã khác mốc T0.1 (thêm vài nghìn đơn, mỗi nguyên liệu nhập bù 6 × 1.000.000) → trước khi đo T5 so với mốc, dựng lại DB thử.
- Lượt đầu tiên lúc tắt (`thu-tai-rcsi-tat.tsv`: đặt món p50 47 ms, 2.333 vòng) không lặp lại được (lượt sau 161 ms, 1.173 vòng) → coi là ngoại lệ, chỉ so các lượt `-2` / `-thuc` chạy liền nhau.
- Đo lại khi tải đổi nhiều (thêm chi nhánh, nhiều máy đọc báo cáo cùng lúc): `python -X utf8 thu-tai.py <nhãn> --giay 90 --ghi 6 --doc 3 [--nghi 6]`.

## Làm lại phép đo
1. Dựng DB thử từ DB thật: `BACKUP DATABASE QuanCaPheDB TO DISK = ... WITH COPY_ONLY`, rồi `RESTORE ... QuanCaPheDB_Bench WITH MOVE ...` (xóa bản thử cũ trước). Chạy các script vá chính thức (ví dụ `ToiUuHieuNang_20261123.sql`, đổi dòng `USE` sang `QuanCaPheDB_Bench`) để DB thử có đúng schema đang dùng.
2. **Tắt API trỏ vào DB thử**, rồi từ thư mục này: `sqlcmd -S . -E -C -I -f 65001 -i sinh-1-trieu-don.sql` (script tự kiểm tra tên DB là `QuanCaPheDB_Bench`; khoảng 10 phút; chỉ chạy một lần trên DB vừa dựng). Script ghi thẳng vào bảng gốc nên sau đó **chạy lại `TongHopBanChay_20261202.sql`** (đổi `USE`) để dựng lại bảng tổng hợp món / topping (~3 s). Chạy `sqlcmd` từ đúng thư mục và dùng đường dẫn tương đối: `sqlcmd` hiểu `/` trong `C:/...` là tùy chọn.
3. Chạy API trỏ vào bản thử ở cổng 3100 (từ `01-Backend-api`): `dotnet run -c Release --no-launch-profile -- --urls http://localhost:3100 "--ConnectionStrings:QuanCaPheDB=Server=.;Database=QuanCaPheDB_Bench;Trusted_Connection=True;TrustServerCertificate=True" --SeedSampleData=false`, rồi từ thư mục này `bash do-api.sh <nhãn>` → `ket-qua-<nhãn>.tsv`. Script có cả thao tác ghi (bắt đầu pha, hủy, nhập kho) nên mỗi lần chạy dùng thêm vài đơn chờ của DB thử.
   - Ngày trong `do-api.sh` tính theo hôm nay → chỉ so được với mốc khi đo **cùng ngày sinh dữ liệu**; đo ngày khác thì dựng lại DB thử. DB thử chỉ có khoảng 110 đơn chờ, mỗi lần chạy dùng 12 → đo được khoảng 7 lần rồi phải dựng lại.
4. Đối soát: `03-Web-Admin/tests/du-lieu-mau/doi-soat-kho.sql` (phải KHỚP) và `doi-soat-bao-cao.sql -v Ngay=...` so với `GET bao-cao/doanh-thu` cùng ngày (dòng cuối kiểm bảng tổng hợp món / topping = bảng gốc, phải KHỚP).
5. Xong thì xóa bản thử: `DROP DATABASE QuanCaPheDB_Bench`.
