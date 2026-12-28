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

  /// Khác null -> datMon báo lỗi này
  ApiException? loi;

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
    return DonHang(
      maDonHang: 7 + created++,
      tongTien: 57600,
      trangThaiThanhToan: 'PENDING',
      phuongThuc: phuongThuc,
    );
  }

  @override
  Future<TrangThaiDon> trangThai(int maDonHang) async {
    polls++;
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
}
