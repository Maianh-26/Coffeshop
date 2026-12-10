# Quy trình quản lý kho nguyên liệu (10/12/2026)

Tài liệu này là **luật gốc của trang Kho** (web admin) và của mọi chỗ khác làm thay đổi kho: tablet bắt đầu pha, hủy đơn, báo cáo.
Nó chi tiết hóa mục 5 của `quy-trinh-nghiep-vu-chuan.md`. Hai tài liệu không được mâu thuẫn: sửa một bên thì sửa cả bên kia.

**Cách dùng tài liệu:** muốn sửa hay cải tiến bất cứ gì liên quan tới kho thì làm theo mục 6 (Quy tắc sửa đổi). Không sửa code
trước khi tài liệu được sửa và chủ quán duyệt.

**Quy mô áp dụng: quán gia đình, một Quản lý.** Chủ quán làm mọi việc kho trên web; nhân viên chỉ bán trên tablet, kho tự trừ.
Cách nhập hàng của quán là **hết hàng mới nhập**, nên mỗi nguyên liệu chỉ có một đợt hàng trên kệ. Vào ngày 10/12/2026,
chỉ 1 trên 60 nguyên liệu còn hàng có từ 2 đợt trở lên. Vì vậy **kho không quản lý theo lô, kể cả trong CSDL** (Q5): mỗi
nguyên liệu có một con số Trong kho, một ngày hết hạn và một giá 1 đơn vị.

**Bốn việc kho phải trả lời đúng:**
1. Còn bao nhiêu, có đủ bán không?
2. Hàng nào sắp hết hạn hoặc đã quá hạn?
3. Cần mua thêm gì?
4. Tiền nguyên liệu bao nhiêu, lãi bao nhiêu? (mục 3.8)

Ký hiệu: ✔ đã làm đúng · ✘ chưa làm (có mã việc ở mục 4).

**Quyết định của chủ quán ngày 10/12/2026:**

| # | Quyết định | Mục |
|---|---|---|
| Q1 | **Bỏ chữ "lô" và bảng lô khỏi giao diện.** Mỗi nguyên liệu hiện Trong kho và một ngày hết hạn. | 3.1, 3.5, 3.9 |
| Q2 | **Kho tính theo kg / lít ở mọi nơi, kể cả CSDL.** Công thức món vẫn ghi gam / ml; khi trừ kho, máy chia cho hệ số. | 3.10 |
| Q3 | **Phiếu nhập có ô Giá nhập** = tiền trả cho cả số hàng của phiếu, không bắt buộc. Báo cáo có tiền nguyên liệu và lãi gộp. | 3.2, 3.8 |
| Q4 | **Không làm** kiểm kê / điều chỉnh hao hụt, hủy phiếu nhập, phiếu nhập nhiều dòng. | 5 |
| Q5 | **Bỏ hẳn lô trong CSDL** (chủ quán duyệt 10/12/2026, thay một phần Q1): xóa bảng `LoNguyenLieu` và `LichSuKho.MaLo`. Hạn và giá ghi trên nguyên liệu. Nhập thêm khi còn hàng: **giữ ngày hết hạn sớm hơn**, giá 1 đơn vị **tính bình quân**. Bỏ tiền nguyên liệu mỗi ly. | 1, 3 |

---

## 1. Nguyên tắc gốc (không thay đổi nào được phá)

| # | Nguyên tắc | Ý nghĩa thực tế |
|---|---|---|
| N1 | **Một nguyên liệu = một đợt hàng.** `NguyenLieu` giữ Trong kho (`SoLuongTon`), ngày hết hạn (`HanSuDung`) và giá 1 đơn vị (`DonGiaNhap`) của hàng đang có. Không có bảng lô. | Trong kho chỉ đổi qua giao dịch kho; không có chỗ nào gõ thẳng số tồn. |
| N2 | **Mọi thay đổi số lượng có một dòng Lịch sử kho**, kèm số tiền của dòng đó (`ThanhTien`) khi biết giá. | Lịch sử luôn kể đủ chuyện đã xảy ra. Hàng có trước khi dùng phần mềm không ghi bù (chủ quán quyết 10/12/2026). |
| N3 | **Sai thì bù bằng giao dịch mới**, không xóa hay sửa số của dòng lịch sử cũ. | |
| N4 | **Hàng quá hạn không dùng được.** Qua ngày hết hạn thì **cả số Trong kho** là hàng quá hạn: không pha, không bán, chờ xuất hủy. | Sữa hết hạn 08/12 mà ngày 09/12 còn 2 lít thì dùng được 0 lít. |
| N5 | **Đơn vị tính cố định** khi nguyên liệu đã có hàng nhập hoặc lịch sử. | 5 kg không bỗng thành 5 gam. |
| N6 | **Tồn không bao giờ âm.** Giao dịch nào làm âm thì bị từ chối cả giao dịch. | Hai máy thao tác cùng lúc cũng không âm. |
| N7 | **Một đơn vị cho một nguyên liệu ở mọi nơi trong kho:** CSDL, API, web, báo cáo cùng kg / lít / cái / quả. Chỉ công thức món ghi đơn vị nhỏ (gam / ml). | Không có chỗ nào đổi số khi hiện ra (mục 3.10). |

