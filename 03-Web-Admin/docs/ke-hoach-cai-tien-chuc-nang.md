# Kế hoạch sửa lỗi và hoàn thiện từng chức năng quản lý

> Lập: 28/11/2026, nhóm Web Admin. Cập nhật cùng ngày theo yêu cầu của chủ dự án: (1) được sửa luôn code backend để
> đồng bộ, (2) **chỉ sửa / hoàn thiện chức năng đang có, không thêm chức năng mới**, (3) rà soát code sạch + commit rõ nghĩa,
> (4) **xong mỗi đầu việc thì commit và push**, (5) **phát sinh vấn đề / buộc phải thêm luồng nghiệp vụ → dừng lại hỏi, không tự sửa** (mục 1.8).
> Căn cứ: bản rà soát toàn bộ web admin + đối chiếu mã `01-Backend-api` (mã B1–B14 lấy từ `docs/de-xuat-api-nghiep-vu-kho-bao-cao.md`).
>
> **Phiên Claude mới:** đọc file này trước. Xem **Bảng theo dõi** (mục 2) để biết module nào đang làm, chỉ làm module đó.
> Các quy tắc ở mục 1 và mục 3 **đã được chủ dự án duyệt sẵn** — làm theo, không cần hỏi lại.

---

## 1. Nguyên tắc (đã duyệt, không hỏi lại)

### 1.1. Một module một lúc ("khóa module")

1. Chỉ **một** module ở trạng thái `ĐANG LÀM` tại một thời điểm. Module sau chỉ mở khi module trước đạt **Tiêu chí hoàn thành** (mục 1.7).
2. **Mọi module làm thẳng trên nhánh `web-admin`** (không tạo nhánh riêng — người dùng quyết định 28/11/2026: chỉ một người làm web admin, các module làm lần lượt). Đóng module xong thì mở **một PR `web-admin` → `main`**. Ranh giới module ghi trong bảng theo dõi (cột "Commit cuối").
3. **Đóng băng phạm vi:** danh sách việc của module chốt lúc mở module. Ý tưởng mới phát sinh giữa chừng → ghi vào **Sổ việc phát sinh** (mục 13), không làm ngay.

### 1.2. Chỉ sửa cái đang có — không tạo chức năng mới

- Đợt này chỉ làm 2 loại việc: **(a) sửa logic sai** của chức năng đang có, **(b) hoàn thiện phần còn dở** của chức năng đang có (đã có nút / màn hình / API nhưng chạy chưa đúng hoặc chưa đủ).
- **Không** thêm màn hình, nút, tab, API, báo cáo, cơ chế mới mà chủ quán chưa yêu cầu. Danh sách các ý tưởng đã bị loại khỏi đợt này ở **mục 12**.
- Ý tưởng hay thêm **không cần** cho đầu việc đang làm → ghi vào Sổ việc phát sinh, không làm.
- Phân vân một việc là "sửa" hay "thêm mới", hoặc **muốn làm xong đầu việc thì buộc phải thêm luồng / nút / API / luật mới** → coi là thêm mới, **dừng và hỏi ngay** theo 1.8.
- Sửa luật nghiệp vụ (ví dụ: thời điểm trừ kho) phải theo câu trả lời của chủ quán ở mục 4.1, không tự quyết.
- **Không thêm chữ ghi chú / hướng dẫn / giải thích** (chủ quán 06/12/2026): mỗi lần sửa hay tinh chỉnh chức năng, không tạo thêm dòng `form-text`, đoạn mô tả, câu "Như …", tooltip dài hay khung chú thích trên form / trang. Chỉ được hiện: nhãn ô, thông báo lỗi, trạng thái đang xử lý, kết quả thao tác. Muốn thêm chữ giải thích → hỏi chủ quán trước.

### 1.3. Gặp lỗi của module khác

| Loại lỗi | Cách xử lý |
|---|---|
| Làm **sai tiền / sai kho / mất dữ liệu**, hoặc **chặn** việc của module đang làm | **Dừng, báo và hỏi** theo 1.8. Chỉ sửa khi được đồng ý; khi sửa thì **commit riêng** (`<module-kia>(...): ...`) và thêm vào kịch bản kiểm thử của module kia |
| Lỗi giao diện, câu chữ, tiện ích của module khác | Ghi vào Sổ việc phát sinh, **không sửa** |
| Lỗi thuộc module **đã đóng** | Mở lại module đó **sau khi** đóng module hiện tại |

### 1.4. Đồng bộ backend: sửa luôn trong `01-Backend-api`

Máy này có sẵn project backend (`C:\dev\Coffeshop\01-Backend-api`, build được). Việc nào cần backend thì **nhóm web sửa luôn**, không chờ:

- Chỉ sửa trong `01-Backend-api/` (không dùng thư mục `C:\dev\Coffeshop\CoffeeShop.Api` — chỉ còn `bin/obj` cũ).
- Theo đúng quy ước của backend (`01-Backend-api/CLAUDE.md`): **`openapi/openapi.yaml` trước** → `Dtos/Dtos.cs` → Service + Controller → mẫu trong `CoffeeShop.Api.http`. Đổi CSDL: viết script vá riêng cho DB đang chạy (đặt tên `database/<NoiDung>_<yyyyMMdd>.sql`, chạy lại nhiều lần không hỏng) **và** xuất lại `database/CoffeeShopDB_Final.sql` (file CSDL gốc duy nhất, từ 07/12/2026), rồi sửa `Data/Entities.cs` / `AppDbContext`.
- Sửa backend xong thì sửa luôn `Models/` + `Services/` của web trong **cùng module** — không để một phía xong một phía dở.
- Commit backend **tách riêng** commit web (tiền tố `api`, xem 1.6). Mô tả PR có mục "Thay đổi backend" liệt kê route / DTO / script SQL để nhóm backend duyệt và gộp vào nhánh `API-HIHI`.
- Backend vẫn là nơi giữ luật nghiệp vụ: luật nào cũng phải chặn ở **backend**; web chỉ hiển thị và chặn sớm cho tiện.

### 1.5. Rà soát code và build sạch (mỗi đầu việc)

Tiêu chí: **code đơn giản, dễ hiểu, logic rõ, không có code rác.** Mỗi đầu việc, trước khi commit:

1. **Build sạch cả 2 phía** đã chạm: `dotnet build` ở `03-Web-Admin` và/hoặc `01-Backend-api` → **0 lỗi, 0 cảnh báo**.
2. **Tự rà phần vừa sửa** theo danh sách:
   - Mỗi hàm làm **một việc**, tên nói đúng việc đó. Hàm dài > ~40 dòng hoặc lồng > 3 tầng `if` → tách.
   - **Không** để lại code chết: biến / hàm / nhánh không ai gọi, nhánh "máy chủ chưa hỗ trợ" cho route backend đã có, code bị comment-out, `using` thừa.
   - **Không lặp**: logic giống nhau ở 2 nơi → đưa về một chỗ (ví dụ `Models/` hoặc `Utilities/`).
   - Chuỗi trạng thái / vai trò chỉ lấy từ lớp hằng (`TrangThaiDon`, `Roles`…), không viết chữ trực tiếp.
   - Mỗi lớp / hàm public mới có **1 dòng chú thích tiếng Việt** nói nó để làm gì; chỉ chú thích *vì sao* ở chỗ logic không tự giải thích được. Không chú thích lặp lại điều code đã nói rõ.
   - Không thêm thư viện, lớp trừu tượng, cấu hình khi chưa cần.
3. Chạy `code-reviewer` (và `ui-ux-reviewer` nếu chạm giao diện) theo quy trình bắt buộc trong `CLAUDE.md`; sửa hết lỗi được xác nhận, **build lại** cho sạch.
4. Mỗi module có thêm một đầu việc **"Rà soát code của module"**: đọc lại toàn bộ file trong phạm vi module (cả phần không sửa), dọn code chết / trùng / khó hiểu đã liệt kê sẵn trong bảng của module.

### 1.6. Quy tắc commit

- **Mỗi đầu việc (một dòng trong bảng) = ít nhất một commit**, làm xong, build sạch, đúng yêu cầu thì **commit và push ngay** (đã được duyệt, không hỏi lại). Không gom nhiều đầu việc vào một commit; không trộn web và backend trong một commit.
- Mẫu (người dùng chốt 29/11/2026): **một dòng ngắn gọn, dễ hiểu** — không cần thân liệt kê Mục đích / Thay đổi / Kiểm tra. Chi tiết (file đổi gì, đã kiểm tra gì) xem bằng `git show`, và ghi trong bảng của module nếu cần.

  ```
  <module>(<web|api>): <làm gì, ở đâu>          ← ≤ 72 ký tự, có thể kèm mã việc ở cuối

  Co-Authored-By: ...
  ```

- Tên module dùng trong tiêu đề: `nen-tang`, `tai-khoan`, `thuc-don`, `kho`, `khuyen-mai`, `don-hang`, `bao-cao`; việc chung nhiều module: `giao-dien` (chỉ `app.css` / `index.html`), `tai-lieu` (chỉ tài liệu).
- Ví dụ tốt: `don-hang(api): chặn thu tiền 2 lần (5C.1)`, `thuc-don(web): hiện nhãn "Chưa có công thức" trên bảng món (2.2)`.
- **Cấm** tiêu đề mơ hồ: "cập nhật", "sửa lỗi", "fix", "update code", "chỉnh sửa", "hoàn thiện", "tối ưu" đứng một mình không nói sửa gì, ở đâu.
- **Push sau mỗi đầu việc** lên `web-admin` (`git push origin web-admin`), không hỏi lại. **Không bao giờ** push lên `main` / `API-HIHI`, không `--force`, không bỏ qua hook.
- Mở PR `web-admin` → `main` **khi đóng module** (đạt 1.7), mô tả có mục "Thay đổi backend". Không tự merge PR.
- **Đồng bộ với `main`:** trước khi mở module mới và trước khi sửa backend, xem `main` có commit mới không (`git fetch`). Có thì **rà từng commit** (thêm chức năng gì, để làm gì, có đụng file đang sửa không): commit đã qua PR, không xung đột → gộp vào `web-admin`; commit xung đột hoặc có vấn đề → **tạm không gộp**, báo và hỏi người dùng (1.8).
- Push bị từ chối (xung đột, hook chặn, mất mạng) → không ép, dừng và báo theo 1.8.

### 1.7. Tiêu chí hoàn thành chung (mọi module)

- [ ] Mọi đầu việc trong bảng của module đã Xong (hoặc Hoãn có biên bản của chủ quán).
- [ ] Web và backend: `dotnet build` **0 lỗi, 0 cảnh báo**; test tự động của module chạy qua hết.
- [ ] Đã làm đầu việc **"Rà soát code của module"** (1.5 mục 4).
- [ ] Chạy hết **kịch bản kiểm thử tay** của module với backend thật (đã chạy bản vừa sửa), 3 khổ màn hình (375px, 768px, máy tính), 2 vai trò. Console trình duyệt không lỗi.
- [ ] `code-reviewer` / `ui-ux-reviewer`: 0 lỗi nghiêm trọng, lỗi "nên sửa" đã sửa hoặc ghi lý do.
- [ ] Chạy lại **kịch bản khói** (mục 11) → không hỏng gì của module đã đóng.
- [ ] Tài liệu đã cập nhật: `CLAUDE.md` (web), `01-Backend-api/openapi/openapi.yaml` + README nếu đổi API, `docs/huong-dan/*`, bảng theo dõi trong file này.
- [ ] Mọi commit theo mẫu 1.6 và **đã push**; PR đã mở, có mục "Thay đổi backend".
- [ ] Mọi vấn đề phát sinh trong module (1.8) đã có câu trả lời và được ghi vào Sổ việc phát sinh.

### 1.8. Phát sinh vấn đề → dừng lại hỏi, không tự sửa

**Phải dừng và hỏi người dùng** (không tự quyết, không tự sửa) khi gặp bất kỳ trường hợp nào:

- Muốn làm xong đầu việc thì **buộc phải thêm luồng nghiệp vụ** (bước mới, trạng thái mới, nút / màn hình / API / bảng / cột mới, luật mới).
- Code thật **khác** mô tả trong kế hoạch (lỗi không tồn tại, nguyên nhân khác, cách sửa trong kế hoạch không dùng được).
- Cách sửa làm **thay đổi hành vi người dùng đang quen** ngoài phạm vi đầu việc, hoặc ảnh hưởng tablet (`02-Flutter-Tablet`) / dữ liệu đang có trong DB thật.
- Phát hiện lỗi sai tiền / sai kho / mất dữ liệu ở module khác (1.3).
- Câu trả lời của chủ quán (4.1) chưa có, mâu thuẫn, hoặc không đủ để làm.
- Build / test / push không qua được mà không rõ nguyên nhân, hoặc phải đổi cấu hình, thư viện, hợp đồng API ngoài dự kiến.

