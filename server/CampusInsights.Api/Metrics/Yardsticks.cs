using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 28).</summary>
public static class YardstickParameters
{
    /// <summary>A shortfall of at most this many percentage points still reads as on track; up to the second it is one to watch; beyond that it is behind.</summary>
    public const decimal OnTrackPoints = 0.5m;
    public const decimal BehindPoints = 2m;

    /// <summary>The same two bands for amounts and ratios, as a share of the yardstick.</summary>
    public const decimal OnTrackShare = 0.01m;
    public const decimal BehindShare = 0.05m;

    public const decimal WorkOrderSla = 0.90m;
    public const decimal ReadyByDate = 0.95m;
    public const decimal VendorSla = 0.90m;
    public const decimal CancellationCeiling = 0.05m;
    public const decimal DelinquencyCeiling = 0.05m;
    public const decimal ObligationCompletion = 0.95m;
}

public static class YardstickSources
{
    public const string Target = "TARGET";
    public const string Standard = "STANDARD";
    public const string Budget = "BUDGET";
    public const string PriorYear = "PRIOR_YEAR";
    public const string None = "NONE";
}

public static class YardstickStatuses
{
    public const string Behind = "BEHIND";
    public const string Watch = "WATCH";
    public const string OnTrack = "ON_TRACK";
    public const string None = "NONE";

    /// <summary>Worst first.</summary>
    public static int Rank(string status) => status switch { Behind => 0, Watch => 1, OnTrack => 2, _ => 3 };
}

/// <summary>One property's part of a ratio, and its approved annual target in percent (0 to 100) when it has one.</summary>
public sealed record TargetPart(decimal? Numerator, decimal? Denominator, decimal? TargetPercent);

/// <summary>
/// What a figure is measured against, in this order: an approved annual target, an operating standard, the budget, last year, or nothing, which is said. Pure. The words are written here so
/// that every screen says the same thing.
/// </summary>
public static class Yardsticks
{
    private static readonly IReadOnlyDictionary<string, (decimal Value, bool HigherIsBetter)> Standards = new Dictionary<string, (decimal, bool)>(StringComparer.Ordinal)
    {
        [MetricRegistry.WorkOrderSlaCompliance] = (YardstickParameters.WorkOrderSla, true),
        [MetricRegistry.ReadyByDateRate] = (YardstickParameters.ReadyByDate, true),
        [MetricRegistry.VendorSlaCompliance] = (YardstickParameters.VendorSla, true),
        [MetricRegistry.CancellationRate] = (YardstickParameters.CancellationCeiling, false),
        [MetricRegistry.DelinquentRate] = (YardstickParameters.DelinquencyCeiling, false),
        [MetricRegistry.PartnershipObligationCompletion] = (YardstickParameters.ObligationCompletion, true),
        [MetricRegistry.LegalObligationCompletion] = (YardstickParameters.ObligationCompletion, true),
        [MetricRegistry.DebtServiceCoverage] = (AssetInvestmentParameters.DscrCovenant, true),
    };

