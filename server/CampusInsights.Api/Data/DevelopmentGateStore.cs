using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class GateRowDb
{
    public Guid GateId { get; set; } public string GateCode { get; set; } = ""; public string StatusCode { get; set; } = ""; public string RequestedByName { get; set; } = ""; public DateTime RequestedAtUtc { get; set; }
    public string? DecidedByName { get; set; } public DateTime? DecidedAtUtc { get; set; } public string? DecisionNote { get; set; } public long RequesterKey { get; set; }
}
public sealed class GateEvidenceRowDb
{
    public Guid GateId { get; set; } public string Title { get; set; } = ""; public string ReferenceCode { get; set; } = ""; public string AddedByName { get; set; } = ""; public DateTime AddedAtUtc { get; set; }
}
public enum GateResult { Ok, NotFound, Conflict, OutOfOrder, SelfDecision, NoEvidence, Limit }

/// <summary>Stage gates and benefit facts for projects. A project is reached only through <c>app.fnAllowedProject</c>; outside the grant it is not found.</summary>
public interface IDevelopmentGateStore
{
    Task<IReadOnlyList<BenefitFact>> BenefitsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct);
    /// <summary>Pending gates on the caller's projects that someone else requested (the ones they could decide).</summary>
    Task<int> CountAwaitingAsync(long userKey, DateTime now, CancellationToken ct);
    Task<(IReadOnlyList<GateRowDb> Gates, IReadOnlyList<GateEvidenceRowDb> Evidence)?> GatesAsync(long userKey, DateTime now, Guid projectId, CancellationToken ct);
    Task<(GateResult Result, Guid? Id)> RequestAsync(long userKey, DateTime now, Guid projectId, string gateCode, CancellationToken ct);
    Task<GateResult> AddEvidenceAsync(long userKey, DateTime now, Guid projectId, Guid gateId, string title, string reference, CancellationToken ct);
    Task<GateResult> DecideAsync(long userKey, DateTime now, Guid projectId, Guid gateId, bool approve, string? note, CancellationToken ct);
}