### 1.1 Các loại giao dịch kho (danh sách đóng)

| Loại | Dấu | Ai tạo | Khi nào | Trạng thái |
|---|---|---|---|---|
| `NhapHang`: Nhập hàng | + | Quản lý | Hàng mua về | ✔ |
| `TieuHaoTheoDon`: Dùng cho đơn | − | Hệ thống | Bấm **Bắt đầu pha** | ✔ |
| `HoanKhoHuyDon`: Hoàn kho do hủy đơn | + | Hệ thống | Hủy đơn bị trừ kho theo luật cũ mà chưa pha | ✔ |
| `XuatHuy`: Xuất hủy | − | Quản lý | Hàng quá hạn, hỏng, đổ vỡ, nhập dư bị bỏ đi | ✔ |

Thêm loại mới thì sửa bảng này trước (mục 6).

---

## 2. Vòng vận hành của quán

| Lúc | Việc của Quản lý | Hệ thống tự làm |
|---|---|---|
| **Đầu ngày** (2 phút) | Mở trang Kho, đọc ô cảnh báo. Có hàng **quá hạn** thì bỏ hàng đi và lập **Xuất hủy**. Hàng **sắp hết / hết hàng** thì ghi vào danh sách đi mua. | Tính tình trạng tồn và hạn |
| **Trong ngày** | Không làm gì với kho | Bắt đầu pha thì trừ kho theo công thức. Thiếu hoặc quá hạn thì chặn pha, món hiện **Tạm hết** trên tablet. |
| **Hàng về** | Lập **phiếu Nhập hàng** ngay khi nhận: số lượng theo kg / lít, giá nhập, ngày hết hạn in trên bao bì | Cộng Trong kho, cập nhật ngày hết hạn và giá 1 đơn vị |
| **Cuối tháng** | Xem tiền nguyên liệu và lãi gộp | Tính từ lịch sử kho và giá nhập |

---

## 3. Chi tiết từng bước

Mỗi bước gồm: ô nhập → hệ thống làm gì → ràng buộc → hiện trạng.

### 3.1 Khai báo nguyên liệu (Thêm / Sửa)

- **Thêm:** Tên · Đơn vị tính · Mức cảnh báo. Không có ô tồn ban đầu, vì hàng vào kho chỉ bằng phiếu Nhập. ✔
- **Đơn vị tính:** chọn trong danh sách cố định **kg · lít · cái · quả** (mục 3.10), không gõ tự do. ✔
  Đơn vị bị khóa khi đã có hàng nhập hoặc lịch sử (N5). ✔
- **Mức cảnh báo** nhập theo đơn vị kho, ví dụ 0,5 kg; tối đa 3 chữ số lẻ. ✔
- **Hàng bán sẵn (bánh):** tự tạo khi thêm món bánh, đơn vị "cái", xóa theo món. ✔
- **Sửa:** các ô trên, Trạng thái, và ô **Hết hạn ngày** (chỉ hiện khi còn hàng; nhập sai hạn thì sửa ở đây). Không sửa được
  Trong kho và giá. ✔ (Đ4-3)

### 3.2 Nhập hàng

- **Ô:** Nguyên liệu · Số lượng (theo kg / lít / cái / quả, tối đa 3 chữ số lẻ) · **Giá nhập** · Hết hạn ngày · Ghi chú.
- **Hết hạn ngày** bắt buộc và không được trước hôm nay. ✔
- **Giá nhập** = số tiền trả cho **cả số hàng của phiếu**, ví dụ 10 kg đường hết 300.000 đ. Không bắt buộc, không được âm.
  Máy tự tính giá 1 đơn vị; người nhập không phải tự chia. ✔ (Đ4-2, Đ4-3)
