#!/usr/bin/env bash
# Đo API chạy trên DB thử QuanCaPheDB_Bench (cổng 3100). Dùng: bash do-api.sh <nhãn>  → ket-qua-<nhãn>.tsv
# Mỗi thao tác đọc: 1 lần làm nóng + RUNS lần, lấy trung vị. Thao tác ghi: mỗi lần trên một đơn khác (lấy từ DB thử).
# Ngày tính theo hôm nay giờ Việt Nam, khớp với dữ liệu của sinh-1-trieu-don.sql (365 ngày tới lúc sinh) → so với mốc
# chỉ có nghĩa khi đo cùng ngày sinh dữ liệu (ngày khác: dựng lại DB thử). Cột http = mã lỗi nếu có lần gọi nào không phải 2xx.
H=http://localhost:3100/api/v1
DIR="$(cd "$(dirname "$0")" && pwd)"
OUT="$DIR/ket-qua-$1.tsv"
RUNS=${RUNS:-5}

TOKEN=$(curl -s -X POST "$H/auth/dang-nhap" -H "Content-Type: application/json" \
  -d '{"tenDangNhap":"quanly","matKhau":"QuanLy@123"}' | grep -o '"token":"[^"]*"' | cut -d'"' -f4)
[ -z "$TOKEN" ] && { echo "Đăng nhập thất bại"; exit 1; }

ngay() { date -u -d "+7 hours $1" +%F; }     # ngày theo giờ Việt Nam, $1 = "-29 days"…
HOM_NAY=$(ngay "")
DEN="denNgay=${HOM_NAY}T23:59:59.997"         # web gửi 23:59:59.997
HOMNAY="tuNgay=${HOM_NAY}T00:00:00&$DEN"
TUAN="tuNgay=$(ngay "-6 days")T00:00:00&$DEN"
THANG="tuNgay=$(ngay "-29 days")T00:00:00&$DEN"
NAM="tuNgay=$(ngay "-364 days")T00:00:00&$DEN"
HOM_QUA="tuNgay=$(ngay "-1 days")T00:00:00"

READS=(
  "Đơn: trang 1 Hôm nay (mặc định web)|don-hang?page=1&limit=20&$HOMNAY"
  "Đơn: dò đơn mới, không lọc, 30 đơn|don-hang?page=1&limit=30"
  "Đơn: dò đơn mới, từ hôm qua, 30 đơn|don-hang?page=1&limit=30&$HOM_QUA"
  "Đơn: trang 1 không lọc|don-hang?page=1&limit=20"
  "Đơn: sắp tổng tiền thấp→cao|don-hang?page=1&limit=20&sapXep=tongTien"
  "Đơn: trang 25.000|don-hang?page=25000&limit=20"
  "Đơn: lọc PAID 7 ngày|don-hang?page=1&limit=20&trangThai=PAID&$TUAN"
  "Đơn: chờ phục vụ|don-hang?page=1&limit=20&trangThaiPhucVu=WAITING"
  "Đơn: tìm mã 523456|don-hang?page=1&limit=20&timKiem=523456"
  "Đơn: chi tiết #523456|don-hang/523456"
  "Tablet: thực đơn sắp bán chạy (30 ngày)|mon?sapXep=ban_chay&limit=100"
  "Tablet: thực đơn mặc định|mon?limit=100"
  "Kho: danh sách nguyên liệu + dự báo|nguyen-lieu"
  "Kho: 1 nguyên liệu (#4)|nguyen-lieu/4"
  "Lịch sử kho: Hôm nay trang 1|lich-su-kho?page=1&limit=10&$HOMNAY"
  "Lịch sử kho: 30 ngày trang 1|lich-su-kho?page=1&limit=10&$THANG"
  "Lịch sử kho: 1 năm trang 1|lich-su-kho?page=1&limit=10&$NAM"
  "Lịch sử kho: 1 năm trang 10.000|lich-su-kho?page=10000&limit=10&$NAM"
  "Lịch sử kho: 1 nguyên liệu 30 ngày|lich-su-kho?page=1&limit=10&maNguyenLieu=4&$THANG"
  "Lịch sử kho: xuất hủy 1 năm|lich-su-kho?page=1&limit=10&loaiGiaoDich=XuatHuy&$NAM"
  "Báo cáo doanh thu Hôm nay|bao-cao/doanh-thu?$HOMNAY"
  "Báo cáo doanh thu 30 ngày|bao-cao/doanh-thu?$THANG"
  "Báo cáo doanh thu 1 năm|bao-cao/doanh-thu?$NAM"
  "Món bán chạy 1 năm (top 50, như Excel)|bao-cao/mon-ban-chay?soLuong=50&$NAM"
  "Topping bán chạy 1 năm (top 50)|bao-cao/topping-ban-chay?soLuong=50&$NAM"
  "Giờ cao điểm 1 năm|bao-cao/gio-cao-diem?$NAM"
)

