# Kịch bản kiểm thử tay — trang Đơn hàng (`/orders`)

> Việc **5A.1** của `docs/ke-hoach-cai-tien-chuc-nang.md`. Mục đích: **khóa hành vi hiện tại** của trang Đơn hàng trước khi
> dọn / tách trang (5B) và sửa nghiệp vụ (5C). Sau 5B phải chạy lại **toàn bộ** và cho kết quả giống hệt (5B.3).
>
> - Cột **"Kết quả đúng"** ghi hành vi **hiện tại** (code ngày 30/11/2026, trước Module 5).
> - Cột **"Đổi ở"** ghi việc của 5C sẽ cố ý đổi hành vi đó. Khi việc đó xong: sửa dòng tương ứng theo luật mới
>   (ghi ngày) — không xóa dòng, để lần chạy sau biết hành vi đã đổi có chủ đích.
> - Dòng không có "Đổi ở" phải giữ nguyên sau mọi việc của Module 5.

## 1. Chuẩn bị

1. Tạo CSDL kiểm thử, chạy backend cổng 3100, sinh 30 đơn mẫu, trỏ web vào 3100: làm đúng mục 1 của
   `docs/kiem-thu/kich-ban-khoi.md` (không dùng `QuanCaPheDB` thật).
2. Mở **hai** trình duyệt (hoặc một cửa sổ thường + một cửa sổ ẩn danh) để thử tranh chấp (mục 9):
   máy A đăng nhập `quanly` / `QuanLy@123`, máy B đăng nhập `nhanvien` / `NhanVien@123`.
3. Gọi thẳng API (mục 10): lấy token bằng PowerShell:

   ```powershell
   $api = "http://localhost:3100/api/v1"
   $ql = (Invoke-RestMethod "$api/auth/dang-nhap" -Method Post -ContentType "application/json" -Body '{"tenDangNhap":"quanly","matKhau":"QuanLy@123"}').token
   $nv = (Invoke-RestMethod "$api/auth/dang-nhap" -Method Post -ContentType "application/json" -Body '{"tenDangNhap":"nhanvien","matKhau":"NhanVien@123"}').token
   ```

4. Mỗi lần chạy: ghi ngày, commit đang thử, người chạy (không cần tên — ghi "web" / "chủ quán") vào **Nhật ký chạy** (mục 12).
   Bước nào sai: dừng, ghi mã bước + mô tả vào Sổ việc phát sinh của kế hoạch.

Ký hiệu: **QL** = đăng nhập Quản lý, **NV** = đăng nhập Nhân viên, **cả hai** = chạy với cả hai vai trò.

> **Tự làm mới 3 giây tạm dừng** khi đang mở hộp Tạo / Sửa / Hủy đơn, đang lưu / thu tiền / đổi bước, hoặc đang chờ ô tìm
> kiếm (`AutoRefresh`). Các bước "thấy trong ≤ 3 giây" (DH-05, DH-30, DH-44, mục 9) phải chạy khi **không** mở hộp nào.

## 2. Phân quyền và khung trang

| Mã | Vai trò | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|---|
| DH-01 | NV | Đăng nhập | Vào thẳng `/orders`; menu chỉ có **Đơn hàng** | |
| DH-02 | NV | Mở một đơn chưa hủy | Thanh công cụ có **Tạo đơn tại quầy**, **Sửa đơn**; **không có** nút Hủy đơn; banner đơn treo ghi "báo quản lý hủy" | |
| DH-03 | QL | Mở một đơn chưa hủy | Có thêm nút **Hủy đơn** (viền đỏ); banner đơn treo ghi "hủy" | |
| DH-04 | cả hai | Không chọn đơn nào | Sửa đơn và Hủy đơn bị khóa; di chuột Sửa đơn → "Chọn một đơn để sửa"; không có khung chi tiết | |
| DH-05 | cả hai | Để trang mở, tạo đơn mới bằng API (mục 10, DH-API-01) | Trong ≤ 3 giây đơn mới hiện trên bảng mà không bấm gì (tự làm mới, không có nút bật/tắt) | |

