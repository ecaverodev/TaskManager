using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Tests;

public class DomainExceptionTests
{
    private const string Reason = "The reason shown to the user.";

    public static TheoryData<DomainException, string> EveryDomainExceptionWithItsErrorCode => new()
    {
        { new RequiredValueException(Reason), "required_value" },
        { new ValueTooLongException(Reason), "value_too_long" },
        { new InvalidFormatException(Reason), "invalid_format" },
        { new InvalidStatusException(Reason), "invalid_status" },
        { new InvalidStatusTransitionException(TaskItemStatus.Todo, TaskItemStatus.Done), "invalid_status_transition" },
        { new DateInThePastException(Reason), "date_in_the_past" },
        { new InvalidDateRangeException(Reason), "invalid_date_range" },
        { new EntityAlreadyDeletedException(Reason), "already_deleted" },
    };

    [Theory]
    [MemberData(nameof(EveryDomainExceptionWithItsErrorCode))]
    public void EachException_HasItsOwnErrorCode_AndAMessage(DomainException exception, string expectedErrorCode)
    {
        exception.ErrorCode.Should().Be(expectedErrorCode);
        exception.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ErrorCodes_AreAllDifferent()
    {
        var errorCodes = EveryDomainExceptionWithItsErrorCode.Select(row => ((DomainException)row[0]).ErrorCode);

        errorCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void EveryConcreteDomainException_IsCoveredByThisTest()
    {
        var concreteExceptionTypes = typeof(DomainException).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(DomainException)) && !type.IsAbstract);

        var testedExceptionTypes = EveryDomainExceptionWithItsErrorCode.Select(row => row[0].GetType());

        testedExceptionTypes.Should().BeEquivalentTo(concreteExceptionTypes);
    }
}
