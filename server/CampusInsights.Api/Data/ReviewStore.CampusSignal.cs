namespace CampusInsights.Api.Data;

// Campus intelligence (E32): the campuses of the properties in scope. Dates and events ahead are known in advance; counts and samples run to the as-of date.

public sealed class CampusDateRow
{
    public string CampusName { get; set; } = "";
    public string KindCode { get; set; } = "";
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
}

public sealed class HousingRuleRow
{
    public string RuleCode { get; set; } = "";
    public string CampusName { get; set; } = "";
    public DateOnly AnnouncedDate { get; set; }
    public int EffectiveFallYear { get; set; }
    public int LiveOnThroughYear { get; set; }
    public int StudentsAffected { get; set; }
}

public sealed class AdmissionSignalRow
{
    public string CampusName { get; set; } = "";
    public int FallYear { get; set; }
    public DateOnly AsOfDate { get; set; }
    public int Admitted { get; set; }
    public int Deposited { get; set; }
    public int Housed { get; set; }
}

public sealed class CampusBedYearRow
{
    public string CampusName { get; set; } = "";
    public int FallYear { get; set; }
    public int OnCampusBeds { get; set; }
    public int PrivateBeds { get; set; }
}

public sealed class ShuttleDayRow
{
    public string CampusName { get; set; } = "";
    public string RouteCode { get; set; } = "";
    public DateOnly ServiceDate { get; set; }
    public decimal OnTimeShare { get; set; }
    public int Riders { get; set; }
    public int Capacity { get; set; }
}

public sealed class ShuttleHourRow
{
    public int WeekdayNumber { get; set; }
    public int HourNumber { get; set; }
    public int Riders { get; set; }
}

public sealed class PropertyAccessRow
{
    public string PropertyCode { get; set; } = "";
    public string CampusName { get; set; } = "";
    public int WalkMinutes { get; set; }
    public int RideMinutes { get; set; }
    public decimal MonthlyRent { get; set; }
    public int PlanX { get; set; }
    public int PlanY { get; set; }
}

public sealed class CampusEventRow
{
    public string EventCode { get; set; } = "";
    public string CampusName { get; set; } = "";
    public string EventName { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public int ExpectedCrowd { get; set; }
    public int ParkingLevel { get; set; }
    public int NoiseLevel { get; set; }
}

public sealed class CampusSafetyRow
{
    public string CampusName { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public int ReportCount { get; set; }
}

public sealed record CampusSignalFacts(IReadOnlyList<CampusDateRow> Dates, IReadOnlyList<HousingRuleRow> Rules, IReadOnlyList<AdmissionSignalRow> Signals, IReadOnlyList<CampusBedYearRow> Beds,
    IReadOnlyList<ShuttleDayRow> Shuttles, IReadOnlyList<ShuttleHourRow> Hours, IReadOnlyList<PropertyAccessRow> Access, IReadOnlyList<CampusEventRow> Events, IReadOnlyList<CampusSafetyRow> Safety);

public sealed partial class DapperReviewStore
{
    public async Task<CampusSignalFacts> CampusSignalAsync(ReviewScope scope, CancellationToken ct)
    {
        const string Near = "dw.DimCampus c WHERE c.CampusKey IN (SELECT PrimaryCampusKey FROM sp)";
        var dates = await Query<CampusDateRow>(Scoped + $"""
            SELECT c.CampusName, d.KindCode, d.FromDate, d.ToDate FROM dw.FactCampusDate d JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = d.CampusKey
            WHERE d.ToDate > DATEADD(MONTH, -6, @AsOf) AND d.FromDate <= DATEADD(MONTH, 9, @AsOf)
            """, Args(scope), ct);
        var rules = await Query<HousingRuleRow>(Scoped + $"""
            SELECT r.RuleCode, c.CampusName, r.AnnouncedDate, r.EffectiveFallYear, r.LiveOnThroughYear, r.StudentsAffected
            FROM dw.FactHousingRule r JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = r.CampusKey
            WHERE r.AnnouncedDate <= @AsOf
            """, Args(scope), ct);
        var signals = await Query<AdmissionSignalRow>(Scoped + $"""
            SELECT c.CampusName, a.FallYear, a.AsOfDate, a.Admitted, a.Deposited, a.Housed
            FROM dw.FactAdmissionSignal a JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = a.CampusKey
            WHERE a.AsOfDate <= @AsOf
            """, Args(scope), ct);
        var beds = await Query<CampusBedYearRow>(Scoped + $"""
            SELECT c.CampusName, b.FallYear, b.OnCampusBeds, b.PrivateBeds FROM dw.FactCampusBedYear b JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = b.CampusKey
            WHERE b.FallYear <= YEAR(@AsOf) + 1
            """, Args(scope), ct);
        var shuttles = await Query<ShuttleDayRow>(Scoped + $"""
            SELECT c.CampusName, s.RouteCode, s.ServiceDate, s.OnTimeShare, s.Riders, s.Capacity FROM dw.FactShuttleDay s JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = s.CampusKey
            WHERE s.ServiceDate <= @AsOf AND s.ServiceDate > DATEADD(DAY, -60, @AsOf)
            """, Args(scope), ct);
        var hours = await Query<ShuttleHourRow>(Scoped + $"""
            SELECT h.WeekdayNumber, h.HourNumber, SUM(h.Riders) AS Riders FROM dw.FactShuttleHour h JOIN (SELECT c.CampusKey FROM {Near}) c ON c.CampusKey = h.CampusKey
            GROUP BY h.WeekdayNumber, h.HourNumber
            """, Args(scope), ct);
        var access = await Query<PropertyAccessRow>(Scoped + """
            SELECT sp.PropertyCode, c.CampusName, a.WalkMinutes, a.RideMinutes, a.MonthlyRent, a.PlanX, a.PlanY
            FROM dw.FactPropertyAccess a JOIN sp ON sp.PropertyKey = a.PropertyKey JOIN dw.DimCampus c ON c.CampusKey = sp.PrimaryCampusKey
            """, Args(scope), ct);
        var events = await Query<CampusEventRow>(Scoped + $"""
            SELECT e.EventCode, c.CampusName, e.EventName, e.EventDate, e.ExpectedCrowd, e.ParkingLevel, e.NoiseLevel
            FROM dw.FactCampusEvent e JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = e.CampusKey
            WHERE e.EventDate > DATEADD(YEAR, -1, @AsOf) AND e.EventDate <= DATEADD(MONTH, 6, @AsOf)
            """, Args(scope), ct);
        var safety = await Query<CampusSafetyRow>(Scoped + $"""
            SELECT c.CampusName, m.MonthStartDate, m.ReportCount FROM dw.FactCampusSafetyMonth m JOIN (SELECT c.CampusKey, c.CampusName FROM {Near}) c ON c.CampusKey = m.CampusKey
            WHERE m.MonthStartDate <= @AsOf AND m.MonthStartDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        return new CampusSignalFacts(dates, rules, signals, beds, shuttles, hours, access, events, safety);
    }
}
