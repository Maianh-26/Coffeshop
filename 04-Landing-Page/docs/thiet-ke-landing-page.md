# Thiết kế Landing page giới thiệu quán (menu tải từ API)

> Viết 02/12/2026, cập nhật 04/12/2026 theo chốt của chủ dự án. Trạng thái: **đã có bản mẫu**. Từ 21/12/2026 landing là project riêng `04-Landing-Page/CoffeeShop.Landing.csproj` (solution `CoffeeShop.Landing.sln`), file trang nằm trong `wwwroot/`; chạy thử: mở solution bấm F5, hoặc `dotnet run --project 04-Landing-Page` rồi mở http://localhost:5200.
>
> **Bản lần 6 (15/12/2026, chủ quán chốt — bản chuẩn hiện tại; tham khảo bố cục mẫu "CozyCup" trên Etsy, giữ màu kem):**
> - **Hai trang:** `index.html` (trang chủ) và `menu.html` (menu đầy đủ). Menu không còn nằm trên trang chủ.
> - **Thanh trên (cả 2 trang):** Giới thiệu (`index.html#gioi-thieu`) · Menu (`menu.html`, tô đậm khi đang ở trang Menu) · Ghé quán (`#lien-he`, chân trang có ở cả 2 trang). Điện thoại ≤ 560 px: ẩn tên quán, giữ logo + 3 mục.
> - **Trang chủ:** Đầu trang (nút "Xem menu" → `menu.html`, "Ghé quán") → Giới thiệu (khối "Về quán" cũ) → **Món best seller của quán** (3 món chủ quán chọn trong `GIOI_THIEU.noiBat`, chỉ ảnh + tên + giá; nút "Xem toàn bộ menu" → `menu.html`) → Ghé quán. Không làm best seller theo số bán thật (API báo cáo chỉ Quản lý gọi được).
> - **Trang Menu:** tiêu đề Menu + tab danh mục + thẻ món (ảnh, tên, giá; món theo size ghi M / L). **Không hiện topping, không chữ ghi chú** (bỏ câu "Món … có size M và L", "Giá có thể thay đổi…"). Trang không gọi API topping nữa.
> - Bỏ các mục của mẫu không hợp với quán: Đội ngũ, Thư viện ảnh, Đánh giá, Hỏi đáp, Tích điểm, Giảm giá, nút Đặt hàng.
> - Một file `js/landing.js` dùng chung, trang nào có khối nào thì dựng khối đó. API lỗi: trang Menu báo "Chưa tải được menu…" và ẩn tab; trang chủ ẩn khối best seller.
>
> **Bản lần 5 (11/12/2026) đã bỏ (12/12/2026):** thử giao diện nền sáng, chữ đậm, khối xanh lá – vàng; chủ quán thấy xấu hơn nên quay về giao diện bản lần 3 + phần tải API của bản lần 4 (bản chuẩn hiện tại). Tài liệu nghiên cứu `nghien-cuu-landing-page-quan-ca-phe.md` vẫn giữ để tham khảo.
>
> **Bản lần 4 (11/12/2026, chủ dự án đổi: menu tải từ API backend thay cho menu tĩnh — đây là bản chuẩn hiện tại):**
> - Mỗi lần mở trang, `js/landing.js` gọi 3 API công khai của `CoffeeShop.Api` (không cần đăng nhập, CORS đã mở): `GET api/v1/danh-muc`, `GET api/v1/mon?limit=100` (đã bỏ món ngừng bán), `GET api/v1/topping`. Đổi món / giá / ảnh / khuyến mãi trên web admin là trang tự cập nhật, không phải sửa file.
> - `js/menu-data.js` đổi thành `js/cau-hinh.js`: chỉ còn `API_URL` (mặc định `http://localhost:3000/`, khi đăng lên mạng đổi thành địa chỉ thật của API), `QUAN` (thông tin quán) và `GIOI_THIEU` (tên món cho ảnh ghép đầu trang và "Món nên thử"; tên không còn trong menu thì bỏ qua, không khớp tên nào thì lấy món đầu của mỗi danh mục).
> - Đổi dữ liệu API sang dạng trang: danh mục xếp theo `maDanhMuc`; hình vẽ dự phòng theo `kieuMon` (CONG_THUC_CO_DINH → ly cà phê, THEO_SIZE → ly trà, BAN_SAN → bánh); chỉ `THEO_SIZE` có khối topping; giá = các size `dangApDung` (M rồi L), hiện `giaSauGiam`, khi thấp hơn `giaBan` thì kèm giá cũ gạch ngang; `coTheBan = false` → ảnh nhạt + nhãn "Tạm hết"; topping chỉ hiện loại đang bán, còn hàng, đủ nguyên liệu; ảnh `hinhAnh` (đường dẫn tương đối) ghép với địa chỉ API, chỉ nhận http(s), ảnh lỗi → hình vẽ.
> - Ảnh món lấy thẳng từ server API (bỏ bản copy `images/mon/`); chỉ còn ảnh "Về quán" `images/ve-quan.webp` nằm trong landing.
> - Trạng thái: "Đang tải menu…" khi đang gọi; quá 10 giây hoặc backend tắt / lỗi → khối Menu ghi "Chưa tải được menu. Tải lại trang sau ít phút hoặc xem menu tại quầy.", ẩn tab, ẩn "Món nên thử", ảnh đầu trang giữ hình vẽ. Thông tin quán, Về quán, Liên hệ không phụ thuộc API nên luôn hiện. Chỉ riêng API topping lỗi thì menu vẫn hiện, chỉ thiếu khối topping. Món tải đủ mọi trang của `GET mon` (100 món / trang). Món theo size luôn ghi tên size, kể cả khi chỉ còn 1 size.
> - Hệ quả (khác bản tĩnh): **backend phải chạy và truy cập được từ mạng** thì khách mới thấy menu; đăng trang lên mạng thì phải đăng cả API (bảng "Vì sao chọn menu tĩnh" ở mục 1 là lý do cũ, giữ để đối chiếu).
> - Bố cục, màu, chữ giữ như bản lần 3 (đã thay ở bản lần 5).
>
> **Bản mẫu lần 3 (04/12/2026, dẫn dắt bằng ảnh món thật — đây là bản chuẩn hiện tại):**
> - **Dữ liệu mới của project:** DB đã có 4 danh mục × 10 món = 40 món đang bán, **món nào cũng có ảnh** (`01-Backend-api/wwwroot/images/*.jpg`), 12 topping (5.000–10.000đ). Giá theo kiểu món: Cà phê và Bánh ngọt **một giá** (12.000–39.000đ); Trà sữa và Trà trái cây có **size M và L** (M 23.000–38.000đ, L 29.000–45.000đ) và là hai danh mục duy nhất nhận topping. Không còn size S, DB không có mô tả món.
> - `menu-data.js` xuất lại từ API (`GET api/v1/mon`, `danh-muc`, `topping`; bỏ món ngừng bán, size không áp dụng). Ảnh chép sang `landing/images/mon/*.webp` (cạnh dài ≤ 720 px, WebP chất lượng 78, tổng ~1,3 MB); ảnh "Trà sữa truyền thống" được cắt bỏ dải trắng ở bản trên landing.
> - Trường dữ liệu mới: `MENU.dauTrang` (3 món cho ảnh ghép đầu trang), `MENU.noiBat` (4 món, mỗi danh mục 1), `danhMuc[].coTopping`, `QUAN.anhVeQuan`. Bỏ `moTa`.
> - **Bố cục:** Đầu trang có **ảnh ghép** (vòm lớn + ô tròn + vòm nhỏ) → Món nên thử (4 thẻ ảnh vòm, nhãn danh mục, giá; điện thoại vuốt ngang) → Menu (tab theo danh mục, mở sẵn danh mục đầu, không còn tab "Tất cả" vì 40 món quá dài; lưới thẻ ảnh 2 / 3 / 4 cột; món 1 giá chỉ ghi giá, món 2 size ghi "M … L …"; khối "Thêm topping" nằm dưới Trà sữa và Trà trái cây) → Về quán (ảnh vòm) → Ghé quán.
> - Ảnh lỗi đường dẫn hoặc món không có `anh` → hình vẽ nét mảnh theo danh mục (giữ symbol SVG trong `index.html`).
> - Màu, chữ, bo tròn giữ như bản lần 2 bên dưới.
>
> **Bản mẫu lần 2 (03/12/2026, thiết kế lại cho mềm mại hơn — thay cho bản bảng giá nâu đậm):**
> - Tham khảo các website quán cà phê được đánh giá đẹp (Hanamizuki, Couvee, Cloud City Coffee, Café No Sé…): nền kem sáng, nhiều khoảng trắng, menu có giá ngay trên trang chủ, nút bo tròn, hình là trung tâm.
> - **Hình khối chung là "vòm"** (đỉnh tròn, chân bo nhẹ) cho hình đầu trang, thẻ "Món nên thử", hình "Về quán"; thẻ, chip giá, nút đều bo tròn; chân trang bo 48 px ở trên.
> - **Minh họa nét mảnh** (ly cà phê, ly trà, miếng bánh — SVG trong `index.html`) cùng phong cách với logo, vì DB chưa có ảnh món. Món có trường `anh` thì ảnh thay cho minh họa. Hơi cà phê ở hình đầu trang bay nhẹ (tắt khi máy bật giảm chuyển động).
> - **Chữ:** tiêu đề Fraunces (serif mềm, trục SOFT 100, có dấu tiếng Việt), chữ thường Be Vietnam Pro.
> - **Màu:** kem `#fbf6ef`, sữa `#efe2d1`, hồng đào `#f6e1d5` (bánh), xanh lá nhạt `#e5eadb` (trà), espresso `#4a2c1f`, nâu `#6e412c` (nút, giá), chữ phụ `#6f5f55`. Mỗi danh mục một màu nền cho minh họa.
> - **Khối:** Đầu trang → Món nên thử (3 thẻ vòm; điện thoại vuốt ngang) → Menu (thẻ trắng theo danh mục, giá dạng chip "M 29.000đ", topping dạng chip) → Về quán (vòm + 3 điểm: gọi món tại bàn, pha theo ý, trả tiền nhanh) → Ghé quán (nền espresso).
> - Dữ liệu thêm trường tùy chọn: `moTa` cho món, `hinh` cho danh mục (`cafe` | `tra` | `banh`), `diemNoiBat` cho quán. Câu mô tả món là gợi ý — chủ quán sửa lại.
> - Các mục 2–5 bên dưới là bản vẽ ban đầu, giữ để đối chiếu; **bản mẫu là chuẩn** (mục 4 "Ảnh" và mục 5 "Dữ liệu" đã cũ: ảnh món nay đã có, dữ liệu nay tải từ API — xem bản lần 4).

