# Đề xuất cho nhóm Backend: nghiệp vụ kho, hủy đơn, báo cáo, phiên đăng nhập

Ngày lập: 26/11/2026 — nhóm Web Admin. Nguồn: rà soát toàn bộ luồng web admin, đối chiếu mã `01-Backend-api`
(`DonHangService`, `BaoCaoController`, `KhoService`, `sp_ThanhToanVaTruKho`, `Common/Security.cs`).

Web đã tự xử lý phần hiển thị (xem cuối tài liệu). Các mục dưới đây **chỉ backend sửa được**. Mục ghi "(cần thử lại)"
là suy ra từ đọc mã, chưa tái hiện trên máy chạy thật.

## Trạng thái sau đợt cải tiến 28/11 – 01/12/2026

Từ 28/11/2026 nhóm web được sửa thẳng backend (`01-Backend-api`), nên các mục dưới đây đã được làm trong đợt cải tiến theo module
(`docs/ke-hoach-cai-tien-chuc-nang.md`), trừ những mục chủ quán quyết định không làm. Bảng gốc phía dưới giữ nguyên để tra cứu.

| # | Trạng thái | Việc / commit backend | Ghi chú |
|---|---|---|---|
| B1 | **Đã làm** | 5C.4 — `007d620` | Trừ kho lúc **bắt đầu pha** (chủ quán Q3); thu tiền không trừ kho |
| B2 | **Đã làm** | 5C.5 — `793e353` | Chủ quán Q4: hủy đơn đã bị trừ (luật cũ) mà chưa pha → tự trả kho, loại `HoanKhoHuyDon` (P14) |
| B3 | **Đã làm** | 5C.4 / 5C.7 — `007d620` | Thiếu nguyên liệu lúc bắt đầu pha → 422 `HET_NGUYEN_LIEU`; `CHECK (SoLuongTon >= 0)`. Không giữ chỗ nguyên liệu cho đơn chờ (chỉ kiểm lúc pha) |
| B4 | **Đã làm** | 5C.2 — `8dfbe8f` | Hủy / đổi hình thức cập nhật có điều kiện, 0 dòng → 409. Còn khe vài ms giữa lần hỏi lại và lần hủy — chủ quán P20 giữ nguyên |
| B5 | **Đã làm** | 6.1 — `6cef0f4` | Thêm `tienHoan` (trừ vào ngày hoàn, Q7 / P16–P17); `soDonHuy` giữ theo giờ tạo (P18) |
| B6 | **Đã làm** | 0.5 — `deb753a` | Mọi mốc giờ là giờ Việt Nam (UTC+7) không phụ thuộc máy chủ |
| B7 | Không làm | — | Chủ quán Q8: giữ giờ thu tiền |
| B8 | **Đã làm** | 1.2 — `c25c302` | Đổi / đặt lại mật khẩu làm token cũ hết hiệu lực (claim `pv`) |
| B9 | **Đã làm** | 2.1 — `14186f4` | `coCongThuc` cho từng size và topping; món mới bắt buộc có công thức (Q1 / P4) |
| B10 | Không làm | — | Cơ chế mới (kế hoạch mục 12); web có banner đơn treo + Hủy đơn |
| B11 | Không làm | — | Cơ chế bảo mật mới (kế hoạch mục 12) |
| B12 | **Đã làm** | 5C.11 — `99f5f17` | Thủ tục `THROW`; API chỉ trả câu lỗi nghiệp vụ, lỗi SQL khác → 500 |
| B13 | **Đã làm** | 3.1 — `ae6ddde` | Xuất hủy trừ tồn có điều kiện, thiếu → 422 |
| B14 | **Đã làm** | 2.4 — `5d1d20b`, 3.7 | Lưu công thức có nguyên liệu ngừng dùng → 422 `NGUYEN_LIEU_NGUNG_DUNG`; không cho ngừng dùng nguyên liệu còn trong công thức đang bán (P7, P8) |

Phần "Web đã làm (26/11/2026)" ở cuối tài liệu có 3 ý **đã lỗi thời**: hộp Hủy đơn nay nói ảnh hưởng kho theo luật mới (5C.6, hệ thống tự trả kho khi cần);
đơn chưa thu vẫn in "HÓA ĐƠN THANH TOÁN" (chủ quán bỏ "phiếu tạm tính"); chỉ sửa được đơn chưa thu và **Chờ phục vụ** (P15).

## Mức cao

