using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values of the Me tools, untuned.</summary>
public static class MeToolParameters
{
    public const int DefaultMeetingMinutes = 60;
    /// <summary>The hour "When would I hear" starts at.</summary>
    public const int DefaultHour = 22;
    /// <summary>Days ahead counted as ending soon.</summary>
    public const int ShareSoonDays = 30;
    /// <summary>Days back "What changed since" starts.</summary>
    public const int SinceDays = 7;
    /// <summary>Weeks an access review is spread over.</summary>
    public const int ReviewWeeks = 4;
    /// <summary>Days ahead a delegation counts as ending soon.</summary>
    public const int SoonDays = 14;
    /// <summary>Days ahead the certification runway looks.</summary>
    public const int RunwayDays = 90;
    /// <summary>Days ahead a download counts as ending soon.</summary>
    public const int DownloadSoonDays = 3;
    /// <summary>Reports read in full by a tool that needs each one.</summary>
    public const int ReportsRead = 20;
    /// <summary>Events an hour the backlog tool starts at.</summary>
    public const int ClearRate = 500;
    /// <summary>Findings read for the noisy-rule count.</summary>
    public const int FindingsRead = 200;
    /// <summary>Findings read in full by the threshold what-if.</summary>
    public const int ThresholdRead = 30;
    /// <summary>Minutes a confirmed proposal is taken to save.</summary>
    public const int MinutesEach = 5;
    /// <summary>Resolved proposals a kind needs before its acceptance is remarked on.</summary>
    public const int ResolvedEnough = 5;
}

/// <summary>The words and counts of the Me tools. Pure; the rows are already limited to what the person may read.</summary>
public static partial class ToolCalculators
{
    private static string Lower(string code) => code.ToLowerInvariant().Replace('_', ' ');

    // ---- meetings ----

    private static IReadOnlyList<MeetingTopicData> OpenTopics(MeetingDetail? m) => m?.Topics.Where(t => t.State is not ("DONE" or "DROPPED")).ToList() ?? [];

    public static ToolResultData AgendaTimer(MeetingPackData? pack, MeetingDetail? meeting, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var minutes = (int)inputs.GetValueOrDefault("minutes", MeToolParameters.DefaultMeetingMinutes);
        List<string> items = [.. pack?.Items.OrderBy(i => i.Position).Select(i => i.Title) ?? [], .. OpenTopics(meeting).Select(t => t.Title)];
        var each = items.Count == 0 ? (int?)null : minutes / items.Count;
        var lines = items.Select((title, i) => $"{Clock(i * each!.Value)} {title}").ToList();
        if (each > 0 && minutes - each.Value * items.Count is > 0 and var spare) lines.Add($"{Clock(each.Value * items.Count)} Spare, {spare} minutes");
        return Work("meeting-timer",
        [
            Fact("items", "Items", "COUNT", items.Count),
            Fact("each", "Minutes each", "COUNT", each),
        ], [], "Equal time for each agenda item and open topic, shown as time from the start. Nothing is saved.",
            pack is null ? "No meeting pack to time." : items.Count == 0 ? "This meeting has no items." : each == 0 ? "There are more items than minutes." : null,
            lines.Count == 0 || each == 0 ? null : Text(lines), chooser);

        static string Clock(int m) => $"{m / 60}:{(m % 60).ToString("00", CultureInfo.InvariantCulture)}";
    }

    public static ToolResultData CarriedTopics(MeetingDetail? meeting, ToolChooserData chooser)
    {
        var carried = OpenTopics(meeting).Where(t => t.CarriedCount > 0).OrderByDescending(t => t.CarriedCount).ThenBy(t => t.Title, StringComparer.Ordinal).ToList();
        return Work("meeting-carried",
        [
            Fact("open", "Open topics", "COUNT", OpenTopics(meeting).Count),
            Fact("carried", "Carried over", "COUNT", carried.Count),
        ], Some(carried.Select(t => $"{t.Title}: carried {t.CarriedCount} {(t.CarriedCount == 1 ? "time" : "times")}, added by {t.AddedByName}").ToList()),
            "Open topics that have moved from one meeting to the next.",
            meeting is null ? "No meeting pack to look at." : carried.Count == 0 ? "No open topic has been carried over." : null, chooser: chooser);
    }

