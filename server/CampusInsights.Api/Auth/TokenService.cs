using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Auth;

public static class Claims
{
    public const string Subject = "sub";
    public const string Role = "role";
}

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    /// <summary>A short-lived access token carrying only the public user id (<c>sub</c>) and role codes. Scope grants are never in the token; they are read from the database on each request.</summary>
    AccessToken CreateAccessToken(UserRecord user, IReadOnlyCollection<string> roles);
    /// <summary>Random 256-bit refresh token, URL-safe base64.</summary>
    string NewRefreshToken();
    byte[] HashRefreshToken(string token);
}

public sealed class TokenService(IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    private readonly JwtOptions _o = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public static SymmetricSecurityKey KeyFor(JwtOptions o) => new(Encoding.UTF8.GetBytes(o.SigningKey));

    public AccessToken CreateAccessToken(UserRecord user, IReadOnlyCollection<string> roles)
    {
        var now = clock.UtcNow;
        var expires = now.AddMinutes(_o.AccessTokenMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _o.Issuer,
            Audience = _o.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                [Claims.Subject] = user.PublicId.ToString(),
                [Claims.Role] = roles.ToArray(),
            },
            SigningCredentials = new SigningCredentials(KeyFor(_o), SecurityAlgorithms.HmacSha256),
        };
        return new AccessToken(_handler.CreateToken(descriptor), expires);
    }

    public string NewRefreshToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public byte[] HashRefreshToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
