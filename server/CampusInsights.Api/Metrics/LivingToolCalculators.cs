using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Something with a day, for the lists the Living tools put in order.</summary>
public sealed record DatedLine(DateOnly Date, string Label);

/// <summary>Something that takes place at a time, as minutes after midnight.</summary>
public sealed record TimedLine(DateOnly Date, int StartMinute, int EndMinute, string Label);

/// <summary>
/// The arithmetic and words of the Campus Living resident's tools (docs/tool-expansion-plan.md, TA1). Pure; every row is the resident's own. Nothing is sent, booked or decided, a missing
/// value is Unavailable and no tool says what a charge or a deposit will finally be.
/// </summary>
public static partial class ToolCalculators
{
    public const string LivingCurrency = "USD";

    /// <summary>Days ahead that "My week" covers, and the starting day of "Due by a date". Untuned.</summary>
    public const int LivingWeekDays = 7, LivingDueByDays = 14;

    private static ToolResultData Living(string code, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, string basis, string? summary = null, string? draft = null,
        ToolChooserData? chooser = null, ToolTableData? table = null, ToolComparisonData? comparison = null, bool hypothetical = false) =>
        new(code, hypothetical, LivingCurrency, [], facts, comparison, table, working, basis, summary, draft, chooser is null ? null : [chooser]);

    private static string Money(decimal amount) => "$" + amount.ToString("#,0.00", CultureInfo.InvariantCulture);

    private static string Clock(int minute) => $"{minute / 60 % 24:00}:{minute % 60:00}";

    private static string Away(DateOnly date, DateOnly today) => (date.DayNumber - today.DayNumber) switch
    {
        0 => "today",
        1 => "tomorrow",
        -1 => "yesterday",
        < 0 and var d => $"{-d} days ago",
        var d => $"in {d} days",
    };

    private static string Lines(params IEnumerable<string>[] blocks) => string.Join('\n', blocks.SelectMany(b => b));

    /// <summary>A list the person picks one row of. The first is used until they pick another.</summary>
    private static (T? Picked, ToolChooserData Chooser) Choose<T>(string key, string label, IReadOnlyList<T> rows, Func<T, string> value, Func<T, string> text, string? wanted) where T : class
    {
        var picked = rows.FirstOrDefault(r => value(r) == wanted) ?? (rows.Count > 0 ? rows[0] : null);
        return (picked, new ToolChooserData(key, label, picked is null ? null : value(picked), rows.Select(r => new ToolOptionData(value(r), text(r))).ToList()));
    }
}
