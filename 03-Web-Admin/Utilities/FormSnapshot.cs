using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Ảnh chụp nội dung form (JSON) để biết người dùng đã đổi gì chưa: chụp lúc form vừa mở / vừa tải xong,
/// so lại khi bấm Esc / × / Hủy — khác nhau thì hộp thoại hỏi "Bỏ dữ liệu đang nhập?" trước khi đóng.
/// Chỉ dùng cho object form thuần (thuộc tính public, danh sách lồng nhau); form nhỏ nên tuần tự hóa mỗi lần vẽ không đáng kể.
/// </summary>
public static class FormSnapshot
{
    // Ô chữ gõ rồi xóa hết thành "" (InputText), trong khi lúc mở là null → coi như nhau, không hỏi nhầm.
    // Tập mã (HashSet<int>, ví dụ món của khuyến mãi) ghi theo thứ tự tăng dần: bỏ tích rồi tích lại không bị tính là đổi.
    private static readonly JsonSerializerOptions Options = new() { Converters = { new EmptyAsNull(), new SortedIntSet() } };

    public static string? Of(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value, value.GetType(), Options);

    /// <summary>true khi đã có ảnh chụp và nội dung hiện tại khác ảnh chụp.</summary>
    public static bool Changed(string? snapshot, object? value) => snapshot is not null && Of(value) != snapshot;

    private sealed class SortedIntSet : JsonConverter<HashSet<int>>
    {
        public override HashSet<int>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<List<int>>(ref reader) is { } list ? [.. list] : null;

        public override void Write(Utf8JsonWriter writer, HashSet<int> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Order().ToList());
    }

    private sealed class EmptyAsNull : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetString();

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        {
            if (value.Length == 0) writer.WriteNullValue();
            else writer.WriteStringValue(value);
        }
    }
}
