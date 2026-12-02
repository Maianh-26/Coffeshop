# Kế hoạch tối ưu dữ liệu lớn (~1 triệu đơn / năm) — bản 2

Ngày lập: 01/12/2026 · Nhánh: `web-admin` (02cf690) · Áp dụng cho `01-Backend-api` + `03-Web-Admin`.
Thay cho mục "Kế hoạch cải thiện" của báo cáo chịu tải 23/11 (đo trên code **trước** Module 3–7).

---

## 0. Nguyên tắc (người dùng chốt 01/12/2026)

1. **Tối ưu thật, logic rõ, code sạch.** Mỗi đầu việc nhỏ nhất có thể, không code thừa / code chết / hàm trùng. Ưu tiên thay đổi ở CSDL (index, view) khi nó giải quyết được mà không phải viết thêm C#.
2. **Không tự đổi chức năng.** Đầu việc nào làm khác đi kết quả người dùng thấy (số liệu, câu chữ, nhịp làm mới, giới hạn mới, API mới) → **dừng, hỏi**, ghi ở mục 6. Đầu việc trong kế hoạch được đánh dấu rõ: **Không đổi chức năng** hoặc **Cần duyệt**.
3. **Kiểm chứng trước, làm sau.** Mọi lựa chọn kỹ thuật dưới đây đã thử trên DB thử 1 triệu đơn (mục 2). Mỗi đầu việc có **số đích** và **cách đối soát**; không đạt số đích thì không commit, quay lại phân tích kế hoạch thực thi chứ không đoán.
4. Quy trình mỗi đầu việc giữ như `ke-hoach-cai-tien-chuc-nang.md`: skill → làm → build 0 lỗi 0 cảnh báo → agent review → kịch bản kiểm thử → commit một dòng + push.

Tài liệu tham chiếu đã đọc:
- Skill `dotnet-data:optimizing-ef-core-queries` (phân trang, index theo thứ tự cột, không bọc hàm quanh cột, tách truy vấn khi `Include` lặp, `ExecuteUpdate`, DbContext không chạy chồng).
- Microsoft Learn: *Efficient querying* (EF Core), *Pagination*, *Single vs split queries*; SQL Server: *Create indexed views* (điều kiện SET, `NOEXPAND` ở bản không phải Enterprise), *Transaction locking and row versioning guide* (RCSI: lệnh UPDATE vẫn lấy khóa U trên dòng cần sửa → cập nhật có điều kiện vẫn đúng).

---

## 1. Nghiệp vụ phải giữ nguyên (đối chiếu mỗi đầu việc)

| Mã | Luật | Chỗ trong code |
|---|---|---|
| Q3 | Trừ kho lúc **bắt đầu pha**, một transaction, thiếu thì không trừ gì; đơn đã trừ theo luật cũ không trừ lần hai | `sp_BatDauPhaVaTruKho` |
| Q4/P14 | Hủy đơn Chờ phục vụ đã bị trừ (luật cũ) → trả kho, ghi `HoanKhoHuyDon` | `DonHangService.HoanKho` |
| 5C.1/5C.2 | Thu tiền / hủy / đổi trạng thái = cập nhật **có điều kiện**, 0 dòng → 409 | `sp_ThanhToan`, `CapNhatCoDieuKien` |
| Q7/P16–P18 | Tiền đã thu theo **giờ thu**, gồm cả đơn sau đó hoàn; tiền hoàn trừ vào **ngày hoàn**; đơn tạo/chờ/hủy đếm theo **giờ tạo** | `BaoCaoController` |
| Kho | Dự báo = tiêu hao 7 ngày gần nhất (trừ phần hoàn kho), "sắp hết" = tồn ≤ mức cảnh báo hoặc còn ≤ 2 ngày | `KhoService.DanhSach` |
| Đơn mới | Mốc "đơn đã thấy" = mã đơn lớn nhất; báo đơn tablet (`maNguoiDung = null`) có mã lớn hơn mốc | `Orders.CheckNewOrders` |
| Lọc | Bộ lọc thời gian dùng chung: Hôm nay · 24 giờ · 7 ngày · 30 ngày · Chọn khoảng (không có "Tất cả") | `DatePresets` |

---

## 2. Bằng chứng đã đo (DB thử `QuanCaPheDB_Bench`, 1.005.413 đơn, 5.063.946 dòng kho, 01/12/2026)

| Thử nghiệm | Trước | Sau | Kết luận |
|---|---|---|---|
| Tra `LichSuKho` theo mã đơn (thủ tục bắt đầu pha, hoàn kho) | 98.475 trang đọc · 1,9 s nguội / 0,4 s nóng | 6–12 trang · ~1 ms | Index gọn `(MaDonHang)`: **~70 MB**/năm (đo lúc còn bộ lọc IS NOT NULL; bỏ lọc ở review T1.1 vì không bớt dòng). Bản có `LoaiGiaoDich` + INCLUDE nặng 290 MB mà không nhanh hơn → bỏ |
| Dự báo kho 7 ngày (`LoaiGiaoDich IN (2 loại) AND ThoiGian >= …`) với index cũ `(LoaiGiaoDich, ThoiGian DESC, MaLichSu DESC) INCLUDE (MaNguyenLieu, SoLuongThayDoi)` | 39.809 trang · 1,4 s | — | **Index cũ không dùng được cho `IN`**: kế hoạch thực thi chỉ tìm theo `LoaiGiaoDich`, `ThoiGian` thành điều kiện lọc dần trên cả 5 triệu dòng. Cùng index, lọc **1** loại thì 761 trang → lỗi nằm ở tổ hợp `IN` + cột giảm dần, không phải thiếu INCLUDE |
| Cùng truy vấn `IN`, index `(LoaiGiaoDich, ThoiGian)` **tăng dần**, INCLUDE giống hệt | — | 761 trang · 45 ms | Đổi chiều cột là đủ, **không sửa code C#**. Viết lại thành `UNION ALL` 2 loại cũng đạt 765 trang nhưng phải sửa code → không chọn |
| Indexed view doanh thu (ngày, giờ, hình thức) — 365 ngày | 5.147 trang · 671 ms | 74 trang · 10 ms | Khớp bảng gốc từng đồng: 113.105.591.850 đ / 951.030 đơn |
| Indexed view món theo ngày — top món 365 ngày | 2,4–9,4 s (đo 23/11) | 27 trang · 5 ms | 4.384 dòng / năm |
| Chi phí ghi khi thu tiền (có 2 view) | — | +8 trang, ~5 ms | Không đáng kể |
| Dựng view lần đầu trên 1 triệu đơn | — | 1,2 s + 4 s | Chạy một lần trong script vá |
| Ghi vào `DonHang` khi có view, phiên `ARITHABORT OFF` (giống kết nối của EF) | — | Ghi được | `DonHang` vốn đã có index lọc đòi `QUOTED_IDENTIFIER ON` → view không thêm ràng buộc mới |

Trạng thái CSDL thật `QuanCaPheDB`: **đã chạy** `ToiUuHieuNang_20261123.sql` + `ToiUuDuLieuLon_20261201.sql` ngày 02/12 (T1.3); `READ_COMMITTED_SNAPSHOT` tắt.
DB thử được dựng lại ở T0.1 theo schema hiện tại (`sp_BatDauPhaVaTruKho`); từ T1.1 có đúng 4 index `LichSuKho` của kế hoạch.