## 3. Danh sách, tìm kiếm, lọc, sắp xếp, phân trang

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-10 | Mở trang lần đầu | Lọc thời gian = **Hôm nay**; dòng "Đang xem đơn tạo hôm nay (dd/MM/yyyy)"; 27 đơn mẫu (30 trừ 3 đơn treo); 20 đơn / trang; mới nhất trước | |
| DH-11 | Xem cột | Mã đơn · Số nhận món (số trong ô tròn, hoặc "Chưa nhập") · Trạng thái (phục vụ / Đã hủy) · Tổng tiền · Thanh toán · Thời gian tạo. **Không** có cột Nguồn, **không** có tên người | |
| DH-12 | Xem cột Thanh toán của đơn **chưa thu** (kể cả đơn khách chọn chuyển khoản) | Chỉ "Chưa thu" (vàng), **không** ghi Tiền mặt / Chuyển khoản | |
| DH-13 | Cột Thanh toán của đơn đã thu / hủy có hoàn tiền / hủy không thu | "Đã thu" (xanh lá) + hình thức · "Đã hoàn tiền" (đỏ) + hình thức · "Không thu" (xám), không hình thức | |
| DH-14 | Gõ `abc` vào ô tìm; dán `#12` | Ô không nhận chữ (dán `#12` còn `12`, tối đa 10 chữ số); hiện gợi ý nổi "Chỉ nhập số: mã đơn hoặc số nhận món"; bảng không chớp rỗng; rời ô thì gợi ý mất | |
| DH-15 | Gõ mã một đơn (ví dụ `1`) | Hiện các đơn có mã **bắt đầu bằng** 1 và đơn có **số nhận món đúng bằng** 1; tìm ở máy chủ **trong bộ lọc đang áp dụng** (mặc định Hôm nay → không thấy đơn treo 1, 2, 3; đổi sang 7 ngày thì thấy) | |
| DH-16 | Gõ số không khớp đơn nào | "Không có đơn khớp "…"." | |
| DH-17 | Lọc thời gian **Trong 24 giờ qua / 7 ngày / 30 ngày** | Áp dụng ngay; dòng chú thích ghi đúng mốc (24 giờ: giờ + ngày bắt đầu); 7 / 30 ngày tính cả hôm nay và thấy cả 3 đơn treo. **24 giờ không thấy đơn treo** (script lùi giờ tạo đúng 1 ngày, nên luôn cũ hơn 24 giờ một chút) | |
| DH-18 | **Chọn khoảng ngày…** (hai ô tự điền sẵn khoảng đang lọc, hoặc hôm nay), bấm Áp dụng khi: xóa trống cả hai ô / Từ > Đến / có ngày tương lai | Lỗi dưới hai ô lần lượt: "Hãy chọn ít nhất một ngày." / "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu." / "Không chọn ngày trong tương lai."; **giữ** bộ lọc cũ | |
| DH-19 | Chọn khoảng hợp lệ; chọn **chỉ một** ô ngày, Áp dụng | "Đang xem đơn tạo từ … đến hết …"; chỉ một ô → lọc đúng ngày đó ("Đang xem đơn tạo ngày dd/MM/yyyy"); chỉ lọc khi bấm Áp dụng (đổi ô ngày chưa lọc) | |
| DH-20 | Lọc trạng thái phục vụ: Chờ phục vụ / Đang chuẩn bị / Đã phục vụ / Đã hủy | Đúng nhóm đơn; chọn **Đã hủy** thì ô lọc thanh toán bị khóa (di chuột: "Đơn đã hủy không lọc theo thanh toán") | |
| DH-21 | Lọc thanh toán Chưa thu / Đã thu | Đúng nhóm; kết hợp được với lọc phục vụ | |
| DH-22 | Màn ≤ 1000px | Bộ lọc gom vào nút **Bộ lọc (n)**, n = số bộ lọc đang khác mặc định | |
| DH-23 | Bấm tiêu đề **Mã đơn** rồi bấm lại | Lần 1 thấp → cao, lần 2 cao → thấp; sắp xếp trên **toàn bộ** danh sách (trang 2 nối tiếp trang 1) | |
| DH-24 | Bấm **Tổng tiền**; ở 375px bấm nút **Tiền ⇅** trong cột Thanh toán | Sắp xếp theo tổng tiền, như DH-23 | |
| DH-25 | Đang lọc / tìm / sắp xếp → nút **Làm mới** có chấm nâu; bấm Làm mới | Bỏ mọi lọc, tìm kiếm, sắp xếp; về trang 1, lọc Hôm nay; **không** hiện dòng thông báo nào; biểu tượng xoay khi đang tải | |
| DH-26 | Lọc 30 ngày để có > 20 đơn, chuyển trang | Nút trang trước / sau khóa đúng ở đầu / cuối; chân bảng "N đơn hàng · Trang x/y" | |
| DH-27 | Lọc không ra đơn nào | Mặc định: "Hôm nay chưa có đơn hàng nào."; đang lọc: "Không tìm thấy đơn hàng nào phù hợp với bộ lọc." | |
| DH-28 | Tắt backend, bấm Làm mới (bật lại sau bước này) | Khung lỗi đỏ "Không thể kết nối máy chủ. Kiểm tra mạng hoặc máy chủ API." kèm nút **Thử lại**; bật lại backend → Thử lại tải được, và lượt tự làm mới 3 giây cũng tự hết lỗi | |

## 4. Thông báo đơn mới và đơn treo

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-30 | Tạo 1 đơn **từ tablet** (API không token, DH-API-01) khi trang đang mở | Trong ≤ 3 giây: thanh cam dưới tiêu đề "Đơn mới #N từ Tablet, x phần, y đ" + nút **Xem** + nút ×; dòng đơn có vạch cam và chip **Mới** | |
| DH-31 | Tạo 2 đơn tablet liên tiếp | "Có 2 đơn mới từ Tablet chưa xem" + nút "Xem đơn đầu tiên (#…)" | |
| DH-32 | Bấm **Xem** | Mở chi tiết đơn đó (kể cả khi đơn không nằm trong trang / bộ lọc đang xem), focus vào tiêu đề "Đơn hàng #N"; chip Mới của đơn đó mất | |
| DH-33 | Bấm × | Thanh cam ẩn, focus về nút Tạo đơn tại quầy; chip Mới trên dòng vẫn còn tới khi mở đơn (hoặc đơn bị hủy / đã phục vụ ở máy khác). Có đơn tablet mới nữa → thanh cam hiện lại | |
| DH-34 | Tạo đơn **tại quầy** trên web | **Không** tính là đơn mới (không thanh cam, không chip) | |
| DH-35 | Có 3 đơn treo (chưa thu, tạo trước hôm nay) | Banner vàng "Còn 3 đơn chưa thu từ trước hôm nay (cũ nhất ngày …)" + **Xem các đơn này** | |
| DH-36 | Bấm **Xem các đơn này** | Danh sách chỉ còn đơn 1, 2, 3; banner ẩn khi đang xem đúng nhóm này | |
| DH-37 | Thu tiền hoặc hủy một đơn treo trên trang này | Số đơn treo trên banner giảm ngay ở lượt tự làm mới kế tiếp (≤ 3 giây); đơn treo đổi ở máy khác thì ≤ 60 giây | |
| DH-38 | Lọc thanh toán = Đã thu | Banner đơn treo không hiện | |