**Cách hỏi:** một câu hỏi ngắn kèm (1) vấn đề gặp ở đâu (file / dòng / màn hình), (2) ảnh hưởng tới quán, (3) 2–3 phương án và phương án đề xuất. Ghi câu hỏi + câu trả lời vào **Sổ việc phát sinh** (mục 13).

**Trong lúc chờ:** đầu việc đó ở trạng thái "chờ trả lời", **không làm tạm**. Được làm tiếp các đầu việc khác **cùng module** không phụ thuộc vào câu trả lời; không mở module mới.

---

## 2. Bảng theo dõi

| Thứ tự | Module | Phụ thuộc | Cỡ | Trạng thái | Commit cuối / PR |
|---|---|---|---|---|---|
| 0 | Nền tảng: dọn việc dở, test, chốt câu hỏi, múi giờ | — | M | **XONG** — PR #19 đã gộp vào `main` (28/11); chưa thử bước Thêm món, Xuất Excel của kịch bản khói | PR #19 |
| 1 | Đăng nhập & Tài khoản | 0 | S | **XONG** — PR #19 đã gộp vào `main` (28/11) | PR #19 |
| 2 | Thực đơn: Món · Danh mục · Topping · Công thức | 0 | M | **XONG** việc 2.1–2.9 (29/11): kịch bản kiểm thử tay đã chạy (API + giao diện 375/768/1366), code-reviewer + ui-ux-reviewer đã sửa hết mục "nên sửa"; PR #20 đã gộp vào `main` (29/11) | PR #20 |
| 3 | Kho nguyên liệu | 2 | S | **XONG** việc 3.1, 3.3–3.8 (29/11; 3.2 chuyển sang 5C.7 theo P6): kịch bản tay + đối soát đã chạy, code-reviewer + ui-ux-reviewer đã sửa mục "nên sửa"; PR #21 đã gộp vào `main` (29/11) | PR #21 |
| 4 | Khuyến mãi | 2 | S | **XONG** việc 4.1–4.8 (29/11): kịch bản kiểm thử tay (API + giao diện 375/768/1366) và kịch bản khói đã chạy trên CSDL kiểm thử tạo mới, đối soát kho KHỚP; code-reviewer + ui-ux-reviewer đã sửa mục "nên sửa"; PR #22 đã gộp vào `main` (29/11), sửa `openapi.yaml` ở PR #23. DB thật: chạy `KhuyenMaiMon_20261129.sql` rồi `BoGioVang_20261129.sql` | PR #22, #23 |
| 5 | Đơn hàng | 2, 3, 4 | L | **XONG** (01/12): 5A, 5B, 5C (30/11), 5D.2–5D.4 (01/12; `thu-dong-thoi.ps1`); **5D.1 hoãn** (chưa có máy in). Build 2 phía sạch, 155 test qua, kịch bản khói đạt trên CSDL kiểm thử mới, lần đầu chạy đủ cả bước Thêm món có công thức và Xuất Excel (4 sheet); đối soát kho KHỚP, doanh thu Tổng quan = SQL, `docs/huong-dan/03-don-hang.md` viết lại. DB thật: tắt backend → `ThuTienMotLan_20261130.sql` → `HinhThucChuaChon_20261130.sql` → `TruKhoLucPha_20261130.sql` → chạy backend mới | PR #24 — đã gộp vào `main` 01/12 |
| 6 | Tổng quan & Báo cáo | 5 | M | **XONG** (01/12): 6.1, 6.2, 6.4–6.6 (6.3 không làm — Q8). Build 2 phía sạch, 162 test qua; kịch bản khói đạt trên CSDL kiểm thử mới; kịch bản tay: đơn thu hôm qua hoàn hôm nay → hôm qua không đổi, hôm nay trừ đúng; Hôm nay / 24 giờ / 7 / 30 ngày / chọn ngày khớp SQL; Tổng quan = Excel = `doi-soat-bao-cao.sql` từng đồng; Nhân viên gọi báo cáo → 403. code-reviewer + ui-ux-reviewer: đã sửa hết mục nên sửa. DB thật: không cần script vá | PR #24 (chung với Module 5) — đã gộp vào `main` 01/12 |
| 7 | Hồi quy toàn hệ thống & bàn giao | 1–6 | S | **XONG** (01/12): 7.1–7.8 (mục 11). Build 2 phía 0 lỗi 0 cảnh báo, 183 test qua; CSDL kiểm thử mới: `thu-dong-thoi.ps1` 25/25 ĐẠT, đối soát kho KHỚP, `doi-soat-bao-cao.sql` = API từng đồng; giao diện 3 khổ × 2 vai trò 22/22 bước đạt; review: 0 lỗi nghiêm trọng, mục nên sửa đã sửa. DB thật: không cần script vá (7.2 chỉ đổi code backend) | PR `web-admin` → `main` (Module 7) |

Trạng thái: `CHƯA LÀM` · `ĐANG LÀM` · `TẠM DỪNG (biên bản)` · `XONG`.

```
Tài khoản (độc lập, nhỏ — chạy thử quy trình)
Thực đơn ──► Kho ──┐
    └─────► Khuyến mãi ──► Đơn hàng ──► Báo cáo
```

- **Thực đơn trước Kho:** công thức nối món ↔ nguyên liệu; công thức sai thì số kho sai.
- **Kho, Khuyến mãi trước Đơn hàng:** đơn hàng dùng giá sau khuyến mãi và trừ kho.
- **Đơn hàng trước Báo cáo:** báo cáo chỉ đọc dữ liệu đơn.
- Đồng bộ thời gian thực (SignalR) là **cơ chế mới** → không thuộc đợt này (mục 12).

---

## 3. Quy trình cho MỖI đầu việc (đã duyệt, không hỏi lại)

1. **Hiểu đúng yêu cầu:** đọc lại đầu việc + câu trả lời của chủ quán (mục 4.1), đọc code thật liên quan. Xác nhận đây là **sửa / hoàn thiện**, không phải thêm mới (1.2). Ghi ra (trong đầu việc hoặc mô tả commit) **logic đang thiếu / sai cụ thể là gì** và **kết quả đúng phải như thế nào**. Code khác mô tả hoặc cần luồng mới → dừng, hỏi (1.8).
2. Gọi skill liên quan (quy trình bắt buộc trong `CLAUDE.md`).
3. Nếu cần backend: sửa `01-Backend-api` theo 1.4 → build sạch → thử bằng `CoffeeShop.Api.http` / Swagger.
4. Sửa web (`Models/` → `Services/` → trang) → build sạch.
5. Tự rà code theo 1.5; chạy agent review; sửa lỗi được xác nhận → build lại sạch.
6. **Đối chiếu yêu cầu:** chạy kịch bản kiểm thử của đầu việc với backend thật (cả trường hợp lỗi / biên, cả gọi thẳng API khi luật nằm ở backend). Kiểm tra từng ý ở bước 1: logic thiếu đã bù đủ, kết quả đúng như mô tả, không làm hỏng hành vi khác. Chưa đạt → quay lại bước 3, không commit.
7. **Commit** (backend và web tách riêng, theo mẫu 1.6) → **push** lên `web-admin`.
8. Đánh dấu Xong trong bảng của module (kèm mã commit nếu tiện).

---

## 4. Giai đoạn 0 — Nền tảng (trước mọi module)

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 0.1 | Rà ~30 file đang thay đổi chưa commit, build, chạy thử, **commit theo từng nhóm ý nghĩa** (phiên đăng nhập, Excel, tài liệu…) theo mẫu 1.6 | Web | Xong 28/11: 9 commit `aeb7bbe`…`e8c4a44` + gộp phần `main` đã qua PR (`788bc8d`). 5 commit "cap nhat" của `main` đã gộp ở `86dc272` — xem Sổ việc phát sinh |
| 0.2 | Tạo project `CoffeeShop.Admin.Tests` cho logic thuần đang có: `DatePresets`, `SearchText`, `ColumnSort`, `DocSoTien`, `TokenClaims`, các lớp trạng thái, `XlsxWriter` | Web | Xong 28/11: `tests/CoffeeShop.Admin.Tests`, 84 test, `f17a565` |
| 0.3 | Viết **kịch bản khói** (mục 11) + script SQL **dữ liệu mẫu** cố định (món, topping, công thức, nguyên liệu, khuyến mãi, ~30 đơn đủ trạng thái), chạy trên DB bản sao | Web | Xong 28/11: `tests/du-lieu-mau/*.ps1` + `docs/kiem-thu/kich-ban-khoi.md` (đã chạy: 30 đơn đúng 8 nhóm) |
| 0.4 | Hỏi chủ quán **một lần** các câu ở 4.1, ghi câu trả lời vào bảng | Chủ quán | Xong 28/11 (mục 4.1); còn P1–P3 ở mục 4.2 — cần trước Module 2, 4, 5 |
| 0.5 | **Múi giờ (B6):** backend cố định giờ Việt Nam cho mọi mốc thời gian (`DateTime.Now`, `GETDATE()`), ghi rõ vào `openapi.yaml`; web gửi / đọc giờ theo cùng quy ước | API + Web | Xong 28/11: `deb753a` (api) + commit web kế tiếp — `GioViet` hai phía, script `GioVietNam_20261128.sql` |
| 0.6 | Sửa 3 chỗ lỗi thời trong `CLAUDE.md` web (mục 5 của `tien-do-quan-ly-don-hang.md`) | Web | Xong 28/11 |

### 4.1. Câu hỏi cần chủ quán chốt (chỉ hỏi về luật của chức năng đang có)

| # | Câu hỏi | Dùng cho | Trả lời |
|---|---|---|---|
| Q1 | Món / topping **chưa có công thức**: vẫn cho bán (không trừ kho) hay không cho bán? | 2.3, 2.8, 2.9 | **28/11:** công thức phải nhập **ngay trong form Thêm món** (mỗi size một công thức) mới thêm được món; form **Sửa** cũng sửa được công thức từng size; nút **Công thức** chỉ còn **xem** (không thêm / sửa), hiện lần lượt công thức của mọi size của món đang chọn, **bỏ ô sổ xuống chọn món khác**. Còn hỏi: topping có áp dụng giống vậy không (P1, mục 4.2) |
| Q2 | Một món chỉ thuộc **một** khuyến mãi (như hiện tại) — giữ nguyên? | 4.1, 4.2 | **28/11:** **bỏ giờ vàng**, khuyến mãi chỉ theo ngày (ví dụ 20/10, 11/11); **1 ngày tối đa 1 khuyến mãi**; thêm khuyến mãi thì chọn các món được giảm. Còn hỏi: một món có được nằm trong nhiều khuyến mãi khác ngày không (P2, mục 4.2) |
| Q3 | Kho trừ **lúc nào**: lúc bắt đầu pha (Đang chuẩn bị), lúc Đã phục vụ, hay lúc thu tiền (như hiện tại)? | 5C.4 | **28/11: lúc bắt đầu pha** (bấm Đang chuẩn bị); thu tiền không trừ nữa |
| Q4 | Hủy đơn **đã thu nhưng chưa pha**: có trả lại nguyên liệu vào kho không? | 5C.5 | **28/11: tự trả lại kho.** Theo Q3 thì đơn chưa pha chưa bị trừ kho, nên chỉ còn áp dụng cho đơn đã bị trừ theo luật cũ (thu tiền trước khi pha) lúc chuyển đổi |
| Q5 | Có cho **hủy đơn đã phục vụ** không? Có **bắt buộc thu tiền trước khi phục vụ** không? | 5C.8 | **28/11: bắt buộc thu tiền trước khi bấm Đã phục vụ; đơn đã phục vụ không hủy được** |
| Q6 | Nút Thu tiền hiện bấm một lần là xong: có cần **hỏi lại xác nhận** trước khi ghi không? | 5C.9 | **28/11: thêm hộp xác nhận thu tiền.** Hướng xác nhận chuyển khoản (tự động hay bấm tay) — xem P3, mục 4.2 |
| Q7 | Báo cáo: tiền hoàn trừ vào **ngày hoàn tiền** (số của ngày đã chốt không đổi về sau) — đồng ý? | 6.1 | **28/11: trừ vào ngày hoàn** |
| Q8 | Giờ cao điểm tính theo giờ **khách đặt** hay giờ **thu tiền** (như hiện tại)? | 6.3 | **28/11: giữ giờ thu tiền** (6.3 không làm) |