- **Hệ thống**, trong một transaction:
  - cộng Trong kho, ghi một dòng `NhapHang` (`ThanhTien` = giá nhập);
  - **ngày hết hạn:** kho đang hết hàng → lấy hạn của phiếu; còn hàng → giữ **ngày sớm hơn** giữa hạn cũ và hạn mới, để phần
    hàng cũ không bị dùng quá hạn (hàng cũ chưa có hạn → lấy hạn của phiếu);
  - **giá 1 đơn vị:** kho đang hết hàng → Giá nhập ÷ Số lượng; còn hàng → bình quân
    (Trong kho × giá cũ + Giá nhập) ÷ (Trong kho + Số lượng). Thiếu giá cũ hoặc phiếu không có giá → giá 1 đơn vị để trống
    (chưa đủ giá) cho tới khi kho hết hàng và nhập lại có giá.
  - Ví dụ: còn 2 kg đường giá 30.000 đ/kg, nhập 10 kg hết 330.000 đ → 12 kg, (60.000 + 330.000) ÷ 12 = 32.500 đ/kg.
- Chỉ nhập được cho nguyên liệu **đang sử dụng** và **không còn hàng quá hạn** (phải xuất hủy hàng quá hạn trước, nếu không
  hàng mới cũng bị tính là quá hạn). ✔ (Đ4-2)

### 3.3 Dùng cho đơn (tự động)

- Bấm **Bắt đầu pha** thì `sp_BatDauPhaVaTruKho` chạy:
  - tính lượng cần theo công thức món, size và định lượng topping, nhân số lượng;
  - **đổi sang đơn vị kho** (mục 3.10);
  - nguyên liệu **quá hạn** coi như còn 0;
  - thiếu dù chỉ một nguyên liệu thì không trừ gì và báo thiếu từng nguyên liệu;
  - mỗi nguyên liệu ghi một dòng `TieuHaoTheoDon`, `ThanhTien` = số lượng × giá 1 đơn vị lúc trừ (trống nếu chưa có giá).

  ✔
- **Giữ hàng cho đơn chờ hôm nay:** tablet chỉ cho đặt phần **dùng được** chưa bị đơn chờ khác giữ (`TonDungDuoc`).
  - Phần giữ này không trừ kho và không hiện trên trang Kho.
  - Tồn dùng được đổi sang đơn vị công thức (× hệ số) để so với lượng công thức và phần giữ. ✔
- **Giới hạn đã biết:** máy chỉ trừ theo công thức. Nó không biết nhân viên cân dư vài gam, làm rơi vãi hay pha hỏng phải làm
  lại. Không theo dõi phần hao hụt này (Q4).
  - Đổ bỏ cả một lượng lớn thì Quản lý lập Xuất hủy.
  - Số trên máy có thể lệch dần so với kệ. Chủ quán biết khi thấy hàng hết sớm hơn máy báo.

### 3.4 Hủy đơn

- Đơn **chưa pha**: chưa trừ gì, nên không làm gì với kho. ✔
- Đơn **đã bắt đầu pha**: nguyên liệu coi như đã dùng, không cộng lại. ✔
- Đơn cũ bị trừ lúc thu tiền (luật cũ) mà chưa pha: cộng lại đúng số đã trừ, cùng số tiền (`HoanKhoHuyDon`). ✔

### 3.5 Xuất hủy

- **Ô:** Nguyên liệu · Số lượng · Lý do (bắt buộc). ✔
- **Hệ thống:** trừ Trong kho, ghi một dòng `XuatHuy` (`ThanhTien` = số lượng × giá 1 đơn vị). ✔
- Số lượng không được lớn hơn Trong kho.
- Hàng quá hạn **không tự xuất hủy**, vì phần mềm không biết hàng đã thực sự bỏ đi hay chưa. Hàng quá hạn chưa hủy vẫn nằm
  trong **Trong kho** nhưng **dùng được** = 0 (N4).
- Xuất hủy được cả nguyên liệu **ngừng sử dụng**. ✔
- **Nhập dư số lượng** thì Xuất hủy phần dư với lý do "Nhập sai". **Nhập sai hạn** thì sửa trong form Sửa. Giá nhập không
  sửa được (không có hủy phiếu nhập, Q4).