---

## 3. Bảng đầu việc

| Mã | Việc | Phía | Đổi chức năng? | Phụ thuộc | Trạng thái |
|---|---|---|---|---|---|
| T0.1 | Dựng lại DB thử theo schema hiện tại + đo mốc | Script đo | Không | — | **Xong 01/12**: mốc ở `01-Backend-api/docs/do-hieu-nang/README.md` (Đợt 3), `ket-qua-moc-20261201.tsv`; đối soát kho KHỚP, báo cáo 30/11 = API |
| T1.1 | Index `LichSuKho` (mã đơn + 3 index tăng dần) | CSDL | Không | T0.1 | **Xong 01/12**: `ToiUuDuLieuLon_20261201.sql`; pha 426 → 19 ms, hủy 410 → 13, lịch sử kho Hôm nay 799 → 10; đồng thời 25/25 ĐẠT |
| T1.2 | Bật `READ_COMMITTED_SNAPSHOT` | CSDL | Không | T1.1 | **Không làm (đo 01/12)**: 0 deadlock, 0 lỗi cả khi tắt; bật không thấy lợi (lượt bật còn chậm hơn 7–20%) |
| T1.3 | Chạy script vá lên CSDL thật | CSDL thật | Không | T1.1 | **Xong 02/12 (người dùng cho phép)**: sao lưu `QuanCaPheDB_truoc_ToiUu_20261202.bak` (VERIFYONLY hợp lệ), chạy 2 script; 23 index giống hệt DB thử, view khớp bảng gốc, báo cáo API = SQL |
| T2.1 | `KhoService.Mot` chỉ tính 1 nguyên liệu (+ chú thích: dự báo nhanh nhờ `LoaiGiaoDichs` là hằng → `IN` hằng) | API | Không | T1.1 | **Xong 01/12**: 1 nguyên liệu 102 → 39 ms (đích 30 chưa đạt, chấp nhận), nhập kho 110 → 51 ms; JSON khớp 9/9 |
| T2.2 | Lịch sử kho: câu đếm lập plan riêng mỗi lần (Q-8 = A) | API | Không | T1.1 | **Xong 01/12**: interceptor `OPTION (RECOMPILE)`; 1 năm trang 1 (mở sau Hôm nay) 1.250 → 250 ms, Hôm nay +~8 ms; JSON khớp 7/7 |
| T3.1 | Indexed view doanh thu `vw_BC_DoanhThuGio` (Q-10 = B: bỏ 2 view món / topping và gợi ý `LOOP JOIN` của bản đầu) | CSDL | Không | T0.1 | **Xong 01/12, một đích chưa đạt**: view khớp từng dòng; thu tiền ổn định với mọi lần biên dịch (12 ms trung bình dưới tải) nhưng p50 quán đông 56 → 75 ms (+34%, đích ≤ +10%) — đo lại T5 |
| T3.2 | Doanh thu + giờ cao điểm đọc view cho ngày trọn vẹn (`Common/KhoangBaoCao`) | API | Không | T3.1 | **Xong 01/12**: 60/60 giống code cũ, 15/15 khoảng khớp SQL; giờ cao điểm năm ~0,5 s → ~30 ms; phần đếm đơn theo giờ tạo xử lý ở Q-11 (02/12): API doanh thu năm 731 → 265 ms |
| T4.1 | Request dò đơn mới chỉ lọc từ hôm qua (lùi xa hơn nếu còn đơn "Mới" cũ hơn) | Web | Không | — | **Xong 01/12**: dò 259 → 17 ms (DB thử); thử trình duyệt: đơn mới hiện ngay, hủy ở máy khác thì mất nhãn |
| T5 | Đo lại toàn bộ, cập nhật tài liệu | Script đo + docs | Không | Tất cả | **Xong đo 02/12, 3 đích chưa đạt**: DB thử dựng lại đủ schema, đối soát kho + báo cáo KHỚP; pha 16 ms, lịch sử kho năm 297, giờ cao điểm năm 22, doanh thu 30 ngày 104. Chưa đạt: doanh thu năm 762 ms (Q-12), dashboard năm 4,1–6,8 s (đích 0,3 s — Q-13), thu tiền quán đông 47 / 120 / 72 ms qua 3 lượt (mốc 56, nhiễu máy lớn hơn 10%). Món / topping gắn RECOMPILE |

Thứ tự: T0.1 → T1.1 → T1.2 (đo xong: không bật) → T2.1 → T2.2 → T4.1 → (Q-1 duyệt) T3.1 → T3.2 → T5 → T1.3 → Q-13 (b) (chạy `TongHopBanChay_20261202.sql` lên DB thật: hỏi trước) (gom một lần chạy lên DB thật, hoặc chạy sớm sau T1.2 nếu người dùng muốn).

---

## 4. Chi tiết từng đầu việc

### T0.1 — Dựng lại DB thử và đo mốc
- **Vì sao:** số đo 23/11 là của luật cũ (trừ kho lúc thu tiền). Không có mốc mới thì không biết đầu việc nào thật sự có lợi.
- **Làm:**
  1. Sao `QuanCaPheDB` (đã có Module 5) thành `QuanCaPheDB_Bench` mới (DROP bản cũ).
  2. Sửa `docs/do-hieu-nang/sinh-1-trieu-don.sql` theo luật mới: dòng `TieuHaoTheoDon` sinh theo **giờ bắt đầu pha** và có `MaDonHang`; đơn hủy lúc Chờ phục vụ không có dòng kho; khoảng 2% đơn có hoàn tiền (`DaHoanTien`, `GioHoanTien`).
  3. `do-api.sh`: thêm thao tác `PUT trang-thai-phuc-vu` (PREPARING), `POST huy`, `GET nguyen-lieu`, `GET nguyen-lieu/{id}`, `POST nhap-kho`, `GET lich-su-kho` (Hôm nay / 30 ngày / 1 nguyên liệu / 1 loại / trang xa), và **thực đơn tablet sắp theo bán chạy** `GET mon?sapXep=ban_chay` (`MenuService` cộng chi tiết đơn 30 ngày theo giờ tạo — truy vấn đường nóng của tablet, đợt trước chưa đo).
  4. Mốc đo phải là DB **không có** index tự tạo tay của đợt 23/11 (DB sao mới từ DB thật thì tự sạch).
- **Xong khi:** có bảng mốc `ket-qua-moc-20261201.tsv`; `doi-soat-bao-cao.sql` và `doi-soat-kho.sql` chạy trên DB thử khớp.
- **Không** chạy script sinh dữ liệu lên DB thật (script tự chặn theo tên DB).

