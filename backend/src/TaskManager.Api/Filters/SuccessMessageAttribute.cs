using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Localization;

namespace TaskManager.Api.Filters;

[AttributeUsage(AttributeTargets.Method)]
public sealed class SuccessMessageAttribute(string? messageKey = null) : ResultFilterAttribute
{
    public const string HeaderName                        = "X-Message";
    private const string MessageKeyChosenByActionItemName = "SuccessMessageKey";

    public static void UseMessageForThisRequest(HttpContext httpContext, string messageKey)
        => httpContext.Items[MessageKeyChosenByActionItemName] = messageKey;

    public override void OnResultExecuting(ResultExecutingContext context)
    {
        var statusCode = context.Result is IStatusCodeActionResult statusCodeResult
            ? statusCodeResult.StatusCode ?? StatusCodes.Status200OK
            : StatusCodes.Status200OK;
        var chosenMessageKey = context.HttpContext.Items[MessageKeyChosenByActionItemName] as string ?? messageKey;
        if (IsSuccessStatusCode(statusCode) && chosenMessageKey is not null)
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SuccessMessages>>();
            context.HttpContext.Response.Headers[HeaderName] = EncodeAsAsciiHeaderValue(localizer[chosenMessageKey]);
        }
        base.OnResultExecuting(context);
    }

    private static bool IsSuccessStatusCode(int statusCode) => statusCode is >= 200 and < 300;

    private static string EncodeAsAsciiHeaderValue(string text) => Uri.EscapeDataString(text);
}