### 4.2. Câu hỏi còn mở sau lượt trả lời 28/11

| # | Câu hỏi | Dùng cho | Đề xuất | Trả lời |
|---|---|---|---|---|
| P1 | Topping cũng bắt buộc nhập công thức trong form Thêm / Sửa topping và nút Công thức chỉ xem — giống món? | 2.8, 2.9 | Có, để cùng một luật (topping cũng trừ kho) | **28/11: Không.** Topping là nguyên liệu mua sẵn / nhập ngoài: chỉ quản lý **định lượng** (mỗi phần topping thêm vào món dùng bao nhiêu nguyên liệu) như hiện tại ở nút Công thức của tab Topping (vẫn thêm / sửa được); form Thêm / Sửa topping không có phần công thức |
| P2 | CSDL hiện gắn khuyến mãi **ngay trên món** (`TenMon.MaKhuyenMai`, mỗi món 1 ô) → món chỉ nằm trong **một** khuyến mãi tại một thời điểm. Tạo trước KM 11/11 có Cà phê sữa thì Cà phê sữa bị rút khỏi KM 20/10 chưa diễn ra. Chọn: (a) giữ CSDL, chặn thêm món đang thuộc KM **chưa kết thúc** khác; (b) đổi sang bảng nối khuyến mãi – món (một món nằm được trong nhiều KM khác ngày) | 4.2 | (b) đúng với cách quán dùng KM theo ngày; (a) ít sửa hơn nhưng phải tạo KM lần lượt | **28/11: chọn (b)** — bảng nối khuyến mãi – món (việc 4.7) |
| P3 | Xác nhận chuyển khoản: tự động qua ngân hàng hay nhân viên bấm tay? (phân tích ở mục 4.3) | 5C.9 | Bấm tay có hộp xác nhận; tự động để đợt sau | **28/11:** nhân viên bấm xác nhận cho **cả hai** hình thức (có hộp hỏi lại); **thiết kế lại** khối nút xác nhận thanh toán (hiện xấu, màu nhấn bị nhòe, lẫn với khung chi tiết; các nút xanh đậm không cân đối) — gọi skill thiết kế (việc 5C.13) |
| P4 | Món **cũ** chưa có công thức: bấm Sửa chỉ để đổi tên / giá thì có bắt buộc nhập công thức không? | 2.3, 2.8 | Bắt buộc — một luật cho cả Thêm và Sửa | **29/11: bắt buộc.** Lưu món (Thêm hoặc Sửa) phải có công thức cho **mọi size đang bán**; backend chặn cả `POST mon`, `PATCH mon` và `PUT mon/{id}/kich-thuoc` |
| P5 | Xóa món / topping đang nằm trong đơn chưa xong: chặn hay giữ như hiện tại (xóa mềm = Ngừng bán, đơn đang chờ vẫn thu tiền, phục vụ được)? | 2.5 | Giữ như hiện tại | **29/11: giữ như hiện tại**, không thêm luật chặn |
| P6 | Thêm `CHECK (SoLuongTon >= 0)` ngay ở Module 3 thì đơn thiếu nguyên liệu không thu tiền được (kho đang trừ lúc thu tiền, thủ tục không kiểm tra) — làm ngay hay để Module 5? | 3.2 | Để Module 5 | **29/11: để sang Module 5**, làm cùng 5C.4 / 5C.7 |
| P7 | Ngừng sử dụng nguyên liệu đang nằm trong công thức món / topping còn bán: chặn, cảnh báo hay giữ nguyên? | 3.7 | Chặn, nêu món đang dùng | **29/11: chặn**, câu báo nêu món – size / topping đang dùng |
| P8 | Ngừng bán món → ngừng dùng nguyên liệu → mở bán lại món / topping: công thức còn nguyên liệu ngừng dùng, có chặn không? | 3.7 | Chặn | **29/11: chặn** — mở bán lại khi công thức còn nguyên liệu ngừng dùng → 422 `NGUYEN_LIEU_NGUNG_DUNG` |
| P9 | Sau 4.7, trường `maKhuyenMai` của `POST mon` / `PATCH mon/{id}` (gắn / gỡ khuyến mãi ngay trên món) không còn rõ nghĩa khi một món nằm được trong nhiều khuyến mãi; web và tablet không dùng | 4.7 | Bỏ trường | **29/11: bỏ trường** — chọn món chỉ ở form Khuyến mãi; gửi trường này → 400 |
| P10 | Sau 4.7, `MonDto.khuyenMai` chỉ là khuyến mãi đang áp dụng hôm nay → form Sửa khuyến mãi chưa tới ngày không biết món nào đã chọn | 4.7 | Thêm `maTenMons` vào `KhuyenMaiDto` | **29/11: thêm `maTenMons`** vào `KhuyenMaiDto` (không thêm route) |
| P11 | Bỏ giờ vàng (4.1): DB thật có `GIOVANG20` (20%, 14:00–16:00, tới 10/02/2027) — xóa giờ thì thành giảm cả ngày | 4.1 | Script chỉ xóa giờ, chủ quán tự sửa | **29/11:** bỏ mục giờ vàng trong form, khuyến mãi chỉ theo ngày; **dữ liệu khuyến mãi theo giờ thì xóa** (script `BoGioVang_20261129.sql`). Kèm yêu cầu sửa ô chọn món thành dạng danh sách → việc 4.8 |
| P12 | Dữ liệu cũ trước luật 4.2: DB thật có KHAITRUONG10 (09/11–10/12) trùng ngày 11-11 (đã kết thúc) → sửa KHAITRUONG10 bị chặn; KHAITRUONG10 kết thúc lúc 00:00 ngày 10/12 trong khi web hiểu là hết ngày | 4.2 | Chỉ kiểm khi đổi ngày; chuẩn hóa thành hết ngày | **29/11: chỉ kiểm trùng khi đổi ngày** (tạo mới vẫn kiểm); **chuẩn hóa giờ kết thúc cũ thành 23:59:59** (script `BoGioVang_20261129.sql`) |
| P13 | Đổi luật trừ kho (5C.4): đơn **chưa thu** nhưng đã Đang chuẩn bị / Đã phục vụ từ trước khi đổi luật chưa hề bị trừ kho, và luật mới thu tiền không trừ → các đơn này không bao giờ bị trừ | 5C.4 | Script vá trừ một lần | **30/11: script vá trừ kho một lần** cho các đơn đó lúc cài bản mới (ghi Lịch sử kho "Tiêu hao theo đơn"); code mới không có nhánh riêng |
| P14 | 5C.5 trả nguyên liệu lại kho khi hủy đơn đã bị trừ theo luật cũ mà chưa pha: dòng Lịch sử kho ghi loại gì? | 5C.5 | Loại mới | **30/11: thêm loại giao dịch "Hoàn kho do hủy đơn"** (một giá trị loại, không thêm bảng) |
| P16 | 6.1: hoàn tiền trừ vào ngày hoàn thì API cần cho web biết tiền hoàn | 6.1, 6.2 | Thêm `tienHoan` (B5) | **01/12: thêm `tienHoan`** vào `bao-cao/doanh-thu` (tổng tiền đơn hoàn theo giờ hoàn); `doanhThu` = tiền đã thu theo giờ thu (kể cả đơn sau này hoàn) − `tienHoan`; `theoNgay` / `theoPhuongThuc` giữ tiền đã thu (không âm); thẻ Doanh thu thuần thêm dòng "Đã hoàn"; Excel Tổng hợp có gộp / hoàn / thuần |
| P17 | Món / topping bán chạy, giờ cao điểm đang bỏ đơn đã hoàn → số ngày cũ đổi về sau | 6.1 | Tính vào ngày thu | **01/12: tính mọi đơn đã thu theo giờ thu** (kể cả đơn sau đó hoàn tiền) — số của ngày đã chốt không đổi |
| P18 | Không có cột giờ hủy → `soDonHuy` không cùng mốc với `soDonHoanTien` được | 6.1 | Giữ giờ tạo, ghi rõ nhãn | **01/12: giữ đếm theo giờ tạo đơn**, web ghi rõ nhãn; không đổi CSDL |
| P19 | Sau thu tiền, khung "Cảnh báo kho" liệt kê mọi nguyên liệu sắp hết (DH-73) trong khi thu tiền không còn trừ kho | 7.x | Bỏ khung | **01/12: bỏ khung cảnh báo kho sau thu tiền** (web bỏ hiển thị, API giữ `canhBaoKho`); xem sắp hết ở trang Kho |
| P20 | Hủy đơn còn khe vài ms giữa lần hỏi lại máy chủ và lần hủy — thêm `trangThaiMongDoi` vào `POST huy`? | 7.x | Giữ | **01/12: giữ như hiện tại**, không thêm trường API (kết quả vẫn đúng sổ sách: hủy đơn đã thu luôn có cờ hoàn tiền) |
| P21 | Sửa `03-Web-Admin/.claude/agents/code-reviewer.md` thêm `LoaiGiaoDichKho.HoanKhoHuyDon` | 7.x | Cho sửa | **01/12: cho sửa** (chỉ thêm hằng này) |
| P22 | Khuyến mãi: gọi thẳng API gửi giờ khác 00:00 / 23:59:59; tạo trùng ngày song song | 7.x | Backend chuẩn hóa giờ | **01/12: backend chuẩn hóa** ngày bắt đầu → 00:00, ngày kết thúc → 23:59:59 khi lưu; **không** thêm khóa CSDL (một chủ quán, rủi ro thấp) |
| P15 | Sau 5C.4 kho bị trừ lúc bắt đầu pha, nhưng nút Sửa đơn vẫn cho sửa món của đơn Đang chuẩn bị chưa thu → kho đã trừ theo món cũ | 5C.4 | Chỉ sửa đơn Chờ phục vụ | **30/11: chỉ sửa đơn chưa thu và Chờ phục vụ** (web khóa nút + nói lý do, backend 409); muốn đổi món của đơn đang pha thì hủy rồi tạo đơn mới |

### 4.3. Phân tích: xác nhận tiền mặt / chuyển khoản (Q6)

- **Hiện có:** tablet cho khách chọn QR hoặc tiền mặt (đổi được khi đơn còn chờ qua `PUT don-hang/{id}/phuong-thuc-thanh-toan`), tablet hỏi `GET don-hang/{id}/trang-thai` để biết đã thanh toán. Web có ô chọn Tiền mặt | Chuyển khoản + một nút xác nhận (nhãn đổi theo lựa chọn). **Chưa có** kết nối ngân hàng: hệ thống không tự biết tiền chuyển khoản đã vào tài khoản.
- **Tự động xác nhận chuyển khoản** cần dịch vụ trung gian đọc giao dịch ngân hàng và gọi về backend (webhook — ví dụ các dịch vụ VietQR / cổng thanh toán), kèm mã đơn trong nội dung chuyển khoản, API nhận webhook có xác thực, xử lý chuyển thiếu / thừa / sai nội dung. Đây là **chức năng mới**, cần tài khoản dịch vụ và chi phí → không thuộc đợt sửa lỗi này (mục 12).
- **Đề xuất cho đợt này:** giữ **một khối thanh toán** với ô chọn hình thức (mặc định = lựa chọn của khách), bấm xác nhận thì **mở hộp xác nhận**: tiền mặt → "Xác nhận đã thu X đ tiền mặt?"; chuyển khoản → "Đã kiểm tra tài khoản nhận được X đ?". Không tách 2 nút riêng vì ô chọn đã làm việc đó và tránh bấm nhầm nút. Tablet vẫn tự thấy "đã thanh toán" ngay sau khi nhân viên xác nhận.
- **Đợt sau (nếu chủ quán muốn):** tích hợp webhook ngân hàng → đơn QR tự chuyển PAID, nút xác nhận chuyển khoản chỉ còn dùng khi webhook lỗi.

**DoD Giai đoạn 0:** cây làm việc sạch; project test chạy được; kịch bản khói + dữ liệu mẫu có sẵn; Q1–Q8 đã trả lời; múi giờ đã sửa và kiểm tra; build sạch cả 2 phía.

---

## 5. Module 1 — Đăng nhập & Tài khoản

