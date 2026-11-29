using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Auth.Commands.RegisterUser;

public sealed record RegisterUserCommand(string Email, string FullName, string Password) : ICommand<AuthResponse>;
