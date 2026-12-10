# Quy trình nghiệp vụ chuẩn của web admin (08/12/2026)

Tài liệu này chốt **một quy trình chung** cho các trang quản lý: Món, Topping, Danh mục, Kho, Đơn hàng.
Mục tiêu: thao tác ít, mỗi nút chỉ làm một việc, mỗi dữ liệu chỉ nhập ở một chỗ.
Mọi lần sửa sau này phải làm theo tài liệu này. Muốn đổi quy trình thì sửa tài liệu trước, chủ quán duyệt rồi mới sửa code.

Cách làm được tham khảo từ các phần mềm bán hàng F&B phổ biến (KiotViet, Sapo, iPOS, Loyverse):
- Hàng có hai loại: **hàng chế biến** (đồ uống pha theo định lượng nguyên liệu) và **hàng bán thẳng** (bánh, nước đóng chai: chính món đó có tồn kho, không có công thức).
- **Ngừng kinh doanh** và **Xóa** là hai việc khác nhau: ngừng thì còn trong danh sách và bán lại được; xóa thì biến khỏi danh sách, nhưng hóa đơn và báo cáo cũ vẫn giữ nguyên.
- Kho thực phẩm quản lý theo **lô**: mỗi lần nhập là một lô có ngày nhập và hạn sử dụng; bán thì trừ lô hết hạn sớm nhất trước (FEFO).

---

## 1. Nguyên tắc chung cho mọi trang quản lý

| Nút | Làm gì | Không làm gì |
|---|---|---|
| **Thêm** | Mở form trống, nhập đủ mọi thông tin của bản ghi (kể cả công thức / định lượng) trong **một form** | Không có ô Trạng thái (bản ghi mới luôn đang dùng) |
| **Sửa** | Mở đúng form đó với dữ liệu cũ + ô **Trạng thái** | Không tách phần sửa ra hộp khác |
| **Xóa** | Hỏi xác nhận một câu → bản ghi **biến khỏi mọi danh sách** | Không biến thành "đổi trạng thái" |

- Trạng thái chỉ đổi trong form **Sửa** (ô sổ xuống "Trạng thái").
- Không có chữ giải thích trên giao diện: chỉ có nhãn ô, lỗi, trạng thái đang tải, kết quả thao tác.
- Mỗi cột trong bảng chỉ hiện đúng dữ liệu của cột đó; không lặp lại dữ liệu cột khác.
- Mỗi dữ liệu chỉ có **một nơi nhập**.

### 1.1 Xóa

| Trường hợp | Kết quả |
|---|---|
| Bản ghi chưa từng dùng (chưa có trong đơn, lịch sử kho, công thức) | Xóa hẳn khỏi CSDL |
| Bản ghi đã có trong đơn cũ / lịch sử kho | Đánh dấu **đã xóa** (`DaXoa = 1`): biến khỏi mọi danh sách, ô chọn, tablet, bộ lọc. Đơn cũ, hóa đơn, báo cáo, lịch sử kho vẫn giữ tên đã lưu |
| Đang bị dùng ở chỗ còn hoạt động | **Chặn**, nói rõ phải làm gì trước (xem bảng dưới) |

| Trang | Chặn xóa khi | Câu báo |
|---|---|---|
| Món / Topping | Đang có trong đơn chưa xong (chờ, đang pha, chưa thu tiền) | "Đang có trong đơn chưa xong" |
| Danh mục | Còn món chưa xóa | "Danh mục còn n món" |
| Nguyên liệu pha chế | Đang nằm trong công thức của món / topping chưa xóa; hoặc **còn hàng trong kho** | "Đang dùng trong công thức: …" / "Còn n … trong kho — xuất hủy hết trước khi xóa" |
| Hàng bán sẵn (bánh) | Không xóa ở trang Kho — xóa món bánh thì hàng kho của nó xóa theo | — |
| Khuyến mãi | Không chặn — xóa hẳn (như hiện nay) | — |
| Tài khoản | Tài khoản Quản lý (như hiện nay) | — |

