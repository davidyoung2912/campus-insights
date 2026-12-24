using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>How current the data behind an answer is. <c>PeriodComplete</c> is false where the period reaches the day of the last load or later.</summary>
public sealed record DataScopeFreshness(string Status, DateTime? RefreshedAtUtc, bool PeriodComplete, string Note);

/// <summary>Which recorded feeds (<c>ops.DatasetRefresh</c>) each dataset reads. Where several, the worst status and the oldest load speak for them all.</summary>
public static class DataScopeFeeds
{
    /// <summary>For a dataset with no recorded feed. Not a warning: nothing is known either way.</summary>
    public const string NotRecorded = "NOT_RECORDED";

    public static readonly IReadOnlyDictionary<string, string[]> ByDataset = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["WORK"] = ["FACILITIES"], ["TURNS"] = ["FACILITIES"],
        ["RESULTS"] = ["FINANCIAL_ACTUALS"], ["RECEIVABLES"] = ["FINANCIAL_ACTUALS"],
        ["FUNNEL"] = ["LEASING_FUNNEL"], ["RENEWALS"] = ["LEASING"], ["LEASES"] = ["LEASING"], ["CANCELLATIONS"] = ["LEASING"],
        ["OCCUPANCY"] = ["INVENTORY", "LEASING"], ["MARKETING"] = ["MARKETING"],
        ["PROJECTS"] = ["DEVELOPMENT"], ["MILESTONES"] = ["DEVELOPMENT"], ["STAFFING"] = ["STAFFING"],
        ["INCIDENTS"] = ["SAFETY_RECORDS"], ["INSPECTIONS"] = ["SAFETY_RECORDS"],
    };

    private const string BudgetFeed = "BUDGET_FORECAST";
    // Worst last. A status not listed counts as the worst.
    private static readonly string[] Order = [DataStatuses.Current, "UNCERTIFIED", "PARTIAL", "STALE", DataStatuses.Unavailable];

    public static IReadOnlyList<string> For(ValidSpec spec)
    {
        if (!ByDataset.TryGetValue(spec.Dataset.Code, out var feeds)) return [];
        return spec.Compare is DataScopeLens.Budget or DataScopeLens.Forecast ? [.. feeds, BudgetFeed] : feeds;
    }

    public static DataScopeFreshness Read(IReadOnlyList<DataFreshness> feeds, DateOnly to)
    {
        if (feeds.Count == 0) return new(NotRecorded, null, true, "No load is recorded for this data.");
        var status = feeds.Select(f => f.Status).MaxBy(Rank)!;
        var loaded = feeds.Any(f => f.LastSuccessfulRefreshUtc is null) ? null : feeds.Min(f => f.LastSuccessfulRefreshUtc);
        var complete = loaded is { } l && to < DateOnly.FromDateTime(l);
        var notes = new List<string> { loaded is { } at ? $"Data loaded {at.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}." : "No load is recorded for part of this data." };
        if (status != DataStatuses.Current) notes.Add(status switch
        {
            "STALE" => "It is out of date.",
            "PARTIAL" => "Only part of it has loaded.",
            "UNCERTIFIED" => "It has not been certified.",
            _ => "Its source is not available.",
        });
        if (loaded is not null && !complete) notes.Add("The period reaches the day of that load or later, so its latest days are not complete.");
        return new(status, loaded, complete, string.Join(" ", notes));
    }

    private static int Rank(string status) => Array.IndexOf(Order, status) is var i && i < 0 ? Order.Length : i;
}
