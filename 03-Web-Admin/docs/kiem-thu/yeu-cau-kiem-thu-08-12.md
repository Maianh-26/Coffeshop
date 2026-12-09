# Yêu cầu kiểm thử — đợt sửa 08/12/2026 (web admin)

> Người chạy: Codex (hoặc người test). Chạy **toàn bộ** file `docs/kiem-thu/test-case-web-admin-08-12-2026.xlsx`
> (54 test case: Món 19 · Danh mục 4 · Topping 5 · Kho 17 · Đơn hàng 6 · Giao diện chung 3) trên **CSDL kiểm thử**
> `QuanCaPheDB_KiemThu`, tạo từ file `tests/du-lieu-mau/QuanCaPheDB_KiemThu.sql`.
> Quy trình nghiệp vụ đúng nằm ở `docs/quy-trinh-nghiep-vu-chuan.md`.

## 1. Vì sao lần chạy 09/12 gần như toàn bộ bị chặn

- CSDL `QuanCaPheDB_KiemThu` lần trước được tạo **ngày 02/12**, trước các bản vá 03–08/12, nên **thiếu cột `NguyenLieu.LoaiHang`**
  và các thay đổi khác. Backend 08/12 đọc cột này nên `GET /api/v1/mon`, `/topping`, `/nguyen-lieu`, `/danh-muc` đều trả **HTTP 500**.
- Đó là lỗi **môi trường**, không phải lỗi web. Kết quả "Bị chặn" của lần đó không dùng được.
- File SQL mới đã được chạy thử ngày 09/12/2026: backend trỏ vào CSDL này trả 200 cho `mon`, `topping`, `nguyen-lieu`,
  `danh-muc`, `don-hang`, `khuyen-mai`, `nguoi-dung`, `lich-su-kho`, `bao-cao/mon-ban-chay`; đăng nhập được cả `quanly` lẫn `nhanvien`.

## 2. File SQL kiểm thử

| File | Nội dung |
|---|---|
| `tests/du-lieu-mau/QuanCaPheDB_KiemThu.sql` | **File cần chạy.** Bản sao đầy đủ `01-Backend-api/database/CoffeeShopDB_Final.sql` (cấu trúc + dữ liệu gốc, đổi tên CSDL thành `QuanCaPheDB_KiemThu`) + dữ liệu tiền điều kiện ở dưới. Tự xóa và tạo lại CSDL `QuanCaPheDB_KiemThu`; không đụng `QuanCaPheDB` thật. File sinh tự động, **không sửa tay**. |
| `tests/du-lieu-mau/du-lieu-tien-dieu-kien.sql` | Phần dữ liệu thêm cho các test case cần dữ liệu đặc biệt (mục 4). Chỉ thêm, không sửa dữ liệu gốc. |
| `tests/du-lieu-mau/tao-db-kiem-thu.ps1` | Sinh lại `QuanCaPheDB_KiemThu.sql` từ hai file trên rồi chạy nó. Khi Final thay đổi, chạy lại script này. |

Ngày trong dữ liệu tiền điều kiện (hạn lô, giờ tạo đơn) **tính theo ngày chạy file SQL**. Vì vậy phải tạo lại CSDL
**ngay trong ngày kiểm thử**, không dùng lại CSDL tạo từ hôm trước.

## 3. Chuẩn bị môi trường (bắt buộc, làm đúng thứ tự)

Chạy trong PowerShell từ `C:\dev\Coffeshop\03-Web-Admin`.

1. **Tắt backend cũ đang chiếm cổng 3100** (lần trước có một `CoffeeShop.Api.exe` vẫn chạy và trỏ vào CSDL cũ):

   ```powershell
   Get-NetTCPConnection -LocalPort 3100 -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }
   ```