## 1. Phạm vi đã chốt

- **Một trang** giới thiệu quán và các món / đồ uống quán đang bán.
- **Không đăng nhập, không chức năng:** không giỏ hàng, không đặt món, không form liên hệ, không tài khoản.
- **Menu tải từ API backend** (đổi 11/12/2026, trước đó là menu tĩnh). Backend tắt thì khối Menu báo không tải được, phần còn lại của trang vẫn hiện.
- Người xem: khách của quán, chủ yếu mở bằng **điện thoại** (quét QR ở quán, link trên Facebook / Google Maps).

**Không làm** (ghi rõ để khỏi phát sinh): món bán chạy theo số liệu thật, đa ngôn ngữ, chế độ tối.

### Vì sao chọn menu tĩnh

| | Menu tĩnh (đã chọn) | Gọi API backend |
|---|---|---|
| Cần viết | HTML + CSS (+ vài dòng JS cho tab) | Thêm JS gọi API, xử lý lúc tải / lỗi |
| Backend tắt | Vẫn mở bình thường | Menu trống |
| Đăng lên mạng | GitHub Pages, miễn phí | Phải đưa cả API lên mạng |
| Đổi món / giá | Sửa tay một chỗ dữ liệu trong trang | Tự cập nhật |
| Công làm | ~0,5–1 ngày | ~1–1,5 ngày |

