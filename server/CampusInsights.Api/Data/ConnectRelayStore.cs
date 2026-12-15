using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ConnectLinkRow
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Status { get; set; } = "";
    public long CreatedByKey { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

public sealed class ConnectNoticeRow
{
    public Guid Id { get; set; }
    public string Category { get; set; } = "";
    public string Note { get; set; } = "";
    public string Source { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime IssuedAtUtc { get; set; }
    public DateTime RelayedAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
}

public sealed class ConnectRelayBundle
{
    public List<ConnectLinkRow> Links { get; } = [];
    public List<ConnectNoticeRow> Notices { get; } = [];
}

/// <summary>An agreement at the person's own property with its approved links and active notices. The service decides, from the agreement's state and entitlements, whether any of it is shown.</summary>
public sealed record ConnectPropertyRelayRows(ConnectAgreementRow Agreement, ConnectRelayBundle Bundle);

/// <summary>Where a resident or family member lives: the property's name and, for family, the relationship kind. Keys stay in this layer.</summary>
public sealed record ConnectOwnPlace(string? PropertyName, string? RelationshipCode, IReadOnlyList<ConnectPropertyRelayRows> Agreements);

public interface IConnectRelayStore
{
    /// <summary>For a resident: the agreements at the property they live at, found through app.fnResidentSelf. None when the person has no resident profile.</summary>
    Task<ConnectOwnPlace?> ForResidentAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>For a family member: the same, found through their own family relationship in force (the one named, or the oldest). None when there is none.</summary>
    Task<ConnectOwnPlace?> ForFamilyAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>The links and relayed notices of each named agreement, any status. The caller has already checked the agreements are in the staff user's scope.</summary>
    Task<IReadOnlyDictionary<Guid, ConnectRelayBundle>> LoadAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct);
    /// <summary>Adds a link waiting for approval in the staff user's scope. NotFound outside scope; Conflict when the same address is already on the agreement and not withdrawn.</summary>
    Task<PartnerResult> AddLinkAsync(long userKey, DateTime now, Guid agreementId, string kind, string title, string url, CancellationToken ct);
    /// <summary>Approves a waiting link (SelfDecision when the approver added it, Conflict when it is not waiting) or withdraws an approved or waiting one (Conflict when already withdrawn).</summary>
    Task<PartnerResult> DecideLinkAsync(long userKey, DateTime now, Guid linkId, bool approve, CancellationToken ct);
    Task<PartnerResult> AddNoticeAsync(long userKey, DateTime now, Guid agreementId, string category, string source, string note, DateTime issuedUtc, DateTime? endsUtc, CancellationToken ct);
    /// <summary>Clears an active notice in the staff user's scope. Conflict when it is already cleared.</summary>
    Task<PartnerResult> ClearNoticeAsync(long userKey, DateTime now, Guid noticeId, CancellationToken ct);
}

/// <summary>
/// Connect links and relayed notices (CON5). Reads for residents and family go through the person's own property only. Staff writes resolve the agreement through
/// <c>app.fnAllowedAgreement</c> and re-check the row's state under a lock, so an agreement outside their grants is simply not found.
/// </summary>
public sealed class DapperConnectRelayStore(IDbConnectionFactory db) : IConnectRelayStore
{
    private const string InScope = "EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)";

    public async Task<ConnectOwnPlace?> ForResidentAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var self = await c.QuerySingleOrDefaultAsync<(long PropertyKey, string? Name)?>(new CommandDefinition(
            "SELECT s.PropertyKey, p.PropertyName FROM app.fnResidentSelf(@userKey) s LEFT JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey", new { userKey }, cancellationToken: ct));
        return self is { } s ? new ConnectOwnPlace(s.Name, null, await AtPropertyAsync(c, s.PropertyKey, ct)) : null;
    }

    public async Task<ConnectOwnPlace?> ForFamilyAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<(long? PropertyKey, string? Name, string Code)?>(new CommandDefinition("""
            SELECT TOP (1) ra.PropertyKey, p.PropertyName, r.RelationshipCode
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is not { } x) return null;
        return new ConnectOwnPlace(x.Name, x.Code, x.PropertyKey is { } k ? await AtPropertyAsync(c, k, ct) : []);
    }

    private static async Task<IReadOnlyList<ConnectPropertyRelayRows>> AtPropertyAsync(System.Data.Common.DbConnection c, long propertyKey, CancellationToken ct)
    {
        var agreements = await DapperConnectStore.ReadAsync(c, null, null, DateTime.UtcNow, ct, propertyKey);
        if (agreements.Count == 0) return [];
        var bundles = await ReadBundlesAsync(c, agreements.Select(a => a.PublicId).ToArray(), ct);
        return agreements.Select(a => new ConnectPropertyRelayRows(a, bundles[a.PublicId])).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, ConnectRelayBundle>> LoadAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct)
    {
        var ids = agreementIds.Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, ConnectRelayBundle>();
        await using var c = await db.OpenAsync(ct);
        return await ReadBundlesAsync(c, ids, ct);
    }

    private static async Task<Dictionary<Guid, ConnectRelayBundle>> ReadBundlesAsync(System.Data.Common.DbConnection c, Guid[] ids, CancellationToken ct)
    {
        var result = ids.ToDictionary(id => id, _ => new ConnectRelayBundle());
        foreach (var l in await c.QueryAsync<(Guid Agreement, Guid Id, string Kind, string Title, string Url, string Status, long By, DateTime Created, DateTime? Approved)>(new CommandDefinition("""
                     SELECT ca.PublicId, l.PublicId, l.KindCode, l.Title, l.LinkUrl, l.StatusCode, l.CreatedByUserKey, l.CreatedAtUtc, l.ApprovedAtUtc
                     FROM app.ConnectLink l JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = l.ConnectAgreementKey
                     WHERE ca.PublicId IN @ids ORDER BY l.KindCode, l.Title, l.ConnectLinkKey
                     """, new { ids }, cancellationToken: ct)))
            result[l.Agreement].Links.Add(new ConnectLinkRow { Id = l.Id, Kind = l.Kind, Title = l.Title, Url = l.Url, Status = l.Status, CreatedByKey = l.By, CreatedAtUtc = l.Created, ApprovedAtUtc = l.Approved });
        foreach (var n in await c.QueryAsync<(Guid Agreement, Guid Id, string Category, string Note, string Source, string Status, DateTime Issued, DateTime Relayed, DateTime? Ends)>(new CommandDefinition("""
                     SELECT ca.PublicId, n.PublicId, n.CategoryCode, n.NoteText, n.SourceCode, n.StatusCode, n.IssuedAtUtc, n.RelayedAtUtc, n.EndsAtUtc
                     FROM app.ConnectEmergencyNotice n JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = n.ConnectAgreementKey
                     WHERE ca.PublicId IN @ids ORDER BY n.IssuedAtUtc DESC, n.ConnectEmergencyNoticeKey DESC
                     """, new { ids }, cancellationToken: ct)))
            result[n.Agreement].Notices.Add(new ConnectNoticeRow { Id = n.Id, Category = n.Category, Note = n.Note, Source = n.Source, Status = n.Status, IssuedAtUtc = n.Issued, RelayedAtUtc = n.Relayed, EndsAtUtc = n.Ends });
        return result;
    }

    public async Task<PartnerResult> AddLinkAsync(long userKey, DateTime now, Guid agreementId, string kind, string title, string url, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // The agreement row is locked so two people adding the same address cannot both pass the duplicate check.
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            $"SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca WITH (UPDLOCK) WHERE ca.PublicId = @agreementId AND {InScope}", new { agreementId, userKey, now }, tx, cancellationToken: ct));
        if (key is not { } k) return PartnerResult.NotFound;
        var same = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.ConnectLink WHERE ConnectAgreementKey = @k AND LinkUrl = @url AND StatusCode <> N'WITHDRAWN'", new { k, url }, tx, cancellationToken: ct));
        if (same > 0) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectLink(ConnectAgreementKey, KindCode, Title, LinkUrl, StatusCode, CreatedByUserKey, CreatedAtUtc) VALUES(@k, @kind, @title, @url, N'DRAFT', @userKey, @now)
            """, new { k, kind, title, url, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> DecideLinkAsync(long userKey, DateTime now, Guid linkId, bool approve, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var l = await c.QuerySingleOrDefaultAsync<(long Key, string Status, long By)?>(new CommandDefinition($"""
            SELECT l.ConnectLinkKey AS [Key], l.StatusCode AS [Status], l.CreatedByUserKey AS [By]
            FROM app.ConnectLink l WITH (UPDLOCK) JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = l.ConnectAgreementKey
            WHERE l.PublicId = @linkId AND {InScope}
            """, new { linkId, userKey, now }, tx, cancellationToken: ct));
        if (l is not { } row) return PartnerResult.NotFound;
        if (approve)
        {
            if (row.Status != ConnectRelayRules.Draft) return PartnerResult.Conflict;
            if (row.By == userKey) return PartnerResult.SelfDecision;
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.ConnectLink SET StatusCode = N'APPROVED', ApprovedByUserKey = @userKey, ApprovedAtUtc = @now WHERE ConnectLinkKey = @key", new { userKey, now, key = row.Key }, tx, cancellationToken: ct));
        }
        else
        {
            if (row.Status == ConnectRelayRules.Withdrawn) return PartnerResult.Conflict;
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.ConnectLink SET StatusCode = N'WITHDRAWN', WithdrawnAtUtc = @now WHERE ConnectLinkKey = @key", new { now, key = row.Key }, tx, cancellationToken: ct));
        }
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> AddNoticeAsync(long userKey, DateTime now, Guid agreementId, string category, string source, string note, DateTime issuedUtc, DateTime? endsUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            $"SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca WHERE ca.PublicId = @agreementId AND {InScope}", new { agreementId, userKey, now }, cancellationToken: ct));
        if (key is not { } k) return PartnerResult.NotFound;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectEmergencyNotice(ConnectAgreementKey, CategoryCode, SourceCode, NoteText, IssuedAtUtc, RelayedAtUtc, EndsAtUtc, StatusCode, RelayedByUserKey)
            VALUES(@k, @category, @source, @note, @issuedUtc, @now, @endsUtc, N'ACTIVE', @userKey)
            """, new { k, category, source, note, issuedUtc, endsUtc, userKey, now }, cancellationToken: ct));
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> ClearNoticeAsync(long userKey, DateTime now, Guid noticeId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var n = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition($"""
            SELECT n.ConnectEmergencyNoticeKey AS [Key], n.StatusCode AS [Status]
            FROM app.ConnectEmergencyNotice n WITH (UPDLOCK) JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = n.ConnectAgreementKey
            WHERE n.PublicId = @noticeId AND {InScope}
            """, new { noticeId, userKey, now }, tx, cancellationToken: ct));
        if (n is not { } row) return PartnerResult.NotFound;
        if (row.Status != ConnectRelayRules.NoticeActive) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ConnectEmergencyNotice SET StatusCode = N'CLEARED', ClearedAtUtc = @now, ClearedByUserKey = @userKey WHERE ConnectEmergencyNoticeKey = @key", new { now, userKey, key = row.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }
}
