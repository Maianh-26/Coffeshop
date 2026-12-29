import 'dart:math';

import 'package:flutter/foundation.dart';

import 'data.dart';
import 'models/menu_models.dart';
import 'services/api_client.dart';
import 'services/order_api.dart';

class CartLine {
  /// Món + size + topping theo menu mới nhất (menu tải lại thì giá trong giỏ đổi theo — CartStore.capNhatTheoMenu)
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

  CartLine copyWith({
    Mon? product,
    GiaSize? size,
    List<ToppingItem>? toppings,
    int? qty,
  }) => CartLine(
    product: product ?? this.product,
    size: size ?? this.size,
    ice: ice,
    sugar: sugar,
    toppings: toppings ?? this.toppings,
    qty: qty ?? this.qty,
  );
}

/// Một lần gửi POST /don-hang: gửi lại thì giữ nguyên mã và nội dung
class _LanGui {
  final String maGui = _maNgauNhien();

  /// Dấu vết giỏ và các dòng của giỏ lúc gửi
  final String sig;
  final List<CartLine> dong;
  final DonHang? donCu;
  _LanGui(this.sig, this.dong, this.donCu);

  static final _random = Random.secure();
  static String _maNgauNhien() => [
    for (var i = 0; i < 16; i++)
      _random.nextInt(256).toRadixString(16).padLeft(2, '0'),
  ].join();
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

  /// Lần gửi mất phản hồi: server có thể đã tạo đơn mà app chưa biết mã đơn
  _LanGui? _chuaRo;

  /// Dấu vết nội dung giỏ: đổi món / số lượng -> đơn cũ không còn đúng
  String get _sig => _lines.map((l) => '${l.key}x${l.qty}').join(';');

  /// Đơn đã tạo cho ĐÚNG giỏ hiện tại (để mở lại không sinh thêm đơn trùng)
  DonHang? get pendingOrder => _orderSig == _sig ? _order : null;

  /// Đơn đã đặt cho giỏ TRƯỚC khi khách sửa, server báo vẫn chưa thu: [checkout] sẽ hủy đơn này, nên phải hỏi khách
  /// đã chuyển khoản cho nó chưa. null = không có gì để hỏi (chưa đặt, giỏ không đổi, đơn 0đ, đã thu, đã hủy).
  Future<DonHang?> donCuChuaThu(OrderApi api) async {
    final cu = _order;
    if (cu == null || _orderSig == _sig) return null;
    final now = cu.capNhat(await api.trangThai(cu.maDonHang));
    return now.trangThaiThanhToan == 'PENDING' && now.tongTien > 0 ? now : null;
  }

  /// Tạo đơn trên server (POST /don-hang). Tablet không cho chọn cách trả: đơn luôn tạo kèm QR;
  /// nếu khách trả tiền mặt thì nhân viên xác nhận trên web admin (đơn đổi sang CASH lúc đó).
  /// Giỏ không đổi -> dùng lại đơn cũ, không tạo đơn trùng; hỏi lại server trước vì nhân viên có thể
  /// đã sửa đơn (lấy tổng tiền mới) hoặc hủy đơn (tạo đơn mới).
  /// Giỏ đã đổi sau khi đặt -> tạo đơn mới, server hủy luôn đơn cũ chưa thu tiền (không để đơn treo).
  /// Lần trước mất phản hồi -> gửi lại cùng mã, server đã tạo đơn thì trả lại đúng đơn đó.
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