2. **Tạo lại CSDL kiểm thử** (khoảng 1 phút; cuối cùng in "Đã thêm dữ liệu tiền điều kiện cho file test case 08/12."):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\du-lieu-mau\tao-db-kiem-thu.ps1
   ```

   Cách khác: mở `tests\du-lieu-mau\QuanCaPheDB_KiemThu.sql` trong SSMS → Execute, hoặc
   `sqlcmd -S . -E -C -I -b -f 65001 -i tests\du-lieu-mau\QuanCaPheDB_KiemThu.sql`.

3. **Kiểm tra CSDL đúng bản mới.** Phải ra `LoaiHang = 1`, `SinhTo = 1`, `DonHomNay = 2`:

   ```powershell
   sqlcmd -S . -E -C -W -d QuanCaPheDB_KiemThu -Q "SELECT (SELECT COUNT(*) FROM sys.columns WHERE name='LoaiHang' AND object_id=OBJECT_ID('NguyenLieu')) AS LoaiHang, (SELECT COUNT(*) FROM DanhMuc WHERE TenDanhMuc=N'Sinh tố') AS SinhTo, (SELECT COUNT(*) FROM DonHang WHERE CAST(ThoiGianTao AS date)=CAST(DATEADD(HOUR,7,SYSUTCDATETIME()) AS date)) AS DonHomNay"
   ```

4. **Chạy backend** (code hiện tại của nhánh `web-admin`) ở cổng 3100, trỏ vào CSDL kiểm thử. Mở cửa sổ PowerShell khác,
   chạy **từ thư mục backend** (để backend đọc đúng `appsettings.json` của nó):

   ```powershell
   cd C:\dev\Coffeshop\01-Backend-api; dotnet run --no-launch-profile -- --urls http://localhost:3100 "--ConnectionStrings:QuanCaPheDB=Server=.;Database=QuanCaPheDB_KiemThu;Trusted_Connection=True;TrustServerCertificate=True"
   ```

   Cửa sổ phải in `Content root path: C:\dev\Coffeshop\01-Backend-api` và `Now listening on: http://localhost:3100`.

5. **Chạy web admin** trỏ vào backend kiểm thử: tạm sửa `wwwroot/appsettings.json` → `"BaseUrl": "http://localhost:3100/"`
   (**không commit** thay đổi này), rồi `dotnet run --project CoffeeShop.Admin.csproj` và mở http://localhost:5101.

6. **Kiểm tra nhanh API trước khi test.** Đăng nhập `quanly` / `QuanLy@123`, mở lần lượt Món, Danh mục, Topping, Kho:
   cả 4 bảng phải có dữ liệu (40 món, 5 danh mục, 12 topping, 63 hàng kho). Nếu còn bảng trống / API 500:
   **dừng**, ghi lỗi môi trường vào báo cáo (mục 7), **không** đánh "Bị chặn" hàng loạt vào file Excel.

Tài khoản: `quanly` / `QuanLy@123` (Quản lý), `nhanvien` / `NhanVien@123` (Nhân viên).

## 4. Dữ liệu dùng cho từng test case

Tên trong file Excel đôi khi viết gọn. Dùng đúng dữ liệu dưới đây (đã có sẵn trong CSDL kiểm thử trừ khi ghi "tự tạo").

