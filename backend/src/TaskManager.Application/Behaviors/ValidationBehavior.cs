using System.Text.Json;
using FluentValidation;
using MediatR;
using RequestValidationException = TaskManager.Application.Common.ValidationException;

namespace TaskManager.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var validationContext = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            validators.Select(validator => validator.ValidateAsync(validationContext, cancellationToken)));

        var errorsByField = validationResults
            .SelectMany(validationResult => validationResult.Errors)
            .GroupBy(failure => FieldNameAsSentByTheClient(failure.PropertyName), failure => failure.ErrorMessage)
            .ToDictionary(fieldErrors => fieldErrors.Key, fieldErrors => fieldErrors.Distinct().ToArray());

        if (errorsByField.Count > 0)
            throw new RequestValidationException(errorsByField);

        return await next();
    }

    private static string FieldNameAsSentByTheClient(string propertyName)
        => JsonNamingPolicy.CamelCase.ConvertName(propertyName);
}
