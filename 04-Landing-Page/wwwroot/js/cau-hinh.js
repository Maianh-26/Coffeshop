// =====================================================================
// CẤU HÌNH CỦA TRANG — thông tin quán + địa chỉ API.
// Menu (món, giá, ảnh) KHÔNG nằm ở đây: trang tải trực tiếp từ API backend mỗi lần mở,
// nên đổi món / giá / ảnh trên web admin là trang tự cập nhật.
// =====================================================================

// Địa chỉ backend (CoffeeShop.Api). Khi đăng lên mạng, đổi thành địa chỉ thật của API, có "/" ở cuối.
const API_URL = "http://localhost:3000/";

// Thông tin quán. Để trống ("") mục nào chưa có — trang sẽ ẩn mục đó.
const QUAN = {
  ten: "Coffee Shop",
  gioiThieu: "Cà phê pha phin, trà sữa, trà trái cây và bánh ngọt làm mỗi ngày.",
  gioMoCua: "7:00 – 23:00",        // ví dụ: "7:00 – 22:00 mỗi ngày"
  diaChi: "Số 123, An Đào A, Gia Lâm, Hà Nội",          // ví dụ: "Số nhà, đường, phường, quận"
  dienThoai: "",       // đang ẩn; muốn hiện thì ghi trong ngoặc kép để giữ số 0 đầu, ví dụ: "0901 234 567"
  banDo: "",           // link Google Maps
  facebook: "",        // link trang Facebook
  anhVeQuan: "images/ve-quan.webp",   // ảnh ở khối "Giới thiệu" (để trống thì dùng hình vẽ)
  veQuan: [
    "Một góc nhỏ để ngồi lâu, nói chuyện hay làm việc. Mỗi ly được pha theo khẩu vị bạn chọn.",
  ],
  // Ba điều khách nên biết về quán (icon: tên Bootstrap Icons).
  diemNoiBat: [
    { icon: "bi-tablet", tieuDe: "Gọi món tại bàn", moTa: "Chọn món trên tablet, không cần xếp hàng ở quầy." },
    { icon: "bi-sliders", tieuDe: "Pha theo ý bạn", moTa: "Bớt đá, bớt đường tùy khẩu vị." },
    { icon: "bi-qr-code", tieuDe: "Trả tiền nhanh", moTa: "Tiền mặt tại quầy hoặc quét mã QR chuyển khoản." },
  ],
};

// Món được giới thiệu — ghi MÃ MÓN (maTenMon, xem ở API_URL + "api/v1/mon?limit=100"), nên đổi tên món trên web admin không ảnh hưởng.
// Món đã ngừng bán / xóa thì trang tự thay bằng món bán chạy.
const GIOI_THIEU = {
  // 3 ảnh ghép ở đầu trang
  dauTrang: [
    9,    // Cappuccino
    21,   // Trà đào cam sả
    31,   // Bánh Tiramisu
  ],
  // Khối "Món best seller của quán" (3 món)
  noiBat: [
    4,    // Cà phê muối
    12,   // Trà sữa trân châu đường đen
    35,   // Bánh Cheesecake dâu tây
  ],
};

// Trang trí Tết kiểu cắt giấy (cành đào treo đèn lồng, lì xì; ruy băng đỏ; đèn lồng chân trang). Qua Tết đổi thành false để tắt.
const TET = true;
