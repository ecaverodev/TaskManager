namespace TaskManager.Domain.Exceptions;

public sealed class ValueTooLongException(string message) : DomainException(message)
{
    public override string ErrorCode => "value_too_long";
}
