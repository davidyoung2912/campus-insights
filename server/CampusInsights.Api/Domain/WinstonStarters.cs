namespace CampusInsights.Api.Domain;

/// <summary>One suggested question built from the person's own situation. The property id is public; the rule says why it is offered.</summary>
public sealed record WinstonStarter(string Text, Guid? PropertyId, string Rule);

/// <summary>Starting values for the rule-built starters. UNTUNED.</summary>
public static class WinstonStarterParameters
{
    /// <summary>The most starters a page shows, built ones and fixed ones together (the client fills the rest from the page's fixed text).</summary>
    public const int Max = 3;
    /// <summary>Exceptions take at most this many of them, so a measure or a data signal can still appear.</summary>
    public const int MaxExceptions = 2;
}

/// <summary>
/// Concrete starters (docs/winston-context-plan.md, W4): pure rules over the briefing items the person already has, so a question is offered only when its situation is real ("What is behind the
/// exception ..." only when that exception is open in their scope). Fixed text plus a record's own title; nothing a person typed, no figures. No rule firing means no starters here, and the
/// page's fixed starters stand.
/// </summary>
public static class WinstonStarterRules
{
    private static readonly IReadOnlySet<string> ExceptionPages = new HashSet<string>(StringComparer.Ordinal) { "home", "alerts", "work", "performance", "property", "finance-property" };
    /// <summary>Pages about one property show only that property's exceptions.</summary>
    private static readonly IReadOnlySet<string> OnePropertyPages = new HashSet<string>(StringComparer.Ordinal) { "property", "finance-property" };
    private static readonly IReadOnlySet<string> PacePages = new HashSet<string>(StringComparer.Ordinal) { "home", "performance", "marketing" };
    private static readonly IReadOnlySet<string> NoiPages = new HashSet<string>(StringComparer.Ordinal) { "home", "finance", "asset" };
    private static readonly IReadOnlySet<string> MeasurePages = new HashSet<string>(StringComparer.Ordinal) { "home", "performance" };
    private static readonly IReadOnlySet<string> DataPages = new HashSet<string>(StringComparer.Ordinal) { "home", "data-health" };

    private static string Plain(string s) => new string(s.Where(c => !char.IsControl(c)).ToArray()).Replace('"', '\'').Trim();

    /// <param name="pageKey">A catalogue page key, already checked.</param>
    /// <param name="items">The person's briefing items, most severe first.</param>
    /// <param name="propertyId">The property the page is about, when it is a one-property page.</param>
    public static IReadOnlyList<WinstonStarter> Build(string pageKey, IReadOnlyList<BriefingItem> items, Guid? propertyId = null)
    {
        var starters = new List<WinstonStarter>();
        var exceptions = 0;
        foreach (var item in items)
        {
            if (starters.Count >= WinstonStarterParameters.Max) break;
            WinstonStarter? s = null;
            if (item.Code.StartsWith("EXCEPTION:", StringComparison.Ordinal))
            {
                var fits = ExceptionPages.Contains(pageKey) && item.ExceptionId is not null && !string.IsNullOrWhiteSpace(item.Subject)
                    && (!OnePropertyPages.Contains(pageKey) || (propertyId is not null && item.PropertyId == propertyId));
                if (fits && exceptions < WinstonStarterParameters.MaxExceptions)
                {
                    exceptions++;
                    s = new WinstonStarter($"What is behind the exception \"{Plain(item.Subject!)}\"?", item.PropertyId, item.Rule);
                }
            }
            else if (item.Code.StartsWith("PACE_BEHIND:", StringComparison.Ordinal) && PacePages.Contains(pageKey))
                s = new WinstonStarter("Which properties are furthest behind last year's leasing pace?", null, item.Rule);
            else if (item.Code.StartsWith("NOI_UNDER_BUDGET:", StringComparison.Ordinal) && NoiPages.Contains(pageKey))
                s = new WinstonStarter("Which properties explain net operating income being under budget?", null, item.Rule);
            else if (item.Code.StartsWith("MEASURES_BEHIND:", StringComparison.Ordinal) && MeasurePages.Contains(pageKey) && !string.IsNullOrWhiteSpace(item.Subject))
                s = new WinstonStarter($"Why is {Plain(item.Subject!)} behind its yardstick?", null, item.Rule);
            else if (item.Code.StartsWith("DATA_ATTENTION:", StringComparison.Ordinal) && DataPages.Contains(pageKey))
                s = new WinstonStarter("Which datasets need attention, and which dashboards do they affect?", null, item.Rule);
            if (s is not null && starters.All(x => x.Text != s.Text)) starters.Add(s);
        }
        return starters;
    }
}