## 5. Khung chi tiết đơn

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-40 | Bấm một dòng (hoặc Tab tới dòng + Enter) | Khung chi tiết: tiêu đề "Đơn hàng #N", nhãn phục vụ + nhãn thanh toán; Tạo lúc; Thanh toán (câu tóm tắt: "Chưa thu" / "Đã thu tiền mặt" / "Đã nhận chuyển khoản" / "Không thu" / "Đã hoàn tiền (…)"); Thu tiền lúc (nếu đã thu); Lý do hủy, Hoàn tiền lúc (nếu có). **Không** có tên người, không có dòng Nguồn | |
| DH-41 | Xem phiếu order | Mỗi món: "SL ×", tên món - size, thành tiền (đơn giá × SL); topping thụt vào có giá × SL; ghi chú in nghiêng "Ghi chú: …"; tổng tiền đúng `tongTien` | |
| DH-42 | Bấm × đóng khung | Khung đóng, focus về dòng vừa xem. ⚠ Sau khi **chuyển trang** (trang 2), focus rơi vào **dòng đầu** của trang thay vì dòng vừa xem (`rowRefs` giữ tham chiếu cũ của dòng được dùng lại) | 5C.12 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-43 | Màn ≤ 1000px mở đơn | Khung chi tiết nằm dưới danh sách, tự cuộn tới; dòng kết quả thao tác hiện ở đầu khung chi tiết | |
| DH-44 | Máy B đổi đơn đang mở ở máy A | Máy A thấy thay đổi trong ≤ 3 giây (kể cả khi đơn đang xem không nằm trong trang / bộ lọc hiện tại — khi đó trang hỏi riêng đơn đó) | |

## 6. Số nhận món và trạng thái phục vụ

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-50 | Đơn Chờ phục vụ chưa có số: gõ 7, bấm **Lưu số** (hoặc Enter) | Dòng xanh "Đã gán số nhận món 7 cho đơn #N."; nút đổi thành **Đổi số**, bị khóa khi ô bằng số đang có. ⚠ Ô bị khóa trong lúc lưu nên sau khi lưu (cả khi lỗi) focus rơi về đầu trang, phải bấm lại vào ô | 5C.12 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-51 | Gõ 0 hoặc 51, Lưu | Lỗi đỏ dưới ô "Số nhận món phải từ 1 đến 50.", không gọi máy chủ | |
| DH-52 | Gán số đang được đơn khác (chưa phục vụ xong, chưa hủy) giữ | Lỗi "Số 7 đang được dùng cho đơn #M (chưa phục vụ xong). Hãy chọn số khác." dưới ô; trang **không** tải lại | 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-53 | Xóa trống ô, bấm Đổi số | Bỏ số: "Đã bỏ số nhận món của đơn #N." | |
| DH-54 | Thanh tiến trình | 3 bước Chờ phục vụ → Đang chuẩn bị → Đã phục vụ; bước hiện tại tô màu; mỗi lúc chỉ **một** nút cho bước kế tiếp | |
| DH-55 | Đơn chưa có số, bấm **Bắt đầu chuẩn bị** | Hộp hỏi lại "Đơn #N chưa có số nhận món." với **Nhập số nhận món** (focus vào ô số) và **Vẫn bắt đầu (khách mang đi)**; Escape đóng hộp | |
| DH-56 | Chọn **Vẫn bắt đầu** | "Đơn #N đang được chuẩn bị."; nút đổi thành **Xác nhận đã phục vụ** | 5C.4 (kho trừ ở bước này) · 5C.7 (thiếu nguyên liệu → 422) → **đã đổi 30/11 (5C), xem mục 13** |
| DH-57 | Gõ số 9 nhưng **chưa** bấm Lưu số, bấm Bắt đầu chuẩn bị | Lưu số rồi bắt đầu trong một lần: "Đã gán số 9 và bắt đầu chuẩn bị đơn #N." | 5C.4, 5C.7 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-58 | Đơn đang có số, xóa trống ô rồi bấm Bắt đầu chuẩn bị | Lỗi "Ô số nhận món đang trống hoặc không hợp lệ…", không đổi trạng thái | |
| DH-59 | Đơn **Đang chuẩn bị, Chưa thu**: bấm **Xác nhận đã phục vụ** | Hộp hỏi lại "Đơn #N chưa thanh toán. Vẫn xác nhận đã phục vụ?" với **Thu tiền trước** (focus về nút thu tiền) và **Vẫn xác nhận đã phục vụ** | **5C.8**: nút bị khóa + nói lý do, backend 409 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-60 | Chọn **Vẫn xác nhận đã phục vụ** | "Đơn #N đã phục vụ. Số x đã được giải phóng."; ô số thành chỉ đọc; số x dùng lại được cho đơn khác | **5C.8**: không còn đường này → **đã đổi 30/11 (5C), xem mục 13** |
| DH-61 | Đơn **Đang chuẩn bị, Đã thu**: bấm Xác nhận đã phục vụ | Không hỏi lại; "Đơn #N đã phục vụ…" | |
| DH-62 | Đơn Đã phục vụ / Đã hủy | Không còn ô nhập số, không còn nút phục vụ; số hiện chỉ đọc (hoặc "Không nhập số nhận món.") | |

