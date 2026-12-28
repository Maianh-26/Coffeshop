import 'dart:async';
import 'dart:convert';

import 'package:coffee_app/cart.dart';
import 'package:coffee_app/payment/vietqr.dart';
import 'package:coffee_app/services/api_client.dart';
import 'package:coffee_app/services/order_api.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

import 'widget_test.dart' show bacXiu;

class FakeOrderApi extends OrderApi {
  int calls = 0;
  List<Map<String, dynamic>>? lastBody;
  PhuongThuc? lastMethod;
  int? lastMaDonCu;
  final List<String?> maGuis = [];
  String? get lastMaGui => maGuis.last;

  /// Khác null -> datMon báo lỗi này
  ApiException? loi;

  /// Khác null -> datMon chờ test cho đi tiếp (giả mạng chậm)
  Completer<void>? choDat;
  TrangThaiDon trangThaiDon = const TrangThaiDon(
    'PENDING',
    PhuongThuc.qr,
    tongTien: 57600,
  );

  @override
  Future<DonHang> datMon(
    List<Map<String, dynamic>> chiTiet,
    PhuongThuc phuongThuc, {
    DonHang? donCu,
    String? maGui,
  }) async {
    maGuis.add(maGui);
    lastMaDonCu = donCu?.maDonHang;
    if (choDat case final c?) await c.future;
    if (loi case final e?) throw e;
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
      cho?.future ?? Future.value(trangThaiDon);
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

  test('Đổi giỏ sau khi đặt: gửi mã đơn cũ kèm mã riêng của đơn đó', () async {
    final bodies = <Map<String, dynamic>>[];
    final api = OrderApi(
      client: ApiClient(
        client: MockClient((req) async {
          bodies.add(jsonDecode(req.body) as Map<String, dynamic>);
          final id = 100 + bodies.length;
          return http.Response(
            jsonEncode({
              'maDonHang': id,
              'tongTien': 57600,
              'trangThaiThanhToan': 'PENDING',
              'phuongThucThanhToan': 'QR_TRANSFER',
              'maDoiDon': 'MA-$id',
            }),
            201,
          );
        }),
      ),
    );
    final cart = _cart();
    await cart.checkout(api);
    expect(bodies.last.containsKey('maDonCu'), false);
    expect(bodies.last.containsKey('maDoiDon'), false);

    cart.setQty(cart.lines.first.key, 3);
    await cart.checkout(api);
    expect(bodies.last['maDonCu'], 101);
    expect(bodies.last['maDoiDon'], 'MA-101');
  });

  test(
    'Mở lại đang chờ mạng thì khách sửa giỏ: đặt sau, thay đúng đơn cũ',
    () async {
      final api = FakeOrderApi();
      final cart = _cart();
      final a = await cart.checkout(api);
      expect(api.lastMaDonCu, isNull);

      final cham = api.cho = Completer();
      final moLai = cart.checkout(api);
      cart.setQty(cart.lines.first.key, 3);
      final datMoi = cart.checkout(api);
      cham.complete(const TrangThaiDon('PENDING', PhuongThuc.qr));

      expect((await moLai).maDonHang, a.maDonHang);
      final b = await datMoi;
      expect(b.maDonHang, isNot(a.maDonHang));
      expect(api.lastMaDonCu, a.maDonHang);
      expect(cart.pendingOrder?.maDonHang, b.maDonHang);
    },
  );

  test(
    'Đổi giỏ khi đơn cũ đã thu: báo đơn cũ đã trả, chỉ giữ món thêm',
    () async {
      final api = FakeOrderApi();
      final cart = _cart();
      final a = await cart.checkout(api);

      cart.setQty(cart.lines.first.key, 3); // đã trả 2, thêm 1
      api.loi = const ApiException(
        'DON_CU_DA_THU',
        'Đơn đã thanh toán',
        status: 409,
      );
      api.trangThaiDon = const TrangThaiDon(
        'PAID',
        PhuongThuc.cash,
        tongTien: 57600,
      );
      final kq = await cart.checkout(api);
      expect(kq.maDonHang, a.maDonHang);
      expect(kq.trangThaiThanhToan, 'PAID');
      expect(kq.phuongThuc, PhuongThuc.cash);

      cart.daThu(kq);
      expect(cart.lines.single.qty, 1);

      // Đặt tiếp món còn lại: đơn mới hẳn, không thay đơn đã trả
      api.loi = null;
      await cart.checkout(api);
      expect(api.lastMaDonCu, isNull);
      expect(api.calls, 2);
    },
  );

  test('Mất phản hồi rồi thử lại: gửi lại đúng mã cũ', () async {
    final api = FakeOrderApi()
      ..loi = const ApiException('TIMEOUT', 'Máy chủ phản hồi quá lâu.');
    final cart = _cart();
    await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
    final ma = api.lastMaGui;
    expect(ma, hasLength(32));

    api.loi = null;
    await cart.checkout(api);
    expect(api.lastMaGui, ma);

    // Đơn mới sau đó là lần gửi mới
    cart.setQty(cart.lines.first.key, 3);
    await cart.checkout(api);
    expect(api.lastMaGui, isNot(ma));
  });

  test(
    'Mất phản hồi rồi sửa giỏ: lấy lại đơn cũ để thay, không bỏ sót',
    () async {
      final api = FakeOrderApi()
        ..loi = const ApiException('NETWORK', 'Không kết nối được máy chủ.');
      final cart = _cart();
      await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
      final ma = api.lastMaGui;

      api.loi = null;
      cart.setQty(cart.lines.first.key, 3);
      final b = await cart.checkout(api);
      expect(api.maGuis, [ma, ma, isNot(ma)]);
      expect(api.lastMaDonCu, 101);
      expect(b.maDonHang, 102);
      expect(cart.pendingOrder?.maDonHang, 102);
    },
  );

  test('Server từ chối (4xx): lần sau là lần gửi mới', () async {
    final api = FakeOrderApi()
      ..loi = const ApiException('MON_HET_HANG', 'Hết hàng', status: 422);
    final cart = _cart();
    await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
    final ma = api.lastMaGui;
    api.loi = null;
    await cart.checkout(api);
    expect(api.lastMaGui, isNot(ma));
    expect(api.lastMaDonCu, isNull);
  });

  test(
    'Mất phản hồi rồi "Xóa tất cả": khách mới không dính lần gửi cũ',
    () async {
      final api = FakeOrderApi()
        ..loi = const ApiException('NETWORK', 'Không kết nối được máy chủ.');
      final cart = _cart();
      await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
      final ma = api.lastMaGui;
      final l = cart.lines.first;
      cart.clear();
      cart.add(l);
      api.loi = null;
      await cart.checkout(api);
      expect(api.maGuis, [ma, isNot(ma)]);
      expect(api.lastMaDonCu, isNull);
    },
  );

  test(
    '"Xóa tất cả" lúc đang gửi rồi đặt lại đúng món cũ: đơn riêng',
    () async {
      final api = FakeOrderApi();
      final cart = _cart();
      final l = cart.lines.first;
      final cham = api.choDat = Completer();
      final dau = cart.checkout(api);
      cart.clear();
      cart.add(l);
      final sau = cart.checkout(api);
      cham.complete();

      final a = await dau;
      final b = await sau;
      expect(b.maDonHang, isNot(a.maDonHang));
      expect(api.lastMaDonCu, isNull);
      cart.daThu(b);
      expect(cart.lines, isEmpty);
    },
  );

  test(
    'Đổi giỏ mất phản hồi, quay về giỏ cũ và trả tiền: khách sau đặt bình thường',
    () async {
      final api = FakeOrderApi();
      final cart = _cart();
      final a = await cart.checkout(api);
      final khoa = cart.lines.first.key;
      api.loi = const ApiException('NETWORK', 'Không kết nối được máy chủ.');
      cart.setQty(khoa, 3);
      await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
      api.loi = null;
      cart.setQty(khoa, 2);
      expect((await cart.checkout(api)).maDonHang, a.maDonHang);
      final l = cart.lines.first;
      cart.daThu(a);

      cart.add(l.copyWith(qty: 5));
      await cart.checkout(api);
      expect(api.calls, 2);
      expect(api.lastMaDonCu, isNull);
    },
  );

  test('Đổi giỏ lúc đơn đầu đang gửi: vẫn thay đúng đơn đó', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    final cham = api.choDat = Completer();
    final dau = cart.checkout(api);
    cart.setQty(cart.lines.first.key, 3);
    final sau = cart.checkout(api);
    cham.complete();

    final a = await dau;
    await sau;
    expect(api.calls, 2);
    expect(api.lastMaDonCu, a.maDonHang);
  });

