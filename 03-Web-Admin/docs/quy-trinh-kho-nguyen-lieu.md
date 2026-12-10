# Quy trình quản lý kho nguyên liệu (10/12/2026)

Tài liệu này là **luật gốc của trang Kho** (web admin) và mọi chỗ khác làm thay đổi kho (tablet bắt đầu pha, hủy đơn).
Nó chi tiết hóa mục 5 của `quy-trinh-nghiep-vu-chuan.md`; hai tài liệu không được mâu thuẫn — sửa một bên thì sửa cả bên kia.

**Cách dùng tài liệu:** muốn sửa hay cải tiến bất cứ gì liên quan kho → làm theo mục 6 (Quy tắc sửa đổi). Không sửa code trước khi
tài liệu được sửa và chủ quán duyệt.

Quy mô áp dụng: **quán gia đình, một Quản lý** (chủ quán) làm mọi việc kho trên web; nhân viên chỉ bán trên tablet, kho tự trừ.
Vì vậy quy trình cố ý **không có**: nhiều kho / chuyển kho, nhà cung cấp và công nợ, duyệt phiếu nhiều cấp, đặt hàng tự động.
Tham khảo cách làm của các phần mềm bán hàng F&B cho quán nhỏ (KiotViet, Sapo FnB, CukCuk, Loyverse): chỉ lấy phần lõi
**Nhập hàng – Bán tự trừ theo định lượng – Xuất hủy – Kiểm kê – Báo cáo nhập xuất tồn**.

Ký hiệu trạng thái: ✔ đã làm đúng · ⚠ đã có nhưng sai luật, cần sửa · ✘ chưa có.

---

## 1. Nguyên tắc gốc (bất biến — không thay đổi nào được phá)

| # | Nguyên tắc | Ý nghĩa thực tế |
|---|---|---|
| N1 | **Lô là gốc.** Mỗi lần hàng vào kho là một lô (ngày nhập, ngày hết hạn, số nhập, số còn). Mọi con số khác đều tính từ lô. | `Tồn kho` = tổng "còn lại" của các lô. Không có chỗ nào gõ thẳng số tồn. |
| N2 | **Mọi thay đổi số lượng = một dòng Lịch sử kho gắn lô.** Không có thay đổi "lặng lẽ". | Cộng tất cả dòng lịch sử của một nguyên liệu phải ra đúng tồn kho. |
| N3 | **Mỗi loại giao dịch chỉ một nghĩa.** Không mượn loại này làm việc của loại khác. | Không dùng "Xuất hủy" để chữa nhập sai; không dùng "Nhập hàng" để bù số đếm thiếu. |
| N4 | **Sai thì bù bằng giao dịch mới, không xóa / sửa số của dòng cũ.** | Lịch sử luôn kể đúng chuyện đã xảy ra. |
| N5 | **Hàng hết hạn không dùng được.** Mọi kiểm tra "đủ / thiếu / sắp hết" chỉ tính **lô còn hạn** (hạn ≥ hôm nay). | Kho có 2 lít sữa nhưng 1,8 lít hết hạn → chỉ coi là còn 0,2 lít. |
| N6 | **Đơn vị tính cố định** khi nguyên liệu đã có lô hoặc lịch sử. | Không để số 5 "kg" bỗng thành 5 "gam". |
| N7 | **Tồn không bao giờ âm.** Giao dịch nào làm âm một lô thì bị từ chối cả giao dịch. | Hai máy thao tác cùng lúc cũng không âm (cập nhật có điều kiện / khóa lô). |

### 1.1 Các loại giao dịch kho (danh sách đóng)

| Loại | Dấu | Ai tạo | Khi nào | Trạng thái |
|---|---|---|---|---|
| `NhapHang` — Nhập hàng | + | Quản lý | Hàng mua về | ✔ |
| `TieuHaoTheoDon` — Dùng cho đơn | − | Hệ thống | Bấm **Bắt đầu pha** | ✔ |
| `HoanKhoHuyDon` — Hoàn kho do hủy đơn | + | Hệ thống | Hủy đơn đã bị trừ kho mà chưa pha (dữ liệu luật cũ) | ✔ |
| `XuatHuy` — Xuất hủy | − | Quản lý | Hàng hỏng, đổ vỡ, hết hạn bị bỏ đi | ✔ |
| `DieuChinhKiemKe` — Điều chỉnh kiểm kê | ± | Quản lý | Đếm thực tế lệch số máy | ✘ (mục 3.7) |
| `HuyPhieuNhap` — Hủy phiếu nhập | − | Quản lý | Nhập nhầm, lô chưa dùng tới | ✘ (mục 3.8) |

