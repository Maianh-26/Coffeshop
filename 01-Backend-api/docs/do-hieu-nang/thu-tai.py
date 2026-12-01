"""Thử tải đọc + ghi cùng lúc trên API chạy DB thử (cổng 3100) — đo tranh khóa giữa báo cáo dài và thao tác bán hàng.

  python -X utf8 thu-tai.py <nhãn> [--giay 60] [--ghi 6] [--doc 3] [--nghi 0]

- <ghi> luồng "quầy": đặt món như tablet (không token) → bắt đầu pha (trừ kho) → thu tiền, lặp lại; nghỉ ngẫu nhiên
  0–<nghi> giây giữa hai đơn (0 = liên tục, kịch bản áp lực; ví dụ 6 = quán đông bình thường).
- <doc> luồng "chủ quán": mở dashboard 1 năm (doanh thu, món, topping, giờ cao điểm) + lịch sử kho 1 năm, lặp liên tục.
- Trước khi chạy nhập bù kho qua API (có ghi lịch sử → đối soát kho vẫn khớp) để không hết nguyên liệu giữa chừng.
- Kết quả: thu-tai-<nhãn>.tsv (số lần, p50, p95, lớn nhất, số lỗi theo thao tác) + số deadlock SQL Server trong lúc chạy.
Chỉ dùng cho DB thử: script dừng nếu API trỏ vào CSDL có dưới 500.000 đơn (DB thật / kiểm thử chỉ vài chục đơn).
"""
import argparse, json, random, statistics, subprocess, threading, time, urllib.error, urllib.request
from datetime import datetime, timedelta, timezone
from pathlib import Path

API = "http://localhost:3100/api/v1/"


def goi(method, path, body=None, token=None):
    """Trả (ms, mã HTTP, JSON hoặc None)."""
    req = urllib.request.Request(API + path, method=method,
                                 data=json.dumps(body).encode() if body is not None else None,
                                 headers={"Content-Type": "application/json",
                                          **({"Authorization": f"Bearer {token}"} if token else {})})
    t = time.perf_counter()
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            raw, code = r.read(), r.status
    except urllib.error.HTTPError as e:
        raw, code = e.read(), e.code
    except Exception:          # hết giờ chờ / mất kết nối
        return (time.perf_counter() - t) * 1000, 0, None
    ms = (time.perf_counter() - t) * 1000
    try:
        return ms, code, json.loads(raw) if raw else None
    except ValueError:
        return ms, code, None