Trang được viết sao cho **dữ liệu menu nằm riêng một khối** (mục 5). Sau này muốn chuyển sang gọi API chỉ thay chỗ lấy dữ liệu, giao diện giữ nguyên.

---

## 2. Bố cục trang

```
┌────────────────────────────────────────────┐
│ [logo] COFFEE SHOP            Menu  Về quán  Liên hệ │  0. Thanh trên cùng (dính đầu)
├────────────────────────────────────────────┤
│                                            │
│   Cà phê ngon mỗi ngày                     │  1. Đầu trang (hero)
│   Một câu giới thiệu quán                  │     ảnh không gian quán
│   [ Xem menu ]                             │
│                                            │
├────────────────────────────────────────────┤
│  Món nổi bật                               │  2. 3 món chủ quán chọn
│  [ảnh][ảnh][ảnh]                           │
├────────────────────────────────────────────┤
│  Menu                                      │  3. Menu
│  [Tất cả] [Cà phê] [Trà] [Bánh ngọt]       │     tab theo danh mục
│  ┌──────┐ ┌──────┐ ┌──────┐                │
│  │ ảnh  │ │ ảnh  │ │ ảnh  │                │     thẻ món: ảnh, tên,
│  │ Tên  │ │ Tên  │ │ Tên  │                │     giá theo size
│  │S·M·L │ │M · L │ │  M   │                │
│  └──────┘ └──────┘ └──────┘                │
│  Topping thêm: Trân châu đen 5.000đ · …    │
├────────────────────────────────────────────┤
│  Về quán                                   │  4. Ảnh + 2–3 câu
├────────────────────────────────────────────┤
│  Địa chỉ · Giờ mở cửa · Điện thoại · Bản đồ │  5. Liên hệ / chân trang
└────────────────────────────────────────────┘
```