| # | Vấn đề | Hậu quả | Đề xuất |
|---|---|---|---|
| B1 | Kho chỉ bị trừ trong `sp_ThanhToanVaTruKho` (lúc **thu tiền**), trong khi đơn được phép pha / phục vụ trước khi thu | Đơn đã pha rồi bị hủy (khách bỏ về) → nguyên liệu **không bao giờ bị trừ**, kho cao hơn thực tế | Trừ kho khi đơn chuyển sang `PREPARING` (hoặc `SERVED`), thu tiền không trừ lại; hoặc khi hủy đơn đã `PREPARING`/`SERVED` mà chưa thu thì trừ kho. Cần chủ quán chốt thời điểm |
| B2 | Hủy đơn `PAID` không cộng lại kho, kể cả khi đơn **chưa pha** (`WAITING`) | Kho hụt "ảo" | Khi hủy đơn `PAID` + `WAITING`: cộng lại kho + ghi `LichSuKho` loại hoàn (ví dụ `HoanKhoHuyDon`) |
| B3 | Đặt món chỉ so với tồn hiện tại, không trừ phần của các đơn `PENDING` khác; SP trừ kho không kiểm tra tồn, cột `SoLuongTon` không có `CHECK >= 0` | Giờ đông nhận quá số ly pha được → **tồn âm** | Giữ chỗ nguyên liệu cho đơn đang chờ, hoặc kiểm tra lại tồn trong SP và trả 422 `HET_NGUYEN_LIEU` khi thu tiền |
| B4 | `Huy()` đọc đơn rồi `SaveChanges` không điều kiện (cần thử lại) | Thu tiền và hủy cùng lúc → đơn đã thu thành `CANCELLED` mà **`DaHoanTien = false`** | Cập nhật có điều kiện theo trạng thái đã đọc (như `SuaMon` / `DoiTrangThaiPhucVu`), 0 dòng → 409 |
| B5 | Hoàn tiền chuyển đơn sang `CANCELLED` nên doanh thu của **ngày đã thu bị giảm về sau**; `soDonHuy` tính theo giờ tạo, `soDonHoanTien` theo giờ hoàn | Báo cáo của ngày đã chốt tự thay đổi, không khớp sổ quỹ | Giữ doanh thu gốc ở ngày thu, ghi hoàn tiền là khoản trừ ở **ngày hoàn** (thêm `tienHoan` vào `bao-cao/doanh-thu`) |
| B6 | Mọi mốc giờ dùng `DateTime.Now` của máy chủ, JSON không kèm múi giờ; web gửi giờ máy khách | Máy chủ chạy UTC (cloud) → "Hôm nay", báo cáo lệch 7 giờ | Cố định múi giờ Việt Nam (UTC+7) phía máy chủ, hoặc trả/nhận ISO 8601 có offset; ghi vào `openapi.yaml` |

## Mức trung bình

| # | Vấn đề | Đề xuất |
|---|---|---|
| B7 | `gio-cao-diem` gom theo **giờ thu tiền**, không theo giờ khách đặt | Gom theo `ThoiGianTao` (hoặc thêm tham số `theo=tao|thu`) |
| B8 | Đặt lại mật khẩu không làm token cũ mất hiệu lực (chỉ kiểm tra `TrangThai`, `DaXoa`, `VaiTro`) | Thêm "phiên bản bảo mật" của tài khoản vào token, tăng khi đổi mật khẩu |
| B9 | `MonDto` không cho biết món-size **có công thức** hay không; món không có công thức được coi là đủ nguyên liệu và bán không trừ kho | Thêm `coCongThuc` cho từng size trong `kichThuoc[]` (và cho topping) để web gắn nhãn "Chưa có công thức" trên danh sách |
| B10 | Đơn `PENDING` không bao giờ thu tiền nằm mãi (giữ số nhận món, làm sai "chờ thanh toán") | Tùy chọn tự hủy đơn treo sau N giờ (lý do "Quá hạn chưa thu"), hoặc API chốt cuối ngày |

## Mức thấp

| # | Vấn đề | Đề xuất |
|---|---|---|
| B11 | `POST don-hang` cho phép gọi không cần đăng nhập và không giới hạn số lần | Giới hạn số request theo IP / mã tablet |
| B12 | `ThanhToan` đổi `SqlException.Message` thành 409, có thể lộ câu lỗi SQL thô (cần thử lại) | Chỉ dùng câu của `RAISERROR`, lỗi khác trả câu cố định |
| B13 | `xuat-huy` kiểm tra tồn rồi mới ghi, không khóa dòng | Cập nhật có điều kiện `SoLuongTon >= @soLuong` |
| B14 | Nguyên liệu "ngừng sử dụng" vẫn bị trừ theo công thức | Cảnh báo / chặn khi lưu công thức có nguyên liệu ngừng sử dụng |

## Web đã làm (26/11/2026, không đổi hợp đồng API)

- Hộp **Hủy đơn** nói rõ ảnh hưởng tới kho theo từng trường hợp (đã thu + chưa pha → gợi ý nhập lại kho; chưa thu + đã pha → gợi ý xuất hủy).
- **Đơn treo**: thông báo số đơn chưa thu từ trước hôm nay + nút lọc ra các đơn đó.
- Đơn chưa thu in **"PHIẾU TẠM TÍNH"** thay cho "Hóa đơn thanh toán".
- Sửa đơn đang chuẩn bị: nhắc báo lại pha chế; ghi chú tổng chính thức do hệ thống tính lại.
- Hộp **Công thức**: cảnh báo công thức trống (bán không trừ kho) và nguyên liệu đã ngừng sử dụng.
- Trang **Kho**: ghi chú "Tồn âm — cần kiểm kê lại".
- Trang **Tài khoản**: hiện tài khoản bị khóa (nhãn "Bị khóa") để mở khóa hoặc xóa.
- **Phiên đăng nhập**: vai trò và giờ hết hạn đọc từ token; báo trước 10 phút khi sắp hết hạn, hết hạn thì tự đăng xuất.