### 3.6 Theo dõi và cảnh báo

| Con số | Cách tính | Hiện trạng |
|---|---|---|
| **Trong kho** | `SoLuongTon`, kể cả hàng quá hạn chưa hủy | ✔ |
| **Dùng được** | Quá hạn → 0; còn lại → Trong kho | ✔ |
| **Tình trạng tồn** | Theo Dùng được: bằng 0 → Hết hàng; ≤ mức cảnh báo → Sắp hết; còn lại → Đủ dùng | ✔ |
| **Tình trạng hạn** (chỉ khi còn hàng) | Ngày hết hạn trước hôm nay → Có hàng quá hạn; còn ≤ 3 ngày → Sắp hết hạn | ✔ |
| **Ngày hết hạn** (cột) | `HanSuDung` khi còn hàng | ✔ |
| Ô cảnh báo đầu trang | Liệt kê theo hai tình trạng trên | ✔ |

"Sắp hết" chỉ có **một luật: so với mức cảnh báo**. Dự báo "còn N ngày" mà API đang tính không dùng cho trạng thái.

### 3.7 Ngừng sử dụng / Xóa nguyên liệu

- **Ngừng sử dụng:** bị chặn khi nguyên liệu còn trong công thức món / topping đang bán. ✔
  Sau khi ngừng: không nhập được, vẫn xuất hủy được, vẫn hiện trong bảng. ✔
- **Xóa:** bị chặn khi còn trong công thức hoặc còn hàng trong kho. Phải xuất hủy hết trước. ✔

### 3.8 Giá nhập, tiền nguyên liệu và lãi gộp (✔ Đ4, 10/12/2026)

Mục đích: biết **lãi thật** của quán. Doanh thu đã có sẵn (lấy từ đơn đã thu tiền). Giá nhập là **chi phí**, không phải
doanh thu, và không làm thay đổi cách quản lý số lượng hay hạn.

- **Lưu:** giá 1 đơn vị của hàng đang có ở `NguyenLieu.DonGiaNhap` (mục 3.2). Mỗi dòng lịch sử lưu luôn số tiền của nó
  (`LichSuKho.ThanhTien`, luôn ≥ 0, dấu theo loại giao dịch) tính **lúc ghi dòng**, nên báo cáo chỉ cộng lại, đổi giá sau này
  không làm đổi số của tháng cũ. Ví dụ: ly trà dùng 20 g đường = 0,020 kg; 0,020 × 30.000 = 600 đ.
- **Dòng không có tiền** (lịch sử trước 10/12/2026, hoặc hàng chưa có giá) thì báo cáo ghi **"Chưa đủ giá"** cho con số đó.
  Không tính thành 0 đồng, không đoán.
- **Báo cáo theo khoảng ngày** (trang Tổng quan, file Excel):

| Dòng | Cách tính |
|---|---|
| Doanh thu thuần | Đã có |
| Tiền nguyên liệu đã dùng | Tiền các dòng `TieuHaoTheoDon` − tiền các dòng `HoanKhoHuyDon` trong khoảng |
| Tiền hàng xuất hủy | Tiền các dòng `XuatHuy` trong khoảng |
| **Lãi gộp** | Doanh thu thuần − hai dòng trên |
| Tiền nhập hàng | Tổng Giá nhập của các phiếu nhập trong khoảng (tiền đã chi, không dùng để tính lãi) |

  Lãi trừ theo **phần đã dùng**, không trừ theo tiền đã chi. Dòng hoàn kho tính theo ngày hoàn (như tiền hoàn của
  doanh thu), nên khoảng ngày chỉ chứa ngày hoàn có thể ra tiền nguyên liệu âm. Hàng nhập cuối tháng mà dùng ở tháng sau thì không làm tháng
  này lỗ oan.
- **Không làm:** tiền nguyên liệu mỗi ly (chủ quán bỏ 10/12/2026), nhà cung cấp, công nợ, thuế.

### 3.9 Cách gọi các con số (thống nhất trên giao diện và tài liệu)

Dùng chữ thường ngày của người bán hàng. Không dùng "lô", "tồn đầu kỳ", "tồn còn hạn".