### 0. Thanh trên cùng
- Trái: logo + tên quán. Phải: 3 liên kết neo `#menu`, `#ve-quan`, `#lien-he`.
- Dính đầu khi cuộn, nền trắng, viền dưới mảnh. Điện thoại: chỉ giữ logo + liên kết "Menu" (3 mục ngắn nên không cần nút ☰).

### 1. Đầu trang
- Tiêu đề lớn (chủ quán chọn câu), ví dụ: "Cà phê ngon mỗi ngày".
- Một dòng mô tả: phong cách quán, món chính.
- Nút **Xem menu** cuộn xuống khối Menu.
- Ảnh không gian quán làm nền một nửa (máy tính: ảnh bên phải; điện thoại: ảnh trên, chữ dưới).

### 2. Món nổi bật
- 3 món **chủ quán tự chọn** (không phải số liệu bán chạy thật).
- Thẻ lớn hơn thẻ trong menu: ảnh, tên, giá thấp nhất ("từ 25.000đ").

### 3. Menu
- Tab: **Tất cả** · và một tab cho mỗi danh mục đang có. Bấm tab chỉ lọc thẻ, không tải lại trang.
- Thẻ món: ảnh vuông, tên món, **giá theo size** dạng `S 25.000đ · M 29.000đ · L 35.000đ` (món chỉ có 1 size thì chỉ hiện giá).
- Dưới lưới: dòng **Topping thêm** với tên + giá.
- Ghi chú nhỏ cuối khối: "Giá có thể thay đổi, vui lòng xem menu tại quầy."
- Lưới: 1 cột (< 576 px) · 2 cột (≥ 576) · 3 cột (≥ 992).

### 4. Về quán
- 1 ảnh + 2–3 câu giới thiệu (chủ quán viết).

### 5. Liên hệ / chân trang
- Địa chỉ, giờ mở cửa, số điện thoại (bấm được `tel:`), liên kết Google Maps (mở tab mới — không nhúng bản đồ để trang nhẹ), liên kết Facebook nếu có.
- "© 2026 Coffee Shop".

---

## 3. Giao diện

Dùng lại nhận diện của web admin và tablet để ba sản phẩm cùng một tông.

**Màu** (lấy từ token trong `03-Web-Admin/wwwroot/css/app.css`):

| Vai trò | Token | Mã |
|---|---|---|
| Nền trang | `--page` | `#faf7f3` |
| Nền khối xen kẽ (Món nổi bật, Về quán) | `--coffee-50` | `#f7f0e8` |
| Thẻ món | `--surface` | `#ffffff` |
| Chữ chính | `--ink` | `#2b211c` |
| Chữ phụ, ghi chú | `--muted` | `#6f655e` |
| Nút, tab đang chọn, giá | `--coffee-700` | `#6e412c` (chữ trắng trên nền này ≈ 9:1) |
| Nút khi rê chuột | `--coffee-800` | `#4f2f20` |
| Viền thẻ | `--line` | `#ece5de` |
| Chân trang | nền `--coffee-800`, chữ `--coffee-50` | |