Hộp xác nhận chỉ có một câu: "Xóa món **Bánh kem**?" + nút Hủy / Xóa. Xóa xong không khôi phục trên giao diện.

### 1.2 Trạng thái

| Trang | Trạng thái chọn trong Sửa | Trạng thái hệ thống tự tính |
|---|---|---|
| Món / Topping | Đang bán · Tạm hết · Ngừng bán | **Tạm hết** khi kho không đủ để làm (gộp với "Tạm hết" chọn tay — bỏ hẳn nhãn "Hết nguyên liệu") |
| Nguyên liệu | Đang sử dụng · Ngừng sử dụng | Tồn: **Đủ dùng · Sắp hết · Hết hàng**; hạn: **Sắp hết hạn · Có hàng quá hạn** |

- "Sắp hết" = phần **dùng được** (Trong kho trừ hàng quá hạn) ≤ mức cảnh báo; dùng được = 0 → "Hết hàng". Bỏ lựa chọn lọc "Cần nhập thêm" (trùng nghĩa với Sắp hết).
- Ngừng bán / Ngừng sử dụng: vẫn hiện trong bảng, Sửa lại để dùng tiếp.

---

## 2. Danh mục

- Thêm / Sửa: **Tên danh mục** + **Kiểu món** (Pha chế theo size · Pha chế một giá · Bán sẵn).
- Kiểu món quyết định form món: theo size (trà sữa: Size M bắt buộc, Size L tùy, có topping) · một giá (cà phê, trà: một giá + công thức) · bán sẵn (bánh: một giá, không công thức).
- **Không đổi kiểu món** của danh mục đang có món (chặn, báo "Danh mục đang có n món"). Muốn đổi: chuyển món sang danh mục khác hoặc xóa món trước.
- Ô chọn danh mục ở form món **chỉ hiện tên danh mục**.

## 3. Món

### 3.1 Thêm / Sửa món (một form)

| Kiểu món | Các ô |
|---|---|
| Pha chế theo size | Tên · Danh mục · Ảnh · Giá + công thức Size M (bắt buộc) · Size L (tùy) |
| Pha chế một giá | Tên · Danh mục · Ảnh · Giá · Công thức |
| **Bán sẵn (bánh)** | Tên · Danh mục · Ảnh · Giá. **Không có ô chọn hàng trong kho.** |

**Bánh = hàng bán thẳng:** thêm món bánh thì hệ thống tự tạo một hàng bán sẵn trong Kho **cùng tên** (đơn vị "cái"), gắn vào món. Đổi tên món → tên hàng kho đổi theo. Xóa món → hàng kho xóa theo. Số bánh nhập ở trang Kho bằng phiếu **Nhập hàng** (có lô + hạn). Hết bánh trong kho → món tự **Tạm hết**.

- Đổi danh mục của món chỉ trong cùng kiểu món (bánh ↔ đồ uống không đổi được: khác cách quản lý kho).
- Công thức nhập và sửa **chỉ trong form Thêm / Sửa** (một nơi nhập). Nút **Công thức** giữ lại để **xem** (nhân viên quên thì tra), chỉ đọc. Món bánh không có công thức → nút Công thức tắt khi chọn món bánh.

### 3.2 Bảng món

| Cột | Nội dung |
|---|---|
| Mã · Ảnh · Tên · Danh mục | như hiện nay |
| Giá bán | chỉ giá (theo size với trà sữa). Không ghi "(thiếu nguyên liệu)" |
| Trạng thái | một nhãn: Đang bán / Tạm hết / Ngừng bán |

## 4. Topping

- Thêm / Sửa (một form): **Tên · Giá thêm · Nguyên liệu pha chế · Lượng cho 1 phần** (+ Trạng thái khi Sửa).
- Định lượng nhập và sửa **chỉ trong form Thêm / Sửa**. Nút **Định lượng** giữ lại để **xem** định lượng của topping đang chọn (chỉ đọc).
- Bảng: Mã · Tên · Giá thêm · Trạng thái.

