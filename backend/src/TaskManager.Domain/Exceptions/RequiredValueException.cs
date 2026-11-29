namespace TaskManager.Domain.Exceptions;

public sealed class RequiredValueException(string message) : DomainException(message)
{
    public override string ErrorCode => "required_value";
}
