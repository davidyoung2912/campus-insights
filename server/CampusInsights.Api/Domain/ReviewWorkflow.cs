using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>Workflow records (industry expansion V0; pure): the queues a row is in, a kind's stages, and what a line or a piece of evidence may hold.</summary>
public static partial class ReviewWorkflow
{
    public const string Mine = "MINE";
    public const string Approval = "APPROVAL";
    public const string DueWeek = "DUE_WEEK";
    public const string NothingOpen = "NOTHING_OPEN";

    /// <summary>A starting value, untuned: a target date this many days ahead or less counts as due this week.</summary>
    public const int DueWithinDays = 7;
    public const int MaxBulkRows = 60;
    public const int MaxLines = 50;
    public const int MaxEvidence = 20;
    public const decimal MaxLineAmount = 100_000_000m;

    public static IReadOnlyList<string> Queues(string status, bool mine, DateOnly? targetDate, DateOnly asOf)
    {
        var queues = new List<string>();
        if (!ReviewStatus.IsLive(status)) return queues;
        if (mine) queues.Add(Mine);
        if (status is ReviewStatus.Pending or ReviewStatus.Reviewed) queues.Add(Approval);
        if (targetDate is { } due && due <= asOf.AddDays(DueWithinDays)) queues.Add(DueWeek);
        return queues;
    }

    /// <summary>Approvals are never bulk, and neither is anything that needs a second person or makes a new record from the page.</summary>
    public static bool Bulk(ReviewActionRule rule) =>
        rule.Mode != ReviewMode.Create && !rule.SecondPerson && rule.To is not (ReviewStatus.Approved or ReviewStatus.Rejected or ReviewStatus.Reviewed);

    private static readonly string[] Order = [ReviewStatus.Pending, ReviewStatus.Open, ReviewStatus.Reviewed, ReviewStatus.Approved, ReviewStatus.Done, ReviewStatus.Rejected];

    /// <summary>The states a kind can reach, from the actions that exist for it, so the list cannot fall out of step with the catalogue.</summary>
    public static IReadOnlyList<ReviewStage> Stages(string review, string kind, string current)
    {
        var reached = ReviewCatalog.Actions.Where(a => a.Review == review && a.Kind == kind).SelectMany(a => a.From.Append(a.To)).Append(current).ToHashSet(StringComparer.Ordinal);
        return Order.Where(reached.Contains).Select(s => new ReviewStage(s, ReviewCatalog.Words(s), s == current)).ToList();
    }

    /// <summary>Whether someone holding these permissions works this kind of record, and so may add to it.</summary>
    public static bool Works(string review, string kind, IReadOnlySet<string> permissions) =>
        ReviewCatalog.Actions.Any(a => a.Review == review && a.Kind == kind && permissions.Contains(a.Permission));

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{2,59}$")]
    private static partial Regex Reference();

    public static Dictionary<string, string[]> CheckLine(ReviewLineRequest line)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var text = line.Description?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > ReviewCatalog.TitleLength) errors["description"] = [$"Describe the line in {ReviewCatalog.TitleLength} characters or fewer."];
        if (line.Amount is not { } amount || amount == 0 || Math.Abs(amount) > MaxLineAmount) errors["amount"] = ["Enter an amount that is not zero."];
        return errors;
    }

    public static Dictionary<string, string[]> CheckEvidence(ReviewEvidenceRequest evidence)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var title = evidence.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > ReviewCatalog.TitleLength) errors["title"] = [$"Name the document in {ReviewCatalog.TitleLength} characters or fewer."];
        if (title is not null && (title.Contains("://", StringComparison.Ordinal) || title.Contains('@'))) errors["title"] = ["Leave out email addresses and links."];
        if (!Reference().IsMatch(evidence.ReferenceCode?.Trim() ?? ""))
            errors["referenceCode"] = ["A reference code uses 3 to 60 letters, numbers, dots, dashes and underscores. It is a code, not a link."];
        return errors;
    }
}