    public static ToolResultData PreRead(MeetingPackData? pack, MeetingDetail? meeting, ToolChooserData chooser)
    {
        var topics = OpenTopics(meeting);
        var actions = meeting?.Actions.OrderByDescending(a => a.Late).ThenBy(a => a.DueDate ?? DateOnly.MaxValue).ToList() ?? [];
        var lines = new List<string>();
        if (pack is not null)
        {
            lines.Add($"{pack.Title}, {Day(pack.NextMeetingDate)}");
            Section("Agenda", pack.Items.OrderBy(i => i.Position).Select(i => i.Title));
            Section("Open topics", topics.Select(t => t.Title));
            Section("Open actions", actions.Select(a => $"{a.Title} ({a.OwnerName ?? "no owner"}{(a.DueDate is { } d ? $", due {Day(d)}" : "")}{(a.Late ? ", late" : "")})"));
        }
        return Work("meeting-preread",
        [
            Fact("topics", "Open topics", "COUNT", topics.Count),
            Fact("actions", "Open actions", "COUNT", actions.Count),
            Fact("late", "Late", "COUNT", actions.Count(a => a.Late)),
        ], [], "Copy. Nothing is sent. The figures behind each agenda item are on its own page.",
            pack is null ? "No meeting pack to write up." : null, pack is null ? null : Text(lines), chooser);

        void Section(string title, IEnumerable<string> rows)
        {
            var list = rows.ToList();
            if (list.Count == 0) return;
            lines.Add("");
            lines.Add(title + ":");
            lines.AddRange(list.Select(r => "- " + r));
        }
    }

    // ---- notices ----

    public static ToolResultData WhenWouldIHear(CommSettingsData settings, IReadOnlyDictionary<string, decimal> inputs)
    {
        var hour = (int)inputs.GetValueOrDefault("hour", MeToolParameters.DefaultHour);
        var quiet = settings is { QuietStartMinute: { } start, QuietEndMinute: { } end } && NotificationRules.IsQuiet(new QuietHours(start, end), hour * 60);
        var lines = new List<string> { "The app list: always, at once." };
        foreach (var channel in settings.Channels)
        {
            var name = channel == NotificationChannels.Slack ? "Slack" : "Email";
            var choices = settings.Preferences.Where(p => p.ChannelCode == channel).ToList();
            if (choices.Count == 0)
                lines.Add(channel == NotificationChannels.Slack
                    ? $"Slack: your own assignments and questions, once your account is linked{(quiet ? "; the ones that can wait are held until quiet hours end" : "")}."
                    : "Email: nothing, as you have chosen no kind.");
            else
                lines.AddRange(choices.Select(p =>
                    $"{name}, {settings.Kinds.FirstOrDefault(k => k.KindCode == p.KindCode)?.Label ?? p.KindCode}: " + p.ModeCode switch
                    {
                        CommModes.Off => "off.",
                        CommModes.Daily => "in the daily summary.",
                        _ => quiet ? "held until quiet hours end." : "sent as it happens.",
                    }));
        }
        return Work("cover-hear",
        [
            Fact("chosen", "Choices you have set", "COUNT", settings.Preferences.Count),
            Fact("muted", "Muted records", "COUNT", settings.Mutes.Count),
        ], lines, "Your saved choices, applied to the hour entered. A notice that needs you now is not emailed as well as shown, and an urgent one is not held on Slack. Sending is simulated.",
            $"At {hour.ToString("00", CultureInfo.InvariantCulture)}:00 UTC {(quiet ? "your quiet hours are on" : "quiet hours are not on")}.");
    }

    // ---- Slack ----

    public static ToolResultData SlackFailures(SlackHealthData health)
    {
        var causes = health.Problems.GroupBy(p => p.Error ?? "No cause recorded").OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
        return Work("slack-failures",
        [
            Fact("failed", "Failed", "COUNT", health.Queue.Failed),
            Fact("unconfirmed", "Unconfirmed", "COUNT", health.Queue.Unconfirmed),
            Fact("pending", "Waiting to send", "COUNT", health.Queue.Pending),
        ], Some(causes.Select(g => $"{g.Key}: {g.Count()}, in {string.Join(", ", g.Select(p => p.Channel).Distinct().Order(StringComparer.Ordinal))}").ToList()),
            "The problem messages listed on this page, by the error recorded. Send one again from the page. Slack is simulated.",
            causes.Count == 0 ? "No delivery problem is listed." : null);
    }