    private static string One(decimal v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    private static string Percent(decimal share) => One(share * 100m) + "%";

    /// <param name="shortfall">How far the wrong side of the yardstick; zero or less is the right side.</param>
    private static string Status(decimal shortfall, decimal onTrack, decimal behind) =>
        shortfall <= onTrack ? YardstickStatuses.OnTrack : shortfall <= behind ? YardstickStatuses.Watch : YardstickStatuses.Behind;

    private static KpiYardstick Nothing(string text = "No target set") => new(YardstickSources.None, YardstickStatuses.None, text);

    /// <summary>
    /// A ratio against approved targets over several properties: only properties with both a value and a target are compared, and the target is weighted by the ratio's own denominator.
    /// A metric with no such property is returned unchanged. The target bar is set only when every property with a value has a target, so it never compares two different groups.
    /// </summary>
    public static KpiMetric WithTargets(KpiMetric metric, IReadOnlyList<TargetPart> parts)
    {
        var valued = parts.Where(p => p is { Numerator: not null, Denominator: > 0m }).ToList();
        var matched = valued.Where(p => p.TargetPercent is not null).ToList();
        var beds = matched.Sum(p => p.Denominator!.Value);
        if (metric.Value is null || beds <= 0m) return metric;
        var actual = matched.Sum(p => p.Numerator!.Value) / beds;
        var target = matched.Sum(p => p.TargetPercent!.Value / 100m * p.Denominator!.Value) / beds;
        var points = (actual - target) * 100m;
        var whole = matched.Count == valued.Count;
        var words = Math.Abs(points) < 0.05m ? $"On the approved target of {Percent(target)}" : $"{One(Math.Abs(points))} points {(points > 0m ? "above" : "below")} the approved target of {Percent(target)}";
        if (!whole) words += $", over the {matched.Count} of {valued.Count} properties that have one";
        return metric with
        {
            TargetValue = whole ? target : null,
            Yardstick = new KpiYardstick(YardstickSources.Target, Status(-points, YardstickParameters.OnTrackPoints, YardstickParameters.BehindPoints), words, target),
        };
    }

    /// <summary>The yardstick and owner of one figure. A target already applied is kept.</summary>
    public static KpiMetric Fill(KpiMetric m)
    {
        var owner = MetricRegistry.TryGet(m.Code, out var definition) ? definition!.OwnerRoleCode : null;
        m = m with { OwnerRoleCode = owner };
        if (m.Yardstick is not null) return m;
        if (m.Value is not { } value) return m with { Yardstick = Nothing("No value to compare") };

        if (m.Code == MetricRegistry.TargetAttainment)
        {
            var gap = (value - 1m) * 100m;
            var words = Math.Abs(gap) < 0.05m ? "On the leasing target" : $"{One(Math.Abs(gap))} points {(gap > 0m ? "above" : "short of")} the leasing target";
            return m with { TargetValue = 1m, Yardstick = new KpiYardstick(YardstickSources.Target, Status(-gap, YardstickParameters.OnTrackPoints, YardstickParameters.BehindPoints), words, 1m) };
        }

        if (Standards.TryGetValue(m.Code, out var standard))
        {
            var difference = value - standard.Value;
            var shortfall = standard.HigherIsBetter ? -difference : difference;
            var percent = m.Unit == "PERCENT";
            var status = percent
                ? Status(shortfall * 100m, YardstickParameters.OnTrackPoints, YardstickParameters.BehindPoints)
                : Status(shortfall / standard.Value, YardstickParameters.OnTrackShare, YardstickParameters.BehindShare);
            var side = difference > 0m ? "above" : "below";
            var shown = percent ? Percent(standard.Value) : standard.Value.ToString("0.00", CultureInfo.InvariantCulture);
            var size = percent ? $"{One(Math.Abs(difference) * 100m)} points" : Math.Abs(difference).ToString("0.00", CultureInfo.InvariantCulture);
            var name = m.Code == MetricRegistry.DebtServiceCoverage ? "covenant" : "standard";
            var words = difference == 0m ? $"On the {name} of {shown} (starting value)" : $"{size} {side} the {name} of {shown} (starting value)";
            return m with { TargetValue = standard.Value, Yardstick = new KpiYardstick(YardstickSources.Standard, status, words, standard.Value) };
        }

        if (m is { VarianceUnit: "CURRENCY", ComparisonLabel: "budget", Variance: { } amount, PriorValue: { } budget } && budget != 0m)
        {
            var share = Math.Abs(amount / budget);
            var shortfall = m.Favorability == "UNFAVORABLE" ? share : 0m;
            var words = amount == 0m ? "On budget" : $"{Percent(share)} {(amount > 0m ? "above" : "below")} budget";
            return m with { Yardstick = new KpiYardstick(YardstickSources.Budget, Status(shortfall, YardstickParameters.OnTrackShare, YardstickParameters.BehindShare), words, budget) };
        }

        if (m is { VarianceUnit: "PERCENT_POINTS", Variance: { } delta })
        {
            var shortfall = m.Favorability == "UNFAVORABLE" ? Math.Abs(delta) : 0m;
            var words = m.Trend == "FLAT" ? "Level with last year" : $"{One(Math.Abs(delta))} points {(delta > 0m ? "above" : "below")} last year";
            return m with { Yardstick = new KpiYardstick(YardstickSources.PriorYear, Status(shortfall, YardstickParameters.OnTrackPoints, YardstickParameters.BehindPoints), words, m.PriorValue) };
        }

        return m with { Yardstick = Nothing() };
    }

    public static DashboardData Fill(DashboardData data)
    {
        static IReadOnlyList<KpiCard> Cards(IReadOnlyList<KpiCard> cards) => cards.Select(c => c with { Metric = Fill(c.Metric) }).ToList();
        return data with { Kpis = Cards(data.Kpis), Widgets = data.Widgets.Select(w => w.Kpis is { } k ? w with { Kpis = Cards(k) } : w).ToList() };
    }

    /// <summary>Applies approved targets to every card of one measure, in the strip and in any widget.</summary>
    public static DashboardData WithTargets(DashboardData data, string metricCode, IReadOnlyList<TargetPart> parts)
    {
        IReadOnlyList<KpiCard> Cards(IReadOnlyList<KpiCard> cards) => cards.Select(c => c.Metric.Code == metricCode ? c with { Metric = WithTargets(c.Metric, parts) } : c).ToList();
        return data with { Kpis = Cards(data.Kpis), Widgets = data.Widgets.Select(w => w.Kpis is { } k ? w with { Kpis = Cards(k) } : w).ToList() };
    }
}