Thêm loại mới = sửa bảng này trước (mục 6).

---

## 2. Vòng vận hành của quán

| Lúc | Việc của Quản lý | Hệ thống tự làm |
|---|---|---|
| **Đầu ngày** (2 phút) | Mở trang Kho, đọc ô cảnh báo: có hàng **hết hạn** → bỏ hàng đi + lập **Xuất hủy**; hàng **sắp hết / hết hàng** → ghi vào danh sách đi mua | Tính trạng thái tồn, hạn |
| **Trong ngày** | Không làm gì với kho | Bắt đầu pha → trừ kho theo định lượng, lô hết hạn sớm trước (FEFO). Thiếu → chặn pha, món hiện **Tạm hết** trên tablet |
| **Hàng về** | Lập **phiếu Nhập hàng** ngay khi nhận hàng (số lượng, ngày hết hạn in trên bao bì) | Tạo lô, cộng tồn |
| **Cuối tuần** (10–15 phút) | **Kiểm kê** các nguyên liệu chính: đếm / cân thực tế, nhập số | Ghi phần chênh thành `DieuChinhKiemKe` |
| **Cuối tháng** | Xem **báo cáo nhập – xuất – tồn** (và tiền, nếu dùng giá nhập) | Tổng hợp từ lịch sử kho |

---

## 3. Chi tiết từng bước

Mỗi bước: mục đích → ô nhập → hệ thống làm gì → ràng buộc → hiện trạng.

### 3.1 Khai báo nguyên liệu (Thêm / Sửa)
- **Thêm:** Tên · Đơn vị tính · Mức cảnh báo. Không có ô tồn ban đầu — hàng vào kho chỉ bằng phiếu Nhập (mục 3.2). ✔
- **Hàng bán sẵn (bánh):** tự tạo khi thêm món bánh, xóa theo món. ✔
- **Sửa:** các ô trên + Trạng thái + bảng lô (sửa được **Hết hạn ngày** của lô khi nhập sai hạn). ✔
- **Đơn vị tính:** chọn trong danh sách cố định (mục 3.12), không gõ tự do; khóa khi nguyên liệu đã có lô hoặc lịch sử
  (N6). ⚠ *Hiện là ô gõ tự do và vẫn đổi được → Đ1-4, Đ1b.*
- **Quản lý theo kg / lít:** trang Kho hiện và nhận số theo **kg, lít**; công thức món vẫn ghi **gam, ml**. Cách quy đổi ở
  mục 3.12. ✘ *Hiện người nhập phải tự đổi kg → gam → Đ1b.*

### 3.2 Nhập hàng
- **Ô:** Nguyên liệu · Số lượng · Hết hạn ngày (không trước hôm nay) · Ghi chú (ghi nơi mua nếu muốn). ✔
- **Hệ thống:** tạo 1 lô (ngày nhập = lúc lập phiếu) + 1 dòng `NhapHang` gắn lô + cộng tồn, trong một transaction. ✔
- Chỉ nhập cho nguyên liệu **đang sử dụng**. ✔
- ✘ *Phiếu nhiều dòng (Đ2-3)* — một lần đi chợ về 5–10 món, hiện phải mở form 5–10 lần.
- ✘ *Ô Thành tiền (tùy chọn, Đ3-1)* — xem mục 3.10.

### 3.3 Dùng cho đơn (tự động)
- Bấm **Bắt đầu pha** → `sp_BatDauPhaVaTruKho`: tính lượng cần theo công thức món-size + định lượng topping × số lượng;
  chỉ lấy **lô còn hạn**, thứ tự: lô không hạn → hạn sớm nhất → nhập trước; thiếu dù một nguyên liệu → không trừ gì, báo
  thiếu từng nguyên liệu. Mỗi lô bị trừ một dòng `TieuHaoTheoDon`. ✔
- **Giữ hàng cho đơn chờ hôm nay:** tablet chỉ cho đặt phần **dùng được** chưa bị đơn chờ khác giữ (`TonDungDuoc`). Phần giữ này
  **không** trừ kho và **không** hiện trên trang Kho (chỉ ảnh hưởng món Tạm hết). ✔

### 3.4 Hủy đơn
- Đơn **chưa pha**: chưa trừ gì → không làm gì với kho. ✔
- Đơn **đã bắt đầu pha**: nguyên liệu coi như đã dùng, không cộng lại, không ghi thêm dòng hủy. ✔
- Đơn cũ bị trừ lúc thu tiền (luật cũ) mà chưa pha → hoàn đúng lô (`HoanKhoHuyDon`). ✔

