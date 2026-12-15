# Luồng rà soát 2 — Chức năng (03/12/2026)

> Phạm vi: mọi nút chức năng của từng trang — lọc, tìm, Làm mới, Thêm, Sửa, Xóa, xác nhận, thu tiền, phục vụ, hủy, xuất Excel, phân quyền.
> Cách làm: đọc mã + **bấm thử trên app thật** (web `localhost:5101`, backend `localhost:3000` trỏ CSDL kiểm thử `QuanCaPheDB_KiemThu` — **không đụng CSDL thật**).
> Ký hiệu: **[Đã thử]** = dựng lại được trên app; **[Theo mã]** = đọc mã, chưa dựng lại. Mức: **Cao** (sai dữ liệu / tiền), **TB** (sai logic, gây nhầm), **Thấp** (chưa đồng bộ, tiện dụng).
> Lưu ý quy tắc dự án: mục nào cần **luật / nút / luồng mới** được đánh dấu **"Hỏi chủ quán"** — chưa tự sửa (kế hoạch mục 1.8).

## 1. Kết luận nhanh

- Các luồng chính **chạy đúng**: đăng nhập / phân quyền, tạo đơn → bắt đầu pha → thu tiền → phục vụ, hủy đơn, tìm đơn, lọc ngày, nhập / xuất kho, chặn xóa nguyên liệu đang dùng, chặn khuyến mãi trùng ngày, xuất Excel.
- **14 mục cần cải thiện** (13 lúc rà + CN-14 thấy khi thử lại): 2 Cao, 7 TB, 5 Thấp — **đã sửa CN-02, CN-05, CN-06 (03/12/2026)**, còn 11. Thêm 6 mục đã có trong Sổ việc phát sinh vẫn còn mở (mục 4).

## 2. Lỗi / logic chưa đúng

### 2.1. Món · Danh mục · Topping

| Mã | Mức | Chức năng | Kịch bản & kết quả | Đề xuất |
|---|---|---|---|---|
| CN-01 | **Cao** | Thêm / Sửa món — giá size | [Đã thử] Tạo món "KT món giá 0", size M giá **0** → "Đã thêm món". Web chỉ chặn giá trống / âm (`SaveProduct`: `GiaBan is null or < 0`), backend cũng nhận. Món 0 đ lên tablet bán miễn phí. | Chặn giá ≤ 0 ở web (`Range(1, …)`) và backend. **Hỏi chủ quán** có món 0 đ (ví dụ nước lọc tặng) hay không trước khi chặn. |
| CN-02 ✅ | **Cao** | Thêm / Sửa món — link ảnh | [Đã thử] Dán link `abc` → form báo "Không mở được ảnh từ đường dẫn này…" nhưng **vẫn bấm Thêm món được** và `abc` được lưu vào món. Không kiểm `http(s)://` hay `/images/mon/…`. Web lẫn tablet hiện ảnh vỡ. | Khóa nút lưu / báo lỗi khi `imageBroken` hoặc link không bắt đầu bằng `http://`, `https://`, `/images/mon/`; backend kiểm cùng luật. **Đã sửa 03/12/2026:** backend trả 400 tiếng Việt khi link không bắt đầu bằng `http://`, `https://`, `/images/`; web báo ngay dưới ô và chặn lưu khi link vừa đổi không mở được (ảnh cũ tạm không tải được vẫn cho lưu). **15/12/2026 (MON-49, chủ quán chốt):** chặn lưu cả khi giữ ảnh cũ hỏng — chọn file khác hoặc Xóa ảnh rồi lưu. |
| CN-03 | TB | Nút **Công thức** (tab Topping) | [Đã thấy] Tab Món: nút khóa khi chưa chọn dòng. Tab Topping: nút **bật** khi chưa chọn, mở hộp với ô "Chọn topping" (đúng P1 nhưng khác hành vi nút cùng tên ở tab bên cạnh). Ô chọn có cả topping **ngừng bán**. | Giữ ô chọn (P1) nhưng chọn sẵn topping đang chọn trong bảng (đã có) và ẩn topping ngừng bán khỏi ô chọn, hoặc thêm "(ngừng bán)" sau tên. |
| CN-04 | Thấp | Xóa danh mục | [Theo mã] Cột hiển thị "**Số món đang bán**" có thể = 0, nhưng Xóa bị khóa "Danh mục còn N món" vì đếm **cả món ngừng bán** (`DeleteBlockedReason`). Người dùng thấy 0 món mà không xóa được. | Lý do ghi rõ: "Danh mục còn N món (kể cả món ngừng bán) — chuyển món sang danh mục khác trước". |

### 2.2. Kho nguyên liệu

