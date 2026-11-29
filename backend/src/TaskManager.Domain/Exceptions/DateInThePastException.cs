namespace TaskManager.Domain.Exceptions;

public sealed class DateInThePastException(string message) : DomainException(message)
{
    public override string ErrorCode => "date_in_the_past";
}