| Gọi là | Nghĩa | Ví dụ (sữa tươi) | Dùng ở đâu |
|---|---|---|---|
| **Trong kho** | Mọi hàng đang nằm trên kệ, kể cả hàng quá hạn chưa bỏ | 2 lít | Cột bảng Kho |
| **Dùng được** | Phần trong kho **chưa quá hạn**; chỉ phần này được pha, được bán | 0,2 lít | Tình trạng Đủ dùng / Sắp hết / Hết hàng, món Tạm hết |
| **Quá hạn** | Phần đã qua ngày hết hạn, chờ đem bỏ | 1,8 lít | Nhãn "Có hàng quá hạn", ô cảnh báo |

- Luôn đúng: **Trong kho = Dùng được + Quá hạn.**
- **Nguyên liệu còn hàng mà chưa có hạn** (hàng có sẵn trước 06/12/2026): coi là dùng được; chủ quán xem hàng thật rồi điền
  **Hết hạn ngày** trong form Sửa.

### 3.10 Đơn vị tính và quy đổi (✔ Đ3, 10/12/2026)

**Nguyên tắc: kho lưu và hiện cùng một đơn vị (kg / lít / cái / quả) ở mọi nơi (N7). Chỉ công thức món ghi đơn vị nhỏ, và
việc đổi xảy ra đúng một lần, lúc tính lượng cần trừ.**

| Nhóm | Đơn vị kho (CSDL, API, trang Kho, lịch sử, báo cáo) | Đơn vị công thức (pha chế cân / đong) | Hệ số |
|---|---|---|---|
| Cân | **kg** | gam | 1000 |
| Đong | **lít** | ml | 1000 |
| Đếm | **cái**, **quả** | cái, quả | 1 |

- Hệ số suy ra từ đơn vị kho. Nó nằm ở **một chỗ duy nhất trong CSDL**: cột tính toán `NguyenLieu.HeSoCongThuc` (kg, lít →
  1000; còn lại → 1). Thủ tục trừ kho, `TonDungDuoc` và báo cáo đều đọc cột này, không tự viết số 1000. Cột tính thứ hai
  `NguyenLieu.DonViCongThuc` (kg → gam, lít → ml, còn lại giữ nguyên) là đơn vị công thức; API trả về `donViCongThuc`.
- Việc đổi chỉ nằm ở **hai chỗ**: thủ tục trừ kho chia lượng công thức cho hệ số (ra đơn vị kho); `TonDungDuoc` nhân tồn dùng
  được với hệ số (ra đơn vị công thức) để so thẳng với lượng công thức và phần đơn chờ giữ.
- **Lượng trừ kho = Lượng công thức × Số ly ÷ Hệ số.**
  Ví dụ: 3 ly bạc xỉu, mỗi ly 25 g cà phê → 25 × 3 ÷ 1000 = **0,075 kg**. Kho 2,000 kg còn **1,925 kg**; lịch sử ghi
  −0,075 kg cho đơn đó.
- **Không sai số:**
  - Cột số lượng của kho lưu **3 chữ số thập phân**, nên 1 g = 0,001 kg được ghi chính xác.
  - Công thức hiện toàn số nguyên gam / ml (1–200, kiểm ngày 10/12/2026), nên chia 1000 luôn ra đúng 3 chữ số lẻ, không làm
    tròn.
  - Kiểu `DECIMAL` cộng trừ chính xác tuyệt đối, trừ bao nhiêu đơn vẫn khớp đến từng gam.
  - Công thức chỉ được nhập số nguyên gam / ml (đã đúng ở dữ liệu hiện có; API kiểm khi lưu).
- **Công thức món và định lượng topping** vẫn ghi và hiện gam / ml. Ô đơn vị trong công thức hiện đơn vị công thức suy ra từ
  đơn vị kho (kg → gam, lít → ml).
- **Câu thiếu nguyên liệu** (422 `HET_NGUYEN_LIEU`, trang Đơn hàng) báo theo **đơn vị công thức**, ví dụ "Cà phê: cần 75 gam,
  còn 50 gam": lượng cần tính từ công thức (gam / ml) nên giữ cùng đơn vị, không làm tròn.
- **Hiển thị số:** tối đa 3 chữ số lẻ, bỏ số 0 thừa (1,925 kg · 4,94 lít · 2 kg).

---

## 4. Danh sách việc cần làm (theo đợt)

