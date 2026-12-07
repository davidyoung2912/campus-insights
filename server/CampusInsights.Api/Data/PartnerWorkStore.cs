using Dapper;

namespace CampusInsights.Api.Data;

public sealed class PackRowDb
{
    public Guid PackId { get; set; } public Guid AgreementId { get; set; } public string AgreementVersion { get; set; } = "";
    public DateTime PeriodFrom { get; set; } public DateTime PeriodTo { get; set; }
    public int DueInPeriod { get; set; } public int CompletedInPeriod { get; set; } public int OpenCount { get; set; } public int OverdueCount { get; set; } public int EvidenceIncompleteCount { get; set; } public int OpenIssueCount { get; set; }
    public string StatusCode { get; set; } = ""; public string GeneratedByName { get; set; } = ""; public DateTime GeneratedAtUtc { get; set; } public string? ApprovedByName { get; set; } public DateTime? ApprovedAtUtc { get; set; }
    public long GeneratorKey { get; set; }
}
public sealed class IssueRowDb
{
    public Guid IssueId { get; set; } public Guid AgreementId { get; set; } public string Title { get; set; } = ""; public string SeverityCode { get; set; } = ""; public string StatusCode { get; set; } = "";
    public string RaisedByName { get; set; } = ""; public DateTime RaisedAtUtc { get; set; } public DateTime? DueDate { get; set; } public DateTime? ResolvedAtUtc { get; set; } public string? ResolutionNote { get; set; }
}
public sealed class CommitmentRowDb
{
    public string CommitmentCode { get; set; } = ""; public string Description { get; set; } = ""; public decimal CommittedAmount { get; set; } public decimal DeliveredAmount { get; set; }
    public string CurrencyCode { get; set; } = ""; public DateTime DueDate { get; set; }
}
public sealed record PackSnapshot(DateOnly From, DateOnly To, string Version, int Due, int Completed, int Open, int Overdue, int EvidenceIncomplete);
public enum PartnerResult { Ok, NotFound, Conflict, SelfDecision }

/// <summary>Partner packs, issues and commitments. Every call resolves the agreement through <c>app.fnAllowedAgreement</c>, so an agreement outside the caller's grants is simply not found.</summary>
public interface IPartnerWorkStore
{
    Task<IReadOnlyList<PackRowDb>?> PacksAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct);
    Task<Guid?> CreatePackAsync(long userKey, DateTime now, Guid agreementId, PackSnapshot s, CancellationToken ct);
    Task<PartnerResult> ApprovePackAsync(long userKey, DateTime now, Guid packId, CancellationToken ct);
    Task<IReadOnlyList<IssueRowDb>?> IssuesAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct);
    Task<Guid?> CreateIssueAsync(long userKey, DateTime now, Guid agreementId, string title, string severity, DateOnly? due, CancellationToken ct);
    Task<PartnerResult> ResolveIssueAsync(long userKey, DateTime now, Guid issueId, string? note, CancellationToken ct);
    Task<IReadOnlyList<CommitmentRowDb>?> CommitmentsAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct);
}

