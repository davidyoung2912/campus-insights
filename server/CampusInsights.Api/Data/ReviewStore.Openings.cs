namespace CampusInsights.Api.Data;

// Openings (E27): the programme of each building still to open, its units and punch list, as last forecast by the as-of date.

public sealed class OpeningItemRow
{
    public string ItemCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string WorkstreamCode { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>The codes of the items this one waits for, comma separated.</summary>
    public string DependsOn { get; set; } = "";
    public DateOnly OpeningDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly PlannedDate { get; set; }
    public DateOnly ForecastDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
}

public sealed class OpeningUnitRow
{
    public string UnitLabel { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public int FloorNumber { get; set; }
    public DateOnly ForecastReadyDate { get; set; }
    public DateOnly? ReadyDate { get; set; }
    public int SignedBeds { get; set; }
}

public sealed class PunchWeekRow
{
    public DateOnly WeekStart { get; set; }
    public int OpenItems { get; set; }
}

public sealed record OpeningFacts(IReadOnlyList<OpeningItemRow> Items, IReadOnlyList<OpeningUnitRow> Units, IReadOnlyList<PunchWeekRow> Punch);

public sealed partial class DapperReviewStore
{
    public async Task<OpeningFacts> OpeningsAsync(ReviewScope scope, CancellationToken ct)
    {
        var items = await Query<OpeningItemRow>(Scoped + """
            SELECT i.ItemCode, sp.PropertyCode, i.WorkstreamCode, i.Title, i.DependsOn, o.PlannedOpenDate AS OpeningDate, i.StartDate, i.PlannedDate, f.ForecastDate,
                   CASE WHEN i.CompletedDate <= @AsOf THEN i.CompletedDate END AS CompletedDate
            FROM dw.FactOpeningItem i JOIN dw.FactOpening o ON o.OpeningKey = i.OpeningKey JOIN sp ON sp.PropertyKey = o.PropertyKey
            CROSS APPLY(SELECT TOP 1 x.ForecastDate FROM dw.FactOpeningForecast x WHERE x.OpeningItemKey = i.OpeningItemKey AND x.ForecastOn <= @AsOf ORDER BY x.ForecastOn DESC) f
            ORDER BY i.ItemCode
            """, Args(scope), ct);
        var units = await Query<OpeningUnitRow>(Scoped + """
            SELECT u.UnitLabel, sp.PropertyCode, u.FloorNumber, u.ForecastReadyDate, CASE WHEN u.ReadyDate <= @AsOf THEN u.ReadyDate END AS ReadyDate, u.SignedBeds
            FROM dw.FactOpeningUnit u JOIN dw.FactOpening o ON o.OpeningKey = u.OpeningKey JOIN sp ON sp.PropertyKey = o.PropertyKey
            """, Args(scope), ct);
        var punch = await Query<PunchWeekRow>(Scoped + """
            SELECT p.WeekStart, SUM(p.OpenItems) AS OpenItems
            FROM dw.FactPunchWeek p JOIN dw.FactOpening o ON o.OpeningKey = p.OpeningKey JOIN sp ON sp.PropertyKey = o.PropertyKey
            WHERE p.WeekStart <= @AsOf GROUP BY p.WeekStart
            """, Args(scope), ct);
        return new OpeningFacts(items, units, punch);
    }
}
