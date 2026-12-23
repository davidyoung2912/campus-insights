using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The words and counts of the commentary and decision tools. Pure; the boards and requests are already limited to what the person may read.</summary>
public static partial class ToolCalculators
{
    // ---- commentary ----

    private static IEnumerable<(CommentaryPlace Place, CommentarySlot Slot)> Slots(CommentaryBoard board) =>
        board.Places.SelectMany(p => p.Slots.Select(s => (p, s)));

    private static decimal? Gap(CommentarySlot s) => s.Actual - s.Budget;

    private static string Against(decimal actual, decimal budget) =>
        $"{N0(actual)} against {N0(budget)}, {N0(Math.Abs(actual - budget))} {(actual >= budget ? "above" : "below")} budget";

    public static ToolResultData CommentaryFacts(CommentaryBoard board, ToolChooserData chooser)
    {
        var money = Slots(board).Where(x => x.Slot is { Actual: not null, Budget: not null })
            .OrderByDescending(x => Math.Abs(Gap(x.Slot)!.Value)).ThenBy(x => x.Place.Name, StringComparer.Ordinal).ToList();
        var suggested = money.Where(x => x.Slot.SuggestedWhat is not null).Select(x => $"{x.Place.Name}. {x.Slot.SuggestedWhat}").ToList();
        return Work("commentary-facts",
        [
            Fact("slots", "Money blocks", "COUNT", money.Count),
            Fact("unwritten", "Not yet written", "COUNT", money.Count(x => x.Slot.Status is null)),
            Fact("moved", "Figure moved since review", "COUNT", money.Count(x => x.Slot.Changed)),
        ], Some(money.Select(x => $"{x.Place.Name}, {x.Slot.SubjectLabel}: {Against(x.Slot.Actual!.Value, x.Slot.Budget!.Value)}{(x.Slot.Changed ? " (moved since review)" : "")}").ToList()),
            "The month's actual and budget for each material money block, largest gap first. The suggested words state no cause. Write them on the commentary page.",
            money.Count == 0 ? "No money block is in view for this month." : null, suggested.Count == 0 ? null : Text(Some(suggested)), chooser);
    }

    public static ToolResultData CommentaryMissing(CommentaryBoard board, ToolChooserData chooser)
    {
        var slots = Slots(board).ToList();
        var unwritten = slots.Where(x => x.Slot.Required && x.Slot.Status is null).ToList();
        var drafts = slots.Where(x => x.Slot.Status == CommentaryRules.Draft).ToList();
        var waiting = slots.Where(x => x.Slot.Status == CommentaryRules.Submitted).ToList();
        string Line((CommentaryPlace Place, CommentarySlot Slot) x, string state) => $"{x.Place.Name}, {x.Slot.SubjectLabel}: {state}";
        List<string> working =
        [
            .. unwritten.Select(x => Line(x, "not written")),
            .. drafts.Select(x => Line(x, x.Slot.ReturnQuestion is null ? "in draft" : "returned with a question")),
            .. waiting.Select(x => Line(x, "waiting for review")),
        ];
        return Work("commentary-missing",
        [
            Fact("required", "Required blocks", "COUNT", slots.Count(x => x.Slot.Required)),
            Fact("unwritten", "Required and not written", "COUNT", unwritten.Count),
            Fact("draft", "Still in draft", "COUNT", drafts.Count),
            Fact("waiting", "Waiting for review", "COUNT", waiting.Count),
        ], Some(working), "The blocks you can read for the month. Required ones are each property's overall block and its material money blocks.",
            working.Count == 0 ? "Nothing is missing." : null, chooser: chooser);
    }

    public static ToolResultData CommentaryFollowed(CommentaryBoard before, CommentaryBoard now, ToolChooserData chooser)
    {
        var current = Slots(now).ToDictionary(x => (x.Place.PlaceId, x.Slot.SubjectCode), x => x.Slot);
        var plans = Slots(before).Where(x => x.Slot.Status is not (null or CommentaryRules.Draft) && !string.IsNullOrWhiteSpace(x.Slot.Doing)).ToList();
        int narrowed = 0, widened = 0;
        var working = new List<string>();
        foreach (var (place, then) in plans)
        {
            current.TryGetValue((place.PlaceId, then.SubjectCode), out var slot);
            var line = $"{place.Name}, {then.SubjectLabel}: last time \"{then.Doing}\".";
            if (Gap(then) is { } old)
            {
                if (slot is null || Gap(slot) is not { } gap) line += $" The gap was {N0(Math.Abs(old))}; it is not a material block this month.";
                else
                {
                    if (Math.Abs(gap) < Math.Abs(old)) narrowed++;
                    else if (Math.Abs(gap) > Math.Abs(old)) widened++;
                    line += $" The gap was {N0(Math.Abs(old))} and is now {N0(Math.Abs(gap))}.";
                }
            }
            line += slot?.Status is null || slot.What is null ? " Nothing is written this month." : $" Now: \"{slot.What}\"";
            working.Add(line);
        }
        return Work("commentary-followed",
        [
            Fact("plans", "Things said to be under way", "COUNT", plans.Count),
            Fact("narrowed", "Money gaps narrowed", "COUNT", narrowed),
            Fact("widened", "Money gaps widened", "COUNT", widened),
        ], Some(working), "Last month's submitted blocks that said what was being done, beside this month. A gap that moved does not show the plan moved it.",
            plans.Count == 0 ? "Last month's commentary names nothing under way." : null, chooser: chooser);
    }

