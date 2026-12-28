import 'dart:async';

import 'package:coffee_app/cart.dart';
import 'package:coffee_app/data.dart';
import 'package:coffee_app/main.dart';
import 'package:coffee_app/models/menu_models.dart';
import 'package:coffee_app/pages/menu_page.dart';
import 'package:coffee_app/providers/menu_provider.dart';
import 'package:coffee_app/services/api_client.dart';
import 'package:coffee_app/services/menu_api.dart';
import 'package:coffee_app/widgets/common.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';
import 'package:provider/provider.dart';

/// JSON đúng như README / openapi.yaml của CoffeeShop.Api
final bacXiuJson = <String, dynamic>{
  'maTenMon': 3,
  'maDanhMuc': 1,
  'tenDanhMuc': 'Cà phê',
  'tenMon': 'Bạc xỉu',
  'hinhAnh': null,
  'conHang': true,
  'ngungBan': false,
  'coTheBan': true,
  'khuyenMai': {
    'maKhuyenMai': 2,
    'code': 'KHAITRUONG10',
    'phanTramGiam': 10,
    'dangApDung': true,
    'gioBatDau': null,
    'gioKetThuc': null,
  },
  'kichThuoc': [
    {
      'maChiTietMon': 6,
      'maKichThuoc': 'M',
      'tenKichThuoc': 'Vừa',
      'giaBan': 32000,
      'giaSauGiam': 28800,
      'dangApDung': true,
      'duNguyenLieu': true,
    },
    {
      'maChiTietMon': 7,
      'maKichThuoc': 'L',
      'tenKichThuoc': 'Lớn',
      'giaBan': 38000,
      'giaSauGiam': 34200,
      'dangApDung': true,
      'duNguyenLieu': true,
    },
  ],
};

final bacXiu = Mon.fromJson(bacXiuJson);
const espresso = ToppingItem(
  maTopping: 3,
  tenTopping: 'Thêm shot espresso',
  giaThem: 10000,
);

class FakeMenuApi extends MenuApi {
  final Completer<void> gate = Completer();
  bool fail = false;
  List<Mon> mons = [bacXiu];

  Future<void> _wait() async {
    await gate.future;
    if (fail) throw const ApiException('NETWORK', 'Mất kết nối');
  }

  @override
  Future<List<DanhMuc>> danhMuc() async {
    await _wait();
    return const [DanhMuc(maDanhMuc: 1, tenDanhMuc: 'Cà phê', soMon: 1)];
  }

  @override
  Future<List<Mon>> mon() async {
    await _wait();
    return mons;
  }

  @override
  Future<List<ToppingItem>> topping() async {
    await _wait();
    return const [espresso];
  }
}

