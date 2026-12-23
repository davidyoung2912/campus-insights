namespace CampusInsights.Api.Domain;

/// <summary>Risk rating of an AI use case. Higher means more review before the output is acted on.</summary>
public enum AiRisk { Low, Medium }

/// <summary>One approved use of AI: what it does, how risky it is, and the only tools it may call.</summary>
public sealed record AiUseCase(string Code, string Title, AiRisk Risk, string Requirements, IReadOnlyList<string> Tools, string Control);

/// <summary>The approved AI use cases (AI-001..AI-007) and the things the assistant never does. Pure data, tested without a database.</summary>
public static class AiUseCases
{
    public static readonly IReadOnlyList<AiUseCase> All =
    [
        new("AI-UC-01", "Answer a bounded question about approved metrics", AiRisk.Low, "AI-001, AI-002, AI-003, AI-005", [AiToolNames.MetricLookup, AiToolNames.PropertyComparison],
            "Every figure comes from a metric service as the signed-in user; the answer names scope, as-of date and source."),
        new("AI-UC-02", "Explain a KPI movement from ranked contributors", AiRisk.Low, "AI-007", [AiToolNames.VarianceContributors],
            "The contributors are ranked by the API; Winston describes them and never computes its own."),
        new("AI-UC-03", "Summarise open exceptions", AiRisk.Low, "AI-006", [AiToolNames.ExceptionSummary],
            "Uses only the exception facts returned for the user's scope."),
        new("AI-UC-04", "Interpretation and suggested next steps", AiRisk.Medium, "AI-004", [AiToolNames.MetricLookup, AiToolNames.VarianceContributors, AiToolNames.PropertyComparison, AiToolNames.ExceptionSummary],
            "Labelled INTERPRETATION or SUGGESTED_ACTION, apart from the facts it rests on; the user decides."),
        new("AI-UC-05", "Guide the person on the page they are on", AiRisk.Low, "AI-001, AI-005", [AiToolNames.PageSnapshot, AiToolNames.GlossaryLookup, AiToolNames.HowDoI, AiToolNames.WorkQueue, AiToolNames.FindingLookup],
            "Reads what the page itself shows through the same services, quotes approved definitions and the product's own help, lists the person's own open work and reads one Mycroft finding addressed to them (never its comments); it changes nothing."),
        new("AI-UC-06", "Say what is waiting and help hand work on", AiRisk.Low, "WIN-01 to WIN-05", [AiToolNames.WaitingOn, AiToolNames.CaseCatchUp, AiToolNames.WhoHandles, AiToolNames.SavedAnswers, AiToolNames.DraftNote],
            "Built from the person's own inbox, case stages and dates, the responsibility map and record counts through the same services as the screens; never from what people wrote. A draft is shown to copy and nothing is sent."),
    ];

    /// <summary>Plain statements of what the assistant is not allowed to do. Shown on the Ask Winston screen and checked by tests.</summary>
    public static readonly IReadOnlyList<string> Prohibitions =
    [
        "It cannot write or run SQL, and it has no tool that reads a table or a view directly.",
        "It cannot see data outside the signed-in person's scope; every tool runs as that person.",
        "It does not calculate figures itself: numbers come from the same services as the dashboards.",
        "It cannot change anything: there is no tool that creates, edits or deletes a record.",
        "It is not given internal database keys, passwords, tokens or other people's personal details.",
        "It does not make employment, tenancy, credit or legal decisions.",
    ];
}

/// <summary>The only tool names the assistant can ever use. A test asserts this list is exactly the approved set.</summary>
public static class AiToolNames
{
    public const string MetricLookup = "metric_lookup";
    public const string VarianceContributors = "variance_contributors";
    public const string PropertyComparison = "property_comparison";
    public const string ExceptionSummary = "exception_summary";
    public const string PageSnapshot = "page_snapshot";
    public const string GlossaryLookup = "glossary_lookup";
    public const string HowDoI = "how_do_i";
    public const string WorkQueue = "work_queue";
    public const string FindingLookup = "finding_lookup";
    public const string WaitingOn = "waiting_on";
    public const string CaseCatchUp = "case_catch_up";
    public const string WhoHandles = "who_handles";
    public const string SavedAnswers = "saved_answers";
    public const string DraftNote = "draft_note";

