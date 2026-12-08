using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values of the drawer's calculating tools. UNTUNED; listed in docs/kpi-fixtures.md section 27.</summary>
public static class ToolParameters
{
    /// <summary>The funnel back-solver's starting number of further leases.</summary>
    public const int DefaultMoreLeases = 25;

    /// <summary>The rent tool's starting number of beds given the concession.</summary>
    public const int DefaultOfferBeds = 20;

    public const string PaceTargetBasis =
        "Beds still to lease are the target less net leased beds at the latest pace snapshot of the next term to start. The rate needed spreads them evenly over the weeks left. " +
        "The projection is the leasing pace baseline shown on Analysis; this tool makes no forecast of its own.";

    public const string NetRentBasis =
        "Net monthly rent is the offered rent less the one-off concession spread over the months of the lease. Extra beds are those whose rent after the same concession adds up to what the concession gave away. " +
        "It assumes the extra beds would not lease without it, and ignores timing, cancellations and other costs.";

    public const string FunnelBasis =
        "Straight-line: leases divided by the share of applications that lease, then by the share of prospects who apply, rounded up. It assumes conversion stays the same however many prospects there are.";

    /// <summary>The value tool's starting change in NOI.</summary>
    public const decimal DefaultNoiChangePercent = 5m;

    /// <summary>The variance commentary's starting number of accounts.</summary>
    public const int DefaultNoteAccounts = 5;

    /// <summary>The turn capacity tool's starting number of crews; the data records none.</summary>
    public const int DefaultCrews = 2;

    /// <summary>The share of the source channel's spend the channel tool moves until an amount is typed.</summary>
    public const decimal DefaultShiftShare = 0.10m;

    /// <summary>The most exceptions, and actions, a visit sheet lists.</summary>
    public const int VisitListLimit = 8;

    /// <summary>The deadline tool's windows, in days; the second is the starting one.</summary>
    public static readonly IReadOnlyList<int> DeadlineWindows = [30, 60, 90];
    public const int DefaultDeadlineDays = 60;

    /// <summary>The most items the deadline list writes out.</summary>
    public const int DeadlineListLimit = 25;

    public const string CompareBasis = "Each column is that property's own figures from the same services the dashboards use. No total or average is made across them.";
}

/// <summary>Pure arithmetic of the calculating tools, over figures the governed services returned. A figure that cannot be worked out has no value and a reason, never 0.</summary>
public static partial class ToolCalculators
{
    private const string NoData = nameof(UnavailableReason.NoData);
    private const string ZeroDenominator = nameof(UnavailableReason.ZeroDenominator);

    private static ToolFactData Fact(string key, string label, string unit, decimal? value, string reason = NoData) => new(key, label, unit, value, value is null ? reason : null);

    private static ToolComparisonLineData Line(string key, string label, string unit, decimal? @base, decimal? scenario) =>
        new(key, label, unit, @base, scenario, @base.HasValue && scenario.HasValue ? scenario - @base : null);

    private static string N0(decimal v) => v.ToString("#,##0", CultureInfo.InvariantCulture);
    private static string N1(decimal v) => v.ToString("#,##0.#", CultureInfo.InvariantCulture);
    private static string Money(decimal v, string currency) => $"{v.ToString("#,##0.##", CultureInfo.InvariantCulture)} {currency}";
    private static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private static decimal? Typed(IReadOnlyDictionary<string, decimal> inputs, string key) => inputs.TryGetValue(key, out var v) ? v : null;

