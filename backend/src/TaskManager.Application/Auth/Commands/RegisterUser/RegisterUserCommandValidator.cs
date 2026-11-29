using FluentValidation;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Auth.Commands.RegisterUser;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private static readonly string PasswordIsTooShort = $"Password must be at least {PasswordPolicy.MinLength} characters.";

    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage(UserErrors.EmailIsRequired);

        RuleFor(command => command.FullName)
            .NotEmpty().WithMessage(UserErrors.FullNameIsRequired)
            .MaximumLength(User.MaxFullNameLength).WithMessage(UserErrors.FullNameIsTooLong);

        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(PasswordIsTooShort)
            .MinimumLength(PasswordPolicy.MinLength).WithMessage(PasswordIsTooShort)
            .Must(PasswordPolicy.HasALetterAndADigit).WithMessage("Password must contain at least one letter and one number.");
    }
}
