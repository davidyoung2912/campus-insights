using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>The access, governance, responsibility and report tools. Pure.</summary>
public static partial class ToolCalculators
{
    // ---- access ----

    public static ToolResultData ReviewsPerWeek(AccessReviewData review, IReadOnlyDictionary<string, decimal> inputs, DateTime now)
    {
        var weeks = (int)inputs.GetValueOrDefault("weeks", MeToolParameters.ReviewWeeks);
        var due = review.Items.Where(i => i.CanReview && (i.LastReviewedAtUtc is not { } at || at.AddDays(review.ReviewCycleDays) <= now)).ToList();
        var domains = due.GroupBy(i => i.DomainCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{Lower(g.Key)}: {g.Count()}").ToList();
        return Work("access-reviews",
        [
            Fact("due", "Due a review", "COUNT", due.Count),
            Fact("never", "Never reviewed", "COUNT", due.Count(i => i.LastReviewedAtUtc is null)),
            Fact("weekly", "A week, to finish", "COUNT", Math.Ceiling(due.Count / (decimal)weeks)),
            Fact("flagged", "Flagged", "COUNT", due.Count(i => i.Flags.Count > 0)),
        ], domains, $"Grants you may review that were never reviewed or not within {review.ReviewCycleDays} days, over {weeks} weeks. Record each on the access page.",
            due.Count == 0 ? "No grant you may review is due." : null);
    }

    public static ToolResultData Delegations(DelegationListData data, DateTime now)
    {
        var waiting = data.Items.Where(d => d.StatusCode == "PENDING").OrderBy(d => d.RequestedAtUtc).ToList();
        var ending = data.Items.Where(d => d.StatusCode == "APPROVED" && d.ExpiresAtUtc > now && d.ExpiresAtUtc <= now.AddDays(MeToolParameters.SoonDays)).OrderBy(d => d.ExpiresAtUtc).ToList();
        return Work("access-delegations",
        [
            Fact("waiting", "Waiting for a decision", "COUNT", waiting.Count),
            Fact("ending", "Ending soon", "COUNT", ending.Count),
        ], Some([.. ending.Select(d => $"Ends {Day(Date(d.ExpiresAtUtc))}: {d.DelegateName}, {d.ScopeName}, asked by {d.RequestedByName}"),
                 .. waiting.Select(d => $"Waiting: {d.DelegateName}, {d.ScopeName}, asked by {d.RequestedByName} on {Day(Date(d.RequestedAtUtc))}")]),
            $"Temporary access you can see. Ending soon means within {MeToolParameters.SoonDays} days.",
            waiting.Count + ending.Count == 0 ? "Nothing is waiting or ending soon." : null);
    }

    // ---- governance ----

    public static ToolResultData CertificationRunway(CertificationCalendarData calendar)
    {
        var near = calendar.Items.Where(i => i.DaysUntilDue is null or <= MeToolParameters.RunwayDays)
            .OrderBy(i => i.DaysUntilDue ?? int.MinValue).ThenBy(i => i.MetricCode, StringComparer.Ordinal).ToList();
        var owners = near.GroupBy(i => i.OwnerRoleCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{Lower(g.Key)}: {g.Count()}");
        return Work("cert-runway",
        [
            Fact("overdue", "Overdue", "COUNT", calendar.Overdue),
            Fact("never", "Never reviewed", "COUNT", calendar.NeverReviewed),
            Fact("month", "Due in 30 days", "COUNT", near.Count(i => i.DaysUntilDue is >= 0 and <= 30)),
            Fact("quarter", "Due in 90 days", "COUNT", near.Count(i => i.DaysUntilDue is >= 0 and <= MeToolParameters.RunwayDays)),
        ], [.. owners, .. Some(near.Select(i => $"{i.MetricCode} {i.MetricName}: " + i.DaysUntilDue switch
            {
                null => "never reviewed",
                < 0 and var d => $"{-d} days overdue",
                var d => $"due in {d} days",
            }).ToList())],
            "The certification calendar, counted by owner role and then listed, the most pressing first. Reviews are recorded on the governance page.",
            near.Count == 0 ? $"Nothing is due within {MeToolParameters.RunwayDays} days." : null);
    }

    public static ToolResultData FreshnessHeadroom(DataGovernanceData data)
    {
        var order = data.Datasets.OrderBy(d => d.LimitHours - d.AgeHours).ThenBy(d => d.DatasetCode, StringComparer.Ordinal).ToList();
        return Work("fresh-headroom",
        [
            Fact("overdue", "Overdue", "COUNT", data.OverdueCount),
            Fact("near", "Within a quarter of the limit", "COUNT", order.Count(d => !d.IsOverdue && d.LimitHours - d.AgeHours <= d.LimitHours / 4.0)),
        ], Some(order.Select(d =>
            {
                var left = (decimal)(d.LimitHours - d.AgeHours);
                return $"{d.DatasetCode}: {(d.IsOverdue ? $"{N0(-left)} hours overdue" : $"{N0(left)} hours left")} of {d.LimitHours}";
            }).ToList()),
            "Each dataset's age against its own limit, or its class limit. Nothing forecasts when the next load arrives.",
            order.Count == 0 ? "No dataset is listed." : null);
    }

    // ---- responsibilities ----

    public static ToolResultData CoverageGaps(ResponsibilityOverview overview)
    {
        string Label(string code) => overview.Duties.FirstOrDefault(d => d.DutyCode == code)?.Label ?? code;
        // Listed by name: a count of duties says nothing about how well anyone does them.
        var people = overview.Assignments.GroupBy(a => (a.PrimaryUserId, a.PrimaryName)).OrderBy(g => g.Key.PrimaryName, StringComparer.Ordinal)
            .Select(g => $"{g.Key.PrimaryName}: leads {g.Count()}");
        var gaps = overview.Gaps.OrderByDescending(g => g.NoPrimary).ThenBy(g => g.PropertyName, StringComparer.Ordinal)
            .Select(g => $"{g.PropertyName}, {Label(g.DutyCode)}: {(g.NoPrimary ? "nobody" : "no backup")}");
        return Work("duty-gaps",
        [
            Fact("nobody", "Duties with nobody", "COUNT", overview.Gaps.Count(g => g.NoPrimary)),
            Fact("nobackup", "Without a backup", "COUNT", overview.Gaps.Count(g => !g.NoPrimary)),
        ], [.. Some(gaps.ToList()), .. Some(people.ToList())],
            "The gaps and names on the responsibilities page, for the places you see. Set a duty there.",
            overview.Gaps.Count == 0 ? "Every duty has a lead and a backup." : null);
    }

    public static ToolResultData DutyAway(ResponsibilityOverview overview, Guid? person, ToolChooserData chooser)
    {
        var theirs = overview.Assignments.Where(a => a.PrimaryUserId == person).ToList();
        string Place(DutyAssignment a) => overview.Scopes.FirstOrDefault(s => s.ScopeId == a.ScopeId)?.Name ?? "a wider area";
        return Work("duty-away",
        [
            Fact("leads", "Duties led", "COUNT", person is null ? null : theirs.Count),
            Fact("open", "With no backup", "COUNT", person is null ? null : theirs.Count(a => a.BackupUserId is null)),
        ], Some(theirs.OrderBy(a => a.BackupUserId is null ? 0 : 1).ThenBy(Place, StringComparer.Ordinal)
            .Select(a => $"{Place(a)}, {overview.Duties.FirstOrDefault(d => d.DutyCode == a.DutyCode)?.Label ?? a.DutyCode}: {a.BackupName ?? "no backup"}").ToList()),
            "The duties the person is named to lead, with who is named behind them. Cover and handovers are set on their own pages.",
            person is null ? "Nobody is named to lead a duty." : null, chooser: chooser);
    }

    // ---- reports ----

    public sealed record ReportNext(string Name, DateTime? NextRunUtc);

    public static ToolResultData ReportRuns(IReadOnlyList<ReportNext> scheduled, IReadOnlyList<ExportJobData> jobs, DateTime now)
    {
        var next = scheduled.Where(s => s.NextRunUtc is not null).OrderBy(s => s.NextRunUtc).ToList();
        var ending = jobs.Where(j => j.ExpiresAtUtc > now && j.ExpiresAtUtc <= now.AddDays(MeToolParameters.DownloadSoonDays)).OrderBy(j => j.ExpiresAtUtc).ToList();
        var failed = jobs.Count(j => j.FailureCode is not null);
        return Work("report-next",
        [
            Fact("scheduled", "Reports scheduled", "COUNT", next.Count),
            Fact("ending", "Downloads ending soon", "COUNT", ending.Count),
            Fact("failed", "Exports failed", "COUNT", failed),
        ], Some([.. next.Select(s => $"{s.Name}: runs {Day(Date(s.NextRunUtc!.Value))}"),
                 .. ending.Select(j => $"{Lower(j.ExportType)} made {Day(Date(j.CreatedAtUtc))}: ends {Day(Date(j.ExpiresAtUtc!.Value))}")]),
            $"Your own reports and recent exports. Ending soon means within {MeToolParameters.DownloadSoonDays} days.",
            next.Count + ending.Count + failed == 0 ? "Nothing is scheduled, ending or failed." : null);
    }

    public static ToolResultData RecipientProblems(IReadOnlyList<RecipientData> recipients, IReadOnlyList<(string Report, DeliveryData Delivery)> deliveries)
    {
        var waiting = recipients.Where(r => r.StatusCode == "PENDING").ToList();
        var failed = deliveries.Where(d => d.Delivery.FailureCode is not null).ToList();
        return Work("report-recipients",
        [
            Fact("recipients", "Recipients", "COUNT", recipients.Count),
            Fact("waiting", "Waiting for approval", "COUNT", waiting.Count),
            Fact("failed", "Deliveries failed", "COUNT", failed.Count),
        ], Some([.. waiting.Select(r => $"{r.ReportName}: {r.RecipientName} is waiting for approval"),
                 .. failed.Select(d => $"{d.Report}: to {d.Delivery.RecipientName} on {Day(Date(d.Delivery.QueuedAtUtc))} failed ({Lower(d.Delivery.FailureCode!)})")]),
            "Your own reports. Sending is simulated.", waiting.Count + failed.Count == 0 ? "No recipient is waiting and no delivery has failed." : null);
    }
}
