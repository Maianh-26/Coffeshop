import 'dart:async';

import 'package:coffee_app/cart.dart';
import 'package:coffee_app/payment/vietqr.dart';
import 'package:coffee_app/services/api_client.dart';
import 'package:coffee_app/services/order_api.dart';
import 'package:flutter_test/flutter_test.dart';

import 'widget_test.dart' show bacXiu;

class FakeOrderApi extends OrderApi {
  int calls = 0;
  List<Map<String, dynamic>>? lastBody;
  PhuongThuc? lastMethod;

  @override
  Future<DonHang> datMon(
    List<Map<String, dynamic>> chiTiet,
    PhuongThuc phuongThuc,
  ) async {
    calls++;
    lastBody = chiTiet;
    lastMethod = phuongThuc;
    return DonHang(
      maDonHang: 100 + calls,
      tongTien: 57600,
      trangThaiThanhToan: 'PENDING',
      phuongThuc: phuongThuc,
    );
  }

  /// Khác null -> trangThai chờ test trả lời (giả mạng chậm)
  Completer<TrangThaiDon>? cho;

  @override
  Future<TrangThaiDon> trangThai(int maDonHang) =>
      cho?.future ??
      Future.value(
        const TrangThaiDon('PENDING', PhuongThuc.qr, tongTien: 57600),
      );
}

CartStore _cart() => CartStore()
  ..add(
    CartLine(
      product: bacXiu,
      size: bacXiu.defaultSize!,
      ice: '50%',
      sugar: '50%',
      qty: 2,
    ),
  );

void main() {
  test('CRC16 khớp mã VietQR tĩnh thật của quán (assets/images/vietqr.jpg)', () {
    const real =
        '00020101021138570010A000000727012700069704220113VQRQAFCOL70240208QRIBFTTA53037045802VN62150107NPS68690800630425E6';
    final body = real.substring(0, real.length - 4);
    expect(crc16(body), '25E6');
  });

  test('QR động có số tiền + mã đơn, đúng tài khoản quán', () {
    final p = buildVietQr(amount: 117400, addInfo: 'DH12');
    expect(p.startsWith('000201010212'), true); // 12 = QR động
    expect(p, contains('0006970422')); // MB Bank
    expect(p, contains('01100899088807')); // số tài khoản quán (10 ký tự)
    expect(p, contains('5406117400')); // trường 54: số tiền
    expect(p, contains('62080804DH12')); // trường 62.08: nội dung CK
    expect(crc16(p.substring(0, p.length - 4)), p.substring(p.length - 4));
  });

  test('Mở lại QR không tạo đơn trùng; đổi giỏ thì tạo đơn mới', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    final a = await cart.checkout(api);
    final b = await cart.checkout(api);
    expect(api.calls, 1);
    expect(b.maDonHang, a.maDonHang);
    expect(api.lastBody, [
      {'maChiTietMon': 6, 'soLuong': 2, 'ghiChu': 'Đá 50%, đường 50%'},
    ]);

    cart.setQty(cart.lines.first.key, 3);
    final c = await cart.checkout(api);
    expect(api.calls, 2);
    expect(c.maDonHang, isNot(a.maDonHang));
  });

  test('Tablet luôn tạo đơn kèm QR (tiền mặt do web admin xác nhận)', () async {
    final api = FakeOrderApi();
    final order = await _cart().checkout(api);
    expect(api.lastMethod, PhuongThuc.qr);
    expect(order.phuongThuc, PhuongThuc.qr);
  });

  test('Trạng thái đơn cũ về muộn không ghi đè đơn của giỏ mới', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    final a = await cart.checkout(api);

    final cham = api.cho = Completer();
    final moLai = cart.checkout(api);
    cart.setQty(cart.lines.first.key, 3);
    final b = await cart.checkout(api);
    cham.complete(const TrangThaiDon('PENDING', PhuongThuc.qr));

    expect((await moLai).maDonHang, a.maDonHang);
    expect(cart.pendingOrder?.maDonHang, b.maDonHang);
  });

  test('Mở lại hai lần khi đơn cũ đã hủy: chỉ tạo một đơn mới', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    await cart.checkout(api);

    final cham = api.cho = Completer();
    final lan1 = cart.checkout(api);
    final lan2 = cart.checkout(api);
    cham.complete(const TrangThaiDon('CANCELLED', PhuongThuc.qr));

    expect((await lan1).maDonHang, (await lan2).maDonHang);
    expect(api.calls, 2);
  });

  test('Đơn cũ đã hủy mà khách đang sửa giỏ: không đặt ngầm', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    await cart.checkout(api);

    final cham = api.cho = Completer();
    final moLai = cart.checkout(api);
    cart.setQty(cart.lines.first.key, 3);
    cham.complete(const TrangThaiDon('CANCELLED', PhuongThuc.qr));

    await expectLater(moLai, throwsA(isA<ApiException>()));
    expect(api.calls, 1);
  });
}
