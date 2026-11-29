using NSubstitute;
using TaskManager.Application.Auth.Commands.RegisterUser;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Tests.Auth;

public sealed class RegisterUserCommandHandlerTests : AuthHandlerTests
{
    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserCommandHandlerTests()
        => _handler = new RegisterUserCommandHandler(UserRepository, UnitOfWork, PasswordHasher, AccessTokenIssuer, TimeProvider);

    [Fact]
    public async Task Handle_AddsTheUserWithAHashedPassword_SavesOnce_AndReturnsAToken()
    {
        var command = new RegisterUserCommand("John@Example.com", "John Doe", ValidPassword);

        var response = await _handler.Handle(command, CancellationToken.None);

        response.AccessToken.Should().Be(IssuedTokenValue);
        response.User.Email.Should().Be("john@example.com");
        UserRepository.Received(1).Add(
            Arg.Is<User>(user => user.Email == "john@example.com" && user.PasswordHash == FakeHashOf(ValidPassword)));
        await UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NeverStoresThePlainPassword()
    {
        await _handler.Handle(new RegisterUserCommand("john@example.com", "John", ValidPassword), CancellationToken.None);

        UserRepository.Received(1).Add(Arg.Is<User>(user => user.PasswordHash != ValidPassword));
    }

    [Fact]
    public async Task Handle_WithAnEmailAlreadyInUse_ThrowsConflict_AndSavesNothing()
    {
        UserRepository.ExistsByEmailAsync("john@example.com", Arg.Any<CancellationToken>()).Returns(true);

        var register = () => _handler.Handle(new RegisterUserCommand("JOHN@example.com", "John", ValidPassword), CancellationToken.None);

        await register.Should().ThrowAsync<ConflictException>();
        UserRepository.DidNotReceiveWithAnyArgs().Add(default!);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WithAnEmailThatIsNotAnAddress_ThrowsDomainException()
    {
        var register = () => _handler.Handle(new RegisterUserCommand("nope", "John", ValidPassword), CancellationToken.None);

        await register.Should().ThrowAsync<DomainException>();
    }
}