    public static readonly IReadOnlyList<string> Approved = [MetricLookup, VarianceContributors, PropertyComparison, ExceptionSummary, PageSnapshot, GlossaryLookup, HowDoI, WorkQueue, FindingLookup,
        WaitingOn, CaseCatchUp, WhoHandles, SavedAnswers, DraftNote];
}

/// <summary>Budgets and limits (AI-009). UNTUNED starting values, listed in docs/kpi-fixtures.md section 24.</summary>
public static class AiLimits
{
    public const int MaxQuestionChars = 500;
    /// <summary>Per request, thinking included; the prompt asks for a short answer.</summary>
    public const int MaxOutputTokens = 4000;
    public const int MaxToolCalls = 4;
    public const int UserTokensPerDay = 60_000;
    public const int UserRequestsPerHour = 30;
    public const int SystemTokensPerDay = 1_000_000;
    public const int ListLimit = 8;
}

/// <summary>What the budget check needs to know. Counts only.</summary>
public readonly record struct AiUsageTotals(int UserTokensToday, int UserRequestsLastHour, int SystemTokensToday);

public static class AiBudget
{
    /// <summary>A reason the request must not run, or null. The caller turns it into the AI-010 fallback message.</summary>
    public static string? Problem(AiUsageTotals u)
    {
        if (u.SystemTokensToday >= AiLimits.SystemTokensPerDay) return "Winston has reached his daily limit for everyone. The dashboards still work; try Winston again tomorrow.";
        if (u.UserTokensToday >= AiLimits.UserTokensPerDay) return "You have used your Winston allowance for today. The dashboards still work; try again tomorrow.";
        if (u.UserRequestsLastHour >= AiLimits.UserRequestsPerHour) return "That is a lot of questions in an hour. Wait a little and ask again.";
        return null;
    }
}

/// <summary>
/// The chart a question was asked from (drill-down from a graph). Everything here is display text for the prompt, never a query: the metric code must be in the registry,
/// the widget key must look like a key, and the period and labels are length-capped with control characters removed. Anything else is rejected.
/// </summary>
public sealed record AiChartContext(string? WidgetKey, string? MetricCode, string? PeriodFrom, string? PeriodTo, IReadOnlyList<string> Labels, string? Source = null,
    string? Selected = null, string? Comparison = null, string? Subject = null, string? Comparator = null);

/// <summary>
/// The table widgets Winston can name. <c>ByPage</c> lists those <c>page_snapshot</c> can read, by snapshot page; <c>IsKnown</c> also accepts any other key the widget library offers (a table drawn on a
/// page Winston explains but does not read). A key outside both is refused, so a table reference is never decoration. A gate (<c>src/gates/winston.test.ts</c>) checks each key against the builders.
/// </summary>
public static class AiTableWidgets
{
    public static readonly IReadOnlyDictionary<string, string[]> ByPage = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["performance"] = ["funnel"],
        ["finance"] = ["noi-bridge", "finance-pnl", "property-noi", "account-detail", "receivables-aging"],
        ["facilities"] = ["backlog-by-age", "priority-sla", "property-facilities"],
        ["marketing"] = ["marketing-channels"],
        ["procurement"] = ["vendor-spend", "property-expenses"],
        ["asset"] = ["asset-investment", "asset-capital-returns", "asset-watchlist"],
        ["development"] = ["capital-projects", "critical-milestones"],
        ["partnerships"] = ["partnership-agreements", "open-obligations"],
    };

    public static IReadOnlyList<string> ReadableKeys => ByPage.Values.SelectMany(k => k).Distinct().ToList();

    public static string? PageOf(string key) => ByPage.FirstOrDefault(p => p.Value.Contains(key)).Key;

    public static bool IsKnown(string key) => ReadableKeys.Contains(key) || WidgetCatalog.All.Any(w => w.Key == key);
}