**Chữ:** Be Vietnam Pro (Google Fonts, chỉ tải 400 / 600 / 700).

| Cấp | Máy tính / điện thoại |
|---|---|
| Tiêu đề đầu trang | 44 / 30 px, đậm 700 |
| Tiêu đề khối | 30 / 24 px, 700 |
| Tên món | 18 / 17 px, 600 |
| Chữ thường | 16 px, giãn dòng 1.6 |
| Ghi chú | 14 px |

**Phong cách:** sáng, ấm, gọn — ảnh món là điểm nhấn chính; thẻ trắng viền mảnh, bo góc 12 px, không bóng đậm, không gradient. Icon dùng Bootstrap Icons (`bi-geo-alt`, `bi-clock`, `bi-telephone`, `bi-facebook`), không emoji.

Khoảng cách giữa các khối: 80 px (máy tính) / 56 px (điện thoại). Nội dung rộng tối đa 1140 px.

---

## 4. Ảnh

**Hiện DB chưa có ảnh món nào** (`TenMon.HinhAnh` đều trống) → cần chủ quán cung cấp:

| Ảnh | Số lượng | Kích thước gợi ý |
|---|---|---|
| Không gian quán (đầu trang) | 1 | 1600×1000, ngang |
| Ảnh từng món | 1 / món (hiện 6 món) | 800×800, vuông, nền sạch |
| Về quán | 1 | 1200×900 |
| Logo | có sẵn `03-Web-Admin/wwwroot/images/logo.png` | |

Ảnh đổi sang **WebP**, mỗi ảnh ≤ 150 KB, có `width`/`height` để không nhảy bố cục, `loading="lazy"` trừ ảnh đầu trang. Món chưa có ảnh → khung màu `--coffee-100` với icon `bi-cup-hot` (không để ô trống).

---

## 5. Dữ liệu menu

Toàn bộ menu nằm **một chỗ** trong `js/menu-data.js`, trang tự dựng thẻ từ đó. Đổi món / giá = sửa file này, không đụng HTML.

```js
// Cập nhật lần cuối: 03/12/2026 — lấy từ menu đang bán trong QuanCaPheDB
const MENU = {
  danhMuc: ["Cà phê", "Trà", "Bánh ngọt"],
  noiBat: ["Cà phê sữa đá", "Trà đào cam sả", "Tiramisu"],
  mon: [
    { ten: "Cà phê đen",     danhMuc: "Cà phê",    anh: "images/mon/ca-phe-den.webp",     gia: { M: 25000, L: 30000 } },
    { ten: "Cà phê sữa đá",  danhMuc: "Cà phê",    anh: "images/mon/ca-phe-sua-da.webp",  gia: { S: 25000, M: 29000, L: 35000 } },
    { ten: "Bạc xỉu",        danhMuc: "Cà phê",    anh: "images/mon/bac-xiu.webp",        gia: { M: 32000, L: 38000 } },
    { ten: "Trà sữa",        danhMuc: "Trà",       anh: "images/mon/tra-sua.webp",        gia: { M: 39000, L: 45000 } },
    { ten: "Trà đào cam sả", danhMuc: "Trà",       anh: "images/mon/tra-dao-cam-sa.webp", gia: { M: 45000, L: 52000 } },
    { ten: "Tiramisu",       danhMuc: "Bánh ngọt", anh: "images/mon/tiramisu.webp",       gia: { M: 45000 } },
  ],
  topping: [
    { ten: "Trân châu đen",     gia: 5000 },
    { ten: "Kem cheese",        gia: 10000 },
    { ten: "Thêm shot espresso", gia: 10000 },
  ],
};
```

