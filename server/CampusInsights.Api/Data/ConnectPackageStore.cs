using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ConnectPackageMeasureRow
{
    public string MeasureCode { get; set; } = "";
    public decimal? ValueNumber { get; set; }
    public string? HiddenReasonCode { get; set; }
}

/// <summary>One package. The keys stay in this layer: the service maps to public ids and business codes.</summary>
public sealed class ConnectPackageRow
{
    public long PackageKey { get; set; }
    public Guid PackageId { get; set; }
    public Guid AgreementId { get; set; }
    public string Title { get; set; } = "";
    public DateTime AsOfDate { get; set; }
    public DateTime? SnapshotDate { get; set; }
    public string StatusCode { get; set; } = "";
    public long CreatedByKey { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public string? DecidedByName { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNote { get; set; }
    public List<ConnectPackageMeasureRow> Measures { get; } = [];
}

public interface IConnectPackageStore
{
    /// <summary>The approved packages of one agreement, newest first. The caller has already checked the agreement is the person's own and its access is in force.</summary>
    Task<IReadOnlyList<ConnectPackageRow>> ApprovedAsync(Guid agreementId, CancellationToken ct);
    /// <summary>Every package, in any status, of the agreements the staff user reaches through <c>app.fnAllowedAgreement</c>.</summary>
    Task<IReadOnlyList<ConnectPackageRow>> ScopedAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Saves a draft package with its frozen measures. Null when the agreement is outside the staff user's grants.</summary>
    Task<Guid?> CreateAsync(long userKey, DateTime now, Guid agreementId, string title, DateOnly asOf, DateOnly? snapshotDate, IReadOnlyList<ConnectScorecard.Value> measures, CancellationToken ct);
    Task<PartnerResult> SubmitAsync(long userKey, DateTime now, Guid packageId, CancellationToken ct);
    Task<PartnerResult> DecideAsync(long userKey, DateTime now, Guid packageId, bool approve, string? note, CancellationToken ct);
}

/// <summary>
/// Connect reporting packages (CON3). A package is frozen when it is made: its measures are stored, already through the small-number rule, so a later change to the data never alters what
/// was approved. The state rules are <see cref="ReportApproval"/>, repeated here under a row lock so two people cannot decide one package at once.
/// </summary>
public sealed class DapperConnectPackageStore(IDbConnectionFactory db) : IConnectPackageStore
{
    private const string Select = """
        SELECT k.ConnectPackageKey AS PackageKey, k.PublicId AS PackageId, ca.PublicId AS AgreementId, k.Title, k.AsOfDate, k.SnapshotDate, k.StatusCode, k.CreatedByUserKey AS CreatedByKey,
               cu.DisplayName AS CreatedByName, k.CreatedAtUtc, k.SubmittedAtUtc, du.DisplayName AS DecidedByName, k.DecidedAtUtc, k.DecisionNote
        FROM app.ConnectPackage k
        JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
        JOIN app.AppUser cu ON cu.AppUserKey = k.CreatedByUserKey
        LEFT JOIN app.AppUser du ON du.AppUserKey = k.DecidedByUserKey
        """;

    public async Task<IReadOnlyList<ConnectPackageRow>> ApprovedAsync(Guid agreementId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<ConnectPackageRow>(new CommandDefinition(
            Select + " WHERE ca.PublicId = @agreementId AND k.StatusCode = N'APPROVED' ORDER BY k.AsOfDate DESC, k.ConnectPackageKey DESC", new { agreementId }, cancellationToken: ct))).ToList();
        await LoadMeasuresAsync(c, rows, ct);
        return rows;
    }

    public async Task<IReadOnlyList<ConnectPackageRow>> ScopedAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<ConnectPackageRow>(new CommandDefinition(
            Select + """
             WHERE EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
             ORDER BY k.AsOfDate DESC, k.ConnectPackageKey DESC
            """, new { userKey, now }, cancellationToken: ct))).ToList();
        await LoadMeasuresAsync(c, rows, ct);
        return rows;
    }

    public async Task<Guid?> CreateAsync(long userKey, DateTime now, Guid agreementId, string title, DateOnly asOf, DateOnly? snapshotDate, IReadOnlyList<ConnectScorecard.Value> measures, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var agreementKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca
            WHERE ca.PublicId = @agreementId AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { agreementId, userKey, now }, tx, cancellationToken: ct));
        if (agreementKey is not { } key) return null;
        var created = await c.QuerySingleAsync<(long Key, Guid Id)>(new CommandDefinition("""
            DECLARE @out TABLE(ConnectPackageKey BIGINT, PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.ConnectPackage(ConnectAgreementKey, Title, AsOfDate, SnapshotDate, StatusCode, CreatedByUserKey, CreatedAtUtc)
            OUTPUT inserted.ConnectPackageKey, inserted.PublicId INTO @out
            VALUES(@key, @title, @asOf, @snapshotDate, N'DRAFT', @userKey, @now);
            SELECT ConnectPackageKey, PublicId FROM @out;
            """, new { key, title, asOf = asOf.ToDateTime(TimeOnly.MinValue), snapshotDate = snapshotDate?.ToDateTime(TimeOnly.MinValue), userKey, now }, tx, cancellationToken: ct));
        foreach (var m in measures)
            await c.ExecuteAsync(new CommandDefinition(
                "INSERT INTO app.ConnectPackageMeasure(ConnectPackageKey, MeasureCode, ValueNumber, HiddenReasonCode) VALUES(@key, @code, @value, @hidden)",
                new { key = created.Key, code = m.Code, value = m.Number, hidden = m.HiddenReason }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return created.Id;
    }

    public async Task<PartnerResult> SubmitAsync(long userKey, DateTime now, Guid packageId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var p = await LockAsync(c, tx, userKey, now, packageId, ct);
        if (p is null) return PartnerResult.NotFound;
        if (!ReportApproval.CanSubmit(ReportApproval.Partner, p.Value.Status)) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ConnectPackage SET StatusCode = N'PENDING_APPROVAL', SubmittedAtUtc = @now, DecidedByUserKey = NULL, DecidedAtUtc = NULL, DecisionNote = NULL WHERE ConnectPackageKey = @key
            """, new { now, key = p.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> DecideAsync(long userKey, DateTime now, Guid packageId, bool approve, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var p = await LockAsync(c, tx, userKey, now, packageId, ct);
        if (p is null) return PartnerResult.NotFound;
        if (p.Value.Status != ReportApproval.Pending) return PartnerResult.Conflict;
        if (ReportApproval.DecisionProblem(p.Value.Status, p.Value.Creator == userKey) is not null) return PartnerResult.SelfDecision;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ConnectPackage SET StatusCode = @status, DecidedByUserKey = @userKey, DecidedAtUtc = @now, DecisionNote = @note WHERE ConnectPackageKey = @key
            """, new { status = approve ? ReportApproval.Approved : ReportApproval.Rejected, userKey, now, note, key = p.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    private static Task<(long Key, long Creator, string Status)?> LockAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, long userKey, DateTime now, Guid packageId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<(long Key, long Creator, string Status)?>(new CommandDefinition("""
            SELECT k.ConnectPackageKey AS [Key], k.CreatedByUserKey AS Creator, k.StatusCode AS [Status]
            FROM app.ConnectPackage k WITH (UPDLOCK)
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            WHERE k.PublicId = @packageId AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { packageId, userKey, now }, tx, cancellationToken: ct));

    private static async Task LoadMeasuresAsync(System.Data.Common.DbConnection c, List<ConnectPackageRow> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return;
        var byKey = rows.ToDictionary(r => r.PackageKey);
        var keys = byKey.Keys.ToArray();
        foreach (var m in await c.QueryAsync<(long Key, string Code, decimal? Value, string? Hidden)>(new CommandDefinition(
                     "SELECT ConnectPackageKey, MeasureCode, ValueNumber, HiddenReasonCode FROM app.ConnectPackageMeasure WHERE ConnectPackageKey IN @keys ORDER BY ConnectPackageMeasureKey", new { keys }, cancellationToken: ct)))
            byKey[m.Key].Measures.Add(new ConnectPackageMeasureRow { MeasureCode = m.Code, ValueNumber = m.Value, HiddenReasonCode = m.Hidden });
    }
}
