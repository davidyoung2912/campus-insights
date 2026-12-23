using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using K = CampusInsights.Api.Domain.LeasingTeamToolSpecs;
using R = CampusInsights.Api.Domain.LeasingMarketingRules;

namespace CampusInsights.Api.Metrics;

public static partial class ToolCalculators
{
    private const string LtSpendBasis = "Simulated spend against the leads that arrived with each campaign's code. Counts only; no lead's name is read.";

    private static (MarketingCampaign? Picked, ToolChooserData Chooser) LtCampaign(MarketingWorkspace w, string key, string label, string? wanted) =>
        Choose(key, label, w.Campaigns, c => c.Id.ToString("N"), c => $"{c.Code}, {c.PropertyName}", wanted);

    public static ToolResultData LtPacing(MarketingWorkspace w)
    {
        var running = w.Campaigns.Where(c => c.EndDate >= w.Today).OrderBy(c => c.Code, StringComparer.Ordinal).ToList();
        var rows = running.Select(c => new ToolTableRowData(c.Code, $"{c.Code}: {PaceWords(c.Pacing)}", "CURRENCY", [c.Spent, c.PlannedToDate, c.Budget])).ToList();
        return LsgResult("leasing-mkt-pacing",
        [
            Fact("over", "Spending over plan", "COUNT", running.Count(c => c.Pacing == "OVER")),
            Fact("under", "Spending under plan", "COUNT", running.Count(c => c.Pacing == "UNDER")),
            Fact("nodata", "With no spend loaded", "COUNT", running.Count(c => c.Pacing == "NO_DATA")),
        ], ["Pace is judged to the end of the last month of spend loaded, not to today."], LtSpendBasis, running.Count == 0 ? "No campaign is running." : null,
            table: rows.Count == 0 ? null : new ToolTableData("Running campaigns", ["Spent", "Planned to date", "Budget"], rows));
    }

    private static string PaceWords(string pacing) => pacing switch { "OVER" => "over plan", "UNDER" => "under plan", "NO_DATA" => "no spend loaded", _ => "on plan" };

    private static decimal? LtPer(decimal spent, int count) => count > 0 ? Math.Round(spent / count, 2) : null;

    public static ToolResultData LtCostPer(MarketingWorkspace w)
    {
        var rows = w.Campaigns.OrderBy(c => c.Code, StringComparer.Ordinal).Select(c =>
        {
            var q = w.Quality.FirstOrDefault(x => string.Equals(x.Source, c.Code, StringComparison.OrdinalIgnoreCase));
            return new ToolTableRowData(c.Code, c.Code, "CURRENCY", [LtPer(c.Spent, c.Leads), LtPer(c.Spent, q?.Toured ?? 0), LtPer(c.Spent, q?.Applied ?? 0)]);
        }).ToList();
        var spent = w.Campaigns.Sum(c => c.Spent);
        return LsgResult("leasing-mkt-cost-per",
        [
            Fact("spent", "Spend", "CURRENCY", w.Campaigns.Count == 0 ? null : spent),
            Fact("lead", "Cost per attributed lead", "CURRENCY", LtPer(spent, w.Campaigns.Sum(c => c.Leads)), ZeroDenominator),
        ], ["A blank cost means nothing to divide by, not a cost of nothing. A lead with no code counts for no campaign."], LtSpendBasis, rows.Count == 0 ? "No campaign is recorded." : null,
            table: rows.Count == 0 ? null : new ToolTableData("Cost by campaign", ["Per lead", "Per tour", "Per application"], rows));
    }

    public static ToolResultData LtBudgetMove(MarketingWorkspace w, string? from, string? to, decimal? amount)
    {
        var (a, chooserA) = LtCampaign(w, K.CampaignKey, "Move from", from);
        var (b, chooserB) = LtCampaign(w, K.ToCampaignKey, "Move to", to ?? (w.Campaigns.Count > 1 ? w.Campaigns[1].Id.ToString("N") : null));
        var costA = a is null ? null : LtPer(a.Spent, a.Leads);
        var costB = b is null ? null : LtPer(b.Spent, b.Leads);
        decimal? change = amount is { } m && costA is > 0m && costB is > 0m && a!.Id != b!.Id ? Math.Round(m / costB.Value - m / costA.Value, 1) : null;
        return LsgResult("leasing-mkt-budget-move",
        [
            Fact("from", "Cost per lead, from", "CURRENCY", costA, ZeroDenominator),
            Fact("to", "Cost per lead, to", "CURRENCY", costB, ZeroDenominator),
            Fact("change", "Change in leads at those costs", "COUNT", change),
        ], ["A what-if at each campaign's cost so far. The next dollar rarely costs the same, so it promises no result. Nothing is moved."], LtSpendBasis,
            a is null || a.Id == b?.Id ? "Choose two different campaigns." : amount is null ? "Type an amount to move." : null, choosers: [chooserA, chooserB]);
    }

