# Rà soát lỗi & logic chưa rõ — 06/12/2026

Nguồn: danh sách lỗi chủ quán nêu ngày 06/12/2026. Mỗi mục ghi: hiện trạng (đã kiểm tra trong code) → vấn đề → kế hoạch. Mục có luồng / luật / API mới phải chờ chủ quán chốt phương án (kế hoạch cải tiến mục 1.8).

---

## L1. Ảnh món — đang có 2 ô (chọn file + link ảnh)

**Hiện trạng** (`Pages/Products/Products.razor` dòng 268–316, `Utilities/AnhMon.cs`):
- Ô 1 `InputFile`: chọn file → tải ngay lên `POST api/v1/mon/anh` → máy chủ trả `/images/mon/<guid>.<ext>` → **tự điền vào ô 2**.
- Ô 2 `InputText` "Link ảnh": vừa là chỗ hiện đường dẫn file vừa tải, vừa cho dán link `http(s)://…` ngoài.
- Thêm 1 dòng "Ảnh JPG, PNG hoặc WEBP, tối đa 2 MB.", 1 dòng trạng thái, khối xem trước + nút "Xóa ảnh".

**Vấn đề:** hai ô cùng ghi vào một trường `HinhAnh` → người dùng không biết ô nào là "thật"; sửa tay ô link có thể làm hỏng đường dẫn file vừa tải; link ngoài có thể chết sau này (ảnh món mất trên tablet); khó mô tả trong báo cáo.

**Kế hoạch (web, không đổi API):**
1. Giữ **một** điều khiển: nút/ô "Chọn ảnh" (`InputFile`). Bỏ hẳn ô "Link ảnh" và chữ hướng dẫn của nó.
2. Sau khi tải xong: hiện ảnh xem trước + nút "Xóa ảnh" (đã có). Lỗi định dạng / quá 2 MB hiện dưới ô.
3. Món cũ đang dùng link ngoài vẫn hiện ảnh xem trước bình thường (chỉ không cho gõ link mới). Backend vẫn nhận `hinhAnh` như cũ → tablet không ảnh hưởng.
4. Dọn code: `ImageLinkChanged`, `AnhMon.LinkHopLe` / `LoiLink` (nếu không còn chỗ dùng), cập nhật `docs/huong-dan/04-mon.md` mục ảnh và `CLAUDE.md`.

Kiểm thử: thêm món có ảnh / không ảnh; sửa món đổi ảnh; xóa ảnh; món cũ có link ngoài vẫn hiện; file 3 MB / file .gif bị chặn.

## L2. Chữ giải thích trong form Thêm/Sửa món

**Hiện trạng:** khối giá luôn có tiêu đề "Giá bán (giá gốc) *" / "… và công thức *" / "… theo kích thước *" kèm dòng `KieuMons.Hint(...)` ("Như bánh nhập về: chỉ có giá, không công thức…", "Như trà sữa…", "Như cà phê, trà…") ở **mọi danh mục**. Ngoài ra còn các dòng phụ: "Chọn danh mục trước — ô giá…", "Bắt buộc với món pha chế theo size", "Ảnh JPG, PNG…".

**Kế hoạch:**
1. Bỏ dòng `KieuMons.Hint` trong form món (cả 2 khối một giá và theo size). Tiêu đề rút thành "Giá bán *" / "Giá và công thức *" / "Giá và công thức theo size *" — chỉ là nhãn ô, không giải thích.
2. Rà các `form-text` còn lại trong form món: chỉ giữ thông báo **lỗi** và trạng thái cần thiết (đang tải ảnh); bỏ câu hướng dẫn. Danh sách cụ thể sẽ đưa chủ quán xem trước khi xóa nếu có câu nghi ngờ (vd. "Bắt buộc với món pha chế theo size" — ô đã bị khóa sẵn).
3. `KieuMons.Hint` còn dùng ở trang Danh mục (bảng / ô chọn kiểu món) → kiểm tra, bỏ nếu cũng là chữ giải thích; xóa hàm nếu không còn chỗ dùng.

