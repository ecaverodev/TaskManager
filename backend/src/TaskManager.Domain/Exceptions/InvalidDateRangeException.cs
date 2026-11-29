namespace TaskManager.Domain.Exceptions;

public sealed class InvalidDateRangeException(string message) : DomainException(message)
{
    public override string ErrorCode => "invalid_date_range";
}
