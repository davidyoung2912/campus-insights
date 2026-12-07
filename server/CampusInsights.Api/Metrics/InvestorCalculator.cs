namespace CampusInsights.Api.Metrics;

/// <param name="ReportedAsOf">The date of the commitment snapshot that applies, or null when the vehicle has none yet.</param>
public sealed record VehicleFact(Guid VehicleId, string VehicleCode, string VehicleName, string TypeCode, DateOnly? ReportedAsOf, decimal? Committed, decimal? Contributed, string? CurrencyCode,
    decimal IncomeDistributed, decimal CapitalDistributed)
{
    public bool HasPosition => Committed.HasValue && Contributed.HasValue && CurrencyCode is not null;
    public decimal Distributed => IncomeDistributed + CapitalDistributed;
}

public sealed record VehicleResult(VehicleFact Vehicle, MetricValue ContributedShare, MetricValue DistributionsToPaidIn);

/// <summary>Amounts are summed only over vehicles that have a position, and only in one currency; a mix of currencies has no total.</summary>
public sealed record InvestorTotals(MetricValue ContributedShare, MetricValue DistributionsToPaidIn, string? CurrencyCode, decimal? Committed, decimal? Contributed, decimal? Distributed, int VehicleCount,
    int VehiclesWithPosition, bool MixedCurrency);

/// <summary>
/// Investor and ownership calculations. Pure. Both measures are ratios of sums; a vehicle with no commitment snapshot, or with nothing committed or contributed, has no value (never 0).
/// Totals cover only the vehicles with a position, so a vehicle that has distributions but no snapshot cannot inflate the portfolio figure.
/// </summary>
public static class InvestorCalculator
{
    public static MetricValue ContributedShare(VehicleFact v) =>
        v.HasPosition ? MetricValue.Ratio(MetricRegistry.CapitalContributedShare, v.Contributed!.Value, v.Committed!.Value) : MetricValue.Unavailable(MetricRegistry.CapitalContributedShare, UnavailableReason.NoData);

    public static MetricValue DistributionsToPaidIn(VehicleFact v) =>
        v.HasPosition ? MetricValue.Ratio(MetricRegistry.DistributionsToPaidIn, v.Distributed, v.Contributed!.Value) : MetricValue.Unavailable(MetricRegistry.DistributionsToPaidIn, UnavailableReason.NoData);

    /// <summary>The vehicles ordered by code.</summary>
    public static IReadOnlyList<VehicleResult> Vehicles(IReadOnlyList<VehicleFact> facts) =>
        facts.OrderBy(v => v.VehicleCode, StringComparer.Ordinal).Select(v => new VehicleResult(v, ContributedShare(v), DistributionsToPaidIn(v))).ToList();

    public static InvestorTotals Totals(IReadOnlyList<VehicleResult> vehicles)
    {
        var positions = vehicles.Select(v => v.Vehicle).Where(v => v.HasPosition).ToList();
        var currencies = positions.Select(v => v.CurrencyCode!).Distinct(StringComparer.Ordinal).ToList();
        if (positions.Count == 0 || currencies.Count > 1)
            return new InvestorTotals(MetricValue.Unavailable(MetricRegistry.CapitalContributedShare, UnavailableReason.NoData), MetricValue.Unavailable(MetricRegistry.DistributionsToPaidIn, UnavailableReason.NoData),
                null, null, null, null, vehicles.Count, positions.Count, currencies.Count > 1);
        var committed = positions.Sum(v => v.Committed!.Value);
        var contributed = positions.Sum(v => v.Contributed!.Value);
        var distributed = positions.Sum(v => v.Distributed);
        return new InvestorTotals(MetricValue.Ratio(MetricRegistry.CapitalContributedShare, contributed, committed), MetricValue.Ratio(MetricRegistry.DistributionsToPaidIn, distributed, contributed),
            currencies[0], committed, contributed, distributed, vehicles.Count, positions.Count, false);
    }
}
