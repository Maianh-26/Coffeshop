// Danh mục, món, giá, khuyến mãi, topping đều lấy từ API (xem providers/menu_provider.dart).
// File này chỉ còn các hằng số giao diện không có trong CSDL.

/// Mức đá / đường khách chọn: chỉ là yêu cầu riêng, không có cột trong CSDL, không đổi công thức hay lượng trừ kho
/// -> gửi kèm vào ChiTietDonHang.GhiChu khi đặt món.
const iceLevels = ['50%', '100%'];
const sugarLevels = ['30%', '50%', '100%'];
const mucMacDinh = '50%';

const aboutHeroImage =
    'https://images.unsplash.com/photo-1447933601403-0c6688de566e?auto=format&fit=crop&w=1200&q=70';

/// Mô tả món ở trang Giới thiệu (bảng TenMon chưa có cột MoTa) — tra theo tên món.
const productDescriptions = {
  // === 1. CÀ PHÊ (10 MÓN) ===
  'cà phê đen đá':
      'Cà phê phin nguyên chất pha đậm, rót qua đá lạnh. Vị đắng mạnh mẽ, hậu ngọt nhẹ và thơm mùi rang – dành cho người thích cà phê "thật".',
  'cà phê sữa đá':
      'Được pha chế từ cà phê rang xay đậm đặc kết hợp sữa đặc và đá viên. Mang lại hương vị đậm đà, đắng nhẹ đặc trưng xen lẫn vị ngọt béo ngậy, giúp sảng khoái tức thì.',
  'bạc xỉu đá':
      'Nhiều sữa, ít cà phê: sữa tươi và sữa đặc hòa cùng một chút cà phê phin. Ngọt dịu, béo thơm, dễ uống cho cả người mới làm quen với cà phê.',
  'cà phê muối':
      'Cà phê đậm phủ lớp kem muối mặn nhẹ, béo mịn. Vị mặn khéo léo làm nổi bật vị ngọt và giảm đắng, tạo hậu vị cân bằng khó quên.',
  'cà phê cốt dừa':
      'Sự kết hợp độc đáo giữa cà phê phin đậm đà và cốt dừa xay béo ngậy, mát lạnh. Mang lại hương vị thơm bùi đặc trưng, ngọt dịu hài hòa, đánh thức mọi giác quan.',
  'cà phê trứng':
      'Lòng đỏ trứng gà đánh bông mịn màng như kem phủ trên nền cà phê nóng đậm đà. Vị béo thơm ngậy hòa quyện chút đắng nhẹ tinh tế.',
  'americano đá':
      'Espresso Arabica chiết xuất chuẩn vị pha loãng cùng nước tinh khiết và đá viên. Vị đắng thanh nhẹ, hương thơm tinh tế, tỉnh táo sảng khoái.',
  'latte nóng':
      'Được tạo nên từ espresso đậm đặc kết hợp với sữa tươi đánh nóng và lớp bọt sữa mỏng mịn. Hương vị cân bằng, béo nhẹ, êm dịu.',
  'cappuccino':
      'Espresso kết hợp sữa nóng và lớp bọt sữa dày mịn theo tỉ lệ cân bằng. Thơm béo, vị cà phê rõ nét, điểm xuyết bột cacao thơm dịu trên mặt ly.',
  'caramel macchiato':
      'Sự hòa quyện quyến rũ giữa sữa tươi béo ngậy, espresso đậm đà và lớp sốt caramel ngọt dịu thơm lừng.',

  // === 2. TRÀ SỮA (10 MÓN) ===
  'trà sữa truyền thống':
      'Hồng trà đậm vị pha cùng kem sữa theo công thức truyền thống. Thơm béo, ngọt vừa, hợp nhất khi đi kèm trân châu đen dai mềm.',
  'trà sữa trân châu đường đen':
      'Sữa tươi thanh trùng béo mịn hòa quyện cùng đường đen Hàn Quốc thơm nồng mùi mật mía. Vị ngọt đậm đà, hấp dẫn khó cưỡng.',
  'trà sữa matcha':
      'Bột trà xanh Matcha Nhật Bản thanh chát nhẹ hòa quyện cùng sữa tươi thanh trùng béo mịn, mang lại cảm giác thư thái, dễ chịu.',
  'trà sữa oolong nướng':
      'Trà Oolong rang kỹ dậy hương khói đặc trưng kết hợp nền kem sữa béo thơm, hậu vị đậm trà không gây ngán.',
  'trà sữa thái xanh':
      'Trà xanh lài thanh mát pha cùng hương thảo mộc Thái xanh đặc trưng và sữa đặc ngọt ngào, mát lạnh giải nhiệt.',
  'trà sữa thái đỏ':
      'Hồng trà đậm đà kết hợp hương trà Thái đỏ truyền thống, sắc cam bắt mắt cùng vị béo ngậy khó quên.',
  'trà sữa socola kem cheese':
      'Vị cacao nguyên chất đậm đà hòa cùng hồng trà và phủ lớp kem phô mai mặn béo mịn màng hấp dẫn.',
  'trà sữa khoai môn':
      'Hương khoai môn bùi béo tự nhiên hòa quyện cùng hồng trà đậm vị và sữa tươi thanh mát, ngọt dịu dễ uống.',
  'trà sữa bạc hà':
      'Trà xanh sữa mát lạnh sảng khoái với hương bạc hà the nhẹ đánh thức vị giác ngay từ ngụm đầu tiên.',
  'trà sữa hạt dẻ nướng':
      'Trà Oolong thơm lừng kết hợp vị hạt dẻ nướng bùi béo đặc trưng, mang lại cảm giác ấm áp và lạ miệng.',

  // === 3. TRÀ TRÁI CÂY (10 MÓN) ===
  'trà đào cam sả':
      'Trà đen ủ thơm kết hợp đào ngâm giòn ngọt, cam vàng tươi và sả. Thanh mát, chua ngọt hài hòa, thơm nhẹ mùi sả – giải nhiệt tức thì.',
  'trà vải hoa hồng':
      'Trà xanh lài ướp hương thanh tao kết hợp cùng những trái vải ngâm mọng nước, ngọt dịu và thơm mát.',
  'trà dâu tằm pha lê':
      'Trà lài thanh khiết hòa quyện vị chua ngọt tự nhiên từ dâu tằm, sắc đỏ ruby bắt mắt, giải nhiệt cực đã.',
  'trà chanh leo nhiệt đới':
      'Vị chua thanh sảng khoái đặc trưng của chanh leo nhiệt đới kết hợp nền trà xanh lài mát lạnh.',
  'trà ổi hồng kem cheese':
      'Trà ổi hồng thơm ngọt dịu dàng cân bằng hoàn hảo với lớp kem cheese mặn béo mịn màng phía trên.',
  'trà sen vàng củ năng':
      'Trà Oolong thanh khiết điểm hạt sen bùi bùi, củ năng giòn sần sật và lớp kem sữa béo mịn.',
  'trà mãng cầu xiêm':
      'Sự kết hợp độc đáo giữa trà xanh lài thanh nhẹ và vị chua ngọt đậm đà đặc trưng của mãng cầu xiêm.',
  'trà dứa bạc hà':
      'Hương dứa nhiệt đới ngọt thơm hòa cùng lá bạc hà the mát sảng khoái, đánh bay cái nóng tức thì.',
  'trà táo xanh kiwi':
      'Vị chua ngọt giòn tan của táo xanh và kiwi tươi mát trên nền trà xanh giải khát nhẹ nhàng.',
  'trà hibiscus hạt chia':
      'Trà hoa bụp giấm đỏ ruby chua thanh tự nhiên kết hợp hạt chia giòn vui miệng, giàu vitamin và thanh mát.',

  // === 4. BÁNH NGỌT (10 MÓN) ===
  'bánh tiramisu':
      'Bánh tiramisu mềm mịn với lớp kem mascarpone béo nhẹ, cốt bánh thấm cà phê espresso và phủ bột cacao – món ngọt hoàn hảo đi kèm cà phê.',
  'bánh croissant bơ tỏi':
      'Bánh sừng bò ngàn lớp nướng giòn rụm, thơm nức mùi bơ lạt hòa quyện cùng sốt tỏi nướng béo ngậy.',
  'bánh red velvet':
      'Sự hòa quyện tinh tế giữa cốt bánh bông lan nhung đỏ mềm ẩm và lớp kem phô mai béo ngậy, chua nhẹ thanh tao.',
  'bánh mousse chanh leo':
      'Lớp kem mousse mềm tan mát lạnh phủ sốt chanh leo chua ngọt thanh thoát, ăn mãi không ngán.',
  'bánh cheesecake dâu tây':
      'Bánh phô mai nướng béo ngậy, mịn màng kết hợp cùng lớp mứt dâu tây chua ngọt hài hòa.',
  'bánh brownie socola':
      'Bánh socola đen nướng đậm vị, kết cấu mềm ẩm đặc trưng dành riêng cho những tín đồ hảo ngọt.',
  'bánh su kem vỏ giòn':
      'Lớp vỏ bánh nướng giòn nhẹ ôm trọn phần nhân kem trứng sữa mát lạnh, béo mịn bên trong.',
  'bánh bông lan trứng muối':
      'Cốt bánh bông lan mềm xốp phủ sốt phô mai béo ngậy, chà bông đậm đà và trứng muối bùi mặn.',
  'bánh matcha opera':
      'Nhiều lớp bánh hạnh nhân, kem bơ và trà xanh Matcha Nhật Bản đắng nhẹ thanh tao, tinh tế.',
  'bánh tart trứng':
      'Đế bánh ngàn lớp giòn tan nâng đỡ phần nhân kem trứng nướng vàng óng, thơm béo ngậy.',
};