    public static ToolResultData LtSample(MarketingWorkspace w)
    {
        var running = w.Experiments.Where(e => e.EndDate >= w.Today).OrderBy(e => e.EndDate).ToList();
        var lines = running.Select(e =>
        {
            var left = Math.Max(0, e.MinimumViews - Math.Min(e.ViewsA, e.ViewsB));
            var days = Math.Max(0, e.EndDate.DayNumber - w.Today.DayNumber);
            return $"{e.CampaignCode}: {e.ViewsA} and {e.ViewsB} views of {e.MinimumViews}. {(left == 0 ? "Both reached the number chosen." : days == 0 ? $"{left} short on the last day." : $"{left} short with {days} days left, about {(int)Math.Ceiling((decimal)left / days)} a day for the slower title.")}";
        }).ToList();
        return LsgResult("leasing-mkt-sample",
        [
            Fact("running", "Experiments not ended", "COUNT", running.Count),
            Fact("ready", "With enough views", "COUNT", running.Count(e => Math.Min(e.ViewsA, e.ViewsB) >= e.MinimumViews)),
        ], lines, "Views against the number chosen before the experiment began. Reaching it does not make a difference more than chance.", running.Count == 0 ? "No experiment is running." : null);
    }

    public static ToolResultData LtLink(MarketingWorkspace w, string? wanted)
    {
        var (c, chooser) = LtCampaign(w, K.CampaignKey, "Campaign", wanted);
        return LsgResult("leasing-mkt-link", [], c is null ? [] : c.Warnings, "The campaign's own link, as the register holds it. Add your site's address in front.",
            c is null ? "No campaign is recorded." : $"Link for {c.Name}. Leads that arrive by it carry the code {c.Code}.", c?.Link, choosers: [chooser]);
    }

    public static ToolResultData LtClashes(MarketingWorkspace w)
    {
        var live = w.Campaigns.Where(c => c.EndDate >= w.Today).OrderBy(c => c.StartDate).ThenBy(c => c.Code, StringComparer.Ordinal).ToList();
        var clashes = (from i in Enumerable.Range(0, live.Count)
                       from j in Enumerable.Range(i + 1, live.Count - i - 1)
                       let a = live[i]
                       let b = live[j]
                       where a.PropertyId == b.PropertyId && b.StartDate <= a.EndDate && a.StartDate <= b.EndDate
                       select $"{a.PropertyName}: {a.Code} and {b.Code} both run from {Day(a.StartDate > b.StartDate ? a.StartDate : b.StartDate)} to {Day(a.EndDate < b.EndDate ? a.EndDate : b.EndDate)}{(a.Channel == b.Channel ? ", on the same channel" : "")}").ToList();
        return LsgResult("leasing-mkt-clashes", [Fact("clashes", "Overlapping pairs", "COUNT", clashes.Count)], LtCapped(clashes), "Campaigns that have not ended. An overlap may be intended.",
            clashes.Count == 0 ? "No two campaigns for one property overlap." : null);
    }

    public static ToolResultData LtListingFixes(MarketingWorkspace w)
    {
        var issues = w.Listings.SelectMany(l => l.Issues.Select(i => (l.PropertyName, i.Blocks, i.Text))).OrderByDescending(x => x.Blocks).ThenBy(x => x.PropertyName, StringComparer.Ordinal).ToList();
        return LsgResult("leasing-mkt-listing-fixes", [Fact("blocking", "To fix first", "COUNT", issues.Count(x => x.Blocks)), Fact("other", "Others", "COUNT", issues.Count(x => !x.Blocks))],
            [], "The listing quality checks as they stand. Fix the words in a new draft on the content page.", issues.Count == 0 ? "No listing problem is found." : null,
            issues.Count == 0 ? null : Lines(["Listing fixes:"], issues.Select(x => $"- {x.PropertyName}{(x.Blocks ? " (fix first)" : "")}: {x.Text}")));
    }

    public static ToolResultData LtCopyCheck(string? body)
    {
        var text = body?.Trim() ?? "";
        var points = new List<string>();
        if (R.HasPromise(text)) points.Add("It makes a promise. Say what is so now, not what will happen.");
        if (text.Contains("http", StringComparison.OrdinalIgnoreCase)) points.Add("It holds a link; listing words may not.");
        if (text.Contains('@')) points.Add("It holds an email address; use the ask and callback forms.");
        if (text.Contains('<')) points.Add("It holds markup.");
        if (text.Any(c => char.IsDigit(c) || c is '$' or '%')) points.Add("It holds a figure. A page title may hold none, and a price belongs in the published figures.");
        if (text.Length > 100) points.Add($"It is {text.Length} characters: too long for a page title (100){(text.Length > 120 ? " or a headline (120)" : "")}{(text.Length > 600 ? " or a description (600)" : "")}.");
        return LsgResult("leasing-mkt-copy-check", [Fact("points", "Points to fix", "COUNT", text.Length == 0 ? null : points.Count)], points, "The publishing rules that can be checked by the words alone. A second person still approves.",
            text.Length == 0 ? "Type the words to check." : points.Count == 0 ? "No rule is broken by these words." : null);
    }

    public static ToolResultData LtReach(MarketingWorkspace w)
    {
        var rows = w.Audiences.OrderBy(a => a.CampaignCode, StringComparer.Ordinal).Select(a => new ToolTableRowData(a.CampaignCode, a.CampaignCode, "COUNT", [a.People, a.NoConsent, a.AtLimit, a.Eligible])).ToList();
        return LsgResult("leasing-mkt-reach", [Fact("campaigns", "Campaigns not ended", "COUNT", rows.Count)], [w.PreferenceRule], "Counts only; no name or address. Nothing is sent from here.",
            rows.Count == 0 ? "No campaign is running." : null, table: rows.Count == 0 ? null : new ToolTableData("Who could be reached", ["Enquired", "No consent", "At the limit", "Can be reached"], rows));
    }
}
