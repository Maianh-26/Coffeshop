# Quy trình quản lý kho nguyên liệu (10/12/2026)

Tài liệu này là **luật gốc của trang Kho** (web admin) và của mọi chỗ khác làm thay đổi kho: tablet bắt đầu pha, hủy đơn, báo cáo.
Nó chi tiết hóa mục 5 của `quy-trinh-nghiep-vu-chuan.md`. Hai tài liệu không được mâu thuẫn: sửa một bên thì sửa cả bên kia.

**Cách dùng tài liệu:** muốn sửa hay cải tiến bất cứ gì liên quan tới kho thì làm theo mục 6 (Quy tắc sửa đổi). Không sửa code
trước khi tài liệu được sửa và chủ quán duyệt.

**Quy mô áp dụng: quán gia đình, một Quản lý.** Chủ quán làm mọi việc kho trên web; nhân viên chỉ bán trên tablet, kho tự trừ.
Cách nhập hàng của quán là **hết hàng mới nhập**, nên mỗi nguyên liệu gần như chỉ có một đợt hàng trên kệ. Vào ngày
10/12/2026, chỉ 1 trên 61 nguyên liệu còn hàng có từ 2 đợt trở lên.

**Bốn việc kho phải trả lời đúng:**
1. Còn bao nhiêu, có đủ bán không?
2. Hàng nào sắp hết hạn hoặc đã quá hạn?
3. Cần mua thêm gì?
4. Tiền nguyên liệu bao nhiêu, lãi bao nhiêu? (mục 3.8)

Ký hiệu: ✔ đã làm đúng · ✘ chưa làm (có mã việc ở mục 4).

**Quyết định của chủ quán ngày 10/12/2026:**

| # | Quyết định | Mục |
|---|---|---|
| Q1 | **Bỏ chữ "lô" và bảng lô khỏi giao diện.** Mỗi nguyên liệu hiện Trong kho và một ngày hết hạn. Máy vẫn ghi hạn riêng cho từng lần nhập ở bên dưới. | 3.1, 3.5, 3.9 |
| Q2 | **Kho tính theo kg / lít ở mọi nơi, kể cả CSDL.** Công thức món vẫn ghi gam / ml; khi trừ kho, máy chia cho hệ số. | 3.10 |
| Q3 | **Phiếu nhập có ô Giá nhập** = tiền trả cho cả số hàng của phiếu, không bắt buộc. Báo cáo có tiền nguyên liệu và lãi gộp. | 3.2, 3.8 |
| Q4 | **Không làm** kiểm kê / điều chỉnh hao hụt, hủy phiếu nhập, phiếu nhập nhiều dòng. | 5 |

---

## 1. Nguyên tắc gốc (không thay đổi nào được phá)

| # | Nguyên tắc | Ý nghĩa thực tế |
|---|---|---|
| N1 | **Lần nhập là gốc.** Mỗi lần nhập hàng tạo một bản ghi gồm ngày nhập, ngày hết hạn, số nhập, số còn và giá nhập. Trong CSDL gọi là lô (`LoNguyenLieu`). Giao diện không dùng chữ "lô". | Trong kho = tổng số còn của các lần nhập. Không có chỗ nào gõ thẳng số tồn. |
| N2 | **Mọi thay đổi số lượng có một dòng Lịch sử kho**, gắn với lần nhập bị cộng / trừ. | Lịch sử luôn kể đủ chuyện đã xảy ra. Hàng có trước khi dùng phần mềm không ghi bù (chủ quán quyết 10/12/2026). |
| N3 | **Sai thì bù bằng giao dịch mới**, không xóa hay sửa số của dòng lịch sử cũ. | |
| N4 | **Hàng quá hạn không dùng được.** Mọi kiểm tra đủ / thiếu / sắp hết chỉ tính phần **chưa quá hạn**. | Có 2 lít sữa mà 1,8 lít quá hạn thì chỉ coi là còn 0,2 lít. |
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
| **Trong ngày** | Không làm gì với kho | Bắt đầu pha thì trừ kho theo công thức, hàng hạn gần dùng trước. Thiếu thì chặn pha, món hiện **Tạm hết** trên tablet. |
| **Hàng về** | Lập **phiếu Nhập hàng** ngay khi nhận: số lượng theo kg / lít, giá nhập, ngày hết hạn in trên bao bì | Tạo lần nhập, cộng Trong kho |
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
- **Sửa:** các ô trên, Trạng thái, và bảng **Hàng trong kho**.
  - Mỗi dòng là một lần nhập còn hàng: **Ngày nhập · Còn lại · Hết hạn ngày · Giá nhập**.
  - Sửa được **Hết hạn ngày** và **Giá nhập** khi nhập sai. Ngày nhập và Còn lại không sửa được.
  - Thường chỉ có một dòng. Bảng không dùng chữ "lô", không hiện mã lô.
  - Hiện trạng: chưa có Giá nhập. ✘ (Đ4-3)