def so_deadlock():
    out = subprocess.run(["sqlcmd", "-S", ".", "-E", "-C", "-h", "-1", "-W", "-Q",
                          "SET NOCOUNT ON; SELECT cntr_value FROM sys.dm_os_performance_counters "
                          "WHERE counter_name LIKE 'Number of Deadlocks/sec%' AND instance_name = '_Total'"],
                         capture_output=True, text=True).stdout
    return int(out.split()[0])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("nhan"); ap.add_argument("--giay", type=int, default=60)
    ap.add_argument("--ghi", type=int, default=6); ap.add_argument("--doc", type=int, default=3)
    ap.add_argument("--nghi", type=float, default=0)
    a = ap.parse_args()

    _, code, kq = goi("GET", "health")
    if code != 200:
        raise SystemExit("API chưa chạy ở cổng 3100")
    _, _, dn = goi("POST", "auth/dang-nhap", {"tenDangNhap": "quanly", "matKhau": "QuanLy@123"})
    token = dn["token"]

    # Chặn chạy nhầm DB thật: DB thử có ~1 triệu đơn
    _, _, trang = goi("GET", "don-hang?page=1&limit=1", token=token)
    if trang["meta"]["total"] < 500_000:
        raise SystemExit("API không trỏ vào DB thử 1 triệu đơn — dừng")

    for nl in goi("GET", "nguyen-lieu", token=token)[2]:
        if goi("POST", f"nguyen-lieu/{nl['maNguyenLieu']}/nhap-kho", {"soLuong": 1_000_000, "ghiChu": "Nhap bu thu tai"}, token)[1] != 200:
            raise SystemExit(f"Nhập bù kho thất bại: {nl['tenNguyenLieu']}")
    mons = goi("GET", "mon?limit=100&coTheBan=true", token=token)[2]["data"]
    sizes = [k["maChiTietMon"] for m in mons for k in m["kichThuoc"] if k["dangApDung"]]

    hom_nay = (datetime.now(timezone.utc) + timedelta(hours=7)).date()
    nam = f"tuNgay={hom_nay - timedelta(days=364)}T00:00:00&denNgay={hom_nay}T23:59:59.997"
    doc_ops = [("Dashboard: doanh thu 1 năm", f"bao-cao/doanh-thu?{nam}"),
               ("Dashboard: món bán chạy 1 năm", f"bao-cao/mon-ban-chay?soLuong=5&{nam}"),
               ("Dashboard: topping 1 năm", f"bao-cao/topping-ban-chay?{nam}"),
               ("Dashboard: giờ cao điểm 1 năm", f"bao-cao/gio-cao-diem?{nam}"),
               ("Lịch sử kho 1 năm", f"lich-su-kho?page=1&limit=10&{nam}")]

    kq, khoa = {}, threading.Lock()
    het_gio = time.time() + a.giay

    def ghi_lai(ten, ms, code):
        with khoa:
            kq.setdefault(ten, []).append((ms, code))

    def quay():
        r = random.Random()
        while time.time() < het_gio:
            ms, code, don = goi("POST", "don-hang", {"chiTiet": [{"maChiTietMon": r.choice(sizes), "soLuong": 1}
                                                                 for _ in range(r.randint(1, 3))]})
            ghi_lai("Tablet: đặt món", ms, code)
            if code != 201:
                time.sleep(1)   # lỗi thì nghỉ, không gọi dồn
                continue
            ms, code, _ = goi("PUT", f"don-hang/{don['maDonHang']}/trang-thai-phuc-vu", {"trangThaiPhucVu": "PREPARING"}, token)
            ghi_lai("Quầy: bắt đầu pha", ms, code)
            ms, code, _ = goi("POST", f"don-hang/{don['maDonHang']}/thanh-toan", {"phuongThucThanhToan": "CASH"}, token)
            ghi_lai("Quầy: thu tiền", ms, code)
            time.sleep(r.uniform(0, a.nghi))

    def chu_quan():
        while time.time() < het_gio:
            for ten, path in doc_ops:
                ms, code, _ = goi("GET", path, token=token)
                ghi_lai(ten, ms, code)

    dl0 = so_deadlock()
    luong = [threading.Thread(target=quay) for _ in range(a.ghi)] + [threading.Thread(target=chu_quan) for _ in range(a.doc)]
    for t in luong: t.start()
    for t in luong: t.join()
    deadlock = so_deadlock() - dl0

    out = Path(__file__).with_name(f"thu-tai-{a.nhan}.tsv")
    with out.open("w", encoding="utf-8", newline="\n") as f:
        f.write("thao_tac\tso_lan\tp50_ms\tp95_ms\tmax_ms\tloi\n")
        for ten, ds in kq.items():
            t = sorted(ms for ms, _ in ds)
            loi = sum(1 for _, c in ds if not 200 <= c < 300)
            p95 = t[min(len(t) - 1, int(len(t) * 0.95))]
            dong = f"{ten}\t{len(t)}\t{statistics.median(t):.0f}\t{p95:.0f}\t{t[-1]:.0f}\t{loi}"
            f.write(dong + "\n"); print(dong)
        f.write(f"Deadlock SQL Server\t{deadlock}\t\t\t\t\n")
    print(f"Deadlock SQL Server trong lúc chạy: {deadlock}  → {out.name}")


if __name__ == "__main__":
    main()