    // ---- decisions ----

    private const string NoDecision = "You are not named on a decision request.";

    /// <summary>Each figure name is scaled by its largest size across the options, then weighted. An option that lacks a weighted figure has no score.</summary>
    public static ToolResultData WeighOptions(DecisionAskDetail? d, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        const string basis = "The projected figures stored on the request. Each is divided by the largest of its name, then weighted: 100 is the best that the weights allow when every weight is positive. The weights are yours and are not kept.";
        var figures = d?.Figures ?? [];
        var names = figures.OrderBy(f => f.Option).ThenBy(f => f.FigureNo).Select(f => f.Label.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var weighed = names.Take(DecisionLab.MaxFiguresPerOption).Select((name, i) =>
        {
            var key = $"weight{i + 1}";
            var typed = inputs.TryGetValue(key, out var w);
            var by = Enumerable.Range(1, d!.Options.Count).Select(o => figures.FirstOrDefault(f => f.Option == o && string.Equals(f.Label.Trim(), name, StringComparison.OrdinalIgnoreCase))).ToList();
            return (Key: key, Name: name, Weight: typed ? w : 1m, Typed: typed, By: by);
        }).ToList();
        var total = weighed.Sum(x => Math.Abs(x.Weight));
        var options = d?.Options.Count ?? 0;
        var scores = Enumerable.Range(0, options).Select(o =>
        {
            if (total == 0) return (decimal?)null;
            var sum = 0m;
            foreach (var x in weighed.Where(x => x.Weight != 0))
            {
                if (x.By[o] is not { } figure) return null;
                var largest = x.By.Max(f => f is null ? 0m : Math.Abs(f.Projected));
                if (largest != 0) sum += x.Weight * figure.Projected / largest;
            }
            return Math.Round(sum / total * 100, 1, MidpointRounding.AwayFromZero);
        }).ToList();
        var top = scores.Max();
        var leaders = Enumerable.Range(1, options).Where(o => top is not null && scores[o - 1] == top).ToList();
        List<string> working = d is null ? [] : [.. d.Options.Select((o, i) => $"Option {i + 1}: {o}"), .. weighed.Select((x, i) => $"Figure {i + 1} is {x.Name}, weighted {N1(x.Weight)}.")];
        if (names.Count > weighed.Count) working.Add($"Not weighed: {string.Join(", ", names.Skip(weighed.Count))}.");
        var rows = weighed.Select(x => new ToolTableRowData(x.Key, $"{x.Name} ({Words(x.By.First(f => f is not null)!.Unit)})", "NUMBER", x.By.Select(f => f?.Projected).ToList())).ToList();
        if (rows.Count > 0) rows.Add(new ToolTableRowData("score", "Score", "NUMBER", scores));
        return Work("decision-weigh",
        [
            Fact("options", "Options", "COUNT", d is null ? null : options),
            Fact("figures", "Figures weighed", "COUNT", d is null ? null : weighed.Count),
            Fact("top", "Highest score", "NUMBER", top),
        ], working, basis,
            d is null ? NoDecision : figures.Count == 0 ? "No figures are stored on this request." : total == 0 ? "Give at least one figure a weight."
                : leaders.Count == 0 ? "No option has every weighted figure." : $"{string.Join(" and ", leaders.Select(o => $"Option {o}"))} {(leaders.Count == 1 ? "scores" : "score")} highest on these weights.",
            chooser: chooser, table: rows.Count == 0 ? null : new("Projected figures by option", Enumerable.Range(1, options).Select(o => $"Option {o}").ToList(), rows),
            inputs: weighed.Select(x => new ToolInputValueData(x.Key, x.Weight, !x.Typed)).ToList());
    }

    private static bool Live(DecisionAskDetail d) => d.Summary.Status is DecisionAskRules.Open or DecisionAskRules.Returned;

    public static ToolResultData VotesLeft(DecisionAskDetail? d, DateOnly today, ToolChooserData chooser)
    {
        const string basis = "The people asked on the request and their answers. Copy the reminder. Nothing is sent. Silence from a consulted person never blocks.";
        var committee = d?.Summary.IsCommittee == true;
        var asked = d?.Views.Where(v => v.Role == (committee ? DecisionAskRules.Voter : DecisionAskRules.Consulted)).ToList() ?? [];
        var waiting = asked.Where(v => v.Response is null).OrderBy(v => v.RespondBy).ThenBy(v => v.Name, StringComparer.Ordinal).ToList();
        var live = d is not null && Live(d);
        return Work("decision-votes",
        [
            Fact("in", committee ? "Votes in" : "Views in", "COUNT", d is null ? null : asked.Count - waiting.Count),
            Fact("needed", "Votes needed", "COUNT", committee ? d!.VotesNeeded : null),
            Fact("waiting", "Not yet answered", "COUNT", d is null ? null : waiting.Count),
            Fact("days", "Days until it is needed", "DAYS", live ? Days(today, d!.Summary.NeededBy) : null),
        ], waiting.Select(v => $"{v.Name}: asked to answer by {Day(v.RespondBy)}").ToList(), basis,
            d is null ? NoDecision : !live ? "This request is closed." : waiting.Count == 0 ? "Everyone asked has answered." : null,
            !live || waiting.Count == 0 ? null : Text([
                $"{d!.Summary.Title} needs a decision by {Day(d.Summary.NeededBy)}. Could you give your {(committee ? "vote" : "view")}?",
                .. waiting.Select(v => $"- {v.Name}, by {Day(v.RespondBy)}")]), chooser);
    }

    public static ToolResultData Calibration(DecisionAskDetail? d, CalibrationData? calibration, ToolChooserData chooser)
    {
        var line = calibration?.Lines.FirstOrDefault(l => l.Kind == d?.Kind);
        return Work("decision-calibration",
        [
            Fact("figures", "Reviewed figures of this kind", "COUNT", d?.Kind is null ? null : line?.Figures ?? 0),
            Fact("median", "Middle difference from projected", "PERCENT", line?.MedianDifferencePercent / 100),
            Fact("within", "Within tolerance", "COUNT", line?.WithinTolerance),
        ], d?.Figures.Where(f => f.Option == (d.ChosenOption ?? d.RecommendedOption)).Select(f => $"{f.Label}: {N1(f.Projected)} ({Words(f.Unit)}), from {f.Basis}").ToList() ?? [],
            calibration is null ? "Reviewed decisions of the same kind, compared by figure and never by person."
                : $"Reviewed decisions of the same kind, compared by figure and never by person. Within tolerance means within {calibration.TolerancePercent}%. Fewer than {calibration.MinFigures} figures give no middle value.",
            d is null ? NoDecision : d.Kind is null ? "This request has no kind, so there is nothing to compare with." : line is null ? "No decision of this kind has been reviewed yet." : null,
            chooser: chooser);
    }

    public static ToolResultData MinuteDraft(DecisionAskDetail? d, ToolChooserData chooser)
    {
        const string basis = "What the request holds. Edit it before you use it. Nothing is sent or recorded.";
        if (d is null) return Work("decision-minute", [], [], basis, NoDecision, chooser: chooser);
        List<string> draft = [$"Minute: {d.Summary.Title}", $"Asked by {d.Summary.RequesterName}. Decider: {d.Summary.DeciderName}.", $"Question: {d.Question}", "Options:"];
        draft.AddRange(d.Options.Select((o, i) => $"{i + 1}. {o}{(i + 1 == d.RecommendedOption ? " (recommended)" : "")}"));
        if (d.Recommendation is not null) draft.Add($"Reason for the recommendation: {d.Recommendation}");
        if (d.Views.Count > 0)
        {
            draft.Add("Views:");
            draft.AddRange(d.Views.Select(v => $"- {v.Name}: {(v.Response is null ? "no answer" : Words(v.Response))}{(v.Option is { } o ? $", option {o}" : "")}{(v.Note is null ? "" : $". {v.Note}")}"));
        }
        draft.Add(d.ChosenOption is { } chosen ? $"Decision: option {chosen}, {d.Options[chosen - 1]}. By {d.DecidedByName}{(d.CoveringForName is null ? "" : $" for {d.CoveringForName}")}." : "Decision: ");
        draft.Add(d.ChosenOption is null ? "Reason: " : $"Reason: {d.Reason}");
        if (d.ReviewDate is { } review) draft.Add($"Review on {Day(review)}.");
        return Work("decision-minute", [], [], basis, draft: Text(draft), chooser: chooser);
    }
}