### 3.5 Xuất hủy
- **Ô:** Nguyên liệu · Lô · Số lượng · Lý do (bắt buộc). Trừ đúng lô đã chọn, không cho âm. ✔
- Hàng hết hạn **không tự xuất hủy**: phần mềm không biết hàng đã thực sự bỏ đi chưa; Quản lý bỏ hàng rồi lập phiếu. Hàng
  quá hạn chưa hủy vẫn nằm trong cột **Trong kho** (đúng với thực tế trên kệ) nhưng không được tính là **dùng được** (N5).
- Cho phép xuất hủy cả nguyên liệu **ngừng sử dụng** (chỉ chặn nhập). ⚠ *Hiện bị chặn → hàng hết hạn của nguyên liệu đã
  ngừng không hủy được → sửa ở Đ1-2.*

### 3.6 Theo dõi và cảnh báo

| Con số | Cách tính | Hiện trạng |
|---|---|---|
| **Trong kho** (cột bảng, hiện đang ghi "Tồn kho") | Tổng còn lại của mọi lô (kể cả lô quá hạn chưa hủy) — khớp với hàng đang có trên kệ | ✔ (đổi tên cột ở Đ1-1) |
| **Dùng được** | Trong kho − Quá hạn (API đã trả sẵn số quá hạn `soLuongHetHan`) | Chưa dùng ở trang Kho |
| **Tình trạng tồn** | Theo **Dùng được**: = 0 → Hết hàng; ≤ mức cảnh báo → Sắp hết; còn lại → Đủ dùng | ⚠ *Đang tính theo Trong kho (gồm hàng quá hạn) → sửa ở Đ1-1* |
| **Tình trạng hạn** | Có lô hết hạn còn hàng → Có hàng hết hạn; có lô còn ≤ 3 ngày → Sắp hết hạn | ✔ |
| **Ngày hết hạn** (cột) | Hạn sớm nhất của các lô còn hạn còn hàng | ✔ |
| Ô cảnh báo đầu trang | Liệt kê theo hai tình trạng trên | ✔ (theo Đ1-1 thì danh sách Sắp hết đổi theo) |

- "Sắp hết" chỉ có **một luật: so với mức cảnh báo** (đã chốt ở quy trình chuẩn 1.2) — chủ quán tự đặt, dễ hiểu.
  Dự báo "còn N ngày" mà API đang tính (`SoNgayConLai`, `TieuHaoTrungBinhNgay`, `SapHet`) **không dùng** cho trạng thái;
  giữ ở API nhưng web không hiện, để không có hai luật "sắp hết" khác nhau.

### 3.7 Kiểm kê (✘ — Đ2-1)
Mục đích: biết số máy có khớp thực tế không; phần lệch chính là **hao hụt** (pha dư, rơi vãi, định lượng chưa đúng) — chỉ số
duy nhất cho biết công thức trên máy có đúng thực tế không.

- **Phiếu kiểm kê:** danh sách nguyên liệu đang sử dụng, mỗi dòng: Tên · Số trên máy (dùng được) · ô **Số đếm thực tế**.
  Dòng để trống = không kiểm lần này. Một nút Lưu.
- **Điều kiện:** nguyên liệu còn lô hết hạn chưa hủy → phải Xuất hủy trước (để số đếm chỉ là hàng còn hạn, không lẫn).
- **Hệ thống, cho mỗi dòng có số đếm:** chênh = đếm − máy.
  - Chênh < 0 (thiếu): trừ theo FEFO trên các lô còn hạn, mỗi lô một dòng `DieuChinhKiemKe` (âm).
  - Chênh > 0 (thừa): cộng vào lô còn hạn có **hạn xa nhất**, một dòng `DieuChinhKiemKe` (dương). Không còn lô nào → báo
    "Lập phiếu Nhập hàng" (hàng thừa không rõ hạn thì không đoán hạn).
  - Chênh = 0: không ghi gì.
- Ghi chú tự động "Kiểm kê ngày dd/MM". Không có duyệt phiếu, không có phiếu nháp (một người làm).
- **Lý do cần:** hiện số lệch chỉ chữa được bằng Nhập hàng (tạo lô giả, hạn giả) hoặc Xuất hủy (làm sai số hao hủy) — phá N3.