public sealed class DapperDevelopmentGateStore(IDbConnectionFactory db) : IDevelopmentGateStore
{
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);
    private const string Scoped = "app.fnAllowedProject(@userKey, @now) ap JOIN dw.DimProject pr ON pr.ProjectKey = ap.ProjectKey";

    public async Task<IReadOnlyList<BenefitFact>> BenefitsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(Guid ProjectId, decimal Baseline, decimal Measured, DateTime Through)>(new CommandDefinition($"""
            SELECT pr.PublicId AS ProjectId, b.BaselineAnnualNoi AS Baseline, b.MeasuredAnnualNoi AS Measured, b.MeasuredThroughDate AS Through
            FROM {Scoped} JOIN dw.FactProjectBenefit b ON b.ProjectKey = pr.ProjectKey
            WHERE b.MeasuredThroughDate = (SELECT MAX(x.MeasuredThroughDate) FROM dw.FactProjectBenefit x WHERE x.ProjectKey = pr.ProjectKey AND x.MeasuredThroughDate <= @asOf)
            """, new { userKey, now, asOf = asOf.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return rows.Select(r => new BenefitFact(r.ProjectId, r.Baseline, r.Measured, DateOnly.FromDateTime(r.Through))).ToList();
    }

    private static async Task<long?> ProjectKeyAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction? tx, long userKey, DateTime now, Guid projectId, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT pr.ProjectKey FROM {Scoped} WHERE pr.PublicId = @projectId", new { userKey, now, projectId }, tx, cancellationToken: ct));

    public async Task<int> CountAwaitingAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.ProjectStageGate s JOIN app.fnAllowedProject(@userKey, @now) a ON a.ProjectKey = s.ProjectKey
            WHERE s.StatusCode = N'PENDING' AND s.RequestedByUserKey <> @userKey
            """, new { userKey, now }, cancellationToken: ct));
    }

    public async Task<(IReadOnlyList<GateRowDb> Gates, IReadOnlyList<GateEvidenceRowDb> Evidence)?> GatesAsync(long userKey, DateTime now, Guid projectId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ProjectKeyAsync(c, null, userKey, now, projectId, ct) is null) return null;
        using var g = await c.QueryMultipleAsync(new CommandDefinition("""
            SELECT s.PublicId AS GateId, s.GateCode, s.StatusCode, rq.DisplayName AS RequestedByName, s.RequestedAtUtc, dc.DisplayName AS DecidedByName, s.DecidedAtUtc, s.DecisionNote, s.RequestedByUserKey AS RequesterKey
            FROM app.ProjectStageGate s JOIN dw.DimProject pr ON pr.ProjectKey = s.ProjectKey JOIN app.AppUser rq ON rq.AppUserKey = s.RequestedByUserKey LEFT JOIN app.AppUser dc ON dc.AppUserKey = s.DecidedByUserKey
            WHERE pr.PublicId = @projectId;
            SELECT s.PublicId AS GateId, e.Title, e.ReferenceCode, u.DisplayName AS AddedByName, e.AddedAtUtc
            FROM app.ProjectGateEvidence e JOIN app.ProjectStageGate s ON s.ProjectStageGateKey = e.ProjectStageGateKey JOIN dw.DimProject pr ON pr.ProjectKey = s.ProjectKey JOIN app.AppUser u ON u.AppUserKey = e.AddedByUserKey
            WHERE pr.PublicId = @projectId ORDER BY e.AddedAtUtc, e.ProjectGateEvidenceKey;
            """, new { projectId }, cancellationToken: ct));
        var gates = (await g.ReadAsync<GateRowDb>()).ToList();
        var evidence = (await g.ReadAsync<GateEvidenceRowDb>()).ToList();
        foreach (var x in gates) { x.RequestedAtUtc = Utc(x.RequestedAtUtc); if (x.DecidedAtUtc is { } t) x.DecidedAtUtc = Utc(t); }
        foreach (var x in evidence) x.AddedAtUtc = Utc(x.AddedAtUtc);
        return (gates, evidence);
    }

    public async Task<(GateResult Result, Guid? Id)> RequestAsync(long userKey, DateTime now, Guid projectId, string gateCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await ProjectKeyAsync(c, tx, userKey, now, projectId, ct) is not { } key) return (GateResult.NotFound, null);
        var existing = (await c.QueryAsync<(string Code, string Status)>(new CommandDefinition("SELECT GateCode AS Code, StatusCode AS [Status] FROM app.ProjectStageGate WITH (UPDLOCK, HOLDLOCK) WHERE ProjectKey = @key", new { key }, tx, cancellationToken: ct))).ToDictionary(x => x.Code, x => x.Status);
        var outcome = StageGates.CanRequest(gateCode, existing);
        if (outcome == StageGates.RequestOutcome.AlreadyOpen) return (GateResult.Conflict, null);
        if (outcome != StageGates.RequestOutcome.Ok) return (GateResult.OutOfOrder, null);
        Guid id;
        if (existing.ContainsKey(gateCode))
            id = await c.QuerySingleAsync<Guid>(new CommandDefinition("UPDATE app.ProjectStageGate SET StatusCode = N'PENDING', RequestedByUserKey = @userKey, RequestedAtUtc = @now, DecidedByUserKey = NULL, DecidedAtUtc = NULL, DecisionNote = NULL OUTPUT inserted.PublicId WHERE ProjectKey = @key AND GateCode = @gateCode", new { userKey, now, key, gateCode }, tx, cancellationToken: ct));
        else
            id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
                DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
                INSERT INTO app.ProjectStageGate(ProjectKey, GateCode, RequestedByUserKey, RequestedAtUtc) OUTPUT inserted.PublicId INTO @out VALUES(@key, @gateCode, @userKey, @now);
                SELECT PublicId FROM @out;
                """, new { key, gateCode, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (GateResult.Ok, id);
    }

    public async Task<GateResult> AddEvidenceAsync(long userKey, DateTime now, Guid projectId, Guid gateId, string title, string reference, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await ProjectKeyAsync(c, tx, userKey, now, projectId, ct) is not { } key) return GateResult.NotFound;
        var gate = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition("SELECT ProjectStageGateKey AS [Key], StatusCode AS [Status] FROM app.ProjectStageGate WITH (UPDLOCK) WHERE PublicId = @gateId AND ProjectKey = @key", new { gateId, key }, tx, cancellationToken: ct));
        if (gate is null) return GateResult.NotFound;
        if (gate.Value.Status != "PENDING") return GateResult.Conflict;
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ProjectGateEvidence WHERE ProjectStageGateKey = @k", new { k = gate.Value.Key }, tx, cancellationToken: ct));
        if (count >= StageGates.MaxEvidencePerGate) return GateResult.Limit;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ProjectGateEvidence(ProjectStageGateKey, Title, ReferenceCode, AddedByUserKey, AddedAtUtc) VALUES(@k, @title, @reference, @userKey, @now)", new { k = gate.Value.Key, title, reference, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return GateResult.Ok;
    }

    public async Task<GateResult> DecideAsync(long userKey, DateTime now, Guid projectId, Guid gateId, bool approve, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await ProjectKeyAsync(c, tx, userKey, now, projectId, ct) is not { } key) return GateResult.NotFound;
        var gate = await c.QuerySingleOrDefaultAsync<(long Key, string Status, long Requester)?>(new CommandDefinition("SELECT ProjectStageGateKey AS [Key], StatusCode AS [Status], RequestedByUserKey AS Requester FROM app.ProjectStageGate WITH (UPDLOCK) WHERE PublicId = @gateId AND ProjectKey = @key", new { gateId, key }, tx, cancellationToken: ct));
        if (gate is null) return GateResult.NotFound;
        if (gate.Value.Status != "PENDING") return GateResult.Conflict;
        if (!StageGates.MayDecide(userKey, gate.Value.Requester)) return GateResult.SelfDecision;
        if (approve && await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ProjectGateEvidence WHERE ProjectStageGateKey = @k", new { k = gate.Value.Key }, tx, cancellationToken: ct)) == 0) return GateResult.NoEvidence;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ProjectStageGate SET StatusCode = @status, DecidedByUserKey = @userKey, DecidedAtUtc = @now, DecisionNote = @note WHERE ProjectStageGateKey = @k", new { status = approve ? "APPROVED" : "REJECTED", userKey, now, note, k = gate.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return GateResult.Ok;
    }
}
