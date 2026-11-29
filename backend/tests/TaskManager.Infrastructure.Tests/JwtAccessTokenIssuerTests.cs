using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure.Tests;

public class JwtAccessTokenIssuerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static readonly JwtOptions JwtSettings = new()
    {
        Issuer        = "test-issuer",
        Audience      = "test-audience",
        Key           = "unit-test-signing-key-0123456789-abcdef",
        ExpiryMinutes = 30
    };

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static JwtAccessTokenIssuer CreateIssuer() => new(Options.Create(JwtSettings), new FixedTimeProvider());

    [Fact]
    public void IssueFor_ContainsUserClaimsAndExpiry_AndIsValidForConfiguredKey()
    {
        var user = User.Create("john@example.com", "John Doe", Now.UtcDateTime);

        var accessToken = CreateIssuer().IssueFor(user);

        accessToken.ExpiresAtUtc.Should().BeCloseTo(Now.UtcDateTime.AddMinutes(30), TimeSpan.FromSeconds(1));

        var tokenHandler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = tokenHandler.ValidateToken(accessToken.Value, new TokenValidationParameters
        {
            ValidIssuer      = JwtSettings.Issuer,
            ValidAudience    = JwtSettings.Audience,
            IssuerSigningKey = JwtSettings.CreateSigningKey(),
            ClockSkew        = TimeSpan.Zero
        }, out _);

        principal.FindFirst(JwtRegisteredClaimNames.Sub)!.Value.Should().Be(user.Id.ToString());
        principal.FindFirst(JwtRegisteredClaimNames.Email)!.Value.Should().Be("john@example.com");
    }

    [Fact]
    public void IssueFor_TokenIsRejectedWithDifferentKey()
    {
        var user       = User.Create("john@example.com", "John", Now.UtcDateTime);
        var tokenValue = CreateIssuer().IssueFor(user).Value;

        var validateWithOtherKey = () => new JwtSecurityTokenHandler().ValidateToken(tokenValue, new TokenValidationParameters
        {
            ValidIssuer      = JwtSettings.Issuer,
            ValidAudience    = JwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey("a-completely-different-key-0123456789"u8.ToArray())
        }, out _);

        validateWithOtherKey.Should().Throw<SecurityTokenException>();
    }
}