**Quy ước mới (ghi vào `CLAUDE.md` mục Styling "Keep it plain" + `docs/ke-hoach-cai-tien-chuc-nang.md` mục 1):**
> Không thêm chữ ghi chú / hướng dẫn / giải thích (form-text, đoạn mô tả, tooltip dài, khung chú thích) vào form hay trang khi sửa hoặc tinh chỉnh chức năng. Chỉ được hiện: nhãn ô, thông báo lỗi, trạng thái đang xử lý, kết quả thao tác. Muốn thêm chữ giải thích → hỏi chủ quán trước.

## L3. Kho nguyên liệu — nhập / xuất hủy không ràng buộc, không phân biệt lô & hạn dùng

**Hiện trạng** (`01-Backend-api/Services/KhoService.GiaoDich`, bảng `NguyenLieu`, `LichSuKho`):
- `NguyenLieu` chỉ có **một con số** `SoLuongTon`. Nhập kho = cộng dồn; xuất hủy = trừ; bắt đầu pha (`sp_BatDauPhaVaTruKho`) = trừ. Không có khái niệm **lô hàng**, **ngày nhập**, **hạn sử dụng** ở bất kỳ đâu (CSDL, API, web).
- Request chỉ có `soLuong` (0,01 … 9.999.999.999) + `ghiChu` tùy chọn.
- Ràng buộc đang có: tồn không âm (xuất hủy vượt tồn → 422 `KHONG_DU_TON`), nguyên liệu ngừng dùng không hiện trong ô chọn phiếu ở web.

**Lỗ hổng logic:**
1. Hàng mới nhập trộn với hàng cũ → không biết phần nào sắp hết hạn, không biết hủy phần nào khi hết hạn, không biết đã hủy đúng lô chưa.
2. Xuất hủy không bắt buộc lý do → không truy được vì sao kho giảm (hỏng / đổ vỡ / hết hạn).
3. API cho nhập / xuất hủy cả nguyên liệu **đã ngừng dùng** (chỉ web chặn, gọi thẳng API vẫn được).
4. Số lượng nhập không có trần hợp lý (gõ nhầm thêm vài số 0 vẫn nhận) và không có nút sửa / hoàn tác phiếu nhập sai — chỉ có cách xuất hủy bù, làm lịch sử sai lý do.

**Phương án cho lô & hạn dùng (cần chủ quán chọn — đây là luồng mới):**

| | A. Quản lý theo lô (đề xuất) | B. Chỉ ghi HSD trên phiếu nhập | C. Giữ như cũ |
|---|---|---|---|
| Dữ liệu | Bảng mới `LoNguyenLieu` (mã lô, nguyên liệu, ngày nhập, **HSD**, SL nhập, **SL còn**). `SoLuongTon` = tổng SL còn của các lô | Thêm cột `HanSuDung` vào `LichSuKho` dòng nhập | Không đổi |
| Nhập kho | Mỗi lần nhập = 1 lô mới, **bắt buộc HSD** | Nhập kèm HSD, tồn vẫn cộng dồn | — |
| Trừ khi pha | Tự trừ lô **hết hạn sớm nhất trước** (FEFO), bỏ qua lô đã hết hạn | Trừ tổng như cũ | — |
| Xuất hủy | Chọn lô + lý do bắt buộc; lô hết hạn có nút hủy cả lô | Trừ tổng, không biết lô | — |
| Cảnh báo | "Sắp hết hạn (≤ n ngày)" / "Đã hết hạn" theo lô | Chỉ biết HSD lần nhập gần nhất — **không chính xác** | — |
| Khối lượng | Lớn: CSDL + script vá, `sp_BatDauPhaVaTruKho`, hoàn kho khi hủy đơn trả về đúng lô, API lô, form nhập, tab Lô ở trang Kho | Nhỏ | 0 |

Đề xuất **A** — chỉ A trả lời được câu hỏi "hàng nào cũ, hàng nào mới, hàng nào hết hạn". Tồn hiện có lúc chuyển đổi sẽ thành một lô "Tồn đầu kỳ" không có HSD (trừ sau cùng).