    public static ToolResultData PaceTarget(DateOnly asOf, PaceForecast? forecast, PaceSeries? current, PaceSeries? prior, IReadOnlyDictionary<string, decimal> inputs)
    {
        var typed = Typed(inputs, "targetBeds");
        decimal? net = forecast?.CurrentNet, target = typed ?? forecast?.Target, remaining = null, weeks = null, needed = null, recent = null, lastYear = null;
        var working = new List<string>();
        if (forecast is null) working.Add("No upcoming term has a pace snapshot on or before the as-of date, so there is nothing to count down to.");
        else
        {
            var daysLeft = forecast.TermStart.DayNumber - asOf.DayNumber;
            remaining = Math.Max(0m, target!.Value - net!.Value);
            weeks = Math.Max(0, daysLeft) / 7m;
            needed = daysLeft > 0 ? remaining / weeks : null;
            working.Add($"The {forecast.YearCode} term starts on {Day(forecast.TermStart)}, {N0(Math.Max(0, daysLeft))} days after {Day(asOf)}.");
            working.Add($"{N0(target.Value)} target beds less {N0(net.Value)} net leased leaves {N0(remaining.Value)}. The latest snapshot is {N0(forecast.DaysBefore)} days before term start.");
            if (needed is { } n) working.Add($"{N0(remaining.Value)} beds over {N1(weeks.Value)} weeks is {N1(n)} a week.");

            var before = current?.Points.Where(p => p.DaysBefore > forecast.DaysBefore).OrderBy(p => p.DaysBefore).FirstOrDefault();
            if (before is not null)
            {
                var span = (before.DaysBefore - forecast.DaysBefore) / 7m;
                recent = (net.Value - before.Net) / span;
                working.Add($"Recent rate: {N0(net.Value)} less {N0(before.Net)} at the snapshot before, over {N1(span)} weeks.");
            }
            var then = prior?.Points.FirstOrDefault(p => p.DaysBefore == forecast.DaysBefore);
            var end = prior?.Points.FirstOrDefault(p => p.DaysBefore == 0);
            if (forecast.DaysBefore > 0 && then is not null && end is not null)
            {
                var span = forecast.DaysBefore / 7m;
                lastYear = (end.Net - then.Net) / span;
                working.Add($"Last year ({prior!.YearCode}): {N0(end.Net)} at term start less {N0(then.Net)} at the same point, over {N1(span)} weeks.");
            }
        }
        var projected = forecast?.ForecastNet;
        return new ToolResultData("pace-target", typed is not null, null,
            [new ToolInputValueData("targetBeds", target, typed is null)],
            [
                Fact("net-leased", "Net leased beds", "BEDS", net),
                Fact("target", "Target beds", "BEDS", target),
                Fact("remaining", "Beds still to lease", "BEDS", remaining),
                Fact("weeks-left", "Weeks to term start", "SCORE", weeks),
                Fact("needed-per-week", "Needed a week", "SCORE", needed, forecast is null ? NoData : ZeroDenominator),
                Fact("recent-per-week", "Recent weekly rate", "SCORE", recent),
                Fact("last-year-per-week", "Last year, same weeks", "SCORE", lastYear),
                Fact("projected", "Baseline projection at term start", "BEDS", projected),
                Fact("projected-gap", "Projection less target", "BEDS", projected - target),
            ],
            null, null, working, ToolParameters.PaceTargetBasis);
    }