| Mã | Mức | Chức năng | Kịch bản & kết quả | Đề xuất |
|---|---|---|---|---|
| CN-05 ✅ | TB | Thêm nguyên liệu — ô số | [Đã thử] Xóa trống "Tồn kho ban đầu" / "Mức cảnh báo" → lỗi tiếng Anh "The SoLuongTon field must be a number.", không lưu được, người dùng không hiểu phải nhập 0 (cùng GD-03). | `ParsingErrorMessage` tiếng Việt hoặc `decimal?` + mặc định 0 khi trống. **Đã sửa 03/12/2026:** cả 6 ô số (Kho, Món, Topping, Khuyến mãi) có câu tiếng Việt, vd "Nhập tồn kho ban đầu bằng số (chưa có thì nhập 0)." |
| CN-06 ✅ | TB | Mọi form có câu lỗi máy chủ (`error`) — thấy rõ ở **Phiếu nhập / xuất hủy** | [Đã thử] Xuất hủy 999 miếng → 422 "Chỉ còn 3 miếng…". Sửa thành 0,001 → hiện **cùng lúc** "Số lượng phải lớn hơn 0." và câu 422 **cũ**. Lý do: `error` chỉ xóa trong `OnValidSubmit`; khi kiểm tra phía web thất bại thì câu cũ ở lại. Gặp ở Món, Topping, Khuyến mãi, Tài khoản, Kho. | Thêm `OnInvalidSubmit="() => error = null"` cho các `EditForm` (hoặc xóa `error` khi một ô đổi giá trị). **Đã sửa 03/12/2026:** cả 8 form (Món, Danh mục, Topping, Nguyên liệu, Phiếu kho, Khuyến mãi, Tài khoản, Đăng nhập) bỏ câu lỗi cũ khi form không hợp lệ; Khuyến mãi bỏ cả lỗi trùng ngày. |
| CN-07 | Thấp | Phiếu xuất hủy | [Đã thử] Web không chặn trước xuất vượt tồn — chỉ backend chặn (đúng, câu báo rõ). Ô nguyên liệu đã ghi "(tồn 3 miếng)". | Đã có trong Sổ việc phát sinh (review 3.x) — giữ ghi nhận; nếu làm: `max` + kiểm trước khi gửi. |

| CN-14 | Thấp | Thêm nguyên liệu | [Đã thử 03/12] Thêm "Cà phê hạt" lần nữa (đơn vị `g`) → **lưu được**, danh sách có 2 "Cà phê hạt" (gram / g) nên phiếu kho và công thức dễ chọn nhầm. | Hỏi chủ quán: có chặn trùng tên (không phân biệt hoa thường) ở backend không — là luật mới nên chưa sửa. |

### 2.3. Khuyến mãi

| Mã | Mức | Chức năng | Kịch bản & kết quả | Đề xuất |
|---|---|---|---|---|
| CN-08 | TB | Thêm / Sửa khuyến mãi — không chọn món | [Đã thử] Tạo "KT_KHONG_MON" (0 món, **100%**, 01–02/01/2030) → lưu được. Tạo tiếp "KT2" 02–03/01/2030 → **409 trùng ngày** với KT_KHONG_MON. Nghĩa là một khuyến mãi **không giảm món nào** vẫn **chiếm ngày** và chặn khuyến mãi thật. 100% (món 0 đ) cũng không có cảnh báo. | Bắt buộc ≥ 1 món (web + backend), hoặc backend bỏ qua KM 0 món khi xét trùng ngày. Cảnh báo / hỏi lại khi % ≥ 50. **Hỏi chủ quán** chọn cách. |
| CN-09 | Thấp | Nhãn trạng thái KM | [Theo mã] "Đang áp dụng / Chưa bắt đầu / Đã kết thúc" tính theo mốc `now` lấy lúc tải trang — để trang mở qua 0 giờ, nhãn và bộ lọc trạng thái sai tới khi bấm Làm mới. | Tính lại `now` khi lọc / mỗi lần vẽ, hoặc hẹn giờ tải lại lúc 0 giờ. |

### 2.4. Đơn hàng

| Mã | Mức | Chức năng | Kịch bản & kết quả | Đề xuất |
|---|---|---|---|---|
| CN-10 | TB | Tạo đơn tại quầy — ô "Chọn món" | [Đã thấy] Mở hộp là món **đầu danh sách đã được chọn sẵn** (Tiramisu, size Vừa) — bấm "Thêm món này vào đơn" ngay là thêm món khách không gọi. Trang Món lại cố ý không chọn sẵn danh mục "tránh lưu nhầm". | Thêm dòng "Chọn món" (value 0) và khóa nút thêm tới khi chọn. |
| CN-11 ✅ | TB | Tạo / Sửa đơn — topping | [Đã thấy] Danh sách topping hiện cho **mọi** món: món bánh (Tiramisu) vẫn chọn được Kem cheese, Trân châu đen. Không có ràng buộc món ↔ topping ở web lẫn CSDL. | ✅ Đã sửa 03/12/2026: kiểu món theo danh mục (`docs/phan-tich-topping-size-theo-danh-muc.md`) — chỉ danh mục Trà sữa được chọn topping; backend 422 `TOPPING_KHONG_AP_DUNG`. |

### 2.5. Tài khoản

