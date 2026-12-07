using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Turns an investor result into a <see cref="DashboardData"/>. Pure; it never calculates a metric, every number is a calculator result, shown or arranged.</summary>
public static class InvestorDashboardBuilder
{
    private static string Money(decimal v, string currency) => (v < 0 ? "-" : "") + (currency == "USD" ? "$" : currency + " ") + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture);
    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    public static IReadOnlyList<KpiCard> Cards(InvestorResult r)
    {
        var t = r.Totals;
        return
        [
            new("contributed-share", MetricRegistry.Get(MetricRegistry.CapitalContributedShare).Name, FinanceDashboardBuilder.Metric(t.ContributedShare, r.Status),
                t.Committed is { } c && t.Contributed is { } p && t.CurrencyCode is { } cur ? $"{Money(p, cur)} of {Money(c, cur)} committed has been contributed" : "No value for this scope"),
            new("distributions-paid-in", MetricRegistry.Get(MetricRegistry.DistributionsToPaidIn).Name, FinanceDashboardBuilder.Metric(t.DistributionsToPaidIn, r.Status),
                t.Distributed is { } d && t.CurrencyCode is { } cur2 ? $"{Money(d, cur2)} distributed to date (realised only)" : "No value for this scope"),
        ];
    }

    public static string Briefing(InvestorResult r)
    {
        var t = r.Totals;
        if (r.Vehicles.Count == 0) return "No ownership vehicles are in your scope.";
        var text = $"{t.VehicleCount} {(t.VehicleCount == 1 ? "vehicle" : "vehicles")} in scope, {t.VehiclesWithPosition} with a commitment snapshot.";
        if (t.Committed is { } c && t.Contributed is { } p && t.Distributed is { } d && t.CurrencyCode is { } cur) text += $" {Money(c, cur)} committed, {Money(p, cur)} contributed, {Money(d, cur)} distributed.";
        else if (t.MixedCurrency) text += " The vehicles are in more than one currency, so there is no total.";
        return text;
    }

    public static Widget VehicleTable(InvestorResult r)
    {
        var rows = r.Vehicles.Select(v => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["vehicle"] = v.Vehicle.VehicleName, ["type"] = v.Vehicle.TypeCode, ["currency"] = v.Vehicle.CurrencyCode ?? "", ["reported"] = v.Vehicle.ReportedAsOf?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "No snapshot",
            ["committed"] = v.Vehicle.Committed, ["contributed"] = v.Vehicle.Contributed, ["contributedShare"] = v.ContributedShare.Value, ["distributed"] = v.Vehicle.Distributed,
            ["distributionsToPaidIn"] = v.DistributionsToPaidIn.Value,
        }).ToList();
        var table = new DataTableWidget("Ownership vehicles",
        [
            Col("vehicle", "Vehicle", "TEXT", false), Col("type", "Type", "TEXT", false), Col("currency", "Currency", "TEXT", false), Col("reported", "Snapshot", "TEXT", false), Col("committed", "Committed", "CURRENCY"),
            Col("contributed", "Contributed", "CURRENCY"), Col("contributedShare", "Contributed share", "PERCENT"), Col("distributed", "Distributed", "CURRENCY"), Col("distributionsToPaidIn", "Distributions to paid-in", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("ownership-vehicles", "TABLE", "Ownership vehicles", 30, true, "A vehicle with no snapshot has no value. Amounts are in each vehicle's own currency.", Table: table);
    }

    public static DashboardData Investor(InvestorResult r, ScopeContext scope)
    {
        var cards = Cards(r);
        var widgets = new List<Widget>
        {
            new("investor-kpis", "KPI_STRIP", "Ownership scorecard", 10, true, "Capital contributed and distributions to date.", Kpis: cards),
            new("investor-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: $"{Briefing(r)} As of {Date(r.AsOf)}. {InvestorLegalMapper.InvestorBasis}"),
        };
        if (r.Vehicles.Count > 0) widgets.Add(VehicleTable(r));
        return new DashboardData("INVESTOR", "P14", "Ownership reporting", scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), $"{r.Vehicles.Count} {(r.Vehicles.Count == 1 ? "vehicle" : "vehicles")} in your scope",
            ["asOfDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public static class LegalDashboardBuilder
{
    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    public static IReadOnlyList<KpiCard> Cards(LegalResult r)
    {
        var t = r.Totals;
        return
        [
            new("legal-completion", MetricRegistry.Get(MetricRegistry.LegalObligationCompletion).Name, FinanceDashboardBuilder.Metric(t.Completion, r.Status),
                t.Completion.HasValue ? $"{t.Completion.Numerator:0} of {t.Completion.Denominator:0} obligations due to date are complete" : "No obligation is due yet", t.OverdueCount > 0 ? "WARNING" : null),
        ];
    }

    public static string Briefing(LegalResult r)
    {
        var t = r.Totals;
        if (r.Vehicles.Count == 0) return "No ownership vehicles are in your scope.";
        var text = $"{t.VehicleCount} {(t.VehicleCount == 1 ? "vehicle" : "vehicles")}: {t.OpenCount} open obligations";
        text += t.OverdueCount > 0 ? $", {t.OverdueCount} overdue" : ", none overdue";
        text += $", {t.DueSoonCount} due within {LegalParameters.DueSoonDays} days";
        text += t.EvidenceIncompleteCount > 0 ? $", {t.EvidenceIncompleteCount} still missing evidence." : ".";
        return text;
    }

    public static Widget VehicleTable(LegalResult r)
    {
        var rows = r.Vehicles.Select(v => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["vehicle"] = v.Vehicle.VehicleName, ["type"] = v.Vehicle.TypeCode, ["due"] = v.Vehicle.DueToDate, ["completed"] = v.Vehicle.CompletedToDate, ["completion"] = v.Completion.Value,
            ["open"] = v.Vehicle.OpenCount, ["overdue"] = v.Vehicle.OverdueCount, ["dueSoon"] = v.Vehicle.DueSoonCount,
        }).ToList();
        var table = new DataTableWidget("Obligations by vehicle",
        [
            Col("vehicle", "Vehicle", "TEXT", false), Col("type", "Type", "TEXT", false), Col("due", "Due to date", "COUNT"), Col("completed", "Complete", "COUNT"), Col("completion", "Completion", "PERCENT"),
            Col("open", "Open", "COUNT"), Col("overdue", "Overdue", "COUNT"), Col("dueSoon", "Due soon", "COUNT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("legal-vehicles", "TABLE", "Obligations by vehicle", 30, true, "Most overdue first. An obligation is complete only with its evidence.", Table: table);
    }

    public static Widget ObligationTable(LegalResult r)
    {
        var rows = r.Vehicles.SelectMany(v => v.Obligations.Where(o => !o.IsComplete).Select(o => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["vehicle"] = v.Vehicle.VehicleName, ["obligation"] = o.Name, ["category"] = o.CategoryCode, ["due"] = o.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["state"] = o.IsOverdue ? "Overdue" : o.IsDueSoon ? "Due soon" : "Open", ["status"] = o.StatusCode, ["evidence"] = o.EvidenceStatusCode, ["owner"] = o.OwnerRoleCode,
        })).OrderBy(x => (string)x["due"]!, StringComparer.Ordinal).ToList();
        var table = new DataTableWidget("Open obligations",
        [
            Col("vehicle", "Vehicle", "TEXT", false), Col("obligation", "Obligation", "TEXT", false), Col("category", "Category", "TEXT", false), Col("due", "Due", "TEXT", false), Col("state", "State", "TEXT", false),
            Col("status", "Status", "TEXT", false), Col("evidence", "Evidence", "TEXT", false), Col("owner", "Owner role", "TEXT", false),
        ], rows, TotalRows: rows.Count);
        return new Widget("legal-open-obligations", "TABLE", "Open obligations", 40, true, "Earliest due first.", Table: table);
    }

    public static DashboardData Legal(LegalResult r, ScopeContext scope)
    {
        var cards = Cards(r);
        var widgets = new List<Widget>
        {
            new("legal-kpis", "KPI_STRIP", "Obligations scorecard", 10, true, "Obligation completion to date.", Kpis: cards),
            new("legal-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: $"{Briefing(r)} As of {Date(r.AsOf)}. {InvestorLegalMapper.LegalBasis}"),
        };
        if (r.Vehicles.Count > 0) { widgets.Add(VehicleTable(r)); widgets.Add(ObligationTable(r)); }
        return new DashboardData("LEGAL", "P16", "Legal obligations", scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), $"{r.Vehicles.Count} {(r.Vehicles.Count == 1 ? "vehicle" : "vehicles")} in your scope",
            ["asOfDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public interface IInvestorDashboardService
{
    Task<DashboardResult> InvestorAsync(long userKey, DateOnly asOf, ScopeContext scope, CancellationToken ct);
}

public interface ILegalDashboardService
{
    Task<DashboardResult> LegalAsync(long userKey, DateOnly asOf, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the investor result into its dashboard. It adds no calculation and no data access, so scope is enforced where the store enforces it.</summary>
public sealed class InvestorDashboardService(IInvestorService investor) : IInvestorDashboardService
{
    public async Task<DashboardResult> InvestorAsync(long userKey, DateOnly asOf, ScopeContext scope, CancellationToken ct)
    {
        var result = await investor.InvestorAsync(userKey, asOf, ct);
        return new DashboardResult(InvestorDashboardBuilder.Investor(result, scope), result.Quality, result.Vehicles.Count > 0, result.Vehicles.Count);
    }
}

public sealed class LegalDashboardService(ILegalService legal) : ILegalDashboardService
{
    public async Task<DashboardResult> LegalAsync(long userKey, DateOnly asOf, ScopeContext scope, CancellationToken ct)
    {
        var result = await legal.LegalAsync(userKey, asOf, ct);
        return new DashboardResult(LegalDashboardBuilder.Legal(result, scope), result.Quality, result.Vehicles.Count > 0, result.Vehicles.Count);
    }
}
