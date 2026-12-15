# 4. Trang Món (Món · Danh mục · Topping)

← [Mục lục](README.md)

> **Viết lại 29/11/2026 (Module 2 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). **Cập nhật 04/12/2026** theo giao diện và nút mới: tab Bootstrap `nav-tabs`, bảng `RadzenDataGrid`, nhãn `RadzenBadge`, nút Bootstrap + Bootstrap Icons; thêm **kiểu món theo danh mục** (03/12), **chọn ảnh từ máy** (02/12), Size M bắt buộc, hỏi lại khi đóng form chưa lưu. Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 4.9.

- **URL:** `/products` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện:** `Pages/Products/Products.razor` · **Logic:** `Pages/Products/Products.razor.cs` (`partial class Products`).
- **Model:** `Models/Menu.cs` (`Mon`, `GiaTheoSize`, `Topping`, `DanhMuc`, `KieuMons`, `CongThucDong`, request DTO, `RecipeRow`, `TrangThaiMon`).
- **Dùng chung:** `Components/RecipeEditor.razor` (bảng nhập công thức), `Utilities/RecipeRules.cs` (luật kiểm tra công thức), `Utilities/AnhMon.cs` (ảnh món: loại file, dạng link, đường dẫn ảnh), `Utilities/FormSnapshot.cs` (biết form đã đổi chưa), `Components/CrudActions`, `Components/DataTable`, `Components/StatusBadge`, `Components/RefreshButton`, `Components/Modal`.
- **Service:** `ProductService` (`mon`, `mon/anh` — tải ảnh, `chi-tiet-mon/{id}/cong-thuc` — chỉ đọc, `ImageUrl`), `CategoryService` (`danh-muc`, `kich-thuoc`), `ToppingService` (`topping`, `topping/{id}/cong-thuc`), `InventoryService` (danh sách nguyên liệu cho công thức).

---

## 4.1. Một trang, 3 tab

`activeTab = "products" | "categories" | "toppings"`. Ba tab dùng chung thanh lọc, thanh nút **Thêm · Sửa · Xóa · Công thức** (`CrudActions`), bảng (`DataTable` = `RadzenDataGrid`, 10 dòng / trang) và một `<Modal>` (`dialog = "product" | "category" | "topping" | "delete" | "recipe"`).

- Tìm theo tên (không phân biệt dấu, `SearchText`) hoặc mã; lọc Danh mục + Trạng thái (tab Món), Trạng thái (tab Topping). Lọc ngay khi gõ / chọn.
- Nút Làm mới (biểu tượng) bỏ mọi bộ lọc / sắp xếp và tải lại.
- Mục ngừng bán **không bị ẩn** (quyết định của chủ quán).

### Các nút trên trang

| Nút / ô | Thiết kế | Bấm thì chạy (`Products.razor.cs`) |
|---------|----------|-------------------------------------|
| Tab **Món · Danh mục · Topping** | `nav nav-tabs` + `button.nav-link` (tab đang mở có `active`) | `SwitchTab` |
| Ô tìm | `input-group` (biểu tượng `bi-search`) + `form-control` | lọc ngay khi gõ (`Filter`) |
| **Bộ lọc (n)** (màn ≤ 1000px) | `btn btn-outline-secondary filters-toggle` + `bi-funnel` | mở / đóng `filter-extra` |
| Làm mới ⟳ | `Components/RefreshButton` (`btn btn-outline-secondary`, `bi-arrow-clockwise` / `spinner-border`) | `RefreshAll` |
| Lọc danh mục / trạng thái | `form-select filter-half` | `Filter` |
| **Thêm món / Thêm danh mục / Thêm topping** | `CrudActions`: `btn btn-primary` + `bi-plus-lg` | `Add` |
| **Sửa** | `btn btn-outline-secondary` + `bi-pencil-square`, khóa khi chưa chọn dòng | `Edit` |
| **Xóa** | `btn btn-outline-danger` + `bi-trash`; khóa khi chưa chọn hoặc có `DeleteBlockedReason` — lý do hiện thành dòng chữ "Không xóa được: …" ngay trong thanh nút | `AskDelete` → hộp xác nhận → `Delete` |
| **Công thức** (tab Món, Topping) | `btn btn-outline-secondary` + `bi-journal-text`; tab Món khóa khi chưa chọn món | `OpenRecipe` |
| Nút cuối form | **Hủy** `btn btn-outline-secondary` (`CancelDialog` → `RequestCloseAsync`) · **Thêm / Lưu** `btn btn-primary` (submit) | `SaveProduct`, `SaveCategory`, `SaveTopping` |
| Nút cuối hộp Xóa | **Hủy** · **Xóa** `btn btn-danger` | `Delete` |

