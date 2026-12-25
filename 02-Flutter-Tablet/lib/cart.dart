import 'dart:math';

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

  /// Món + size + topping (không kể đá / đường): cùng khóa này là cùng giá
  String get khoaGia =>
      '${size.maChiTietMon}|${toppings.map((t) => t.maTopping).join(',')}';

  int get toppingTotal => toppings.fold(0, (s, t) => s + t.giaThem);

  /// Giá 1 phần sau khuyến mãi, gồm topping
  int get price => size.giaSauGiam + toppingTotal;

  /// Giá 1 phần gốc, gồm topping (topping không giảm giá)
  int get oldPrice => size.giaBan + toppingTotal;

  /// Đá/đường không có cột riêng trong CSDL -> ghi vào GhiChu.
  /// '' = món không có mục đó (bánh) -> không ghi.
  String? get ghiChu {
    final parts = [
      if (ice.isNotEmpty) 'đá $ice',
      if (sugar.isNotEmpty) 'đường $sugar',
    ];
    if (parts.isEmpty) return null;
    final s = parts.join(', ');
    return s[0].toUpperCase() + s.substring(1);
  }

  /// Dòng mô tả ngắn trong giỏ: "Cỡ M · 50% đá · 50% đường". Món một giá không ghi cỡ, bánh -> ''.
  String get moTa => [
    if (product.theoSize) 'Cỡ ${size.maKichThuoc}',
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
  num get maxDiscount => _lines.fold<num>(
    0,
    (m, l) => l.product.discount > m ? l.product.discount : m,
  );

  /// Mã khuyến mãi đang được áp dụng cho các món trong giỏ
  List<String> get promoCodes => {
    for (final l in _lines)
      if (l.product.discount > 0) l.product.khuyenMai!.code,
  }.toList();

  // ---------------------------------------------------------------- Đơn hàng trên server
  DonHang? _order;
  String? _orderSig;

  /// Các dòng của giỏ lúc tạo đơn
  List<CartLine> _orderLines = const [];

  /// Dấu vết nội dung giỏ: đổi món / số lượng -> đơn cũ không còn đúng
  String get _sig => _lines.map((l) => '${l.key}x${l.qty}').join(';');

  /// Đơn đã tạo cho ĐÚNG giỏ hiện tại (để mở lại không sinh thêm đơn trùng)
  DonHang? get pendingOrder => _orderSig == _sig ? _order : null;

  /// Tạo đơn trên server (POST /don-hang). Tablet không cho chọn cách trả: đơn luôn tạo kèm QR;
  /// nếu khách trả tiền mặt thì nhân viên xác nhận trên web admin (đơn đổi sang CASH lúc đó).
  /// Giỏ không đổi -> dùng lại đơn cũ, không tạo đơn trùng; hỏi lại server trước vì nhân viên có thể
  /// đã sửa đơn (lấy tổng tiền mới) hoặc hủy đơn (tạo đơn mới).
  /// Giỏ đã đổi sau khi đặt -> tạo đơn mới, server hủy luôn đơn cũ chưa thu tiền (không để đơn treo).
  /// Các lần gọi chạy lần lượt: cùng giỏ thì chờ chung lần đang chạy, khác giỏ thì chờ lần trước xong
  /// (để biết đơn cũ cần thay).
  Future<DonHang> checkout(OrderApi api) {
    final sig = _sig;
    final truoc = _dangDat;
    if (truoc != null && _dangDatSig == sig) return truoc;
    final f = _checkout(api, sig, truoc);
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

  Future<DonHang> _checkout(
    OrderApi api,
    String sig,
    Future<DonHang>? truoc,
  ) async {
    final dong = List.of(_lines);
    if (truoc != null) {
      try {
        await truoc;
      } catch (_) {
        // Lần trước lỗi: không có đơn cũ mới, cứ đặt tiếp
      }
    }

    final cu = _order;
    if (cu != null && _orderSig == sig) {
      final st = await api.trangThai(cu.maDonHang);
      if (st.trangThai != 'CANCELLED') return _order = cu.capNhat(st);
      quenDon(cu.maDonHang);
    }
    // Khách đã đóng popup và sửa giỏ trong lúc chờ -> không đặt ngầm giỏ đang sửa dở
    if (_sig != sig) {
      throw const ApiException(
        'GIO_DA_DOI',
        'Giỏ hàng đã thay đổi. Vui lòng thử lại.',
      );
    }

    final maDonCu = _order?.maDonHang;
    try {
      final order = await api.datMon(
        [for (final l in dong) l.toOrderJson()],
        PhuongThuc.qr,
        maDonCu: maDonCu,
      );
      _order = order;
      _orderSig = sig;
      _orderLines = dong;
      return order;
    } on ApiException catch (e) {
      if (e.code != 'DON_CU_DA_THU' || cu == null) rethrow;
      // Đơn cũ đã được thu -> báo đã thanh toán đơn đó, không tính tiền lại món đã trả
      return _order = cu.capNhat(await api.trangThai(cu.maDonHang));
    }
  }

  /// Đơn đã thu tiền: bỏ khỏi giỏ đúng phần đã trả, món khách thêm sau khi đặt đơn thì giữ lại.
  /// Khách chỉ đổi đá / đường của món đã trả (cùng món, size, topping -> cùng giá) thì cũng là phần đã trả.
  void daThu(DonHang order) {
    if (_order?.maDonHang == order.maDonHang) {
      final daTra = List.of(_orderLines);
      // Lượt 1: đúng món đúng tùy chọn; lượt 2: phần còn dư trừ vào món cùng giá khác đá / đường
      for (final khoa in [(CartLine l) => l.key, (CartLine l) => l.khoaGia]) {
        for (var i = 0; i < _lines.length; i++) {
          for (var j = 0; j < daTra.length; j++) {
            if (khoa(_lines[i]) != khoa(daTra[j])) continue;
            final n = min(_lines[i].qty, daTra[j].qty);
            _lines[i] = _lines[i].copyWith(qty: _lines[i].qty - n);
            daTra[j] = daTra[j].copyWith(qty: daTra[j].qty - n);
          }
        }
      }
      _lines.removeWhere((l) => l.qty == 0);
      quenDon(order.maDonHang);
    }
    notifyListeners();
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

  /// Nút "Xóa tất cả" = bắt đầu lại như khách mới: không động tới đơn đã đặt trước đó
  void clear() {
    _lines.clear();
    _order = null;
    _orderSig = null;
    notifyListeners();
  }
}
