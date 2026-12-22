namespace CampusInsights.Api.Data;

// Access, keys and site security (E24): faults, lockouts, keys and patrol hours to the as-of date.

public sealed class SiteFaultRow
{
    public string? FaultCode { get; set; }
    public string PropertyCode { get; set; } = "";
    public string SpotCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public string SpotName { get; set; } = "";
    public int PlanX { get; set; }
    public int PlanY { get; set; }
    public DateOnly? OpenedDate { get; set; }
    public DateOnly? ClosedDate { get; set; }
}

public sealed class LockoutRow
{
    public string PropertyCode { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class AccessKeyRow
{
    public string KeyCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public DateOnly MoveOutDate { get; set; }
    public DateOnly? ReturnedDate { get; set; }
    public DateOnly? DeactivatedDate { get; set; }
}

public sealed class PatrolWeekRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly WeekStartDate { get; set; }
    public int PlannedHours { get; set; }
    public int DoneHours { get; set; }
}

/// <summary><c>Faults</c> holds every place at least once; a place never faulted has no date.</summary>
public sealed record AccessFacts(IReadOnlyList<SiteFaultRow> Faults, IReadOnlyList<LockoutRow> Lockouts, IReadOnlyList<AccessKeyRow> Keys, IReadOnlyList<PatrolWeekRow> Patrols);

public sealed partial class DapperReviewStore
{
    public async Task<AccessFacts> AccessAsync(ReviewScope scope, CancellationToken ct)
    {
        var faults = await Query<SiteFaultRow>(Scoped + """
            SELECT f.FaultCode, sp.PropertyCode, s.SpotCode, s.KindCode, s.SpotName, s.PlanX, s.PlanY, f.OpenedDate, CASE WHEN f.ClosedDate <= @AsOf THEN f.ClosedDate END AS ClosedDate
            FROM dw.FactSiteSpot s JOIN sp ON sp.PropertyKey = s.PropertyKey
            LEFT JOIN dw.FactSiteFault f ON f.SiteSpotKey = s.SiteSpotKey AND f.OpenedDate <= @AsOf AND (f.ClosedDate IS NULL OR f.ClosedDate > DATEADD(YEAR, -1, @AsOf))
            """, Args(scope), ct);
        var lockouts = await Query<LockoutRow>(Scoped + """
            SELECT sp.PropertyCode, l.OccurredAtUtc FROM dw.FactLockout l JOIN sp ON sp.PropertyKey = l.PropertyKey
            WHERE l.OccurredAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) AND l.OccurredAtUtc >= DATEADD(YEAR, -1, CAST(@AsOf AS DATETIME2))
            """, Args(scope), ct);
        var keys = await Query<AccessKeyRow>(Scoped + """
            SELECT k.KeyCode, sp.PropertyCode, k.KindCode, k.MoveOutDate, CASE WHEN k.ReturnedDate <= @AsOf THEN k.ReturnedDate END AS ReturnedDate,
                   CASE WHEN k.DeactivatedDate <= @AsOf THEN k.DeactivatedDate END AS DeactivatedDate
            FROM dw.FactAccessKey k JOIN sp ON sp.PropertyKey = k.PropertyKey
            WHERE k.MoveOutDate <= @AsOf AND k.MoveOutDate > @TwoYearsAgo
            """, Args(scope), ct);
        var patrols = await Query<PatrolWeekRow>(Scoped + """
            SELECT sp.PropertyCode, w.WeekStartDate, w.PlannedHours, w.DoneHours FROM dw.FactPatrolWeek w JOIN sp ON sp.PropertyKey = w.PropertyKey
            WHERE w.WeekStartDate <= @AsOf AND w.WeekStartDate > DATEADD(WEEK, -8, @AsOf)
            """, Args(scope), ct);
        return new AccessFacts(faults, lockouts, keys, patrols);
    }
}