Hộp có form (món, danh mục, topping, định lượng topping) mở với `StaticBackdrop` — bấm nền tối **không** đóng; đã nhập dở mà bấm Hủy / × / Esc → hỏi "Bỏ dữ liệu đang nhập?" (`FormChanged`, `Utilities/FormSnapshot`). Hai nút cuối hộp dính đáy, không bị cuộn khuất. Ô số để trống / gõ sai → câu lỗi tiếng Việt ("Nhập giá bán bằng số.").

## 4.2. Kiểu món theo danh mục (chủ quán chốt 03/12/2026)

Mỗi **danh mục** có một **Kiểu món** (`DanhMuc.KieuMon`, lớp hằng `Models/Menu.cs` → `KieuMons`). Form Thêm / Sửa danh mục có ô **Kiểu món \*** (`InputSelect`, bắt buộc) (không có dòng giải thích dưới ô — quy ước 06/12/2026). Bảng danh mục **không** có cột Kiểu món.

| Kiểu món | Ví dụ | Form món | Form đơn |
|----------|-------|----------|----------|
| `THEO_SIZE` — "Pha chế theo size" | Trà sữa | Mỗi size một khối: tick bán + giá + công thức. **Size M bắt buộc** (ô tick khóa sẵn, nhãn "Size M *"), Size L tùy món | Chọn Kích cỡ (chọn sẵn Size M) + topping |
| `CONG_THUC_CO_DINH` — "Pha chế một công thức" | Cà phê, trà | Một ô **Giá bán** + một bảng công thức | Không chọn size, không topping |
| `BAN_SAN` — "Bán sẵn" | Bánh | Ô **Giá bán** + ô **Hàng bán sẵn trong kho \*** (chỉ liệt kê hàng kho loại "Hàng bán sẵn"; 1 món = 1 cái của hàng đó, gửi `congThuc` 1 dòng định lượng 1 — chủ quán 07/12/2026) | Không chọn size, không topping |

- **Danh mục là bắt buộc** và quyết định cách bán: món nào cũng thuộc một danh mục (nhóm hiện trên tablet), kiểu món của danh mục quyết định form giá / công thức. Thêm một loại món mới (vd. kem trái cây) → chọn danh mục có kiểu phù hợp nếu đã có, hoặc tạo danh mục mới (vd. "Kem" — kiểu "Pha chế một công thức") một lần ở tab Danh mục, sau đó thêm bao nhiêu món kem cũng được. Ô Danh mục trong form món hiện "Tên — Kiểu món" (07/12/2026).
- Món một giá vẫn lưu đúng **một dòng giá size M**; web không hiện chữ size cho các món này.
- Form món: chưa chọn danh mục thì chưa hiện khối giá; đổi danh mục thì khối giá / công thức đổi theo ngay (`ProductKind`, `SinglePrice`).
- Sửa kiểu món của danh mục đang có món → hộp hiện cảnh báo vàng `alert alert-warning` (`CategoryKindWarning`).
- Backend chặn topping cho món không theo size: 422 `TOPPING_KHONG_AP_DUNG`. Ghi chú chi tiết: `docs/phan-tich-topping-size-theo-danh-muc.md` mục 0.

## 4.2a. Trạng thái và nhãn phụ

| Cột Trạng thái | Lấy từ |
|---|---|
| Đang bán · Tạm hết · Hết nguyên liệu · Ngừng bán (nhãn `StatusBadge` = `RadzenBadge`) | `TrangThaiMon.Of(...)` — tính từ `ngungBan`, `conHang`, `coTheBan` / `duNguyenLieu` của backend |
| Nhãn vàng **"Chưa có công thức"** (món) | `TrangThaiMon.SizesWithoutRecipe` — size đang bán có `coCongThuc = false` (món cũ chưa nhập). Di chuột để xem size nào |
| Nhãn vàng **"Chưa có định lượng"** (topping) | `TrangThaiMon.MissingRecipe` — topping đang dùng có `coCongThuc = false` |

Từ 07/12/2026 (chủ quán): món / size / topping **chưa có công thức (chưa gắn kho) thì chưa bán được** — tablet hiện hết, đặt món bị từ chối; nhãn để chủ quán bổ sung. "Hết nguyên liệu" tính trên **tồn dùng được** = lô còn hạn − phần các đơn chờ pha hôm nay đang giữ (`Services/TonDungDuoc.cs` ở backend).