## 7. Thu tiền

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-70 | Mở đơn Chưa thu | Khối thanh toán: "Cần thu" + tổng tiền; ô chọn **Tiền mặt / Chuyển khoản** mặc định = lựa chọn của khách (đơn không chọn → Tiền mặt); nút "Xác nhận đã thu tiền mặt" / "Xác nhận đã nhận chuyển khoản" đổi theo ô chọn | 5C.13 (thiết kế lại khối) → **đã đổi 30/11 (5C), xem mục 13** |
| DH-71 | Bấm nút xác nhận | **Ghi ngay, không hỏi lại**: "Đơn #N đã thanh toán X đ (Tiền mặt)."; khối thanh toán biến mất; nhãn "Đã thu"; có "Thu tiền lúc"; focus về tiêu đề chi tiết | **5C.9**: hộp xác nhận trước khi ghi → **đã đổi 30/11 (5C), xem mục 13** |
| DH-72 | Thu tiền đơn **Chờ phục vụ** | Kho bị **trừ ngay lúc thu tiền** (trang Kho / Lịch sử kho có dòng "Tiêu hao theo đơn #N") | **5C.4**: thu tiền không trừ kho nữa → **đã đổi 30/11 (5C), xem mục 13** |
| DH-73 | Thu tiền khi có nguyên liệu ở / dưới mức cảnh báo | Dưới dòng kết quả có khung vàng liệt kê **mọi** nguyên liệu đang ở / dưới mức cảnh báo (kể cả nguyên liệu đã thấp từ trước, không chỉ nguyên liệu của đơn này) | 5C.4 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-74 | Đổi ô chọn sang Chuyển khoản rồi xác nhận | Đơn ghi "Đã nhận chuyển khoản"; cột Thanh toán "Đã thu · Chuyển khoản" (ở ≤ 650px dòng hình thức dưới nhãn bị ẩn) | |
| DH-76 | Thu tiền đơn máy khác vừa thu (409) | Trang **tự tải lại**: đơn hiện "Đã thu", khối thanh toán biến mất. ⚠ **Không** có câu báo nào (lỗi nằm trong khối thanh toán vừa biến mất) | 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-75 | Đơn đã thu | Không còn khối thanh toán | |

## 8. Tạo đơn tại quầy, sửa đơn, hủy đơn, in

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-80 | Bấm **Tạo đơn tại quầy** | Hộp "Tạo đơn hàng tại quầy": hình thức thanh toán (mặc định Tiền mặt), chọn món (chỉ món **bán được**, xếp theo danh mục rồi tên), size kèm giá sau giảm (có "(gốc …)" nếu đang khuyến mãi), số lượng (gõ ngoài 1–50 thì **âm thầm** đưa về 1 hoặc 50 khi thêm dòng, không báo lỗi), ghi chú, topping còn bán. Không có món nào bán được → "Hiện không có món nào bán được (hết hàng hoặc thiếu nguyên liệu)." | |
| DH-81 | Thêm 2 dòng món (một dòng có topping + ghi chú), bỏ một dòng bằng × | Bảng dòng món, Tạm tính đúng; "Tạo đơn hàng" khóa khi chưa có dòng nào | |
| DH-82 | Bấm **Tạo đơn hàng** | Hộp đóng; "Đã tạo đơn #N — tổng X đ."; về trang 1 và mở chi tiết đơn mới (kể cả khi đang sắp xếp khác) | |
| DH-83 | Tạo đơn khi thiếu nguyên liệu | Lỗi trong hộp "Không đủ nguyên liệu…" + danh sách "Tên: cần a đv, còn b đv"; hộp không đóng | |
| DH-84 | Đơn Đã thu hoặc Đã phục vụ → nút **Sửa đơn** | Khóa; di chuột: "Chỉ sửa được đơn chưa thanh toán và chưa phục vụ" | → **đã đổi 30/11 (5C), xem mục 13** |
| DH-85 | Sửa đơn Chờ phục vụ chưa thu: đổi số lượng, thêm topping, đổi hình thức thanh toán, Lưu thay đổi | Hộp tiêu đề "Sửa đơn hàng #N", các món cũ điền sẵn, có câu "Tổng chính thức do hệ thống tính lại khi lưu (khuyến mãi tính theo giờ tạo đơn)."; lưu xong "Đã cập nhật đơn #N — tổng mới X đ."; phiếu order, tổng, ô chọn hình thức ở khối thanh toán đổi đúng; giữ số nhận món, giờ tạo; giá khuyến mãi tính theo **giờ tạo đơn** | → **đã đổi 30/11 (5C), xem mục 13** |
| DH-86 | Sửa đơn **Đang chuẩn bị** chưa thu | Hộp có khung vàng "Đơn này đang được chuẩn bị. Sau khi lưu, nhớ báo lại pha chế…"; lưu được | 5C.4 (đơn đã trừ kho lúc bắt đầu pha — xem lại khi làm) → **đã đổi 30/11 (5C), xem mục 13** |
| DH-87 | QL: Hủy đơn **Chưa thu · Chờ phục vụ** | Hộp ghi "Đơn chưa thu tiền và chưa pha: kho không bị ảnh hưởng."; nút xác nhận khóa tới khi nhập lý do; xong: "Đã hủy đơn #N."; nhãn Đã hủy + Không thu; chi tiết có Lý do hủy | 5C.6 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-88 | QL: Hủy đơn **Chưa thu · Đang chuẩn bị** | Khung vàng "…kho chưa bị trừ… Nếu món đã pha, hãy xuất hủy nguyên liệu…" | 5C.4 / 5C.6 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-89 | QL: Hủy đơn **Đã thu · Chờ phục vụ** | Khung đỏ "…đánh dấu hoàn tiền… không được cộng lại kho" + khung vàng gợi ý nhập lại kho; xong: "Đã hủy đơn #N và đánh dấu hoàn tiền X đ cho khách."; nhãn Đã hoàn tiền; có "Hoàn tiền lúc" | 5C.4 · **5C.5** (tự trả kho cho đơn trừ theo luật cũ) · 5C.6 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-89b | QL: Hủy đơn **Đã thu · Đang chuẩn bị** | Chỉ khung đỏ (hoàn tiền, không cộng lại kho), **không** có khung vàng | 5C.4, 5C.6 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-89c | QL: Hủy đơn **Chưa thu · Đã phục vụ** (tạo bằng DH-60) | Hủy được; khung vàng "…kho chưa bị trừ, nhưng đơn đang ở bước "Đã phục vụ"…"; nhãn Đã hủy + Không thu | **5C.8**: không còn đơn chưa thu mà đã phục vụ; đơn Đã phục vụ không hủy được → **đã đổi 30/11 (5C), xem mục 13** |
| DH-90 | QL: Hủy đơn **Đã thu · Đã phục vụ** | Hủy được, đánh dấu hoàn tiền | **5C.8**: đơn Đã phục vụ không hủy được → **đã đổi 30/11 (5C), xem mục 13** |
| DH-91 | Đơn đã hủy | Nút Hủy đơn khóa; nút In hóa đơn khóa ("Đơn đã hủy, không in hóa đơn") | |
| DH-92 | Đóng hộp Hủy đơn (Đóng / Escape) | Focus về nút Hủy đơn | |
| DH-93 | In hóa đơn đơn **chưa thu** | Mở hộp "Hóa đơn đơn #N" hiện hóa đơn, **không** có hộp thoại máy in (chủ quán 04/12/2026); tiêu đề **HÓA ĐƠN THANH TOÁN**; tên quán + dòng chân lấy từ `Receipt:*`; "HĐ: 00NN" + "Số nhận món: x" (nếu có); Ngày / Giờ = giờ tạo; không có dòng hình thức thanh toán, không có tên người; khổ 80mm | |
| DH-94 | In hóa đơn đơn **đã thu** có topping + ghi chú | Ngày / Giờ = **giờ thu tiền**; bảng TÊN HÀNG / SL / Đ.GIÁ / T.TIỀN, món đánh số, topping thụt vào, ghi chú in nghiêng; T.CỘNG; TỔNG THANH TOÁN + số tiền bằng chữ; hình thức + số tiền | (5D.2; không thử máy in — 5D.1 bỏ 04/12/2026) |
| DH-95 | Mở Tạo / Sửa / Hủy đơn khi đang có dòng kết quả cũ | Dòng kết quả cũ mất | |