Thứ tự bắt buộc: Đợt 2 → Đợt 3 → Đợt 4 (Đợt 2–4 xong 10/12/2026).
Mỗi việc làm theo trình tự: gọi skill → sửa → build sạch 2 phía và `dotnet test` → agent review → kịch bản thử (mục 6) →
commit riêng.
**Mọi bản vá SQL phải hỏi chủ quán trước** (nêu đổi gì, vì sao, ảnh hưởng gì), sao lưu `.bak` trước khi chạy lên CSDL thật,
rồi xuất lại `CoffeeShopDB_Final.sql`.

### Đợt 1: Sửa cho đúng nguyên tắc (xong 10/12/2026)

| Mã | Việc |
|---|---|
| Đ1-0 | Đồng bộ `quy-trinh-nghiep-vu-chuan.md` với tài liệu này |
| Đ1-1 | Tình trạng tồn tính theo **Dùng được**; đổi chữ: Trong kho, Có hàng quá hạn, Chưa có hạn |
| Đ1-2 | Xuất hủy được nguyên liệu ngừng sử dụng (nhập vẫn chặn) |
| Đ1-3 | Chặn xóa nguyên liệu còn hàng trong kho |
| Đ1-4 | Khóa đổi đơn vị tính khi đã có hàng nhập hoặc lịch sử |

Đ1-5 (ghi bù lịch sử) đã bỏ theo quyết định của chủ quán ngày 10/12/2026.

### Đợt 2: Bỏ chữ "lô" khỏi giao diện (Q1, không đổi CSDL)

| Mã | Việc | Chỗ sửa | Xong khi |
|---|---|---|---|
| Đ2-1 | Xuất hủy **không chọn lô**: trừ phần quá hạn trước rồi tới hạn gần trước (mục 3.5) | API: `XuatHuyRequest` bỏ `maLo`, `KhoService.XuatHuy` trừ nhiều lần nhập trong một transaction, mỗi lần nhập một dòng `XuatHuy`; `openapi.yaml`, `.http`. Web: phiếu Xuất hủy bỏ ô Lô | Có 0,3 kg quá hạn và 1 kg còn hạn, xuất hủy 0,5 kg → phần quá hạn hết, phần còn hạn còn 0,8 kg, lịch sử có 2 dòng |
| Đ2-2 | Form Sửa: bảng **Hàng trong kho** (Ngày nhập · Còn lại · Hết hạn ngày), không chữ "lô", không mã lô | `Pages/Inventory/*`, `Models/Kho.cs` | Không còn chữ "lô" trên trang Kho |
| Đ2-3 | Lịch sử kho và câu báo không hiện mã lô / chữ "lô"; câu lỗi API không nói "lô #n" | `Pages/Inventory/*`, câu lỗi trong `KhoService` | Như trên, cả câu lỗi |

### Đợt 3: Kho theo kg / lít (Q2, có đổi CSDL)

| Mã | Việc | Chỗ sửa | Xong khi |
|---|---|---|---|
| Đ3-1 | **Bản vá CSDL** `KhoKgLit_<ngày>.sql` (**hỏi trước**). Đổi các cột số lượng kho (`NguyenLieu.SoLuongTon`, `MucCanhBaoToiThieu`, `LoNguyenLieu.SoLuongNhap`, `SoLuongCon`, `LichSuKho.SoLuongThayDoi`) từ 2 lên **3 chữ số thập phân**. Đổi dữ liệu: nguyên liệu gam / gram → kg, ml → lít, các số lượng kho chia 1000. Thêm cột tính `NguyenLieu.HeSoCongThuc`. `CongThucMon` giữ nguyên. | `01-Backend-api/database/` | Hai câu đối soát (mục 6) ra 0; tổng Trong kho trước và sau đúng bằng ÷ 1000 |
| Đ3-2 | Trừ kho và giữ hàng dùng hệ số: `sp_BatDauPhaVaTruKho` chia lượng công thức cho `HeSoCongThuc`; `TonDungDuoc` nhân tồn dùng được với hệ số; câu thiếu nguyên liệu theo đơn vị công thức (gam / ml) | Thủ tục trong bản vá Đ3-1, `Services/TonDungDuoc.cs` | Kịch bản bạc xỉu (mục 3.10) trừ đúng 0,075 kg; tablet hiện Tạm hết đúng lúc |
| Đ3-3 | Đơn vị tính chọn từ danh sách **kg · lít · cái · quả**; API từ chối đơn vị khác; số lượng nhập / xuất hủy tối đa 3 chữ số lẻ; công thức chỉ nhận số nguyên gam / ml | API `KhoController`, DTO, `openapi.yaml`; web form Thêm / Sửa | Gõ đơn vị lạ hoặc 0,0005 kg → bị từ chối |
| Đ3-4 | Web hiện đúng đơn vị: trang Kho định dạng 3 chữ số lẻ; ô đơn vị trong công thức món / topping hiện gam / ml | `Pages/Inventory/*`, `Components/RecipeEditor.razor` | Trang Kho toàn kg / lít, công thức toàn gam / ml |