### T1.1 — Index cho `LichSuKho` · Không đổi chức năng
- **Vấn đề:** mỗi lần bắt đầu pha / hủy đơn quét cả bảng kho **trong transaction** (mục 2); trang kho và lịch sử kho sắp xếp / lọc trên 5 triệu dòng.
- **Làm:** script vá mới `database/ToiUuDuLieuLon_20261201.sql` (T3.1 ghi tiếp vào cùng file) (chạy lại được, `IF NOT EXISTS`) + ghi y hệt vào `QuanCaPheDB.sql`:
  ```sql
  -- Tra theo đơn: sp_BatDauPhaVaTruKho (đã trừ chưa), DonHangService.HoanKho (trả kho khi hủy)
  CREATE NONCLUSTERED INDEX IX_LichSuKho_MaDonHang ON LichSuKho (MaDonHang);   -- không lọc IS NOT NULL (review T1.1)
  -- Dự báo 7 ngày (IN 2 loại) + lọc theo loại ở Lịch sử kho. Thứ tự TĂNG: bản DESC không tìm được theo thời gian khi lọc IN
  CREATE NONCLUSTERED INDEX IX_LichSuKho_Loai_ThoiGian ON LichSuKho (LoaiGiaoDich, ThoiGian) INCLUDE (MaNguyenLieu, SoLuongThayDoi);
  -- Lịch sử kho lọc 1 nguyên liệu; dự báo của 1 nguyên liệu (T2.1). Không INCLUDE (đã đo, xem kết quả dưới)
  CREATE NONCLUSTERED INDEX IX_LichSuKho_NguyenLieu_ThoiGian ON LichSuKho (MaNguyenLieu, ThoiGian);
  -- Lịch sử kho không lọc loại / nguyên liệu (mặc định Hôm nay), đếm tổng theo khoảng ngày
  CREATE NONCLUSTERED INDEX IX_LichSuKho_ThoiGian ON LichSuKho (ThoiGian);
  ```
  (Khóa chính `MaLichSu` tự nằm cuối khóa của mọi index phụ → `ORDER BY ThoiGian DESC, MaLichSu DESC` đọc ngược index, không cần sắp xếp.)
- Script phải xóa rồi tạo lại index nếu **cùng tên nhưng khác định nghĩa** (DB thử còn bản DESC của 23/11), không chỉ `IF NOT EXISTS`.
- **Không sửa C#.**
- **Chốt INCLUDE của `NguyenLieu_ThoiGian` bằng số đo:** so dự báo 1 nguyên liệu khi có / không có INCLUDE; INCLUDE thêm ~nửa dung lượng index đó — chỉ giữ nếu nhanh hơn rõ.
- **Thực đơn tablet `ban_chay`:** đo ở T0.1; nếu > 100 ms thì đo thêm phương án INCLUDE `(MaChiTietMon, SoLuong)` cho `IX_ChiTietDonHang_MaDonHang` (không sửa code). View món của T3 **không** dùng được ở đây (tablet tính theo giờ tạo, bỏ đơn hủy; báo cáo tính theo giờ thu).
- **Số đích (DB thử):** bắt đầu pha ≤ 30 ms phía SQL; dự báo kho ≤ 60 ms; lịch sử kho trang 1 ≤ 100 ms; nhập kho 1 nguyên liệu không chậm hơn mốc quá 10%.
- **Đối soát:** kịch bản khói + `doi-soat-kho.sql` KHỚP; `thu-dong-thoi.ps1` 25/25.
- **Kết quả (01/12, ms API):** bắt đầu pha 19 (đích ≤ 30 ✓), dự báo cả kho ~42 phía SQL (đích ≤ 60 ✓) nhưng API danh sách kho 95 / 1 nguyên liệu 102 (còn phần `Mot` tính cả kho → T2.1); lịch sử kho Hôm nay 10 ✓, 30 ngày **103** (sát đích 100), 1 năm **1.304** (chưa đạt → T2.2); nhập kho 572 → 110 ✓. INCLUDE cho `NguyenLieu_ThoiGian`: 29 → 13 ms nhưng +200 MB/năm → **bỏ**. INCLUDE cho `IX_ChiTietDonHang_MaDonHang` (tablet bán chạy): không nhanh hơn (~860 ms SQL, nối băm 2,5 triệu dòng) → **bỏ**, chuyển thành Q-7. `QuanCaPheDB.sql` tạo DB mới sạch; script chạy lại 2 lần không lỗi, tự tạo lại index cùng tên còn cột giảm dần. CSDL kiểm thử tạo mới + 30 đơn mẫu + `thu-dong-thoi.ps1`: TẤT CẢ ĐẠT. Chi tiết: `01-Backend-api/docs/do-hieu-nang/README.md`.
- **Rủi ro:** thêm ~4 index → mỗi dòng kho ghi thêm 4 lần; đơn ~9 dòng kho → không đáng kể (đo lại ở T5). Dung lượng index ~580 MB / năm trên bảng 750 MB (nếu thấy nặng: xem Q-4).

### T1.2 — Bật `READ_COMMITTED_SNAPSHOT` · Không đổi chức năng
- **Vấn đề:** đợt 23/11 đo được deadlock giữa báo cáo dài và đặt món / thu tiền (15 deadlock ở kịch bản áp lực, 0 khi bật).
- **Làm:** thêm vào cùng script vá: `ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;` (`ROLLBACK IMMEDIATE` hủy mọi request đang chạy → **tắt backend trước**, chạy lúc quán đóng cửa).
- Đã rà: các chỗ đọc rồi mới kiểm tra (`DatMon` báo thiếu trước, `TimThieu`, `KiemTraCoTheNgungDung`) vốn không giữ khóa nên không đổi; `sp_BatDauPhaVaTruKho` và `Huy` đều khóa dòng đơn bằng UPDATE có điều kiện **trước** khi đọc `LichSuKho`.
- **Vì sao không đổi luật:** mọi chỗ chống tranh chấp đều là `UPDATE … WHERE <điều kiện>` + đếm dòng. Dưới RCSI, câu UPDATE vẫn khóa dòng cần sửa và đọc bản mới nhất đã commit → hai máy thu / pha cùng lúc vẫn chỉ một máy qua.
- ~~**Đối soát bắt buộc:** chạy `thu-dong-thoi.ps1` trên CSDL kiểm thử đã bật RCSI~~ — không áp dụng vì không bật.
- **Kết quả (01/12): không bật.** Thử tải đọc + ghi cùng lúc 90 giây (`01-Backend-api/docs/do-hieu-nang/thu-tai.py`) trên DB thử đã có index T1.1: **0 deadlock, 0 lỗi** cả khi tắt. Lượt bật không nhanh hơn ở đâu, còn chậm hơn 7–20% (áp lực: đặt món p50 161 → 189 ms; quán đông: 104 → 120 ms) — mỗi chế độ một lượt nên chỉ kết luận **không thấy lợi**. Deadlock đợt 23/11 (code trước Module 5) không tái hiện trên schema hiện tại; nguyên nhân gốc lúc đó chưa xác định. **Xem lại RCSI khi:** có lỗi deadlock (1205) / hết giờ chờ trong log, đơn chậm rõ lúc mở báo cáo dài, hoặc báo cáo vượt ~5 s. Số liệu: README đo hiệu năng, mục T1.2.

