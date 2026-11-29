using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Tests;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_NormalizesEmailAndTrimsName()
    {
        var user = User.Create("  John.Doe@Example.COM ", "  John Doe ", Now);

        user.Id.Should().NotBeEmpty();
        user.Email.Should().Be("john.doe@example.com");
        user.FullName.Should().Be("John Doe");
        user.CreatedAtUtc.Should().Be(Now);
        user.PasswordHash.Should().BeEmpty();
    }

    [Fact]
    public void Create_RecordsTheUserAsTheirOwnCreatorAndStartsActive()
    {
        var user = User.Create("john@example.com", "John", Now);

        user.IsActive.Should().BeTrue();
        user.CreatedBy.Should().Be(user.Id);
        user.UpdatedBy.Should().Be(user.Id);
        user.UpdatedAtUtc.Should().Be(Now);
        user.DeletedBy.Should().BeNull();
        user.DeletedAtUtc.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutEmail_Throws(string missingEmail)
    {
        var createUser = () => User.Create(missingEmail, "John", Now);
        createUser.Should().ThrowExactly<RequiredValueException>().WithMessage("Email is required.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@")]
    [InlineData("John <john@example.com>")]
    public void Create_WithEmailThatIsNotAnAddress_Throws(string invalidEmail)
    {
        var createUser = () => User.Create(invalidEmail, "John", Now);
        createUser.Should().ThrowExactly<InvalidFormatException>().WithMessage("Email format is invalid.");
    }

    [Fact]
    public void Create_WithTooLongName_Throws()
    {
        var fullNameOneCharacterTooLong = new string('x', User.MaxFullNameLength + 1);

        var createUser = () => User.Create("john@example.com", fullNameOneCharacterTooLong, Now);

        createUser.Should().ThrowExactly<ValueTooLongException>().WithMessage("*cannot exceed*");
    }

    [Fact]
    public void Create_WithBlankName_Throws()
    {
        var createUser = () => User.Create("john@example.com", " ", Now);
        createUser.Should().ThrowExactly<RequiredValueException>().WithMessage("Full name is required.");
    }

    [Fact]
    public void SetPasswordHash_StoresHash()
    {
        var user = User.Create("john@example.com", "John", Now);
        user.SetPasswordHash("hash");
        user.PasswordHash.Should().Be("hash");
    }

    [Fact]
    public void SetPasswordHash_WithEmptyValue_Throws()
    {
        var user         = User.Create("john@example.com", "John", Now);
        var setEmptyHash = () => user.SetPasswordHash("");
        setEmptyHash.Should().ThrowExactly<RequiredValueException>();
    }
}
