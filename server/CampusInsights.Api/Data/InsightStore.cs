using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ValueFindingRow
{
    public long ValueFindingKey { get; set; }
    public string KindCode { get; set; } = "";
    public string SubjectCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string ReviewCode { get; set; } = "";
    public string Title { get; set; } = "";
    public decimal FoundAmount { get; set; }
    public DateOnly FoundDate { get; set; }
    public DateOnly? ActedDate { get; set; }
    public DateOnly? ClosedDate { get; set; }
    public string BasisCode { get; set; } = "";
    public decimal? ValueAmount { get; set; }
    public string? BasisText { get; set; }
}

/// <summary>One finding as it should now stand. <c>Key</c> is null for a new one.</summary>
public sealed record ValueChange(long? Key, string KindCode, string SubjectCode, string PropertyCode, string ReviewCode, string Title, decimal FoundAmount, DateOnly FoundDate,
    DateOnly? ActedDate, DateOnly? ClosedDate, string Basis, decimal? Value, string Text);

public interface IInsightStore
{
    Task<IReadOnlyList<ProcessStepInput>> StepsAsync(long userKey, DateTime now, DateOnly today, Guid? propertyId, CancellationToken ct);
    Task<IReadOnlyList<ProcessChangeInput>> ChangesAsync(CancellationToken ct);
    /// <summary>Findings within the person's property scope, from the given reviews only.</summary>
    Task<IReadOnlyList<ValueFindingRow>> FindingsAsync(long userKey, DateTime now, IReadOnlyList<string> reviewCodes, CancellationToken ct);
    Task SaveFindingsAsync(long userKey, DateTime now, IReadOnlyList<ValueChange> changes, CancellationToken ct);
}

public sealed class DapperInsightStore(IDbConnectionFactory db) : IInsightStore
{
    /// <summary>Lead and deposit history come from the facts that date them; turns, purchases and approvals from the process steps. Nothing selects a person.</summary>
    private const string Steps = """
        WITH sp AS (SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE @propertyId IS NULL OR p.PublicId = @propertyId),
        lead_events AS (
          SELECT e.ApplicationKey, s.StageCode, s.IsTerminal, CAST(e.EventAtUtc AS DATE) AS Entered,
                 ROW_NUMBER() OVER (PARTITION BY e.ApplicationKey ORDER BY e.EventAtUtc, s.StageSequence) AS Seq,
                 LEAD(CAST(e.EventAtUtc AS DATE)) OVER (PARTITION BY e.ApplicationKey ORDER BY e.EventAtUtc, s.StageSequence) AS NextEntered
          FROM dw.FactApplicationStageEvent e JOIN dw.DimLeaseStage s ON s.LeaseStageKey = e.LeaseStageKey JOIN sp ON sp.PropertyKey = e.PropertyKey
          WHERE e.EventAtUtc >= DATEADD(YEAR, -1, @now) AND CAST(e.EventAtUtc AS DATE) <= @today)
        SELECT N'LEAD' AS Process, CONVERT(nvarchar(40), l.ApplicationKey) AS CaseRef, CAST(l.Seq AS INT) AS Sequence, l.StageCode AS Step, N'LEASING' AS Team, l.Entered,
               CASE WHEN l.IsTerminal = 1 THEN l.Entered ELSE l.NextEntered END AS [Left], CAST(0 AS BIT) AS IsReturn
        FROM lead_events l
        UNION ALL
        SELECT N'DEPOSIT', CONVERT(nvarchar(40), d.DepositKey), 1, N'RETURN', N'PROPERTY', d.MoveOutDate, d.ReturnedDate, CAST(0 AS BIT)
        FROM dw.FactDeposit d JOIN sp ON sp.PropertyKey = d.PropertyKey WHERE d.MoveOutDate >= DATEADD(YEAR, -1, @today) AND d.MoveOutDate <= @today
        UNION ALL
        SELECT x.ProcessCode, x.CaseRef, CAST(x.StepSequence AS INT), x.StepCode, x.TeamCode, x.EnteredDate, x.LeftDate, x.IsReturn
        FROM dw.FactProcessStep x JOIN sp ON sp.PropertyKey = x.PropertyKey WHERE x.EnteredDate >= DATEADD(YEAR, -1, @today) AND x.EnteredDate <= @today
        """;

