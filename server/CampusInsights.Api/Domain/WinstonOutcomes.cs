namespace CampusInsights.Api.Domain;

/// <summary>One resolved outcome of a proposal kind for one person: CONFIRMED or DISMISSED, on a day.</summary>
public sealed record WinstonOutcome(string KindCode, string OutcomeCode, DateOnly Day);

/// <summary>Starting values for reading outcomes back into suggestions. UNTUNED.</summary>
public static class WinstonOutcomeParameters
{
    /// <summary>This many of a kind's latest outcomes, all dismissed, and the kind is not offered first.</summary>
    public const int DismissedInARow = 3;
    /// <summary>Outcomes older than this many days are neither kept nor read.</summary>
    public const int WindowDays = 30;
}

/// <summary>
/// Outcomes read back (docs/winston-context-plan.md, W5). Pure: a kind the person dismissed <see cref="WinstonOutcomeParameters.DismissedInARow"/> times in a row moves after the other briefing items
/// (it is still shown, because an open exception is still open); a kind they confirmed today loses its prepared step for the rest of the day (the item stays, so nothing real is hidden).
/// </summary>
public static class WinstonOutcomeRules
{
    /// <param name="history">The person's resolved outcomes, newest first.</param>
    public static IReadOnlyList<BriefingItem> Apply(IReadOnlyList<BriefingItem> items, IReadOnlyList<WinstonOutcome> history, DateOnly today)
    {
        if (history.Count == 0 || items.Count == 0) return items;
        var from = today.AddDays(-WinstonOutcomeParameters.WindowDays);
        var recent = history.Where(o => o.Day >= from && o.Day <= today).ToList();
        var byKind = recent.GroupBy(o => o.KindCode, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        bool Declined(string kind) => byKind.TryGetValue(kind, out var l) && l.Count >= WinstonOutcomeParameters.DismissedInARow
            && l.Take(WinstonOutcomeParameters.DismissedInARow).All(o => o.OutcomeCode == ProposalOutcomes.Dismissed);
        bool DoneToday(string kind) => byKind.TryGetValue(kind, out var l) && l.Any(o => o.OutcomeCode == ProposalOutcomes.Confirmed && o.Day == today);

        var adjusted = items.Select(i => i.Proposal is { } k && DoneToday(k) ? i with { Proposal = null } : i).ToList();
        // Stable: declined kinds go to the end, everything else keeps its order.
        return adjusted.Where(i => i.Proposal is null || !Declined(i.Proposal)).Concat(adjusted.Where(i => i.Proposal is not null && Declined(i.Proposal))).ToList();
    }
}