### 3.8 Sửa phiếu nhập sai (✘ — Đ2-2)
- **Sai hạn** → sửa Hết hạn ngày của lô trong form Sửa. ✔
- **Sai số lượng / nhầm nguyên liệu** → **Hủy phiếu nhập** (nút ở dòng lô trong form Sửa): chỉ được khi lô **chưa bị dùng**
  (còn lại = số nhập). Ghi một dòng `HuyPhieuNhap` trừ hết lô, rồi lập phiếu Nhập đúng. Lô đã bị dùng một phần → không hủy
  được, chữa bằng Kiểm kê.
- **Lý do cần:** hiện nhập 1.000 thay vì 100 thì phải Xuất hủy 900 → báo cáo ghi "hủy 900" không có thật (phá N3).

### 3.9 Ngừng sử dụng / Xóa nguyên liệu
- **Ngừng sử dụng:** chặn khi còn trong công thức món / topping đang bán. ✔ Sau khi ngừng: không nhập được, vẫn xuất hủy được
  (Đ1-2), vẫn hiện trong bảng.
- **Xóa:** chặn khi còn trong công thức. ✔ Thêm điều kiện: **chặn khi tồn > 0** — "Còn n gam trong kho, xuất hủy hết trước
  khi xóa". ⚠ *Hiện xóa được khi còn hàng → số hàng biến mất không có dòng lịch sử (phá N2) → Đ1-3.*

### 3.10 Giá nhập và tiền (tùy chọn — Đ3)
Chỉ làm khi chủ quán muốn biết **lãi thật** (doanh thu thuần hiện không phải lợi nhuận vì không có giá vốn).

- Phiếu Nhập thêm ô **Thành tiền** (không bắt buộc) = số tiền ghi trên hóa đơn mua. Hệ thống tự chia ra **đơn giá theo đơn
  vị tính** và lưu **ở lô** (`LoNguyenLieu.DonGiaNhap`).
- Giá vốn tự có theo lô: dòng lịch sử nào trừ lô nào thì tiền = số lượng × đơn giá của lô đó (không cần bình quân).
- Lô không có giá (lô cũ, lô nhập để trống) → báo cáo ghi "chưa đủ giá", không đoán.
- Giải được: giá vốn từng món (định lượng × đơn giá lô gần nhất), lãi gộp theo tháng, tiền mất do hủy, tiền mất do hao hụt
  kiểm kê, giá trị hàng đang tồn, so giá giữa các lần mua.
- Không làm: nhà cung cấp, công nợ, thuế.

### 3.11a Cách gọi các con số tồn (dùng thống nhất trên giao diện và tài liệu)

Dùng chữ thường ngày của người bán hàng, không dùng chữ kế toán ("tồn đầu kỳ", "tồn còn hạn"…).

| Gọi là | Nghĩa | Ví dụ (sữa tươi) | Dùng ở đâu |
|---|---|---|---|
| **Trong kho** | Tất cả hàng đang nằm trên kệ, kể cả hàng quá hạn chưa bỏ | 2 l | Cột của bảng Kho; dùng khi đếm hàng |
| **Dùng được** | Phần trong kho **chưa quá hạn** — chỉ phần này được pha, được bán | 0,2 l | Quyết định Đủ dùng / Sắp hết / Hết hàng, món Tạm hết trên tablet |
| **Quá hạn** | Phần trong kho đã quá ngày hết hạn, chờ đem bỏ (Xuất hủy) | 1,8 l | Nhãn "Có hàng quá hạn", ô cảnh báo đầu trang |
| **Có sẵn** / **Còn lại** | Lượng trong kho lúc **bắt đầu** / **kết thúc** khoảng ngày đang xem báo cáo | Có sẵn 01/12: 5 l · Còn lại 31/12: 2 l | Chỉ ở báo cáo tháng (mục 3.11) |

- Luôn đúng: **Trong kho = Dùng được + Quá hạn.** Quá hạn > 0 thì chủ quán đem bỏ rồi lập Xuất hủy → hai số Trong kho và Dùng
  được bằng nhau.
- Bảng Kho chỉ có cột **Trong kho**; khi có hàng quá hạn, cột Tình trạng hiện thêm nhãn "Có hàng quá hạn" và ô cảnh báo ghi
  "Sữa tươi: 1,8 l quá hạn". Không thêm cột "Dùng được" (bảng khổ tablet đã chật).
- **48 lô cũ chưa có hạn** (hàng quán đã có lúc chuyển sang quản lý theo lô ngày 06/12/2026): không đặt tên hay chữ riêng
  cho chúng. Chủ quán xem hàng thật và điền **Hết hạn ngày** cho từng lô trong form Sửa (đã làm được) — từ đó chúng là lô
  bình thường. Lô nào đã dùng hết thì tự biến khỏi danh sách.
