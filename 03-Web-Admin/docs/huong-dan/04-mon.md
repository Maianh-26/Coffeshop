# 4. Trang Món (Món · Danh mục · Topping)

← [Mục lục](README.md)

> **Viết lại 29/11/2026 (Module 2 của kế hoạch cải tiến)** theo code thật, gọi backend `CoffeeShop.Api` (`api/v1/...`). Không ghi số dòng — tra bằng Ctrl+Shift+F theo tên hàm ở mục 4.8.

- **URL:** `/products` · **Quyền:** chỉ Quản lý (`[Authorize(Roles = Roles.Admin)]`).
- **Giao diện:** `Pages/Products/Products.razor` · **Logic:** `Pages/Products/Products.razor.cs` (`partial class Products`).
- **Model:** `Models/Menu.cs` (`Mon`, `GiaTheoSize`, `Topping`, `DanhMuc`, `CongThucDong`, request DTO, `RecipeRow`, `TrangThaiMon`).
- **Dùng chung:** `Components/RecipeEditor.razor` (bảng nhập công thức), `Utilities/RecipeRules.cs` (luật kiểm tra công thức), `CrudActions`, `SortHeader`, `EmptyRow`, `RefreshButton`.
- **Service:** `ProductService` (`mon`, `chi-tiet-mon/{id}/cong-thuc` — chỉ đọc), `CategoryService` (`danh-muc`, `kich-thuoc`), `ToppingService` (`topping`, `topping/{id}/cong-thuc`), `InventoryService` (danh sách nguyên liệu cho công thức).

---

## 4.1. Một trang, 3 tab

`activeTab = "products" | "categories" | "toppings"`. Ba tab dùng chung thanh lọc, thanh nút **Thêm · Sửa · Xóa · Công thức** (`CrudActions`), bảng, phân trang (10 dòng / trang) và một `<Modal>` (`dialog = "product" | "category" | "topping" | "delete" | "recipe"`).

- Tìm theo tên (không phân biệt dấu, `SearchText`) hoặc mã; lọc Danh mục + Trạng thái (tab Món), Trạng thái (tab Topping). Lọc ngay khi gõ / chọn.
- Nút Làm mới (biểu tượng) bỏ mọi bộ lọc / sắp xếp và tải lại.
- Mục ngừng bán **không bị ẩn** (quyết định của chủ quán).

## 4.2. Trạng thái và nhãn phụ

| Cột Trạng thái | Lấy từ |
|---|---|
| Đang bán · Tạm hết · Hết nguyên liệu · Ngừng bán | `TrangThaiMon.Of(...)` — tính từ `ngungBan`, `conHang`, `coTheBan` / `duNguyenLieu` của backend |
| Nhãn vàng **"Chưa có công thức"** (món) | `TrangThaiMon.SizesWithoutRecipe` — size đang bán có `coCongThuc = false` (món cũ chưa nhập). Di chuột để xem size nào |
| Nhãn vàng **"Chưa có định lượng"** (topping) | `TrangThaiMon.MissingRecipe` — topping đang dùng có `coCongThuc = false` |

Món / size chưa có công thức vẫn bán được nhưng **không trừ kho** — vì vậy phải hiện nhãn để chủ quán bổ sung.

## 4.3. Thêm / Sửa món — giá **và công thức** từng size (quyết định Q1, P4)

- Form có ô Tên, Danh mục (bắt buộc chọn), Ảnh (đường dẫn ≤ 255 ký tự), rồi **mỗi size một khối**: tick bán + giá gốc + bảng công thức (`RecipeEditor`).
- **Mỗi size đang bán bắt buộc có công thức ≥ 1 dòng** — cả khi Thêm lẫn khi Sửa món cũ (chủ quán chốt 29/11). Tick một size chưa có công thức thì bảng mở sẵn một dòng trống.
- Mở Sửa: `LoadProductForm` tải danh sách nguyên liệu và công thức hiện có của **mọi** size (kể cả size đang tắt, để bật lại thì công thức cũ hiện sẵn). Tải lỗi → nút Lưu bị khóa, báo đóng mở lại form.
- Kiểm tra trước khi gửi (`RecipeRules.Validate`): có nguyên liệu cho mọi dòng, định lượng > 0 và không quá lớn, không trùng nguyên liệu, không dùng nguyên liệu đã ngừng sử dụng. Lỗi báo kèm size, ví dụ "Công thức size M: Định lượng phải lớn hơn 0.".
- **Lưu một lần:** Thêm → `POST mon` (giá + công thức từng size); Sửa → `PATCH mon/{id}` gửi tên, danh mục, ảnh, trạng thái (`ngungBan`, `conHang`) và `kichThuoc` (giá + công thức). Backend ghi tất cả trong **một lần lưu** (một transaction) → không còn món "nửa vời" khi một bước lỗi. Size không gửi lên bị tắt (không xóa vì đơn cũ tham chiếu).
- Trạng thái chỉ chọn khi Sửa: Đang bán · Tạm hết · Ngừng bán ("Hết nguyên liệu" do hệ thống tính). Món mới luôn Đang bán.
- Khuyến mãi không gắn ở đây (trang Khuyến mãi); Sửa món không đụng tới khuyến mãi đang gắn.

## 4.4. Nút Công thức

| Tab | Hộp thoại |
|---|---|
| **Món** | **Chỉ xem** công thức của mọi size đang bán của món đang chọn (`LoadRecipeView`). Không có ô chọn món khác, không lưu. Size chưa có công thức hiện cảnh báo "nhập ở nút Sửa". Phải chọn món trước (nút bị khóa khi chưa chọn) |
| **Topping** | **Thêm / sửa định lượng** (topping là nguyên liệu mua sẵn — P1): ô chọn topping + `RecipeEditor` → `PUT topping/{id}/cong-thuc`. Không bắt buộc có dòng nào; chưa có thì cảnh báo "không trừ kho" |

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

## 4.8. Tìm nhanh

| Muốn tìm | Gõ Ctrl+Shift+F |
|---|---|
| Chuyển tab / lọc | `SwitchTab`, `ProductMatches`, `ResetFilters` |
| Thêm / Sửa món | `Add()`, `Edit()`, `LoadProductForm`, `SaveProduct`, `UpdateProduct`, `CreateProduct` |
| Bảng nhập công thức | `RecipeEditor`, `RecipeRules.Validate` |
| Hộp Công thức | `OpenRecipe`, `LoadRecipeView` (món), `LoadRecipe` / `SaveRecipe` (topping) |
| Nhãn chưa có công thức | `SizesWithoutRecipe`, `MissingRecipe` |
| Lý do khóa nút Xóa | `DeleteBlockedReason` |
| Test | `tests/CoffeeShop.Admin.Tests/RecipeRulesTests.cs`, `TrangThaiMonKhoTests.cs` |
