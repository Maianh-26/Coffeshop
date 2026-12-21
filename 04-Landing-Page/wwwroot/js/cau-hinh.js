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
  gioMoCua: "",        // ví dụ: "7:00 – 22:00 mỗi ngày"
  diaChi: "",          // ví dụ: "Số nhà, đường, phường, quận"
  dienThoai: "",       // ghi trong ngoặc kép để giữ số 0 đầu, ví dụ: "0901 234 567"
  banDo: "",           // link Google Maps
  facebook: "",        // link trang Facebook
  anhVeQuan: "images/ve-quan.webp",   // ảnh ở khối "Giới thiệu" (để trống thì dùng hình vẽ)
  veQuan: [
    "Một góc nhỏ để ngồi lâu, nói chuyện hay làm việc. Mỗi ly được pha theo đúng size và khẩu vị bạn chọn.",
  ],
  // Ba điều khách nên biết về quán (icon: tên Bootstrap Icons).
  diemNoiBat: [
    { icon: "bi-tablet", tieuDe: "Gọi món tại bàn", moTa: "Chọn món trên tablet, không cần xếp hàng ở quầy." },
    { icon: "bi-sliders", tieuDe: "Pha theo ý bạn", moTa: "Chọn size, bớt đá, bớt đường." },
    { icon: "bi-qr-code", tieuDe: "Trả tiền nhanh", moTa: "Tiền mặt tại quầy hoặc quét mã QR chuyển khoản." },
  ],
};

// Món được giới thiệu — ghi đúng TÊN MÓN như trên web admin. Tên nào không còn trong menu thì bị bỏ qua;
// không khớp tên nào thì trang tự lấy món đầu tiên của mỗi danh mục.
const GIOI_THIEU = {
  dauTrang: ["Cappuccino", "Trà đào cam sả", "Bánh Tiramisu"],   // 3 ảnh ghép ở đầu trang
  noiBat: ["Cà phê muối", "Trà sữa trân châu đường đen", "Bánh Cheesecake dâu tây"],   // khối "Món best seller của quán" (3 món)
};

// Trang trí Tết kiểu cắt giấy (cành đào treo đèn lồng, lì xì; ruy băng đỏ; đèn lồng chân trang). Qua Tết đổi thành false để tắt.
const TET = true;
