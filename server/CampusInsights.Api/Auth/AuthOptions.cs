using System.ComponentModel.DataAnnotations;

namespace CampusInsights.Api.Auth;

/// <summary>Token settings. <c>SigningKey</c> is a secret: user-secrets or an environment variable, never a tracked file.</summary>
public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required, MinLength(1)] public string Issuer { get; set; } = "";
    [Required, MinLength(1)] public string Audience { get; set; } = "";
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters. Set it with: dotnet user-secrets set \"Jwt:SigningKey\" \"<random 48+ chars>\" --project server/CampusInsights.Api")]
    public string SigningKey { get; set; } = "";
    [Range(1, 1440)] public int AccessTokenMinutes { get; set; } = 15;
    /// <summary>How long a device may go unused before its session ends. Each refresh renews it, so this is an idle timeout, not a fixed lifetime.</summary>
    [Range(1, 365)] public int RefreshTokenDays { get; set; } = 14;
}

public sealed class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>Consecutive wrong passwords before the account locks for <see cref="LockoutMinutes"/>. Starting value, untuned.</summary>
    [Range(1, 100)] public int MaxFailedLogins { get; set; } = 5;
    [Range(1, 1440)] public int LockoutMinutes { get; set; } = 15;
    /// <summary>Sign-in attempts per minute per address, on top of the account lock. Starting value, untuned.</summary>
    [Range(1, 10000)] public int LoginAttemptsPerMinute { get; set; } = 10;
}