    public static ToolResultData NetRent(MetricValue averageRent, MetricValue effectiveRent, MetricValue concessionRate, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var typedRent = Typed(inputs, "monthlyRent");
        var rent = typedRent ?? (averageRent.Value is { } a ? (decimal?)Math.Round(a, 2) : null);
        var concession = Typed(inputs, "concession") ?? 0m;
        var months = Typed(inputs, "termMonths") ?? ScenarioParameters.TermMonths;
        var beds = Typed(inputs, "offerBeds") ?? ToolParameters.DefaultOfferBeds;
        decimal? net = null, rate = null, cost = null, extra = null;
        var working = new List<string>();
        if (rent is not { } r) working.Add("There is no average rent for this scope. Type the rent offered to work the offer out.");
        else
        {
            var lease = r * months;
            if (concession > lease) throw ApiException.Invalid("The concession must not be more than the rent over the whole lease.");
            net = r - concession / months;
            rate = concession / lease;
            cost = concession * beds;
            extra = lease > concession ? Math.Ceiling(cost.Value / (lease - concession)) : null;
            working.Add($"{Money(r, currency)} less {Money(concession, currency)} over {N0(months)} months is {Money(Math.Round(net.Value, 2), currency)} a month.");
            working.Add($"{N0(beds)} beds given {Money(concession, currency)} each is {Money(cost.Value, currency)}.");
            if (extra is { } x) working.Add($"Each extra bed brings {Money(lease - concession, currency)} over the lease, so {N0(x)} cover it.");
        }
        var offerReason = rent is null ? NoData : ZeroDenominator;
        return new ToolResultData("net-rent", inputs.Count > 0, currency,
            [
                new ToolInputValueData("monthlyRent", rent, typedRent is null),
                new ToolInputValueData("concession", concession, !inputs.ContainsKey("concession")),
                new ToolInputValueData("termMonths", months, !inputs.ContainsKey("termMonths")),
                new ToolInputValueData("offerBeds", beds, !inputs.ContainsKey("offerBeds")),
            ],
            [
                Fact("concession-cost", "Concession across these beds", "CURRENCY", cost, offerReason),
                Fact("extra-beds", "Extra beds to earn it back", "BEDS", extra, offerReason),
            ],
            new ToolComparisonData("Scope today", "This offer",
            [
                Line("monthly-rent", "Monthly rent", "CURRENCY", averageRent.Value, rent),
                Line("net-rent", "Net monthly rent", "CURRENCY", effectiveRent.Value, net),
                Line("concession-rate", "Concession rate", "PERCENT", concessionRate.Value, rate),
            ]),
            null, working, ToolParameters.NetRentBasis);
    }

    public static ToolResultData FunnelBack(MetricValue leadToApplication, MetricValue applicationToLease, DateOnly from, DateOnly to, IReadOnlyDictionary<string, decimal> inputs)
    {
        var leases = Typed(inputs, "leases") ?? ToolParameters.DefaultMoreLeases;
        var typedLead = Typed(inputs, "leadToApplicationPercent");
        var typedApp = Typed(inputs, "applicationToLeasePercent");

        // From the sums, not the rounded ratio, so a whole answer is not rounded up by a stray decimal.
        static decimal? FromSums(decimal? count, MetricValue m) => count is { } c && m is { Numerator: > 0, Denominator: { } d } ? Math.Ceiling(c * d / m.Numerator!.Value) : null;
        static decimal? FromPercent(decimal? count, decimal percent) => count is { } c ? Math.Ceiling(c * 100m / percent) : null;

        var baseApplications = FromSums(leases, applicationToLease);
        var baseProspects = FromSums(baseApplications, leadToApplication);
        var applications = typedApp is { } a ? FromPercent(leases, a) : baseApplications;
        var prospects = typedLead is { } l ? FromPercent(applications, l) : FromSums(applications, leadToApplication);

        var working = new List<string> { $"Recent rates are from prospects and applications between {Day(from)} and {Day(to)} whose window has closed." };
        var appRate = typedApp ?? applicationToLease.Value * 100m;
        var leadRate = typedLead ?? leadToApplication.Value * 100m;
        if (applications is { } ap && appRate is { } ar) working.Add($"{N0(leases)} leases at {N1(ar)}% of applications leasing needs {N0(ap)} applications.");
        if (prospects is { } pr && leadRate is { } lr) working.Add($"{N0(applications!.Value)} applications at {N1(lr)}% of prospects applying needs {N0(pr)} prospects.");
        if (applications is null || prospects is null) working.Add("A rate has no value or is zero, so the count behind it cannot be worked out. Type a rate to try one.");

        return new ToolResultData("funnel-back", typedLead is not null || typedApp is not null, null,
            [
                new ToolInputValueData("leases", leases, !inputs.ContainsKey("leases")),
                new ToolInputValueData("leadToApplicationPercent", Rounded(leadRate), typedLead is null),
                new ToolInputValueData("applicationToLeasePercent", Rounded(appRate), typedApp is null),
            ],
            [
                Fact("lead-to-application", "Prospects who apply, recent", "PERCENT", leadToApplication.Value, leadToApplication.Reason?.ToString() ?? NoData),
                Fact("application-to-lease", "Applications that lease, recent", "PERCENT", applicationToLease.Value, applicationToLease.Reason?.ToString() ?? NoData),
            ],
            new ToolComparisonData("Recent rates", "Your rates",
            [
                Line("applications", "Applications needed", "COUNT", baseApplications, applications),
                Line("prospects", "Prospects needed", "COUNT", baseProspects, prospects),
            ]),
            null, working, ToolParameters.FunnelBasis);

        static decimal? Rounded(decimal? v) => v is { } x ? Math.Round(x, 1) : null;
    }