**Phạm vi:** web `Pages/Authentication/*`, `Pages/Accounts/Accounts.razor`, `Services/Auth/*`, `AuthenticationService`, `AccountService`, `Models/NguoiDung.cs`, `Layout/MainLayout.razor`; backend `AuthController`, `NguoiDungController`, `Common/Security.cs`.

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 1.1 | Chặn tự hạ quyền; luôn còn ≥ 1 Quản lý | Web | **Đối chiếu 28/11:** backend đã chặn từ trước (409 tự khóa / tự hạ quyền; xóa Quản lý cuối). Còn thiếu ở web: ô Vai trò vẫn chọn được khi sửa chính mình → đã khóa ô (`editingSelf`) |
| 1.2 | **B8:** token cũ mất hiệu lực khi đặt lại / đổi mật khẩu | API | **Đối chiếu 28/11:** xóa / khóa / đổi vai trò đã làm token 401 từ trước (`OnTokenValidated`). Còn thiếu đổi mật khẩu → claim `pv` (dấu vân mật khẩu) trong JWT, so với mật khẩu hiện tại; không đổi CSDL |
| 1.3 | Test tự động: `TokenClaims` (đã có ở 0.2), `Roles.AfterLogin` (tách khỏi `Login.razor.cs` để test được) | Web | |
| 1.4 | **Rà soát code của module:** bỏ `AuthenticationService.GetMyAccountAsync` / `MessageFor` / `IsLoggedIn` / phụ thuộc `AppState` và lớp `AuthResult<T>` (gọi API trùng `ApiClient`); tài khoản đang đăng nhập lấy qua `AccountService.GetMeAsync`; sửa chú thích `Roles.Staff` lỗi thời | Web | |

**Kịch bản kiểm thử tay:** đăng nhập đúng / sai / tài khoản bị khóa; nhân viên mở thẳng `/products` → "Không có quyền"; F5 giữ phiên, đóng tab mất phiên; token hết hạn → về `/login` giữ `returnUrl`; tạo nhân viên → đăng nhập được; đặt lại mật khẩu cho nhân viên đang đăng nhập ở máy khác → máy đó bị đăng xuất ở lần gọi kế tiếp; thử tự hạ quyền / hạ quyền Quản lý cuối cùng → bị chặn.

---

## 6. Module 2 — Thực đơn (Món · Danh mục · Topping · Công thức)

**Phạm vi:** web `Pages/Products/*`, `ProductService`, `CategoryService`, `ToppingService`, `Models/Menu.cs`; backend `MenuService`, `Common/Mapping.cs` (`GiaSauGiam`, `DuNguyenLieu`, `coTheBan`), controller món / topping / danh mục / công thức.

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 2.1 | **B9:** API món / topping trả `coCongThuc` cho từng size và từng topping | API | Xong 29/11: `14186f4` |
| 2.2 | Cột trạng thái món / topping hiện nhãn **"Chưa có công thức"** dựa trên 2.1 (hiện web chỉ biết khi mở hộp Công thức) | Web | Xong 29/11: `eff45c6` (nhãn vàng cạnh trạng thái, di chuột xem size) |
| 2.3 | Theo Q1: **món** mới luôn có công thức (2.8); backend chặn thêm món / thêm size không kèm công thức. Món cũ chưa có công thức: nhãn "Chưa có công thức" (2.2). Topping (P1): không bắt buộc; topping chưa có định lượng hiện nhãn "Chưa có định lượng" | API + Web | Xong 29/11: api `cb5bb13`, web `eff45c6` + `0feddec`; theo P4 cả Sửa món cũ cũng bắt buộc |
| 2.4 | **B14:** lưu công thức có nguyên liệu đã ngừng dùng → backend trả 422; web hiện lỗi ngay cạnh dòng (hiện web chỉ cảnh báo) | API + Web | Xong 29/11: api `5d1d20b` (422 `NGUYEN_LIEU_NGUNG_DUNG`), web `0feddec` (viền đỏ + chữ cạnh dòng) |
| 2.5 | Rà các trường hợp **Xóa** bị chặn: danh mục còn món, món / topping đang trong đơn chưa xong, nguyên liệu đang trong công thức → backend chặn đúng, web `DeleteBlockedReason` nói đúng lý do | API + Web | Xong 29/11 (rà, không sửa code): theo P5 giữ như hiện tại — xóa món / topping = Ngừng bán, không chặn; danh mục còn món → khóa nút + 409. Nguyên liệu đang trong công thức → Module 3 (Sổ việc phát sinh) |
| 2.6 | Test tự động: `TrangThaiMon.Of`, validate form giá theo size | Web | Xong 29/11: `99a20fb` (`RecipeRulesTests`, 113 test). Kiểm tra giá theo size vẫn nằm trong trang (`SaveProduct`), không tách |
| 2.7 | **Rà soát code của module:** `Products.razor.cs` (778 dòng, 3 tab chung một lớp) — tách logic từng tab nếu đọc khó; xóa `Utilities/ModelCopy.cs` (không còn nơi nào dùng); backend: kiểm tra mọi `ToDto` có đủ `Include` (thiếu thì giá / tình trạng sai âm thầm) | Web + API | Xong 29/11: `168f244` xóa `ModelCopy`; tách `RecipeEditor` + `RecipeRules`. `Products.razor.cs` (~880 dòng) chưa tách theo tab — các khối đã có tiêu đề rõ, tách thêm nhiều rủi ro hơn lợi. Backend: `ToDto` đủ Include (review xác nhận) |
| 2.8 | **Q1:** form **Thêm món** có phần công thức cho **từng size** đã chọn giá (bắt buộc ≥ 1 dòng nguyên liệu mỗi size, không đủ thì không lưu); form **Sửa món** sửa được công thức từng size. Backend nhận món + giá + công thức trong một lần lưu (một transaction) để không có món "nửa vời" | API + Web | Xong 29/11: api `cb5bb13` (POST/PATCH `mon`, PUT `kich-thuoc` nhận `congThuc`, một lần lưu), web `0feddec` |
| 2.9 | **Q1:** nút **Công thức** chỉ còn **xem**: hiện lần lượt công thức của mọi size của món đang chọn, không có nút thêm / sửa / lưu, **bỏ ô sổ xuống chọn món khác** | Web | Xong 29/11: `0feddec` (món chỉ xem mọi size đang bán; topping vẫn sửa định lượng — P1) |

**Kịch bản kiểm thử tay:** thêm món 3 size + công thức → hộp tạo đơn tại quầy hiện đúng giá; sửa giá → đơn cũ giữ giá cũ; ngừng bán / tạm hết → không đặt được, vẫn hiện trên bảng; món chưa có công thức → có nhãn và xử lý đúng theo Q1; công thức có nguyên liệu ngừng dùng → bị chặn; xóa danh mục còn món → bị chặn, nói rõ lý do.

---

## 7. Module 3 — Kho nguyên liệu

**Phạm vi:** web `Pages/Inventory/Inventory.razor`, `InventoryService`, `Models/Kho.cs`; backend `KhoService`, controller nguyên liệu / lịch sử kho, bảng `NguyenLieu`, `LichSuKho`.

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 3.1 | **B13:** `xuat-huy` kiểm tra tồn rồi mới ghi, không khóa dòng → đổi thành cập nhật có điều kiện `SoLuongTon >= @soLuong`, không đủ → 422 | API | Xong 29/11: `ae6ddde` (thử 4 lệnh xuất cùng lúc: 3 qua, 1 bị 422, tồn không âm) |
| 3.2 | ~~**B3 (phần kho):** chặn tồn âm ở CSDL~~ → **chuyển sang Module 5 (P6)**: `CHECK (SoLuongTon >= 0)` thêm cùng lúc với 5C.4 / 5C.7 (trừ kho lúc bắt đầu pha, thiếu thì báo từng nguyên liệu). Module 3 chỉ giữ: xuất hủy không làm âm (3.1), web báo nguyên liệu đang âm (đã có, `TinhTrangKho.Am`) | API + script SQL | Làm ở Module 5 |
| 3.3 | Sửa / thêm nguyên liệu: backend kiểm tra mức cảnh báo, tồn ban đầu không âm (web đã chặn, backend phải chặn được khi gọi thẳng API) | API | Đã có sẵn (`[Range(0, …)]` trong `NguyenLieuRequest` / `NguyenLieuCapNhatRequest` → 400); thử lại 29/11 bằng gọi thẳng API |
| 3.4 | Đối soát: script SQL so `SoLuongTon` với tổng `LichSuKho` từng nguyên liệu (phải khớp) → đưa vào kịch bản khói | Web (script kiểm thử) | Xong 29/11: `bb118d6` (`doi-soat-kho.sql`, KHỚP sau 30 đơn mẫu) |
| 3.5 | Test tự động: `TinhTrangKho.Of`, `CanNhap`, validate form nhập / xuất | Web | Test `TinhTrangKho.Of` / `CanNhap` / `Am` đã có; thêm `SoGonTests` (ô số hiện gọn). Kiểm tra form nhập / xuất nằm trong trang; xuất quá tồn do backend chặn (422) |
| 3.6 | **Rà soát code của module:** `Inventory.razor` (1.159 dòng, nguyên liệu + lịch sử + hộp nhập/xuất trong một file) → tách ra `.razor.cs` / component nếu khó đọc; xem `KhoService` phần dự báo cạn kho có ai dùng không | Web + API | Xong 29/11: `2664cc3` tách code sang `Inventory.razor.cs`. Dự báo cạn kho của `KhoService` (`tieuHaoTrungBinhNgay`, `soNgayConLai`) web không dùng nhưng là hợp đồng API → giữ |
| 3.7 | **P7:** không cho **ngừng sử dụng** (Sửa → Ngừng sử dụng, hoặc Xóa) nguyên liệu còn nằm trong công thức của món-size đang bán / topping chưa ngừng bán; câu báo liệt kê món – size / topping để sửa công thức trước | API + Web | Xong 29/11: `36458fe` (+ hàm kiểm tra trong `ae6ddde`), câu báo gom size theo món. Kèm **P8**: chặn mở bán lại món / topping còn nguyên liệu ngừng dùng |
| 3.8 | Dữ liệu mẫu: đơn vị "mieng" → "miếng"; nguyên liệu mẫu ghi dòng lịch sử "Tồn kho ban đầu" như khi thêm qua API (để đối soát 3.4 khớp) | API (`SeedData`) | Xong 29/11: `c1e44f7` |

**Kịch bản kiểm thử tay:** nhập 1000 → tồn +1000, có dòng lịch sử; xuất hủy quá tồn → bị chặn (kể cả 2 máy bấm cùng lúc); tồn dưới mức cảnh báo → nhãn "Sắp hết"; ngừng dùng → vẫn hiện, không chọn được trong công thức mới; **đối soát SQL khớp 100%**.

---

## 8. Module 4 — Khuyến mãi