| Test case | Dữ liệu dùng |
|---|---|
| MON-01, MON-02 | Danh mục **Bánh ngọt** (kiểu Bán sẵn). Món "Bánh Flan" tự tạo ở MON-02 |
| MON-03 | Đã có **Bánh Tiramisu**; tự tạo "Bánh Bông Lan" |
| MON-04 | Nhập kho "Bánh Flan" 10 cái, Hết hạn ngày = **hôm nay + 3 ngày** |
| MON-06 | Món bánh bất kỳ, ví dụ **Bánh Tiramisu** |
| MON-08 | Danh mục **Trà sữa**, tên món mới tùy ý |
| MON-09, MON-10 | **Trà sữa Hạt dẻ nướng**: nguyên liệu "Siro Hạt dẻ nướng" tồn 0 → món phải hiện "Tạm hết" |
| MON-11 | Món bất kỳ, ví dụ **Cà phê muối** (nhớ đổi lại Đang bán ở bước 2) |
| MON-12 | Trước khi xóa, Sửa "Bánh Flan caramel" (tên sau MON-05) về lại **Bánh Flan**, rồi xóa **Bánh Flan** |
| MON-13 | **Cà phê sữa đá** — chỉ nằm trong đơn **#3** đã thu, đã phục vụ hôm nay; có trong Món bán chạy hôm nay |
| MON-14 | **Trà sữa truyền thống** — nằm trong đơn **#4** chưa thu, chờ phục vụ (báo lỗi phải kèm mã đơn 4). Đơn #2 (04/12, chưa thu) chứa Americano đá và Bánh Bông lan trứng muối |
| MON-15 | Món pha chế bất kỳ, ví dụ **Cà phê đen đá** |
| MON-16 | **Americano đá** |
| MON-17 | "Bạc xỉu" trong file = món **Bạc xỉu đá**; đổi tên thành "Americano đá" |
| MON-18 | Hàng kho **Bột Cacao nguyên chất** |
| MON-19 | Thêm lại **Bánh Flan** (đã xóa ở MON-12) |
| DM-01 | Tên danh mục mới tùy ý |
| DM-02 | **Cà phê** (còn món) |
| DM-03 | **Trà sữa** (còn món) |
| DM-04 | **Sinh tố** (danh mục trống, có sẵn) |
| TOP-01 | Nguyên liệu pha chế **Trân châu đen** (gam), tên topping mới tùy ý (ví dụ "Trân châu sợi") |
| TOP-03, TOP-04, UI-02 | Topping **Hạt chia** |
| TOP-05 | Chỉ xóa **topping vừa tạo ở TOP-01**. Không xóa Hạt chia (UI-02 cần), không dùng Trân châu đen / Trân châu trắng (3Q) — đang nằm trong đơn #4 chưa xong |
| KHO-02 | Tự tạo "Đào ngâm" (gam) ở KHO-01; Hết hạn ngày = **hôm nay** (file ghi 09/12) |
| KHO-04 | Hết hạn ngày của lô thứ hai = **hôm nay + 21 ngày** (file ghi 30/12); "Hạn gần nhất" phải là hạn lô 1 |
| KHO-07 | **Bột Matcha Nhật Bản**: có lô 500 g hết hạn sau **2 ngày** → "Sắp hết hạn" |
| KHO-08 | **Đào ngâm đóng hộp**: có lô 1.000 gram **hết hạn hôm qua**, còn nguyên → "Có hàng hết hạn". Thử "pha đơn không trừ lô này": tạo đơn **Trà đào cam sả** → Bắt đầu chuẩn bị → tab Lịch sử kho: dòng trừ Đào ngâm đóng hộp **không** thuộc lô hết hạn; rồi Xuất hủy lô hết hạn |
| KHO-10 | Lọc "Sắp hết hạn" → có **Bột Matcha Nhật Bản** (và "Đào ngâm" tự tạo ở KHO-02 nếu hạn hôm nay). Lọc "Có hàng hết hạn" → có **Vải ngâm đóng hộp** (lô hết hạn 2 ngày trước; lô Đào ngâm đóng hộp đã bị xuất hủy ở KHO-08) |
| KHO-12 | Hàng kho **Bánh Tiramisu** (hàng bán sẵn của món bánh) |
| KHO-13 | **Hạt cà phê Robusta** (nằm trong công thức) |
| KHO-14 | **Bột Vani** (không nằm trong công thức nào) |
| KHO-15 | **Bột Quế** (không nằm trong công thức nào; đổi lại Đang sử dụng sau khi kiểm tra). Nguyên liệu đang nằm trong công thức món đang bán sẽ bị chặn ngừng sử dụng — đó là đúng luật, không dùng cho test case này |
| KHO-16 | **Bột Cacao nguyên chất** (gõ "bột cacao nguyên chất") |
| KHO-17 | "Sữa tươi" trong file = hàng **Sữa tươi thanh trùng không đường**; đổi tên thành "Bột Cacao nguyên chất" |
| DON-01, DON-04 | **Cà phê đen đá**, **Bánh Tiramisu**. Phần "kèm giá gốc" chỉ kiểm được khi có khuyến mãi đang chạy: dữ liệu gốc có **SALE1212** (giảm 15%, 11–12/12/2026); ngày khác ghi phần này vào "Kiểm tra một phần" |
| DON-02, DON-03 | **Trà sữa truyền thống** (Size M / L), topping bất kỳ |
| DON-05 | Đơn **#4** (chưa thu, chờ phục vụ, tạo hôm nay) |
| DON-06 | Món đã xóa ở MON-12 |

