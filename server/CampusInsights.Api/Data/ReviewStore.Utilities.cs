namespace CampusInsights.Api.Data;

// Utilities: what the review reads.

public sealed class UtilityRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string UtilityCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public decimal Consumption { get; set; }
    public decimal Cost { get; set; }
    public bool IsEstimated { get; set; }
    public int DegreeDays { get; set; }
}

public sealed class OccupiedMonthRow
{
    public DateOnly MonthStartDate { get; set; }
    public int OccupiedBeds { get; set; }
}

public sealed class OverageRow
{
    public string OverageCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string UtilityCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public decimal CapQuantity { get; set; }
    public decimal ActualQuantity { get; set; }
    public decimal OverageAmount { get; set; }
    public int AccountCount { get; set; }
}

public sealed class TariffRow
{
    public string UtilityCode { get; set; } = "";
    public DateOnly EffectiveFromDate { get; set; }
    public decimal LowRate { get; set; }
    public decimal HighRate { get; set; }
}

public sealed record UtilityFacts(IReadOnlyList<UtilityRow> Readings, IReadOnlyList<OccupiedMonthRow> Occupied, IReadOnlyList<OverageRow> Overage, IReadOnlyList<TariffRow> Tariffs);

public sealed partial class DapperReviewStore
{
    public async Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var readings = await Query<UtilityRow>(Scoped + """
            SELECT sp.PropertyCode, b.BuildingCode, u.UtilityCode, u.MonthStartDate, u.Consumption, u.Cost, u.IsEstimated, u.DegreeDays
            FROM dw.FactUtilityReading u JOIN sp ON sp.PropertyKey = u.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            WHERE u.MonthStartDate >= @UtilityFrom AND u.MonthStartDate < @AsOf
            """, args, ct);
        var occupied = await Query<OccupiedMonthRow>(Scoped + """
            SELECT x.MonthStartDate, SUM(x.OccupiedBeds) AS OccupiedBeds
            FROM(SELECT d.MonthStartDate, o.PropertyKey, MAX(o.PhysicalOccupiedBeds) AS OccupiedBeds
                 FROM dw.FactPropertyOperatingSnapshot o JOIN dw.DimDate d ON d.DateKey = o.SnapshotDateKey JOIN sp ON sp.PropertyKey = o.PropertyKey
                 WHERE d.DateValue >= @UtilityFrom AND d.DateValue < @AsOf GROUP BY d.MonthStartDate, o.PropertyKey) x
            GROUP BY x.MonthStartDate
            """, args, ct);
        var overage = await Query<OverageRow>(Scoped + """
            SELECT o.OverageCode, sp.PropertyCode, b.BuildingCode, o.UtilityCode, o.MonthStartDate, o.CapQuantity, o.ActualQuantity, o.OverageAmount, o.AccountCount
            FROM dw.FactUtilityOverage o JOIN sp ON sp.PropertyKey = o.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = o.BuildingKey WHERE o.MonthStartDate < @AsOf
            """, args, ct);
        var tariffs = await Query<TariffRow>(Scoped + """
            SELECT t.UtilityCode, t.EffectiveFromDate, MIN(t.UnitRate) AS LowRate, MAX(t.UnitRate) AS HighRate
            FROM dw.FactUtilityTariff t JOIN sp ON sp.PropertyKey = t.PropertyKey WHERE t.EffectiveFromDate <= @AsOf GROUP BY t.UtilityCode, t.EffectiveFromDate
            """, args, ct);
        return new UtilityFacts(readings, occupied, overage, tariffs);
    }
}
