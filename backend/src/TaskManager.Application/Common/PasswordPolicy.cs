namespace TaskManager.Application.Common;

public static class PasswordPolicy
{
    public const int MinLength = 8;

    public static bool HasALetterAndADigit(string password)
        => password.Any(char.IsLetter) && password.Any(char.IsDigit);
}