## 9. Hai máy cùng thao tác (tranh chấp)

Máy A và B cùng mở **một** đơn. Mỗi bước: bấm gần như cùng lúc (hoặc bấm ở B trước, rồi bấm ở A khi A chưa kịp tự làm mới).
Phần backend (gửi hai yêu cầu đúng cùng lúc, lặp nhiều vòng, kèm giờ đông 5D.4) chạy bằng
`tests\du-lieu-mau\thu-dong-thoi.ps1 -Api http://localhost:3100/api/v1/` — dòng cuối phải là "TẤT CẢ ĐẠT".

> Mục này ghi cả **lỗi đã biết** của code hiện tại (đánh dấu ⚠). Thấy đúng lỗi đó = "khớp hành vi hiện tại", không phải
> lỗi mới; việc 5C tương ứng sẽ sửa và đổi dòng này thành kết quả đúng.

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-100 | A và B cùng bấm **Bắt đầu chuẩn bị** | Một máy thành công; máy kia báo lỗi (409 "Đơn vừa được cập nhật ở máy khác…" hoặc "Đơn đang ở trạng thái Đang chuẩn bị…") và tự tải lại | 5C.3 (xử lý 409 một chỗ) → **đã đổi 30/11 (5C), xem mục 13** |
| DH-101 | A và B cùng gán **cùng số** cho hai đơn khác nhau | Một máy thành công, máy kia "Số x đang được dùng cho đơn #…", không tải lại | 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-102 | B đổi số của đơn khi A đang gõ dở số cho chính đơn đó | A thấy lỗi "Số nhận món của đơn này vừa được đổi ở máy khác thành x…", ô nạp lại số mới | |
| DH-103 | A và B cùng bấm **thu tiền** | ⚠ Cả hai có thể cùng thành công → **kho bị trừ 2 lần**, hình thức thanh toán của máy sau ghi đè. Nếu một máy thua: 409 "Đơn đang ở trạng thái PAID, không thể thanh toán" hoặc câu của thủ tục "Đơn hàng không tồn tại hoặc đã được thanh toán/hủy trước đó." + tự tải lại. Ghi lại số lần trừ (đối soát SQL / Lịch sử kho) | **5C.1** (chỉ một máy thắng, trừ kho 1 lần) · 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-104 | A hủy (QL) đúng lúc B thu tiền | ⚠ Có thể ra đơn **Đã hủy** nhưng có giờ thu tiền, kho đã trừ, **không** có cờ hoàn tiền (hủy ghi đè sau khi thu). Máy hủy sau một đơn đã hủy: "Đơn đã bị hủy trước đó" ngay trong hộp, hộp không đóng, không tải lại | **5C.2**, 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-105 | A sửa đơn đúng lúc B thu tiền | Hoặc sửa đơn bị 409 (thu tiền xong trước; lỗi trong hộp, không tải lại), hoặc cả hai thành công nối tiếp và kho trừ theo món **mới** | 5C.2, 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-106 | A và B (cả hai QL) cùng hủy một đơn | Một máy thành công; máy kia "Đơn đã bị hủy trước đó" ngay trong hộp, hộp không đóng | 5C.3 → **đã đổi 30/11 (5C), xem mục 13** |

## 10. Gọi thẳng API (luật nằm ở backend)

Chạy sau mục 1 bước 3, cùng cửa sổ PowerShell (Windows PowerShell 5.1). Thành công → trả đối tượng đơn; lỗi → chuỗi
`<mã> <nội dung JSON lỗi>` để so `error.code` / `error.message`.

