namespace CampusInsights.Api.Data;

// Screening and guarantors (E1): the checks on applications made in the thirteen weeks up to the as-of date, as they stood then.

public sealed class ApplicationCheckRow
{
    public string ApplicationCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CheckTypeCode { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public string? ResultCode { get; set; }
    public string? FlagCode { get; set; }
}

public sealed record ScreeningFacts(IReadOnlyList<ApplicationCheckRow> Checks);

public sealed partial class DapperReviewStore
{
    public async Task<ScreeningFacts> ScreeningAsync(ReviewScope scope, CancellationToken ct)
    {
        var checks = await Query<ApplicationCheckRow>(Scoped + """
            SELECT a.ApplicationCode, sp.PropertyCode, c.CheckTypeCode, c.RequestedDate,
                   CASE WHEN c.CompletedDate <= @AsOf THEN c.CompletedDate END AS CompletedDate,
                   CASE WHEN c.CompletedDate <= @AsOf THEN c.ResultCode END AS ResultCode, CASE WHEN c.CompletedDate <= @AsOf THEN c.FlagCode END AS FlagCode
            FROM dw.FactApplicationCheck c
            JOIN sp ON sp.PropertyKey = c.PropertyKey
            JOIN dw.FactApplication a ON a.ApplicationKey = c.ApplicationKey
            WHERE c.RequestedDate > DATEADD(DAY, -91, @AsOf) AND c.RequestedDate <= @AsOf
            """, Args(scope), ct);
        return new ScreeningFacts(checks);
    }
}
