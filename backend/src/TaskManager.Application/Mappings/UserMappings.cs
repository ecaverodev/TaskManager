using TaskManager.Application.Abstractions;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Mappings;

internal static class UserMappings
{
    public static UserDto ToDto(this User user) => new(user.Id, user.Email, user.FullName);

    public static AuthResponse CreateAuthResponseFor(this IAccessTokenIssuer accessTokenIssuer, User user)
    {
        var accessToken = accessTokenIssuer.IssueFor(user);
        return new AuthResponse(accessToken.Value, accessToken.ExpiresAtUtc, user.ToDto());
    }
}