String describe(String tenMon) =>
    productDescriptions[tenMon.trim().toLowerCase()] ?? '';

const _chuCoDau = {
  'a': 'àáảãạăằắẳẵặâầấẩẫậ',
  'd': 'đ',
  'e': 'èéẻẽẹêềếểễệ',
  'i': 'ìíỉĩị',
  'o': 'òóỏõọôồốổỗộơờớởỡợ',
  'u': 'ùúủũụưừứửữự',
  'y': 'ỳýỷỹỵ',
};
final _boDau = {
  for (final e in _chuCoDau.entries)
    for (final c in e.value.split('')) c: e.key,
};

/// Bỏ dấu tiếng Việt của chữ thường: "trà sữa" → "tra sua"
String boDau(String s) => s.split('').map((c) => _boDau[c] ?? c).join();

String formatVnd(int n) => '${formatSo(n)}đ';

/// Số kiểu Việt Nam, tối đa 3 số lẻ, bỏ số 0 thừa: 2.0 → "2", 12.5 → "12,5", 1500 → "1.500"
String formatSo(num n) {
  final phan = n.abs().toStringAsFixed(3).split('.');
  final s = phan[0];
  final buf = StringBuffer(n < 0 ? '-' : '');
  for (var i = 0; i < s.length; i++) {
    if (i > 0 && (s.length - i) % 3 == 0) buf.write('.');
    buf.write(s[i]);
  }
  final le = phan[1].replaceFirst(RegExp(r'0+$'), '');
  if (le.isNotEmpty) buf.write(',$le');
  return buf.toString();
}

/// Số phần tối đa của một dòng trong giỏ — Backend chỉ nhận 1 đến 50
const soLuongToiDa = 50;

/// Mỗi phần tối đa từng này topping, giống Backend (DongDatMonRequest.Toppings)
const toppingToiDa = 10;
