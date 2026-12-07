using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Turns a partnership result into a <see cref="DashboardData"/>. Pure; it never calculates a metric, every number is a calculator result, shown or arranged.</summary>
public static class PartnershipDashboardBuilder
{
    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    public static IReadOnlyList<KpiCard> Cards(PartnershipResult r)
    {
        var t = r.Totals;
        return
        [
            new("obligation-completion", MetricRegistry.Get(MetricRegistry.PartnershipObligationCompletion).Name, FinanceDashboardBuilder.Metric(t.Completion, r.Status),
                t.Completion.HasValue ? $"{t.Completion.Numerator:0} of {t.Completion.Denominator:0} obligations due {Date(r.From)} to {Date(r.To)} are complete" : "No obligation was due in this period",
                t.OverdueCount > 0 ? "WARNING" : null),
        ];
    }

    public static string Briefing(PartnershipResult r)
    {
        var t = r.Totals;
        if (r.Agreements.Count == 0) return "No partnership agreements are in your scope.";
        var text = $"{t.AgreementCount} {(t.AgreementCount == 1 ? "agreement" : "agreements")}: {t.OpenCount} open obligations";
        text += t.OverdueCount > 0 ? $", {t.OverdueCount} overdue" : ", none overdue";
        text += $", {t.DueSoonCount} due within {PartnershipParameters.DueSoonDays} days";
        text += t.EvidenceIncompleteCount > 0 ? $", {t.EvidenceIncompleteCount} still missing evidence." : ".";
        return text;
    }

    public static Widget AgreementTable(PartnershipResult r)
    {
        var rows = r.Agreements.Select(a => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["agreement"] = a.Agreement.AgreementCode, ["university"] = a.Agreement.UniversityName, ["property"] = a.Agreement.PropertyName, ["type"] = a.Agreement.TypeCode, ["status"] = a.Agreement.StatusCode,
            ["due"] = a.Agreement.DueInPeriod, ["completed"] = a.Agreement.CompletedInPeriod, ["completion"] = a.Completion.Value, ["open"] = a.Agreement.OpenCount, ["overdue"] = a.Agreement.OverdueCount,
            ["dueSoon"] = a.Agreement.DueSoonCount,
        }).ToList();
        var table = new DataTableWidget("Partnership agreements",
        [
            Col("agreement", "Agreement", "TEXT", false), Col("university", "University", "TEXT", false), Col("property", "Property", "TEXT", false), Col("type", "Type", "TEXT", false),
            Col("status", "Status", "TEXT", false), Col("due", "Due in period", "COUNT"), Col("completed", "Complete", "COUNT"), Col("completion", "Completion", "PERCENT"), Col("open", "Open", "COUNT"),
            Col("overdue", "Overdue", "COUNT"), Col("dueSoon", "Due soon", "COUNT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("partnership-agreements", "TABLE", "Partnership agreements", 30, true, "Most overdue obligations first. An obligation is complete only with its evidence.", Table: table);
    }

    public static Widget ObligationTable(PartnershipResult r)
    {
        var rows = r.Agreements.SelectMany(a => a.Obligations.Where(o => !o.IsComplete).Select(o => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["agreement"] = a.Agreement.AgreementCode, ["obligation"] = o.Name, ["due"] = o.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["state"] = o.IsOverdue ? "Overdue" : o.IsDueSoon ? "Due soon" : "Open",
            ["status"] = o.StatusCode, ["evidence"] = o.EvidenceStatusCode, ["owner"] = o.OwnerRoleCode,
        })).OrderBy(x => (string)x["due"]!, StringComparer.Ordinal).ToList();
        var table = new DataTableWidget("Open obligations",
        [
            Col("agreement", "Agreement", "TEXT", false), Col("obligation", "Obligation", "TEXT", false), Col("due", "Due", "TEXT", false), Col("state", "State", "TEXT", false),
            Col("status", "Status", "TEXT", false), Col("evidence", "Evidence", "TEXT", false), Col("owner", "Owner role", "TEXT", false),
        ], rows, TotalRows: rows.Count);
        return new Widget("open-obligations", "TABLE", "Open obligations", 40, true, "Earliest due first.", Table: table);
    }

    public static DashboardData Partnerships(PartnershipResult r, ScopeContext scope)
    {
        var cards = Cards(r);
        var widgets = new List<Widget>
        {
            new("partnership-kpis", "KPI_STRIP", "Partnerships scorecard", 10, true, "Obligation completion for the period.", Kpis: cards),
            new("partnership-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: $"{Briefing(r)} As of {Date(r.AsOf)}. {PartnershipMapper.Basis} The data is synthetic."),
        };
        if (r.Agreements.Count > 0) { widgets.Add(AgreementTable(r)); widgets.Add(ObligationTable(r)); }
        var title = scope.PropertyName ?? "University partnerships";
        return new DashboardData("PARTNERSHIPS", "P10", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), $"{r.Agreements.Count} {(r.Agreements.Count == 1 ? "agreement" : "agreements")} in your scope",
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public interface IPartnershipDashboardService
{
    Task<DashboardResult> PartnershipsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the partnership result into its dashboard. It adds no calculation and no data access, so scope is enforced where the store enforces it.</summary>
public sealed class PartnershipDashboardService(IPartnershipService partnerships) : IPartnershipDashboardService
{
    public async Task<DashboardResult> PartnershipsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await partnerships.PartnershipsAsync(userKey, asOf, from, to, filter, ct);
        return new DashboardResult(PartnershipDashboardBuilder.Partnerships(result, scope), result.Quality, result.Agreements.Count > 0, result.AgreementsInScope);
    }
}