Tablet không phải sửa: nó chỉ hỏi món còn bán được không.

### Đợt 4: Bỏ lô trong CSDL, giá nhập và lãi gộp (Q3, Q5, có đổi CSDL)

| Mã | Việc | Chỗ sửa | Xong khi |
|---|---|---|---|
| Đ4-1 | **Bản vá CSDL** `BoLoGiaNhap_20261210.sql` (chủ quán duyệt 10/12/2026): thêm `NguyenLieu.HanSuDung`, `DonGiaNhap`, `LichSuKho.ThanhTien`; chuyển hạn sớm nhất của hàng còn lại vào nguyên liệu; xóa `LichSuKho.MaLo` và bảng `LoNguyenLieu`; viết lại `sp_BatDauPhaVaTruKho` | `01-Backend-api/database/` | Trong kho không đổi; đối soát mục 6 ra 0 |
| Đ4-2 | API: phiếu nhập nhận `giaNhap`; luật hạn / giá khi nhập (mục 3.2); sửa nguyên liệu nhận `hanSuDung`; bỏ `GET nguyen-lieu/{id}/lo`, `PATCH nguyen-lieu/{id}/lo/{maLo}`; mọi dòng lịch sử có `thanhTien` | `KhoService`, `KhoController`, `TonDungDuoc`, `DonHangService`, DTO, `openapi.yaml`, `.http` | Nhập 10 kg đường 300.000 đ → 30.000 đ/kg; pha 1 ly 20 g → dòng lịch sử 600 đ |
| Đ4-3 | Web: ô **Giá nhập** trên phiếu nhập; form Sửa thay bảng Hàng trong kho bằng ô **Hết hạn ngày** | `Pages/Inventory/*`, `Models/Kho.cs` | Như trên, trên giao diện |
| Đ4-4 | Báo cáo: tiền nguyên liệu đã dùng, tiền hàng xuất hủy, lãi gộp, tiền nhập hàng; "Chưa đủ giá" khi thiếu tiền | `BaoCaoController`, trang Tổng quan, `ReportExporter` | Kịch bản trên: tiền nguyên liệu 600 đ, lãi gộp = doanh thu − 600 đ |

### Chờ chủ quán quyết (không chặn các việc trên)

- Xóa **món bánh** khi bánh còn trong kho: có chặn như nguyên liệu không? Đề xuất: chặn, vì nếu không thì số bánh còn lại
  biến mất mà không có lịch sử.
- Cờ `sapHet` của API vẫn tính theo luật cũ; web không dùng. Ghi vào Sổ việc phát sinh, chưa sửa.

---

## 5. Cố ý không làm (và lý do)

| Không làm | Lý do |
|---|---|
| Kiểm kê, điều chỉnh hao hụt | Chủ quán bỏ ngày 10/12/2026. Máy chỉ trừ theo công thức (mục 3.3) |
| Hủy phiếu nhập | Nhập dư thì Xuất hủy phần dư; sai hạn / giá thì sửa trong form Sửa (mục 3.5) |
| Phiếu nhập nhiều dòng | Mỗi lần chỉ nhập vài món; mở form vài lần không đáng làm thêm |
| Quản lý theo lô (cả giao diện lẫn CSDL), trừ hàng theo hạn từng lô | Quán hết hàng mới nhập, không có hai đợt hàng cùng lúc (Q1, Q5) |
| Tiền nguyên liệu mỗi ly | Chủ quán bỏ 10/12/2026 |
| Báo cáo nhập – xuất – tồn theo kỳ | Chưa có yêu cầu. Lịch sử kho có bộ lọc ngày và loại |
| Nhiều kho, chuyển kho | Quán một điểm bán |
| Nhà cung cấp, công nợ, thuế | Một người mua, trả tiền ngay; ghi nơi mua ở Ghi chú |
| Duyệt phiếu, phiếu nháp | Một Quản lý vừa lập vừa duyệt |
| Quy cách đóng gói (1 hộp = 950 ml, 1 bao = 25 kg…) | Nhập số kg / lít ghi trên bao bì |
| Tự xuất hủy hàng quá hạn | Phần mềm không biết hàng đã thực sự bỏ đi |
| Tự đặt hàng, gợi ý số lượng mua | Ô cảnh báo và mức cảnh báo đủ để lập danh sách đi chợ |
| Hạn sau khi mở nắp | Quản lý bằng mắt tại quầy |

