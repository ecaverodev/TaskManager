using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TaskManager.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName           = "Jwt";
    private const int HmacSha256KeySizeInBits = 256;
    public const int MinKeyLength             = HmacSha256KeySizeInBits / 8;

    public string Issuer { get; set; }     = string.Empty;
    public string Audience { get; set; }   = string.Empty;
    public string Key { get; set; }        = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));
}
