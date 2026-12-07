using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class StructureHeadRow
{
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public int BedCapacity { get; set; }
}
public sealed class LifecycleRow
{
    public string StateCode { get; set; } = "";
    public DateTime EffectiveStartDate { get; set; }
    public DateTime? EffectiveEndDate { get; set; }
    public string? NoteText { get; set; }
    public string RecordedBySubject { get; set; } = "";
}
public sealed class PartyRow
{
    public string RoleCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string? RelationshipCode { get; set; }
    public decimal? OwnershipPercent { get; set; }
    public DateTime EffectiveStartDate { get; set; }
    public DateTime? EffectiveEndDate { get; set; }
    public bool IsConfidential { get; set; }
}
public sealed class SiteRow
{
    public string SiteName { get; set; } = "";
    public string SiteTypeCode { get; set; } = "";
    public int BedCount { get; set; }
    public decimal? DistanceToCampusKm { get; set; }
}
public sealed class TargetRow
{
    public Guid TargetId { get; set; }
    public string AcademicYearCode { get; set; } = "";
    public string MetricCode { get; set; } = "";
    public decimal TargetValue { get; set; }
    public string StatusCode { get; set; } = "";
    public string ProposedByName { get; set; } = "";
    public DateTime ProposedAtUtc { get; set; }
    public string? DecidedByName { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNote { get; set; }
    public long ProposerKey { get; set; }
}
public sealed class ContactRow
{
    public string ContactRoleCode { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string EmailAddress { get; set; } = "";
}
public sealed class DocumentRow
{
    public string DocumentTypeCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string ReferenceCode { get; set; } = "";
    public DateTime DocumentDate { get; set; }
    public DateTime? ValidToDate { get; set; }
}
public sealed record StructureRows(StructureHeadRow Head, IReadOnlyList<LifecycleRow> Lifecycle, IReadOnlyList<PartyRow> Parties, IReadOnlyList<SiteRow> Sites, IReadOnlyList<TargetRow> Targets,
    IReadOnlyList<ContactRow> Contacts, IReadOnlyList<DocumentRow> Documents);

public enum StructureResult { Ok, NotFound, Conflict, UnknownYear, SelfDecision }

/// <summary>Structure reads and writes for one property. Every statement joins <c>app.fnAllowedProperty</c>, so an out-of-scope property is "not found" and nothing about it is revealed.</summary>
public interface IPropertyStructureStore
{
    Task<StructureRows?> StructureAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<StructureResult> RecordLifecycleAsync(long userKey, DateTime now, Guid propertyId, string state, DateOnly date, string? note, string actorSubject, CancellationToken ct);
    Task<(StructureResult Result, Guid? Id)> ProposeTargetAsync(long userKey, DateTime now, Guid propertyId, string yearCode, string metricCode, decimal value, CancellationToken ct);
    Task<StructureResult> DecideTargetAsync(long userKey, DateTime now, Guid propertyId, Guid targetId, bool approve, string? note, CancellationToken ct);
}

public sealed class DapperPropertyStructureStore(IDbConnectionFactory db) : IPropertyStructureStore
{
    private const string InScope = "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId";