```powershell
function Invoke-Api($method, $path, $body, $token) {
  $h = @{}; if ($token) { $h.Authorization = "Bearer $token" }
  [byte[]]$json = if ($body) { [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 5)) } else { $null }
  try { Invoke-RestMethod "$api/$path" -Method $method -Headers $h -ContentType "application/json; charset=utf-8" -Body $json }
  catch {
    $r = $_.Exception.Response
    "$([int]$r.StatusCode) " + (New-Object IO.StreamReader($r.GetResponseStream(), [Text.Encoding]::UTF8)).ReadToEnd()
  }
}
$mon = (Invoke-Api Get "mon?limit=100" $null $ql).data | Where-Object { $_.coTheBan } | Select-Object -First 1
$ctm = ($mon.kichThuoc | Where-Object { $_.dangApDung })[0].maChiTietMon
# Đơn mới cho từng bước (mỗi dòng dưới dùng một đơn mới, trừ khi ghi khác):
$id = (Invoke-Api Post don-hang @{ chiTiet = @(@{ maChiTietMon = $ctm; soLuong = 1 }) } $null).maDonHang
```

| Mã | Lệnh | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-API-01 | Tablet tạo đơn: `Invoke-Api Post don-hang @{ phuongThucThanhToan = "QR_TRANSFER"; chiTiet = @(@{ maChiTietMon = $ctm; soLuong = 1 }) } $null` | 201, `trangThaiThanhToan = PENDING`, `trangThaiPhucVu = WAITING`, `maNguoiDung = null` | |
| DH-API-02 | Tạo đơn **không** gửi `phuongThucThanhToan` | 201, `phuongThucThanhToan = CASH` (backend tự điền) | **5C.10**: lưu `null` → **đã đổi 30/11 (5C), xem mục 13** |
| DH-API-03 | `Invoke-Api Put "don-hang/$id/trang-thai-phuc-vu" @{ trangThaiPhucVu = "SERVED" } $nv` với đơn WAITING | 409 "Đơn chưa bắt đầu chuẩn bị, không thể xác nhận đã phục vụ" | |
| DH-API-04 | PREPARING rồi SERVED với đơn **chưa thu** | 200 cả hai | **5C.8**: SERVED khi chưa thu → 409 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-API-05 | `Invoke-Api Post "don-hang/$id/huy" @{ lyDoHuy = "thử" } $nv` | 403 (chỉ Quản lý hủy) | |
| DH-API-06 | QL hủy đơn đã hủy | 409 "Đơn đã bị hủy trước đó" | |
| DH-API-07 | QL hủy đơn SERVED đã thu | 200, `daHoanTien = true` | **5C.8**: 409 → **đã đổi 30/11 (5C), xem mục 13** |
| DH-API-08 | Thu tiền đơn đã thu: `Invoke-Api Post "don-hang/$id/thanh-toan" @{ phuongThucThanhToan = "CASH" } $nv` | 409 "Đơn đang ở trạng thái PAID, không thể thanh toán"; hình thức của đơn không đổi. (Hai lệnh thu **cùng lúc** thì có thể trừ kho 2 lần / ghi đè hình thức — xem DH-103) | **5C.1** → **đã đổi 30/11 (5C), xem mục 13** |
| DH-API-09 | `PUT don-hang/$id` (sửa món) với đơn đã thu | 409 | |
| DH-API-10 | Gán số 51 / số 0 | 400 | |
| DH-API-11 | Gửi thêm trường lạ trong body (ví dụ `@{ trangThaiPhucVu = "PREPARING"; abc = 1 }`) | 400 | |
| DH-API-12 | Thủ tục thanh toán báo lỗi (gặp khi chạy tranh chấp DH-103: máy thua có thể nhận câu `RAISERROR` của thủ tục) | 409 với **nguyên văn** câu của `SqlException` — kể cả lỗi SQL không phải `RAISERROR` | **5C.11**: chỉ câu của `RAISERROR`, lỗi khác câu cố định → **đã đổi 30/11 (5C), xem mục 13** |

## 11. Màn hình và trợ năng

| Mã | Thao tác | Kết quả đúng | Đổi ở |
|---|---|---|---|
| DH-110 | 375px | Bảng ẩn cột Thời gian và Tổng tiền (số tiền dưới nhãn thanh toán); dòng hình thức dưới nhãn thanh toán bị ẩn; tiêu đề "Số nhận món" → "Số", "Chưa nhập" → "—"; tiêu đề "Thanh toán" chỉ còn nút "Tiền ⇅"; chip Mới nằm dưới mã đơn; không cuộn ngang trang | |
| DH-111 | 768px | Cột Thời gian luôn ẩn (≤ 1000px, kể cả chưa mở chi tiết); bộ lọc gom vào nút Bộ lọc; chi tiết dưới danh sách; không vỡ bố cục | |
| DH-112 | Máy tính (≥ 1280px) | Danh sách bên trái, chi tiết bên phải; ẩn cột Thời gian khi mở chi tiết | |
| DH-113 | Chỉ dùng bàn phím: Tab tới dòng → Enter mở → Tab qua các nút → Escape đóng hộp | Thao tác được hết; focus luôn thấy rõ; không rơi về đầu trang | |
| DH-114 | Console trình duyệt (F12) suốt quá trình | Không lỗi của ứng dụng. Dòng đỏ "Failed to load resource … 409 / 422" là của trình duyệt cho các lỗi cố ý tạo ở các bước trên — bỏ qua | |

## 13. Hành vi mới sau 5C (30/11/2026)

Kết quả đúng **hiện hành** của các bước đã đổi (dòng gốc ở trên giữ để biết hành vi cũ). Luật: kho trừ lúc bắt đầu pha, thu tiền không trừ kho, phục vụ cần đã thu, đơn đã phục vụ không hủy được, chỉ sửa đơn chưa thu và Chờ phục vụ, mọi 409 "đơn đổi ở máy khác" báo ở một chỗ.

