namespace CampusInsights.Api.Services.Ai;

/// <summary>
/// Follow-up questions ("and at Harborstone?", "what about physical occupancy?", "and the next property?"). Only the previous question and the property it was about are carried, not a
/// conversation: the previous question is the person's own text, planned again by the same fixed rules, so it can reach nothing a fresh question could not. Pure.
/// </summary>
public static class AiFollowUp
{
    private static readonly string[] Openers = [" and ", " what about ", " how about ", " same ", " then "];
    private static readonly string[] OwnMeasures = ["occupancy", "leased", "noi", "net operating", "revenue", "expense", "expenses", "margin", "exception", "exceptions", "beds", "vacancy", "forecast"];
    private static readonly string[] FinanceMetricNames = ["operating_revenue", "operating_expenses", "noi", "noi_margin"];

    public static bool AsksForNext(string question)
    {
        var q = OfflineAiModel.Normalise(question);
        return q.Contains(" next property ") || q.Contains(" next one ") || q.Contains(" next worst ");
    }

    public static bool IsFollowUp(string question)
    {
        var q = OfflineAiModel.Normalise(question);
        return Openers.Any(o => q.StartsWith(o, StringComparison.Ordinal)) || q is " why " or " why is that " || AsksForNext(question);
    }

    /// <summary>The measure properties are ranked by for "the next property": NOI against budget after a finance question, otherwise leased occupancy.</summary>
    public static string RankingMeasure(string previous, Domain.WinstonPage? page) =>
        OfflineAiModel.PlanPage(previous, page).Any(s => (s.Args.TryGetValue("measure", out var m) && Equals(m, "noi_vs_budget")) || (s.Args.TryGetValue("metric", out var n) && n is string name && FinanceMetricNames.Contains(name)))
            ? "noi_vs_budget" : "leased_occupancy";

    /// <summary>The plan for a follow-up: its own subject when it names one, otherwise the previous one. Empty when either part is something Winston never serves.</summary>
    public static IReadOnlyList<(string Tool, Dictionary<string, object> Args)> Plan(string question, string previous, Domain.WinstonPage? page, bool hasProperty)
    {
        var before = OfflineAiModel.PlanPage(previous, page);
        if (before.Count == 0 || OfflineAiModel.IsRefused(question)) return [];
        var q = OfflineAiModel.Normalise(question);
        var finance = RankingMeasure(previous, page) == "noi_vs_budget";
        if (!AsksForNext(question))
        {
            if (OwnMeasures.Any(w => q.Contains(" " + w + " "))) return OfflineAiModel.PlanPage(question, page);
            if (q.Contains(" which ") || q.Contains(" compare ") || q.Contains(" rank ")) return OfflineAiModel.Plan(question + (finance ? " noi against budget" : " leased occupancy"));
            if (q is " why " or " why is that " or " and why ") return OfflineAiModel.Plan(finance ? "why is noi off" : "why did leased occupancy change");
        }
        // A ranking is not about one property, so asked of a property it becomes that property's figure.
        if (hasProperty && before.Count == 1 && before[0].Tool == Domain.AiToolNames.PropertyComparison)
            return [(Domain.AiToolNames.MetricLookup, new Dictionary<string, object> { ["metric"] = finance ? "noi" : "leased_occupancy" })];
        return before;
    }
}
