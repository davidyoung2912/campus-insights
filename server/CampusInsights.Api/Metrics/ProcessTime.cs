namespace CampusInsights.Api.Metrics;

/// <summary>One step of one case. The case reference is only used to group; it is never returned. No person is part of this.</summary>
public sealed record ProcessStepInput(string Process, string CaseRef, int Sequence, string Step, string Team, DateOnly Entered, DateOnly? Left, bool IsReturn);

public sealed record ProcessChangeInput(string Process, DateOnly ChangeDate, string Description);

public sealed record ProcessStepView(string Step, string Team, int Completed, decimal? MedianDays, int Waiting, int? OldestWaitingDays, int Returns);

/// <summary>Cycle days before and after a recorded change, by when the case started. Two figures with their counts, not the effect of the change.</summary>
public sealed record ProcessChangeView(DateOnly ChangeDate, string Description, int BeforeCases, decimal? BeforeMedianDays, int AfterCases, decimal? AfterMedianDays);

public sealed record ProcessView(string Process, string Title, int Cases, int FinishedCases, decimal? MedianCaseDays, decimal? ReturnShare, IReadOnlyList<ProcessStepView> Steps, ProcessChangeView? Change);

/// <summary>Where the company's time goes (industry expansion V6d). By step and team only. Pure.</summary>
public static class ProcessTime
{
    private static readonly (string Code, string Title)[] Known =
        [("LEAD", "Lead to lease"), ("TURN", "Unit turn"), ("PURCHASE", "Purchase"), ("DEPOSIT", "Deposit return"), ("APPROVAL", "Approval")];

    /// <summary>Null when there is nothing to take the middle of, never 0.</summary>
    public static decimal? Median(IEnumerable<int> values)
    {
        var sorted = values.Order().ToList();
        if (sorted.Count == 0) return null;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2m;
    }

    public static IReadOnlyList<ProcessView> Build(IReadOnlyCollection<ProcessStepInput> steps, IReadOnlyCollection<ProcessChangeInput> changes, DateOnly today)
    {
        // Nothing dated after today has happened yet: a later step is not there, and a later exit is still open.
        var known = steps.Where(s => s.Entered <= today).Select(s => s.Left is { } l && l > today ? s with { Left = null } : s).ToList();
        var views = new List<ProcessView>();
        foreach (var (code, title) in Known)
        {
            var own = known.Where(s => s.Process == code).ToList();
            if (own.Count == 0) continue;
            var cases = own.GroupBy(s => s.CaseRef).Select(g => new
            {
                Start = g.Min(s => s.Entered), Finished = g.All(s => s.Left is not null), End = g.Max(s => s.Left ?? s.Entered), Returned = g.Any(s => s.IsReturn),
            }).ToList();
            var finished = cases.Where(c => c.Finished).ToList();

            var stepViews = own.GroupBy(s => (s.Step, s.Team)).OrderBy(g => g.Min(s => s.Sequence)).ThenBy(g => g.Key.Step, StringComparer.Ordinal).Select(g =>
            {
                var done = g.Where(s => s.Left is not null).ToList();
                var open = g.Where(s => s.Left is null).ToList();
                return new ProcessStepView(g.Key.Step, g.Key.Team, done.Count, Median(done.Select(s => s.Left!.Value.DayNumber - s.Entered.DayNumber)), open.Count,
                    open.Count == 0 ? null : open.Max(s => today.DayNumber - s.Entered.DayNumber), g.Count(s => s.IsReturn));
            }).ToList();

            ProcessChangeView? change = null;
            if (changes.Where(c => c.Process == code && c.ChangeDate <= today).OrderByDescending(c => c.ChangeDate).FirstOrDefault() is { } latest)
            {
                var before = finished.Where(c => c.Start < latest.ChangeDate).Select(c => c.End.DayNumber - c.Start.DayNumber).ToList();
                var after = finished.Where(c => c.Start >= latest.ChangeDate).Select(c => c.End.DayNumber - c.Start.DayNumber).ToList();
                change = new ProcessChangeView(latest.ChangeDate, latest.Description, before.Count, Median(before), after.Count, Median(after));
            }

            views.Add(new ProcessView(code, title, cases.Count, finished.Count, Median(finished.Select(c => c.End.DayNumber - c.Start.DayNumber)),
                Math.Round((decimal)cases.Count(c => c.Returned) / cases.Count, 4), stepViews, change));
        }
        return views;
    }
}
