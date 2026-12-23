using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>An action, exception or case as its clock reads it. For an exception the due date is the earliest of its open actions.</summary>
public sealed record ClockItem(string Kind, string Title, string Status, DateOnly Opened, DateOnly? Due, bool Finished, IReadOnlyList<BlockerData> Blockers);

/// <summary>The words and counts of the record tools. Pure; rows are already limited to the person's scope. Nothing is ranked or judged.</summary>
public static partial class ToolCalculators
{
    /// <summary>Lines listed from each list before the rest are counted. Untuned.</summary>
    public const int ListedItems = 10;

    private const string NoRecord = "Open or select a record on the page first.";

    private static ToolResultData Record(string code, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, string basis, string? summary = null, string? draft = null, ToolChooserData? chooser = null) =>
        new(code, false, null, [], facts, null, null, working, basis, summary, draft, chooser is null ? null : [chooser]);

    private static IEnumerable<string> Listed(IReadOnlyList<string> lines) =>
        lines.Count <= ListedItems ? lines : [.. lines.Take(ListedItems), $"And {lines.Count - ListedItems} more."];

    public static ToolResultData OpenItems(string? property, IReadOnlyList<ExceptionSummary> exceptions, IReadOnlyList<ActionItem> actions, IReadOnlyList<MycroftFindingSummary> findings,
        bool capped, ToolChooserData chooser)
    {
        var none = property is null;
        List<string> working =
        [
            .. Listed(exceptions.Select(e => $"Exception: {e.Title}").ToList()),
            .. Listed(actions.OrderBy(a => a.DueDate ?? DateOnly.MaxValue).Select(a => $"Action: {a.Title}{(a.DueDate is { } d ? $", due {Day(d)}" : "")}{(a.IsOverdue ? " (overdue)" : "")}").ToList()),
            .. Listed(findings.Select(f => $"Finding: {f.Title}").ToList()),
        ];
        if (capped) working.Add("There are more than are read here, so the counts are of those read.");
        return Record("open-items",
        [
            Fact("exceptions", "Open exceptions", "COUNT", none ? null : exceptions.Count),
            Fact("actions", "Open actions", "COUNT", none ? null : actions.Count),
            Fact("overdue", "Actions overdue", "COUNT", none ? null : actions.Count(a => a.IsOverdue)),
            Fact("findings", "Your open findings", "COUNT", none ? null : findings.Count),
        ], working, "Open exceptions and actions you can see for the property, and findings you were told about.",
            none ? "No property is in your scope." : $"Open items at {property}.", chooser: chooser);
    }

    public static ToolResultData RecordOpenItems(RecordData record) =>
        Record("open-items",
            [Fact("open", "Open items", "COUNT", record.OpenItems.Count)],
            [.. Listed(record.OpenItems.Select(o => $"{o.Kind}: {o.Title} ({o.Status})").ToList())],
            "The open items the record's own page lists.", $"Open items on {record.Title}.");

    private static string DutyLine(DutyWho d) =>
        d.Primary is null ? $"{d.Label}: nobody named" : $"{d.Label}: {d.Primary.DisplayName}{(d.Backup is null ? ", no backup" : $", backup {d.Backup.DisplayName}")}";

    public static ToolResultData WhoToAsk(string? place, IReadOnlyList<DutyWho> duties, ToolChooserData? chooser)
    {
        var known = duties.Count > 0;
        return Record("who-to-ask",
        [
            Fact("nobody", "Duties with nobody named", "COUNT", known ? duties.Count(d => d.Primary is null) : null),
            Fact("noBackup", "Duties with no backup", "COUNT", known ? duties.Count(d => d.Primary is not null && d.Backup is null) : null),
        ], duties.Select(DutyLine).ToList(), "Named responsibilities as they stand today. A recorded absence does not change the names here.",
            known ? $"Who answers at {place}." : "No responsibility is recorded for this.", chooser: chooser);
    }

    private static string? Written(string format, RecordValue v) => format switch
    {
        _ when v is { Text: null, Number: null, Date: null } => null,
        "DATE" => v.Date is { } d ? Day(d) : null,
        "PERCENT" => v.Number?.ToString("P1", CultureInfo.InvariantCulture),
        "MONEY" or "NUMBER" => v.Number?.ToString("#,0.##", CultureInfo.InvariantCulture),
        _ => v.Text,
    };

    public static ToolResultData RecordBrief(RecordData? record, IReadOnlyList<DutyWho> duties, DateOnly asOf, ToolChooserData? chooser)
    {
        const string basis = "The record's own page, the named responsibilities and its open items.";
        if (record is null) return Record("record-brief", [], [], basis, NoRecord, chooser: chooser);
        List<string> lines = [$"{record.KindLabel}: {record.Title}"];
        if (record.Subtitle is not null) lines.Add(record.Subtitle);
        lines.Add($"As of {Day(asOf)}");
        lines.Add("");
        lines.AddRange(record.Facts.Select(f => $"{f.Label}: {Written(f.Format, f.Value) ?? "Not available"}"));
        var named = duties.Where(d => d.Primary is not null).ToList();
        if (named.Count > 0) lines.AddRange(["", "Who answers", .. named.Select(DutyLine)]);
        lines.AddRange(["", $"Open items: {record.OpenItems.Count}", .. Listed(record.OpenItems.Select(o => $"{o.Kind}: {o.Title} ({o.Status})").ToList())]);
        lines.AddRange(["", "Source: Campus Insights, synthetic demonstration data."]);
        return Record("record-brief", [Fact("open", "Open items", "COUNT", record.OpenItems.Count)], [], basis, draft: string.Join('\n', lines), chooser: chooser);
    }

    public static ToolResultData RecordClock(ClockItem? item, DateOnly today)
    {
        const string basis = "Days are calendar days. An exception has no date of its own, so its earliest open action is used.";
        if (item is null) return Record("record-clock", [], [], basis, NoRecord);
        var left = item.Due is { } due && !item.Finished ? due.DayNumber - today.DayNumber : (int?)null;
        List<string> working = [$"Opened {Day(item.Opened)}.", item.Due is { } d ? $"Due {Day(d)}." : "No due date is recorded."];
        working.AddRange(item.Blockers.Select(b => $"Waiting on {b.OnTitle ?? b.OnName ?? b.Note ?? "something not named"}."));
        var summary = item.Finished ? $"{item.Kind} finished: {item.Title}."
            : left is null ? $"{item.Kind} with no due date: {item.Title}."
            : left < 0 ? $"{item.Kind} {-left} days late: {item.Title}."
            : $"{item.Kind} with {left} days left: {item.Title}.";
        return Record("record-clock",
        [
            Fact("age", "Open for", "DAYS", item.Finished ? null : Math.Max(0, today.DayNumber - item.Opened.DayNumber)),
            Fact("left", "Days left", "DAYS", left is >= 0 ? left : null),
            Fact("late", "Days late", "DAYS", left is < 0 ? -left : null),
            Fact("blockers", "Blockers", "COUNT", item.Kind == "Exception" || item.Finished ? null : item.Blockers.Count),
        ], working, basis, summary);
    }
}