**Sửa ngay được (không phải luồng mới, áp dụng với mọi phương án):**
- Backend chặn nhập / xuất hủy nguyên liệu `DangSuDung = false` (409), web hiện câu lỗi.
- Xuất hủy **bắt buộc lý do** (chọn: Hỏng · Hết hạn · Đổ vỡ · Khác + ghi chú) — *cần chủ quán xác nhận danh sách lý do*.
- Trần số lượng mỗi phiếu hợp lý (đề xuất: hộp thoại xác nhận khi phiếu > 10 lần mức cảnh báo tối thiểu) — *cần chủ quán xác nhận*.

## L4. Quản lý tài khoản — vai trò Quản lý tạo được bao nhiêu Quản lý cũng được

**Hiện trạng** (`Controllers/NguoiDungController.cs`, `Pages/Accounts/Accounts.razor`):
- Mọi `QuanLy` có toàn quyền trang Tài khoản: tạo tài khoản vai trò `QuanLy` **không giới hạn**, đổi nhân viên lên Quản lý, **đặt lại mật khẩu / xóa / khóa một Quản lý khác**.
- Chặn duy nhất: không tự khóa, tự hạ quyền, tự xóa mình; phải còn ≥ 1 Quản lý đang hoạt động.

**Rủi ro:** một Quản lý (vd. quản lý ca) có thể tạo thêm Quản lý, đổi mật khẩu của chủ quán rồi đăng nhập thay, hoặc xóa chủ quán → mất quyền kiểm soát quán. Hệ thống chỉ có 2 vai trò nên "chủ quán" và "quản lý" đang là một.

**Phương án (cần chủ quán chọn — luật mới):**

| | A. Chỉ 1 Quản lý (đề xuất cho quán nhỏ) | B. Thêm vai trò Chủ quán | C. Giới hạn số Quản lý |
|---|---|---|---|
| Luật | Hệ thống có đúng 1 tài khoản `QuanLy` (chủ quán). Trang Tài khoản chỉ tạo / sửa / xóa **Nhân viên**; ô Vai trò bỏ khỏi form | Vai trò mới `ChuQuan` (duy nhất) quản lý được cả Quản lý; `QuanLy` chỉ quản lý Nhân viên | Tối đa N Quản lý (vd. 2); Quản lý không sửa / xóa / đổi mật khẩu Quản lý khác |
| Backend | Chặn tạo / nâng lên `QuanLy` (409), chặn PATCH / DELETE tài khoản `QuanLy` khác mình | Thêm vai trò, sửa phân quyền mọi controller, JWT, script CSDL | Đếm số Quản lý khi tạo / nâng quyền; chặn thao tác lên Quản lý khác |
| Web | Bỏ ô Vai trò, lọc vai trò; tài khoản Quản lý chỉ hiện, không chọn Sửa/Xóa được | Thêm nhãn vai trò, menu theo 3 vai trò | Ô Vai trò khóa khi đủ N; Sửa/Xóa bị chặn với Quản lý khác |
| Khối lượng | Nhỏ | Lớn | Vừa |

Dù chọn phương án nào: **đổi mật khẩu của chính mình** hiện không có trên web (đã bỏ trang "Tài khoản của tôi" 18/11) — nếu chọn A, chủ quán sẽ cần cách tự đổi mật khẩu (API `auth/doi-mat-khau` đã có sẵn) → cần chủ quán xác nhận có làm lại không.

---

## Thứ tự làm đề xuất

| Bước | Việc | Phụ thuộc | Phía |
|---|---|---|---|
| 1 | L2: ghi quy ước "không thêm chữ hướng dẫn" vào `CLAUDE.md` + kế hoạch | — | Tài liệu |
| 2 | L1: ảnh món còn 1 ô | — | Web |
| 3 | L2: bỏ chữ giải thích form món (+ trang Danh mục) | — | Web |
| 4 | L3 phần sửa ngay: chặn nhập/xuất nguyên liệu ngừng dùng ở API | — | API + Web |
| 5 | L4 theo phương án chủ quán chọn | Chủ quán chốt | API + Web |
| 6 | L3 lô & hạn dùng theo phương án chủ quán chọn (+ lý do xuất hủy bắt buộc) | Chủ quán chốt | CSDL + API + Web |

Mỗi bước: gọi skill → sửa → build 0 lỗi 0 cảnh báo → agent review (+ UI review) → kiểm thử theo kịch bản → commit + push riêng.
