using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace TaskManager.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetUserIdFromSubjectClaim(this ClaimsPrincipal? principal, out Guid userId)
        => Guid.TryParse(principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out userId);

    public static Guid GetUserIdFromSubjectClaim(this ClaimsPrincipal principal)
        => principal.TryGetUserIdFromSubjectClaim(out var userId)
            ? userId
            : throw new UnauthorizedAccessException("Token does not contain a valid user id.");
}
