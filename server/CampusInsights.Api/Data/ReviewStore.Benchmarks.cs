using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Data;

// Benchmark workbench (V5d): one governed measure for every property in scope, month by month, as the two sums it is a ratio of.

public sealed class BenchmarkRow
{
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string RegionName { get; set; } = "";
    public DateOnly MonthStart { get; set; }
    public decimal Numerator { get; set; }
    public decimal Denominator { get; set; }
}

public sealed partial class DapperReviewStore
{
    /// <summary>Occupancy takes each property's last snapshot of a month; NOI margin takes complete months only.</summary>
    public Task<IReadOnlyList<BenchmarkRow>> BenchmarkAsync(ReviewScope scope, string measureCode, CancellationToken ct)
    {
        const string occupancy = """
            , x AS(SELECT tr.PropertyKey, DATEFROMPARTS(YEAR(tr.SnapshotDate), MONTH(tr.SnapshotDate), 1) AS MonthStart, tr.PhysicalOccupiedBeds, tr.LeasedBeds, tr.RentableBeds,
                          ROW_NUMBER() OVER(PARTITION BY tr.PropertyKey, YEAR(tr.SnapshotDate), MONTH(tr.SnapshotDate) ORDER BY tr.SnapshotDate DESC) AS rn
                   FROM sem.fnOccupancyTrend(DATEADD(MONTH, -13, @AsOf), @AsOf) tr JOIN sp ON sp.PropertyKey = tr.PropertyKey)
            SELECT sp.PropertyCode, sp.PropertyName, r.RegionName, x.MonthStart,
                   CAST(CASE WHEN @Measure = N'PHYSICAL_OCCUPANCY' THEN x.PhysicalOccupiedBeds ELSE x.LeasedBeds END AS DECIMAL(19,4)) AS Numerator,
                   CAST(x.RentableBeds AS DECIMAL(19,4)) AS Denominator
            FROM x JOIN sp ON sp.PropertyKey = x.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = sp.PropertyKey JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            WHERE x.rn = 1
            """;
        const string margin = """
            SELECT sp.PropertyCode, sp.PropertyName, r.RegionName, d.MonthStartDate AS MonthStart,
                   SUM(CASE WHEN a.IsOperatingRevenue = 1 THEN ft.Amount WHEN a.IsContraRevenue = 1 THEN -ft.Amount WHEN a.IsOperatingExpense = 1 THEN -ft.Amount ELSE 0 END) AS Numerator,
                   SUM(CASE WHEN a.IsOperatingRevenue = 1 THEN ft.Amount WHEN a.IsContraRevenue = 1 THEN -ft.Amount ELSE 0 END) AS Denominator
            FROM dw.FactFinancialTransaction ft
            JOIN sp ON sp.PropertyKey = ft.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = sp.PropertyKey JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            JOIN dw.DimAccount a ON a.AccountKey = ft.AccountKey
            JOIN dw.DimDate d ON d.DateKey = ft.AccountingDateKey
            WHERE d.MonthStartDate >= DATEADD(MONTH, -13, DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)) AND d.MonthStartDate < DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)
            GROUP BY sp.PropertyCode, sp.PropertyName, r.RegionName, d.MonthStartDate
            """;
        var sql = measureCode == BenchmarkReviews.NoiMargin ? margin : occupancy;
        var args = new Dapper.DynamicParameters(Args(scope));
        args.Add("Measure", measureCode);
        return Query<BenchmarkRow>(Scoped + sql, args, ct);
    }
}
