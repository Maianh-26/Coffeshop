import 'package:flutter/foundation.dart';

import 'models/menu_models.dart';
import 'services/api_client.dart';
import 'services/order_api.dart';

class CartLine {
  /// Ảnh chụp món + size + topping tại lúc thêm vào giỏ (giống TenMonLuu / DonGiaBan của đơn hàng)
  final Mon product;
  final GiaSize size;
  final String ice;
  final String sugar;

  /// Topping đã chọn (theo thứ tự danh sách từ API)
  final List<ToppingItem> toppings;
  final int qty;

  const CartLine({
    required this.product,
    required this.size,
    required this.ice,
    required this.sugar,
    this.toppings = const [],
    required this.qty,
  });

  String get key =>
      '${size.maChiTietMon}|$ice|$sugar|${toppings.map((t) => t.maTopping).join(',')}';

  int get toppingTotal => toppings.fold(0, (s, t) => s + t.giaThem);

  /// Giá 1 phần sau khuyến mãi, gồm topping
  int get price => size.giaSauGiam + toppingTotal;

  /// Giá 1 phần gốc, gồm topping (topping không giảm giá)
  int get oldPrice => size.giaBan + toppingTotal;

  /// Đá/đường không có cột riêng trong CSDL -> ghi vào GhiChu.
  /// '' = danh mục không cho chọn mục đó (web admin để trống) -> không ghi.
  String? get ghiChu {
    final parts = [
      if (ice.isNotEmpty) 'đá $ice',
      if (sugar.isNotEmpty) 'đường $sugar',
    ];
    if (parts.isEmpty) return null;
    final s = parts.join(', ');
    return s[0].toUpperCase() + s.substring(1);
  }

  /// Dòng mô tả ngắn trong giỏ: "Cỡ M · 50% đá · 50% đường"
  String get moTa => [
    'Cỡ ${size.maKichThuoc}',
    if (ice.isNotEmpty) '$ice đá',
    if (sugar.isNotEmpty) '$sugar đường',
  ].join(' · ');

  /// Một dòng của POST /don-hang (DongDatMonRequest) — dùng khi nối API đặt món
  Map<String, dynamic> toOrderJson() => {
    'maChiTietMon': size.maChiTietMon,
    'soLuong': qty,
    if (ghiChu != null) 'ghiChu': ghiChu,
    if (toppings.isNotEmpty)
      'toppings': [for (final t in toppings) t.maTopping],
  };

  CartLine copyWith({int? qty}) => CartLine(
    product: product,
    size: size,
    ice: ice,
    sugar: sugar,
    toppings: toppings,
    qty: qty ?? this.qty,
  );
}

/// Trạng thái giỏ hàng dùng chung cho toàn app (cung cấp qua Provider).
class CartStore extends ChangeNotifier {
  final List<CartLine> _lines = [];

  List<CartLine> get lines => List.unmodifiable(_lines);
  int get count => _lines.fold(0, (s, l) => s + l.qty);
  int get subtotal => _lines.fold(0, (s, l) => s + l.oldPrice * l.qty);
  int get total => _lines.fold(0, (s, l) => s + l.price * l.qty);
  int get saved => subtotal - total;
  int get maxDiscount =>
      _lines.fold(0, (m, l) => l.product.discount > m ? l.product.discount : m);

  /// Mã khuyến mãi đang được áp dụng cho các món trong giỏ
  List<String> get promoCodes => {
    for (final l in _lines)
      if (l.product.discount > 0) l.product.khuyenMai!.code,
  }.toList();

  // ---------------------------------------------------------------- Đơn hàng trên server
  DonHang? _order;
  String? _orderSig;

  /// Dấu vết nội dung giỏ: đổi món / số lượng -> đơn cũ không còn đúng
  String get _sig => _lines.map((l) => '${l.key}x${l.qty}').join(';');

  /// Đơn đã tạo cho ĐÚNG giỏ hiện tại (để mở lại không sinh thêm đơn trùng)
  DonHang? get pendingOrder => _orderSig == _sig ? _order : null;

  /// Tạo đơn trên server (POST /don-hang). Tablet không cho chọn cách trả: đơn luôn tạo kèm QR;
  /// nếu khách trả tiền mặt thì nhân viên xác nhận trên web admin (đơn đổi sang CASH lúc đó).
  /// Giỏ không đổi -> dùng lại đơn cũ, không tạo đơn trùng; hỏi lại server trước vì nhân viên có thể
  /// đã sửa đơn (lấy tổng tiền mới) hoặc hủy đơn (tạo đơn mới).
  /// Đóng rồi mở lại popup khi lần trước chưa xong -> chờ chung lần đó.
  Future<DonHang> checkout(OrderApi api) {
    final sig = _sig;
    final dangChay = _dangDat;
    if (dangChay != null && _dangDatSig == sig) return dangChay;
    final f = _checkout(api, sig);
    _dangDat = f;
    _dangDatSig = sig;
    void xong() {
      if (identical(_dangDat, f)) _dangDat = null;
    }

    f.then((_) => xong(), onError: (_) => xong());
    return f;
  }

  Future<DonHang>? _dangDat;
  String? _dangDatSig;

  Future<DonHang> _checkout(OrderApi api, String sig) async {
    final existing = pendingOrder;
    if (existing != null) {
      final st = await api.trangThai(existing.maDonHang);
      if (st.trangThai != 'CANCELLED') {
        final now = existing.capNhat(st);
        // Trả lời về muộn, giỏ đã sang đơn khác -> không ghi đè đơn mới
        if (_order?.maDonHang == now.maDonHang) _order = now;
        return now;
      }
      quenDon(existing.maDonHang);
      // Khách đã đóng popup và sửa giỏ trong lúc chờ -> không đặt ngầm giỏ đang sửa dở
      if (_sig != sig) {
        throw const ApiException(
          'GIO_DA_DOI',
          'Giỏ hàng đã thay đổi. Vui lòng thử lại.',
        );
      }
    }
    final order = await api.datMon([
      for (final l in _lines) l.toOrderJson(),
    ], PhuongThuc.qr);
    if (_sig == sig) {
      _order = order;
      _orderSig = sig;
    }
    return order;
  }

  /// Đơn đã bị hủy trên web admin -> quên đơn đó, lần bấm Thanh toán sau sẽ tạo đơn mới
  void quenDon(int maDonHang) {
    if (_order?.maDonHang != maDonHang) return;
    _order = null;
    _orderSig = null;
  }

  void _merge(CartLine line) {
    final i = _lines.indexWhere((l) => l.key == line.key);
    if (i >= 0) {
      _lines[i] = _lines[i].copyWith(qty: _lines[i].qty + line.qty);
    } else {
      _lines.add(line);
    }
  }

  void add(CartLine line) {
    _merge(line);
    notifyListeners();
  }

  void replace(String oldKey, CartLine line) {
    _lines.removeWhere((l) => l.key == oldKey);
    _merge(line);
    notifyListeners();
  }

  void setQty(String key, int qty) {
    final i = _lines.indexWhere((l) => l.key == key);
    if (i < 0) return;
    _lines[i] = _lines[i].copyWith(qty: qty);
    notifyListeners();
  }

  void remove(String key) {
    _lines.removeWhere((l) => l.key == key);
    notifyListeners();
  }

  void clear() {
    _lines.clear();
    _order = null;
    _orderSig = null;
    notifyListeners();
  }
}