## 4.3. Thêm / Sửa món — giá **và công thức** từng size (quyết định Q1, P4)

- Form có ô Tên, Danh mục (bắt buộc chọn), **Ảnh món**, rồi khối giá theo kiểu món (mục 4.2): trà sữa **mỗi size một khối** (tick bán + giá gốc + bảng công thức `RecipeEditor`); cà phê, trà một giá + một công thức; bánh chỉ giá.
- **Mỗi size đang bán của món pha chế bắt buộc có công thức ≥ 1 dòng** — cả khi Thêm lẫn khi Sửa món cũ (chủ quán chốt 29/11). Tick một size chưa có công thức thì bảng mở sẵn một dòng trống.

**Ảnh món** (02/12/2026, sửa 06/12 — chỉ còn một ô chọn file, bỏ ô dán link):

| Cách | Hoạt động | Hàm |
|------|-----------|-----|
| **Chọn file** trong máy | `InputFile` (`form-control`), JPG / PNG / WEBP ≤ 2 MB. Chọn xong **tải ngay** lên `POST api/v1/mon/anh`, máy chủ API lưu và trả đường dẫn `/images/mon/<guid>.<ext>`, hiện "Đã tải ảnh …" và ảnh xem trước. Ảnh chỉ gắn vào món khi bấm Thêm / Lưu. Ảnh không mở được (ảnh vừa chọn hoặc ảnh cũ của món) → "Ảnh không mở được…" và **chặn lưu** tới khi chọn file khác hoặc Xóa ảnh (chủ quán chốt 15/12/2026, MON-49) | `UploadImage`, `ProductService` |
| Xem trước / **Xóa ảnh** | Ảnh 64×64 lấy qua máy chủ API (`ProductService.ImageUrl` / `AnhMon.Url` ghép với địa chỉ API, giống tablet); nút `btn btn-outline-secondary` "Xóa ảnh". Món cũ đang dùng link ngoài vẫn hiện ảnh, chỉ không gõ được link mới | `ClearImage` |
- Mở Sửa: `LoadProductForm` tải danh sách nguyên liệu và công thức hiện có của **mọi** size (kể cả size đang tắt, để bật lại thì công thức cũ hiện sẵn). Tải lỗi → nút Lưu bị khóa, báo đóng mở lại form.
- Kiểm tra trước khi gửi (`RecipeRules.Validate`): có nguyên liệu cho mọi dòng, định lượng > 0 và không quá lớn, không trùng nguyên liệu, không dùng nguyên liệu đã ngừng sử dụng. Lỗi báo kèm size, ví dụ "Công thức size M: Định lượng phải lớn hơn 0.".
- **Lưu một lần:** Thêm → `POST mon` (giá + công thức từng size); Sửa → `PATCH mon/{id}` gửi tên, danh mục, ảnh, trạng thái (`ngungBan`, `conHang`) và `kichThuoc` (giá + công thức). Backend ghi tất cả trong **một lần lưu** (một transaction) → không còn món "nửa vời" khi một bước lỗi. Size không gửi lên bị tắt (không xóa vì đơn cũ tham chiếu).
- Trạng thái chỉ chọn khi Sửa: Đang bán · Tạm hết · Ngừng bán ("Hết nguyên liệu" do hệ thống tính). Món mới luôn Đang bán.
- Khuyến mãi không gắn ở đây (trang Khuyến mãi); Sửa món không đụng tới khuyến mãi đang gắn.

## 4.4. Nút Công thức (tab Món) / Định lượng (tab Topping)

| Tab | Hộp thoại |
|---|---|
| **Món** | **Chỉ xem** công thức của mọi size đang bán của món đang chọn (`LoadRecipeView`). Không có ô chọn món khác, không lưu. Size chưa có công thức hiện cảnh báo "nhập ở nút Sửa". Phải chọn món trước (nút bị khóa khi chưa chọn) |
| **Topping** | Nút tên **Định lượng**, hộp "Định lượng topping": ô chọn topping + `RecipeEditor MaxRows=1 AmountHeader="Lượng cho 1 phần"` → `PUT topping/{id}/cong-thuc`. Bắt buộc đúng 1 dòng: **1 nguyên liệu pha chế + lượng dùng cho 1 phần khách thêm theo đơn vị đo của nguyên liệu** (vd. Trân châu đen 50 gam, Kem cheese 30 ml — 07/12/2026; nguyên liệu pha chế không được tính theo "phần"); chưa gắn thì topping chưa bán được |

