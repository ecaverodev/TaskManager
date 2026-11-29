namespace TaskManager.Domain.Exceptions;

public sealed class EntityAlreadyDeletedException(string message) : DomainException(message)
{
    public override string ErrorCode => "already_deleted";
}
