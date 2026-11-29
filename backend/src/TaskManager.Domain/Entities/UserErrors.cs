namespace TaskManager.Domain.Entities;

public static class UserErrors
{
    public const string EmailIsRequired        = "Email is required.";
    public const string EmailFormatIsInvalid   = "Email format is invalid.";
    public const string FullNameIsRequired     = "Full name is required.";
    public const string PasswordHashIsRequired = "Password hash is required.";
    public static readonly string FullNameIsTooLong = $"Full name cannot exceed {User.MaxFullNameLength} characters.";
}