  test('Đã trả rồi mà chỉ đổi đá / đường: không tính tiền lại', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    final a = await cart.checkout(api);
    final l = cart.lines.first;
    cart.replace(
      l.key,
      CartLine(
        product: l.product,
        size: l.size,
        ice: '100%',
        sugar: '50%',
        qty: 3,
      ),
    );
    cart.daThu(a);
    expect(cart.lines.single.qty, 1);
  });

  test('Xóa tất cả = khách mới: không hủy đơn đã đặt trước đó', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    await cart.checkout(api);
    final l = cart.lines.first;
    cart.clear();
    cart.add(l);
    await cart.checkout(api);
    expect(api.calls, 2);
    expect(api.lastMaDonCu, isNull);
  });

  test('Đơn cũ đang pha: báo lỗi, giữ đơn cũ và giỏ', () async {
    final api = FakeOrderApi();
    final cart = _cart();
    final a = await cart.checkout(api);

    cart.setQty(cart.lines.first.key, 3);
    api.loi = const ApiException('DON_CU_DANG_PHA', 'Đơn đang được pha');
    await expectLater(cart.checkout(api), throwsA(isA<ApiException>()));
    expect(cart.lines.single.qty, 3);

    api.loi = null;
    await cart.checkout(api);
    expect(api.lastMaDonCu, a.maDonHang);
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
