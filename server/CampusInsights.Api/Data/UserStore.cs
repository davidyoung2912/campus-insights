using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>
/// A user row as the data-access layer sees it. <c>Id</c> is the internal BIGINT key: it stays inside Data and Auth and is never serialized, put in a token,
/// logged or returned (ADR-002). Everything outside this layer uses <c>PublicId</c>.
/// </summary>
public sealed class UserRecord
{
    public long Id { get; set; }
    public Guid PublicId { get; set; }
    public string ExternalSubject { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string EmailAddress { get; set; } = "";
    public string UserStatusCode { get; set; } = "";
    public string? PasswordHash { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntilUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public DateTime? SessionsValidFromUtc { get; set; }
    /// <summary>EMPLOYEE, INVESTOR, UNIVERSITY_PARTNER, PLATFORM_ADMIN or RESIDENT (see <c>AccessRules</c>).</summary>
    public string AccessDomainCode { get; set; } = "EMPLOYEE";
}

public interface IUserStore
{
    Task<UserRecord?> FindByIdentifierAsync(string identifier, CancellationToken ct);
    Task<UserRecord?> FindByPublicIdAsync(Guid publicId, CancellationToken ct);
    Task<UserRecord?> FindByIdAsync(long id, CancellationToken ct);
    /// <summary>Active role codes at <paramref name="now"/>.</summary>
    Task<string[]> RolesAsync(long userId, DateTime now, CancellationToken ct);
    /// <summary>Counts a failed password. At <paramref name="maxFailures"/> the account locks until <paramref name="lockedUntilUtc"/> and the count restarts.</summary>
    Task RecordLoginFailureAsync(long userId, int maxFailures, DateTime lockedUntilUtc, CancellationToken ct);
    Task RecordLoginSuccessAsync(long userId, DateTime now, CancellationToken ct);
}

public sealed class DapperUserStore(IDbConnectionFactory db) : IUserStore
{
    private const string Columns = """
        u.AppUserKey AS Id, u.PublicId, u.ExternalSubject, u.DisplayName, u.EmailAddress, u.UserStatusCode, u.PasswordHash,
        u.FailedLoginCount, u.LockedUntilUtc, u.LastLoginAtUtc, u.SessionsValidFromUtc, u.AccessDomainCode
        """;

    public async Task<UserRecord?> FindByIdentifierAsync(string identifier, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<UserRecord>(new CommandDefinition(
            $"SELECT {Columns} FROM app.AppUser u WHERE u.EmailAddress = @identifier OR u.ExternalSubject = @identifier",
            new { identifier }, cancellationToken: ct));
    }

    public async Task<UserRecord?> FindByPublicIdAsync(Guid publicId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<UserRecord>(new CommandDefinition(
            $"SELECT {Columns} FROM app.AppUser u WHERE u.PublicId = @publicId", new { publicId }, cancellationToken: ct));
    }

    public async Task<UserRecord?> FindByIdAsync(long id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<UserRecord>(new CommandDefinition(
            $"SELECT {Columns} FROM app.AppUser u WHERE u.AppUserKey = @id", new { id }, cancellationToken: ct));
    }

    public async Task<string[]> RolesAsync(long userId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<string>(new CommandDefinition("""
            SELECT r.RoleCode
            FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE ur.AppUserKey = @userId AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            ORDER BY r.RoleCode
            """, new { userId, now }, cancellationToken: ct));
        return rows.ToArray();
    }

    public async Task RecordLoginFailureAsync(long userId, int maxFailures, DateTime lockedUntilUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // In an UPDATE every right-hand side sees the row as it was, so the count test and the new count agree.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.AppUser
            SET LockedUntilUtc = CASE WHEN FailedLoginCount + 1 >= @maxFailures THEN @lockedUntilUtc ELSE LockedUntilUtc END,
                FailedLoginCount = CASE WHEN FailedLoginCount + 1 >= @maxFailures THEN 0 ELSE FailedLoginCount + 1 END
            WHERE AppUserKey = @userId
            """, new { userId, maxFailures, lockedUntilUtc }, cancellationToken: ct));
    }

    public async Task RecordLoginSuccessAsync(long userId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.AppUser SET FailedLoginCount = 0, LockedUntilUtc = NULL, LastLoginAtUtc = @now WHERE AppUserKey = @userId",
            new { userId, now }, cancellationToken: ct));
    }
}