**Loại hàng trong kho (07/12/2026):** `RecipeEditor` (công thức đồ uống, định lượng topping) chỉ liệt kê nguyên liệu loại **Nguyên liệu pha chế**; ô của bánh chỉ liệt kê **Hàng bán sẵn**. Dòng cũ chọn sai loại hiện đỏ "Hàng bán sẵn — chọn nguyên liệu pha chế" và bị chặn khi lưu (`RecipeRules.Validate(..., loaiHang)`, backend 422 `NGUYEN_LIEU_SAI_LOAI`).

## 4.5. Nguyên liệu đã ngừng sử dụng (việc 2.4)

- Ô chọn nguyên liệu chỉ liệt kê nguyên liệu đang dùng; nguyên liệu đã ngừng chỉ hiện ở dòng đang chọn nó, kèm "(ngừng sử dụng)".
- Dòng đó viền đỏ và có chữ "Đã ngừng sử dụng — chọn nguyên liệu khác" ngay dưới ô chọn; bấm Lưu bị chặn ở web.
- Backend cũng chặn: lưu công thức có nguyên liệu ngừng dùng → **422 `NGUYEN_LIEU_NGUNG_DUNG`** (`details` = các nguyên liệu bị từ chối). Gặp lỗi này web tải lại danh sách nguyên liệu để đánh dấu đúng dòng.

## 4.6. Xóa

- Món / topping: xóa mềm — chuyển sang **Ngừng bán**, dòng vẫn hiện trong bảng. Đơn đang chờ có món đó vẫn thu tiền, phục vụ bình thường (chủ quán chốt 29/11: không chặn). Mục đã ngừng bán thì nút Xóa khóa, tooltip "chọn Sửa để bán lại".
- Danh mục còn món (kể cả món ngừng bán): nút Xóa khóa với lý do "Danh mục còn n món…"; backend cũng trả 409 cùng ý.

## 4.7. Luật ở backend (tham khảo)

- `MenuService.KiemTraCongThuc`: không trùng nguyên liệu (400), nguyên liệu phải tồn tại (404) và đang dùng (422).
- `MenuService.GhiCongThuc`: sửa định lượng dòng cũ, thêm dòng mới, xóa dòng bỏ — sửa tại chỗ nên không vướng chỉ mục duy nhất.
- `MenuService.GhiKichThuoc`: ghi giá + công thức từng size, tắt size không gửi.
- CSDL: `CongThucMon` dùng **chỉ mục duy nhất lọc NULL** (`UQ_CongThuc_ChiTietMon`, `UQ_CongThuc_Topping`) → hai món-size hoặc hai topping dùng chung một nguyên liệu được, nhưng một công thức không trùng nguyên liệu.
- API trả `coCongThuc` cho từng size (`GiaTheoSize`) và từng topping.

## 4.8. Bảng của trang

- Tab Món: Mã món · Ảnh (48×48) · Tên món · Danh mục · Giá bán · Trạng thái. Tab Danh mục: Mã danh mục · Tên danh mục · Số món đang bán. Tab Topping: Mã · Tên topping · Giá thêm · Trạng thái.
- Cột số căn phải; điện thoại (≤ 700px, `Narrow`) ẩn cột Mã / Ảnh / Danh mục. Dòng đang chọn chỉ có nền xám nhạt.

## 4.9. Tìm nhanh

| Muốn tìm | Gõ Ctrl+Shift+F |
|---|---|
| Chuyển tab / lọc | `SwitchTab`, `ProductMatches`, `ResetFilters` |
| Thêm / Sửa món | `Add()`, `Edit()`, `LoadProductForm`, `SaveProduct`, `UpdateProduct`, `CreateProduct` |
| Kiểu món | `KieuMons`, `ProductKind`, `SinglePrice`, `CategoryKindWarning` |
| Ảnh món | `UploadImage`, `ClearImage`, `AnhMon`, `ImageUrl` |
| Hỏi lại khi đóng form | `FormChanged`, `CancelDialog`, `FormSnapshot` |
| Bảng nhập công thức | `RecipeEditor`, `RecipeRules.Validate` |
| Hộp Công thức | `OpenRecipe`, `LoadRecipeView` (món), `LoadRecipe` / `SaveRecipe` (topping) |
| Nhãn chưa có công thức | `SizesWithoutRecipe`, `MissingRecipe` |
| Lý do khóa nút Xóa | `DeleteBlockedReason` |
| Test | `tests/CoffeeShop.Admin.Tests/RecipeRulesTests.cs`, `TrangThaiMonKhoTests.cs`, `KieuMonsTests.cs`, `AnhMonTests.cs`, `FormSnapshotTests.cs` |