**Phạm vi:** web `Pages/Promotions/Promotions.razor`, `PromotionService`, `Models/KhuyenMai.cs`; backend controller khuyến mãi, `Mapping.GiaSauGiam`.

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 4.1 | Theo Q2: **bỏ giờ vàng** — web bỏ 2 ô giờ trong form, cột Giờ vàng, `OutsideGoldenHours`, ghi chú "Ngoài giờ vàng lúc này"; backend bỏ kiểm tra / áp khung giờ trong `GiaSauGiam`, không nhận `gioBatDau` / `gioKetThuc` nữa (cập nhật `openapi.yaml`); theo P11 script vá **xóa** các khuyến mãi theo giờ (cột giờ giữ lại, luôn NULL) | API + Web + script SQL | Xong 29/11: api `12ab092`, web `f33384b`; script `BoGioVang_20261129.sql` xóa khuyến mãi theo giờ (P11) + chuẩn hóa ngày 00:00 → 23:59:59 (P12, `cd2b428`). Tablet đọc 2 trường giờ dạng có thể null → không lỗi |
| 4.2 | Theo Q2: **1 ngày tối đa 1 khuyến mãi** — backend chặn khoảng ngày chồng lên khuyến mãi khác (409, câu nói rõ trùng với mã nào); web hiện lỗi ngay ở ô ngày | API + Web | Xong 29/11: api `c55a366` (409 `KHUYEN_MAI_TRUNG_NGAY`, `details` = khuyến mãi trùng) + `cd2b428` (P12: sửa không đổi ngày thì không kiểm trùng), web `7e47cb3` (lỗi dưới ô ngày, focus về ô lỗi) |
| 4.3 | Backend kiểm tra hợp lệ giống web: mã trùng, % ngoài 0,01–100, ngày kết thúc trước ngày bắt đầu | API | Đã có sẵn từ trước (`[Range(0.01,100)]`, mẫu mã, mã trùng không phân biệt hoa thường → 409, ngày ngược → 400); thử lại 29/11 bằng gọi thẳng API. Câu mã trùng đổi sang tiếng Việt (`cd2b428`) |
| 4.4 | Xóa khuyến mãi đang áp dụng: câu hỏi xác nhận nói rõ các món về giá gốc ngay | Web | Xong 29/11: `2c8f49a` (khuyến mãi đang áp dụng → khung cảnh báo vàng: n món về giá gốc ngay, đơn đã đặt giữ giá) |
| 4.5 | Test tự động: `TrangThaiKhuyenMai.Of`, `KhuyenMaiForm.Validate` (ngày kết thúc trước ngày bắt đầu) | Web | Xong 29/11: `b2d35e5` (`KhuyenMaiTests`, 132 test) |
| 4.6 | **Rà soát code của module:** logic "đang áp dụng" có ở cả web (`TrangThaiKhuyenMai`) lẫn backend (`DangApDung`) → web dùng `dangApDung` của backend làm chuẩn nếu được, tránh 2 nơi tính lệch nhau | Web + API | Xong 29/11: `a3d9d8b` — "Đang áp dụng" lấy đúng `dangApDung` của backend; ô % trong form Sửa hiện gọn (`SoGon`). Đã đọc lại toàn bộ file của module (review: 0 lỗi nghiêm trọng) |
| 4.7 | **P2 (b):** bảng nối `KhuyenMai_Mon (MaKhuyenMai, MaTenMon)` thay cột `TenMon.MaKhuyenMai` để một món nằm được trong nhiều khuyến mãi khác ngày; giá sau giảm lấy khuyến mãi **đang áp dụng hôm nay** của món (luôn ≤ 1 nhờ 4.2); script vá chuyển liên kết cũ sang bảng nối rồi bỏ cột cũ; `MonDto.khuyenMai` giữ nguyên dạng (khuyến mãi đang áp dụng) để tablet không phải sửa; form khuyến mãi bỏ nhãn "đang thuộc khuyến mãi khác" | API + script SQL + Web | Xong 29/11: api `1f71285` (bảng nối + script `KhuyenMaiMon_20261129.sql`; P9 bỏ `maKhuyenMai` của món; P10 thêm `maTenMons`), web `92967ad` |
| 4.8 | **P11 (chủ quán 29/11):** ô **Món áp dụng** trong form Thêm / Sửa khuyến mãi đang dàn hàng lưới, rối mắt, dễ tích nhầm → đổi sang **dạng danh sách** một cột, nhóm theo danh mục, mỗi dòng: ô tích + tên món + giá, bấm cả dòng, dòng đã chọn có nền nhấn, đầu khung ghi số món đã chọn | Web | Xong 29/11: `5e2e44c` (danh sách nhóm theo danh mục, có giá, điện thoại chỉ một thanh cuộn; bảng không cuộn ngang ở 768px) |

**Kịch bản kiểm thử tay:** KM 20% món A hôm nay → đặt đơn A đúng 80% (cả giờ nào trong ngày); KM hết hạn → giá gốc; tạo KM thứ hai trùng ngày → bị chặn; đơn đặt trước khi sửa KM giữ giá cũ; gọi thẳng API với dữ liệu sai → 400.

---

## 9. Module 5 — Đơn hàng (lớn nhất, chia 4 bước)

**Phạm vi:** web `Pages/Orders/*`, `OrderService`, `Models/DonHang.cs`, `wwwroot/js/app.js` (in); backend `DonHangService`, `DonHangController`, `sp_ThanhToanVaTruKho`, bảng `DonHang`, `ChiTietDonHang`.

Làm **đúng thứ tự 5A → 5D**.

### 5A. Khóa hành vi hiện tại (chưa sửa gì)

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 5A.1 | Viết đầy đủ kịch bản kiểm thử tay trang Đơn hàng (mọi nút, mọi trạng thái, 2 vai trò) — lưới an toàn cho 5B | Web | Xong 30/11: `docs/kiem-thu/kich-ban-don-hang.md` (DH-01…DH-114, cột "Đổi ở" gắn việc 5C; ghi cả lỗi tranh chấp đã biết). Đã chạy đủ mục 2–11 ngày 30/11 (mốc trước 5B, xem Nhật ký chạy): khớp, 3 lỗi giao diện có sẵn ghi ⚠ (Sổ việc phát sinh) |
| 5A.2 | Test tự động phần logic tách được: số nhận món (1–50), bước phục vụ hợp lệ, `PhuongThucThanhToans.DaChot` / `Summary`, chuỗi lọc thời gian | Web | Xong 30/11: `DonHangTests` (+19 test, tổng 151) — tách `SoNhanMons.KiemTra`; `DaChot` / `Summary` / `DatePresets` đã có test từ trước. Bước phục vụ hợp lệ: web không tự tính (nút theo bước hiện tại), luật nằm ở backend → kịch bản DH-API-03/04 |

### 5B. Dọn và tách trang (không đổi hành vi)

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 5B.1 | **Xóa code chết:** `servingSupported`, `ProposedApiError` và mọi nhánh "Máy chủ chưa hỗ trợ…" (backend đã có đủ route từ 18/11/2026); `TrangThaiDon.Color` (không còn ai gọi) | Web | Xong 30/11: `cc93cad` |
| 5B.2 | Tách `Orders.razor` (2.626 dòng) thành component: danh sách + bộ lọc, khung chi tiết, khối số nhận món / phục vụ, khối thanh toán, hộp tạo / sửa đơn, hộp hủy, hóa đơn in, banner đơn mới / đơn treo. Mỗi component một việc, tham số rõ ràng | Web (skill `dotnet-blazor:plan-ui-change`) | Xong 30/11: `6f65ca0` — 15 file trong `Pages/Orders/` (trang + `OrderFilters`, `OrderFilterBar`, `OrderTable`, `NewOrderBanner`, `StaleOrdersBanner`, `OrderSummary`, `ServingPanel`, `PaymentBox`, `OrderFormModal`, `CancelOrderModal`, `OrderReceipt`, `ActionResult`), `Utilities/ElementFocus`. Review: sửa lỗi khối con tự hủy request khi đóng chi tiết (dùng token của trang) |
| 5B.3 | Chạy lại **toàn bộ** kịch bản 5A → phải giống hệt trước khi tách | Web | Xong 30/11: mục 2–9, 11 giống hệt mốc (kể cả 3 lỗi ⚠ có sẵn); 1 khác biệt nhỏ đã chấp nhận — xem Nhật ký chạy của kịch bản |

> Dọn + tách trước rồi mới sửa nghiệp vụ: sửa trong file 2.600 dòng là nguyên nhân chính của lỗi dây chuyền.

### 5C. Sửa nghiệp vụ

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 5C.1 | **Thu tiền 2 lần:** `sp_ThanhToanVaTruKho` dùng `UPDATE … WHERE TrangThaiThanhToan='PENDING'` + kiểm tra `@@ROWCOUNT`; truyền hình thức thanh toán vào SP (không lưu trước khi gọi SP) | API + script SQL | Hiện có thể trừ kho 2 lần / ghi đè hình thức · **Xong 30/11:** api `0961bfd`: `UPDATE … WHERE PENDING` + `@@ROWCOUNT`, hình thức truyền vào thủ tục; script `ThuTienMotLan_20261130.sql`. Thử 10 cặp thu song song: mỗi đơn 1×200 + 1×409, kho trừ 1 lần |
| 5C.2 | **B4:** `Huy()` và các thao tác đổi đơn cập nhật **có điều kiện** theo trạng thái đã đọc (như `SuaMon` đang làm); 0 dòng → 409 | API | Không thêm cột mới nếu cập nhật có điều kiện là đủ · **Xong 30/11:** api `8dfbe8f`: `Huy` và `DoiPhuongThuc` (tablet) cập nhật có điều kiện, 0 dòng → 409 "Đơn vừa được cập nhật ở máy khác". Không thêm cột |
| 5C.3 | Web xử lý 409 **một chỗ duy nhất**: tải lại đơn, báo "Đơn vừa được thay đổi ở máy khác" (hiện mỗi thao tác tự xử lý riêng) | Web | **Xong 30/11:** web `f2006dd`: `Orders.OnConflict` — đóng hộp đang mở, báo "Đơn #N vừa được thay đổi ở máy khác…", tải lại; 409 số nhận món đang dùng vẫn báo cạnh ô |
| 5C.4 | **B1 / Q3:** trừ kho khi đơn chuyển sang **Đang chuẩn bị** (gọi thủ tục trừ kho trong `DoiTrangThaiPhucVu`); `sp_ThanhToanVaTruKho` chỉ còn đổi trạng thái thanh toán, không trừ kho; không trừ 2 lần | API + script SQL | **Xong 30/11:** api `007d620`, web `066b361`: `sp_BatDauPhaVaTruKho` (đổi trạng thái + trừ kho một transaction), `sp_ThanhToan` không trừ kho (thay `sp_ThanhToanVaTruKho`); P13 trừ bù một lần trong `TruKhoLucPha_20261130.sql`; P15 chỉ sửa đơn Chờ phục vụ |
| 5C.5 | **B2 / Q4:** hủy đơn đã bị trừ kho mà chưa pha (chỉ còn đơn trừ theo luật cũ) → trả lại kho, ghi `LichSuKho` (dùng loại giao dịch đang có hoặc thêm một giá trị loại, không thêm bảng) | API + Web (`LoaiGiaoDichKho`) | **Xong 30/11:** api `793e353`, web `5e1fae6`: hủy đơn Chờ phục vụ đã bị trừ (luật cũ) → trả kho, loại `HoanKhoHuyDon` (P14), lọc được ở Lịch sử kho |
| 5C.6 | Hộp **Hủy đơn**: viết lại câu ảnh hưởng kho theo luật mới (bỏ câu "gợi ý nhập lại / xuất hủy" nếu hệ thống đã tự làm) | Web | **Xong 30/11:** web `1830aac` |
| 5C.7 | **B3 (phần đơn):** bấm Đang chuẩn bị mà thiếu nguyên liệu → 422 `HET_NGUYEN_LIEU`, không đổi trạng thái, không tồn âm; web hiện danh sách thiếu (đã có khung hiển thị) | API + Web | · **Kèm việc chuyển từ 3.2 (P6):** thêm `CHECK (SoLuongTon >= 0)` cho `NguyenLieu` + script vá (trước khi thêm, báo các dòng đang âm để nhập kho bù) · **Xong 30/11:** cùng 5C.4: trừ có điều kiện trong thủ tục (lỗi 50001 → 422 kèm từng nguyên liệu thiếu, web hiện danh sách ở khối phục vụ); `CK_NguyenLieu_SoLuongTon` — script vá liệt kê dòng âm và chỉ thêm khi không còn dòng âm. Thử 2 đơn tranh nhau tồn vừa đủ 1 đơn: 1×200 + 1×422, tồn về 0 |
| 5C.8 | **Q5:** chưa thu tiền thì **không** cho bấm Đã phục vụ (backend 409, web khóa nút + nói lý do, thay hộp hỏi lại hiện tại); đơn **Đã phục vụ không hủy được** (backend 409, web khóa nút Hủy đơn) | API + Web | **Xong 30/11:** api `57eb490`, web `4b05b2d`: bỏ hộp "Vẫn xác nhận đã phục vụ"; nút khóa + dòng lý do; Hủy đơn khóa với đơn đã phục vụ |
| 5C.9 | **Q6 / P3:** thêm hộp xác nhận trước khi ghi thu tiền — tiền mặt: "Xác nhận đã thu X đ tiền mặt?"; chuyển khoản: "Đã kiểm tra tài khoản nhận được X đ?". Nhân viên xác nhận cả hai hình thức (không tự động qua ngân hàng) | Web | **Xong 30/11:** web `498b8d0` |
| 5C.10 | Đơn không chọn hình thức thanh toán → backend lưu `null` thay vì tự điền `CASH` (hiện không phân biệt được "khách chọn tiền mặt" với "chưa chọn") | API + script SQL | Web đã xử lý hiển thị · **Xong 30/11:** api `f1541b3`, web `d074eb0`: cột cho phép NULL (script `HinhThucChuaChon_20261130.sql`, dữ liệu cũ giữ nguyên); khối thu tiền gợi ý tiền mặt khi chưa chọn. Tablet đọc trường dạng có thể null → không ảnh hưởng |
| 5C.11 | **B12:** lỗi SQL thô không được lộ qua 409 — chỉ dùng câu của `RAISERROR`, lỗi khác trả câu cố định | API | **Xong 30/11:** api `99f5f17`: thủ tục `THROW` (giữ số lỗi), API chỉ trả câu của lỗi 50000 / 50001, lỗi khác → 500 "Lỗi hệ thống" |
| 5C.12 | **Rà soát code của module:** `DonHangService` (đặt món, sửa, thu, hủy dùng chung đoạn kiểm tra trạng thái → gom một hàm); mỗi component mới ở 5B có tên / tham số rõ; không còn code chết | Web + API | **Xong 30/11:** api `8d183e1` (câu 409 "Chờ phục vụ"), web `756274b` (sửa ⚠ DH-42 focus dòng sau chuyển trang, ⚠ DH-50 ô số giữ con trỏ); review toàn module — xem ghi chú review |
| 5C.13 | **P3:** thiết kế lại khối thanh toán của khung chi tiết đơn: ô chọn hình thức + nút xác nhận rõ ràng, màu nhấn không nhòe, không lẫn với nền khung chi tiết; rà lại các nút xanh đậm khác của trang Đơn hàng cho cân đối với bảng màu (`app.css` token). Gọi skill `ui-ux-pro-max` trước khi sửa, `ui-ux-reviewer` sau khi sửa | Web | Chỉ sửa giao diện nút đang có · **Xong 30/11:** web `499c887` (skill `ui-ux-pro-max`): khối thu tiền thành thẻ viền hổ phách, lựa chọn đang chọn nền nâu đậm chữ trắng, biểu tượng ngân hàng cho chuyển khoản; nút Bắt đầu chuẩn bị / Đã phục vụ nền nhạt, chỉ nút thu tiền đặc |