public sealed class DapperPartnerWorkStore(IDbConnectionFactory db) : IPartnerWorkStore
{
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);
    private const string Scoped = "app.fnAllowedAgreement(@userKey, @now) aa JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = aa.PartnershipAgreementKey";

    private async Task<long?> AgreementKeyAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction? tx, long userKey, DateTime now, Guid agreementId, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT a.PartnershipAgreementKey FROM {Scoped} WHERE a.PublicId = @agreementId", new { userKey, now, agreementId }, tx, cancellationToken: ct));

    public async Task<IReadOnlyList<PackRowDb>?> PacksAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await AgreementKeyAsync(c, null, userKey, now, agreementId, ct) is null) return null;
        var rows = (await c.QueryAsync<PackRowDb>(new CommandDefinition("""
            SELECT k.PublicId AS PackId, a.PublicId AS AgreementId, k.AgreementVersion, k.PeriodFromDate AS PeriodFrom, k.PeriodToDate AS PeriodTo, k.DueInPeriod, k.CompletedInPeriod, k.OpenCount, k.OverdueCount,
                   k.EvidenceIncompleteCount, k.OpenIssueCount, k.StatusCode, g.DisplayName AS GeneratedByName, k.GeneratedAtUtc, ap.DisplayName AS ApprovedByName, k.ApprovedAtUtc, k.GeneratedByUserKey AS GeneratorKey
            FROM app.PartnerPack k JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = k.PartnershipAgreementKey
            JOIN app.AppUser g ON g.AppUserKey = k.GeneratedByUserKey LEFT JOIN app.AppUser ap ON ap.AppUserKey = k.ApprovedByUserKey
            WHERE a.PublicId = @agreementId ORDER BY k.GeneratedAtUtc DESC, k.PartnerPackKey DESC
            """, new { agreementId }, cancellationToken: ct))).ToList();
        foreach (var r in rows) { r.GeneratedAtUtc = Utc(r.GeneratedAtUtc); if (r.ApprovedAtUtc is { } t) r.ApprovedAtUtc = Utc(t); }
        return rows;
    }

    public async Task<Guid?> CreatePackAsync(long userKey, DateTime now, Guid agreementId, PackSnapshot s, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await AgreementKeyAsync(c, tx, userKey, now, agreementId, ct) is not { } key) return null;
        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.PartnerPack(PartnershipAgreementKey, PeriodFromDate, PeriodToDate, AgreementVersion, DueInPeriod, CompletedInPeriod, OpenCount, OverdueCount, EvidenceIncompleteCount, OpenIssueCount, GeneratedByUserKey, GeneratedAtUtc)
            OUTPUT inserted.PublicId INTO @out
            SELECT @key, @from, @to, @version, @due, @completed, @open, @overdue, @evidence, (SELECT COUNT(*) FROM app.PartnerIssue WHERE PartnershipAgreementKey = @key AND StatusCode = N'OPEN'), @userKey, @now;
            SELECT PublicId FROM @out;
            """, new { key, from = s.From.ToDateTime(TimeOnly.MinValue), to = s.To.ToDateTime(TimeOnly.MinValue), version = s.Version, due = s.Due, completed = s.Completed, open = s.Open, overdue = s.Overdue, evidence = s.EvidenceIncomplete, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<PartnerResult> ApprovePackAsync(long userKey, DateTime now, Guid packId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var p = await c.QuerySingleOrDefaultAsync<(long Key, long Generator, string Status)?>(new CommandDefinition($"""
            SELECT k.PartnerPackKey AS [Key], k.GeneratedByUserKey AS Generator, k.StatusCode AS [Status] FROM app.PartnerPack k WITH (UPDLOCK)
            JOIN {Scoped} ON a.PartnershipAgreementKey = k.PartnershipAgreementKey WHERE k.PublicId = @packId
            """, new { userKey, now, packId }, tx, cancellationToken: ct));
        if (p is null) return PartnerResult.NotFound;
        if (p.Value.Status != "DRAFT") return PartnerResult.Conflict;
        if (!Domain.PartnerRules.MayApprovePack(userKey, p.Value.Generator)) return PartnerResult.SelfDecision;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.PartnerPack SET StatusCode = N'APPROVED', ApprovedByUserKey = @userKey, ApprovedAtUtc = @now WHERE PartnerPackKey = @key", new { userKey, now, key = p.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<IReadOnlyList<IssueRowDb>?> IssuesAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await AgreementKeyAsync(c, null, userKey, now, agreementId, ct) is null) return null;
        var rows = (await c.QueryAsync<IssueRowDb>(new CommandDefinition("""
            SELECT i.PublicId AS IssueId, a.PublicId AS AgreementId, i.Title, i.SeverityCode, i.StatusCode, u.DisplayName AS RaisedByName, i.RaisedAtUtc, i.DueDate, i.ResolvedAtUtc, i.ResolutionNote
            FROM app.PartnerIssue i JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = i.PartnershipAgreementKey JOIN app.AppUser u ON u.AppUserKey = i.RaisedByUserKey
            WHERE a.PublicId = @agreementId ORDER BY CASE i.StatusCode WHEN N'OPEN' THEN 0 ELSE 1 END, CASE i.SeverityCode WHEN N'HIGH' THEN 0 WHEN N'MEDIUM' THEN 1 ELSE 2 END, i.RaisedAtUtc DESC
            """, new { agreementId }, cancellationToken: ct))).ToList();
        foreach (var r in rows) { r.RaisedAtUtc = Utc(r.RaisedAtUtc); if (r.ResolvedAtUtc is { } t) r.ResolvedAtUtc = Utc(t); }
        return rows;
    }

    public async Task<Guid?> CreateIssueAsync(long userKey, DateTime now, Guid agreementId, string title, string severity, DateOnly? due, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await AgreementKeyAsync(c, tx, userKey, now, agreementId, ct) is not { } key) return null;
        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.PartnerIssue(PartnershipAgreementKey, Title, SeverityCode, RaisedByUserKey, RaisedAtUtc, DueDate) OUTPUT inserted.PublicId INTO @out VALUES(@key, @title, @severity, @userKey, @now, @due);
            SELECT PublicId FROM @out;
            """, new { key, title, severity, userKey, now, due = due?.ToDateTime(TimeOnly.MinValue) }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<PartnerResult> ResolveIssueAsync(long userKey, DateTime now, Guid issueId, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var i = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition($"""
            SELECT i.PartnerIssueKey AS [Key], i.StatusCode AS [Status] FROM app.PartnerIssue i WITH (UPDLOCK) JOIN {Scoped} ON a.PartnershipAgreementKey = i.PartnershipAgreementKey WHERE i.PublicId = @issueId
            """, new { userKey, now, issueId }, tx, cancellationToken: ct));
        if (i is null) return PartnerResult.NotFound;
        if (i.Value.Status != "OPEN") return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.PartnerIssue SET StatusCode = N'RESOLVED', ResolvedAtUtc = @now, ResolutionNote = @note WHERE PartnerIssueKey = @key", new { now, note, key = i.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<IReadOnlyList<CommitmentRowDb>?> CommitmentsAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await AgreementKeyAsync(c, null, userKey, now, agreementId, ct) is null) return null;
        return (await c.QueryAsync<CommitmentRowDb>(new CommandDefinition("""
            SELECT m.CommitmentCode, m.Description, m.CommittedAmount, m.DeliveredAmount, cu.CurrencyCode, m.DueDate
            FROM dw.FactPartnershipCommitment m JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = m.PartnershipAgreementKey JOIN ref.Currency cu ON cu.CurrencyId = m.CurrencyId
            WHERE a.PublicId = @agreementId ORDER BY m.DueDate, m.CommitmentCode
            """, new { agreementId }, cancellationToken: ct))).ToList();
    }
}
