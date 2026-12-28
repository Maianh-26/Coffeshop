import 'package:flutter/foundation.dart';

import '../data.dart';
import '../models/menu_models.dart';
import '../services/menu_api.dart';

enum LoadStatus { initial, loading, success, failure }

/// Trạng thái màn hình Home/Menu: dữ liệu tải từ API + bộ lọc (danh mục, tìm kiếm, trang).
class MenuProvider extends ChangeNotifier {
  final MenuApi _api;
  MenuProvider({MenuApi? api}) : _api = api ?? MenuApi();

  /// Số món mỗi trang ở mục "Tất cả"
  static const pageSize = 6;

  LoadStatus _status = LoadStatus.initial;
  String? _error;
  List<DanhMuc> _categories = const [];
  List<Mon> _products = const [];
  List<ToppingItem> _toppings = const [];
  Future<void>? _pending;
  int _luotTai = 0;

  int? _categoryId; // null = Tất cả
  String _query = '';
  int _page = 0;

  // ---------------------------------------------------------------- Dữ liệu
  LoadStatus get status => _status;
  String? get error => _error;
  bool get isLoading => _status == LoadStatus.loading;

  /// Lần tải đầu (chưa có dữ liệu) -> hiện skeleton toàn màn hình
  bool get isFirstLoad =>
      _products.isEmpty &&
      (_status == LoadStatus.initial || _status == LoadStatus.loading);
  List<DanhMuc> get categories => _categories;
  List<Mon> get products => _products;

  /// Mọi topping, kể cả đang hết hàng / ngừng bán
  List<ToppingItem> get allToppings => _toppings;
  List<ToppingItem> get toppings =>
      _toppings.where((t) => t.conHang && !t.ngungBan).toList();

  Mon? findMon(int id) {
    for (final m in _products) {
      if (m.maTenMon == id) return m;
    }
    return null;
  }

  /// Gọi song song GET /danh-muc, /mon, /topping. Gọi lại khi đang tải -> dùng chung request.
  Future<void> load() =>
      _pending ??= _load().whenComplete(() => _pending = null);

  Future<void> _load() async {
    _status = LoadStatus.loading;
    _error = null;
    notifyListeners();
    try {
      await _tai();
      _status = LoadStatus.success;
    } catch (e) {
      _error = e.toString();
      _status = LoadStatus.failure;
    }
    notifyListeners();
  }

  /// Tự cập nhật menu khi đang mở app (giá, khuyến mãi, món hết hàng): không hiện thanh tải, lỗi mạng thì giữ menu cũ
  /// và lần sau thử lại. Chưa có menu nào thì tải như bình thường.
  Future<void> lamMoiNgam() async {
    if (_pending != null) return;
    if (_products.isEmpty) return load();
    try {
      if (await _tai()) {
        _error = null;
        _status = LoadStatus.success;
        notifyListeners();
      }
    } catch (_) {
      // Menu cũ vẫn dùng được
    }
  }

  /// Đọc menu từ API. Có lượt tải mới hơn trong lúc chờ -> bỏ kết quả này, trả false.
  Future<bool> _tai() async {
    final luot = ++_luotTai;
    final r = await Future.wait([_api.danhMuc(), _api.mon(), _api.topping()]);
    if (luot != _luotTai) return false;
    _categories = (r[0] as List<DanhMuc>).where((c) => c.soMon > 0).toList();
    _products = r[1] as List<Mon>;
    _toppings = r[2] as List<ToppingItem>;
    if (_categoryId != null &&
        !_categories.any((c) => c.maDanhMuc == _categoryId)) {
      _categoryId = null;
    }
    return true;
  }

  // ---------------------------------------------------------------- Bộ lọc
  int? get categoryId => _categoryId;
  String get query => _query;

  void selectCategory(int? id) {
    _categoryId = id;
    _page = 0;
    notifyListeners();
  }

  void setQuery(String q) {
    _query = q;
    _page = 0;
    notifyListeners();
  }

  void setPage(int p) {
    _page = p;
    notifyListeners();
  }

  /// Bỏ mọi bộ lọc: "Tất cả", không tìm kiếm, trang 1
  void veDau() {
    _categoryId = null;
    _query = '';
    _page = 0;
    notifyListeners();
  }

  /// Món sau khi lọc danh mục + từ khóa. Gõ có dấu -> tìm đúng dấu;
  /// gõ không dấu, hoặc đúng dấu mà không có món nào -> tìm không phân biệt dấu
  List<Mon> get filtered {
    final mons = _products
        .where((m) => _categoryId == null || m.maDanhMuc == _categoryId)
        .toList();
    final q = _query.trim().toLowerCase();
    if (q.isEmpty) return mons;
    final khongDau = boDau(q);
    if (q != khongDau) {
      final dungDau = mons
          .where((m) => m.tenMon.toLowerCase().contains(q))
          .toList();
      if (dungDau.isNotEmpty) return dungDau;
    }
    return mons
        .where((m) => boDau(m.tenMon.toLowerCase()).contains(khongDau))
        .toList();
  }

  /// Phân trang cho mọi danh mục (đổi danh mục / từ khóa -> về trang 1)
  int get pageCount => (filtered.length / pageSize).ceil();
  int get page => pageCount == 0 ? 0 : _page.clamp(0, pageCount - 1);

  List<Mon> get visible =>
      filtered.skip(page * pageSize).take(pageSize).toList();

  /// Mở 1 món từ trang khác (sửa món từ giỏ hàng): về "Tất cả", bỏ tìm kiếm, nhảy tới trang chứa món
  void focus(int maTenMon) {
    _categoryId = null;
    _query = '';
    final i = _products.indexWhere((m) => m.maTenMon == maTenMon);
    _page = i < 0 ? 0 : i ~/ pageSize;
    notifyListeners();
  }
}
