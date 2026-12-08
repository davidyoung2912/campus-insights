using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>One dated item from a register the person can read. <see cref="Evidence"/> is null where the register keeps none.</summary>
public sealed record Deadline(DateOnly Due, string Source, string Owner, string Name, bool IsOverdue, string? Evidence);

/// <summary>The partnership, legal, ownership and data tools (docs/tool-drawer-plan.md, T5).</summary>
public static partial class ToolCalculators
{
    private static bool Lacking(Deadline d) => d.Evidence is not null and not ("COMPLETE" or "ACCEPTED");

    public static ToolResultData Deadlines(DateOnly asOf, int days, IReadOnlyList<string> sources, IReadOnlyList<Deadline> open, ToolChooserData chooser)
    {
        var horizon = asOf.AddDays(days);
        var listed = open.Where(d => d.IsOverdue || d.Due <= horizon).OrderBy(d => d.Due).ThenBy(d => d.Source, StringComparer.Ordinal).ThenBy(d => d.Name, StringComparer.Ordinal).ToList();
        var overdue = listed.Count(d => d.IsOverdue);
        var lacking = listed.Count(Lacking);
        var lines = listed.Take(ToolParameters.DeadlineListLimit).Select(d =>
            $"{d.Due:yyyy-MM-dd}{(d.IsOverdue ? " OVERDUE" : "")} - {d.Source}, {d.Owner}: {d.Name}{(Lacking(d) ? $" (evidence {d.Evidence!.Replace('_', ' ').ToLowerInvariant()})" : "")}").ToList();
        if (listed.Count > lines.Count) lines.Add($"and {listed.Count - lines.Count} more.");
        return new ToolResultData("deadlines", false, null, [],
            [
                Fact("overdue", "Overdue", "COUNT", overdue),
                Fact("due", $"Due in the next {days} days", "COUNT", listed.Count - overdue),
                Fact("evidence", "Of these, lacking evidence", "COUNT", lacking),
            ],
            null, null,
            [$"Read from: {string.Join(", ", sources)}."],
            "Open items only, from the registers you can read. Project milestones use their forecast date and keep no evidence.",
            listed.Count == 0 ? $"Nothing is overdue or due in the next {days} days." : $"{N0(overdue)} overdue and {N0(listed.Count - overdue)} due in the next {days} days.",
            listed.Count == 0 ? null : string.Join("\n", lines), [chooser]);
    }

    public static ToolResultData CapitalPosition(VehicleFact? vehicle, ToolChooserData chooser, IReadOnlyDictionary<string, decimal> inputs)
    {
        var call = Typed(inputs, "call") ?? 0m;
        var payout = Typed(inputs, "distribution") ?? 0m;
        var v = vehicle is { HasPosition: true } ? vehicle : null;
        var currency = v?.CurrencyCode;
        decimal? committed = v?.Committed, contributed = v?.Contributed, distributed = v?.Distributed;
        decimal? unfunded = committed - contributed;
        decimal? Share(decimal? part, decimal? whole) => whole is { } w && w != 0m ? part / w : null;
        var working = new List<string>();
        if (v is not null)
        {
            working.Add($"Committed {Money(committed!.Value, currency!)}, contributed {Money(contributed!.Value, currency!)}, distributed {Money(distributed!.Value, currency!)}.");
            if (v.ReportedAsOf is { } at) working.Add($"Commitment snapshot dated {Day(at)}.");
            if (call > unfunded) working.Add("The call is larger than what is still unfunded.");
        }
        return new ToolResultData("capital", inputs.Count > 0, currency,
            [
                new ToolInputValueData("call", call, !inputs.ContainsKey("call")),
                new ToolInputValueData("distribution", payout, !inputs.ContainsKey("distribution")),
            ],
            [],
            new ToolComparisonData("Today", "With your figures",
            [
                Line("unfunded", "Unfunded commitment", "CURRENCY", unfunded, unfunded - call),
                Line("contributed", "Contributed share of commitment", "PERCENT", Share(contributed, committed), Share(contributed + call, committed)),
                Line("dpi", "Distributions to paid-in", "PERCENT", Share(distributed, contributed), Share(distributed + payout, contributed + call)),
            ]),
            null, working,
            "A call adds to contributed capital and a distribution to what has been paid out. It says nothing about the value still held, and is not a notice to investors.",
            vehicle is null ? "No ownership vehicle is in your view." : v is null ? $"{vehicle.VehicleName} has no commitment snapshot, so it has no position." : null,
            null, [chooser]);
    }

    /// <summary>The screens that show each lineage domain.</summary>
    private static readonly IReadOnlyDictionary<string, string> Areas = new Dictionary<string, string>
    {
        ["OCCUPANCY"] = "Performance, occupancy", ["LEASING"] = "Performance, leasing", ["RENEWALS"] = "Performance, renewals", ["REVENUE"] = "Performance, rent",
        ["FINANCE"] = "Finance", ["EXPENSES"] = "Procurement and the contracts review", ["UTILITIES"] = "Utilities review", ["CAMPAIGNS"] = "Campaigns and experience review", ["WORKFORCE"] = "Staffing review", ["RISK"] = "Risk and insurance review", ["FORECAST"] = "Analysis, forecasts", ["FACILITIES"] = "Facilities", ["MARKETING"] = "Marketing",
        ["ASSET"] = "Asset", ["ENTERPRISE"] = "Work, exceptions and actions", ["DEVELOPMENT"] = "Development", ["PARTNERSHIP"] = "Partnerships",
        ["INVESTOR"] = "Ownership reporting", ["LEGAL"] = "Legal obligations",
    };

    public static ToolResultData DatasetReach(DatasetRefreshData? dataset, ToolChooserData chooser)
    {
        List<LineageEntry> readers = dataset is null ? [] : IntegrationCatalog.Lineage.Where(l => l.Datasets.Contains(dataset.DatasetCode)).ToList();
        var areas = readers.Select(l => Areas.GetValueOrDefault(l.DomainCode, l.DomainCode)).ToList();
        var status = dataset?.StatusCode.ToLowerInvariant();
        string? draft = null;
        if (dataset is not null && areas.Count > 0)
            draft = string.Join("\n", new[] { $"{dataset.DatasetCode} is {status}, last refreshed {dataset.LastRefreshAtUtc:yyyy-MM-dd HH:mm} UTC.", "Screens that read it:" }.Concat(areas.Select(a => $"- {a}")));
        return new ToolResultData("blast", false, null, [],
            [
                Fact("areas", "Screens that read it", "COUNT", dataset is null ? null : areas.Count),
                Fact("tables", "Warehouse tables behind those screens", "COUNT", dataset is null ? null : readers.SelectMany(l => l.WarehouseObjects).Distinct().Count()),
            ],
            null, null,
            dataset is null ? Array.Empty<string>() : new[] { dataset.Guidance },
            "From the documented lineage, by subject area: a screen listed reads this dataset for at least some of its figures. Exceptions are not listed here, since they need access to properties.",
            dataset is null ? "No dataset is recorded."
            : areas.Count == 0 ? $"{dataset.DatasetCode} is {status}. No documented screen reads it."
            : $"{dataset.DatasetCode} is {status}. It feeds {Plural(areas.Count, "screen", "screens")}.",
            draft, [chooser]);
    }
}
