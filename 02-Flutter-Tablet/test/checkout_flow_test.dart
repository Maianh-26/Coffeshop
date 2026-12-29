import 'dart:async';

import 'package:coffee_app/cart.dart';
import 'package:coffee_app/main.dart';
import 'package:coffee_app/models/menu_models.dart';
import 'package:coffee_app/pages/cart_page.dart';
import 'package:coffee_app/pages/menu_page.dart';
import 'package:coffee_app/providers/menu_provider.dart';
import 'package:coffee_app/services/api_client.dart';
import 'package:coffee_app/services/order_api.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:qr_flutter/qr_flutter.dart';

import 'widget_test.dart' show FakeMenuApi, bacXiu, bacXiuJson;

/// Server giả: đơn PENDING, đến khi [paidBy] != null thì trả PAID bằng cách đó
class FakeOrderApi extends OrderApi {
  PhuongThuc? paidBy;
  PhuongThuc? createdWith;
  int polls = 0;

  /// Nhân viên sửa / hủy đơn trên web admin
  int? tongTien;
  bool cancelled = false;
  int created = 0;

  /// Tổng tiền của đơn lúc tạo, và đơn cũ máy gửi kèm ở lần đặt gần nhất
  int tongTienTao = 57600;
  int? maDonCu;

  /// Khác null -> datMon báo lỗi này
  ApiException? loi;

  /// Khác null -> trangThai báo lỗi này; [cho] khác null -> trangThai chờ test cho đi tiếp (giả mạng chậm)
  ApiException? loiTrangThai;
  Completer<void>? cho;

  @override
  Future<DonHang> datMon(
    List<Map<String, dynamic>> chiTiet,
    PhuongThuc phuongThuc, {
    DonHang? donCu,
    String? maGui,
  }) async {
    if (loi case final e?) throw e;
    createdWith = phuongThuc;
    cancelled = false;
    maDonCu = donCu?.maDonHang;
    return DonHang(
      maDonHang: 7 + created++,
      tongTien: tongTienTao,
      trangThaiThanhToan: 'PENDING',
      phuongThuc: phuongThuc,
    );
  }

  @override
  Future<TrangThaiDon> trangThai(int maDonHang) async {
    polls++;
    if (cho case final c?) await c.future;
    if (loiTrangThai case final e?) throw e;
    final by = paidBy;
    final pt = createdWith ?? PhuongThuc.qr;
    if (cancelled) return TrangThaiDon('CANCELLED', pt, tongTien: tongTien);
    return by == null
        ? TrangThaiDon('PENDING', pt, tongTien: tongTien)
        : TrangThaiDon('PAID', by, tongTien: tongTien);
  }
}

class _Setup {
  final FakeOrderApi orderApi;
  final CartStore cart;
  final FakeMenuApi menuApi;
  _Setup(this.orderApi, this.cart, this.menuApi);
}

Future<_Setup> _openCart(WidgetTester t) async {
  t.view.physicalSize = const Size(1400, 1000);
  t.view.devicePixelRatio = 1;
  addTearDown(t.view.reset);
  // Font giả của flutter_test (mỗi ký tự là 1 ô vuông) rộng hơn font thật -> bỏ qua cảnh báo tràn layout
  final onError = FlutterError.onError;
  FlutterError.onError = (d) {
    if (d.exceptionAsString().contains('overflowed')) return;
    onError?.call(d);
  };
  addTearDown(() => FlutterError.onError = onError);

  final menuApi = FakeMenuApi()..gate.complete();
  final orderApi = FakeOrderApi();
  final cart = CartStore()
    ..add(
      CartLine(
        product: bacXiu,
        size: bacXiu.defaultSize!,
        ice: '50%',
        sugar: '50%',
        qty: 2,
      ),
    );

  await t.pumpWidget(
    MultiProvider(
      providers: [
        ChangeNotifierProvider(
          create: (_) => MenuProvider(api: menuApi)..load(),
        ),
        ChangeNotifierProvider.value(value: cart),
        Provider<OrderApi>.value(value: orderApi),
      ],
      child: const MaterialApp(home: HomeShell()),
    ),
  );
  await t.pumpAndSettle();

  await t.tap(find.text('Giỏ hàng').first);
  await t.pumpAndSettle();
  expect(find.byType(CartPage), findsOneWidget);
  return _Setup(orderApi, cart, menuApi);
}

