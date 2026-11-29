using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Common;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Api.ErrorHandling;

public sealed class ProblemDetailsExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    private const string GenericServerErrorDetail      = "An unexpected error occurred.";
    private const string ValidationErrorsExtensionName = "errors";
    private const string RequestLevelErrorKey          = "request";
    private const string ErrorCodeExtensionName        = "code";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, title, validationErrors) = MapToProblem(exception);
        var isServerError                         = statusCode >= StatusCodes.Status500InternalServerError;

        if (isServerError)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogInformation("Request failed with {Status}: {Message}", statusCode, exception.Message);

        var problem = new ProblemDetails
        {
            Status   = statusCode,
            Title    = title,
            Detail   = isServerError ? GenericServerErrorDetail : exception.Message,
            Instance = httpContext.Request.Path
        };
        if (validationErrors is not null)
            problem.Extensions[ValidationErrorsExtensionName] = validationErrors;
        if (exception is DomainException brokenBusinessRule)
            problem.Extensions[ErrorCodeExtensionName] = brokenBusinessRule.ErrorCode;

        httpContext.Response.StatusCode = statusCode;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext    = httpContext,
            ProblemDetails = problem,
            Exception      = exception
        });
    }

    private static (int StatusCode, string Title, IReadOnlyDictionary<string, string[]>? ValidationErrors) MapToProblem(Exception exception)
        => exception switch
        {
            ValidationException validationException => (StatusCodes.Status400BadRequest         , "Validation failed", validationException.Errors),
            DomainException     domainException     => (StatusCodes.Status400BadRequest         , "Validation failed", RequestLevelError(domainException.Message)),
            NotFoundException                       => (StatusCodes.Status404NotFound           , "Not found"        , null),
            ConflictException                       => (StatusCodes.Status409Conflict           , "Conflict"         , null),
            InvalidCredentialsException             => (StatusCodes.Status401Unauthorized       , "Unauthorized"     , null),
            UnauthorizedAccessException             => (StatusCodes.Status401Unauthorized       , "Unauthorized"     , null),
                                                 _  => (StatusCodes.Status500InternalServerError, "Unexpected error" , null)
        };

    private static IReadOnlyDictionary<string, string[]> RequestLevelError(string message)
        => new Dictionary<string, string[]> { [RequestLevelErrorKey] = [message] };
}