## 5. Kho

Chi tiết luật kho (nguyên tắc, cách gọi các con số, quy tắc sửa đổi): `quy-trinh-kho-nguyen-lieu.md`.

**Chủ quán quyết 10/12/2026** (chi tiết và thứ tự làm ở tài liệu kho, mục 4): bỏ chữ "lô" khỏi giao diện, xuất hủy không chọn lô (Đợt 2);
kho tính theo kg / lít ở mọi nơi kể cả CSDL, công thức vẫn gam / ml (Đợt 3); phiếu nhập có ô Giá nhập, báo cáo có lãi gộp (Đợt 4).
Các mục 5.2–5.5 dưới đây là hiện trạng; đợt nào làm xong thì sửa mục tương ứng theo tài liệu kho.

### 5.1 Hai loại hàng

| Loại | Tạo ở đâu | Dùng cho |
|---|---|---|
| Nguyên liệu pha chế (kg, lít, quả; công thức ghi gam / ml) | Trang Kho → **Thêm nguyên liệu** | Công thức đồ uống, định lượng topping |
| Hàng bán sẵn (bánh) | **Tự tạo** khi thêm món bánh | Món bánh |

### 5.2 Thêm / Sửa nguyên liệu

- Thêm: **Tên · Đơn vị tính · Mức cảnh báo**. Đơn vị tính chọn trong **kg · lít · cái · quả**; số lượng kho tối đa 3 chữ số lẻ (1 gam = 0,001 kg). Không có ô tồn ban đầu / hạn sử dụng: hàng vào kho **chỉ** bằng phiếu Nhập hàng (một nơi nhập hạn duy nhất).
- Sửa: các ô trên + **Trạng thái** + bảng **Hàng trong kho** (Ngày nhập · Còn lại · Hết hạn ngày); sửa được **Hết hạn ngày** của từng dòng (nhập sai hạn thì sửa ở đây). Ngày nhập không sửa (là ngày lập phiếu). **Đơn vị tính** không đổi được khi nguyên liệu đã có lô hoặc lịch sử kho.

### 5.3 Lô hàng và hạn sử dụng

- **Hạn sử dụng chỉ là một ngày: ngày hết hạn** (như in trên bao bì). Người nhập chỉ điền "Hết hạn ngày". Hàng dùng được **đến hết ngày đó**; từ ngày hôm sau là hàng hết hạn. Không cần "dùng từ ngày nào": hàng dùng được ngay từ lúc nhập.
- **Mỗi lần nhập hàng = một lô**. Lô tự ghi **Ngày nhập** = ngày lập phiếu (không phải nhập tay) để biết hàng nào cũ, hàng nào mới.
- Ví dụ đào ngâm: lô 1 còn 1 kg, hạn 09/12; hôm nay nhập lô 2 5 kg, hạn 30/12. Bảng kho hiện tổng 6 kg; form Sửa hiện 2 dòng lô riêng. Khi pha, hệ thống trừ lô 1 (gần hết hạn) trước rồi mới trừ lô 2. Lô 1 qua 09/12 mà còn hàng → nhãn "Có hàng quá hạn", không bị trừ khi pha, chủ quán **Xuất hủy** lô đó.
- Sắp hết hạn: còn ≤ 3 ngày.

### 5.3a Theo dõi hạn (quản lý / báo)

