import 'dart:async';

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'cart.dart';
import 'models/menu_models.dart';
import 'pages/cart_page.dart';
import 'pages/menu_page.dart';
import 'providers/menu_provider.dart';
import 'services/order_api.dart';
import 'theme.dart';
import 'widgets/header.dart';
import 'widgets/payment_dialog.dart';

void main() => runApp(const CoffeeApp());

class CoffeeApp extends StatelessWidget {
  const CoffeeApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        // Tải danh mục + món + topping từ API ngay khi mở app
        ChangeNotifierProvider(create: (_) => MenuProvider()..load()),
        ChangeNotifierProvider(create: (_) => CartStore()),
        // Gọi POST /don-hang khi thanh toán
        Provider(create: (_) => OrderApi()),
      ],
      child: MaterialApp(
        title: 'Coffee Shop',
        debugShowCheckedModeBanner: false,
        theme: buildTheme(),
        home: const HomeShell(),
      ),
    );
  }
}

class HomeShell extends StatefulWidget {
  const HomeShell({super.key});

  @override
  State<HomeShell> createState() => _HomeShellState();
}

class _HomeShellState extends State<HomeShell> {
  // Màn hình mở đầu: Danh mục
  AppPage _page = AppPage.menu;
  CartLine? _editing;

  /// Số lần bấm logo: đổi key để trang Danh mục mở lại từ đầu
  int _lanTaiLai = 0;

  /// Tự tải lại menu trong lúc mở app để giá, khuyến mãi, món hết hàng theo kịp web admin
  static const lamMoiMoi = Duration(minutes: 1);
  late final MenuProvider _menu = context.read<MenuProvider>();

  /// Bản menu mà giỏ đang theo
  List<Mon>? _daDung;
  late final Timer _lamMoi;
  late final AppLifecycleListener _vongDoi;

  @override
  void initState() {
    super.initState();
    _menu.addListener(_capNhatGio);
    _lamMoi = Timer.periodic(lamMoiMoi, (_) => _menu.lamMoiNgam());
    _vongDoi = AppLifecycleListener(onResume: _menu.lamMoiNgam);
  }

  @override
  void dispose() {
    _vongDoi.dispose();
    _lamMoi.cancel();
    _menu.removeListener(_capNhatGio);
    super.dispose();
  }

  /// Menu vừa tải xong (không phải chỉ đổi bộ lọc) -> món trong giỏ lấy giá mới
  void _capNhatGio() {
    if (identical(_menu.products, _daDung)) return;
    _daDung = _menu.products;
    context.read<CartStore>().capNhatTheoMenu(
      _menu.products,
      _menu.allToppings,
    );
  }

  void _navigate(AppPage p) => setState(() {
    if (p != AppPage.menu) _editing = null;
    _page = p;
  });

  /// Bấm logo quán: tải lại từ đầu như mở lại app (bỏ cả món đang chọn dở), giữ giỏ hàng
  void _taiLai() {
    // Trang cũ còn mờ dần trong giây lát: không để ô tìm của nó nhận chữ gõ tiếp
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() {
      _editing = null;
      _page = AppPage.menu;
      _lanTaiLai++;
    });
    taiLaiMenu(context);
  }

  @override
  Widget build(BuildContext context) {
    final cartCount = context.select<CartStore, int>((c) => c.count);
    final phone = isPhone(context);
    return Scaffold(
      appBar: AppHeader(
        page: _page,
        onNavigate: _navigate,
        onHome: _taiLai,
        cartCount: cartCount,
        showTabs: !phone,
      ),
      bottomNavigationBar: phone
          ? AppBottomNav(
              page: _page,
              onNavigate: _navigate,
              cartCount: cartCount,
            )
          : null,
      body: AnimatedSwitcher(
        duration: const Duration(milliseconds: 180),
        child: KeyedSubtree(key: ValueKey((_page, _lanTaiLai)), child: _body()),
      ),
    );
  }

  /// Bấm "Thanh toán" -> hiện mã QR. Khách quét QR, hoặc trả tiền mặt tại quầy và nhân viên
  /// xác nhận trên web admin -> (server báo PAID) -> "Thanh toán thành công" / "Đã thanh toán
  /// bằng tiền mặt" -> bấm X -> về Danh mục (giỏ còn món thêm chưa trả tiền -> ở lại Giỏ hàng)
  Future<void> _checkout() async {
    final paid = await showPaymentDialog(context);
    // Vừa có đơn (hoặc bị báo hết hàng) -> món còn / hết, giá có thể đã đổi
    unawaited(_menu.lamMoiNgam());
    if (paid == null || !mounted) return; // khách đóng popup / đơn bị hủy
    await showPaymentSuccess(context, paid);
    if (mounted && context.read<CartStore>().lines.isEmpty) {
      _navigate(AppPage.menu);
    }
  }

  Widget _body() {
    switch (_page) {
      case AppPage.menu:
        return MenuPage(
          editing: _editing,
          onCancelEdit: () => setState(() => _editing = null),
          onUpdated: () => _navigate(AppPage.cart),
        );
      case AppPage.cart:
        return CartPage(
          onEdit: (line) {
            context.read<MenuProvider>().focus(line.product.maTenMon);
            setState(() {
              _editing = line;
              _page = AppPage.menu;
            });
          },
          onContinue: () => _navigate(AppPage.menu),
          onCheckout: _checkout,
        );
    }
  }
}