| Mã | Kết quả đúng sau 5C |
|---|---|
| DH-42 | Đóng chi tiết (kể cả sau khi chuyển trang) → focus về đúng dòng vừa xem |
| DH-50 | Lưu số (đúng / lỗi) → con trỏ vẫn ở ô số nhận món (ô `readonly` lúc đang lưu, không mất focus) |
| DH-52 | Số đang được đơn khác dùng → lỗi ngay dưới ô số (không coi là "đơn đổi ở máy khác") |
| DH-56 | "Vẫn bắt đầu" → đơn Đang chuẩn bị **và kho bị trừ ngay** (Lịch sử kho "Tiêu hao theo đơn"). Thiếu nguyên liệu → khung lỗi đỏ dưới nút (nhận focus) liệt kê "Tên: cần a, còn b", đơn giữ Chờ phục vụ, kho không đổi; ô số **không** bị đánh dấu sai |
| DH-57 | Như DH-56 (lưu số rồi bắt đầu pha, trừ kho) |
| DH-59 | Đơn Đang chuẩn bị **chưa thu**: nút Xác nhận đã phục vụ **bị khóa**, dưới nút có dòng "Thu tiền trước khi xác nhận đã phục vụ."; không còn hộp hỏi lại |
| DH-60 | Không còn đường này (backend 409 "Đơn chưa thu tiền…") |
| DH-70 | Khối thu tiền là thẻ viền hổ phách; ô chọn Tiền mặt / Chuyển khoản (biểu tượng ngân hàng), lựa chọn đang chọn nền nâu đậm chữ trắng; đơn chưa chọn hình thức → gợi ý Tiền mặt |
| DH-71 | Bấm nút → **hộp hỏi lại** phủ cả trang ("Xác nhận đã thu X tiền mặt cho đơn #N?" / "Đã kiểm tra tài khoản nhận được X cho đơn #N?"); Quay lại / Escape → không ghi gì, focus về nút thu tiền; xác nhận → ghi, "Đơn #N đã thanh toán…" |
| DH-72 | Thu tiền **không** trừ kho (kho trừ lúc bắt đầu pha) |
| DH-73 | Vẫn liệt kê mọi nguyên liệu đang ở / dưới mức cảnh báo (backend không đổi) |
| DH-76 | Dòng đỏ "Đơn #N vừa được thay đổi ở máy khác nên thao tác chưa thực hiện. Đã tải lại đơn…" + tải lại đơn |
| DH-84 | Sửa đơn chỉ bật với đơn **chưa thu và Chờ phục vụ**; title "Chỉ sửa được đơn chưa thanh toán và chưa bắt đầu pha" |
| DH-85 | Như cũ; đơn khách chưa chọn hình thức mà để nguyên lựa chọn gợi ý → hình thức vẫn trống (null) |
| DH-86 | Không còn: đơn Đang chuẩn bị không sửa được (P15) |
| DH-87 | Câu: "Đơn đang chờ phục vụ: kho không bị trừ (nếu trước đó đã trừ, hệ thống tự trả lại kho)."; hủy xong focus về tiêu đề chi tiết |
| DH-88 | Khung vàng "Đơn đang chuẩn bị: nguyên liệu đã trừ lúc bắt đầu chuẩn bị không được cộng lại kho." |
| DH-89 | Khung đỏ "…hoàn tiền…" + câu Chờ phục vụ như DH-87; đơn đã bị trừ kho lúc thu tiền (luật cũ) → kho được cộng lại, Lịch sử kho "Hoàn kho do hủy đơn" |
| DH-89b | Khung đỏ hoàn tiền + khung vàng như DH-88 |
| DH-89c | Không còn đơn chưa thu mà đã phục vụ; đơn Đã phục vụ không mở được hộp Hủy |
| DH-90 | Nút Hủy đơn khóa, title "Đơn đã phục vụ, không hủy được" (backend 409) |
| DH-100 | Máy sau: dòng đỏ "Đơn #N vừa được thay đổi ở máy khác…", tải lại; kho trừ 1 lần |
| DH-101 | Số đang dùng → lỗi dưới ô số (kể cả khi hai máy gán cùng lúc) |
| DH-103 | Đúng **một** máy thu được, máy kia dòng đỏ "…thay đổi ở máy khác…"; hình thức không bị ghi đè; kho không bị trừ khi thu |
| DH-104 | Đúng một thao tác thắng; không còn đơn "Đã hủy" có giờ thu mà thiếu cờ hoàn tiền. Hộp Hủy đang mở mà đơn vừa được thu ở máy khác → bấm xác nhận thì web hỏi lại máy chủ, thấy khác → không hủy, dòng đỏ "…thay đổi ở máy khác…" |
| DH-105 | Đơn chưa pha: như cũ; đơn đã pha thì không sửa được |
| DH-106 | Máy sau: hộp đóng, dòng đỏ "…thay đổi ở máy khác…" |
| DH-API-02 | `phuongThucThanhToan = null` |
| DH-API-04 | PREPARING 200 (trừ kho; thiếu → 422 HET_NGUYEN_LIEU); SERVED khi chưa thu → 409 "Đơn chưa thu tiền: hãy thu tiền trước khi xác nhận đã phục vụ" |
| DH-API-07 | 409 "Đơn đã phục vụ, không hủy được" |
| DH-API-08 | 409 "Đơn đang ở trạng thái Đã thu, không thể thanh toán" |
| DH-API-12 | Chỉ câu của THROW 50000 / 50001 qua 409 / 422; lỗi SQL khác → 500 "Lỗi hệ thống" |

## 12. Nhật ký chạy