| Nơi | Hiện gì |
|---|---|
| Bảng kho, cột **Ngày hết hạn** | Ngày hết hạn sớm nhất của các lô còn hàng |
| Bảng kho, cột **Tình trạng** | Nhãn **Sắp hết hạn** (≤ 3 ngày) / **Có hàng quá hạn** |
| Ô cảnh báo đầu trang Kho | Liệt kê nguyên liệu **sắp hết / hết hàng** và nguyên liệu **có lô sắp hết hạn / đã quá hạn** (kèm ngày) |
| Bộ lọc **Hạn sử dụng** | Tất cả · Sắp hết hạn · Có hàng quá hạn |
| Form **Sửa** | Bảng Hàng trong kho: Ngày nhập · Còn lại · Hết hạn ngày |
| Lịch sử kho | Mỗi dòng ghi hạn của phần hàng bị cộng / trừ |
| Xử lý hàng quá hạn | Phiếu **Xuất hủy** (không chọn lô: trừ phần quá hạn trước, rồi hạn gần trước), lý do bắt buộc (được cả khi nguyên liệu đã ngừng sử dụng) |

### 5.4 Phiếu Nhập / Xuất hủy

| Phiếu | Ô |
|---|---|
| Nhập hàng | Nguyên liệu · Số lượng · **Hết hạn ngày** (không trước hôm nay) · Ghi chú |
| Xuất hủy | Nguyên liệu · Số lượng · Lý do (bắt buộc) |

### 5.5 Bảng kho

| Cột | Nội dung |
|---|---|
| Mã · Tên (loại hàng dưới tên) | |
| Trong kho | tổng còn lại của các lô (kể cả lô quá hạn chưa hủy) |
| Ngày hết hạn | hạn sớm nhất của các lô còn hàng |
| Mức cảnh báo | |
| Tình trạng | Đủ dùng / Sắp hết / Hết hàng theo phần dùng được (+ Sắp hết hạn / Có hàng quá hạn) |

- Bộ lọc tình trạng: Đủ dùng · Sắp hết · Hết hàng.
- Bỏ nút **Lô hàng** riêng (lô xem và sửa trong form Sửa).

**Chủ quán duyệt 08/12/2026** (giữ nút Công thức / Định lượng để xem; hạn sử dụng = ngày hết hạn).

## 6. Đơn hàng — form tạo / sửa đơn

- Chọn món → ô **Giá** (ô dữ liệu có khung, chỉ đọc) luôn hiện giá của lựa chọn đang chọn; trà sữa có thêm ô **Kích cỡ** (chỉ tên size).
- **Topping**: danh sách dọc, mỗi dòng một topping (ô tick · tên · giá thêm bên phải).
- Bỏ dòng chữ giải thích dưới bảng món.

---

## 7. Thay đổi kỹ thuật cần làm

**CSDL (cần chủ dự án đồng ý — luật 07/12/2026):** bản vá `XoaDuLieu_20261208.sql`
- Thêm cột `DaXoa BIT NOT NULL DEFAULT 0` cho `TenMon`, `Topping`, `NguyenLieu`, `DanhMuc`.
- Không đổi dữ liệu đang có. Xuất lại `CoffeeShopDB_Final.sql`, chạy lên DB thật sau khi sao lưu `.bak`.

**Backend (`01-Backend-api`):**
- `DELETE mon | topping | danh-muc | nguyen-lieu`: xóa hẳn nếu chưa dùng, không thì `DaXoa = 1`; chặn theo bảng 1.1. Mọi danh sách (kể cả tablet) bỏ bản ghi `DaXoa`.
- Món bán sẵn: `POST mon` không cần `congThuc` — tự tạo `NguyenLieu` loại `BAN_SAN` cùng tên, gắn công thức 1 dòng định lượng 1; `PATCH mon` đổi tên thì đổi tên hàng kho; xóa món thì xóa hàng kho. Chặn đổi danh mục khác kiểu; chặn đổi kiểu danh mục đang có món.
- Thêm `PATCH nguyen-lieu/{id}/lo/{maLo}` (sửa hạn sử dụng của lô).
- `openapi.yaml` + `.http` cập nhật theo. Tablet: không phải sửa (chỉ thấy ít món hơn).

**Web admin:** làm theo mục 1–6; bỏ mọi chữ giải thích còn sót.