### T1.3 — Chạy lên CSDL thật · Cần người dùng cho phép lúc chạy
1. Sao lưu `QuanCaPheDB_truoc_ToiUu_<ngày>.bak`.
2. `sqlcmd -S . -E -C -I -f 65001 -i database\ToiUuHieuNang_20261123.sql` (index `DonHang` còn thiếu).
3. `ToiUuDuLieuLon_20261201.sql` (T1.1, T3.1, Q-11). Không có RCSI (T1.2 không làm) → không cần ngắt kết nối. **Chạy ngoài giờ bán:** tạo index / view và dựng lại `IX_DonHang_ThoiGianTao` (DROP_EXISTING, offline) chặn ghi vào bảng trong lúc dựng.
4. Kiểm tra: `sys.indexes` đủ, chạy kịch bản khói.
- Dữ liệu thật hiện 58 đơn → vài giây. Ghi kết quả vào memory `local-real-backend-setup`.
- **Kết quả (02/12):** sao lưu `Backup\QuanCaPheDB_truoc_ToiUu_20261202.bak` (CHECKSUM, `RESTORE VERIFYONLY` hợp lệ); 2 script chạy không lỗi (63 đơn, vài giây); 23 index phụ giống hệt DB thử; `vw_BC_DoanhThuGio` khớp bảng gốc (13 dòng); `sp_ThanhToan` bản gốc (không gợi ý). Khói qua backend cổng 3000: báo cáo / đơn / kho / lịch sử kho 200, doanh thu 01/11–02/12 = SQL (22 đơn, thu 1.988.250 đ, hoàn 435.400 đ). **Phát hiện có sẵn, không do T1.3:** `doi-soat-kho.sql` báo LỆCH trên DB thật — chênh đúng tồn ban đầu (5.000 / 3.000 / 8.000 / 50.000…) vì tồn đầu nhập thẳng vào `NguyenLieu` không có dòng `LichSuKho`; bản sao lưu trước khi vá lệch y hệt. Không tự sửa dữ liệu — chờ người dùng quyết.

### T2.1 — `KhoService.Mot(id)` chỉ tính 1 nguyên liệu · Không đổi chức năng
- **Vấn đề:** `Mot(id)` gọi `DanhSach(null, null)` (tính dự báo **mọi** nguyên liệu) rồi lọc lấy 1. Mọi thao tác Thêm / Sửa / Nhập / Xuất hủy đều trả về qua `Mot` → mỗi lần ghi kho cộng 7 ngày tiêu hao của cả kho.
- **Làm (gọn nhất, không trùng logic):** thêm tham số tùy chọn `int? maNguyenLieu = null` cho `DanhSach`, lọc ở **cả hai** truy vấn (tiêu hao 7 ngày và bảng nguyên liệu); `Mot(id)` gọi `DanhSach(null, null, id)`. Controller giữ nguyên. Công thức dự báo / "sắp hết" vẫn một chỗ.
- **Số đích:** `GET nguyen-lieu/{id}` và nhập kho ≤ 30 ms phía API trên DB thử (phụ thuộc INCLUDE chốt ở T1.1; không đạt thì ghi số thật, không thêm code).
- **Kết quả (01/12):** 1 nguyên liệu 102 → **39 ms**, nhập kho 110 → **51 ms** — chưa tới 30 ms vì truy vấn tiêu hao 7 ngày còn ~29 ms ở SQL (INCLUDE đã loại ở T1.1) → chấp nhận. Đối soát: JSON từng nguyên liệu = dòng trong danh sách 9/9; trước / sau chỉ lệch `tieuHaoTrungBinhNgay` do cửa sổ 7 ngày trôi theo giờ, giá trị mới khớp SQL tính lại 9/9; mã không tồn tại vẫn 404.
- **Đối soát:** so JSON `GET nguyen-lieu` và `GET nguyen-lieu/{id}` của mọi nguyên liệu trước / sau → giống hệt (`tieuHaoTrungBinhNgay`, `soNgayConLai`, `sapHet`).

### T2.2 — Lịch sử kho khoảng dài · Không đổi chức năng · Người dùng chọn Q-8 = (A) ngày 01/12/2026
- **Vấn đề thật:** phần đếm không bị ảnh hưởng (EF bỏ `Include` khi `CountAsync`). Chỗ tốn là truy vấn trang: nối 3 bảng và đọc các cột không nằm trong index cho **mọi dòng bị OFFSET bỏ qua** → trang xa chậm (4,7 s ở trang 10.000 ngày 23/11).
- **Quyết định:** sau T1.1 đo trang 1 và trang xa. Đạt số đích → **không làm** (không thêm code khi không cần).
- **Phân tích 01/12 (SQL thật của EF lấy từ `sys.dm_exec_query_stats`, DB thử):**
  - EF 8 **đã tự cắt trang trong truy vấn con trước khi nối** `NguyenLieu` / `NguoiDung` → tách 2 bước không bớt phép nối nào; chỉ bớt đọc ngược bảng cho các dòng OFFSET bỏ qua (trang 10.000: ~200 ms).
  - Chỗ chậm của "1 năm" là **câu đếm** `COUNT(*)` 5,1 triệu dòng, và nó **phụ thuộc plan nào được lập trước** (parameter sniffing): lập cho "1 năm" trước → đếm 226 ms; lập cho "Hôm nay" trước (thứ tự thường gặp: trang mở mặc định Hôm nay) → plan một luồng bị dùng lại, đếm **1.250 ms**. Con số 1.304 ms đo sau T1.1 chính là trường hợp này.
  - Thử `OPTION (RECOMPILE)` cho câu đếm (SQL, tham số như EF gửi): 1 năm 1.251 → **219–277 ms** dù plan Hôm nay đã có; Hôm nay 1 → ~10 ms (chi phí biên dịch).
  - EF Core không có cách gắn `OPTION` → cần một interceptor nhỏ (đánh dấu truy vấn bằng `TagWith`, interceptor nối `OPTION (RECOMPILE)` vào câu có dấu đó). Đây là hạ tầng mới, kế hoạch ghi "không làm RECOMPILE" → **hỏi trước (Q-8)**.
- **Đã làm (A):** `Common/RecompileInterceptor.cs` (nối `OPTION (RECOMPILE)` vào câu có dấu `TagWith(RecompileInterceptor.Tag)`), đăng ký trong `Program.cs`, gắn cho câu đếm của `KhoController.LichSu`. Không làm tải 2 bước.
- **Kết quả (01/12, DB thử, xóa bộ đệm plan rồi mở Hôm nay trước):** 1 năm trang 1 **250 ms** (trước 1.184–1.282), trang 10.000 614 ms (trước 1.567), 30 ngày 92 ms, Hôm nay 19–24 ms (trước 10–14, chi phí lập plan). Bộ đệm không còn plan của câu đếm → hint đã áp dụng. JSON 7 trường hợp (trang đầu / giữa / vượt quá, lọc nguyên liệu, lọc loại, khoảng rỗng) giống hệt trước.
- *(Phương án cũ, không làm — EF đã cắt trang trước khi nối)* ~~Tải 2 bước: giống `DonHangController.DanhSach`: bước 1 lọc + sắp xếp + `Skip/Take` chỉ lấy `MaLichSu` trên bảng trơn (đọc trọn trong index); bước 2 `Where(ids.Contains).Include(NguyenLieu).Include(NguoiDung)` (đúng 2 navigation `ToDto` cần), giữ thứ tự bước 1. Không thêm tham số, không đổi DTO.~~
- **Số đích:** trang 1 "Hôm nay" ≤ 50 ms; "Chọn khoảng" 1 năm không lọc ≤ 400 ms (phần đếm 5 triệu dòng là giới hạn còn lại — xem mục 7).
- **Đối soát:** cùng bộ lọc, trang 1 / trang giữa / trang cuối trả về giống hệt trước khi sửa (so JSON).

