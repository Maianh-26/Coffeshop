import 'api_client.dart';

/// Cách khách trả tiền — khớp cột DonHang.PhuongThucThanhToan
enum PhuongThuc {
  qr('QR_TRANSFER'),
  cash('CASH');

  final String code;
  const PhuongThuc(this.code);

  static PhuongThuc parse(String? code) =>
      code == cash.code ? PhuongThuc.cash : PhuongThuc.qr;
}

/// Phần cần dùng của DonHangDto (POST /don-hang trả về)
class DonHang {
  final int maDonHang;

  /// Tổng tiền do SERVER tính tại lúc tạo đơn (giá KM theo giờ server) — số tiền khách phải trả
  final int tongTien;
  final String trangThaiThanhToan;
  final PhuongThuc phuongThuc;
  final DateTime? thoiGianTao;

  /// Mã riêng của đơn, chỉ máy đã đặt nhận được: phải gửi lại khi đổi giỏ để server hủy đơn này
  final String? maDoiDon;

  const DonHang({
    required this.maDonHang,
    required this.tongTien,
    required this.trangThaiThanhToan,
    required this.phuongThuc,
    this.thoiGianTao,
    this.maDoiDon,
  });

  factory DonHang.fromJson(Map<String, dynamic> j) => DonHang(
    maDonHang: j['maDonHang'] as int,
    tongTien: (j['tongTien'] as num).round(),
    trangThaiThanhToan: j['trangThaiThanhToan'] as String,
    phuongThuc: PhuongThuc.parse(j['phuongThucThanhToan'] as String?),
    thoiGianTao: DateTime.tryParse('${j['thoiGianTao']}'),
    maDoiDon: j['maDoiDon'] as String?,
  );

  DonHang copyWith({
    int? tongTien,
    String? trangThaiThanhToan,
    PhuongThuc? phuongThuc,
  }) => DonHang(
    maDonHang: maDonHang,
    tongTien: tongTien ?? this.tongTien,
    trangThaiThanhToan: trangThaiThanhToan ?? this.trangThaiThanhToan,
    phuongThuc: phuongThuc ?? this.phuongThuc,
    thoiGianTao: thoiGianTao,
    maDoiDon: maDoiDon,
  );

  /// Đơn này theo trạng thái server vừa trả (nhân viên có thể sửa món trên web admin -> tổng tiền đổi)
  DonHang capNhat(TrangThaiDon st) => copyWith(
    tongTien: st.tongTien,
    trangThaiThanhToan: st.trangThai,
    phuongThuc: st.phuongThuc,
  );

  /// Mã đơn hiển thị + nội dung chuyển khoản (đối soát với DonHang.MaDonHang)
  String get maHienThi => 'DH$maDonHang';
}

/// GET /don-hang/{id}/trang-thai
class TrangThaiDon {
  /// PENDING | PAID | CANCELLED
  final String trangThai;

  /// Cách quán thực sự đã thu (admin xác nhận tiền mặt -> CASH, webhook ngân hàng -> QR_TRANSFER)
  final PhuongThuc phuongThuc;

  /// Tổng tiền hiện tại của đơn trên server (null = server không trả)
  final int? tongTien;

  const TrangThaiDon(this.trangThai, this.phuongThuc, {this.tongTien});

  factory TrangThaiDon.fromJson(Map<String, dynamic> j) => TrangThaiDon(
    j['trangThaiThanhToan'] as String,
    PhuongThuc.parse(j['phuongThucThanhToan'] as String?),
    tongTien: (j['tongTien'] as num?)?.round(),
  );
}

class OrderApi {
  final ApiClient _client;
  OrderApi({ApiClient? client}) : _client = client ?? ApiClient();

  /// POST /don-hang — khách tự đặt trên tablet (không cần token). Tablet luôn gửi QR_TRANSFER;
  /// đơn trả tiền mặt được nhân viên đổi sang CASH khi xác nhận trên web admin.
  /// [donCu]: khách đổi giỏ sau khi đã đặt -> server hủy đơn cũ chưa thu cùng lúc tạo đơn mới.
  /// [maGui]: gửi lại cùng mã -> server trả lại đơn đã tạo, không tạo đơn thứ hai.
  Future<DonHang> datMon(
    List<Map<String, dynamic>> chiTiet,
    PhuongThuc phuongThuc, {
    DonHang? donCu,
    String? maGui,
  }) async {
    final res = await _client.post('/don-hang', {
      'phuongThucThanhToan': phuongThuc.code,
      'chiTiet': chiTiet,
      'maDonCu': ?donCu?.maDonHang,
      'maDoiDon': ?donCu?.maDoiDon,
    }, maGui: maGui);
    return DonHang.fromJson(res as Map<String, dynamic>);
  }

  /// GET /don-hang/{id}/trang-thai
  Future<TrangThaiDon> trangThai(int maDonHang) async {
    final res = await _client.get('/don-hang/$maDonHang/trang-thai');
    return TrangThaiDon.fromJson(res as Map<String, dynamic>);
  }
}
