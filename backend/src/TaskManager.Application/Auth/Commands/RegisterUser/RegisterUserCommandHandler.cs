using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Auth.Commands.RegisterUser;

public sealed class RegisterUserCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer accessTokenIssuer,
    TimeProvider timeProvider) : ICommandHandler<RegisterUserCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var user = User.Create(command.Email, command.FullName, timeProvider.UtcNow());

        if (await userRepository.ExistsByEmailAsync(user.Email, cancellationToken))
            throw new ConflictException("An account with this email already exists.");

        user.SetPasswordHash(passwordHasher.Hash(command.Password));
        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return accessTokenIssuer.CreateAuthResponseFor(user);
    }
}