### T3.1 — Indexed view cho báo cáo · Q-1 đã duyệt 01/12/2026 · kết quả cuối theo Q-10 = B (chỉ view doanh thu)
- **Vấn đề:** báo cáo dài cộng lại cả triệu dòng mỗi lần mở; nút Xuất Excel chạy lại cùng truy vấn với top 50.
- **Vì sao chọn view thay cho bảng tổng hợp (đề xuất 23/11):** SQL Server tự cập nhật view trong cùng transaction với lệnh thu tiền → **không lệch được**, không phải sửa `sp_ThanhToan` hay `DonHangService.Huy`, không cần script dựng lại. Luật hoàn tiền Q7 giữ nguyên (tiền hoàn vẫn đọc từ `IX_DonHang_GioHoanTien`, vài dòng).
- **Làm:** thêm vào script vá + `QuanCaPheDB.sql` (`WITH SCHEMABINDING`, `COUNT_BIG(*)`, unique clustered index):
  1. `vw_BC_DoanhThuGio (Ngay, Gio, PhuongThucThanhToan) → SoDon, TongTien` — doanh thu + giờ cao điểm.
  2. ~~`vw_BC_MonNgay`~~ — **đã bỏ (Q-10 = B)**: view nối `ChiTietDonHang` làm thu tiền chậm thất thường.
  3. ~~`vw_BC_ToppingNgay`~~ — **đã bỏ (Q-10 = B)**, cùng lý do.
  Tất cả `WHERE ThoiGianThanhToan IS NOT NULL`, `Ngay = CAST(ThoiGianThanhToan AS date)`.
- **Điều kiện kỹ thuật:** bản Developer/Express phải đọc bằng `WITH (NOEXPAND)`. Từ đây **mọi script ghi vào `DonHang`, `ChiTietDonHang`, `ChiTietDonHang_Topping`** (dữ liệu mẫu `tests/du-lieu-mau/*`, `sinh-1-trieu-don.sql`) phải chạy bằng `sqlcmd -I` — `DonHang` vốn đã đòi điều này (index lọc), hai bảng chi tiết là ràng buộc **mới**; ghi vào CLAUDE.md hai phía. Kết nối của EF (SqlClient) đã đúng sẵn.
- **Số đích:** đọc view 365 ngày ≤ 20 ms mỗi báo cáo; thu tiền không chậm hơn mốc quá 10%.

- **Phát sinh khi làm (01/12, DB thử):** 3 view khớp bảng gốc **từng dòng** (0 lệch, dựng 9 s, < 1 MB), nhưng thử tải: thu tiền p50 127 ms → **12–22 s**, dashboard năm 1,2 → 16–24 s (RCSI không chữa). Nguyên nhân: mỗi `sp_ThanhToan` phải cập nhật view; khi trình tối ưu **biết mã đơn cụ thể** (tham số thủ tục / giá trị viết thẳng) nó chọn plan nối **toàn bộ** `ChiTietDonHang` (2,5 triệu) × `ChiTietDonHang_Topping` (1 triệu) rồi mới lọc 1 đơn → ~2,6 s mỗi lần thu, các lần thu xếp hàng chờ nhau. Không phải do thống kê (cập nhật thống kê không đổi), không chữa được bằng thêm cột INCLUDE. Số đo mỗi lần thu (không tải): 3 view 3.031–3.326 ms; **3 view + `OPTION (LOOP JOIN)` 3–5 ms**; chỉ view doanh thu 1–2 ms; doanh thu + món 1.621–1.800 ms (các số này đo bằng `sp_executesql` có tham số; qua thủ tục sau khi sửa: 1–2 ms). Lần thử lúc lập kế hoạch nhanh vì dùng biến cục bộ (trình tối ưu không biết giá trị). Kết quả: `thu-tai-view-*.tsv`.
- **Đã làm (Q-9 = A):** thêm `OPTION (LOOP JOIN)` cho câu UPDATE của `sp_ThanhToan` (QuanCaPheDB.sql + script vá; logic không đổi). Thu tiền 1–2 ms; các lệnh ghi khác (sửa món, đặt món, hủy, hoàn tiền) đo với tham số cụ thể 0–2 ms → không cần gợi ý. Thử tải 90 s: 0 lỗi, 0 deadlock, view vẫn khớp; thu tiền p50 áp lực 127 → 224 ms, quán đông 56 → 101 ms (chung dòng tổng của view) — **chưa đạt số đích ≤ +10%**, chấp nhận theo Q-9, đo lại ở T5 sau T3.2. Review: script vá chặn chạy khi chưa có Module 5, tách bước tạo index của view (view còn mà mất index thì tạo lại), ghi cảnh báo vào `TruKhoLucPha_20261130.sql` (chạy lại nó sẽ làm mất gợi ý). CSDL kiểm thử tạo mới (có view + gợi ý): 30 đơn mẫu, `thu-dong-thoi.ps1` TẤT CẢ ĐẠT, view = bảng gốc, `doi-soat-bao-cao.sql` hôm nay = API. Ghi ràng buộc vào `CLAUDE.md` hai phía.

- **Phát sinh lần 2 (01/12, khi thử tải T3.2): gợi ý `LOOP JOIN` KHÔNG ổn định.** Plan của `sp_ThanhToan` do API biên dịch lúc thử tải (tham số = mã đơn mới nhất) vẫn quét: view topping lấy **toàn bộ** `ChiTietDonHang` (2,5 triệu) làm vòng ngoài rồi tìm topping từng dòng; view món ước lượng **1,3 triệu** dòng món cho 1 đơn. Mỗi lần thu 7–30 s (trung bình 17,6 s, 5 triệu trang đọc), thu tiền dưới tải 15–20 s, báo cáo doanh thu chờ sau đó tới hết giờ (`thu-tai-t32-*.tsv`). Lúc đo ở T3.1 plan biên dịch ra tốt (1–2 ms) → kết quả phụ thuộc lần biên dịch. `LOOP JOIN` chỉ ép kiểu nối, không ép được cách tìm dòng; lỗi nằm ở ước lượng của SQL Server khi cập nhật view có NỐI bảng với mã đơn mới.

### T3.2 — Báo cáo đọc view cho phần ngày trọn vẹn · Q-1 đã duyệt 01/12/2026
- **Kết quả (01/12, Q-10 = B):** chỉ doanh thu + giờ cao điểm đọc `vw_BC_DoanhThuGio`; món / topping bán chạy giữ nguyên văn code cũ (bảng gốc). `Common/KhoangBaoCao.Tach` làm tròn mốc như kiểu `datetime` của SQL (`SqlDateTime`). Đối soát: 15 khoảng × 4 API = 60/60 giống code cũ (gồm `.999`, `.001`, giờ lẻ, chỉ đầu / chỉ cuối, không lọc); sau thử tải doanh thu + giờ cao điểm khớp SQL trực tiếp 15/15 khoảng; đơn thu đúng 00:00 xử lý đúng như SQL; CSDL kiểm thử tạo mới: đồng thời TẤT CẢ ĐẠT, `doi-soat-bao-cao.sql` hôm nay = API (cả món). Không thêm project test cho backend (backend chưa có project test) — kiểm bằng so sánh với code cũ và SQL như trên. Plan dùng lại ở món / topping năm (3,7 s nếu plan lập cho Hôm nay; 1,4 s nếu đúng) là lỗi có từ trước → T5 gắn `TagWith(RecompileInterceptor.Tag)`.
- **Quy tắc tách khoảng (một hàm thuần duy nhất `Common/KhoangBaoCao.Tach`; kiểm bằng so sánh với code cũ và SQL, backend chưa có project test):** khoảng `[tuNgay, denNgay]` →
  - **phần view:** các ngày **trọn vẹn** trong khoảng: ngày d trọn vẹn khi `tuNgay ≤ d 00:00` và (`denNgay` rỗng hoặc `denNgay ≥ d 23:59:59.997`). Không cần điều kiện "trước hôm nay": view cập nhật trong cùng transaction nên luôn đúng.
  - **phần gốc:** phần lẻ đầu / cuối, viết thành khoảng **nửa mở** `[tuNgay, ngày trọn đầu tiên)` và `[sau ngày trọn cuối, denNgay]` để ranh giới ngày không bị cộng 2 lần (giờ cao điểm, doanh thu theo ngày).
  - Mốc so sánh xử lý **giống kiểu `datetime` của SQL** (làm tròn 3,33 ms: `.999` thành 00:00 hôm sau) — test cả `.997` (web gửi) và `.999`.
  - Kết quả = cộng hai phần **rồi** mới tính trung bình / sắp xếp / lấy top N (món, topping: cộng theo `MaTenMon` / `MaTopping` trước, `Take` sau cùng — không `Take` trong từng phần). "Hôm nay" và "24 giờ" không có ngày trọn → chạy y như bây giờ.
