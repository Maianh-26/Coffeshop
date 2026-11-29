namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Bỏ số 0 thừa sau dấu thập phân của số lấy từ API (cột DECIMAL(12,2) trả "500.00") để ô nhập hiện "500", "12.5"
/// như bảng — giá trị không đổi. Chia cho 1 với 30 chữ số 0 là cách chuẩn của .NET để decimal lấy số lẻ ít nhất.
/// </summary>
public static class SoGon
{
    public static decimal Gon(decimal so) => so / 1.000000000000000000000000000000m;
}