- Số liệu trên lấy từ DB thật ngày 03/12/2026 (món `NgungBan = 0`, size `DangApDung = 1`, topping đang bán). **Chủ quán kiểm lại trước khi đăng.**
- Món nổi bật trong `noiBat` là gợi ý — chủ quán chọn lại.
- Giá hiển thị dạng `29.000đ` (`toLocaleString("vi-VN")`).
- Khi đổi menu trên web admin, **phải sửa tay file này** — ghi lại ngày ở dòng đầu.
- Trang tĩnh nên **không có** mô tả từng món (DB không có cột mô tả). Nếu chủ quán muốn, thêm trường `moTa` vào từng món.

---

## 6. Hành vi & khả năng truy cập

- JS chỉ để: dựng thẻ từ `MENU` và đổi tab. Tắt JS vẫn thấy đầu trang, Về quán, Liên hệ; khối Menu hiện dòng "Bật JavaScript để xem menu".
- Tab là `<button>` trong nhóm có `role="tablist"`, dùng được bằng bàn phím; tab đang chọn có `aria-selected="true"`.
- Mọi nút / liên kết cao ≥ 44 px, có vòng `:focus-visible` khi dùng phím Tab.
- Ảnh món có `alt` = tên món; ảnh trang trí `alt=""`.
- Cuộn mượt khi bấm liên kết neo, tắt với `prefers-reduced-motion`. Không hiệu ứng chạy chữ, không tự trượt ảnh.
- `<html lang="vi">`, `<title>` và `meta description` có tên quán, ảnh chia sẻ Facebook (Open Graph) 1200×630.
- Kiểm ở 375 / 768 / 1280 px, không cuộn ngang.

---

## 7. Cấu trúc thư mục & triển khai

> **Bản lịch sử (kế hoạch 02/12/2026).** Cấu trúc hiện tại (từ 21/12/2026): project `04-Landing-Page/`, file trang trong `wwwroot/` (`index.html`, `menu.html`, `css/landing.css`, `js/cau-hinh.js`, `js/landing.js`, `images/`, `lib/bootstrap-icons/`), menu đọc từ API — xem `README.md` của project.

```
landing/
  index.html
  css/landing.css      ← token màu chép từ app.css + bố cục trang
  js/menu-data.js      ← dữ liệu menu (mục 5) — chỗ duy nhất cần sửa khi đổi món
  js/landing.js        ← dựng thẻ món + đổi tab
  images/              ← logo, ảnh quán, images/mon/*.webp
  lib/bootstrap-icons/ ← chép từ 03-Web-Admin/wwwroot/lib (font icon)
```

- Không dùng Bootstrap CSS (trang đơn giản, CSS tự viết ~200 dòng nhẹ hơn); chỉ dùng Bootstrap Icons.
- **Nơi đặt (chốt 21/12/2026):** project riêng `04-Landing-Page/` ở gốc repo, solution riêng; trước đó để tạm ở `03-Web-Admin/landing/`. Báo nhóm trưởng khi mở PR vì thêm thư mục cấp gốc.
- **Đăng:** GitHub Pages (miễn phí, có HTTPS) hoặc mở thẳng `index.html` trên máy. Không cần backend, không cần build.
- Mã QR dẫn tới trang có thể in đặt ở bàn / quầy.

---

## 8. Việc cần làm & ước lượng

| Việc | Ước lượng |
|---|---|
| HTML + CSS 6 khối, responsive | 0,5 ngày |
| `menu-data.js` + `landing.js` (dựng thẻ, tab) | 0,5 giờ |
| Xử lý ảnh (WebP, cắt vuông) khi có ảnh | 1–2 giờ |
| Kiểm 3 cỡ màn hình, bàn phím, tương phản + review | 2 giờ |

## 9. Cần chủ quán cung cấp / chốt

1. **Ảnh:** không gian quán + ảnh từng món + ảnh "Về quán" (mục 4).
2. **Thông tin:** tên hiển thị (giữ "COFFEE SHOP"?), địa chỉ, giờ mở cửa, số điện thoại, link Google Maps / Facebook (hiện `Receipt:Address` / `Phone` trong `appsettings.json` của admin đang trống).
3. **Câu chữ:** tiêu đề đầu trang, 1 dòng mô tả, 2–3 câu "Về quán".
4. **3 món nổi bật.**
5. **Nơi đặt thư mục:** đã chốt 21/12/2026 — project riêng `04-Landing-Page/`.
