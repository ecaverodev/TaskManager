namespace TaskManager.Application.Common;

public sealed class ValidationException(IReadOnlyDictionary<string, string[]> errorsByField)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errorsByField;

    public static ValidationException ForField(string fieldName, string errorMessage)
        => new(new Dictionary<string, string[]> { [fieldName] = [errorMessage] });
}