void main() {
  test('Định dạng giá VND', () {
    expect(formatVnd(149000), '149.000đ');
    expect(formatVnd(28800), '28.800đ');
  });

  test('Định dạng số: dấu phẩy thập phân, bỏ số 0 thừa', () {
    expect(formatSo(2.0), '2');
    expect(formatSo(12.5), '12,5');
    expect(formatSo(0.25), '0,25');
    expect(formatSo(1500.0), '1.500');
  });

  test('Khuyến mãi 12,5% giữ nguyên số lẻ, không làm tròn thành 13%', () {
    final m = Mon.fromJson({
      ...bacXiuJson,
      'khuyenMai': {
        ...bacXiuJson['khuyenMai'] as Map<String, dynamic>,
        'phanTramGiam': 12.5,
      },
    });
    expect(m.discount, 12.5);
    final cart = CartStore()
      ..add(
        CartLine(
          product: m,
          size: m.defaultSize!,
          ice: '50%',
          sugar: '50%',
          qty: 1,
        ),
      );
    expect(cart.maxDiscount, 12.5);
  });

  test('Đọc JSON món từ API', () {
    expect(bacXiu.tenMon, 'Bạc xỉu');
    expect(bacXiu.discount, 10);
    expect(bacXiu.defaultSize!.maChiTietMon, 6);
    expect(bacXiu.sizeByCode('L')!.giaSauGiam, 34200);
    expect(bacXiu.image, ''); // hinhAnh null -> ảnh mặc định
  });

  test('Giỏ hàng tính giá theo giaSauGiam của API (khớp ví dụ đặt món)', () {
    final cart = CartStore();
    cart.add(
      CartLine(
        product: bacXiu,
        size: bacXiu.sizeByCode('L')!,
        ice: '50%',
        sugar: '50%',
        toppings: const [espresso],
        qty: 2,
      ),
    );
    // README: (34200 + 10000) × 2 = 88400
    expect(cart.total, 88400);
    expect(cart.subtotal, (38000 + 10000) * 2);
    expect(cart.promoCodes, ['KHAITRUONG10']);
    expect(cart.lines.first.toOrderJson(), {
      'maChiTietMon': 7,
      'soLuong': 2,
      'ghiChu': 'Đá 50%, đường 50%',
      'toppings': [3],
    });
  });

  test('Menu đổi giá: giỏ theo giá mới, vẫn là đơn cũ', () {
    final cart = CartStore()
      ..add(
        CartLine(
          product: bacXiu,
          size: bacXiu.defaultSize!,
          ice: '50%',
          sugar: '50%',
          toppings: const [espresso],
          qty: 2,
        ),
      );
    final khoa = cart.lines.single.key;
    final moi = Mon.fromJson({
      ...bacXiuJson,
      'khuyenMai': null,
      'kichThuoc': [
        {
          ...bacXiuJson['kichThuoc'][0] as Map<String, dynamic>,
          'giaSauGiam': 32000,
        },
      ],
    });
    cart.capNhatTheoMenu(
      [moi],
      const [ToppingItem(maTopping: 3, tenTopping: 'Shot', giaThem: 12000)],
    );
    expect(cart.total, (32000 + 12000) * 2);
    expect(cart.saved, 0);
    expect(cart.promoCodes, isEmpty);
    expect(cart.lines.single.key, khoa);

    // Món bị bỏ khỏi menu: giữ dòng cũ, server báo khi thanh toán
    cart.capNhatTheoMenu(const [], const []);
    expect(cart.total, (32000 + 12000) * 2);
  });

  test('Mỗi dòng trong giỏ tối đa 50 phần', () {
    CartLine dong(int qty, {String ice = '50%'}) => CartLine(
      product: bacXiu,
      size: bacXiu.defaultSize!,
      ice: ice,
      sugar: '50%',
      qty: qty,
    );
    final cart = CartStore();
    expect(cart.add(dong(45)), 45);
    expect(cart.add(dong(10)), 5);
    expect(cart.lines.single.qty, 50);
    cart.add(dong(20, ice: '100%'));
    // Sửa thành trùng dòng đã đủ 50 -> gộp, không vượt
    expect(cart.replace(dong(20, ice: '100%').key, dong(20)), 0);
    expect(cart.lines.single.qty, 50);
  });

  testWidgets('Số lượng 50: nút cộng khóa', (t) async {
    int? moi;
    Widget o(int v) => MaterialApp(
      home: Scaffold(
        body: QtyStepper(value: v, onChanged: (x) => moi = x),
      ),
    );
    await t.pumpWidget(o(49));
    await t.tap(find.byIcon(Icons.add));
    expect(moi, 50);
    moi = null;
    await t.pumpWidget(o(50));
    await t.tap(find.byIcon(Icons.add));
    expect(moi, isNull);
  });

  test('Tự làm mới menu: lỗi thì im lặng giữ menu cũ, giữ bộ lọc', () async {
    final api = FakeMenuApi()..gate.complete();
    final menu = MenuProvider(api: api);
    await menu.load();
    menu.selectCategory(1);
    menu.setQuery('bạc');
    var dangTai = false;
    menu.addListener(() => dangTai |= menu.isLoading);

    api.fail = true;
    await menu.lamMoiNgam();
    expect(menu.status, LoadStatus.success);
    expect(menu.products, hasLength(1));

    api
      ..fail = false
      ..mons = [bacXiu, bacXiu];
    await menu.lamMoiNgam();
    expect(menu.products, hasLength(2));
    expect(menu.categoryId, 1);
    expect(menu.query, 'bạc');
    expect(dangTai, isFalse);
  });

  test('Tìm món: có dấu tìm đúng dấu, không dấu vẫn ra món', () async {
    Mon mon(int id, String ten) =>
        Mon.fromJson({...bacXiuJson, 'maTenMon': id, 'tenMon': ten});
    final api = FakeMenuApi()
      ..gate.complete()
      ..mons = [
        mon(1, 'Trà sữa Matcha'),
        mon(2, 'Bánh Tart Trứng'),
        mon(3, 'Cà phê đen đá'),
        mon(4, 'Trà táo xanh'),
        mon(5, 'Trái cây tô'),
      ];
    final menu = MenuProvider(api: api);
    await menu.load();
    List<int> tim(String q) {
      menu.setQuery(q);
      return [for (final m in menu.filtered) m.maTenMon];
    }

    expect(tim('trà'), [1, 4]);
    expect(tim('tra'), [1, 4, 5]);
    expect(tim('TRÀ SỮA'), [1]);
    expect(tim('tra sua'), [1]);
    expect(tim('tra sữa'), [1]); // có dấu nửa chừng
    expect(tim('den da'), [3]);
    expect(tim('trứng'), [2]);
    expect(tim('  '), [1, 2, 3, 4, 5]);
    expect(tim('xyz'), isEmpty);
  });

  testWidgets('Bấm tải lại / logo: về menu ban đầu, đọc menu mới', (t) async {
    final api = FakeMenuApi()..gate.complete();
    final menu = MenuProvider(api: api);
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu..load()),
          ChangeNotifierProvider(create: (_) => CartStore()),
        ],
        child: const MaterialApp(home: HomeShell()),
      ),
    );
    await t.pumpAndSettle();
    for (final nut in [find.byIcon(Icons.refresh), find.text('Coffee Shop')]) {
      menu.selectCategory(1);
      await t.enterText(find.byType(TextField), 'xyz');
      await t.pumpAndSettle();
      expect(find.text('Bạc xỉu'), findsNothing);

      api.mons = [
        bacXiu,
        Mon.fromJson({...bacXiuJson, 'maTenMon': 9, 'tenMon': 'Món mới'}),
      ];
      await t.tap(nut);
      await t.pumpAndSettle();
      expect(find.text('Món mới'), findsOneWidget);
      expect(menu.query, isEmpty);
      expect(menu.categoryId, isNull);
      expect(find.text('xyz'), findsNothing);
      expect(find.text('Bạc xỉu'), findsOneWidget);

      // Tải lỗi: báo ngắn, menu cũ vẫn còn
      api.fail = true;
      await t.tap(nut);
      await t.pumpAndSettle();
      expect(find.textContaining('Không tải được menu.'), findsOneWidget);
      expect(find.text('Món mới'), findsOneWidget);
      api
        ..fail = false
        ..mons = [bacXiu];
      await menu.load();
      await t.pumpAndSettle();
    }
  });

  testWidgets('Mở app để đó: menu và giá trong giỏ tự cập nhật', (t) async {
    final api = FakeMenuApi()..gate.complete();
    final cart = CartStore()
      ..add(
        CartLine(
          product: bacXiu,
          size: bacXiu.defaultSize!,
          ice: '50%',
          sugar: '50%',
          qty: 1,
        ),
      );
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider(create: (_) => MenuProvider(api: api)..load()),
          ChangeNotifierProvider.value(value: cart),
        ],
        child: const MaterialApp(home: HomeShell()),
      ),
    );
    await t.pumpAndSettle();
    expect(cart.total, 28800);

    api.mons = [
      Mon.fromJson({
        ...bacXiuJson,
        'khuyenMai': null,
        'kichThuoc': [
          {
            ...bacXiuJson['kichThuoc'][0] as Map<String, dynamic>,
            'giaSauGiam': 32000,
          },
        ],
      }),
    ];
    await t.pump(const Duration(minutes: 1));
    await t.pumpAndSettle();
    expect(cart.total, 32000);
  });

  test('MenuProvider: loading -> success', () async {
    final api = FakeMenuApi();
    final menu = MenuProvider(api: api);
    final f = menu.load();
    expect(menu.status, LoadStatus.loading);
    expect(menu.isFirstLoad, true);
    api.gate.complete();
    await f;
    expect(menu.status, LoadStatus.success);
    expect(menu.products.single.tenMon, 'Bạc xỉu');
    expect(menu.categories.single.tenDanhMuc, 'Cà phê');
  });

  test('MenuProvider: lỗi mạng -> failure kèm thông báo', () async {
    final api = FakeMenuApi()..fail = true;
    final menu = MenuProvider(api: api);
    api.gate.complete();
    await menu.load();
    expect(menu.status, LoadStatus.failure);
    expect(menu.error, 'Mất kết nối');
  });

  testWidgets('Menu hiện skeleton khi chờ API, sau đó hiện món', (t) async {
    final api = FakeMenuApi();
    final menu = MenuProvider(api: api);
    unawaited(menu.load());
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu),
          ChangeNotifierProvider(create: (_) => CartStore()),
        ],
        child: MaterialApp(
          home: Scaffold(
            body: MenuPage(
              editing: null,
              onCancelEdit: () {},
              onUpdated: () {},
            ),
          ),
        ),
      ),
    );
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
    expect(find.text('Bạc xỉu'), findsNothing);

    api.gate.complete();
    await t.pump();
    await t.pump();
    expect(find.byType(CircularProgressIndicator), findsNothing);
    expect(find.text('Bạc xỉu'), findsOneWidget);
    expect(find.text('Cà phê'), findsOneWidget);
  });
  test('Phân trang theo danh mục', () async {
    // Danh mục 1: 8 món, danh mục 2: 3 món (1 món hết hàng)
    final api = FakeMenuApi()
      ..mons = [
        for (var i = 1; i <= 8; i++) fakeMon(i, 1),
        fakeMon(9, 2),
        fakeMon(10, 2),
        fakeMon(11, 2, coTheBan: false),
      ];
    final menu = MenuProvider(api: api);
    api.gate.complete();
    await menu.load();

    // Tất cả: 11 món -> 2 trang (6 + 5)
    expect(menu.pageCount, 2);
    menu.setPage(1);
    expect(menu.visible.length, 5);

    // Danh mục 1: 8 món -> 2 trang, đổi danh mục thì về trang 1
    menu.selectCategory(1);
    expect(menu.pageCount, 2);
    expect(menu.page, 0);
    expect(menu.visible.length, 6);
    menu.setPage(1);
    expect(menu.visible.map((m) => m.maTenMon), [7, 8]);

    // Danh mục 2: 3 món -> 1 trang
    menu.selectCategory(2);
    expect(menu.pageCount, 1);
  });

  test('Kiểu món quyết định topping và lượng đá / đường', () {
    final m = Mon.fromJson({...bacXiuJson, 'kieuMon': 'CONG_THUC_CO_DINH'});
    expect(m.choTopping, false);
    expect(m.choDaDuong, true);
    expect(bacXiu.choDaDuong, true);
    final banh = Mon.fromJson({...bacXiuJson, 'kieuMon': 'BAN_SAN'});
    expect(banh.choTopping, false);
    expect(banh.choDaDuong, false);
    expect(iceLevels, contains(mucMacDinh));
    expect(sugarLevels, contains(mucMacDinh));
  });

  test('Ghi chú đá / đường chỉ gồm mục món có', () {
    CartLine line(String ice, String sugar) => CartLine(
      product: bacXiu,
      size: bacXiu.sizeByCode('M')!,
      ice: ice,
      sugar: sugar,
      qty: 1,
    );
    expect(line('', '').ghiChu, null);
    expect(line('', '').moTa, 'Cỡ M');
    expect(line('', '30%').ghiChu, 'Đường 30%');
    expect(line('100%', '').moTa, 'Cỡ M · 100% đá');
    expect(line('50%', '50%').toOrderJson().containsKey('ghiChu'), true);
  });

  test('Giỏ hàng: món một giá không ghi cỡ', () {
    String moTa(String kieuMon, String ice, String sugar) {
      final m = Mon.fromJson({...bacXiuJson, 'kieuMon': kieuMon});
      return CartLine(
        product: m,
        size: m.defaultSize!,
        ice: ice,
        sugar: sugar,
        qty: 1,
      ).moTa;
    }

    expect(moTa('THEO_SIZE', '50%', '30%'), 'Cỡ M · 50% đá · 30% đường');
    expect(moTa('CONG_THUC_CO_DINH', '50%', '30%'), '50% đá · 30% đường');
    expect(moTa('BAN_SAN', '', ''), '');
  });

  test('Mất kết nối: báo khách không kèm địa chỉ máy chủ', () async {
    final api = ApiClient(
      client: MockClient((_) => throw http.ClientException('từ chối kết nối')),
      baseUrl: 'http://192.168.1.10:3000/api/v1',
    );
    await expectLater(
      api.get('/mon'),
      throwsA(
        isA<ApiException>()
            .having((e) => e.code, 'code', 'NETWORK')
            .having((e) => e.message, 'message', isNot(contains('192.168'))),
      ),
    );
  });

  testWidgets('Tải lại menu lỗi: báo cho khách, menu cũ vẫn dùng được', (
    t,
  ) async {
    final api = FakeMenuApi();
    final menu = MenuProvider(api: api);
    api.gate.complete();
    await menu.load();
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu),
          ChangeNotifierProvider(create: (_) => CartStore()),
        ],
        child: MaterialApp(
          home: Scaffold(
            body: MenuPage(
              editing: null,
              onCancelEdit: () {},
              onUpdated: () {},
            ),
          ),
        ),
      ),
    );

    await t.tap(find.byTooltip('Tải lại menu'));
    await t.pumpAndSettle();
    expect(find.byType(SnackBar), findsNothing);

    api.fail = true;
    await t.tap(find.byTooltip('Tải lại menu'));
    await t.pumpAndSettle();
    expect(find.text('Không tải được menu. Mất kết nối'), findsOneWidget);
    expect(find.text('Bạc xỉu'), findsOneWidget);
  });

  testWidgets('Tùy chỉnh món: chỉ hiện mục món có, bánh không có đá / đường', (
    t,
  ) async {
    final traSua = Mon.fromJson({
      ...bacXiuJson,
      'maTenMon': 20,
      'tenMon': 'Trà sữa test',
      'khuyenMai': null,
      'kieuMon': 'THEO_SIZE',
    });
    final banh = Mon.fromJson({
      ...bacXiuJson,
      'maTenMon': 21,
      'tenMon': 'Bánh test',
      'khuyenMai': null,
      'kieuMon': 'BAN_SAN',
      'kichThuoc': [(bacXiuJson['kichThuoc'] as List).first],
    });
    final api = FakeMenuApi()..mons = [traSua, banh];
    final menu = MenuProvider(api: api);
    api.gate.complete();
    await menu.load();
    final cart = CartStore();
    t.view.physicalSize = const Size(1280, 1000);
    t.view.devicePixelRatio = 1;
    addTearDown(t.view.reset);
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu),
          ChangeNotifierProvider.value(value: cart),
        ],
        child: MaterialApp(
          home: Scaffold(
            body: MenuPage(
              editing: null,
              onCancelEdit: () {},
              onUpdated: () {},
            ),
          ),
        ),
      ),
    );

    await t.tap(find.text('Trà sữa test'));
    await t.pump();
    expect(find.text('Kích cỡ'), findsOneWidget);
    expect(find.text('Lượng đá'), findsOneWidget);
    expect(find.text('Lượng đường'), findsOneWidget);
    expect(find.text('Topping'), findsOneWidget);

    // Mức khách chọn đi vào ghi chú của món
    await t.tap(find.text('100%').first);
    await t.tap(find.text('30%'));
    await t.pump();
    await t.tap(find.textContaining('Thêm vào giỏ'));
    await t.pumpAndSettle();
    expect(cart.lines.last.toOrderJson()['ghiChu'], 'Đá 100%, đường 30%');

    // Bánh (BAN_SAN): 1 size, không có đá / đường, không có topping
    await t.tap(find.text('Bánh test'));
    await t.pump();
    expect(find.text('Tùy chỉnh món'), findsOneWidget);
    expect(find.text('Kích cỡ'), findsNothing);
    expect(find.text('Lượng đá'), findsNothing);
    expect(find.text('Lượng đường'), findsNothing);
    expect(find.text('Topping'), findsNothing);
    await t.tap(find.textContaining('Thêm vào giỏ'));
    await t.pumpAndSettle();
    expect(cart.lines, hasLength(2));
    expect(cart.lines.last.toOrderJson().containsKey('ghiChu'), false);
  });

  testWidgets('Không có topping nào đang bán -> ẩn mục Topping', (t) async {
    final api = _NoToppingApi()
      ..mons = [
        Mon.fromJson({
          ...bacXiuJson,
          'tenMon': 'Trà sữa test',
          'kieuMon': 'THEO_SIZE',
        }),
      ];
    final menu = MenuProvider(api: api);
    api.gate.complete();
    await menu.load();
    t.view.physicalSize = const Size(1280, 1000);
    t.view.devicePixelRatio = 1;
    addTearDown(t.view.reset);
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu),
          ChangeNotifierProvider(create: (_) => CartStore()),
        ],
        child: MaterialApp(
          home: Scaffold(
            body: MenuPage(
              editing: null,
              onCancelEdit: () {},
              onUpdated: () {},
            ),
          ),
        ),
      ),
    );
    await t.tap(find.text('Trà sữa test'));
    await t.pump();
    expect(find.text('Tùy chỉnh món'), findsOneWidget);
    expect(find.text('Topping'), findsNothing);
  });

  testWidgets('Chọn đủ 10 topping thì không chọn thêm được, bỏ bớt thì được', (
    t,
  ) async {
    final api = _NhieuToppingApi()
      ..mons = [
        Mon.fromJson({
          ...bacXiuJson,
          'tenMon': 'Trà sữa test',
          'kieuMon': 'THEO_SIZE',
        }),
      ];
    final menu = MenuProvider(api: api);
    final cart = CartStore();
    api.gate.complete();
    await menu.load();
    t.view.physicalSize = const Size(1280, 1600);
    t.view.devicePixelRatio = 1;
    addTearDown(t.view.reset);
    await t.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: menu),
          ChangeNotifierProvider.value(value: cart),
        ],
        child: MaterialApp(
          home: Scaffold(
            body: MenuPage(
              editing: null,
              onCancelEdit: () {},
              onUpdated: () {},
            ),
          ),
        ),
      ),
    );
    await t.tap(find.text('Trà sữa test'));
    await t.pump();
    await t.tap(find.textContaining('Xem thêm'));
    await t.pump();
    for (var i = 1; i <= 12; i++) {
      await t.tap(find.text('Topping số $i'), warnIfMissed: false);
      await t.pump();
    }
    expect(find.byIcon(Icons.check_box), findsNWidgets(10));
    expect(find.textContaining('Hết hàng'), findsNothing);

    await t.tap(find.text('Topping số 1'));
    await t.pump();
    await t.tap(find.text('Topping số 12'));
    await t.pump();
    await t.tap(find.textContaining('Thêm vào giỏ'));
    await t.pumpAndSettle();
    expect(cart.lines.single.toOrderJson()['toppings'], [
      for (var i = 2; i <= 10; i++) i,
      12,
    ]);
  });
}

class _NhieuToppingApi extends FakeMenuApi {
  @override
  Future<List<ToppingItem>> topping() async {
    await gate.future;
    return [
      for (var i = 1; i <= 12; i++)
        ToppingItem(maTopping: i, tenTopping: 'Topping số $i', giaThem: 5000),
    ];
  }
}

class _NoToppingApi extends FakeMenuApi {
  @override
  Future<List<ToppingItem>> topping() async {
    await gate.future;
    return const [];
  }
}

Mon fakeMon(int id, int danhMuc, {bool coTheBan = true}) => Mon.fromJson({
  ...bacXiuJson,
  'maTenMon': id,
  'maDanhMuc': danhMuc,
  'tenMon': 'Món $id',
  'coTheBan': coTheBan,
});