---

## 6. Quy tắc sửa đổi (để không "sửa chỗ này lỗi chỗ kia")

**Bước 1. Xác định bước:** việc cần sửa thuộc mục nào ở phần 3. Không thuộc mục nào nghĩa là quy trình mới, phải sửa tài liệu
trước.

**Bước 2. Đối chiếu nguyên tắc N1–N7.** Ví dụ:
- Số lượng có đổi mà không có dòng lịch sử không (N2)?
- Có tính hàng quá hạn là dùng được không (N4)?
- Có chỗ nào đổi đơn vị khi hiện ra không (N7)?

Phá một nguyên tắc thì không làm, hoặc sửa nguyên tắc sau khi chủ quán duyệt.

**Bước 3. Kiểm tác động.** Mọi thay đổi về kho phải xem đủ các chỗ sau:

| Chỗ | File chính |
|---|---|
| Trang Kho (bảng, cảnh báo, form, phiếu, lịch sử) | `03-Web-Admin/Pages/Inventory/*`, `Models/Kho.cs` |
| API kho | `01-Backend-api/Controllers/KhoController.cs`, `Services/KhoService.cs` |
| Trừ kho khi bắt đầu pha | `sp_BatDauPhaVaTruKho` (trong `CoffeeShopDB_Final.sql`) |
| Món Tạm hết, đặt món trên tablet | `Services/TonDungDuoc.cs`, `Services/MenuService.cs` |
| Hủy đơn, hoàn kho | `Services/DonHangService.cs` (`Huy`, `HoanKho`) |
| Xóa dữ liệu | `Services/XoaDuLieu.cs` |
| Công thức món, định lượng topping | `MonController`, `ToppingController`, `Components/RecipeEditor.razor` |
| Báo cáo tiền, lãi | `BaoCaoController`, trang Tổng quan, `ReportExporter` |
| Hợp đồng API | `openapi.yaml`, `.http` |

**Bước 4. Sửa tài liệu → chủ quán duyệt → sửa code.** Đổi CSDL thì hỏi riêng và sao lưu `.bak`.

**Bước 5. Kiểm thử bắt buộc sau mọi thay đổi về kho:**

1. **Đối soát** trên CSDL sau khi thử. Cả hai câu phải ra 0:
   ```sql
   -- N6: không âm
   SELECT COUNT(*) FROM NguyenLieu WHERE SoLuongTon < 0;
   -- Còn hàng thì có tiền đúng dấu: tiền không âm
   SELECT COUNT(*) FROM LichSuKho WHERE ThanhTien < 0;
   ```
   Kiểm thêm N2: Trong kho mới − Trong kho cũ của nguyên liệu dùng để thử phải bằng tổng các dòng lịch sử ghi trong lúc thử.
2. **Kịch bản tay (đường):**
   1. Nhập 10 kg giá 300.000 đ, hạn xa → 30.000 đ/kg.
   2. Nhập thêm 2 kg giá 66.000 đ, hạn gần hơn → 12 kg, ngày hết hạn = hạn gần, 30.500 đ/kg.
   3. Pha một đơn: số trừ đúng theo hệ số, dòng lịch sử có tiền đúng.
   4. Sửa hạn về hôm qua: dùng được 0, món dùng đường hiện Tạm hết; nhập hàng bị chặn; xuất hủy được.
   5. Hủy một đơn chưa pha, rồi một đơn đã pha: kho không đổi.
   6. Báo cáo hôm nay: tiền nguyên liệu, tiền hủy, lãi gộp khớp các dòng lịch sử.
3. **Giao diện:** bảng ở mục 3.6 hiện đúng sau mỗi bước của kịch bản; tablet hiện Tạm hết đúng lúc.
