namespace CampusInsights.Api.Data;

// Energy and sustainability (E14): whole years that had ended by the as-of date, monthly electricity to it, waste and proposed projects.

public sealed class EnergyYearRow
{
    public string PropertyCode { get; set; } = "";
    public int CalendarYear { get; set; }
    public decimal FloorAreaSqFt { get; set; }
    public decimal EnergyKbtu { get; set; }
    public decimal? LimitIntensity { get; set; }
    public int? LimitFromYear { get; set; }
    public DateOnly? FilingDueDate { get; set; }
    public DateOnly? FiledDate { get; set; }
}

public sealed class MeterMonthRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public decimal Consumption { get; set; }
}

public sealed class WasteRow
{
    public string PropertyCode { get; set; } = "";
    public int CalendarYear { get; set; }
    public string StreamCode { get; set; } = "";
    public decimal Tonnes { get; set; }
}

public sealed class EnergyProjectRow
{
    public string ProjectCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string Title { get; set; } = "";
    public decimal SavingShare { get; set; }
    public decimal Cost { get; set; }
}

public sealed record EnergyFacts(IReadOnlyList<EnergyYearRow> Years, IReadOnlyList<MeterMonthRow> Readings, IReadOnlyList<WasteRow> Waste, IReadOnlyList<EnergyProjectRow> Projects);

public sealed partial class DapperReviewStore
{
    public async Task<EnergyFacts> EnergyAsync(ReviewScope scope, CancellationToken ct)
    {
        var years = await Query<EnergyYearRow>(Scoped + """
            SELECT sp.PropertyCode, e.CalendarYear, e.FloorAreaSqFt, e.EnergyKbtu, e.LimitIntensity, e.LimitFromYear, e.FilingDueDate, CASE WHEN e.FiledDate <= @AsOf THEN e.FiledDate END AS FiledDate
            FROM dw.FactEnergyYear e JOIN sp ON sp.PropertyKey = e.PropertyKey
            WHERE e.CalendarYear < YEAR(@AsOf)
            """, Args(scope), ct);
        var readings = await Query<MeterMonthRow>(Scoped + """
            SELECT sp.PropertyCode, u.MonthStartDate, SUM(u.Consumption) AS Consumption
            FROM dw.FactUtilityReading u JOIN sp ON sp.PropertyKey = u.PropertyKey
            WHERE u.UtilityCode = N'ELECTRIC' AND u.MonthStartDate >= @UtilityFrom AND u.MonthStartDate <= DATEADD(MONTH, -1, @AsOf)
            GROUP BY sp.PropertyCode, u.MonthStartDate
            """, Args(scope), ct);
        var waste = await Query<WasteRow>(Scoped + """
            SELECT sp.PropertyCode, w.CalendarYear, w.StreamCode, w.Tonnes FROM dw.FactWaste w JOIN sp ON sp.PropertyKey = w.PropertyKey WHERE w.CalendarYear < YEAR(@AsOf)
            """, Args(scope), ct);
        var projects = await Query<EnergyProjectRow>(Scoped + """
            SELECT p.ProjectCode, sp.PropertyCode, p.Title, p.SavingShare, p.Cost FROM dw.FactEnergyProject p JOIN sp ON sp.PropertyKey = p.PropertyKey WHERE p.ProposedDate <= @AsOf
            """, Args(scope), ct);
        return new EnergyFacts(years, readings, waste, projects);
    }
}
