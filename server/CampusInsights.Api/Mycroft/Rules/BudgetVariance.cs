using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>
/// A property's operating expense for one month: the approved budget and what has been posted so far (accounting dates up to the as-of date), in the property's currency, with the number of ledger lines left
/// out for want of an approved account mapping and the month's period status (null when the period table has none). The property key is internal.
/// </summary>
public sealed record ExpenseMonthRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string CurrencyCode, decimal BudgetAmount, decimal ActualToDate, int UnmappedLines, string? PeriodStatus);

/// <summary>
/// The FIN-001 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 50): the percent over budget that makes each severity, the smallest variance in money worth a finding (materiality), the smallest
/// monthly budget the percent is trusted for, and how many clear readings recover it.
/// </summary>
public sealed record BudgetVarianceParameters(IReadOnlyList<(string Severity, double Percent)> VariancePercent, decimal MaterialityAmount, decimal MinimumBudget, int RecoveryObservations)
{
    public const string EntityType = "ExpenseMonth";
    public const string MetricCode = "BUDGET_VARIANCE";

    public static readonly IReadOnlyList<(string, double)> DefaultVariancePercent = [(SeverityLadder.Moderate, 0.05), (SeverityLadder.High, 0.10), (SeverityLadder.Critical, 0.20)];
    public const decimal DefaultMaterialityAmount = 25000m;
    public const decimal DefaultMinimumBudget = 50000m;
    public const int DefaultRecoveryObservations = 2;

    public static BudgetVarianceParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("variancePct", out var g) ? g : default;
        decimal Money(string name, decimal fallback) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d) && d >= 0 ? d : fallback;
        return new(ParameterJson.Ladder(ladder, DefaultVariancePercent).Select(x => (x.Severity, x.Threshold)).ToList(), Money("materialityAmount", DefaultMaterialityAmount),
            Money("minimumBudget", DefaultMinimumBudget), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// FIN-001, actual against budget (plan Appendix A). Operating expense posted so far this month, compared with the whole month's approved budget: a month that has already spent more than it may is a finding,
/// whatever is still to come. The variance is a ratio of sums (variance over budget). A budget under the minimum is not trusted for a percent, and a variance under the materiality amount is not worth raising.
/// A month that is not closed, or ledger lines with no account mapping, are said on the evidence: the reading is provisional, never silently complete. Pure.
/// </summary>
public static class BudgetVariance
{
    public const string RuleCode = "FIN-001";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<ExpenseMonthRow> rows, BudgetVarianceParameters p, DateOnly monthStart)
    {
        var found = new List<Observation>();
        var month = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        foreach (var row in rows)
        {
            if (row.BudgetAmount < p.MinimumBudget || row.BudgetAmount <= 0) continue;
            var variance = row.ActualToDate - row.BudgetAmount;
            if (variance <= 0 || variance < p.MaterialityAmount) continue;
            var pct = variance / row.BudgetAmount;
            var severity = ParameterJson.SeverityFor(p.VariancePercent, (double)pct);
            if (severity is null) continue;

            var rung = p.VariancePercent.Where(r => r.Severity == severity).Select(r => r.Percent).First();
            var notes = new List<string>();
            if (row.PeriodStatus is not null && row.PeriodStatus != "CLOSED") notes.Add($"The month is {row.PeriodStatus.ToLowerInvariant()}, not closed: the figures are provisional.");
            if (row.UnmappedLines > 0) notes.Add($"{row.UnmappedLines.ToString(CultureInfo.InvariantCulture)} ledger line(s) have no approved account mapping and are left out.");
            var limitation = notes.Count == 0 ? null : string.Join(" ", notes);
            var evidence = new List<EvidenceItem>
            {
                new(BudgetVarianceParameters.MetricCode, 1, "Operating expense to date against the month's budget", row.ActualToDate, row.BudgetAmount, null, variance, row.BudgetAmount, "CURRENCY", month, limitation),
                new(BudgetVarianceParameters.MetricCode, 1, "Percent over budget", Math.Round(pct, 4, MidpointRounding.AwayFromZero), (decimal)rung, null, variance, row.BudgetAmount, "RATIO", month, null),
            };
            var pctText = (pct * 100m).ToString("0.#", CultureInfo.InvariantCulture);
            found.Add(new Observation(RuleSignature.Of(RuleCode, BudgetVarianceParameters.EntityType, row.PropertyCode + "|" + month, "OVER_BUDGET"), BudgetVarianceParameters.EntityType, row.PropertyCode + "|" + month, row.PropertyCode,
                null, row.PropertyKey, severity, $"Operating expense at {row.PropertyName} is {pctText}% over this month's budget",
                $"{row.CurrencyCode} {row.ActualToDate.ToString("N0", CultureInfo.InvariantCulture)} has been posted against a {row.CurrencyCode} {row.BudgetAmount.ToString("N0", CultureInfo.InvariantCulture)} budget for {month}; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {(rung * 100).ToString("0.#", CultureInfo.InvariantCulture)}% over.",
                evidence));
        }
        return found;
    }
}
