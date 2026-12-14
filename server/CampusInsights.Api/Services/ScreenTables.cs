using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Services;

/// <summary>A screen's table as the service behind that screen builds it, before any view is applied.</summary>
public sealed record ScreenTable(string Title, string Source, DateOnly AsOf, string Scope, string Status, IReadOnlyList<string> Warnings, IReadOnlyList<string> Notes,
    IReadOnlyList<TableColumn> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows);

public interface IScreenTables
{
    /// <summary>The table for a spec that <see cref="ScreenTableCatalog.Handles"/>, under the caller's own scope and permissions (the same service calls the screen makes).</summary>
    Task<ScreenTable> BuildAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct);
}

/// <summary>
/// The tables of screens that are not dashboard widgets (P7): forecast versions and accuracy, the underwriting comparison, KPI by property, partner commitments and the exception rules.
/// Each reads through the service or store its screen uses, with the caller's id, so an export holds nothing the screen would not show. Amounts in more than one currency are never added.
/// </summary>
public sealed class ScreenTables(IForecastVersionStore versions, IForecastAccuracyService accuracy, IDevelopmentService development, IDevelopmentGateStore gates, IKpiService kpis,
    IPartnerWorkService partnerWork, IExceptionRuleService rules, IClock clock) : IScreenTables
{
    private const string EveryProperty = "every property the exporting user may see, narrowed by the filters";

    public async Task<ScreenTable> BuildAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct)
    {
        var q = ExportService.ToQuery(spec.Filters);
        if (spec.Dashboard == ScreenTableCatalog.Kpi) return await KpiAsync(user, permissions, spec, q, ct);
        return (spec.Dashboard, spec.Widget) switch
        {
            (ScreenTableCatalog.Forecast, ScreenTableCatalog.Versions) => await VersionsAsync(user, ct),
            (ScreenTableCatalog.Forecast, ScreenTableCatalog.Accuracy) => await AccuracyAsync(user, q, ct),
            ("development", ScreenTableCatalog.Comparison) => await ComparisonAsync(user, q, ct),
            ("partnerships", ScreenTableCatalog.Commitments) => await CommitmentsAsync(user, spec, ct),
            (ScreenTableCatalog.Ops, ScreenTableCatalog.ExceptionRules) => await RulesAsync(ct),
            _ => throw ApiException.NotFound(),
        };
    }

    private static TableColumn C(string key, string label, string type) => new(key, label, type);

    private static string Words(string code) => code.Length == 0 ? code : char.ToUpperInvariant(code[0]) + code[1..].Replace('_', ' ').ToLowerInvariant();

    private async Task<ScreenTable> VersionsAsync(UserRecord user, CancellationToken ct)
    {
        var asOf = clock.Today;
        var list = await versions.ListAsync(user.Id, clock.UtcNow, null, null, ForecastEndpoints.MaxListSize, ct);
        var rows = list.Select(v => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["model"] = Words(v.ModelCode), ["subject"] = v.SubjectCode, ["version"] = v.VersionNumber, ["status"] = Words(v.StatusCode), ["asOf"] = v.AsOfDate, ["horizon"] = v.HorizonMonths,
            ["isYours"] = v.AuthorKey == user.Id ? "Yes" : "No",
        }).ToList();
        return new ScreenTable("Stored versions", "forecast versions", asOf, "versions whose every property is in the exporting user's scope", DataStatuses.Illustrative, [], [],
            [C("model", "Forecast", "TEXT"), C("subject", "Subject", "TEXT"), C("version", "Version", "NUMBER"), C("status", "Status", "STATUS"), C("asOf", "As of", "DATE"), C("horizon", "Horizon (months)", "NUMBER"), C("isYours", "Yours", "TEXT")], rows);
    }

    private async Task<ScreenTable> AccuracyAsync(UserRecord user, AnalyticsQuery q, CancellationToken ct)
    {
        var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
        var report = await accuracy.ReportAsync(user.Id, asOf, ct);
        var data = ScenarioMapper.Map(report);
        var rows = data.Versions.Select(v => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["model"] = Words(v.ModelCode), ["subject"] = v.SubjectCode, ["version"] = v.VersionNumber, ["status"] = Words(v.StatusCode), ["compared"] = v.ComparedPoints, ["total"] = v.TotalPoints,
            ["error"] = v.Accuracy.Wape, ["bias"] = v.Accuracy.Bias,
        }).ToList();
        return new ScreenTable("Published versions against actuals", "forecast accuracy", asOf, "published versions whose every property is in the exporting user's scope", report.Quality.Status.ToString(), report.Quality.Warnings,
            [$"{data.NotYetDue} forecast points are not yet due.", "Error is the weighted absolute percentage error. Positive bias means the forecast was too high. Beds and rates are never added together."],
            [C("model", "Forecast", "TEXT"), C("subject", "Subject", "TEXT"), C("version", "Version", "NUMBER"), C("status", "Status", "STATUS"), C("compared", "Compared", "NUMBER"), C("total", "Of", "NUMBER"), C("error", "Error", "PERCENT"), C("bias", "Bias", "PERCENT")], rows);
    }

    private async Task<ScreenTable> ComparisonAsync(UserRecord user, AnalyticsQuery q, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var r = await development.DevelopmentAsync(user.Id, asOf, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.ProjectsInScope);
        var facts = await gates.BenefitsAsync(user.Id, clock.UtcNow, asOf, ct);
        var rows = DevelopmentComparison.Compare(r.Projects, facts).Select(c => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["code"] = c.Result.Project.ProjectCode, ["name"] = c.Result.Project.ProjectName, ["property"] = string.IsNullOrEmpty(c.Result.Project.PropertyName) ? null : c.Result.Project.PropertyName,
            ["status"] = Words(c.Result.Project.StatusCode), ["complete"] = c.IsComplete ? "Yes" : "No", ["currency"] = c.Result.Project.CurrencyCode, ["budget"] = c.Result.Project.ApprovedBudget,
            ["spent"] = c.Result.Project.SpentCost, ["forecast"] = c.Result.ForecastAtCompletion, ["variance"] = c.Result.CostVariance, ["varianceRatio"] = c.Result.CostVarianceRatio,
            ["baselineEnd"] = c.Result.Project.BaselineEnd, ["forecastFinish"] = c.ForecastFinish, ["slipDays"] = c.FinishSlipDays, ["baselineNoi"] = c.Benefit?.BaselineAnnualNoi,
            ["measuredNoi"] = c.Benefit?.MeasuredAnnualNoi, ["noiChange"] = c.NoiChangeRatio, ["measuredThrough"] = c.Benefit?.MeasuredThrough,
        }).ToList();
        return new ScreenTable("Underwriting against actual", "underwriting comparison", asOf, EveryProperty, r.Quality.Status.ToString(), r.Quality.Warnings,
            ["Each project against its own underwriting. Forecast at completion is spent plus approved commitments, so it is a floor. A project with no benefit measurement has no NOI change. Amounts are never added across projects or currencies."],
            [C("code", "Project", "TEXT"), C("name", "Name", "TEXT"), C("property", "Property", "TEXT"), C("status", "Status", "STATUS"), C("complete", "Complete", "TEXT"), C("currency", "Currency", "TEXT"),
             C("budget", "Approved budget", "NUMBER"), C("spent", "Spent", "NUMBER"), C("forecast", "Forecast at completion", "NUMBER"), C("variance", "Cost variance", "NUMBER"), C("varianceRatio", "Cost variance ratio", "PERCENT"),
             C("baselineEnd", "Baseline finish", "DATE"), C("forecastFinish", "Forecast finish", "DATE"), C("slipDays", "Finish slip (days)", "DAYS"), C("baselineNoi", "Baseline annual NOI", "NUMBER"),
             C("measuredNoi", "Measured annual NOI", "NUMBER"), C("noiChange", "NOI change", "PERCENT"), C("measuredThrough", "Measured through", "DATE")], rows);
    }

    private async Task<ScreenTable> KpiAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, AnalyticsQuery q, CancellationToken ct)
    {
        if (!MetricRegistry.TryGet(spec.Widget.ToUpperInvariant(), out var definition) || definition is null) throw ApiException.NotFound();
        var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
        var result = await kpis.DetailAsync(user.Id, permissions, definition, new KpiRequest(asOf, termType, q.AcademicYearId, filter), ct);
        if (result.PropertiesInScope is { } inScope) AnalyticsEndpoints.RequireProperty(q, inScope);
        var d = result.Data;
        var type = d.Definition.Unit is "CURRENCY" or "PERCENT" or "RATIO" ? d.Definition.Unit : "NUMBER";
        var rows = d.Properties.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?> { ["name"] = p.PropertyName, ["value"] = p.Value, ["standing"] = p.Yardstick.Text }).ToList();
        var notes = new List<string> { $"{d.Definition.Name} ({d.Definition.Code}), definition {d.Definition.Version}. Worst first. A property with no value has none; it is never zero." };
        if (d.CurrencyCode is { } currency) notes.Add($"Currency: {currency}.");
        return new ScreenTable($"{d.Definition.Name} by property", "kpi by property", asOf, EveryProperty, result.Quality.Status.ToString(), result.Quality.Warnings, notes,
            [C("name", "Property", "TEXT"), C("value", "Value", type), C("standing", "Standing", "STATUS")], rows);
    }

    private async Task<ScreenTable> CommitmentsAsync(UserRecord user, ExportSpec spec, CancellationToken ct)
    {
        if (!spec.Filters.TryGetValue("agreementId", out var raw) || !Guid.TryParse(raw, out var agreementId)) throw ApiException.Invalid("Choose an agreement (agreementId) to export its commitments.");
        var d = await partnerWork.CommitmentsAsync(user, agreementId, ct);
        var rows = d.Items.Select(c => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["code"] = c.CommitmentCode, ["commitment"] = c.Description, ["currency"] = c.CurrencyCode, ["due"] = c.DueDate, ["committed"] = c.CommittedAmount, ["delivered"] = c.DeliveredAmount,
        }).ToList();
        var notes = d.Totals.Select(t => $"{t.CurrencyCode}: committed {CsvWriter.Cell(t.CommittedAmount)}, delivered {CsvWriter.Cell(t.DeliveredAmount)}" + (t.DeliveredRatio is { } r ? $" ({r:P0} delivered)." : ".")).Prepend(d.Basis).ToList();
        return new ScreenTable("Commitments and delivery", "partner commitments", clock.Today, "one agreement the exporting user holds a partnership grant for", DataStatuses.Illustrative, [], notes,
            [C("code", "Code", "TEXT"), C("commitment", "Commitment", "TEXT"), C("currency", "Currency", "TEXT"), C("due", "Due", "DATE"), C("committed", "Committed", "NUMBER"), C("delivered", "Delivered", "NUMBER")], rows);
    }

    private async Task<ScreenTable> RulesAsync(CancellationToken ct)
    {
        var list = await rules.ListAsync(ct);
        var rows = list.Items.Select(r => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["code"] = r.RuleCode, ["rule"] = r.RuleName, ["kind"] = Words(r.RuleKindCode), ["metric"] = r.MetricCode ?? r.DatasetCode, ["threshold"] = r.ThresholdValue, ["unit"] = r.ThresholdUnit,
            ["severity"] = Words(r.SeverityCode), ["enabled"] = r.IsEnabled ? "On" : "Off", ["open"] = r.OpenExceptions, ["raised"] = r.RaisedExceptions,
            ["lastRaised"] = r.LastRaisedAtUtc is { } at ? DateOnly.FromDateTime(at) : null,
        }).ToList();
        return new ScreenTable("Exception rules", "exception rules", clock.Today, "platform-wide (administrators only)", DataStatuses.Illustrative, [], ["Thresholds are untuned starting values."],
            [C("code", "Code", "TEXT"), C("rule", "Rule", "TEXT"), C("kind", "Raises when", "TEXT"), C("metric", "Measure or dataset", "TEXT"), C("threshold", "Threshold", "NUMBER"), C("unit", "Unit", "TEXT"),
             C("severity", "Severity", "TEXT"), C("enabled", "State", "TEXT"), C("open", "Open", "COUNT"), C("raised", "Raised", "COUNT"), C("lastRaised", "Last raised", "DATE")], rows);
    }
}