### 3.2 Nhập hàng

- **Ô:** Nguyên liệu · Số lượng (theo kg / lít / cái / quả, tối đa 3 chữ số lẻ) · **Giá nhập** · Hết hạn ngày · Ghi chú.
- **Hết hạn ngày** bắt buộc và không được trước hôm nay. ✔
- **Giá nhập** = số tiền trả cho **cả số hàng của phiếu**, ví dụ 10 kg đường hết 300.000 đ.
  - Không bắt buộc. Để trống thì vẫn nhập kho bình thường.
  - Không được âm.
  - Máy tự hiểu giá 1 đơn vị (ví dụ 30.000 đ/kg); người nhập không phải tự chia.
  - Hiện trạng: chưa có ô này. ✘ (Đ4)
- **Hệ thống:** trong một transaction, tạo một lần nhập (ngày nhập = lúc lập phiếu), ghi một dòng `NhapHang` và cộng Trong
  kho. ✔
- Chỉ nhập được cho nguyên liệu **đang sử dụng**. ✔

### 3.3 Dùng cho đơn (tự động)

- Bấm **Bắt đầu pha** thì `sp_BatDauPhaVaTruKho` chạy:
  - tính lượng cần theo công thức món, size và định lượng topping, nhân số lượng;
  - **đổi sang đơn vị kho** (mục 3.10);
  - chỉ lấy hàng **chưa quá hạn**, theo thứ tự hạn gần trước rồi nhập trước;
  - thiếu dù chỉ một nguyên liệu thì không trừ gì và báo thiếu từng nguyên liệu;
  - mỗi lần nhập bị trừ ghi một dòng `TieuHaoTheoDon`.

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
- Đơn cũ bị trừ lúc thu tiền (luật cũ) mà chưa pha: hoàn đúng lần nhập bị trừ (`HoanKhoHuyDon`). ✔

### 3.5 Xuất hủy

- **Ô:** Nguyên liệu · Số lượng · Lý do (bắt buộc). **Không chọn lô.** ✔
- **Hệ thống trừ theo thứ tự:**
  1. phần **quá hạn** trước;
  2. sau đó tới phần chưa quá hạn, cùng thứ tự trừ kho khi pha: hàng chưa có hạn trước, rồi hạn gần trước.

  Hàng bị bỏ đi thường là hàng quá hạn hoặc hàng đang dùng dở, đúng thứ tự này. Mỗi lần nhập bị trừ ghi một dòng `XuatHuy`.
- Số lượng không được lớn hơn Trong kho.
- Hàng quá hạn **không tự xuất hủy**, vì phần mềm không biết hàng đã thực sự bỏ đi hay chưa. Hàng quá hạn chưa hủy vẫn nằm
  trong **Trong kho** nhưng không tính là **dùng được** (N4).
- Xuất hủy được cả nguyên liệu **ngừng sử dụng**. ✔
- **Nhập dư số lượng** thì Xuất hủy phần dư với lý do "Nhập sai". **Nhập sai hạn hoặc sai giá** thì sửa trong form Sửa.

### 3.6 Theo dõi và cảnh báo

