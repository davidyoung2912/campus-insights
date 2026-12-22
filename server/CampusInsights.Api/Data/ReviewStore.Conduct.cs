namespace CampusInsights.Api.Data;

// Conduct (E21): coded cases that happened by the as-of date. Restricted by its own permission.

public sealed class ConductCaseRow
{
    public string CaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string BuildingName { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
    public DateOnly? NoticeDate { get; set; }
    public DateOnly? FollowUpDueDate { get; set; }
    public DateOnly? ClosedDate { get; set; }
    public string? OutcomeCode { get; set; }
    public bool IsRepeat { get; set; }
}

public sealed record ConductFacts(IReadOnlyList<ConductCaseRow> Cases);

public sealed partial class DapperReviewStore
{
    public async Task<ConductFacts> ConductAsync(ReviewScope scope, CancellationToken ct) =>
        new(await Query<ConductCaseRow>(Scoped + """
            SELECT c.CaseCode, sp.PropertyCode, b.BuildingName, c.TypeCode, c.OccurredAtUtc, CASE WHEN c.NoticeDate <= @AsOf THEN c.NoticeDate END AS NoticeDate, c.FollowUpDueDate,
                   CASE WHEN c.ClosedDate <= @AsOf THEN c.ClosedDate END AS ClosedDate, CASE WHEN c.ClosedDate <= @AsOf THEN c.OutcomeCode END AS OutcomeCode, c.IsRepeat
            FROM dw.FactConductCase c JOIN sp ON sp.PropertyKey = c.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = c.BuildingKey
            WHERE c.OccurredAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) AND c.OccurredAtUtc >= DATEADD(YEAR, -1, CAST(@AsOf AS DATETIME2))
            """, Args(scope), ct));
}
