namespace CampusInsights.Api.Contracts;

/// <summary>The identifier is the email address or the demo user name (for example <c>demo.analyst</c>).</summary>
public sealed record LoginRequest(string? Identifier, string? Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record SessionUser(Guid UserId, string DisplayName, string Email, string[] Roles);

/// <summary>Both expiry times are UTC. When the client opts into the cookie (X-CI-Cookie header) the refresh token is in an httpOnly cookie and <c>RefreshToken</c> is empty.</summary>
public sealed record SessionResponse(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc, SessionUser User);
