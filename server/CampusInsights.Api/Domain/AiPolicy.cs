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
            "The contributors are ranked by the API; the model describes them and never computes its own."),
        new("AI-UC-03", "Summarise open exceptions", AiRisk.Low, "AI-006", [AiToolNames.ExceptionSummary],
            "Uses only the exception facts returned for the user's scope."),
        new("AI-UC-04", "Interpretation and suggested next steps", AiRisk.Medium, "AI-004", [AiToolNames.MetricLookup, AiToolNames.VarianceContributors, AiToolNames.PropertyComparison, AiToolNames.ExceptionSummary],
            "Labelled INTERPRETATION or SUGGESTED_ACTION, apart from the facts it rests on; the user decides."),
    ];

    /// <summary>Plain statements of what the assistant is not allowed to do. Shown on the Assistant screen and checked by tests.</summary>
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

    public static readonly IReadOnlyList<string> Approved = [MetricLookup, VarianceContributors, PropertyComparison, ExceptionSummary];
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
        if (u.SystemTokensToday >= AiLimits.SystemTokensPerDay) return "The assistant has reached its daily limit for everyone. The dashboards still work; try the assistant again tomorrow.";
        if (u.UserTokensToday >= AiLimits.UserTokensPerDay) return "You have used your assistant allowance for today. The dashboards still work; try again tomorrow.";
        if (u.UserRequestsLastHour >= AiLimits.UserRequestsPerHour) return "That is a lot of questions in an hour. Wait a little and ask again.";
        return null;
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
