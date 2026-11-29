using FluentValidation.TestHelper;
using TaskManager.Application.Auth.Commands.RegisterUser;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Auth;

public sealed class RegisterUserCommandValidatorTests
{
    private const string ValidPassword = "Passw0rd!";

    private readonly RegisterUserCommandValidator _validator = new();

    [Theory]
    [InlineData("short1", "Password must be at least 8 characters.")]
    [InlineData("", "Password must be at least 8 characters.")]
    [InlineData("onlyletters", "Password must contain at least one letter and one number.")]
    [InlineData("12345678", "Password must contain at least one letter and one number.")]
    public void WeakPassword_IsRejectedWithOneMessageThatSaysWhy(string weakPassword, string expectedMessage)
    {
        var result = _validator.TestValidate(new RegisterUserCommand("john@example.com", "John", weakPassword));

        result.ShouldHaveValidationErrorFor(command => command.Password).WithErrorMessage(expectedMessage);
        result.Errors.Should().ContainSingle();
    }

    [Fact]
    public void MissingEmailAndFullName_AreRejectedOnEachField()
    {
        var result = _validator.TestValidate(new RegisterUserCommand("", "  ", ValidPassword));

        result.ShouldHaveValidationErrorFor(command => command.Email).WithErrorMessage("Email is required.");
        result.ShouldHaveValidationErrorFor(command => command.FullName).WithErrorMessage("Full name is required.");
    }

    [Fact]
    public void FullNameOverTheLimit_IsRejected()
    {
        var fullNameOneCharacterTooLong = new string('x', User.MaxFullNameLength + 1);

        var result = _validator.TestValidate(new RegisterUserCommand("john@example.com", fullNameOneCharacterTooLong, ValidPassword));

        result.ShouldHaveValidationErrorFor(command => command.FullName);
    }

    [Fact]
    public void CompleteRequestWithAStrongPassword_IsAccepted()
    {
        var result = _validator.TestValidate(new RegisterUserCommand("john@example.com", "John Doe", ValidPassword));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