- **Phần không dùng view:** số đơn tạo / chờ thu / đã hủy (theo **giờ tạo**, trạng thái đổi theo thời gian) và tiền hoàn (theo giờ hoàn) vẫn đọc bảng gốc. Đo riêng phần đếm theo trạng thái cả năm ở T0.1; nếu nó phá số đích dashboard thì báo lại, không tự đổi cách đếm.
- **Đọc view:** ánh xạ 3 kiểu kết quả không khóa (keyless) và đọc bằng `FromSql($"SELECT … FROM vw_… WITH (NOEXPAND) WHERE Ngay BETWEEN {tu} AND {den}")` (tham số hóa), rồi `GroupBy` trong SQL.
- **Mặc định không gắn `OPTION (RECOMPILE)`**: khi khoảng dài đã sang view, truy vấn bảng gốc chỉ còn khoảng ngắn → plan dùng lại không còn lệch lớn. Nếu số đo T5 vẫn thấy lệch do plan dùng lại thì chỉ cần thêm `.TagWith(RecompileInterceptor.Tag)` (đã có từ T2.2), không viết thêm hạ tầng.
- **Tiêu chí so top N:** code hiện tại không cố định thứ tự khi bằng `SoLuong` và `DoanhThu` → so **tập món / topping và số liệu từng dòng**; nhóm bằng nhau ở biên top N được phép đổi chỗ. Không thêm tiêu chí sắp mới (sẽ đổi thứ tự người dùng thấy).
- **Đối soát bắt buộc:** `doi-soat-bao-cao.sql` = API **từng đồng** cho: Hôm nay, 24 giờ, 7 ngày, 30 ngày, 1 năm, khoảng tùy chọn bắt đầu / kết thúc giữa ngày, khoảng có đơn hoàn tiền khác ngày thu; Excel = trang Tổng quan.
- **Số đích:** dashboard 365 ngày (4 API song song) ≤ 300 ms; Excel 365 ngày ≤ 500 ms.

### T4.1 — Dò đơn mới chỉ trong 2 ngày gần nhất · Không đổi chức năng
- **Vấn đề:** mỗi lượt tải trang Đơn hàng gọi thêm `GET don-hang?page=1&limit=30` **không lọc** → backend đếm cả 1 triệu đơn (~190 ms) chỉ để trả tổng không dùng. Lặp lại theo mỗi chuông SignalR × số màn hình, và 3 giây / lần khi mất kết nối.
- **Vì sao lọc được mà không sai:** request dò sắp theo `ThoiGianTao DESC, MaDonHang DESC` và cửa sổ cũng lọc theo `ThoiGianTao` → khi cửa sổ có ≥ 30 đơn, 30 đơn đầu **trùng** 30 đơn mới nhất toàn hệ thống; khi < 30 đơn thì trả về mọi đơn có thể là "mới". Mọi lượt dò dùng cùng quy tắc cửa sổ → đơn cũ không lọt vào, không có rủi ro "mốc = 0".
- **Bẫy đã tìm ra khi rà (phải xử lý):** danh sách đơn đang gắn nhãn "Mới" (`newOrderIds` / `newOrderCache`) chỉ được cập nhật — và chỉ được bỏ khi đơn đã phục vụ / hủy — **từ kết quả dò**. Nếu cửa sổ cố định 2 ngày, một đơn "Mới" chưa ai mở mà cũ hơn 2 ngày sẽ đứng yên mãi (kể cả khi đã hủy ở máy khác) → đổi hành vi.
- **Làm:** một hàm duy nhất tính mốc cửa sổ, gọi lại mỗi lượt (không phải hằng số): `tuNgay = min(đầu ngày hôm qua, ThoiGianTao nhỏ nhất trong newOrderCache)`. Như vậy mọi đơn "Mới" luôn nằm trong cửa sổ → kết quả giống hệt request không lọc. Dùng cho cả 2 chỗ gọi dò; nhánh dùng lại "trang 1 không lọc" giữ nguyên. Không đổi API. Lấy "hôm qua" theo `GioViet.Now` như các bộ lọc khác (đồng hồ máy khách lệch > 1 ngày mới ảnh hưởng — ghi chú trong code).
- **Đối soát:** kịch bản `kich-ban-don-hang.md` phần đơn mới (thông báo nổi, âm báo, nhãn "Mới", mở trang khi hôm nay chưa có đơn, qua nửa đêm, **đơn "Mới" bị hủy ở máy khác thì mất nhãn**) giống hệt trước.
- **Số đích:** request dò ≤ 20 ms phía API trên DB thử.
- **Kết quả (01/12):** `Orders.razor.cs` thêm `ScanNewest` + `ScanFrom`, cả 2 chỗ dò dùng chung. Số đo API trên DB thử (T0.1): không lọc 259 ms → lọc từ hôm qua **17 ms**. Build 0 cảnh báo, 183 test qua. Thử trên trình duyệt (CSDL kiểm thử): request gửi `tuNgay` = 00:00 hôm qua; tablet đặt đơn → banner "Đơn mới #N" + nhãn Mới ngay; máy khác hủy đơn → banner và nhãn mất; console không lỗi. Trường hợp đơn "Mới" cũ hơn 2 ngày (để trang mở qua 2 lần nửa đêm) không dựng được trên máy thử — kiểm bằng đọc code / review.
- **Ghi chú review T4.1:** (a) kẽ hở lý thuyết: tab ngừng dò > 1 ngày (máy ngủ / mất mạng) mà có đơn tablet tạo trong lúc đó và cũ hơn 00:00 hôm qua → bản cũ còn báo nếu đơn nằm trong 30 đơn mới nhất, bản mới không báo; chấp nhận. (b) **Lỗi có sẵn, ngoài T4.1 (Sổ việc phát sinh):** nhánh dùng lại trang chính (`pageCoversNew`, lọc "Hôm nay", trang < 20 đơn) không làm mới bản lưu của đơn "Mới" từ hôm qua → đơn đó bị hủy ở máy khác thì nhãn "Mới" chưa mất tới lượt dò riêng sau. Không tự sửa; hỏi khi rà Module Đơn hàng.