| Con số | Cách tính | Hiện trạng |
|---|---|---|
| **Trong kho** | Tổng còn lại của mọi lần nhập, kể cả phần quá hạn chưa hủy | ✔ |
| **Dùng được** | Trong kho − Quá hạn | ✔ |
| **Tình trạng tồn** | Theo Dùng được: bằng 0 → Hết hàng; ≤ mức cảnh báo → Sắp hết; còn lại → Đủ dùng | ✔ |
| **Tình trạng hạn** | Có phần quá hạn còn hàng → Có hàng quá hạn; có phần còn ≤ 3 ngày → Sắp hết hạn | ✔ |
| **Ngày hết hạn** (cột) | Hạn gần nhất của phần chưa quá hạn còn hàng | ✔ |
| Ô cảnh báo đầu trang | Liệt kê theo hai tình trạng trên | ✔ |

"Sắp hết" chỉ có **một luật: so với mức cảnh báo**. Dự báo "còn N ngày" mà API đang tính không dùng cho trạng thái.

### 3.7 Ngừng sử dụng / Xóa nguyên liệu

- **Ngừng sử dụng:** bị chặn khi nguyên liệu còn trong công thức món / topping đang bán. ✔
  Sau khi ngừng: không nhập được, vẫn xuất hủy được, vẫn hiện trong bảng. ✔
- **Xóa:** bị chặn khi còn trong công thức hoặc còn hàng trong kho. Phải xuất hủy hết trước. ✔

### 3.8 Giá nhập, tiền nguyên liệu và lãi gộp (✘ Đ4)

Mục đích: biết **lãi thật** của quán. Doanh thu đã có sẵn (lấy từ đơn đã thu tiền). Giá nhập là **chi phí**, không phải
doanh thu, và không làm thay đổi cách quản lý số lượng hay hạn.

- **Lưu:** giá nhập lưu ở lần nhập (`LoNguyenLieu.GiaNhap`).
  Giá 1 đơn vị = Giá nhập ÷ Số nhập, ví dụ 300.000 ÷ 10 kg = 30.000 đ/kg.
- **Tiền của một dòng lịch sử** = |số lượng| × giá 1 đơn vị của lần nhập mà dòng đó trừ.
  - Lịch sử kho đã ghi lần nhập bị trừ (`LichSuKho.MaLo`), nên **không cần thêm cột tiền** vào lịch sử.
  - Sửa giá thì báo cáo tự tính lại theo giá mới.
  - Ví dụ: ly trà dùng 20 g đường = 0,020 kg; 0,020 × 30.000 = 600 đ.
- **Lần nhập không có giá** (hàng cũ, hoặc nhập để trống) thì báo cáo ghi "chưa đủ giá". Không tính thành 0 đồng, không đoán.
- **Báo cáo theo khoảng ngày** (trang Tổng quan, file Excel):

| Dòng | Cách tính |
|---|---|
| Doanh thu thuần | Đã có |
| Tiền nguyên liệu đã dùng cho đơn | Tiền các dòng `TieuHaoTheoDon` − tiền các dòng `HoanKhoHuyDon` trong khoảng |
| Tiền hàng xuất hủy | Tiền các dòng `XuatHuy` trong khoảng |
| **Lãi gộp** | Doanh thu thuần − hai dòng trên |
| Tiền đã chi nhập hàng | Tổng Giá nhập của các phiếu nhập trong khoảng (để biết tiền đã chi, không dùng để tính lãi) |

  Lãi trừ theo **phần đã dùng**, không trừ theo tiền đã chi. Hàng nhập cuối tháng mà dùng ở tháng sau thì không làm tháng
  này lỗ oan.
- **Tiền nguyên liệu mỗi ly của từng món** = định lượng công thức (đổi sang đơn vị kho) × giá 1 đơn vị của **lần nhập gần
  nhất có giá**. Đây là con số để so giá bán, ghi rõ là ước tính theo giá nhập gần nhất. Lãi gộp tháng thì tính chính xác
  theo lịch sử như bảng trên.
- **Không làm:** nhà cung cấp, công nợ, thuế, giá vốn bình quân.

### 3.9 Cách gọi các con số (thống nhất trên giao diện và tài liệu)

Dùng chữ thường ngày của người bán hàng. Không dùng "lô", "tồn đầu kỳ", "tồn còn hạn".

