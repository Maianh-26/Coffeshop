using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CoffeeShop.Api.Common;

/// <summary>
/// Không cho model binding tự đọc form trước khi vào action (action tự gọi <c>Request.ReadFormAsync</c>).
/// Nếu để model binding đọc, body quá giới hạn thành lỗi VALIDATION_ERROR với câu tiếng Anh của framework,
/// thay vì câu tiếng Việt do action trả.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class KhongDocFormTruocAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var factories = context.ValueProviderFactories;
        factories.RemoveType<FormValueProviderFactory>();
        factories.RemoveType<FormFileValueProviderFactory>();
        factories.RemoveType<JQueryFormValueProviderFactory>();
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
