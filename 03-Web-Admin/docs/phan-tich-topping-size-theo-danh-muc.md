# Phân tích: topping và size theo danh mục

> Ngày 03/12/2026 · Yêu cầu của chủ quán · Trạng thái: **chờ chủ quán trả lời mục 4, sau đó mới triển khai**.

## 1. Yêu cầu

- Hiện **món nào cũng thêm được topping**, sai với cách quán bán.
- **Chỉ trà sữa** được chọn thêm topping. **Cà phê** và **bánh** không được thêm topping.
- Cà phê và bánh có **size cố định**, thường không chọn size. Hiện hai loại này vẫn chỉnh được size và thêm được topping.
- Đã chốt trước đó (03/12/2026): size của quán là **Size M** (cố định, mọi món phải có) và **Size L** (thêm nếu món có). Size S đã bỏ hẳn ngày 03/12/2026 (`database/BoSizeS_20261203.sql`; đơn chạy thử #48 có size S đã xóa, kho trả lại).

## 2. Hiện trạng (CSDL thật `QuanCaPheDB`, đọc ngày 03/12/2026)

| Danh mục | Món | Size đang bán | Dòng đơn đã bán có topping |
|---|---|---|---|
| Cà phê | Bạc xỉu, Cà phê đen | M, L | 5 dòng |
| Cà phê | Cà phê sữa đá | M, L (size S đã bỏ) | |
| Trà | Trà sữa, Trà đào cam sả | M, L | 6 dòng |
| Bánh ngọt | Tiramisu | M | 2 dòng |

- Topping đang bán: Trân châu đen (5.000 đ), Kem cheese (10.000 đ), **Thêm shot espresso** (10.000 đ). Topping espresso chỉ hợp với cà phê.
- Dòng đơn đã bán theo size: Cà phê có 5 dòng size L; Trà và Bánh chỉ có size M.
- Hiện **không lưu luật nào** về topping hay size theo danh mục:
  - Bảng `DanhMuc` chỉ có `MaDanhMuc` và `TenDanhMuc`.
  - `Topping` dùng chung cho mọi món.
  - Khi tạo đơn, `DonHangService.TaoChiTiet` chỉ kiểm topping có tồn tại và còn bán.
- Web admin (form Tạo / Sửa đơn): mọi món đều hiện ô chọn topping và ô Kích cỡ.
- Tablet (`02-Flutter-Tablet`, chỉ đọc, không sửa ở đây):
  - Ẩn topping khi tên danh mục có chữ "bánh" (`Mon.isDrink`). Đây là đoán theo tên, không theo luật của quán.
  - Size mặc định là M.

## 3. Phương án đề xuất: lưu luật trên danh mục

**Thêm 2 cột vào `DanhMuc`:**

| Cột | Kiểu | Ý nghĩa |
|---|---|---|
| `ChoThemTopping` | `BIT NOT NULL DEFAULT 0` | Món thuộc danh mục này được chọn topping |
| `ChoChonSizeL` | `BIT NOT NULL DEFAULT 0` | Món thuộc danh mục này được có thêm Size L. Tắt thì món chỉ có Size M (size cố định, không hiện ô chọn size) |

**Lý do chọn đặt luật trên danh mục (không đặt trên từng món, không gắn topping với danh mục):**
- Đúng như chủ quán diễn đạt: luật theo loại món.
- Món mới tự theo danh mục, không phải nhớ tick lại cho từng món.
- Thay đổi ít nhất: chỉ thêm 2 cột vào một bảng. Không cần bảng nối topping ↔ danh mục, trừ khi sau này mỗi danh mục dùng bộ topping riêng (xem câu hỏi 4.2).

**Thứ tự triển khai** (mỗi bước một commit, backend tách riêng web):

1. **CSDL:**
   - Thêm 2 cột vào `database/QuanCaPheDB.sql`, cập nhật `Data/Entities.cs` và `AppDbContext`.
   - Viết script vá riêng cho CSDL đang chạy (`database/LuatTheoDanhMuc_<ngày>.sql`). Script này đặt giá trị theo câu trả lời ở mục 4 và tắt giá Size L của các danh mục không cho L. Tắt là `DangApDung = 0`, không xóa, vì đơn cũ còn tham chiếu.
2. **API (`openapi.yaml` sửa trước):**
   - `DanhMuc` / `DanhMucRequest` có thêm `choThemTopping`, `choChonSizeL`.
   - `Mon` trả kèm 2 cờ này để web và tablet không phải đoán theo tên.
   - Thêm / sửa món: danh mục không cho L mà gửi giá L đang bán → 400.
   - Tạo / sửa đơn: món thuộc danh mục không cho topping mà gửi topping → 422 `TOPPING_KHONG_AP_DUNG`.
   - Đổi danh mục của món sang danh mục không cho L: tắt giá L của món đó, hoặc báo lỗi (xem câu hỏi 4.4).
3. **Web admin:**
   - Form Danh mục: thêm 2 ô tick "Cho thêm topping", "Có Size L".
   - Form Món: ẩn khối Size L khi danh mục không cho; đổi danh mục thì khối size đổi theo.
   - Form Tạo / Sửa đơn: ẩn phần "Topping thêm" khi món không cho topping. Món chỉ có Size M thì không hiện ô Kích cỡ, chỉ ghi "Size M".
   - Bảng món: không đổi.
4. **Tablet:** nằm ngoài phạm vi sửa ở đây. Cần báo nhóm tablet:
   - Thay `isDrink` (đoán theo tên) bằng cờ `choThemTopping` từ API.
   - Ẩn ô chọn size khi món chỉ có 1 size.

   Nếu backend chặn trước mà tablet chưa sửa, tablet vẫn cho khách chọn topping cho cà phê rồi **bị lỗi 422 khi gửi đơn**. Vì vậy hai bên nên phát hành cùng lúc, hoặc backend chỉ bật phần chặn sau khi tablet đã cập nhật.
5. **Dữ liệu cũ:** đơn đã bán giữ nguyên, gồm 13 dòng có topping và 5 dòng cà phê size L. Báo cáo bán chạy không đổi.

## 4. Câu hỏi cần chủ quán chốt trước khi làm

1. **"Trà sữa" là cả danh mục Trà hay chỉ món Trà sữa?** Hiện danh mục Trà có cả Trà sữa và Trà đào cam sả. Có 3 cách:
   - Bật topping cho cả danh mục Trà, tức Trà đào cũng được thêm topping.
   - Tách thành danh mục mới "Trà sữa".
   - Đặt cờ topping trên từng món thay vì trên danh mục.
2. **Topping "Thêm shot espresso"** chỉ hợp với cà phê. Nếu cà phê không được thêm topping thì cho topping này ngừng bán, hay cà phê được phép thêm riêng topping này?
3. **Size L của cà phê:** Bạc xỉu, Cà phê đen, Cà phê sữa đá đang bán Size L. Có tắt hết Size L của cà phê không (đơn cũ giữ nguyên)? Bánh chỉ Size M; Trà giữ M và L?
4. **Đổi danh mục của một món** sang danh mục không cho Size L: tự tắt giá L (có báo trước trong form), hay chặn đến khi người dùng tự bỏ tick L?
5. **Món không chọn size** (cà phê, bánh): hóa đơn và bếp vẫn ghi "Size M", hay bỏ hẳn chữ size?

## 5. Liên quan

- Mục **CN-11** ("topping hiện cho mọi món") trong `docs/ra-soat-tong-the/luong-2-chuc-nang.md` sẽ được giải quyết bằng phân tích này.
- Các luật đã chốt cùng ngày: tên size "Size M" / "Size L"; mọi món bắt buộc có Size M; bỏ size S.