| Ngày | Commit | Chạy mục | Kết quả | Ghi chú |
|---|---|---|---|---|
| 30/11/2026 | `db696f7` | Mục 10 (DH-API-01 → 11) trên CSDL kiểm thử mới + 30 đơn mẫu | Khớp hết (01: PENDING/WAITING/không người tạo; 02: CASH; 03: 409; 04: SERVED khi chưa thu; 05: 403; 06: 409; 07: hoàn tiền; 08: 409, hình thức giữ QR_TRANSFER; 09: 409; 10: 400; 11: 400) | Mục 2–9, 11 (giao diện) chạy lần đầu trước khi bắt đầu 5B |
| 30/11/2026 | `b17d371` | Mục 2–9, 11 (giao diện, trình duyệt trong app, 2 tab: NV + QL; 375 / 768 / 1366px) trên CSDL kiểm thử mới + 30 đơn mẫu | Khớp, trừ 3 điểm đã sửa cột "Kết quả đúng" thành hành vi thật (⚠ DH-42 focus sai dòng sau khi chuyển trang; ⚠ DH-50 focus rơi sau khi lưu số; ⚠ DH-76 409 thu tiền không có câu báo) và 2 câu chữ (DH-18 ô ngày điền sẵn, DH-28 tự hết lỗi). Tranh chấp: DH-104 tái hiện được (đơn #10 Đã hủy + có giờ thu + trừ kho, không cờ hoàn tiền); DH-103 tái hiện ghi đè hình thức (đơn #13), lần này kho chỉ trừ 1 lần | Chưa chạy: DH-105 (sửa + thu cùng lúc); DH-93/94 kiểm qua mẫu `#receipt-source` + `buildReceiptFrame` (cao 104mm), chưa mở hộp thoại in; DH-113 chỉ thử Enter mở đơn, Escape đóng hộp hủy, focus về nút Hủy đơn |
| 30/11/2026 | `6f65ca0` (sau 5B.1 + 5B.2) | **5B.3** — mục 2–9, 11 như lần trên, CSDL kiểm thử mới | **Giống hệt mốc**, kể cả ⚠ DH-42, DH-50, DH-76. Thêm: đóng khung chi tiết ngay khi đang thu tiền vẫn hiện câu kết quả + cảnh báo kho (lỗi review đã sửa). DH-43: trang vẫn gọi cuộn tới khung chi tiết mỗi lần mở (kiểm qua `scrollIntoView`); khung trình duyệt ẩn không chạy cuộn mượt nên chỉ lần đầu thấy cuộn — không do code. **Khác biệt đã chấp nhận:** mở lại hộp Tạo / Sửa đơn lần 2 trở đi, trong lúc tải thực đơn ô Chọn món chỉ hiện "Đang tải thực đơn…" (trước đây còn hiện món / topping của lần mở trước); tải lỗi thì không thêm được món | DH-103, 104 (backend) không chạy lại — không đổi |
| 01/12/2026 | `a709f4f` + sửa CSS ghi chú | **5D.2** — DH-94 với 2 đơn ghi chú đủ kiểu (#392 đã thu: ngắn kèm topping, 255 ký tự, ký tự HTML / `<script>`; #393 chưa thu: chuỗi 98 ký tự gõ liền, xuống dòng, chỉ dấu cách, emoji), phiếu dựng bằng `buildReceiptFrame` K80 + K58, khung chi tiết và hộp Sửa đơn ở 1024 / 375px | Phiếu: đúng thứ tự món → topping → ghi chú, nghiêng, tự xuống dòng, không tràn (K80 cao 159 mm với ghi chú 255 ký tự), ký tự HTML in đúng chữ, không có thẻ `<script>`, ghi chú chỉ dấu cách không in; tiêu đề "HÓA ĐƠN THANH TOÁN", đơn chưa thu không có dòng hình thức. Đã sửa: chuỗi gõ liền tràn khung chi tiết (rộng 788 / 317px) và đẩy cột SL / Thành tiền ra ngoài hộp Sửa đơn (1163 / 634px); hộp Sửa đơn ở 375px cả lớp nền cuộn ngang (624 / 375px, do nhãn ẩn "Bỏ món"). code-reviewer + ui-ux-reviewer (375 / 768 / 1366px): 0 lỗi nghiêm trọng | Xuống dòng hiện thành một dòng → Sổ việc phát sinh. Máy in thật: 5D.1 |
| 01/12/2026 | `4bfd28f` | **5D.3, 5D.4** — `tests/du-lieu-mau/thu-dong-thoi.ps1` (CSDL kiểm thử mới + 30 đơn mẫu, chạy 5 lượt, 2 lượt cuối với bản sau review; trỏ sai CSDL → dừng trước khi ghi) + giao diện 1024px (QL, máy kia = gọi API) | API: 8 ca tranh chấp × 10 vòng mỗi lượt, mọi cặp 1×200 + 1×409 (không lượt nào ra 2×200 nối tiếp); giờ đông 30 đơn → 10 pha được, 20 × 422, tồn không âm; kiểm tra SQL (kho từng đơn, cờ hoàn tiền, đã phục vụ thì đã thu, đã thu có giờ + hình thức, tổng tiền, đối soát) KHỚP. Giao diện: DH-103 (#391), DH-104 (#392, web hỏi lại máy chủ nên không gửi lệnh hủy), DH-101 (#393 số 25) đúng mục 13; console chỉ có dòng 409 cố ý | Dòng 409 hiện 2 lần trong cây trợ năng (đầu trang và khung chi tiết) — đã có trong Sổ việc phát sinh (Module 7) |
| 30/11/2026 | `a544bec` (sau 5C) | Mục 13 (hành vi mới) — API (thu song song, tranh tồn, hoàn kho, script vá chạy 2 lần) + giao diện 1366 / 768 / 375px, 2 vai trò (kèm ui-ux-reviewer) | Khớp mục 13; ⚠ DH-42, DH-50, DH-76 đã sửa; đối soát kho KHỚP sau mọi bước | 5D (máy in thật, tranh chấp có kịch bản, giờ đông) chưa chạy |
