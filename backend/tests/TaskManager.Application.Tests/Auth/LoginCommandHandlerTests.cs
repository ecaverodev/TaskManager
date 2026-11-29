using NSubstitute;
using TaskManager.Application.Auth.Commands.Login;
using TaskManager.Application.Common;

namespace TaskManager.Application.Tests.Auth;

public sealed class LoginCommandHandlerTests : AuthHandlerTests
{
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests() => _handler = new LoginCommandHandler(UserRepository, PasswordHasher, AccessTokenIssuer);

    [Fact]
    public async Task Handle_WithValidCredentials_ReturnsAToken()
    {
        var user = GivenExistingUser();

        var response = await _handler.Handle(new LoginCommand("  JOHN@example.com ", ValidPassword), CancellationToken.None);

        response.AccessToken.Should().Be(IssuedTokenValue);
        response.User.Id.Should().Be(user.Id);
    }

    [Fact]
    public async Task Handle_WithTheWrongPassword_ThrowsInvalidCredentials_AndIssuesNoToken()
    {
        GivenExistingUser();

        var login = () => _handler.Handle(new LoginCommand("john@example.com", "wrong-pass1"), CancellationToken.None);

        await login.Should().ThrowAsync<InvalidCredentialsException>();
        AccessTokenIssuer.DidNotReceiveWithAnyArgs().IssueFor(default!);
    }

    [Fact]
    public async Task Handle_WithAnUnknownEmail_ThrowsTheSameErrorAsAWrongPassword()
    {
        var login = () => _handler.Handle(new LoginCommand("ghost@example.com", ValidPassword), CancellationToken.None);

        await login.Should().ThrowAsync<InvalidCredentialsException>()
            .WithMessage("Invalid email or password.");
    }

    [Theory]
    [InlineData("", ValidPassword)]
    [InlineData("john@example.com", "")]
    public async Task Handle_WithAMissingField_ThrowsInvalidCredentials(string email, string password)
    {
        var login = () => _handler.Handle(new LoginCommand(email, password), CancellationToken.None);

        await login.Should().ThrowAsync<InvalidCredentialsException>();
    }
}