### T5 — Đo lại và cập nhật tài liệu
- Chạy lại toàn bộ `do-api.sh` + kịch bản quán đông (có bước **bắt đầu pha** và **thu tiền** song song với dashboard năm).
- Ghi bảng mốc → sau từng đầu việc vào `01-Backend-api/docs/do-hieu-nang/README.md`; cập nhật CLAUDE.md của backend (index / view mới), memory `perf-benchmark-1m-orders`.
- Đầu việc nào không đạt số đích → ghi rõ, phân tích kế hoạch thực thi, không "tối ưu lại" bằng đoán.
- **Đo thêm plan bị dùng lại** (review T2.2): mở khoảng nhỏ trước rồi khoảng dài ở `DonHangController.DanhSach` (câu đếm theo `ThoiGianTao`), `BaoCaoController` (các câu theo khoảng ngày), `MenuService.SoLuongDaBan`. Chỗ nào lệch rõ thì chỉ cần thêm `.TagWith(RecompileInterceptor.Tag)` — ghi số trước / sau.
- **Kết quả đo plan dùng lại (02/12, chi tiết README đo hiệu năng mục T5):**
  - `BaoCaoController.MonBanChay` / `ToppingBanChay`: **gắn tag** cho 3 truy vấn. API món 1 năm 3,0–4,4 s (plan lập cho 1 ngày) ↔ 1,0–1,5 s; 1 ngày 0,9–1,1 s khi dùng plan 1 năm. Sau: Query Store câu món 1 năm 598 ms (trước 686 ms plan đúng / 1.845 ms plan dùng lại), không phụ thuộc thứ tự mở; khớp SQL 8/8. Còn chưa đạt: 1 ngày vẫn quét cả `ChiTietDonHang` (~0,15–0,3 s SQL) — cần index phủ / tổng hợp → đổi hướng, chưa làm.
  - `DonHangController.DanhSach`: **không gắn** — lệch ~60–100 ms chỉ ở khoảng 1 năm; đây là đường nóng (Hôm nay + dò đơn mới), RECOMPILE thêm chi phí biên dịch mỗi lượt.
  - `MenuService.SoLuongDaBan`: **không gắn** — luôn đúng 30 ngày gần nhất, không có lệch khoảng nhỏ / lớn; chậm do bản chất (Q-7).

---

## 5. Phía Blazor WebAssembly — hiện trạng đã rà

| Trang | Cách tải | Đánh giá |
|---|---|---|
| Đơn hàng | Máy chủ lọc / sắp xếp / phân trang, 20 đơn / lần; hủy lượt tải cũ khi đổi lọc; SignalR + dự phòng | Đúng mẫu. Chỉ còn T4.1 |
| Lịch sử kho | Máy chủ phân trang, mặc định Hôm nay | Đúng mẫu; nặng ở backend (T1.1, T2.2) |
| Tổng quan | 4 API gọi song song, mỗi request một DbContext ở backend | Đúng; nặng ở backend (T3) |
| Món, Topping, Danh mục, Khuyến mãi, Tài khoản, Nguyên liệu | Tải hết rồi phân trang ở trình duyệt | Bảng nhỏ (chục–trăm dòng), **không phụ thuộc số đơn** → giữ nguyên |

Nguyên tắc giữ cho web: không bao giờ tải toàn bộ bảng lớn (đơn, chi tiết đơn, lịch sử kho) về trình duyệt; mọi lọc / sắp xếp / đếm trên bảng lớn làm ở máy chủ; chỉ dùng `Virtualize` khi một trang phải hiện hàng trăm dòng (hiện không có).

---

## 6. Câu hỏi cần người dùng / chủ quán trả lời trước khi làm

