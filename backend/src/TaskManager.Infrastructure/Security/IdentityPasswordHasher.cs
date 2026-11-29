using Microsoft.AspNetCore.Identity;
using TaskManager.Application.Abstractions;

namespace TaskManager.Infrastructure.Security;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object UnusedIdentityUser               = new();
    private readonly PasswordHasher<object> _identityPasswordHasher = new();

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return _identityPasswordHasher.HashPassword(UnusedIdentityUser, password);
    }

    public bool Verify(string passwordHash, string password)
    {
        if (string.IsNullOrEmpty(passwordHash) || string.IsNullOrEmpty(password))
            return false;

        try
        {
            var verificationResult = _identityPasswordHasher.VerifyHashedPassword(UnusedIdentityUser, passwordHash, password);
            return verificationResult is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
