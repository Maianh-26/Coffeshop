using System.ComponentModel.DataAnnotations;

namespace CoffeeShop.Admin.Models;

/// <summary>Form có ô kiểm tra theo điều kiện của chính form, dùng cùng <see cref="KiemTraTruongAttribute"/>.</summary>
public interface IKiemTraTruong
{
    /// <summary>Câu lỗi của ô <paramref name="truong"/> (tên thuộc tính), null = hợp lệ.</summary>
    string? Loi(string truong);
}

/// <summary>
/// Gắn vào ô cần kiểm tra bằng <see cref="IKiemTraTruong.Loi"/>. Lỗi hiện cùng lúc với lỗi [Required] của các ô khác
/// (IValidatableObject chỉ chạy khi mọi ô đã hợp lệ).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class KiemTraTruongAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context) =>
        context is { ObjectInstance: IKiemTraTruong form, MemberName: { } truong } && form.Loi(truong) is { } loi
            ? new ValidationResult(loi, [truong])
            : ValidationResult.Success;
}
