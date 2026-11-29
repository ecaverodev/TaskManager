using System.Net.Mail;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Entities;

public sealed class User : AuditableEntity
{
    public const int MaxFullNameLength = 100;
    public const int MaxEmailLength    = 256;

    public string Email { get; private set; }        = string.Empty;
    public string FullName { get; private set; }     = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    private User() { }

    public static User Create(string email, string fullName, DateTime nowUtc)
    {
        var normalizedEmail = NormalizeEmail(email);

        if (string.IsNullOrWhiteSpace(fullName))
            throw new RequiredValueException(UserErrors.FullNameIsRequired);
        if (fullName.Trim().Length > MaxFullNameLength)
            throw new ValueTooLongException(UserErrors.FullNameIsTooLong);

        var selfRegisteredUser = new User
        {
            Id       = Guid.NewGuid(),
            Email    = normalizedEmail,
            FullName = fullName.Trim()
        };
        selfRegisteredUser.MarkAsCreatedBy(selfRegisteredUser.Id, nowUtc);
        return selfRegisteredUser;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new RequiredValueException(UserErrors.PasswordHashIsRequired);
        PasswordHash = passwordHash;
    }

    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new RequiredValueException(UserErrors.EmailIsRequired);

        return TryNormalizeEmail(email, out var normalizedEmail)
            ? normalizedEmail
            : throw new InvalidFormatException(UserErrors.EmailFormatIsInvalid);
    }

    public static bool TryNormalizeEmail(string? email, out string normalizedEmail)
    {
        normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        return normalizedEmail.Length <= MaxEmailLength
            && MailAddress.TryCreate(normalizedEmail, out var parsedAddress)
            && parsedAddress.Address == normalizedEmail;
    }
}