### 5D. Kiểm thử thực tế

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 5D.1 | In thử hóa đơn trên **máy in nhiệt thật** của quán (K80/K58), chỉnh `Receipt:PaperWidthMm` | Web + Chủ quán | **BỎ 04/12** (chủ quán: không phát triển phần in ra máy in; nút "In hóa đơn" chỉ hiện hóa đơn trong hộp xem). Trước đó HOÃN 01/12 (chưa có máy in). Bố cục phiếu đã kiểm bằng `buildReceiptFrame` K80 + K58 (5D.2). Khi có máy in: in thử, chỉnh `Receipt:PaperWidthMm` |
| 5D.2 | Kiểm thử dòng ghi chú món trên phiếu (chưa từng thử với dữ liệu thật) | Web | **Xong 01/12:** dữ liệu thật của tablet là "Đá x%, đường y%" (tự sinh, không có ô nhập tự do); web nhập bằng ô một dòng ≤ 255 ký tự. Thử 2 đơn (ngắn, 255 ký tự, chuỗi gõ liền, ký tự HTML / `<script>`, xuống dòng, chỉ dấu cách, emoji, món có topping) trên phiếu K80 + K58: thứ tự món → topping → ghi chú đúng, tự xuống dòng, không tràn, ký tự HTML in đúng chữ, ghi chú rỗng không in. Sửa (CSS): chuỗi gõ liền làm tràn khung chi tiết và đẩy cột ra ngoài hộp Sửa đơn; kèm lỗi có sẵn ui-ux-reviewer tìm ra — nhãn ẩn "Bỏ món" làm cả hộp Sửa đơn cuộn ngang ở 375px. Ghi chú có xuống dòng hiện thành một dòng → Sổ việc phát sinh |
| 5D.3 | **Tranh chấp:** 2 trình duyệt cùng thu tiền / cùng hủy / thu + hủy cùng lúc / cùng gán một số nhận món → chỉ một thao tác thắng, máy kia nhận 409 rõ ràng, kho chỉ trừ 1 lần | Web | **Xong 01/12:** script `tests/du-lieu-mau/thu-dong-thoi.ps1` gửi hai yêu cầu cùng lúc, 8 ca (thu+thu, hủy+hủy, thu+hủy, cùng số, pha+pha, hủy+pha, sửa+pha, sửa+thu) × 10 vòng, chạy 5 lượt (2 lượt với bản sau review): mọi cặp đúng 1×200 + 1×409, hình thức không bị ghi đè, kho trừ đúng 1 lần theo món cuối. Giao diện (máy kia = gọi API): thu tiền, hủy đơn → dòng đỏ "…thay đổi ở máy khác…" + tải lại; cùng số → lỗi dưới ô số |
| 5D.4 | Giờ đông: tạo ~30 đơn liên tiếp khi nguyên liệu gần hết → không tồn âm | Web | **Xong 01/12:** cùng script — Cà phê hạt đủ 10,5 ly, tạo 30 đơn cùng lúc (201×30), bắt đầu pha 30 đơn cùng lúc → 200×10 + 422 `HET_NGUYEN_LIEU`×20, tồn còn 10 g (không âm), đặt thêm → 422; thu + phục vụ 10 đơn, hủy 20 đơn; đối soát kho KHỚP |

**DoD riêng Module 5:** ngoài 1.7, **đối soát SQL kho (3.4) khớp 100%** sau toàn bộ 5D; bảng dưới cho đúng kết quả mọi trường hợp.

| Trạng thái đơn khi hủy | Kho | Tiền |
|---|---|---|
| Chưa thu · Chờ | không đổi | không thu |
| Chưa thu · Đang chuẩn bị | đã trừ lúc bắt đầu pha (Q3) — không trả | không thu |
| Đã thu · Chờ | chưa trừ (Q3); đơn trừ theo luật cũ thì trả lại (Q4) | đánh dấu hoàn tiền |
| Đã thu · Đang chuẩn bị | đã tiêu hao — không trả | đánh dấu hoàn tiền |
| Đã phục vụ (luôn đã thu theo Q5) | **không hủy được** (Q5) | — |

---

## 10. Module 6 — Tổng quan & Báo cáo

**Phạm vi:** web `Pages/Dashboard/*`, `DashboardService`, `ReportExporter`, `Utilities/XlsxWriter.cs`, `Models/BaoCao.cs`; backend `BaoCaoController`.

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 6.1 | **B5 / Q7:** `bao-cao/doanh-thu` giữ doanh thu gốc ở ngày thu, tiền hoàn tính ở **ngày hoàn**; `soDonHuy` và `soDonHoanTien` cùng một mốc thời gian | API | **Xong 01/12** (P16–P18): "đơn đã thu" = có giờ thu tiền (kể cả đơn sau đó hoàn) cho doanh thu, món / topping bán chạy, giờ cao điểm; thêm `tienHoan` (theo giờ hoàn), `doanhThu` = đã thu − hoàn; `soDonHuy` giữ giờ tạo (P18). Thử: đơn thu hôm qua hoàn hôm nay → hôm qua không đổi, hôm nay trừ đúng, gộp 2 ngày khớp SQL |
| 6.2 | Thẻ "Doanh thu thuần" và sheet "Tổng hợp" của file Excel tính theo 6.1 (hiện số của ngày cũ tự giảm khi có hoàn tiền về sau) | Web | **Xong 01/12:** thẻ ghi "Đã thu — Tiền mặt · Chuyển khoản" + dòng "Đã hoàn tiền: −X (n đơn)"; biểu đồ ghi "Tiền đã thu, chưa trừ hoàn tiền" khi có hoàn; Excel Tổng hợp: Tổng tiền đã thu / Trừ: tiền hoàn / Doanh thu thuần (công thức), cột theo mốc "Tiền đã thu", tỷ trọng món trên tiền đã thu; nhãn đơn chờ / hủy "tạo trong kỳ" |
| 6.3 | ~~B7 / Q8: gom giờ cao điểm theo giờ đặt~~ — **không làm**: chủ quán giữ giờ thu tiền (Q8) | — | |
| 6.4 | Đối soát: script SQL tính doanh thu / số đơn / top món của một ngày mẫu → so với web và file Excel, khớp từng đồng → đưa vào kịch bản khói | Web (script kiểm thử) | **Xong 01/12:** `tests/du-lieu-mau/doi-soat-bao-cao.sql` (-v Ngay=…): đã thu / hoàn / thuần, số đơn, theo hình thức, món, topping + kiểm tra chéo; ngày 01/12 trên CSDL kiểm thử khớp từng đồng với API, thẻ Tổng quan và file Excel; đã thêm vào `kich-ban-khoi.md` |
| 6.5 | Test tự động: `ReportExporter.Build` (đủ 4 sheet, tổng khớp dữ liệu vào), `XlsxWriter` | Web | **Xong 01/12:** `ReportExporterTests` (+7 test, tổng 162): 4 trang đúng thứ tự (giờ / ngày / tháng), Tổng hợp đã thu − hoàn = thuần (công thức + giá trị), dòng Tổng theo mốc, tổng món + tỷ trọng trên tiền đã thu, topping rỗng. `XlsxWriter` đã có test từ 0.2 |
| 6.6 | **Rà soát code của module:** bỏ nhánh "máy chủ chưa hỗ trợ báo cáo topping" (`Dashboard.razor.cs`, `ReportExporter`, `Models/BaoCao.cs` — backend đã có route); `Dashboard.razor.cs` (539 dòng) tách phần dựng biểu đồ nếu khó đọc | Web | **Xong 01/12:** bỏ `BestToppingsOrNull`, `MonBanChay.DoanhThuGomTopping` (dự phòng backend cũ), câu "Máy chủ chưa hỗ trợ"; sửa CSS `0.15s var(--ease)` (trễ 150 ms ngoài ý muốn, sổ 29/11; mờ dần biểu đồ nay 150 ms). **Không tách** biểu đồ khỏi `Dashboard.razor.cs` (~520 dòng, đã chia vùng rõ; tách phải truyền `ElementReference[]` + phím mũi tên qua component, rủi ro hơn lợi) — review đồng ý |

**Kịch bản kiểm thử tay:** đơn thu hôm qua, hoàn tiền hôm nay → báo cáo hôm qua **không đổi**, hôm nay có tiền hoàn; các mốc lọc (Hôm nay / 24 giờ / 7 / 30 ngày / tự chọn) khớp đối soát SQL; file Excel mở được, tổng khớp trang web.

---

## 11. Module 7 — Hồi quy toàn hệ thống & bàn giao

**Mở 01/12/2026.** Danh sách việc (chốt lúc mở, từ Sổ việc phát sinh mục 13 + P19–P22):