    try {
      final treo = _chuaRo;
      if (treo != null && treo.sig != sig) {
        // Giỏ đã đổi sau lần gửi mất phản hồi: lấy lại đơn của lần đó trước để server hủy nó cùng lúc tạo đơn mới
        try {
          await _gui(api, treo);
        } on ApiException catch (e) {
          if (!e.daTuChoi || e.code == 'DON_CU_DA_THU') rethrow;
          // Lần đó không tạo được đơn: không có gì để thay
        }
      }
      _kiemGioChuaDoi(sig);
      return await _gui(
        api,
        _chuaRo ?? _LanGui(sig, List.of(_lines), _order),
      );
    } on ApiException catch (e) {
      final cu = _order;
      if (e.code != 'DON_CU_DA_THU' || cu == null) rethrow;
      // Đơn cũ đã được thu -> báo đã thanh toán đơn đó, không tính tiền lại món đã trả
      return _order = cu.capNhat(await api.trangThai(cu.maDonHang));
    }
  }

  /// Gửi một lần đặt món rồi nhớ đơn vừa tạo. Không rõ server đã nhận chưa -> giữ lại [_chuaRo] để gửi lại đúng lần đó.
  Future<DonHang> _gui(OrderApi api, _LanGui lan) async {
    _chuaRo = lan;
    try {
      final order = await api.datMon(
        [for (final l in lan.dong) l.toOrderJson()],
        PhuongThuc.qr,
        donCu: lan.donCu,
        maGui: lan.maGui,
      );
      // Khách đã "Xóa tất cả" trong lúc chờ -> đơn này không thuộc giỏ hiện tại
      if (!identical(_chuaRo, lan)) return order;
      _chuaRo = null;
      _order = order;
      _orderSig = lan.sig;
      _orderLines = lan.dong;
      return order;
    } on ApiException catch (e) {
      if (e.daTuChoi && identical(_chuaRo, lan)) _chuaRo = null;
      rethrow;
    }
  }

  void _kiemGioChuaDoi(String sig) {
    // Khách đã đóng popup và sửa giỏ trong lúc chờ -> không đặt ngầm giỏ đang sửa dở
    if (_sig != sig) {
      throw const ApiException(
        'GIO_DA_DOI',
        'Giỏ hàng đã thay đổi. Vui lòng thử lại.',
      );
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
      // Lần đổi giỏ còn treo là để thay đơn này: đơn đã thu thì không còn gì để thay
      if (_chuaRo?.donCu?.maDonHang == order.maDonHang) _chuaRo = null;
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

  /// Menu vừa tải lại: món trong giỏ lấy giá, khuyến mãi mới. Mã món - size - topping giữ nguyên nên giỏ vẫn khớp đơn
  /// đã đặt. Món / topping không còn trên menu thì để như cũ, server báo khi thanh toán.
  void capNhatTheoMenu(List<Mon> menu, List<ToppingItem> toppings) {
    if (_lines.isEmpty) return;
    final mons = {for (final m in menu) m.maTenMon: m};
    final tops = {for (final t in toppings) t.maTopping: t};
    for (var i = 0; i < _lines.length; i++) {
      final l = _lines[i];
      final mon = mons[l.product.maTenMon];
      final size = mon?.kichThuoc
          .where((s) => s.maChiTietMon == l.size.maChiTietMon)
          .firstOrNull;
      _lines[i] = l.copyWith(
        product: size == null ? null : mon,
        size: size,
        toppings: [for (final t in l.toppings) tops[t.maTopping] ?? t],
      );
    }
    notifyListeners();
  }

  /// Trả số phần thêm được: cùng món cùng tùy chọn thì gộp dòng, mỗi dòng tối đa [soLuongToiDa]
  int _merge(CartLine line) {
    final i = _lines.indexWhere((l) => l.key == line.key);
    final daCo = i < 0 ? 0 : _lines[i].qty;
    final them = min(line.qty, soLuongToiDa - daCo);
    if (i < 0) {
      _lines.add(line.copyWith(qty: them));
    } else {
      _lines[i] = line.copyWith(qty: daCo + them);
    }
    return them;
  }

  /// Trả số phần thêm được vào giỏ (ít hơn số yêu cầu khi dòng đã chạm mức tối đa)
  int add(CartLine line) {
    final them = _merge(line);
    notifyListeners();
    return them;
  }

  /// Trả số phần của món vừa sửa được giữ trong giỏ
  int replace(String oldKey, CartLine line) {
    _lines.removeWhere((l) => l.key == oldKey);
    final them = _merge(line);
    notifyListeners();
    return them;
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
    _chuaRo = null;
    // Lần đặt đang chờ là của giỏ vừa xóa: đặt lại đúng món cũ cũng là đơn khác, không dùng chung
    _dangDatSig = null;
    notifyListeners();
  }
}