- Bỏ chữ "Tồn đầu kỳ" ở mọi chỗ trên giao diện (ô chọn lô của phiếu Xuất hủy đang ghi "Tồn đầu kỳ" cho lô chưa có hạn → ghi
  "Chưa có hạn").

### 3.11 Báo cáo nhập – xuất – tồn (✘ — Đ3-2)
Một bảng theo khoảng ngày (mặc định tháng này), mỗi dòng một nguyên liệu:

`Có sẵn · Nhập thêm · Pha cho đơn · Đem bỏ · Đếm lệch · Còn lại` (+ cột tiền nếu có giá nhập).

- Có sẵn (mục 3.11a) = tổng lịch sử trước ngày bắt đầu; Còn lại = Có sẵn + các cột. Chỉ đúng khi N2 đúng → cần Đ1-5 trước.
- Kiểm tra: Còn lại tính đến hôm nay phải bằng cột Trong kho.

### 3.12 Đơn vị tính và quy đổi (✘ — Đ1b)

**Nguyên tắc: lưu theo đơn vị nhỏ, hiện và nhập theo đơn vị lớn.** Cách các phần mềm bán hàng F&B thường làm (đơn vị cơ bản +
đơn vị quy đổi).

| Đơn vị gốc (lưu trong CSDL, ghi trong công thức) | Đơn vị trên trang Kho (nhập, xuất hủy, bảng, cảnh báo, lịch sử) | Hệ số |
|---|---|---|
| gam | **kg** | 1 kg = 1.000 gam |
| ml | **l** (lít) | 1 l = 1.000 ml |
| quả, cái (bánh) | quả, cái | 1 (không quy đổi) |

- **CSDL, API, thủ tục trừ kho, tablet giữ nguyên đơn vị gốc.** Quy đổi chỉ xảy ra ở **một chỗ** trên web (lớp `DonViKho`):
  hiện ra = số gốc ÷ hệ số; gửi đi = số nhập × hệ số.
- Ô nhập trên trang Kho nhận tối đa **3 chữ số thập phân** (0,025 kg = 25 gam) → số gốc luôn là số nguyên gam / ml, không
  bao giờ làm tròn.
- **Công thức món / định lượng topping vẫn ghi gam, ml** — đúng cách pha chế đong đo, và số nhỏ dễ đọc (25 gam thay vì 0,025 kg).

**Vì sao không lưu thẳng kg / lít:** cột số lượng trong CSDL chỉ giữ 2 chữ số thập phân. 25 gam = 0,025 kg sẽ thành 0,03 kg —
mỗi ly trừ dư 20%; 1 gam = 0,001 kg thành 0. Muốn lưu kg phải đổi kiểu 6 cột, sửa thủ tục trừ kho, đổi mọi công thức sang số lẻ.
Lưu gam / ml và chỉ đổi khi hiện thì **không sai một gam nào** và không đụng tới trừ kho.

**Ví dụ trừ kho:** nhập cà phê 2 kg → lưu 2.000 gam. Bạc xỉu dùng 25 gam/ly, đơn 3 ly → trừ 75 gam → còn 1.925 gam → trang Kho
hiện **1,925 kg**; lịch sử ghi **−0,075 kg** đơn #123. Sữa đặc nhập 5 l → 5.000 ml; mỗi ly 30 ml, 2 ly → trừ 60 ml → hiện
**4,94 l**.

