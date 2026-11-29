namespace TaskManager.Domain.Exceptions;

public sealed class InvalidStatusException(string message) : DomainException(message)
{
    public override string ErrorCode => "invalid_status";
}