| Gọi là | Nghĩa | Ví dụ (sữa tươi) | Dùng ở đâu |
|---|---|---|---|
| **Trong kho** | Mọi hàng đang nằm trên kệ, kể cả hàng quá hạn chưa bỏ | 2 lít | Cột bảng Kho |
| **Dùng được** | Phần trong kho **chưa quá hạn**; chỉ phần này được pha, được bán | 0,2 lít | Tình trạng Đủ dùng / Sắp hết / Hết hàng, món Tạm hết |
| **Quá hạn** | Phần đã qua ngày hết hạn, chờ đem bỏ | 1,8 lít | Nhãn "Có hàng quá hạn", ô cảnh báo |
| **Hàng trong kho** (bảng trong form Sửa) | Các lần nhập còn hàng | 1 dòng: nhập 05/12 · còn 2 lít · hết hạn 08/12 | Form Sửa |

- Luôn đúng: **Trong kho = Dùng được + Quá hạn.**
- **48 lần nhập cũ chưa có hạn** (hàng có sẵn khi chuyển sang quản lý hạn ngày 06/12/2026): chủ quán xem hàng thật rồi điền
  **Hết hạn ngày** trong form Sửa. Không đặt tên hay chữ riêng cho chúng.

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

Thứ tự bắt buộc: Đợt 2 → Đợt 3 → Đợt 4.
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

### Đợt 4: Giá nhập và lãi gộp (Q3, có đổi CSDL)

| Mã | Việc | Chỗ sửa | Xong khi |
|---|---|---|---|
| Đ4-1 | **Bản vá CSDL** `GiaNhap_<ngày>.sql` (**hỏi trước**): thêm cột `LoNguyenLieu.GiaNhap DECIMAL(14,0) NULL`, ràng buộc ≥ 0 | `01-Backend-api/database/` | Lần nhập cũ có giá NULL, không lỗi |
| Đ4-2 | API: phiếu nhập nhận `giaNhap` (không bắt buộc); sửa giá của một lần nhập (cùng chỗ sửa hạn); trả giá nhập trong danh sách lần nhập | `NhapKhoRequest`, `KhoService`, `KhoController`, `openapi.yaml`, `.http` | Nhập 10 kg đường 300.000 đ → lưu đúng; sửa giá được |
| Đ4-3 | Web: ô **Giá nhập** trên phiếu nhập và cột Giá nhập (sửa được) trong bảng Hàng trong kho | `Pages/Inventory/*`, `Models/Kho.cs` | Như trên, trên giao diện |
| Đ4-4 | Báo cáo: tiền nguyên liệu đã dùng, tiền hàng xuất hủy, lãi gộp, tiền đã chi nhập hàng; tiền nguyên liệu mỗi ly theo món; ghi "chưa đủ giá" khi thiếu giá | API báo cáo, trang Tổng quan, `ReportExporter` | Kịch bản: nhập đường có giá, pha 1 ly 20 g → tiền nguyên liệu 600 đ |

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
| Chọn lô khi xuất hủy, hiện lô trên giao diện | Quán hết hàng mới nhập, gần như không có hai đợt hàng cùng lúc (Q1) |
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
   -- N1: Trong kho = tổng các lần nhập
   SELECT COUNT(*) FROM NguyenLieu n
   WHERE n.SoLuongTon <> ISNULL((SELECT SUM(SoLuongCon) FROM LoNguyenLieu l WHERE l.MaNguyenLieu = n.MaNguyenLieu), 0);
   -- N6: không âm
   SELECT COUNT(*) FROM LoNguyenLieu WHERE SoLuongCon < 0;
   ```
   Kiểm thêm N2: Trong kho mới − Trong kho cũ của nguyên liệu dùng để thử phải bằng tổng các dòng lịch sử ghi trong lúc thử.
2. **Kịch bản tay (đào ngâm):**
   1. Nhập 2 lần (hạn gần, hạn xa).
   2. Pha một đơn: phần hạn gần bị trừ trước.
   3. Để phần hạn gần qua hạn: tình trạng không còn tính phần đó.
   4. Xuất hủy: phần quá hạn bị trừ trước.
   5. Hủy một đơn chưa pha, rồi một đơn đã pha: kho không đổi.
   6. Từ Đợt 3: số trừ đúng theo hệ số.
   7. Từ Đợt 4: tiền nguyên liệu đúng theo giá nhập.
3. **Giao diện:** bảng ở mục 3.6 hiện đúng sau mỗi bước của kịch bản; tablet hiện Tạm hết đúng lúc.
