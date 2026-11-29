using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Auth.Commands.Login;

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer accessTokenIssuer) : ICommandHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        if (!User.TryNormalizeEmail(command.Email, out var normalizedEmail) || string.IsNullOrEmpty(command.Password))
            throw new InvalidCredentialsException();

        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(user.PasswordHash, command.Password))
            throw new InvalidCredentialsException();

        return accessTokenIssuer.CreateAuthResponseFor(user);
    }
}
