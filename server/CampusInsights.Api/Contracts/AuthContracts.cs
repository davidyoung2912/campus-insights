namespace CampusInsights.Api.Contracts;

/// <summary>The identifier is the email address or the demo user name (for example <c>demo.analyst</c>).</summary>
public sealed record LoginRequest(string? Identifier, string? Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

/// <summary>AccessDomain says which product the account is for (RESIDENT is Campus Living; FAMILY, VENDOR, PROSPECT and CONNECT are Campus Family, Crew, Leasing and Connect; LEASING_STAFF is Campus Leasing's own staff), so a sign-in page can send someone to the right one.</summary>
public sealed record SessionUser(Guid UserId, string DisplayName, string Email, string[] Roles, string AccessDomain);

/// <summary>Both expiry times are UTC. When the client opts into the cookie (X-CI-Cookie header) the refresh token is in an httpOnly cookie and <c>RefreshToken</c> is empty.</summary>
public sealed record SessionResponse(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc, SessionUser User);
