using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools of the Me pages (TE8 part 1). Each source is read as the person, by its own page's rules; nothing is written.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? MeTool(string code, UserRecord user, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyList<Guid> propertyIds, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "meeting-timer" => MeetingToolAsync(user, choices, (pack, meeting, chooser) => ToolCalculators.AgendaTimer(pack, meeting, inputs, chooser), ct),
        "meeting-carried" => MeetingToolAsync(user, choices, (_, meeting, chooser) => ToolCalculators.CarriedTopics(meeting, chooser), ct),
        "meeting-preread" => MeetingToolAsync(user, choices, ToolCalculators.PreRead, ct),
        "cover-hear" => WhenHeardAsync(user, inputs, ct),
        "slack-failures" => SlackFailuresAsync(ct),
        "slack-shares" => SlackSharesAsync(user, permissions, ct),
        "snapshot-compare" => SnapshotCompareAsync(user, choices, ct),
        "since-changes" => SinceChangesAsync(user, choices, ct),
        "weekly-note" => WeeklyNoteAsync(user, ct),
        "decision-follow" => DecisionFollowAsync(user, scope, ct),
        "ratio-sums" => Task.FromResult(Recorded(ToolCalculators.RatioOfSums(inputs), true)),
        "compare-gap" => GapToBestAsync(user.Id, scope, propertyIds, ct),
        "access-reviews" => AccessReviewsAsync(user, inputs, ct),
        "access-delegations" => DelegationsAsync(user, permissions, ct),
        "cert-runway" => CertificationAsync(ct),
        "fresh-headroom" => HeadroomHoursAsync(ct),
        "duty-gaps" => DutyGapsAsync(user, ct),
        "duty-away" => DutyAwayAsync(user, choices, ct),
        "report-next" => ReportRunsAsync(user, ct),
        "report-recipients" => RecipientsAsync(user, ct),
        "myc-backlog" => MycroftBacklogAsync(inputs, ct),
        "myc-failures" => MycroftFailuresAsync(ct),
        "myc-noisy" => NoisyRulesAsync(ct),
        "myc-threshold" => RuleThresholdAsync(inputs, choices, ct),
        "myc-changed" => ChangedSettingsAsync(ct),
        "myc-watch" => SimulatorWatchAsync(ct),
        "myc-digest" => ShiftDigestAsync(ct),
        "winston-time" => WinstonTimeAsync(inputs, ct),
        "winston-low" => WinstonLowAsync(ct),
        _ => null,
    };

    private async Task<ToolRun> MeetingToolAsync(UserRecord user, IReadOnlyDictionary<string, string> choices,
        Func<MeetingPackData?, MeetingDetail?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var list = (await meetingPacks.PacksAsync(user, ct)).Items.Where(p => p.IsActive).OrderBy(p => p.NextMeetingDate).ToList();
        var (pack, chooser) = Among(list, choices, "pack", "Meeting", p => p.PackId.ToString(), p => p.Title);
        var meeting = pack is null ? null : await meetings.GetAsync(user, pack.PackId, ct);
        return Recorded(work(pack, meeting, chooser), pack is not null);
    }

    private async Task<ToolRun> WhenHeardAsync(UserRecord user, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct) =>
        Recorded(ToolCalculators.WhenWouldIHear(await inboxes.SettingsAsync(user, ct), inputs), true);

    private async Task<ToolRun> SlackFailuresAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.SlackFailures(await slackHealth.HealthAsync(ct)), true);

    private async Task<ToolRun> SlackSharesAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct) =>
        Recorded(ToolCalculators.SlackShares(await slackShares.ListAsync(user, permissions, ct), clock.Today), true);

    private async Task<ToolRun> SnapshotCompareAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await snapshots.SnapshotsAsync(user, ct)).Items.OrderByDescending(s => s.AsOfDate).ToList();
        static string Value(SnapshotSummary s) => s.SnapshotId.ToString();
        static string Name(SnapshotSummary s) => $"{s.Title} ({s.AsOfDate:yyyy-MM-dd})";
        var (one, first) = Among(list, choices, "snapshot", "Snapshot", Value, Name);
        // Only a copy of the same page can be set beside it.
        var same = list.Where(s => one is not null && s.Dashboard == one.Dashboard && s.SnapshotId != one.SnapshotId).ToList();
        var chosen = choices.TryGetValue("against", out var v) && same.All(s => Value(s) != v) ? new Dictionary<string, string>() : choices;
        var (other, second) = Among(same, chosen, "against", "Set against", Value, Name);
        var left = one is null ? null : await snapshots.SnapshotAsync(user, one.SnapshotId, ct);
        var right = other is null ? null : await snapshots.SnapshotAsync(user, other.SnapshotId, ct);
        return Recorded(ToolCalculators.SnapshotDiff(left, right, [first, second]), right is not null);
    }

    private DateTime DaysAgo(int days) => clock.UtcNow.AddDays(-days);

    private async Task<ToolRun> SinceChangesAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var since = ChosenDay(choices, "since") is { } d ? d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) : DaysAgo(MeToolParameters.SinceDays);
        return Recorded(ToolCalculators.SinceChanges(await teamwork.SinceAsync(user, since, ct)), true);
    }

    private async Task<ToolRun> WeeklyNoteAsync(UserRecord user, CancellationToken ct)
    {
        var since = await teamwork.SinceAsync(user, DaysAgo(MeToolParameters.SinceDays), ct);
        var box = await inboxes.InboxAsync(user, ct);
        return Recorded(ToolCalculators.WeeklyNote(since, box.NeedsMe, clock.Today, clock.UtcNow), true);
    }

    private async Task<ToolRun> DecisionFollowAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var all = (await teamwork.DecisionsAsync(user, s.Filter.PropertyId, ct)).Items.OrderByDescending(d => d.DecidedDate).ToList();
        var rows = new List<ToolCalculators.DecisionFollowRow>();
        var reads = 0;
        foreach (var d in all)
        {
            ActionItem? action = null;
            if (d.ActionId is { } id)
            {
                if (reads++ == WorkToolParameters.DetailRead) break;
                try { action = await workItems.GetActionAsync(user, id, ct); }
                catch (ApiException) { }
            }
            rows.Add(new ToolCalculators.DecisionFollowRow(d, action));
        }
        return Recorded(ToolCalculators.DecisionFollow(rows, rows.Count < all.Count, clock.Today), true);
    }

    private async Task<ToolRun> AccessReviewsAsync(UserRecord user, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct) =>
        Recorded(ToolCalculators.ReviewsPerWeek(await accessReviews.ReviewListAsync(user, ct), inputs, clock.UtcNow), true);

    private async Task<ToolRun> DelegationsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct) =>
        Recorded(ToolCalculators.Delegations(await accessReviews.ListAsync(user, permissions.Contains(PermissionCodes.AdminAccess), ct), clock.UtcNow), true);

    private async Task<ToolRun> CertificationAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.CertificationRunway(await governance.CalendarAsync(ct)), true);

    private async Task<ToolRun> HeadroomHoursAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.FreshnessHeadroom(await governance.DataGovernanceAsync(ct)), true);

    private async Task<ToolRun> DutyGapsAsync(UserRecord user, CancellationToken ct) =>
        Recorded(ToolCalculators.CoverageGaps(await dutyOverview.OverviewAsync(user, false, ct)), true);

    private sealed record Lead(Guid Id, string Name);

    private async Task<ToolRun> DutyAwayAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var overview = await dutyOverview.OverviewAsync(user, false, ct);
        var leads = overview.Assignments.Select(a => new Lead(a.PrimaryUserId, a.PrimaryName)).Distinct().OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        var (person, chooser) = Among(leads, choices, "person", "Person", p => p.Id.ToString(), p => p.Name);
        return Recorded(ToolCalculators.DutyAway(overview, person?.Id, chooser), person is not null);
    }

    private async Task<ToolRun> ReportRunsAsync(UserRecord user, CancellationToken ct)
    {
        var scheduled = new List<ToolCalculators.ReportNext>();
        foreach (var r in await reports.ListReportsAsync(user.Id, MeToolParameters.ReportsRead, ct))
            if (await reports.GetScheduleAsync(user.Id, r.ReportId, ct) is { IsEnabled: true } s) scheduled.Add(new ToolCalculators.ReportNext(r.ReportName, ReportMapper.Map(s).NextRunAtUtc));
        var jobs = (await reports.ListJobsAsync(user.Id, null, MeToolParameters.ReportsRead, ct)).Select(j => ReportMapper.Map(j, clock.UtcNow)).ToList();
        return Recorded(ToolCalculators.ReportRuns(scheduled, jobs, clock.UtcNow), true);
    }

    private async Task<ToolRun> RecipientsAsync(UserRecord user, CancellationToken ct)
    {
        var recipients = new List<RecipientData>();
        var deliveries = new List<(string, DeliveryData)>();
        foreach (var r in await reports.ListReportsAsync(user.Id, MeToolParameters.ReportsRead, ct))
        {
            recipients.AddRange((await reportRecipients.RecipientsAsync(user, false, r.ReportId, ct)).Items);
            deliveries.AddRange((await reportRecipients.DeliveriesAsync(user, r.ReportId, ct)).Items.Select(d => (r.ReportName, d)));
        }
        return Recorded(ToolCalculators.RecipientProblems(recipients, deliveries), true);
    }

    private async Task<ToolRun> MycroftBacklogAsync(IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct) =>
        Recorded(ToolCalculators.MycroftBacklog(await mycroftHealth.OverviewAsync(ct), inputs), true);

    private async Task<ToolRun> MycroftFailuresAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.MycroftFailures(await mycroftConsole.DeliveryAsync(null, ct)), true);

    private async Task<ToolRun> NoisyRulesAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.NoisyRules(await mycroftRules.RulesAsync(ct), await mycroftRules.AdminFindingsAsync("all", null, null, MeToolParameters.FindingsRead, ct)), true);

    private sealed record RuleChoice(string Code, string Name);

    private async Task<ToolRun> RuleThresholdAsync(IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var rules = (await mycroftRules.RulesAsync(ct)).Items.OrderByDescending(r => r.FindingsTotal).ThenBy(r => r.RuleCode, StringComparer.Ordinal)
            .Select(r => new RuleChoice(r.RuleCode, $"{r.RuleCode} {r.RuleName}")).ToList();
        var (rule, chooser) = Among(rules, choices, "rule", "Monitor", r => r.Code, r => r.Name);
        var read = new List<MycroftAdminFindingDetail>();
        if (rule is not null)
            foreach (var f in (await mycroftRules.AdminFindingsAsync("all", null, rule.Code, MeToolParameters.ThresholdRead, ct)).Items)
                read.Add(await mycroftConsole.FindingAsync(f.Finding.Id, ct));
        return Recorded(ToolCalculators.ThresholdWhatIf(read, inputs, chooser), read.Count > 0);
    }

    private async Task<ToolRun> ChangedSettingsAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.ChangedSettings(await mycroftSettings.ListAsync(false, ct)), true);

    private async Task<ToolRun> SimulatorWatchAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.SimulatorWatch(await simulator.OverviewAsync(ct)), true);

    private async Task<ToolRun> ShiftDigestAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.ShiftDigest(await mycroftHealth.OverviewAsync(ct), await mycroftActivity.SummaryAsync(ct), clock.UtcNow), true);

    private async Task<ToolRun> WinstonTimeAsync(IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct) =>
        Recorded(ToolCalculators.WinstonTime(await mycroftConsole.WinstonBriefingAsync(ct), inputs), true);

    private async Task<ToolRun> WinstonLowAsync(CancellationToken ct) =>
        Recorded(ToolCalculators.WinstonLow(await mycroftConsole.WinstonBriefingAsync(ct)), true);

    private async Task<ToolRun> GapToBestAsync(long userKey, ToolScope s, IReadOnlyList<Guid> propertyIds, CancellationToken ct)
    {
        var run = await CompareAsync(userKey, s, propertyIds, ct);
        return run with { Data = ToolCalculators.GapToBest(run.Data) };
    }
}