| Mã | Mức | Chức năng | Kịch bản & kết quả | Đề xuất |
|---|---|---|---|---|
| CN-12 | TB | Sửa tài khoản của chính mình — đặt lại mật khẩu | [Theo mã] Lưu xong gọi `LogoutAsync()` → về trang Đăng nhập **không có câu giải thích**; báo trước chỉ nằm trong `title` của ô mật khẩu (điện thoại không thấy). Người dùng tưởng bị lỗi văng ra. | Trước khi lưu: dòng `form-text` "Đổi mật khẩu của chính bạn: lưu xong phải đăng nhập lại"; trang Đăng nhập hiện "Mật khẩu đã đổi, đăng nhập lại" (truyền qua `returnUrl`/query). |
| CN-13 | Thấp | Xóa tài khoản | [Theo mã] Hộp xác nhận không nói hậu quả (các trang khác đều nói: dòng còn hay mất, có khôi phục được không). Có thể xóa tài khoản Quản lý khác (chỉ chặn tự xóa) — nếu xóa hết, chỉ còn mình người đang đăng nhập. | Thêm một câu "Tài khoản bị xóa không đăng nhập được nữa, tên đăng nhập được giải phóng; đơn cũ giữ nguyên." |

## 3. Đã thử và đạt

| Trang | Chức năng | Kết quả |
|---|---|---|
| Đăng nhập | Quản lý → `/`; Nhân viên → `/orders`, menu chỉ "Đơn hàng", không có nút Hủy đơn | Đạt |
| Phân quyền | Nhân viên mở `/products` → "Không có quyền truy cập" + tiêu đề đúng; `/abc` → "Không tìm thấy trang" | Đạt |
| Tổng quan | Xuất Excel → `BaoCaoDoanhThu_20261203.xlsx`; Chọn khoảng ngày đến < từ → "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu." | Đạt |
| Đơn hàng | Tạo đơn (SL 0 bị chặn "1 đến 50"; sửa SL dòng 99 → giữ 1 và báo) → tổng 78.000 đ đúng giá | Đạt |
| Đơn hàng | Bắt đầu pha khi chưa có số → hỏi "Nhập số / Vẫn bắt đầu"; Đã phục vụ khóa khi chưa thu; thu tiền qua hộp xác nhận; phục vụ xong → Sửa / Hủy khóa | Đạt |
| Đơn hàng | Hủy: nút xác nhận khóa khi lý do trống / chỉ khoảng trắng; đơn đã hủy khóa In hóa đơn | Đạt |
| Đơn hàng | Tìm "15a2" → chỉ giữ số "152", hiện gợi ý "Chỉ nhập số" | Đạt |
| Kho | Xuất vượt tồn → 422 rõ ràng; xóa nguyên liệu đang trong công thức → 409 liệt kê món / size / topping, nút Xóa khóa | Đạt |
| Khuyến mãi | Trùng ngày → 409 hiện dưới ô ngày; kết thúc < bắt đầu; 0% bị chặn | Đạt |
| Chung | Esc trên form có dữ liệu → "Bỏ dữ liệu đang nhập?" (Tiếp tục nhập / Bỏ và đóng) | Đạt |

**Chưa thử được lần này:** in hóa đơn (chưa có máy in — 5D.1 hoãn), tải file ảnh món, chuông SignalR khi tablet đặt đơn, Sửa đơn, lưu thật ở trang Tài khoản, thao tác của nhân viên ngoài việc xem.

## 4. Việc cũ trong Sổ việc phát sinh vẫn còn mở (không ghi trùng ở trên)

- Đang xem "đơn treo" mà tạo đơn mới → đơn mới không có trong danh sách (hỏi chủ quán).
- Khung chi tiết đơn ở 1366×768 phải cuộn mới thấy nút thu tiền / In hóa đơn (câu hỏi 7.3, chờ chọn A/B/C).
- Thao tác của chính máy này nhận lại chuông SignalR → tải thừa 1 lần.
- Backend `nhap-kho` / `xuat-huy` không kiểm `DangSuDung`.
- Ảnh món tải lên mà không lưu nằm lại trên máy chủ.
- Ở 375px nút thứ 4 của thanh Thêm · Sửa · Xóa đứng lẻ nửa hàng.

## 5. Dữ liệu thử đã tạo (chỉ trong `QuanCaPheDB_KiemThu`)

Món "KT món giá 0", khuyến mãi `KT_KHONG_MON` (01–02/01/2030), đơn #152 (đã thu, đã phục vụ), đơn #153 (đã hủy). Có thể để nguyên hoặc dựng lại CSDL kiểm thử theo `docs/kiem-thu/kich-ban-khoi.md`.

## 6. Thứ tự sửa đề xuất

1. ~~CN-02, CN-06, CN-05~~ — đã sửa 03/12/2026.
2. CN-10, CN-04, CN-03, CN-12, CN-13, CN-09 — chỉnh hành vi nhỏ, không thêm luồng.
3. **Hỏi chủ quán trước:** CN-01 (món 0 đ), CN-08 (KM không món / 100%), CN-11 (topping theo món), CN-14 (trùng tên nguyên liệu).