| Mã | Việc | Phía | Ghi chú |
|---|---|---|---|
| 7.1 | **Kho (giao diện):** hộp Xóa sau 409 vẫn bấm được Xóa; sau lỗi 422 của phiếu nhập / xuất focus rơi ra ngoài hộp (Escape không đóng); cột Ghi chú Lịch sử kho dài làm bảng cuộn ngang xa | Web | **Xong 01/12:** `5eb1151` — nút Xóa khóa khi 409 (lỗi mạng vẫn bấm lại được); `Modal` đưa focus về hộp khi hết `Busy` mà focus đã rơi ra ngoài (`appHelpers.focusIfOutside`, mọi trang hưởng); ghi chú xuống dòng, nhãn loại xuống dòng ở ≤650px — không cuộn ngang 375 / 768 / 1366. Không chặn xuất quá tồn phía web: backend 422 câu rõ ràng |
| 7.2 | **Khuyến mãi:** backend chuẩn hóa giờ 00:00 / 23:59:59 khi lưu (P22); mã khuyến mãi dài ngắt dòng xấu ở 375px | API + Web | **Xong 01/12:** api `d784d6f` (ngày kèm múi giờ đổi về giờ Việt Nam rồi lấy ngày — `GioViet.TuClient`; ngày ngược / ngoài khoảng → 400 câu tiếng Việt; thử: 09:30 → 00:00–23:59:59, cùng ngày khác giờ → 409), web `fe67dc1` (`<wbr>` sau `_` / `-`) |
| 7.3 | **Đơn hàng:** bỏ khung "Cảnh báo kho" sau thu tiền (P19); lý do khóa nút Sửa / Hủy chỉ có trong `title` → hiện được trên điện thoại / bàn phím; dòng kết quả của đơn trước còn hiện khi xem đơn khác (≤ 1000px); ô bước "1. Chờ phục vụ" trông như nút; 1366×768 phải cuộn trong khung mới thấy nút thu tiền | Web | **Xong 01/12:** `71b862d` (bỏ khung cảnh báo kho — API giữ `canhBaoKho`; `ActionBlockedReason` dòng chữ dưới nhóm nút + `aria-describedby`; dòng kết quả gắn mã đơn `alertOrderId`; thanh bước thành vạch màu). Nút thu tiền ở 1366×768: người dùng chọn **giữ vị trí** (phương án C, chỉ bớt khoảng trống thừa) + **đổi màu** nút thu tiền cam → xanh lá đặc `--action-success` (cam chói, trùng nghĩa "đơn mới") + **phân tích luồng nút** (bảng trạng thái thanh toán × phục vụ, thử thật 15 đơn, không thấy sai luật) → `6ada9bc`, `docs/huong-dan/03-don-hang.md` mục 3.1a; dòng hướng dẫn thứ tự dưới khối phục vụ của đơn chưa thu. P20: không thêm `trangThaiMongDoi` |
| 7.4 | **Thực đơn:** hộp công thức (`RecipeEditor`, nhãn ẩn "Xóa dòng" `.sr-only`) có thể làm cuộn ngang ở 375px — kiểm và sửa như 5D.2 (`position: relative` cho vùng cuộn) | Web | **Xong 01/12:** `3fa5dcc` — ở 375px không lỗi (tiêu đề bảng ẩn ≤480px), lỗi thật ở 481–700px (560px: lớp nền 620/530); sau sửa lớp nền không cuộn ở 375 / 560 / 768, bảng rộng chỉ cuộn trong vùng của nó |
| 7.5 | **Tổng quan:** chuyển `AxisScale` / `Compact` sang `Utilities/` + test biên (999.950 đ, bước 2,5) | Web | **Xong 01/12:** `6eb565a` — `Utilities/AxisScale` (`For`, `Compact`, `Label`), `AxisScaleTests` (+21 test, tổng 183) |
| 7.6 | Sửa `.claude/agents/code-reviewer.md` thêm `LoaiGiaoDichKho.HoanKhoHuyDon` (P21) | Web | **Xong 01/12:** `4819b76` |
| 7.7 | **Hồi quy:** chạy toàn bộ kịch bản tay Module 1–6 trên dữ liệu mẫu sạch, 3 khổ màn hình, 2 vai trò; kịch bản khói; `thu-dong-thoi.ps1`; đối soát kho + `doi-soat-bao-cao.sql` khớp 100% | Web | **Xong 01/12:** CSDL kiểm thử tạo lại + 30 đơn mẫu (đúng 8 nhóm); `thu-dong-thoi.ps1` 10 vòng: 25/25 ĐẠT (tranh chấp 8 ca, giờ đông 10×200 + 20×422, không tồn âm); đối soát kho KHỚP; `doi-soat-bao-cao.sql` ngày 01/12 = API `bao-cao/doanh-thu` từng đồng (đã thu 1.750.800, hoàn 77.000, thuần 1.673.800, 54 đơn); Nhân viên gọi API quản lý → 403. Giao diện (agent theo `ui-ux-reviewer` + kịch bản khói, 375 / 768 / 1366, 2 vai trò): 22/22 bước đạt, console không lỗi runtime; mục nên sửa (đóng hộp thì focus rơi về `<body>`) đã sửa — `Modal` trả focus về nút đã mở hộp; bảng công thức xếp 2 hàng tới 700px |
| 7.8 | **Bàn giao:** cập nhật `docs/huong-dan/*` (Kho, Khuyến mãi, Tài khoản còn thiếu / lỗi thời; 01, 02, 04 rà lại), `de-xuat-api-nghiep-vu-kho-bao-cao.md` (đánh dấu B1–B14 đã làm), rà mọi commit của đợt đúng mẫu 1.6; PR `web-admin` → `main` | Web | **Xong 01/12:** viết mới `05-kho.md`, `06-khuyen-mai.md`, `07-tai-khoan.md`; sửa chỗ lỗi thời ở 02, 03, mục lục (01, 04 rà lại — không có gì sai); bảng trạng thái B1–B14 (11 đã làm, B7 / B10 / B11 không làm); `CLAUDE.md` web. Rà 115 commit: không tiêu đề mơ hồ, 99 tiêu đề dài > 72 ký tự + 1 tiền tố `sua-loi` (ghi Sổ, không viết lại lịch sử) |

Không làm (đã quyết): ghi chú món có xuống dòng (chỉ gặp khi gọi thẳng API — sổ 01/12); khóa CSDL chống khuyến mãi trùng ngày song song (P22); `trangThaiMongDoi` (P20).

### Phạm vi hồi quy (từ kế hoạch gốc)

- Chạy **toàn bộ** kịch bản tay của Module 1–6 trên dữ liệu mẫu sạch, 3 khổ màn hình, 2 vai trò.
- Đối soát SQL kho + báo cáo khớp 100%.
- Build sạch cả web và backend; rà lại toàn bộ commit của đợt có đúng mẫu 1.6.
- Cập nhật `docs/huong-dan/*` theo luật nghiệp vụ mới; cập nhật `de-xuat-api-nghiep-vu-kho-bao-cao.md` (mục nào đã sửa).

### Kịch bản khói (chạy sau mỗi module, ~10 phút)

Bản chạy được (kèm cách tạo CSDL kiểm thử và 30 đơn mẫu): **`docs/kiem-thu/kich-ban-khoi.md`**. Tóm tắt:

1. Đăng nhập Quản lý → đủ 6 mục menu; Nhân viên → Đơn hàng + Món (chỉ xem, có nút Công thức).
2. Thêm 1 món có công thức → hiện trong hộp tạo đơn tại quầy, đúng giá (kể cả khuyến mãi).
3. Tạo đơn → gán số nhận món → Đang chuẩn bị → Thu tiền mặt → Đã phục vụ → xem trước hóa đơn (thu tiền trước khi phục vụ — luật Q5).
4. Tạo đơn thứ 2 → hủy kèm lý do.
5. Kho: nguyên liệu của món bước 2 giảm đúng định mức; đối soát SQL kho khớp.
6. Tổng quan "Hôm nay": doanh thu = tổng đơn bước 3; xuất Excel mở được.
7. Console trình duyệt không lỗi; `dotnet build` 2 phía sạch.

---

## 12. Ngoài phạm vi đợt này (chức năng MỚI — chỉ làm khi chủ quán yêu cầu)

Các ý tưởng dưới đây từng được nêu nhưng là **thêm chức năng mới**, nên **không làm** trong đợt sửa lỗi này:

| Ý tưởng | Lý do loại |
|---|---|
| Đồng bộ thời gian thực SignalR (`ke-hoach-dong-bo-thoi-gian-thuc.md` giai đoạn 1–3) | Cơ chế mới; tự làm mới 3 giây đang chạy đúng |
| Tự xác nhận chuyển khoản QR qua webhook ngân hàng | Tích hợp dịch vụ mới |
| Kiểm kê kho (nhập số đếm thực tế, tự ghi chênh lệch) | Chức năng + API mới; tồn sai hiện chỉnh bằng nhập kho / xuất hủy đang có |
| Chấm đếm nguyên liệu sắp hết trên menu | Thành phần giao diện mới |
| Tab quản lý Kích thước ly (S/M/L) | Màn hình mới; kích thước có sẵn trong CSDL |
| Chủ quán tự đổi mật khẩu của mình trên web | Màn hình đã bỏ theo quyết định 18/11/2026 |
| Giới hạn số lần đăng nhập sai / số lần `POST don-hang` (B11) | Cơ chế bảo mật mới |
| Hoàn tác "Đã phục vụ" / hoàn tác Thu tiền | Luồng mới (đi lùi trạng thái) |
| Tự hủy đơn treo sau N giờ / chốt cuối ngày (B10) | Cơ chế mới; banner đơn treo + Hủy đơn đang có |
| Báo cáo theo hình thức thanh toán; xem trước giá sau giảm; giá gốc gạch ngang trên hóa đơn | Báo cáo / hiển thị mới |
| Xem trước ảnh món | Thành phần giao diện mới |

---

## 13. Sổ việc phát sinh

Ghi mọi lỗi / ý tưởng **ngoài phạm vi module đang làm**. Chỉ xử lý khi tới module tương ứng, ở Module 7, hoặc khi chủ quán yêu cầu (nếu là chức năng mới).

