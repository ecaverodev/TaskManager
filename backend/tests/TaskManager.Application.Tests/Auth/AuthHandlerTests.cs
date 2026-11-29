using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Auth;

public abstract class AuthHandlerTests
{
    protected const string ValidPassword    = "Passw0rd!";
    protected const string IssuedTokenValue = "jwt-token";
    private const string FakeHashPrefix     = "HASHED::";

    protected readonly IUserRepository UserRepository       = Substitute.For<IUserRepository>();
    protected readonly IUnitOfWork UnitOfWork               = Substitute.For<IUnitOfWork>();
    protected readonly IPasswordHasher PasswordHasher       = Substitute.For<IPasswordHasher>();
    protected readonly IAccessTokenIssuer AccessTokenIssuer = Substitute.For<IAccessTokenIssuer>();
    protected readonly FixedTimeProvider TimeProvider       = new();

    protected AuthHandlerTests()
    {
        PasswordHasher.Hash(Arg.Any<string>()).Returns(call => FakeHashOf(call.Arg<string>()));
        PasswordHasher.Verify(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => call.ArgAt<string>(0) == FakeHashOf(call.ArgAt<string>(1)));
        AccessTokenIssuer.IssueFor(Arg.Any<User>())
            .Returns(new AccessToken(IssuedTokenValue, TimeProvider.Now.UtcDateTime.AddHours(1)));
    }

    protected static string FakeHashOf(string password) => $"{FakeHashPrefix}{password}";

    protected User GivenExistingUser(string email = "john@example.com", string password = ValidPassword)
    {
        var user = User.Create(email, "John", TimeProvider.Now.UtcDateTime);
        user.SetPasswordHash(FakeHashOf(password));
        UserRepository.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);
        UserRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }
}