void main() {
  testWidgets('Bấm logo khi đang sửa món: thoát sửa, giỏ giữ nguyên', (
    t,
  ) async {
    final s = await _openCart(t);
    s.menuApi.mons = [
      bacXiu,
      for (var i = 10; i < 17; i++)
        Mon.fromJson({...bacXiuJson, 'maTenMon': i, 'tenMon': 'Món $i'}),
    ];
    final menu = t.element(find.byType(CartPage)).read<MenuProvider>();
    await menu.load();
    await t.tap(find.text(s.cart.lines.single.moTa));
    await t.pumpAndSettle();
    expect(find.text('Sửa món'), findsOneWidget);
    menu.setPage(1);
    await t.tap(find.byType(TextField));
    await t.pumpAndSettle();
    expect(t.testTextInput.hasAnyClients, isTrue);

    await t.tap(find.text('Coffee Shop'));
    await t.pump();
    expect(t.testTextInput.hasAnyClients, isFalse);
    await t.pumpAndSettle();
    expect(find.text('Sửa món'), findsNothing);
    expect(find.text('Tùy chỉnh món'), findsNothing);
    expect(menu.page, 0);
    expect(s.cart.lines.single.qty, 2);
  });

  testWidgets('Lỗi khác có details dạng khác: chỉ hiện câu báo', (t) async {
    final s = await _openCart(t);
    s.orderApi.loi = const ApiException(
      'VALIDATION_ERROR',
      'Dữ liệu không hợp lệ',
      details: [
        {'path': 'chiTiet[0].soLuong', 'message': 'từ 1 đến 50'},
      ],
    );
    await t.tap(find.text('Thanh toán'));
    await t.pumpAndSettle();
    expect(find.text('Dữ liệu không hợp lệ'), findsOneWidget);
    expect(find.text('Quay lại giỏ hàng'), findsOneWidget);
  });

  testWidgets('Thiếu hàng: ghi số gọn, có đơn vị ở cả hai số', (t) async {
    final s = await _openCart(t);
    s.orderApi.loi = const ApiException(
      'HET_NGUYEN_LIEU',
      'Không đủ nguyên liệu để pha chế đơn này',
      details: [
        {
          'tenNguyenLieu': 'Bánh Tiramisu',
          'canDung': 3.0,
          'conTon': 2.0,
          'donViTinh': 'cái',
        },
        {
          'tenNguyenLieu': 'Sữa đặc',
          'canDung': 1500,
          'conTon': 12.5,
          'donViTinh': 'gam',
        },
      ],
    );
    await t.tap(find.text('Thanh toán'));
    await t.pumpAndSettle();
    expect(
      find.text(
        'Không đủ nguyên liệu để pha chế đơn này\n'
        '• Bánh Tiramisu: cần 3 cái, còn 2 cái\n'
        '• Sữa đặc: cần 1.500 gam, còn 12,5 gam',
      ),
      findsOneWidget,
    );
  });

  testWidgets(
    'QR -> server báo PAID -> Thanh toán thành công -> X -> Danh mục',
    (t) async {
      final s = await _openCart(t);

      // Giỏ không còn ô chọn phương thức, chỉ có nút "Thanh toán"
      expect(find.text('Phương thức thanh toán'), findsNothing);
      expect(find.text('Tiền mặt'), findsNothing);
      await t.tap(find.text('Thanh toán'));
      await t.pump();
      await t.pump(const Duration(milliseconds: 300));
      expect(s.orderApi.createdWith, PhuongThuc.qr);

      // Đang hiện QR + chờ xác nhận, không còn nút "Tôi đã chuyển khoản"
      expect(find.byType(QrImageView), findsOneWidget);
      expect(find.textContaining('DH7', findRichText: true), findsWidgets);
      expect(find.text('Đang chờ xác nhận thanh toán...'), findsOneWidget);
      expect(find.text('Tôi đã chuyển khoản'), findsNothing);

      // Chưa trả tiền: hỏi server vẫn PENDING -> QR vẫn hiện
      await t.pump(const Duration(seconds: 3));
      expect(s.orderApi.polls, 1);
      expect(find.text('Thanh toán thành công'), findsNothing);

      // Webhook ngân hàng xác nhận -> lần hỏi kế tiếp thấy PAID
      s.orderApi.paidBy = PhuongThuc.qr;
      await t.pump(const Duration(seconds: 3));
      await t.pumpAndSettle();
      expect(find.text('Thanh toán thành công'), findsOneWidget);
      expect(find.text('Đơn DH7 · 57.600đ'), findsOneWidget);
      expect(s.cart.lines, isEmpty);

      // Bấm X -> về trang Danh mục
      await t.tap(find.byTooltip('Đóng'));
      await t.pumpAndSettle();
      expect(find.text('Thanh toán thành công'), findsNothing);
      expect(find.byType(MenuPage), findsOneWidget);
    },
  );

  testWidgets(
    'QR đang hiện, khách trả tiền mặt -> admin xác nhận -> Đã thanh toán bằng tiền mặt',
    (t) async {
      final s = await _openCart(t);

      await t.tap(find.text('Thanh toán'));
      await t.pump();
      await t.pump(const Duration(milliseconds: 300));
      expect(s.orderApi.createdWith, PhuongThuc.qr);

      // Luôn là QR, không còn ô "Trả tiền mặt?" (tiền mặt do web admin xác nhận)
      expect(find.byType(QrImageView), findsOneWidget);
      expect(
        find.textContaining('Trả tiền mặt?', findRichText: true),
        findsNothing,
      );

      await t.pump(const Duration(seconds: 3));
      expect(find.text('Đã thanh toán bằng tiền mặt'), findsNothing);

      // Web admin bấm "Xác nhận đã thu tiền mặt" -> server trả PAID + CASH
      s.orderApi.paidBy = PhuongThuc.cash;
      await t.pump(const Duration(seconds: 3));
      await t.pumpAndSettle();
      expect(find.text('Đã thanh toán bằng tiền mặt'), findsOneWidget);
      expect(find.text('Tiền mặt tại quầy'), findsOneWidget);
      expect(s.cart.lines, isEmpty);

      await t.tap(find.byTooltip('Đóng'));
      await t.pumpAndSettle();
      expect(find.byType(MenuPage), findsOneWidget);
    },
  );

  /// Bấm "Thanh toán" trong giỏ, chờ popup hiện xong (popup có vòng quay nên không pumpAndSettle được)
  Future<void> thanhToan(WidgetTester t) async {
    await t.tap(find.text('Thanh toán'));
    await t.pump();
    await t.pump(const Duration(milliseconds: 300));
  }

  Future<void> quayLai(WidgetTester t) async {
    await t.tap(find.text('Quay lại giỏ hàng'));
    await t.pumpAndSettle();
  }

  testWidgets(
    'Nhân viên sửa đơn -> QR đổi theo tổng tiền mới, mở lại vẫn đúng',
    (t) async {
      final s = await _openCart(t);
      await thanhToan(t);
      expect(find.text('57.600đ'), findsWidgets);

      s.orderApi.tongTien = 90000;
      await t.pump(const Duration(seconds: 3));
      await t.pump();
      expect(find.text('90.000đ'), findsOneWidget);

      // Đóng rồi mở lại: vẫn đơn cũ, số tiền hỏi lại từ server
      await quayLai(t);
      s.orderApi.tongTien = 95000;
      await thanhToan(t);
      expect(s.orderApi.created, 1);
      expect(find.text('95.000đ'), findsOneWidget);

      s.orderApi.paidBy = PhuongThuc.qr;
      await t.pump(const Duration(seconds: 3));
      await t.pumpAndSettle();
      expect(find.text('Đơn DH7 · 95.000đ'), findsOneWidget);
    },
  );

  testWidgets('Đơn bị hủy -> đặt lại cùng giỏ thì tạo đơn mới', (t) async {
    final s = await _openCart(t);
    await thanhToan(t);

    s.orderApi.cancelled = true;
    await t.pump(const Duration(seconds: 3));
    await t.pump();
    expect(find.textContaining('Đơn DH7 đã bị hủy'), findsOneWidget);

    await quayLai(t);
    await thanhToan(t);
    expect(s.orderApi.created, 2);
    expect(find.textContaining('DH8', findRichText: true), findsWidgets);

    // Hủy lúc popup đang đóng: mở lại cũng tạo đơn mới
    await quayLai(t);
    s.orderApi.cancelled = true;
    await thanhToan(t);
    expect(s.orderApi.created, 3);
    expect(find.textContaining('DH9', findRichText: true), findsWidgets);
    await quayLai(t);
  });

  testWidgets(
    'Đơn được thu lúc popup đang đóng -> mở lại báo thành công ngay',
    (t) async {
      final s = await _openCart(t);
      await thanhToan(t);
      await quayLai(t);

      s.orderApi.paidBy = PhuongThuc.cash;
      await thanhToan(t);
      // Trước nhịp hỏi 3 giây
      await t.pump(const Duration(milliseconds: 500));
      expect(s.orderApi.created, 1);
      expect(find.byType(QrImageView), findsNothing);
      expect(find.text('Đã thanh toán bằng tiền mặt'), findsOneWidget);
      expect(s.cart.lines, isEmpty);
    },
  );

  /// Đặt đơn DH7, đóng popup, thêm một phần vào giỏ rồi bấm Thanh toán lại
  Future<_Setup> doiGioRoiThanhToan(WidgetTester t) async {
    final s = await _openCart(t);
    await thanhToan(t);
    await quayLai(t);
    s.cart.setQty(s.cart.lines.single.key, 3);
    await t.pumpAndSettle();
    await thanhToan(t);
    return s;
  }

  const cauHoi = 'Bạn đã chuyển khoản 57.600đ cho đơn DH7 chưa?';

  testWidgets('Đổi giỏ, đã chuyển khoản đơn cũ -> giữ đơn cũ, không hiện QR', (
    t,
  ) async {
    final s = await doiGioRoiThanhToan(t);
    expect(find.text(cauHoi), findsOneWidget);
    expect(find.byType(QrImageView), findsNothing);
    expect(s.orderApi.created, 1);

    await t.tap(find.text('Đã chuyển khoản'));
    await t.pump();
    await t.pump();
    expect(find.text(cauHoi), findsNothing);
    expect(find.textContaining('DH7', findRichText: true), findsWidgets);
    expect(find.text('57.600đ'), findsOneWidget);
    expect(find.byType(QrImageView), findsNothing);
    expect(find.textContaining('giỏ hàng:'), findsNothing);
    expect(find.text('Đang chờ xác nhận thanh toán...'), findsOneWidget);
    expect(s.orderApi.created, 1);

    // Nhân viên xác nhận: báo đơn cũ, giỏ chỉ còn phần thêm, khách vẫn ở trang Giỏ hàng
    s.orderApi.paidBy = PhuongThuc.qr;
    await t.pump(const Duration(seconds: 3));
    await t.pumpAndSettle();
    expect(find.text('Đơn DH7 · 57.600đ'), findsOneWidget);
    expect(s.cart.lines.single.qty, 1);
    await t.tap(find.byTooltip('Đóng'));
    await t.pumpAndSettle();
    expect(find.byType(CartPage), findsOneWidget);

    // Phần thêm là đơn riêng, không thay đơn đã trả, không hỏi nữa
    s.orderApi.paidBy = null;
    await thanhToan(t);
    expect(find.textContaining('Bạn đã chuyển khoản'), findsNothing);
    expect(s.orderApi.created, 2);
    expect(s.orderApi.maDonCu, isNull);
    expect(find.byType(QrImageView), findsOneWidget);
    await quayLai(t);
  });

  testWidgets('Đổi giỏ, chưa chuyển khoản -> thay đơn cũ, hiện QR mới', (
    t,
  ) async {
    final s = await doiGioRoiThanhToan(t);
    // Mạng lỗi lúc đặt: Thử lại không hỏi lần nữa
    s.orderApi.loi = const ApiException('NETWORK', 'Mất mạng');
    await t.tap(find.text('Chưa chuyển khoản'));
    await t.pump();
    await t.pump();
    expect(find.text('Mất mạng'), findsOneWidget);
    s.orderApi.loi = null;
    await t.tap(find.text('Thử lại'));
    await t.pump();
    await t.pump();
    expect(find.text(cauHoi), findsNothing);
    expect(s.orderApi.created, 2);
    expect(s.orderApi.maDonCu, 7);
    expect(find.textContaining('DH8', findRichText: true), findsWidgets);
    expect(find.byType(QrImageView), findsOneWidget);
    await quayLai(t);
  });

  testWidgets('Mạng lỗi lúc hỏi đơn cũ -> Thử lại: hết lỗi, chỉ gửi một lần', (
    t,
  ) async {
    final s = await _openCart(t);
    await thanhToan(t);
    await quayLai(t);
    s.cart.setQty(s.cart.lines.single.key, 3);
    await t.pumpAndSettle();
    s.orderApi.loiTrangThai = const ApiException('NETWORK', 'Mất mạng');
    await thanhToan(t);
    expect(find.text('Mất mạng'), findsOneWidget);

    // Đang gửi lại thì không còn lỗi cũ và nút Thử lại để bấm thêm lần nữa
    final cho = s.orderApi.cho = Completer<void>();
    s.orderApi.loiTrangThai = null;
    await t.tap(find.text('Thử lại'));
    await t.pump();
    expect(find.text('Mất mạng'), findsNothing);
    expect(find.text('Thử lại'), findsNothing);

    cho.complete();
    s.orderApi.cho = null;
    await t.pump();
    await t.pump();
    expect(find.text(cauHoi), findsOneWidget);
    await t.tap(find.text('Đã chuyển khoản'));
    await t.pump();
    await t.pump();
    expect(find.text('Thử lại'), findsNothing);
    expect(find.text('Đang chờ xác nhận thanh toán...'), findsOneWidget);
    expect(s.orderApi.created, 1);
    await quayLai(t);
  });

  testWidgets('Đang hỏi thì đóng popup: không đặt, không hủy gì', (t) async {
    final s = await doiGioRoiThanhToan(t);
    await quayLai(t);
    expect(s.orderApi.created, 1);
    expect(s.cart.lines.single.qty, 3);

    // Bấm lại vẫn hỏi; chỉ mở lại đúng giỏ cũ thì hiện lại QR của đơn cũ
    await thanhToan(t);
    expect(find.text(cauHoi), findsOneWidget);
    await quayLai(t);
    s.cart.setQty(s.cart.lines.single.key, 2);
    await t.pumpAndSettle();
    await thanhToan(t);
    expect(find.text(cauHoi), findsNothing);
    expect(find.byType(QrImageView), findsOneWidget);
    expect(s.orderApi.created, 1);
    await quayLai(t);
  });

  testWidgets('Đổi giỏ khi đơn cũ đã bị hủy -> không hỏi, đặt đơn mới', (
    t,
  ) async {
    final s = await _openCart(t);
    await thanhToan(t);
    await quayLai(t);
    s.orderApi.cancelled = true;
    s.cart.setQty(s.cart.lines.single.key, 3);
    await t.pumpAndSettle();
    await thanhToan(t);
    expect(find.textContaining('Bạn đã chuyển khoản'), findsNothing);
    expect(s.orderApi.created, 2);
    expect(find.byType(QrImageView), findsOneWidget);
    await quayLai(t);
  });

  testWidgets(
    'Đã chuyển khoản mà đơn cũ bị hủy trên web -> báo gọi nhân viên',
    (t) async {
      final s = await doiGioRoiThanhToan(t);
      await t.tap(find.text('Đã chuyển khoản'));
      await t.pump();
      s.orderApi.cancelled = true;
      await t.pump(const Duration(seconds: 3));
      await t.pump();
      expect(find.textContaining('Đơn DH7 đã bị hủy'), findsOneWidget);
      expect(s.cart.lines.single.qty, 3);
      await quayLai(t);
    },
  );

  testWidgets('Đơn 0đ: không hiện QR, đổi giỏ cũng không hỏi chuyển khoản', (
    t,
  ) async {
    final s = await _openCart(t);
    s.orderApi.tongTienTao = 0;
    await thanhToan(t);
    expect(find.byType(QrImageView), findsNothing);
    expect(find.text('Quét mã bằng app ngân hàng'), findsNothing);
    expect(find.text('Số tiền cần chuyển'), findsNothing);
    expect(find.textContaining('DH7', findRichText: true), findsWidgets);
    expect(find.text('0đ'), findsOneWidget);
    expect(find.text('Đang chờ xác nhận thanh toán...'), findsOneWidget);

    await quayLai(t);
    s.cart.setQty(s.cart.lines.single.key, 3);
    await t.pumpAndSettle();
    await thanhToan(t);
    expect(find.textContaining('Bạn đã chuyển khoản'), findsNothing);
    expect(s.orderApi.created, 2);

    // Nhân viên sửa đơn thành có tiền -> hiện QR; về 0đ thì thành công không ghi cách trả
    s.orderApi.tongTien = 30000;
    await t.pump(const Duration(seconds: 3));
    await t.pump();
    expect(find.byType(QrImageView), findsOneWidget);
    s.orderApi.tongTien = 0;
    s.orderApi.paidBy = PhuongThuc.cash;
    await t.pump(const Duration(seconds: 3));
    await t.pumpAndSettle();
    expect(find.text('Thanh toán thành công'), findsOneWidget);
    expect(find.text('Tiền mặt tại quầy'), findsNothing);
    expect(find.text('Chuyển khoản QR'), findsNothing);
    expect(find.text('Đơn DH8 · 0đ'), findsOneWidget);
  });
}