    private sealed class StepRow
    {
        public string Process { get; set; } = "";
        public string CaseRef { get; set; } = "";
        public int Sequence { get; set; }
        public string Step { get; set; } = "";
        public string Team { get; set; } = "";
        public DateOnly Entered { get; set; }
        public DateOnly? Left { get; set; }
        public bool IsReturn { get; set; }
    }

    private sealed class ChangeRow { public string Process { get; set; } = ""; public DateOnly ChangeDate { get; set; } public string Description { get; set; } = ""; }

    public async Task<IReadOnlyList<ProcessStepInput>> StepsAsync(long userKey, DateTime now, DateOnly today, Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<StepRow>(new CommandDefinition(Steps, new { userKey, now, today, propertyId }, cancellationToken: ct)))
            .Select(r => new ProcessStepInput(r.Process, r.CaseRef, r.Sequence, r.Step, r.Team, r.Entered, r.Left, r.IsReturn)).ToList();
    }

    public async Task<IReadOnlyList<ProcessChangeInput>> ChangesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ChangeRow>(new CommandDefinition("SELECT ProcessCode AS Process, ChangeDate, DescriptionText AS Description FROM dw.FactProcessChange", cancellationToken: ct)))
            .Select(r => new ProcessChangeInput(r.Process, r.ChangeDate, r.Description)).ToList();
    }

    public async Task<IReadOnlyList<ValueFindingRow>> FindingsAsync(long userKey, DateTime now, IReadOnlyList<string> reviewCodes, CancellationToken ct)
    {
        if (reviewCodes.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ValueFindingRow>(new CommandDefinition("""
            SELECT f.ValueFindingKey, f.KindCode, f.SubjectCode, p.PropertyCode, p.PropertyName, f.ReviewCode, f.Title, f.FoundAmount, f.FoundDate, f.ActedDate, f.ClosedDate,
                   f.BasisCode, f.ValueAmount, f.BasisText
            FROM app.ValueFinding f JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = f.PropertyKey
            WHERE f.ReviewCode IN @reviewCodes
            ORDER BY f.FoundDate DESC, f.FoundAmount DESC
            """, new { userKey, now, reviewCodes }, cancellationToken: ct))).ToList();
    }

    public async Task SaveFindingsAsync(long userKey, DateTime now, IReadOnlyList<ValueChange> changes, CancellationToken ct)
    {
        if (changes.Count == 0) return;
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var updates = changes.Where(x => x.Key is not null).ToList();
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ValueFinding SET ActedDate = @ActedDate, ClosedDate = @ClosedDate, BasisCode = @Basis, ValueAmount = @Value, BasisText = @Text WHERE ValueFindingKey = @Key
            """, updates, tx, cancellationToken: ct));
        // The property is matched within the person's scope, so nothing is written outside it.
        var inserts = changes.Where(x => x.Key is null).Select(x => new
        {
            x.KindCode, x.SubjectCode, x.PropertyCode, x.ReviewCode, x.Title, x.FoundAmount, x.FoundDate, x.ActedDate, x.ClosedDate, x.Basis, x.Value, x.Text, userKey, now,
        }).ToList();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ValueFinding(KindCode, SubjectCode, PropertyKey, ReviewCode, Title, FoundAmount, FoundDate, ActedDate, ClosedDate, BasisCode, ValueAmount, BasisText)
            SELECT @KindCode, @SubjectCode, p.PropertyKey, @ReviewCode, @Title, @FoundAmount, @FoundDate, @ActedDate, @ClosedDate, @Basis, @Value, @Text
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            WHERE p.PropertyCode = @PropertyCode
              AND NOT EXISTS(SELECT 1 FROM app.ValueFinding f WHERE f.KindCode = @KindCode AND f.SubjectCode = @SubjectCode AND f.PropertyKey = p.PropertyKey)
            """, inserts, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
}
