using System.ComponentModel.DataAnnotations;

namespace CoffeeShop.Admin.Models;

/// <summary>Form có ô bắt buộc / kiểm tra theo điều kiện của chính form (xem <see cref="KiemTraTruongAttribute"/>).</summary>
public interface IKiemTraTruong
{
    /// <summary>Lỗi của ô <paramref name="truong"/> (tên thuộc tính), null = hợp lệ.</summary>
    string? Loi(string truong);
}

/// <summary>
/// Kiểm tra ô theo điều kiện của form (<see cref="IKiemTraTruong.Loi"/>) ở mức ô, không phải IValidatableObject —
/// để lỗi hiện cùng lúc với lỗi [Required] của các ô khác ngay lần bấm Lưu đầu (kiểm tra mức form chỉ chạy khi mọi ô đã hợp lệ).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class KiemTraTruongAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        validationContext.ObjectInstance is IKiemTraTruong form && validationContext.MemberName is { } member
        && form.Loi(member) is { } loi
            ? new ValidationResult(loi, [member])
            : ValidationResult.Success;
}