| Mã | Câu hỏi | Ảnh hưởng | Đề xuất |
|---|---|---|---|
| Q-1 | Cho thêm **3 indexed view** vào CSDL và cho API báo cáo đọc từ đó (T3.1, T3.2)? Số liệu không đổi, chỉ đổi cách tính | Thêm đối tượng CSDL; mọi script sửa `DonHang` phải chạy với `sqlcmd -I` (đã là quy ước hiện nay) | **Người dùng duyệt 01/12/2026** |
| Q-2 | Khi mất SignalR, trang Đơn hàng đang tải lại **3 giây / lần**: giãn ra **10 giây**? | Đơn mới hiện chậm hơn tối đa ~7 s khi mất kết nối | Tùy chủ quán; T4.1 đã giảm phần lớn chi phí nên không bắt buộc |
| Q-3 | Bỏ câu ghi chú tự sinh "Tự động trừ kho khi bắt đầu pha đơn hàng #N" / "Hoàn kho do hủy đơn hàng #N" (khoảng 350 MB / năm)? Cột "Đơn" đã hiện `#N` | Cột Ghi chú của dòng tự động thành "—"; dữ liệu cũ giữ nguyên | Đồng ý, làm sau T5 |
| Q-4 | Đổi `LichSuKho.LoaiGiaoDich` từ `NVARCHAR(50)` sang mã ngắn (ví dụ `VARCHAR(20)`) để index kho nhẹ ~40%? | Đổi schema, tablet / web không đổi (vẫn chuỗi) | Chưa cần; xem lại sau T5 nếu dung lượng là vấn đề |
| Q-5 | API trả kèm cờ bỏ đếm tổng (`boQuaDem`) hoặc chuông SignalR gửi sẵn mã đơn để web khỏi dò? | Đổi hợp đồng API (tablet không ảnh hưởng) | Không làm; T4.1 đủ |
| Q-7 | Thực đơn tablet sắp "bán chạy" (`GET mon?sapXep=ban_chay`) cộng lại 30 ngày chi tiết đơn **mỗi lần tablet mở thực đơn**: ~330 ms API, ~860 ms CPU SQL trên dữ liệu 1 năm; index không giúp được. Cho thêm 1 indexed view món theo **ngày tạo** (bỏ đơn hủy) và cho `MenuService.SoLuongDaBan` đọc từ đó (dùng chung hàm tách khoảng của T3.2)? Kết quả sắp xếp không đổi | Thêm 1 view + sửa 1 hàm backend; mọi script ghi `DonHang` / `ChiTietDonHang` đã phải dùng `sqlcmd -I` (T3.1) | Đồng ý, làm cùng T3 |
| Q-8 | Lịch sử kho chọn khoảng dài (ví dụ 1 năm) chậm 0,25–1,3 s tùy trang nào được mở trước (plan của câu đếm bị dùng lại). Chọn: **(A)** interceptor ~25 dòng, chỉ thêm `OPTION (RECOMPILE)` cho câu đếm của lịch sử kho (1 năm ổn định ~0,25 s, Hôm nay +~8 ms; dùng lại được cho báo cáo T3.2 / Q-7 nếu cần), **(B)** không làm gì, **(C)** tải 2 bước như kế hoạch cũ (chỉ giúp trang xa ~0,2 s, không chữa câu đếm) | Không đổi chức năng, không đổi API; (A) thêm 1 lớp hạ tầng EF | **Người dùng chọn (A) 01/12/2026** — xong ở T2.2 |
| Q-9 | View món / topping làm thu tiền chậm ~2,6 s/đơn (xem T3.1). Chọn: **(A)** giữ 3 view + thêm `OPTION (LOOP JOIN)` vào câu UPDATE của `sp_ThanhToan` (chỉ gợi ý, không đổi logic; thu tiền +3–5 ms; báo cáo năm còn vài ms; phải thử tải xác nhận; về sau mọi lệnh đổi `ThoiGianThanhToan` / `TongTien` của đơn đã thu cũng phải gắn gợi ý), **(B)** chỉ giữ view doanh thu (không nối bảng, không cần gợi ý; doanh thu + giờ cao điểm năm nhanh; món / topping bán chạy năm vẫn 1,4 / 0,8 s), **(C)** bỏ indexed view, quay lại bảng tổng hợp cập nhật trong code (đề xuất 23/11) | Sửa thủ tục thu tiền (A) hoặc thu hẹp T3 (B) / đổi hướng (C) | **Người dùng chọn (A) 01/12/2026** — xong ở T3.1 |
| Q-10 | View món / topping (có nối bảng) làm thu tiền chậm thất thường kể cả khi có `LOOP JOIN` (xem T3.1, phát sinh lần 2). Chọn: **(B)** chỉ giữ view doanh thu (một bảng, không nối → không có lỗi này; doanh thu + giờ cao điểm năm vài chục ms), bỏ 2 view món / topping và gợi ý `LOOP JOIN`; món / topping bán chạy năm đọc bảng gốc như cũ (~1,4 / 0,8 s); **(C)** như (B) nhưng món / topping dùng 2 bảng tổng hợp do `sp_ThanhToan` tự ghi bằng câu lệnh viết tay (đường tìm dòng do mình viết, không phụ thuộc ước lượng; thu tiền là lệnh duy nhất đổi đơn đã thu) + script dựng lại / đối soát; **(A')** giữ 3 view, thêm index phủ + ép thêm gợi ý — không đề xuất (vẫn phụ thuộc bộ tối ưu) | (B) / (C) đổi lại phần đã commit ở T3.1 (CSDL thật chưa chạy gì) | **Người dùng chọn (B) 01/12/2026** — xong ở T3.1 / T3.2 |
| Q-11 | API doanh thu còn ~0,5–0,8 s cho 1 năm (dashboard 4 API song song ~0,9 s, đích 0,3 s) vì phần **đếm đơn tạo / chờ / hủy theo giờ TẠO** vẫn quét cả index (kể cả "Hôm nay": 3.332 trang, ~190 ms — không index nào bắt đầu bằng giờ tạo mà có sẵn trạng thái). Chọn: **(a)** thêm INCLUDE `(TrangThaiThanhToan)` cho `IX_DonHang_ThoiGianTao` (Hôm nay / 7 / 30 ngày còn vài ms, 1 năm vẫn ~0,2–0,5 s vì phải đếm 1 triệu đơn); **(b)** thêm indexed view một bảng theo (ngày tạo, trạng thái) — 1 năm vài ms, mỗi lần đổi trạng thái thanh toán cập nhật thêm 1 dòng tổng (phải thử tải như T3.2); **(c)** giữ như hiện tại | Không đổi chức năng | **Người dùng chọn (a) 02/12/2026** — xong: INCLUDE + `TagWith(RecompileInterceptor.Tag)` cho câu đếm (thiếu tag thì 1 năm chậm đi 435 → 761 ms); API doanh thu 1 ngày 228 → 22 ms, 30 ngày 243 → 71 ms, 1 năm 731 → 265 ms |
| Q-12 | Doanh thu 1 năm đo lại 762 ms (Q-11 đo 265): câu đếm đơn theo giờ tạo có chi phí ước lượng 4,99, **ngay dưới ngưỡng song song 5** → lúc chạy 1 luồng 0,5–0,8 s, lúc song song 0,17 s, tùy thống kê. Chọn: **(a)** giữ nguyên, chấp nhận 0,45–0,8 s; **(b)** indexed view một bảng theo (ngày tạo, trạng thái) như Q-11 (b) — 1 năm vài ms, mỗi lần đổi trạng thái thanh toán cập nhật thêm 1 dòng tổng, phải thử tải như T3.2; **(c)** mở rộng interceptor để ép plan (gợi ý index / số luồng) — không đề xuất, thêm hạ tầng và cố định plan | Không đổi chức năng | **Chọn (a) 02/12** (người dùng giao tự chọn hướng "tối ưu, dễ quản lý nhất"): số đơn theo giờ tạo đổi trạng thái về sau (đơn hôm qua hôm nay mới thu) → tổng hợp phải ghi ở cả đặt món / thu / hủy; giữ nguyên. Sau Q-13 đây là phần chính còn lại của dashboard năm (0,43–0,55 s) |
| Q-13 | Đích dashboard năm ≤ 300 ms **không đạt được** khi món / topping đọc bảng gốc (Q-10 = B): mỗi câu ~1 s, 4 API song song 4,1–6,8 s trên máy thử. RECOMPILE đổi 0,3–0,7 s ở trường hợp tốt lấy việc bỏ trường hợp 3–6 s. Chọn: **(a)** chấp nhận, ghi là giới hạn (dữ liệu 1 năm; khoảng ngắn vẫn nhanh); **(b)** bảng tổng hợp món / topping theo ngày do `sp_ThanhToan` tự ghi (Q-10 c); **(c)** giới hạn "Chọn khoảng" của món / topping (ví dụ ≤ 90 ngày) — đổi chức năng | (b) sửa thủ tục thu tiền + script dựng lại; (c) đổi chức năng | **Chọn (b), xong 02/12**: `TongHopBanChay_20261202.sql` (`BC_MonNgay`, `BC_ToppingNgay`, `sp_ThanhToan` cộng dồn cùng transaction, chạy lại = dựng lại). Món năm 2.159 → 7–26 ms, topping 943 → 5 ms, dashboard năm 4,1–6,8 → 0,43–0,55 s; thu tiền không chậm thêm (chỉ ghi: 26 / 23 ↔ 23 / 25 ms); 2.030 lần thu đồng thời 0 deadlock, bảng khớp gốc; API = SQL 28/28. Chọn bảng (không phải bộ đệm API) vì dữ liệu nằm trong CSDL, đúng ngay sau mỗi lần thu, đối soát / dựng lại bằng SQL |
| Q-6 | Sao lưu tự động (Full hằng ngày + Log 15 phút), bật Query Store trên máy quán? | Vận hành, không đổi code | Nên làm khi triển khai thật |

Đã bỏ khỏi kế hoạch: bảng tổng hợp tự cập nhật (doanh thu dùng view; món / topping theo Q-10 = B đọc bảng gốc), view nối bảng cho món / topping (Q-10). Chưa quyết: giới hạn độ dài "Chọn khoảng ngày" (món / topping năm vẫn 1,4 / 0,8 s — xem lại sau T5). `OPTION (RECOMPILE)` dời sang T5 cho món / topping (đếm đơn đã gắn ở Q-11; hạ tầng có từ T2.2).

---

## 7. Giới hạn chấp nhận (không làm, ghi rõ)
- Trang rất xa (OFFSET lớn) ~0,9 s: phân trang keyset sẽ bỏ khả năng nhảy tới trang N → đổi chức năng, không làm.
- Đếm tổng khi "Chọn khoảng" cả năm không lọc (~200–300 ms trên 5 triệu dòng kho / 1 triệu đơn): chấp nhận.
- Chuyển dữ liệu cũ sang bảng lưu trữ, chi nhánh thứ hai: chỉ khi dữ liệu vượt nhiều năm (SQL Express giới hạn 10 GB / DB, ước tính đủ ~7 năm).