## 5. Thứ tự chạy

Chạy theo thứ tự trong file Excel (Món → Danh mục → Topping → Kho → Đơn hàng → Giao diện chung). Các chuỗi phụ thuộc:

- MON-02 → MON-04, MON-05 → MON-12 → MON-19, DON-06 (DON-06 chạy trước MON-19 thì mới không thấy Bánh Flan; nếu đã chạy MON-19 thì kiểm DON-06 bằng "Bánh Bông Lan" sau khi xóa nó).
- KHO-01 → KHO-02 → KHO-04 → KHO-05, KHO-06.
- TOP-01 → TOP-05.
- KHO-10 chạy sau KHO-08 vẫn có dữ liệu (lô hết hạn của Vải ngâm đóng hộp).
- Test case nào **đổi trạng thái** (MON-11, KHO-15) thì trả về như cũ ngay sau khi kiểm tra.
- Muốn chạy lại từ đầu: làm lại mục 3 bước 2 (tạo lại CSDL), không sửa dữ liệu bằng tay.

## 6. Cách ghi kết quả vào file Excel

- Ghi đè hai cột **"Lỗi phát sinh"** và cột kết quả; đổi tiêu đề cột kết quả thành `Kết quả kiểm thử dd/MM/yyyy` theo ngày chạy.
  **Không sửa** các cột Mã, Chức năng, Tiền điều kiện, Các bước test, Kết quả mong đợi.
- Cột kết quả chỉ dùng một trong bốn giá trị:
  - **Đạt** — đúng hết "Kết quả mong đợi"; để trống "Lỗi phát sinh".
  - **Không đạt** — sai ít nhất một điểm. "Lỗi phát sinh" ghi: bước sai · thấy gì thực tế · câu báo trên màn hình / mã HTTP nếu có.
  - **Kiểm tra một phần** — chỉ kiểm được một phần; ghi rõ phần nào chưa kiểm và vì sao.
  - **Bị chặn** — chỉ khi một test case **khác** hỏng làm test case này không chạy được (ghi mã test case gây chặn).
    Lỗi môi trường (CSDL, backend, cổng) không phải "Bị chặn": dừng và báo theo mục 3 bước 6.
- Ảnh chụp màn hình (nếu có) lưu ở `.playwright-mcp/` (không commit), tên file bắt đầu bằng mã test case.

## 7. Báo cáo sau khi chạy

Gửi lại: số Đạt / Không đạt / Kiểm tra một phần / Bị chặn; danh sách test case **Không đạt** kèm "Lỗi phát sinh";
lỗi console trình duyệt (đỏ) gặp trong lúc chạy; commit đang thử (`git log -1 --oneline`).

## 8. Không được làm

- Không chạy gì lên CSDL thật `QuanCaPheDB`; mọi thao tác chỉ trên `QuanCaPheDB_KiemThu`.
- Không sửa code, không sửa file SQL, không commit `wwwroot/appsettings.json` đã trỏ sang cổng 3100.
- Không tự sửa dữ liệu bằng SQL để "làm cho đạt"; thiếu dữ liệu thì ghi "Kiểm tra một phần" và báo lại.