**Hiển thị số:** tối đa 3 chữ số lẻ, bỏ số 0 thừa (1,925 kg · 4,94 l · 2 kg). Câu báo lỗi từ API còn ghi gam / ml (ví dụ "Lô #5
chỉ còn 300 gam") → web tự kiểm số lượng xuất hủy với lô trước khi gửi để người dùng thấy câu theo kg / l.

---

## 4. Danh sách việc cần làm (theo đợt)

### Đợt 1 — Sửa cho đúng nguyên tắc (sửa, không thêm chức năng)

Làm theo thứ tự bảng. Mỗi việc: gọi skill → sửa → build sạch 2 phía + `dotnet test` → agent review → kịch bản thử → commit riêng.

| Thứ tự | Mã | Việc | Nguyên tắc | Chỗ sửa | Xong khi |
|---|---|---|---|---|---|
| 0 | Đ1-0 | Cập nhật `quy-trinh-nghiep-vu-chuan.md` cho khớp tài liệu này: mục 1.1 thêm "nguyên liệu còn hàng trong kho → chặn xóa"; mục 1.2 "Sắp hết = **dùng được** ≤ mức cảnh báo"; mục 5.3–5.5 đổi chữ (Trong kho, Quá hạn); dẫn sang tài liệu này | — | 2 file tài liệu | Hai tài liệu không còn chỗ nói khác nhau |
| 1 | Đ1-1 | Tình trạng Đủ dùng / Sắp hết / Hết hàng, bộ lọc tình trạng và ô cảnh báo tính theo **Dùng được** (= Trong kho − Quá hạn); đổi chữ: cột "Tồn kho" → "Trong kho", "Có hàng hết hạn" → "Có hàng quá hạn", lô "Hết hạn" → "Quá hạn", lô chưa có hạn "Tồn đầu kỳ" → "Chưa có hạn" | N5 | Chỉ web: `Models/Kho.cs` (`DungDuoc` = `SoLuongTon − SoLuongHetHan`, `TinhTrangKho.Of`, `TinhTrangHan` nhãn), `Inventory.razor(.cs)`; sửa unit test `TinhTrangKho` / `TinhTrangHan` | Kho có 2 l sữa, 1,8 l quá hạn, mức cảnh báo 0,5 l → "Sắp hết" + "Có hàng quá hạn"; toàn bộ quá hạn → "Hết hàng" |
| 2 | Đ1-2 | Cho **xuất hủy** nguyên liệu ngừng sử dụng (nhập hàng vẫn chặn) | N2, N5 | API `KhoService.XuatHuy` chỉ kiểm nguyên liệu tồn tại; web: phiếu Xuất hủy liệt kê cả nguyên liệu ngừng dùng còn hàng, phiếu Nhập thì không; đang chọn dòng ngừng dùng mà bấm "Nhập / xuất hủy" → mở sẵn loại Xuất hủy; đổi sang Nhập thì bỏ chọn nguyên liệu đó; `openapi.yaml`, `.http` | Ngừng dùng một nguyên liệu còn lô quá hạn → xuất hủy được, nhập hàng bị chặn |
| 3 | Đ1-3 | **Chặn xóa** nguyên liệu còn hàng trong kho (Trong kho > 0) | N2 | API `KhoController.Xoa` 409 "Còn n … trong kho — xuất hủy hết trước khi xóa"; web `DeleteBlockedReason` khóa nút Xóa khi còn hàng. Cần Đ1-2 trước (nguyên liệu ngừng dùng phải hủy được thì mới xóa được) | Còn 1 lô → không xóa được; xuất hủy hết → xóa được, lịch sử còn đủ dòng |
| 4 | Đ1-4 | **Khóa đổi đơn vị tính** khi nguyên liệu đã có lô hoặc lịch sử | N6 | API `KhoController.Sua` 409 (kiểm `LoNguyenLieu` / `LichSuKho`); web khóa ô Đơn vị tính trong form Sửa khi bảng lô có dòng hoặc Trong kho > 0, còn lại (đã hết hàng nhưng có lịch sử) hiện câu lỗi 409 dưới ô | Đổi "gam" của nguyên liệu đã từng nhập → bị chặn; nguyên liệu mới tạo chưa nhập → đổi được |
| 5 | Đ1-5 | **Ghi bù lịch sử** cho 38 nguyên liệu có tổng lịch sử ≠ Trong kho: mỗi nguyên liệu 1 dòng **Nhập hàng**, số lượng = Trong kho − tổng lịch sử, thời điểm = 1 giây trước dòng lịch sử đầu tiên của nguyên liệu đó (không có thì lấy ngày nhập lô cũ), gắn lô cũ chưa có hạn, ghi chú "Số lượng có trong kho khi bắt đầu dùng phần mềm" | N2 | Bản vá dữ liệu SQL (**cần chủ dự án đồng ý**): chạy DB kiểm thử → sao lưu `.bak` → DB thật → xuất lại `CoffeeShopDB_Final.sql` | Câu đối soát N2 (mục 6) ra 0 |
| 6 | — | Kiểm tra cuối đợt: 3 câu đối soát ra 0; kịch bản đào ngâm (mục 6); `ui-ux-reviewer` trang Kho; PR `web-admin` → `main` ghi rõ phần API | — | — | Đủ 3 điều |

Ghi chú Đ1-5 (kiểm trên DB thật 10/12/2026): 34 nguyên liệu lệch đúng bằng số của lô cũ; 4 nguyên liệu (mã 1–4) đã có
dòng dùng / nhập **trước** ngày 06/12 nên số ghi bù lớn hơn số của lô cũ (ví dụ mã 1: đã dùng 15 gam trước 06/12, lô cũ
9.985 gam → ghi bù 10.000 gam vào trước dòng dùng đầu tiên). Vì vậy số ghi bù phải tính theo "Trong kho − tổng lịch sử",
không lấy số của lô cũ; 10 nguyên liệu có lô cũ nhưng đã khớp thì không ghi.

Chờ chủ quán quyết (không chặn các việc trên):
- Xóa **món bánh** khi bánh còn trong kho: chặn như Đ1-3 không? (đề xuất: chặn — hàng bánh xóa theo món, không chặn thì số bánh
  còn lại cũng biến mất không có lịch sử).
- Cờ `sapHet` và bộ lọc `?sapHet=` của API vẫn tính theo luật cũ (Trong kho + dự báo); web không dùng → ghi Sổ việc phát
  sinh, không sửa đợt này.

### Đợt 2 — Chức năng mới nhỏ (cần chủ quán duyệt vì là thêm mới)

| Mã | Việc | Lý do |
|---|---|---|
| Đ2-1 | Kiểm kê (mục 3.7) + loại `DieuChinhKiemKe` | Cách duy nhất biết hao hụt; thôi mượn Nhập / Xuất hủy để chữa số |
| Đ2-2 | Hủy phiếu nhập khi lô chưa dùng (mục 3.8) + loại `HuyPhieuNhap` | Chữa nhập sai mà không làm sai số hủy |
| Đ2-3 | Phiếu nhập nhiều dòng (cùng ô như phiếu một dòng, thêm / bớt dòng; lưu tất cả hoặc không dòng nào) | Đi chợ về nhiều món phải mở form nhiều lần |

### Đợt 3 — Tùy chọn (chỉ khi chủ quán muốn theo dõi tiền)

| Mã | Việc | Lý do |
|---|---|---|
| Đ3-1 | Ô Thành tiền khi nhập, lưu đơn giá ở lô (mục 3.10). Thay đề xuất D1 trong `hop-dong-api-bo-sung.md` (lưu ở lịch sử) | Biết giá vốn, lãi gộp, tiền hủy / hao hụt |
| Đ3-2 | Báo cáo nhập – xuất – tồn theo kỳ (mục 3.11), cần Đ1-5 trước | Tổng kết tháng thay vì đọc từng dòng lịch sử |

### Đợt 1b — Quản lý kho theo kg / lít (mục 3.12, cần chủ quán duyệt; làm ngay sau Đợt 1)

| Mã | Việc | Chỗ sửa | Lý do |
|---|---|---|---|
| Đ1b-1 | Chuẩn hóa đơn vị gốc: `gram` → `gam` (7 nguyên liệu), kiểm các đơn vị lạ | Bản vá dữ liệu SQL (**cần đồng ý**) | Cùng là gam nhưng ghi hai kiểu thì quy đổi và lọc sai |
| Đ1b-2 | Đơn vị tính chọn từ danh sách cố định (gam · ml · quả · cái); API từ chối đơn vị ngoài danh sách | API `KhoController` (`KiemTraLoaiHang`), web form Thêm / Sửa | Hết gõ tự do, quy đổi luôn biết hệ số |
| Đ1b-3 | Lớp quy đổi `DonViKho` (đơn vị hiện, hệ số, đổi qua lại, định dạng 3 số lẻ) + unit test | `Models/` web, `tests/` | Một chỗ quy đổi duy nhất |
| Đ1b-4 | Trang Kho dùng kg / l ở mọi chỗ: bảng (Tồn kho, Mức cảnh báo), ô cảnh báo, form Sửa (mức cảnh báo, bảng lô), phiếu Nhập / Xuất hủy (ô số lượng, câu kết quả), Lịch sử kho | `Pages/Inventory/*` | Chủ quán nhập đúng số trên cân / hóa đơn mua |
| Đ1b-5 | Kiểm số lượng xuất hủy với lô trên web trước khi gửi | `Inventory.razor.cs` | Câu lỗi theo kg / l, không lẫn gam |

Không đổi: CSDL (kiểu cột), API (hợp đồng số lượng), `sp_BatDauPhaVaTruKho`, công thức món / topping, tablet, câu thiếu
nguyên liệu ở trang Đơn hàng (vẫn gam / ml — cùng đơn vị với công thức).

Thứ tự bắt buộc: Đợt 1 → Đợt 1b → Đợt 2; Đ1b-1 trước Đ1b-2; Đ3-2 cần Đ1-5.

---

## 5. Cố ý không làm (và lý do)

| Không làm | Lý do |
|---|---|
| Nhiều kho, chuyển kho | Quán một điểm bán |
| Nhà cung cấp, công nợ | Một người mua, trả tiền ngay; ghi nơi mua ở Ghi chú là đủ |
| Duyệt phiếu, phiếu nháp | Một Quản lý vừa lập vừa duyệt |
| Quy cách đóng gói riêng từng nguyên liệu (1 hộp = 950 ml, 1 bao = 25 kg…) | Chỉ quy đổi cố định gam ↔ kg, ml ↔ l (mục 3.12); hộp / bao thì ghi số kg / l trên bao bì |
| Tự xuất hủy hàng hết hạn | Phần mềm không biết hàng đã thực sự bỏ đi; tự hủy làm số máy lệch với kệ |
| Tự đặt hàng / gợi ý số lượng mua | Ô cảnh báo + mức cảnh báo đủ để lập danh sách đi chợ |
| Hạn sau khi mở nắp | Quản lý bằng mắt tại quầy; phần mềm theo hạn in trên bao bì |
| Ly, nắp, ống hút | **Không cần chức năng mới**: nếu chủ quán muốn theo dõi thì thêm như nguyên liệu pha chế (đơn vị "cái") và đưa vào công thức từng size. Chủ quán quyết có dùng hay không |

---

## 6. Quy tắc sửa đổi (để không "sửa chỗ này lỗi chỗ kia")

**Bước 1 — Xác định bước:** việc cần sửa thuộc mục nào ở phần 3. Không thuộc mục nào → là quy trình mới → sửa tài liệu trước.

**Bước 2 — Đối chiếu nguyên tắc N1–N7:** thay đổi có làm số lượng đổi mà không có dòng lịch sử không (N2)? Có dùng một loại
giao dịch cho nghĩa khác không (N3)? Có tính hàng hết hạn là dùng được không (N5)? Phá một nguyên tắc → không làm, hoặc sửa
nguyên tắc (chủ quán duyệt).

**Bước 3 — Kiểm tác động.** Mọi thay đổi về kho phải xem đủ các chỗ sau:

| Chỗ | File chính |
|---|---|
| Trang Kho (bảng, cảnh báo, form, phiếu, lịch sử) | `03-Web-Admin/Pages/Inventory/*`, `Models/Kho.cs` |
| API kho | `01-Backend-api/Controllers/KhoController.cs`, `Services/KhoService.cs` |
| Trừ kho khi bắt đầu pha | `sp_BatDauPhaVaTruKho` (trong `CoffeeShopDB_Final.sql`) |
| Món Tạm hết / đặt món trên tablet | `Services/TonDungDuoc.cs`, `Services/MenuService.cs` |
| Hủy đơn, hoàn kho | `Services/DonHangService.cs` (`Huy`, `HoanKho`) |
| Xóa dữ liệu | `Services/XoaDuLieu.cs` |
| Công thức món / định lượng topping | `MonController`, `ToppingController`, `Components/RecipeEditor.razor` |
| Hợp đồng API | `openapi.yaml`, `.http` |

**Bước 4 — Sửa tài liệu → chủ quán duyệt → sửa code** (đổi CSDL thì hỏi riêng, sao lưu `.bak`).

**Bước 5 — Kiểm thử bắt buộc sau mọi thay đổi về kho:**

1. Đối soát (chạy trên CSDL sau khi thử) — cả ba câu phải ra 0:
   ```sql
   -- N1: tồn = tổng lô
   SELECT COUNT(*) FROM NguyenLieu n
   WHERE n.SoLuongTon <> ISNULL((SELECT SUM(SoLuongCon) FROM LoNguyenLieu l WHERE l.MaNguyenLieu = n.MaNguyenLieu), 0);
   -- N2: tồn = tổng lịch sử (sau Đ1-5)
   SELECT COUNT(*) FROM NguyenLieu n
   WHERE n.SoLuongTon <> ISNULL((SELECT SUM(SoLuongThayDoi) FROM LichSuKho h WHERE h.MaNguyenLieu = n.MaNguyenLieu), 0);
   -- N7: không âm
   SELECT COUNT(*) FROM LoNguyenLieu WHERE SoLuongCon < 0;
   ```
2. Kịch bản tay (đào ngâm, như ví dụ ở quy trình chuẩn 5.3): nhập lô 1 (hạn gần) và lô 2 (hạn xa) → pha một đơn → lô 1 bị
   trừ trước → để lô 1 qua hạn → tình trạng không còn tính lô 1, món dùng đào chỉ bán theo lô 2 → xuất hủy lô 1 → hủy một đơn
   chưa pha (kho không đổi) → hủy một đơn đã pha (kho không đổi).
3. Bảng ở mục 3.6 hiện đúng sau mỗi bước của kịch bản; tablet hiện Tạm hết đúng lúc.
