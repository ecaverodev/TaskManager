using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Api.Extensions;
using TaskManager.Application.Abstractions;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Api.Authentication;

public static class JwtBearerConfiguration
{
    private static readonly TimeSpan AllowedClockSkew = TimeSpan.FromSeconds(30);

    public static void ApplyJwtOptions(JwtBearerOptions bearerOptions, IOptions<JwtOptions> jwtOptions)
    {
        bearerOptions.MapInboundClaims = false;
        bearerOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = jwtOptions.Value.Issuer,
            ValidateAudience         = true,
            ValidAudience            = jwtOptions.Value.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = jwtOptions.Value.CreateSigningKey(),
            ValidateLifetime         = true,
            ClockSkew                = AllowedClockSkew
        };
        bearerOptions.Events = new JwtBearerEvents
        {
            OnTokenValidated = RejectTokenWhoseUserNoLongerExistsAsync,
        };
    }

    private static async Task RejectTokenWhoseUserNoLongerExistsAsync(TokenValidatedContext context)
    {
        var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        if (!context.Principal.TryGetUserIdFromSubjectClaim(out var userId)
            || await userRepository.GetByIdAsync(userId, context.HttpContext.RequestAborted) is null)
        {
            context.Fail("The user in this token no longer exists.");
        }
    }
}
