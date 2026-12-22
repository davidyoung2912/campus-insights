namespace CampusInsights.Api.Data;

// Head office and shared services (E29): whole months and weeks begun by the as-of date, a year back.

public sealed class ServiceWorkRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string WorkTypeCode { get; set; } = "";
    public string PlaceCode { get; set; } = "";
    public string TeamCode { get; set; } = "";
    public int Volume { get; set; }
    public int ElapsedHours { get; set; }
    public int HandBacks { get; set; }
    public decimal Cost { get; set; }
    public int TargetHours { get; set; }
}

public sealed class WorkStepRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string StepCode { get; set; } = "";
    public string? NextStepCode { get; set; }
    public int Volume { get; set; }
    public int TotalHours { get; set; }
}

public sealed class TeamQueueRow
{
    public string TeamCode { get; set; } = "";
    public DateOnly WeekStartDate { get; set; }
    public int WaitingCount { get; set; }
}

public sealed class ServedBedsRow
{
    public string PropertyCode { get; set; } = "";
    public int Beds { get; set; }
}

public sealed record SharedServiceFacts(IReadOnlyList<ServiceWorkRow> Work, IReadOnlyList<WorkStepRow> Steps, IReadOnlyList<TeamQueueRow> Queues, IReadOnlyList<ServedBedsRow> Beds);

public sealed partial class DapperReviewStore
{
    public async Task<SharedServiceFacts> SharedServiceAsync(ReviewScope scope, CancellationToken ct)
    {
        var work = await Query<ServiceWorkRow>(Scoped + """
            SELECT sp.PropertyCode, w.MonthStartDate, w.WorkTypeCode, w.PlaceCode, w.TeamCode, w.Volume, w.ElapsedHours, w.HandBacks, w.Cost, w.TargetHours
            FROM dw.FactServiceWork w JOIN sp ON sp.PropertyKey = w.PropertyKey
            WHERE w.MonthStartDate <= @AsOf AND w.MonthStartDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var steps = await Query<WorkStepRow>(Scoped + """
            SELECT sp.PropertyCode, s.MonthStartDate, s.StepCode, s.NextStepCode, s.Volume, s.TotalHours
            FROM dw.FactWorkStep s JOIN sp ON sp.PropertyKey = s.PropertyKey
            WHERE s.MonthStartDate <= @AsOf AND s.MonthStartDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var queues = await Query<TeamQueueRow>(Scoped + """
            SELECT q.TeamCode, q.WeekStartDate, SUM(q.WaitingCount) AS WaitingCount
            FROM dw.FactTeamQueue q JOIN sp ON sp.PropertyKey = q.PropertyKey
            WHERE q.WeekStartDate <= @AsOf AND q.WeekStartDate > DATEADD(WEEK, -26, @AsOf)
            GROUP BY q.TeamCode, q.WeekStartDate
            """, Args(scope), ct);
        var beds = await Query<ServedBedsRow>(Scoped + "SELECT sp.PropertyCode, sp.TotalBedCapacity AS Beds FROM sp", Args(scope), ct);
        return new SharedServiceFacts(work, steps, queues, beds);
    }
}
