using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Bản chụp nội dung form (JSON): chụp lúc mở, so lại lúc đóng — khác nhau thì hộp thoại hỏi "Bỏ dữ liệu đang nhập?".
/// </summary>
public static class FormSnapshot
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new EmptyAsNull(), new SortedIntSet() } };

    public static string? Of(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value, value.GetType(), Options);

    public static bool Changed(string? snapshot, object? value) => snapshot is not null && Of(value) != snapshot;

    /// <summary>Gõ rồi xóa hết ("") coi như chưa nhập (null).</summary>
    private sealed class EmptyAsNull : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.Length == 0 ? null : value);
    }

    /// <summary>Ghi tập mã theo thứ tự tăng dần: bỏ tích rồi tích lại không tính là đổi.</summary>
    private sealed class SortedIntSet : JsonConverter<HashSet<int>>
    {
        public override HashSet<int> Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, HashSet<int> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Order());
    }
}
