using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Auth;

public interface IAuthService
{
    Task<SessionResponse> LoginAsync(LoginRequest request, string? deviceLabel, CancellationToken ct);
    Task<SessionResponse> RefreshAsync(string? refreshToken, string? deviceLabel, CancellationToken ct);
    /// <summary>Ends the session the refresh token belongs to, only if it belongs to <paramref name="userPublicId"/>.</summary>
    Task LogoutAsync(Guid userPublicId, string? refreshToken, CancellationToken ct);
}

public sealed class AuthService(
    IUserStore users,
    IRefreshTokenStore refreshTokens,
    IPasswordHasher hasher,
    ITokenService tokens,
    IClock clock,
    IOptions<JwtOptions> jwt,
    IOptions<AuthOptions> auth,
    IAuditLog audit) : IAuthService
{
    // Verified against when no real hash applies, so an unknown account costs the same time as a wrong password.
    private static readonly string DummyHash = new Pbkdf2PasswordHasher().Hash("not-a-real-password");

    public static ApiException BadCredentials() => ApiException.Unauthenticated("The email address, user name or password is not right.");
    public static ApiException BadRefreshToken() => ApiException.Unauthenticated("Your session has ended. Sign in again.");

    public async Task<SessionResponse> LoginAsync(LoginRequest request, string? deviceLabel, CancellationToken ct)
    {
        var identifier = request.Identifier?.Trim();
        if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(request.Password) || identifier.Length > 254 || request.Password.Length > 200)
            throw ApiException.Invalid("Enter your email address or user name and your password.");

        var now = clock.UtcNow;
        var user = await users.FindByIdentifierAsync(identifier, ct);
        var verified = hasher.Verify(request.Password, user?.PasswordHash ?? DummyHash);
        // Every failure looks the same from outside: unknown account, no password, disabled, locked, wrong password. The audit row says which.
        if (user is null || user.PasswordHash is null || user.UserStatusCode == UserStatuses.Disabled)
        {
            await audit.WriteAsync(user?.ExternalSubject ?? "anonymous", "auth.login", "Session", user?.PublicId, AuditOutcome.Failure,
                new { reason = user is null ? "unknownAccount" : "unusableAccount", attempt = Fingerprint(identifier) }, ct);
            throw BadCredentials();
        }
        if (user.LockedUntilUtc is { } until && until > now)
        {
            await audit.WriteAsync(user.ExternalSubject, "auth.login", "Session", user.PublicId, AuditOutcome.Denied, new { reason = "locked" }, ct);
            throw BadCredentials();
        }
        if (!verified)
        {
            var o = auth.Value;
            await users.RecordLoginFailureAsync(user.Id, o.MaxFailedLogins, now.AddMinutes(o.LockoutMinutes), ct);
            var locksNow = user.FailedLoginCount + 1 >= o.MaxFailedLogins;
            await audit.WriteAsync(user.ExternalSubject, "auth.login", "Session", user.PublicId, AuditOutcome.Failure, new { reason = "wrongPassword", lockedNow = locksNow }, ct);
            throw BadCredentials();
        }

        await users.RecordLoginSuccessAsync(user.Id, now, ct);
        await audit.WriteAsync(user.ExternalSubject, "auth.login", "Session", user.PublicId, AuditOutcome.Success, null, ct);
        return await IssueAsync(user, Guid.NewGuid(), deviceLabel, ct);
    }

    public async Task<SessionResponse> RefreshAsync(string? refreshToken, string? deviceLabel, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(refreshToken) || refreshToken.Length > 200) throw ApiException.Invalid("A refresh token is required.");

        var now = clock.UtcNow;
        var record = await refreshTokens.FindByHashAsync(tokens.HashRefreshToken(refreshToken), ct) ?? throw BadRefreshToken();
        var user = await users.FindByIdAsync(record.UserId, ct);
        // Ended on purpose (signed out): nothing was copied, so just say it ended.
        if (record.RevokedAtUtc is not null && record.UsedAtUtc is null) throw BadRefreshToken();
        // A spent or revoked token coming back means it was copied: end the whole family, the thief's and the owner's.
        if (record.UsedAtUtc is not null || record.RevokedAtUtc is not null)
        {
            await refreshTokens.RevokeFamilyAsync(record.UserId, record.FamilyPublicId, now, ct);
            await audit.WriteAsync(user?.ExternalSubject ?? "unknown", "auth.refresh.reuse", "Session", user?.PublicId, AuditOutcome.Denied, new { reason = "spentTokenReturned" }, ct);
            throw BadRefreshToken();
        }
        if (record.ExpiresAtUtc <= now || user is null || user.UserStatusCode != UserStatuses.Active) throw BadRefreshToken();
        // Atomic: of two concurrent refreshes with the same token, only one wins; the other is treated as reuse.
        if (!await refreshTokens.TryMarkUsedAsync(record.Id, now, ct))
        {
            await refreshTokens.RevokeFamilyAsync(record.UserId, record.FamilyPublicId, now, ct);
            throw BadRefreshToken();
        }
        return await IssueAsync(user, record.FamilyPublicId, deviceLabel, ct);
    }

    public async Task LogoutAsync(Guid userPublicId, string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;
        var record = await refreshTokens.FindByHashAsync(tokens.HashRefreshToken(refreshToken), ct);
        if (record is null) return;
        var user = await users.FindByIdAsync(record.UserId, ct);
        // Someone else's token is ignored, not revoked: signing out must not be a way to end another person's session.
        if (user is null || user.PublicId != userPublicId) return;
        await refreshTokens.RevokeFamilyAsync(record.UserId, record.FamilyPublicId, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "auth.logout", "Session", user.PublicId, AuditOutcome.Success, null, ct);
    }

    private async Task<SessionResponse> IssueAsync(UserRecord user, Guid familyId, string? deviceLabel, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var roles = await users.RolesAsync(user.Id, now, ct);
        var access = tokens.CreateAccessToken(user, roles);
        var refresh = tokens.NewRefreshToken();
        var refreshExpires = now.AddDays(jwt.Value.RefreshTokenDays);
        await refreshTokens.AddAsync(user.Id, familyId, tokens.HashRefreshToken(refresh), now, refreshExpires, Truncate(deviceLabel, 120), ct);
        return new SessionResponse(access.Token, access.ExpiresAtUtc, refresh, refreshExpires, new SessionUser(user.PublicId, user.DisplayName, user.EmailAddress, roles, user.AccessDomainCode));
    }

    private static string? Truncate(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];

    /// <summary>A short non-reversible tag so repeated attempts can be correlated without storing what was typed (it may be a mistyped password).</summary>
    private static string Fingerprint(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..12];
}
