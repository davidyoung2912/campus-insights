namespace CampusInsights.Api.Data;

// Community programmes (E19): two years of events. One after the as-of date is planned, so its spend and attendance are not known yet.

public sealed class ProgrammeEventRow
{
    public string EventCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public decimal PlannedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public int? Attendance { get; set; }
    public int AssistantHours { get; set; }
}

public sealed class RenewalRateRow
{
    public string PropertyCode { get; set; } = "";
    public int Accepted { get; set; }
    public int Answered { get; set; }
}

public sealed record ProgrammeFacts(IReadOnlyList<ProgrammeEventRow> Events, IReadOnlyList<RenewalRateRow> Renewals);

public sealed partial class DapperReviewStore
{
    public async Task<ProgrammeFacts> ProgrammeAsync(ReviewScope scope, CancellationToken ct)
    {
        var events = await Query<ProgrammeEventRow>(Scoped + """
            SELECT e.EventCode, sp.PropertyCode, e.TypeCode, e.EventDate, e.PlannedCost, CASE WHEN e.EventDate <= @AsOf THEN e.ActualCost END AS ActualCost,
                   CASE WHEN e.EventDate <= @AsOf THEN e.Attendance END AS Attendance, e.AssistantHours
            FROM dw.FactProgrammeEvent e JOIN sp ON sp.PropertyKey = e.PropertyKey
            WHERE e.EventDate > @TwoYearsAgo AND e.EventDate <= DATEADD(MONTH, 3, @AsOf)
            """, Args(scope), ct);
        var renewals = await Query<RenewalRateRow>(Scoped + """
            SELECT sp.PropertyCode, SUM(CASE WHEN o.ResponseCode = N'ACCEPTED' THEN 1 ELSE 0 END) AS Accepted, COUNT(*) AS Answered
            FROM dw.FactRenewalOffer o JOIN sp ON sp.PropertyKey = o.PropertyKey
            WHERE o.ResponseDate <= @AsOf AND o.ResponseDate > @TwoYearsAgo
            GROUP BY sp.PropertyCode
            """, Args(scope), ct);
        return new ProgrammeFacts(events, renewals);
    }
}