| Ngày | Phát hiện khi làm | Thuộc module | Mô tả | Loại (sửa lỗi / chức năng mới / luồng mới) | Mức (chặn / thường) | Câu hỏi đã đặt → trả lời | Xử lý |
|---|---|---|---|---|---|---|---|
| 28/11/2026 | 0.1 | Đơn hàng | 5 commit "cap nhat" (82e2e34, 3969bf5, 2afbdc4, 63393eb, e1a87d7) push thẳng lên `main`, không qua PR: sửa hóa đơn in trong `Orders.razor` bằng `style="..."` viết trong thẻ (trái quy tắc dùng `app.css`), đánh số dòng món, `@inject AppState` không dùng; bỏ `UQ_CongThuc_Topping` trong `QuanCaPheDB.sql`; thêm `03-Web-Admin/package-lock.json` rỗng | Sửa lỗi / giao diện | Thường (xung đột với phần hóa đơn của web-admin) | Gộp, lấy cách đánh số món và giãn dòng nhưng chuyển vào CSS in (`app.js`), bỏ `@inject AppState` và `package-lock.json`; ràng buộc công thức sửa đủ ở Module 2 | Đã gộp (commit gộp main 28/11) |
| 28/11/2026 | Kịch bản khói | Kho / dữ liệu mẫu backend | `Data/SeedData.cs` ghi đơn vị nguyên liệu không dấu ("mieng") — hiện trong cảnh báo kho "Bánh tiramisu chỉ còn 3 mieng" | Sửa lỗi (dữ liệu mẫu) | Thường | — | Việc 3.8 |
| 28/11/2026 | 1.2 | Tài khoản | Sau 1.2, chủ quán tự đặt lại mật khẩu của chính mình ở trang Tài khoản thì phiên hiện tại hết hiệu lực ngay, lần gọi API kế tiếp bị đăng xuất (đúng luật bảo mật). Xem review Module 1 về cách trang xử lý | Sửa lỗi / trải nghiệm | Thường | — | Đã xử lý ở 1.1 (`995b31e`): lưu mật khẩu mới của chính mình thì đăng xuất gọn, ô mật khẩu có title báo trước |
| 28/11/2026 | Rà commit "cap nhat" | Đơn hàng | Commit `a558fe6` (phần việc dở của phiên trước) đã thêm lại "PHIẾU TẠM TÍNH" / "TỔNG CỘNG" cho đơn chưa thu và nút "In phiếu tạm tính" — trái quyết định của chủ quán ghi ở `tien-do-quan-ly-don-hang.md` (tiêu đề luôn là "HÓA ĐƠN THANH TOÁN") | Sửa lỗi (lệch quyết định) | Thường | Chủ quán xác nhận: bỏ phiếu tạm tính | Đã trả về "HÓA ĐƠN THANH TOÁN" cho mọi đơn, sửa kịch bản khói |
| 29/11/2026 | 2.4, 2.5 | Kho | Nguyên liệu bị **ngừng sử dụng** khi đang nằm trong công thức món / topping: kho vẫn trừ theo dòng đó, và công thức không lưu lại được cho tới khi thay nguyên liệu (2.4). Có nên chặn / cảnh báo lúc ngừng dùng nguyên liệu ở trang Kho không? | Sửa lỗi / luật | Thường | P7: chặn | Việc 3.7 |
| 29/11/2026 | Review 3.x | Kho (giao diện) | Gợi ý chưa làm: hộp Xóa sau khi bị chặn 409 vẫn để nút Xóa bấm được (bấm lại ra cùng lỗi); sau khi lưu phiếu lỗi 422, focus rơi ra ngoài hộp nên Escape chưa đóng được (`Modal` chỉ focus lúc mở); web chưa chặn xuất quá tồn phía client (backend đã chặn) | Trải nghiệm | Thường | — | Xong 01/12 ở 7.1 (`5eb1151`); không chặn xuất quá tồn phía web (backend 422) |
| 29/11/2026 | Review 4.8 | Tổng quan (giao diện) | CSS biểu đồ `transition: … 0.15s var(--ease)` (`.bar-value-area`, `.bar`) và `.chart-container { transition: opacity 0.2s var(--ease) }`: `--ease` đã gồm thời lượng nên thành trễ 150ms ngoài ý muốn | Sửa lỗi / giao diện | Thường | — | Đã sửa ở 6.6 (01/12) |
| 29/11/2026 | Review 4.x | Khuyến mãi (gợi ý) | Không có khóa ở CSDL chặn 2 lần tạo / sửa khuyến mãi trùng ngày chạy song song (một chủ quán nên rủi ro thấp, giá vẫn chọn ổn định 1 khuyến mãi); backend không ép giờ 00:00 / 23:59:59 khi gọi thẳng API; mã khuyến mãi dài bị ngắt dòng ở 375px | Trải nghiệm / phòng ngừa | Thường | — | P22: backend chuẩn hóa ngày (7.2, `d784d6f`), mã dài xuống dòng (`fe67dc1`); không thêm khóa CSDL |
| 30/11/2026 | Review 5A.1 | Đơn hàng | Câu 409 của backend gọi bước WAITING là "Chờ chuẩn bị" (`DonHangService.TenPhucVu`), web gọi là "Chờ phục vụ" → câu lỗi "Đơn đang ở trạng thái Chờ chuẩn bị…" lệch chữ với giao diện | Sửa lỗi / câu chữ | Thường | — | Làm cùng 5C.3 / 5C.12 |
| 30/11/2026 | Chạy kịch bản 5A.1 | Đơn hàng (giao diện) | (1) Đóng khung chi tiết sau khi chuyển trang → focus về **dòng đầu** thay vì dòng vừa xem (DH-42); (2) lưu số nhận món → ô bị khóa lúc lưu nên focus rơi về đầu trang (DH-50); (3) thu tiền gặp 409 → trang tải lại nhưng không có câu báo (DH-76) | Sửa lỗi / trợ năng | Thường | — | (1), (2) sửa ở 5C.12 (5B chỉ tách, giữ nguyên hành vi); (3) làm cùng 5C.3 |
| 30/11/2026 | Review 5C | Đơn hàng | Hộp Hủy đơn hỏi lại máy chủ ngay trước khi hủy (thấy đơn vừa thu / vừa pha thì không hủy), nhưng backend chưa nhận "trạng thái mong đợi" nên vẫn còn khe vài mili-giây giữa lần hỏi và lần hủy | Phòng ngừa (cần trường API mới) | Thường | — | P20: giữ như hiện tại (không thêm trường API) |
| 30/11/2026 | Review 5C | Đơn hàng / Kho | Thu tiền xong, khung "Cảnh báo kho" liệt kê **mọi** nguyên liệu đang ở / dưới mức cảnh báo (kể cả không thuộc đơn) — dễ hiểu nhầm (DH-73) | Trải nghiệm | Thường | — | P19: đã bỏ khung (7.3, `71b862d`) |
| 30/11/2026 | Review 5C (giao diện) | Đơn hàng | Lý do khóa nút Sửa đơn / Hủy đơn chỉ nằm trong `title` (điện thoại / bàn phím không đọc được); dòng kết quả của đơn trước vẫn hiện ở đầu khung chi tiết khi xem đơn khác (≤ 1000px); ô bước "1. Chờ phục vụ…" trông như nút; khi mở đơn chưa thu ở 1366×768 phải cuộn trong khung chi tiết mới thấy nút thu tiền | Trải nghiệm | Thường | — | Xong 01/12 ở 7.3 (`71b862d`, `6ada9bc`) |
| 30/11/2026 | Review 5C | Tài liệu agent | `03-Web-Admin/.claude/agents/code-reviewer.md` (danh sách hằng trạng thái) chưa có `LoaiGiaoDichKho.HoanKhoHuyDon` — file cấu hình agent, không tự sửa | Tài liệu | Thường | Hỏi người dùng | P21: đã sửa (7.6, `4819b76`) |
| 01/12/2026 | 5D.2 | Đơn hàng | Ghi chú món có ký tự xuống dòng hiện thành một dòng ("Ly 1: ít đá Ly 2: nhiều đá") trên phiếu in, khung chi tiết, hộp Sửa đơn. Tablet (tự sinh "Đá x%, đường y%") và ô nhập một dòng của web đều không tạo được xuống dòng — chỉ gặp khi gọi thẳng API | Trải nghiệm | Thường | — | Không làm (đã quyết ở mục 11) |
| 01/12/2026 | Review 6.6 | Tổng quan | `AxisScale` / `Compact` trong `Dashboard.razor.cs` (chia trục tiền, rút gọn "800k đ") là logic thuần dễ sai biên (999.950 đ, bước 2,5) nhưng chưa có test — chuyển sang `Utilities/` + test | Cải tiến kiểm thử | Thường | — | Xong 01/12 ở 7.5 (`6eb565a`) |
| 01/12/2026 | Review 5D.2 | Thực đơn (giao diện) | `Components/RecipeEditor.razor` dùng cùng mẫu nhãn ẩn "Xóa dòng" (`.sr-only`, `position: absolute`) trong `.table-wrap` không có `position` — có thể làm hộp công thức cuộn ngang ở màn hẹp như lỗi đã sửa ở hộp Sửa đơn (5D.2) | Trải nghiệm | Thường | — | Xong 01/12 ở 7.4 (`3fa5dcc`; lỗi thật ở 481–700px) |
| 01/12/2026 | Review 5D.2 | Kho (giao diện) | Cột Ghi chú của Lịch sử kho (`Inventory.razor`, bảng `nowrap`) — ghi chú giao dịch kho dài (≤ 255 ký tự) có thể làm bảng cuộn ngang rất xa | Trải nghiệm | Thường | — | Xong 01/12 ở 7.1 (`5eb1151`) |
| 01/12/2026 | 7.3 (câu hỏi gửi chủ dự án) | Đơn hàng | Ở 1366×768 khung chi tiết đơn chưa thu dài ~850px, chỉ hiện ~656px → phải cuộn mới thấy nút thu tiền; thu gọn khoảng cách chỉ được vài chục px | Trải nghiệm | Thường | Hỏi A (đưa khối thu tiền lên trên) / B (dính đáy) / C (giữ) → **người dùng: giữ vị trí (C)**, đổi màu nút thu tiền cho dịu, phân tích luồng nút | Đã làm theo câu trả lời (7.3) |
| 01/12/2026 | Hồi quy 7.7 | Mọi trang quản lý (giao diện) | Ở 375px nút "Thêm khuyến mãi" / "Thêm nguyên liệu" của `CrudActions` (lưới 2 cột) xuống 2–3 dòng, cao hơn nút Sửa bên cạnh | Trải nghiệm | Thường | — | Chưa làm: đổi mẫu thanh nút chung của mọi trang (quyết định chủ quán về `CrudActions`) — hỏi chủ quán ở đợt sau |
| 01/12/2026 | Hồi quy 7.7 | Đơn hàng | Đang xem "đơn treo" (lọc ngày cũ + Chưa thu) mà tạo đơn mới → đơn mới không có trong danh sách (chỉ mở ở khung chi tiết) | Hành vi | Thường | — | Chưa làm: tự đổi bộ lọc là hành vi mới — hỏi chủ quán |
| 01/12/2026 | Hồi quy 7.7 | Đăng nhập | Mở `/login` khi trình duyệt còn token cũ đã hết hạn → 3 lỗi 401 trong console (Tổng quan gọi API trước khi chuyển trang); người dùng không thấy gì | Kỹ thuật | Thường | — | Ghi nhận, không sửa |
| 01/12/2026 | Hồi quy 7.7 | Kho (câu chữ backend) | Câu 409 khi Xóa nguyên liệu còn trong công thức kết thúc bằng "…trước khi ngừng sử dụng" (Xóa = ngừng sử dụng, đúng nghĩa nhưng khác chữ nút); câu 422 xuất hủy thiếu dấu chấm cuối | Câu chữ | Thường | — | Ghi nhận |
| 01/12/2026 | 7.8 (rà commit) | Tài liệu | 99/115 tiêu đề commit của đợt dài hơn 72 ký tự (mẫu 1.6); commit `8b12327` dùng tiền tố `sua-loi` ngoài danh sách module. Không có tiêu đề mơ hồ | Quy ước | Thường | — | Không sửa được nếu không viết lại lịch sử (cấm `--force`) — ghi vào mô tả PR |
| 01/12/2026 | Review Tuần 8 (SignalR) | Đơn hàng (backend) | `PUT don-hang/{id}/phuong-thuc-thanh-toan` (công khai) đổi sang đúng hình thức đang có thì không đổi gì nhưng vẫn rung chuông `OrderUpdated` → các máy quầy tải lại thêm một lần | Phòng ngừa | Thường | — | Ghi nhận, chưa sửa (cần service trả cờ "có đổi") |
| 01/12/2026 | Review Tuần 8 (SignalR) | Đơn hàng (web) | Thao tác của chính máy này (thu tiền, đổi bước…) cũng nhận lại chuông của mình nên tải thêm một lần sau lần tải của chính thao tác (thừa ~2 request, không sai dữ liệu) | Hiệu năng | Thường | — | Ghi nhận, chưa sửa |
| 02/12/2026 | Rà soát nút chức năng | Thực đơn | Thêm / Sửa món chỉ nhập được link ảnh, không chọn được file trong máy; backend không có API nhận ảnh, không phục vụ file ảnh nên đường dẫn tương đối (gợi ý `images/mon/…`) không bao giờ hiện được ở web lẫn tablet | Chức năng mới (API mới) | Thường | Hỏi người dùng → **tải ảnh lên backend** | Đã làm 02/12: `POST mon/anh` + phục vụ `/images/mon`, web ô chọn ảnh trong form món |
| 02/12/2026 | Review tải ảnh món | Thực đơn (backend) | Ảnh đã tải lên nhưng không bấm Lưu, hoặc ảnh cũ khi món đổi ảnh, nằm lại mãi trong `01-Backend-api/wwwroot/images/mon` (không ảnh hưởng dữ liệu, chỉ tốn chỗ đĩa) | Luồng mới (dọn ảnh) | Thường | — | Ghi nhận, chưa làm |
| 02/12/2026 | Rà soát nút chức năng (D1) | Đơn hàng | Form tạo / sửa đơn: muốn đổi số lượng một dòng món phải bỏ dòng rồi thêm lại | Chức năng mới (nút / ô mới) | Thường | Hỏi người dùng → **sửa số lượng ngay tại dòng** (1–50, sai thì giữ số cũ và báo); topping / ghi chú vẫn bỏ dòng rồi thêm lại | Đã làm 02/12 |
| 02/12/2026 | Rà soát nút chức năng (D4) | Đơn hàng (backend) | Sửa đơn: backend kiểm lại còn bán / tồn kho cho **mọi** dòng → một món cũ vừa tạm hết / ngừng bán / thiếu nguyên liệu chặn cả lần sửa (422) dù không đụng dòng đó | Luật nghiệp vụ mới | Thường | Hỏi người dùng → **chỉ kiểm phần mới / tăng thêm** (cùng món - size, cùng bộ topping, không vượt số cũ thì không kiểm lại; kho vẫn kiểm đủ lúc bắt đầu pha) | Đã làm 02/12 (`DonHangService.DungChiTiet`, openapi) |
| 02/12/2026 | Rà soát nút chức năng (T1) | Tài khoản | Thêm tài khoản / đặt lại mật khẩu không có ô nhập lại, không có nút hiện mật khẩu — gõ nhầm một lần là nhân viên không đăng nhập được | Chức năng mới (ô / nút mới) | Thường | Hỏi người dùng → **thêm ô Nhập lại mật khẩu + nút con mắt** (chỉ ở web, không gửi backend) | Đã làm 02/12 |
| 02/12/2026 | Rà soát nút chức năng (P1, D6) | Khuyến mãi / Đơn hàng | P1: khuyến mãi đã kết thúc vẫn sửa được % và Xóa là xóa thật. D6: không có nút bỏ số nhận món (backend nhận `null`) | Luật / nút mới | Thấp | Hỏi người dùng → **giữ nguyên cả hai** | Không làm |
| 02/12/2026 | Review hộp Xóa | Kho (backend) | `KhoService.GiaoDich` (`nhap-kho` / `xuat-huy`) không kiểm `DangSuDung`: web lọc nguyên liệu ngừng dùng khỏi phiếu kho nhưng gọi API thẳng vẫn nhập / xuất được | Lỗi nhỏ backend | Thấp | Chưa hỏi | Chưa làm |
| 02/12/2026 | Review hộp có form | Đơn hàng (giao diện) | Esc / × đóng ngay hộp tạo đơn dù đã có món (mất đơn đang soạn); bấm ra nền ở hộp có form không có phản hồi gì (Bootstrap có hiệu ứng `.modal-static`); hộp Xóa chưa nối câu giải thích bằng `aria-describedby` | Luồng / giao diện mới | Thấp | Hỏi người dùng → **hỏi lại trước khi đóng** (Esc / × / Hủy) | Phần Esc / × / Hủy: đã làm 02/12 — mọi hộp có form hỏi "Bỏ dữ liệu đang nhập?" khi có thay đổi chưa lưu (`Modal.HasChanges` + `Utilities/FormSnapshot`). Hiệu ứng `.modal-static`, `aria-describedby` hộp Xóa: chưa làm |
| | | | | | | | |