printf "thao_tac\tms_trung_vi\tms_min\tms_max\tbyte\thttp\n" > "$OUT"

loi=""        # mã HTTP không phải 2xx gặp trong thao tác đang đo (kể cả lần làm nóng)
ghi_kq() {     # đọc "ms byte http" của một lần gọi vào t, size, code; nhớ mã lỗi nếu có
  read -r t size code; [[ $code == 2* ]] || loi=$code
}
ghi_dong() {   # tên, mảng thời gian (ms), byte, http
  local name=$1 size=$2 code=${loi:-$3}; shift 3; loi=""
  local sorted=($(printf "%s\n" "$@" | sort -n))
  printf "%s\t%s\t%s\t%s\t%s\t%s\n" "$name" "${sorted[$((${#sorted[@]}/2))]}" "${sorted[0]}" "${sorted[-1]}" "$size" "$code" | tee -a "$OUT"
}

goi() {        # method, path, body → in "ms byte http"
  local body=(); [ -n "$3" ] && body=(-d "$3")
  curl -s -o /dev/null -m 180 -w "%{time_total} %{size_download} %{http_code}" -X "$1" \
    -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" "${body[@]}" "$H/$2" |
    awk '{printf "%.0f %s %s", $1*1000, $2, $3}'
}

for c in "${READS[@]}"; do
  name="${c%%|*}"; path="${c#*|}"
  ghi_kq < <(goi GET "$path")                              # làm nóng
  times=()
  for ((r=0; r<RUNS; r++)); do ghi_kq < <(goi GET "$path"); times+=("$t"); done
  ghi_dong "$name" "$size" "$code" "${times[@]}"
done

# Body chỉ dùng chữ không dấu: Git Bash trên Windows gửi chữ có dấu trong tham số curl sai mã hóa → 400.
# Thao tác ghi: mỗi lần một đơn Chờ thu + Chờ phục vụ khác nhau (mới nhất trước), lấy thẳng từ DB thử
don_cho() {
  sqlcmd -S . -E -C -d QuanCaPheDB_Bench -h -1 -W -Q "SET NOCOUNT ON; SELECT TOP ($1) MaDonHang FROM DonHang
    WHERE TrangThaiThanhToan = 'PENDING' AND TrangThaiPhucVu = 'WAITING' ORDER BY MaDonHang DESC" | tr -d '\r'
}
do_ghi() {     # tên, method, đường dẫn có {id}, body
  local name=$1 method=$2 path=$3 body=$4 ids times=() t size code
  ids=($(don_cho $((RUNS + 1))))
  [ ${#ids[@]} -le "$RUNS" ] && { echo "Không đủ đơn chờ để đo: $name"; return; }
  ghi_kq < <(goi "$method" "${path//\{id\}/${ids[0]}}" "$body")       # làm nóng
  for ((r=1; r<=RUNS; r++)); do
    ghi_kq < <(goi "$method" "${path//\{id\}/${ids[$r]}}" "$body"); times+=("$t")
  done
  ghi_dong "$name" "$size" "$code" "${times[@]}"
}
do_ghi "Ghi: bắt đầu pha (trừ kho)" PUT "don-hang/{id}/trang-thai-phuc-vu" '{"trangThaiPhucVu":"PREPARING"}'
do_ghi "Ghi: hủy đơn chờ phục vụ" POST "don-hang/{id}/huy" '{"lyDoHuy":"Do hieu nang"}'

times=()
ghi_kq < <(goi POST "nguyen-lieu/4/nhap-kho" '{"soLuong":1}')
for ((r=0; r<RUNS; r++)); do ghi_kq < <(goi POST "nguyen-lieu/4/nhap-kho" '{"soLuong":1}'); times+=("$t"); done
ghi_dong "Ghi: nhập kho 1 nguyên liệu" "$size" "$code" "${times[@]}"
