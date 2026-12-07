namespace CampusInsights.Api.Domain;

/// <summary>Pure rules for partner KPI packs, the partner issue log and commitment delivery (P3-003, P3-004, P3-005, P3-007).</summary>
public static class PartnerRules
{
    public const int MaxTitleLength = 180;
    public const int MaxNoteLength = 500;
    public static readonly IReadOnlyList<string> Severities = ["LOW", "MEDIUM", "HIGH"];

    /// <summary>The agreement version shown on a pack: the code, its start date and its status when the pack was generated.</summary>
    public static string AgreementVersion(string code, DateOnly effectiveStart, DateOnly? effectiveEnd, string status) =>
        $"{code}, effective {effectiveStart:yyyy-MM-dd}{(effectiveEnd is { } e ? $" to {e:yyyy-MM-dd}" : "")}, {status.ToLowerInvariant().Replace('_', ' ')}";

    /// <summary>A pack is approved by someone other than the person who generated it.</summary>
    public static bool MayApprovePack(long approverKey, long generatorKey) => approverKey != generatorKey;

    public static IReadOnlyDictionary<string, string> IssueProblems(string? title, string? severity, DateOnly? due, DateOnly today)
    {
        var e = new Dictionary<string, string>();
        var t = title?.Trim() ?? "";
        if (t.Length == 0 || t.Length > MaxTitleLength) e["title"] = $"Give a title of 1 to {MaxTitleLength} characters.";
        if (severity is null || !Severities.Contains(severity, StringComparer.Ordinal)) e["severityCode"] = "Use LOW, MEDIUM or HIGH.";
        if (due is { } d && d < today) e["dueDate"] = "The due date cannot be in the past.";
        return e;
    }

    public static bool IsOverdue(string status, DateOnly? due, DateOnly asOf) => status == "OPEN" && due is { } d && d < asOf;

    /// <summary>Delivered as a share of committed, per currency: a ratio of sums, never a mean of ratios and never added across currencies. No commitment gives no value.</summary>
    public static IReadOnlyList<(string Currency, decimal Committed, decimal Delivered, decimal? Ratio)> DeliveryByCurrency(IEnumerable<(string Currency, decimal Committed, decimal Delivered)> rows) =>
        rows.GroupBy(r => r.Currency).OrderBy(g => g.Key).Select(g =>
        {
            var c = g.Sum(x => x.Committed); var d = g.Sum(x => x.Delivered);
            return (g.Key, c, d, c > 0 ? Math.Round(d / c, 4) : (decimal?)null);
        }).ToList();
}
