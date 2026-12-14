using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>
/// One property's ledger lines for one month, actual and approved budget, as the monitor reads them. The key is internal and never leaves the server; no account is a person and no line is a resident.
/// <c>PeriodStatus</c> is the month's status when the period table has one.
/// </summary>
public sealed record NoiMonthSource(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string? PeriodStatus, IReadOnlyList<FinanceLine> Actuals, IReadOnlyList<FinanceLine> Budget);

/// <summary>
/// The FIN-003 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 28j): the percent of the month's budget NOI that actual NOI falls short by for each severity, the smallest shortfall in
/// money worth a finding, the smallest budget NOI the percent is trusted for, and how many clear readings recover a finding.
/// </summary>
public sealed record NoiBehindBudgetParameters(IReadOnlyList<(string Severity, double Percent)> ShortfallPercent, decimal MaterialityAmount, decimal MinimumBudgetNoi, int RecoveryObservations)
{
    public const string EntityType = "NoiMonth";
    public const string MetricCode = "NOI_BUDGET_VARIANCE_PCT";
    public static readonly IReadOnlyList<(string, double)> DefaultShortfallPercent = [(SeverityLadder.Moderate, 0.05), (SeverityLadder.High, 0.10), (SeverityLadder.Critical, 0.20)];
    public const decimal DefaultMaterialityAmount = 25000m;

    public static NoiBehindBudgetParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("shortfallPct", out var g) ? g : default;
        decimal Money(string name, decimal fallback) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d) && d >= 0 ? d : fallback;
        return new(ParameterJson.Ladder(ladder, DefaultShortfallPercent).Select(x => (x.Severity, x.Threshold)).ToList(), Money("materialityAmount", DefaultMaterialityAmount),
            Money("minimumBudgetNoi", NoiVarianceDefaults.MinimumBudgetNoi), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// FIN-003: a property whose net operating income for the last complete month fell short of its approved budget by a share worth raising. The shortfall is a ratio of sums (budget less actual over budget).
/// A budget NOI under the floor is not trusted for a percent, a shortfall under the materiality amount is not worth raising, a property whose lines span more than one currency is not read, and a month that
/// is not closed or an account with no approved mapping is said on the evidence. The category steps that lowered NOI come from the same bridge the dashboard draws. They say where the difference sits, not why. Pure.
/// </summary>
public static class NoiBehindBudget
{
    public const string RuleCode = "FIN-003";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<NoiMonthSource> rows, NoiBehindBudgetParameters p, DateOnly monthStart)
    {
        var found = new List<Observation>();
        var month = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        foreach (var row in rows)
        {
            var currencies = row.Actuals.Concat(row.Budget).Select(l => l.CurrencyCode).Distinct(StringComparer.Ordinal).ToList();
            if (currencies.Count != 1) continue;
            var at = FinanceCalculator.Totals(row.Actuals);
            var bt = FinanceCalculator.Totals(row.Budget);
            if (!at.HasRows || !bt.HasRows || bt.Noi < p.MinimumBudgetNoi || bt.Noi <= 0m) continue;
            var shortfall = bt.Noi - at.Noi;
            if (shortfall <= 0m || shortfall < p.MaterialityAmount) continue;
            var pct = shortfall / bt.Noi;
            if (ParameterJson.SeverityFor(p.ShortfallPercent, (double)pct) is not { } severity) continue;

            var rung = p.ShortfallPercent.Where(r => r.Severity == severity).Select(r => r.Percent).First();
            var notes = new List<string>();
            if (row.PeriodStatus is not null && row.PeriodStatus != "CLOSED") notes.Add($"The month is {row.PeriodStatus.ToLowerInvariant()}, not closed: the figures are provisional.");
            var unmapped = row.Actuals.Where(l => l.NoiClassCode == NoiClasses.Unmapped).Select(l => l.AccountCode).Distinct().Count();
            if (unmapped > 0) notes.Add($"{unmapped.ToString(CultureInfo.InvariantCulture)} account(s) have no approved mapping and are left out of NOI.");
            var limitation = notes.Count == 0 ? null : string.Join(" ", notes);
            var currency = currencies[0];
            var evidence = new List<EvidenceItem>
            {
                new(NoiBehindBudgetParameters.MetricCode, 1, "Net operating income for the month against its budget", at.Noi, bt.Noi, null, shortfall, bt.Noi, "CURRENCY", month, limitation),
                new(NoiBehindBudgetParameters.MetricCode, 1, "Shortfall as a share of budget NOI", Math.Round(pct, 4, MidpointRounding.AwayFromZero), (decimal)rung, null, shortfall, bt.Noi, "RATIO", month, null),
            };
            foreach (var step in FinanceCalculator.Bridge(row.Actuals, row.Budget).Steps.Where(s => s.NoiImpact < 0m).OrderBy(s => s.NoiImpact).ThenBy(s => s.Label, StringComparer.Ordinal).Take(NoiVarianceDefaults.MaxDrivers))
                evidence.Add(new(NoiBehindBudgetParameters.MetricCode, 1, $"Effect on NOI of {step.Label.ToLowerInvariant()}, a category step of the bridge", step.NoiImpact, null, null, step.NoiImpact, shortfall, "CURRENCY", month, null));
            var pctText = (pct * 100m).ToString("0.#", CultureInfo.InvariantCulture);
            found.Add(new Observation(RuleSignature.Of(RuleCode, NoiBehindBudgetParameters.EntityType, row.PropertyCode + "|" + month, "NOI_BEHIND_BUDGET"), NoiBehindBudgetParameters.EntityType, row.PropertyCode + "|" + month, row.PropertyCode,
                null, row.PropertyKey, severity, $"NOI at {row.PropertyName} is {pctText}% behind budget for {month}",
                $"Net operating income was {currency} {at.Noi.ToString("N0", CultureInfo.InvariantCulture)} against a {currency} {bt.Noi.ToString("N0", CultureInfo.InvariantCulture)} budget for {month}, {currency} {shortfall.ToString("N0", CultureInfo.InvariantCulture)} short; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {(rung * 100).ToString("0.#", CultureInfo.InvariantCulture)}% behind. This says where the difference sits, not why.",
                evidence));
        }
        return found;
    }
}