    public static ToolResultData SlackShares(SlackExternalData data, DateOnly today)
    {
        var waiting = data.Shares.Where(s => s.Status == "PROPOSED").ToList();
        var ending = data.Shares.Where(s => s.Status == "APPROVED" && Days(today, s.ExpiresOn) <= MeToolParameters.ShareSoonDays).OrderBy(s => s.ExpiresOn).ToList();
        return Work("slack-shares",
        [
            Fact("waiting", "Waiting for approval", "COUNT", waiting.Count),
            Fact("ending", "Ending soon", "COUNT", ending.Count),
            Fact("yours", "You can approve", "COUNT", waiting.Count(s => s.CanApprove)),
        ], Some([.. waiting.Select(s => $"Waiting: {s.Organisation} in {s.Channel}, asked by {s.RequestedBy}"),
                 .. ending.Select(s => $"Ends {Day(s.ExpiresOn)}: {s.Organisation} in {s.Channel}")]),
            $"Channels shared outside that you can see. Ending soon means within {MeToolParameters.ShareSoonDays} days.",
            waiting.Count + ending.Count == 0 ? "Nothing is waiting or ending soon." : null);
    }

    // ---- snapshots ----

    /// <summary>Rows are matched by their first column.</summary>
    public static ToolResultData SnapshotDiff(SnapshotDetailData? one, SnapshotDetailData? other, IReadOnlyList<ToolChooserData> choosers)
    {
        var lines = new List<string>();
        int changed = 0, added = 0, gone = 0;
        if (one is not null && other is not null)
        {
            static Dictionary<string, IReadOnlyList<string>> Keyed(SnapshotDetailData s) => s.Rows.Where(r => r.Count > 0).GroupBy(r => r[0]).ToDictionary(g => g.Key, g => g.First());
            var (early, late) = one.Summary.AsOfDate <= other.Summary.AsOfDate ? (one, other) : (other, one);
            var before = Keyed(early);
            var after = Keyed(late);
            foreach (var (name, row) in after)
            {
                if (!before.TryGetValue(name, out var was)) { added++; lines.Add($"{name}: only in the later copy"); continue; }
                var differences = late.Columns.Select((column, i) => (column, i, at: early.Columns.ToList().IndexOf(column)))
                    .Where(c => c.i > 0 && c.at >= 0 && c.i < row.Count && c.at < was.Count && row[c.i] != was[c.at])
                    .Select(c => $"{c.column} {was[c.at]} to {row[c.i]}").ToList();
                if (differences.Count > 0) { changed++; lines.Add($"{name}: {string.Join(", ", differences)}"); }
            }
            foreach (var name in before.Keys.Where(k => !after.ContainsKey(k))) { gone++; lines.Add($"{name}: only in the earlier copy"); }
        }
        var same = one is null || other is null;
        return new ToolResultData("snapshot-compare", false, null, [],
        [
            Fact("changed", "Rows changed", "COUNT", same ? null : changed),
            Fact("added", "Rows added", "COUNT", same ? null : added),
            Fact("gone", "Rows gone", "COUNT", same ? null : gone),
        ], null, null, Some(lines), "Rows are matched by their first column; the values are the text kept in each copy, earlier first.",
            same ? "Two snapshots of the same page are needed." : lines.Count == 0 ? "The two copies show the same rows." : null, null, choosers);
    }

    // ---- since, weekly and decisions ----

    private static IEnumerable<string> Block(string title, IReadOnlyList<SinceItemData> items) =>
        items.Count == 0 ? [] : ["", title + ":", .. items.Select(i => $"- {i.Title}{(i.Detail is null ? "" : $": {i.Detail}")}")];

    public static ToolResultData SinceChanges(SinceData since)
    {
        List<string> lines = [.. Block("Now yours", since.NowYours), .. Block("Decided", since.Decided), .. Block("Moved", since.Moved), .. Block("Wins", since.Wins)];
        var from = Day(Date(since.SinceUtc));
        return Work("since-changes",
        [
            Fact("yours", "Now yours", "COUNT", since.NowYours.Count),
            Fact("decided", "Decided", "COUNT", since.Decided.Count),
            Fact("moved", "Moved", "COUNT", since.Moved.Count),
            Fact("wins", "Wins", "COUNT", since.Wins.Count),
        ], [], "What the app recorded that you may see. Each list is capped by the server. A movement states no cause.",
            lines.Count == 0 ? $"Nothing recorded since {from}." : null, lines.Count == 0 ? null : Text([$"Since {from}", .. lines]));
    }

    public static ToolResultData WeeklyNote(SinceData since, IReadOnlyList<InboxRow> needsMe, DateOnly today, DateTime now)
    {
        var late = InOrder(needsMe.Where(r => Late(r, today, now)), today, now).ToList();
        List<string> lines = [$"Week to {Day(today)}", .. Block("Decided", since.Decided), .. Block("Moved", since.Moved), .. Block("Wins", since.Wins)];
        if (late.Count > 0) lines.AddRange(["", "Late on me:", .. Some(late.Select(r => "- " + r.Title).ToList())]);
        lines.AddRange(["", "Next week:", "- "]);
        return Work("weekly-note",
        [
            Fact("decided", "Decided", "COUNT", since.Decided.Count),
            Fact("moved", "Moved", "COUNT", since.Moved.Count),
            Fact("late", "Late on you", "COUNT", late.Count),
        ], [], "A draft from the last seven days. Edit it, then copy. Nothing is sent.", draft: Text(lines));
    }

