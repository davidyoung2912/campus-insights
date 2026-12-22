using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ResidentNoticeRow
{
    public long Key { get; set; }
    public Guid Id { get; set; }
    public long PropertyKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string Template { get; set; } = "";
    public string AudienceKind { get; set; } = "";
    public string? AudienceCode { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool FamilyCopy { get; set; }
    public string State { get; set; } = "";
    public long ByKey { get; set; }
    public string ByName { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public int? SentCount { get; set; }
    public Guid? IncidentId { get; set; }
}

public sealed record NewResidentNotice(Guid PropertyId, string Template, string AudienceKind, string? AudienceCode, string Title, string Body, bool FamilyCopy, Guid? IncidentId);

public interface IResidentNoticeStore
{
    Task<IReadOnlyList<ResidentNoticeRow>> ListAsync(long userKey, DateTime now, CancellationToken ct);
    Task<ResidentNoticeRow?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct);
    /// <summary>Open incidents at this person's properties, for linking a notice.</summary>
    Task<IReadOnlyList<IncidentPlace>> IncidentsAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Null when the property (or the incident at it) is not in the person's scope.</summary>
    Task<Guid?> CreateAsync(long userKey, DateTime now, NewResidentNotice notice, CancellationToken ct);
    /// <summary>False when it was already decided or the decider wrote it.</summary>
    Task<bool> DecideAsync(long userKey, DateTime now, long key, string state, CancellationToken ct);
    Task PublishedAsync(long key, int sentCount, DateTime now, CancellationToken ct);
    Task WithdrawAsync(long key, CancellationToken ct);
}

public sealed class DapperResidentNoticeStore(IDbConnectionFactory db, ICommHub hub) : IResidentNoticeStore
{
    private const string Select = """
        SELECT n.ResidentNoticeKey AS [Key], n.PublicId AS Id, n.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, n.TemplateCode AS Template, n.AudienceKind, n.AudienceCode,
          n.TitleText AS Title, n.BodyText AS Body, n.FamilyCopy, n.StateCode AS State, n.ByUserKey AS ByKey, u.DisplayName AS ByName, n.CreatedAtUtc, n.SentCount, i.PublicId AS IncidentId
        FROM app.ResidentNotice n
        JOIN dw.DimProperty p ON p.PropertyKey = n.PropertyKey
        JOIN app.fnAllowedProperty(@userKey, @now) ap ON ap.PropertyKey = n.PropertyKey
        JOIN app.AppUser u ON u.AppUserKey = n.ByUserKey
        LEFT JOIN app.Incident i ON i.IncidentKey = n.IncidentKey
        """;

    public async Task<IReadOnlyList<ResidentNoticeRow>> ListAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ResidentNoticeRow>(new CommandDefinition(
            $"SELECT TOP (50) * FROM ({Select}) q ORDER BY CASE q.State WHEN N'PENDING' THEN 0 ELSE 1 END, q.CreatedAtUtc DESC", new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<ResidentNoticeRow?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ResidentNoticeRow>(new CommandDefinition($"{Select} WHERE n.PublicId = @id", new { userKey, now, id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<IncidentPlace>> IncidentsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<IncidentPlace>(new CommandDefinition("""
            SELECT i.PublicId AS Id, i.Title AS Name FROM app.Incident i WHERE i.StateCode = N'OPEN'
              AND EXISTS(SELECT 1 FROM app.IncidentProperty ip JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = ip.PropertyKey WHERE ip.IncidentKey = i.IncidentKey)
            ORDER BY i.DeclaredAtUtc DESC
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<Guid?> CreateAsync(long userKey, DateTime now, NewResidentNotice n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var made = await c.QuerySingleOrDefaultAsync<(Guid Id, long PropertyKey)?>(new CommandDefinition("""
            INSERT app.ResidentNotice(PropertyKey, IncidentKey, TemplateCode, AudienceKind, AudienceCode, TitleText, BodyText, FamilyCopy, StateCode, ByUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId, inserted.PropertyKey
            SELECT p.PropertyKey, i.IncidentKey, @Template, @AudienceKind, @AudienceCode, @Title, @Body, @FamilyCopy, N'PENDING', @userKey, @now
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) ap ON ap.PropertyKey = p.PropertyKey
            LEFT JOIN app.Incident i ON i.PublicId = @IncidentId AND i.StateCode = N'OPEN' AND EXISTS(SELECT 1 FROM app.IncidentProperty ip WHERE ip.IncidentKey = i.IncidentKey AND ip.PropertyKey = p.PropertyKey)
            WHERE p.PublicId = @PropertyId AND (@IncidentId IS NULL OR i.IncidentKey IS NOT NULL)
            """, new { userKey, now, n.PropertyId, n.Template, n.AudienceKind, n.AudienceCode, n.Title, n.Body, n.FamilyCopy, n.IncidentId }, tx, cancellationToken: ct));
        if (made is not { } row) return null;
        var approvers = (await c.QueryAsync<(long Key, string Domain)>(new CommandDefinition("""
            SELECT u.AppUserKey, u.AccessDomainCode FROM app.fnDutyCandidates(@PropertyKey, N'COMMUNITY', @now) d JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey WHERE d.AppUserKey <> @userKey
            """, new { row.PropertyKey, now, userKey }, tx, cancellationToken: ct))).ToList();
        foreach (var group in approvers.GroupBy(a => a.Domain))
            await hub.PublishAsync(c, tx, new CommMessage("RESIDENT_NOTICE_APPROVAL", group.Select(a => a.Key).Distinct().ToList(), "A resident notice is waiting for approval", n.Title, now)
            {
                SubjectId = row.Id, PropertyKey = row.PropertyKey, ActorUserKey = userKey, Route = group.Key == AccessRules.LivingStaff ? "/living/team/notices" : "/work/notices",
            }, ct);
        await tx.CommitAsync(ct);
        return row.Id;
    }

    public async Task<bool> DecideAsync(long userKey, DateTime now, long key, string state, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.ResidentNotice SET StateCode = @state, DecidedByUserKey = @userKey, DecidedAtUtc = @now WHERE ResidentNoticeKey = @key AND StateCode = N'PENDING' AND ByUserKey <> @userKey",
            new { userKey, now, key, state }, cancellationToken: ct)) == 1;
    }

    public async Task PublishedAsync(long key, int sentCount, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ResidentNotice SET SentCount = @sentCount WHERE ResidentNoticeKey = @key;
            INSERT app.FamilyPropertyNotice(PropertyKey, KindCode, Title, Body, PostedUtc, EndsUtc)
            SELECT PropertyKey, CASE TemplateCode WHEN N'INCIDENT' THEN N'EMERGENCY' ELSE N'SERVICE' END, TitleText, BodyText, @now, NULL
            FROM app.ResidentNotice WHERE ResidentNoticeKey = @key AND FamilyCopy = 1;
            """, new { key, sentCount, now }, cancellationToken: ct));
    }

    public async Task WithdrawAsync(long key, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ResidentNotice SET StateCode = N'WITHDRAWN' WHERE ResidentNoticeKey = @key AND StateCode = N'PENDING'", new { key }, cancellationToken: ct));
    }
}
