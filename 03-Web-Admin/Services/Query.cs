using System.Globalization;

namespace CoffeeShop.Admin.Services;

/// <summary>Ghép tham số vào địa chỉ (?a=1&amp;b=2), bỏ qua tham số null hoặc rỗng.</summary>
public static class Query
{
    public static string Build(string path, params (string Key, object? Value)[] parameters)
    {
        var parts = parameters
            .Where(p => p.Value is not (null or ""))
            .Select(p => $"{p.Key}={Uri.EscapeDataString(Format(p.Value!))}");

        string query = string.Join("&", parts);
        return query == "" ? path : $"{path}?{query}";
    }

    private static string Format(object value) => value is DateTime d
        ? d.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture)
        : Convert.ToString(value, CultureInfo.InvariantCulture)!;
}