    public sealed record DecisionFollowRow(DecisionData Decision, ActionItem? Action);

    /// <summary>A row without an action here either never had one or has one the person may not read.</summary>
    public static ToolResultData DecisionFollow(IReadOnlyList<DecisionFollowRow> rows, bool capped, DateOnly today)
    {
        var none = rows.Where(r => r.Decision.ActionId is null).ToList();
        var late = rows.Where(r => r.Action is { } a && !Done(a) && a.DueDate < today).ToList();
        List<string> lines =
        [
            .. late.Select(r => $"Late: {r.Decision.Title} ({r.Action!.Title}, due {Day(r.Action.DueDate!.Value)})"),
            .. none.Select(r => $"No action: {r.Decision.Title} (decided {Day(r.Decision.DecidedDate)} by {r.Decision.DecidedByName})"),
        ];
        return Work("decision-follow",
        [
            Fact("decisions", "Decisions read", "COUNT", rows.Count),
            Fact("none", "No action", "COUNT", none.Count),
            Fact("late", "Action late", "COUNT", late.Count),
        ], Some(lines), $"The newest decisions you may see{(capped ? ", not all of them" : "")}. Raise an action from the decision or the work page. A decision may need none.",
            lines.Count == 0 ? "Every decision read has an action and none is late." : null);
    }

    // ---- glossary and compare ----

    public static ToolResultData RatioOfSums(IReadOnlyDictionary<string, decimal> inputs)
    {
        var parts = new List<(int N, decimal Top, decimal Base)>();
        for (var n = 1; n <= 3; n++)
            if (inputs.TryGetValue($"top{n}", out var top) && inputs.TryGetValue($"base{n}", out var bottom) && bottom > 0) parts.Add((n, top, bottom));
        decimal? sums = parts.Count == 0 ? null : parts.Sum(p => p.Top) / parts.Sum(p => p.Base) * 100m;
        decimal? average = parts.Count == 0 ? null : parts.Average(p => p.Top / p.Base) * 100m;
        return Work("ratio-sums",
        [
            Fact("sums", "Ratio of sums", "PERCENT", sums),
            Fact("average", "Average of ratios", "PERCENT", average),
            Fact("gap", "Difference, points", "COUNT", sums is null ? null : Math.Round(average!.Value - sums.Value, 2)),
        ], parts.Select(p => $"Part {p.N}: {N1(p.Top)} of {N1(p.Base)} is {N1(p.Top / p.Base * 100m)}%").ToList(),
            "Figures you type, kept nowhere. The app combines a ratio as the sum of the tops over the sum of the bottoms, so a small part does not weigh as much as a large one.",
            parts.Count < 2 ? "Enter the top and bottom figures of at least two parts." : null);
    }

    /// <summary>Rent has no better direction, so it is left out.</summary>
    private static readonly (string Key, bool Higher)[] GapMeasures =
        [("physical-occupancy", true), ("leased-occupancy", true), ("available-beds", false), ("net-leased", true), ("leasing-pace", true), ("concession-rate", false)];

    public static ToolResultData GapToBest(ToolResultData compare)
    {
        var table = compare.Table!;
        var rows = new List<ToolTableRowData>();
        var lines = new List<string>();
        foreach (var (key, higher) in GapMeasures)
        {
            var row = table.Rows.First(r => r.Key == key);
            var known = row.Values.OfType<decimal>().ToList();
            decimal? best = known.Count < 2 ? null : higher ? known.Max() : known.Min();
            rows.Add(row with { Values = row.Values.Select(v => v is { } x && best is { } b ? Math.Abs(x - b) : (decimal?)null).ToList() });
            if (best is null) continue;
            lines.Add($"{row.Label}: best at {string.Join(" and ", table.Columns.Where((_, i) => row.Values[i] == best))}");
        }
        return new ToolResultData("compare-gap", false, compare.CurrencyCode, [], [], null,
            new ToolTableData("Gap to the best of those chosen", table.Columns, rows), lines,
            "Each figure is how far that property is from the best one chosen on the same measure; 0 is the best. Lower is better for available beds and concessions. It states no cause.");
    }
}