    public async Task<StructureRows?> StructureAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition($"""
            DECLARE @pk BIGINT = ({InScope});
            SELECT p.PropertyCode, p.PropertyName, p.TotalBedCapacity AS BedCapacity FROM dw.DimProperty p WHERE p.PropertyKey = @pk;
            SELECT StateCode, EffectiveStartDate, EffectiveEndDate, NoteText, RecordedBySubject FROM dw.PropertyLifecycleState WHERE PropertyKey = @pk ORDER BY EffectiveStartDate DESC, PropertyLifecycleStateKey DESC;
            SELECT N'MANAGER' AS RoleCode, o.OrganizationName AS Name, m.ManagementTypeCode AS RelationshipCode, CAST(NULL AS DECIMAL(9,6)) AS OwnershipPercent, m.EffectiveStartDate, m.EffectiveEndDate, CAST(0 AS BIT) AS IsConfidential
              FROM dw.BridgePropertyManagement m JOIN dw.DimOrganization o ON o.OrganizationKey = m.OrganizationKey WHERE m.PropertyKey = @pk
            UNION ALL
            SELECT N'LEGAL_ENTITY', le.LegalEntityName, b.RelationshipCode, b.OwnershipPercent, b.EffectiveStartDate, b.EffectiveEndDate, le.IsConfidential
              FROM dw.BridgePropertyOwnership b JOIN dw.DimLegalEntity le ON le.LegalEntityKey = b.LegalEntityKey WHERE b.PropertyKey = @pk
            UNION ALL
            SELECT N'UNIVERSITY_PARTNER', u.UniversityName, bc.RelationshipCode, NULL, bc.EffectiveStartDate, bc.EffectiveEndDate, CAST(0 AS BIT)
              FROM dw.BridgePropertyCampus bc JOIN dw.DimCampus ca ON ca.CampusKey = bc.CampusKey JOIN dw.DimUniversity u ON u.UniversityKey = ca.UniversityKey WHERE bc.PropertyKey = @pk
            ORDER BY RoleCode, EffectiveStartDate DESC;
            SELECT SiteName, SiteTypeCode, BedCount, DistanceToCampusKm FROM dw.PropertySite WHERE PropertyKey = @pk ORDER BY BedCount DESC, SiteName;
            SELECT t.PublicId AS TargetId, ay.AcademicYearCode, t.MetricCode, t.TargetValue, t.StatusCode, pr.DisplayName AS ProposedByName, t.ProposedAtUtc, dc.DisplayName AS DecidedByName, t.DecidedAtUtc, t.DecisionNote,
                   t.ProposedByUserKey AS ProposerKey
              FROM dw.PropertyAnnualTarget t JOIN dw.DimAcademicYear ay ON ay.AcademicYearKey = t.AcademicYearKey JOIN app.AppUser pr ON pr.AppUserKey = t.ProposedByUserKey
              LEFT JOIN app.AppUser dc ON dc.AppUserKey = t.DecidedByUserKey
              WHERE t.PropertyKey = @pk AND t.StatusCode IN (N'PROPOSED', N'APPROVED') ORDER BY ay.AcademicYearCode DESC, t.MetricCode;
            SELECT ContactRoleCode, ContactName, EmailAddress FROM dw.PropertyContact WHERE PropertyKey = @pk ORDER BY ContactRoleCode;
            SELECT DocumentTypeCode, Title, ReferenceCode, DocumentDate, ValidToDate FROM dw.PropertyDocument WHERE PropertyKey = @pk ORDER BY DocumentTypeCode, DocumentDate DESC;
            """, new { userKey, now, propertyId }, cancellationToken: ct));
        var head = await g.ReadSingleOrDefaultAsync<StructureHeadRow>();
        if (head is null) return null;
        return new StructureRows(head, (await g.ReadAsync<LifecycleRow>()).ToList(), (await g.ReadAsync<PartyRow>()).ToList(), (await g.ReadAsync<SiteRow>()).ToList(),
            (await g.ReadAsync<TargetRow>()).ToList(), (await g.ReadAsync<ContactRow>()).ToList(), (await g.ReadAsync<DocumentRow>()).ToList());
    }

    public async Task<StructureResult> RecordLifecycleAsync(long userKey, DateTime now, Guid propertyId, string state, DateOnly date, string? note, string actorSubject, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var pk = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(InScope, new { userKey, now, propertyId }, tx, cancellationToken: ct));
        if (pk is null) return StructureResult.NotFound;
        var open = await c.QuerySingleOrDefaultAsync<(long Key, string State, DateTime Start)?>(new CommandDefinition(
            "SELECT PropertyLifecycleStateKey AS [Key], StateCode AS [State], EffectiveStartDate AS [Start] FROM dw.PropertyLifecycleState WITH (UPDLOCK, HOLDLOCK) WHERE PropertyKey = @pk AND EffectiveEndDate IS NULL", new { pk }, tx, cancellationToken: ct));
        var dt = date.ToDateTime(TimeOnly.MinValue);
        if (open is { } o)
        {
            // The service has already checked these; the lock makes the check hold when two people change the same property at once.
            if (o.State == state || dt <= o.Start) return StructureResult.Conflict;
            await c.ExecuteAsync(new CommandDefinition("UPDATE dw.PropertyLifecycleState SET EffectiveEndDate = DATEADD(DAY, -1, @dt) WHERE PropertyLifecycleStateKey = @key", new { dt, key = o.Key }, tx, cancellationToken: ct));
        }
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO dw.PropertyLifecycleState(PropertyKey, StateCode, EffectiveStartDate, NoteText, RecordedBySubject, RecordedAtUtc) VALUES(@pk, @state, @dt, @note, @actorSubject, @now)",
            new { pk, state, dt, note, actorSubject, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return StructureResult.Ok;
    }

