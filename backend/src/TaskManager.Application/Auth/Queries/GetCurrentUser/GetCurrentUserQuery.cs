using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Auth.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery(Guid UserId) : IQuery<UserDto>;