    public static ToolResultData WhatIf(ScenarioResult r, IReadOnlyDictionary<string, decimal> inputs)
    {
        var working = new List<string>
        {
            $"Pace shift {N1(r.Input.PaceShiftPoints)} points, rent change {N1(r.Input.RentChangePercent)}%, {N0(r.Input.OfflineBeds)} beds offline.",
            $"Rent over the term counts {ScenarioParameters.TermMonths} months.",
        };
        if (r.AcademicYearCode is { } year) working.Insert(0, $"Built on the leasing pace baseline for the {year} term.");
        return new ToolResultData("whatif", true, r.CurrencyCode,
            [
                new ToolInputValueData("paceShiftPoints", r.Input.PaceShiftPoints, !inputs.ContainsKey("paceShiftPoints")),
                new ToolInputValueData("rentChangePercent", r.Input.RentChangePercent, !inputs.ContainsKey("rentChangePercent")),
                new ToolInputValueData("offlineBeds", r.Input.OfflineBeds, !inputs.ContainsKey("offlineBeds")),
            ],
            [],
            new ToolComparisonData("Baseline", "Scenario", r.Lines.Select(l => new ToolComparisonLineData(l.Key, l.Label, l.Unit, l.Base, l.Scenario, l.Delta)).ToList()),
            null, working, ScenarioParameters.Basis);
    }

    /// <summary>One property's column in the comparison. A part that is null was not available for it.</summary>
    public sealed record CompareColumn(string PropertyName, OccupancyMetricSet Occupancy, LeasingMetricSet? Leasing, RentPropertyResult? Rent);

    public static ToolResultData Compare(DateOnly asOf, string? yearCode, string currency, IReadOnlyList<CompareColumn> columns)
    {
        ToolTableRowData Row(string key, string label, string unit, Func<CompareColumn, decimal?> value) => new(key, label, unit, columns.Select(value).ToList());
        var working = new List<string> { $"Occupancy and rent as of {Day(asOf)}." };
        working.Add(yearCode is null ? "No coming term was found, so the leasing rows have no value." : $"Leasing rows are for the {yearCode} term at the latest pace snapshot.");
        return new ToolResultData("compare", false, currency, [], [], null,
            new ToolTableData("Properties side by side", columns.Select(c => c.PropertyName).ToList(),
            [
                Row("physical-occupancy", "Physical occupancy", "PERCENT", c => c.Occupancy.PhysicalOccupancy.Value),
                Row("leased-occupancy", "Leased occupancy", "PERCENT", c => c.Occupancy.LeasedOccupancy.Value),
                Row("available-beds", "Available beds", "BEDS", c => c.Occupancy.AvailableBeds.Value),
                Row("net-leased", "Net leased beds", "BEDS", c => c.Leasing?.NetLeasedBeds.Value),
                Row("leasing-pace", "Leasing pace", "PERCENT", c => c.Leasing?.LeasingPace.Value),
                Row("average-rent", "Average monthly rent", "CURRENCY", c => c.Rent?.AverageRent.Value),
                Row("concession-rate", "Concession rate", "PERCENT", c => c.Rent?.ConcessionRate.Value),
            ]),
            working, ToolParameters.CompareBasis);
    }
}