    public async Task<(StructureResult Result, Guid? Id)> ProposeTargetAsync(long userKey, DateTime now, Guid propertyId, string yearCode, string metricCode, decimal value, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var pk = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(InScope, new { userKey, now, propertyId }, tx, cancellationToken: ct));
        if (pk is null) return (StructureResult.NotFound, null);
        var yk = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT AcademicYearKey FROM dw.DimAcademicYear WHERE AcademicYearCode = @yearCode", new { yearCode }, tx, cancellationToken: ct));
        if (yk is null) return (StructureResult.UnknownYear, null);
        // A new proposal replaces one that is still waiting; an approved target stays in force until the new one is approved.
        await c.ExecuteAsync(new CommandDefinition("UPDATE dw.PropertyAnnualTarget SET StatusCode = N'SUPERSEDED' WHERE PropertyKey = @pk AND AcademicYearKey = @yk AND MetricCode = @metricCode AND StatusCode = N'PROPOSED'", new { pk, yk, metricCode }, tx, cancellationToken: ct));
        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO dw.PropertyAnnualTarget(PropertyKey, AcademicYearKey, MetricCode, TargetValue, ProposedByUserKey, ProposedAtUtc) OUTPUT inserted.PublicId INTO @out
            VALUES(@pk, @yk, @metricCode, @value, @userKey, @now);
            SELECT PublicId FROM @out;
            """, new { pk, yk, metricCode, value, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (StructureResult.Ok, id);
    }

    public async Task<StructureResult> DecideTargetAsync(long userKey, DateTime now, Guid propertyId, Guid targetId, bool approve, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var pk = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(InScope, new { userKey, now, propertyId }, tx, cancellationToken: ct));
        if (pk is null) return StructureResult.NotFound;
        var t = await c.QuerySingleOrDefaultAsync<(long Key, long Proposer, string Status, long Year, string Metric)?>(new CommandDefinition(
            "SELECT PropertyAnnualTargetKey AS [Key], ProposedByUserKey AS Proposer, StatusCode AS Status, AcademicYearKey AS [Year], MetricCode AS Metric FROM dw.PropertyAnnualTarget WITH (UPDLOCK) WHERE PublicId = @targetId AND PropertyKey = @pk",
            new { targetId, pk }, tx, cancellationToken: ct));
        if (t is null) return StructureResult.NotFound;
        if (t.Value.Status != "PROPOSED") return StructureResult.Conflict;
        if (!PropertyStructure.MayDecideTarget(userKey, t.Value.Proposer)) return StructureResult.SelfDecision;
        if (approve)
            await c.ExecuteAsync(new CommandDefinition("UPDATE dw.PropertyAnnualTarget SET StatusCode = N'SUPERSEDED' WHERE PropertyKey = @pk AND AcademicYearKey = @year AND MetricCode = @metric AND StatusCode = N'APPROVED'", new { pk, year = t.Value.Year, metric = t.Value.Metric }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("UPDATE dw.PropertyAnnualTarget SET StatusCode = @status, DecidedByUserKey = @userKey, DecidedAtUtc = @now, DecisionNote = @note WHERE PropertyAnnualTargetKey = @key",
            new { status = approve ? "APPROVED" : "REJECTED", userKey, now, note, key = t.Value.Key }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, TargetRoute, RelatedEntityPublicId, CreatedAtUtc)
            VALUES(@proposer, N'TARGET_DECISION', @title, LEFT(@summary, 500), N'/me', @targetId, @now)
            """, new { proposer = t.Value.Proposer, title = approve ? "Annual target approved" : "Annual target rejected", summary = $"{t.Value.Metric} target was {(approve ? "approved" : "rejected")}.", targetId, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return StructureResult.Ok;
    }
}