public static class AiChartRules
{
    public const int MaxLabels = 5;
    public const int MaxLabelChars = 60;
    public const int MaxPeriodChars = 40;
    public const int MaxKeyChars = 60;
    /// <summary>What the chart was comparing against, as a fixed list; anything else is refused. NONE means the chart shows one series with no comparator.</summary>
    public static readonly IReadOnlyList<string> Comparisons = ["PRIOR_TERM", "PRIOR_YEAR", "TARGET", "PINNED_POINT", "NONE"];

    private static string Clean(string s) => new(s.Where(c => !char.IsControl(c)).ToArray());

    /// <summary>The validated context, or a plain message for a 422. A null request means no chart context.</summary>
    public static (AiChartContext? Context, string? Problem) Check(string? widgetKey, string? metricCode, string? from, string? to, IReadOnlyList<string>? labels, string? source = null,
        string? selected = null, string? comparison = null, string? subject = null, string? comparator = null)
    {
        if (widgetKey is null && metricCode is null && from is null && to is null && (labels is null || labels.Count == 0) && selected is null && comparison is null && subject is null && comparator is null) return (null, null);
        var basis = comparison?.Trim().ToUpperInvariant();
        if (basis is { Length: > 0 } && !Comparisons.Contains(basis)) return (null, "The chart comparison is not valid.");
        var sel = selected is null ? null : Clean(selected).Trim();
        var subj = subject is null ? null : Clean(subject).Trim();
        var comp = comparator is null ? null : Clean(comparator).Trim();
        if ((sel?.Length ?? 0) > MaxLabelChars || (subj?.Length ?? 0) > MaxLabelChars || (comp?.Length ?? 0) > MaxLabelChars) return (null, "A chart label is too long.");
        var key = widgetKey?.Trim();
        if (key is { Length: > 0 } && (key.Length > MaxKeyChars || !key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))) return (null, "The chart reference is not valid.");
        var origin = source?.Trim().ToUpperInvariant();
        if (origin is { Length: > 0 } && origin is not ("CHART" or "TABLE")) return (null, "The reference source is not valid.");
        if (origin == "TABLE" && key is { Length: > 0 } && !AiTableWidgets.IsKnown(key)) return (null, "The table is not one Winston knows.");
        var code = metricCode?.Trim();
        if (code is { Length: > 0 } && !Metrics.MetricRegistry.TryGet(code, out _)) return (null, "The chart's metric is not one Winston knows.");
        var f = from is null ? null : Clean(from).Trim();
        var t = to is null ? null : Clean(to).Trim();
        if ((f?.Length ?? 0) > MaxPeriodChars || (t?.Length ?? 0) > MaxPeriodChars) return (null, "The chart period is too long.");
        var list = (labels ?? []).Select(l => Clean(l).Trim()).Where(l => l.Length > 0).ToList();
        if (list.Count > MaxLabels || list.Any(l => l.Length > MaxLabelChars)) return (null, "Too many or too long chart labels.");
        return (new AiChartContext(string.IsNullOrEmpty(key) ? null : key, string.IsNullOrEmpty(code) ? null : code, string.IsNullOrEmpty(f) ? null : f, string.IsNullOrEmpty(t) ? null : t, list, string.IsNullOrEmpty(origin) ? null : origin,
            string.IsNullOrEmpty(sel) ? null : sel, string.IsNullOrEmpty(basis) ? null : basis, string.IsNullOrEmpty(subj) ? null : subj, string.IsNullOrEmpty(comp) ? null : comp), null);
    }
}

public static class AiQuestionRules
{
    public static string? Problem(string? question)
    {
        if (string.IsNullOrWhiteSpace(question)) return "Ask a question first.";
        if (question.Trim().Length > AiLimits.MaxQuestionChars) return $"Keep the question under {AiLimits.MaxQuestionChars} characters.";
        return null;
    }
}
