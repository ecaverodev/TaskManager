namespace TaskManager.Domain.Exceptions;

public sealed class InvalidFormatException(string message) : DomainException(message)
{
    public override string ErrorCode => "invalid_format";
}
