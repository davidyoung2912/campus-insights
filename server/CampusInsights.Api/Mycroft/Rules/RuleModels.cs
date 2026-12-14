using System.Text.Json;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>The five severities, in order. Severity is computed by a rule's parameters (plan 6.3), never chosen by a model.</summary>
public static class SeverityLadder
{
    public const string Informational = "INFORMATIONAL";
    public const string Low = "LOW";
    public const string Moderate = "MODERATE";
    public const string High = "HIGH";
    public const string Critical = "CRITICAL";

    private static readonly string[] Codes = [Informational, Low, Moderate, High, Critical];
    public static IReadOnlyList<string> Order => Codes;

    /// <summary>Position in the ladder; -1 for a code that is not one.</summary>
    public static int Rank(string? severity) => severity is null ? -1 : Array.IndexOf(Codes, severity);
    public static bool IsValid(string? severity) => Rank(severity) >= 0;
    public static bool AtLeast(string actual, string minimum) => Rank(actual) >= 0 && Rank(actual) >= Rank(minimum);
    public static string Label(string severity) => severity switch
    {
        Informational => "Informational", Low => "Low", Moderate => "Moderate", High => "High", Critical => "Critical", _ => severity,
    };
}

/// <summary>One immutable version of a rule as the engine reads it (a row of <c>mycroft.MonitorRuleVersion</c> and its rule). <see cref="VersionKey"/> is internal and never leaves the server.</summary>
public sealed record RuleVersionInfo(long VersionKey, string RuleCode, string RuleName, string FamilyCode, int VersionNumber, string EvaluatorCode, string ModeCode, string TrustPolicyCode,
    string ParametersJson, string AudiencePolicyJson);

/// <summary>
/// One line of evidence (plan 6.3): the metric and its version, the actual and threshold, the numerator and denominator the ratio came from, and what limits it.
/// It is a structured reading, never a copy of a source row.
/// </summary>
public sealed record EvidenceItem(string? MetricCode, int? MetricVersion, string Label, decimal? Actual, decimal? Threshold, decimal? Baseline, decimal? Numerator, decimal? Denominator,
    string Unit, string? Period, string? Limitation);

/// <summary>
/// A condition an evaluator found (always a breach: an entity that is fine produces no observation, and the engine reads its absence as a clear reading).
/// <see cref="Signature"/> is the dedupe key: rule, entity type, entity key and the condition, never a time, so a worse reading updates the same finding.
/// <see cref="EntityKey"/> is the business code or public id the entity is addressed by; <see cref="PropertyKey"/> is internal and never leaves the server.
/// </summary>
public sealed record Observation(string Signature, string EntityType, string EntityKey, string? EntityCode, Guid? EntityPublicId, long? PropertyKey, string Severity, string Title, string Summary,
    IReadOnlyList<EvidenceItem> Evidence);

/// <summary>What to evaluate. A null <see cref="EntityKey"/> is a full scan of every entity the rule watches.</summary>
public sealed record EvaluationRequest(RuleVersionInfo Rule, string? EntityKey, DateTime NowUtc, DateOnly Today);

/// <summary>
/// The registered C# half of a rule (plan 6.2): the only place a predicate is computed. The data half (thresholds, windows, audience) is the rule version.
/// </summary>
public interface IRuleEvaluator
{
    string EvaluatorCode { get; }
    /// <summary>The <c>Source.EntityType</c> an event must carry for the planner to scope an evaluation to one entity.</summary>
    string EntityType { get; }
    /// <summary>The registry metric whose datasets the trust gate reads.</summary>
    string MetricCode { get; }
    /// <summary>The permission the evidence needs: a person without it is not in the audience and cannot read the finding.</summary>
    string RequiredPermission { get; }
    /// <summary>True for a rule whose answer changes with time alone (ageing), so the scheduler scans it without waiting for a change.</summary>
    bool ScansOnSchedule { get; }
    /// <summary>True (the default) when every finding belongs to a property, so its audience is limited to people whose scope includes it. A rule about the platform itself (a dataset, the capture agent) says false: its audience is the people who hold the role and the permission, in no property.</summary>
    bool PropertyScoped => true;
    Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct);
}

/// <summary>Finds an evaluator by the code a rule version names.</summary>
public sealed class EvaluatorRegistry(IEnumerable<IRuleEvaluator> evaluators)
{
    private readonly Dictionary<string, IRuleEvaluator> _byCode = evaluators.ToDictionary(e => e.EvaluatorCode, StringComparer.Ordinal);
    public IRuleEvaluator? Find(string evaluatorCode) => _byCode.GetValueOrDefault(evaluatorCode);
    public IReadOnlyCollection<IRuleEvaluator> All => _byCode.Values;
}

/// <summary>How a dedupe signature and its scope prefix are built, so the planner, the engine and the store agree.</summary>
public static class RuleSignature
{
    public static string Of(string ruleCode, string entityType, string entityKey, string condition) => $"{ruleCode}|{entityType.ToUpperInvariant()}|{entityKey}|{condition}";

    /// <summary>The prefix every signature of the scope starts with: one entity, or (key null) the whole rule. Compared with a prefix test, never LIKE, because codes hold underscores.</summary>
    public static string Prefix(string ruleCode, string entityType, string? entityKey) =>
        entityKey is null ? $"{ruleCode}|" : $"{ruleCode}|{entityType.ToUpperInvariant()}|{entityKey}|";
}

/// <summary>Small reading helpers for a rule version's parameter JSON, which is data and may be edited (M10), so every read has a default and a bad value never throws.</summary>
public static class ParameterJson
{
    public static JsonElement Root(string json)
    {
        try { return JsonDocument.Parse(json).RootElement.Clone(); }
        catch (JsonException) { return JsonDocument.Parse("{}").RootElement.Clone(); }
    }

    public static int Int(JsonElement root, string name, int fallback) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : fallback;

    public static double Number(JsonElement element, double fallback) => element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out var d) ? d : fallback;

    public static IReadOnlyList<string> Strings(JsonElement root, string name, IReadOnlyList<string> fallback)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Array) return fallback;
        return v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();
    }

    /// <summary>The severity ladder of an object such as <c>{"MODERATE":1,"HIGH":2}</c>, ordered from the highest severity down; an unknown severity name is ignored.</summary>
    public static IReadOnlyList<(string Severity, double Threshold)> Ladder(JsonElement element, IReadOnlyList<(string, double)> fallback)
    {
        if (element.ValueKind != JsonValueKind.Object) return fallback.Select(x => (x.Item1, x.Item2)).ToList();
        var rungs = new List<(string, double)>();
        foreach (var p in element.EnumerateObject())
            if (SeverityLadder.IsValid(p.Name) && p.Value.ValueKind == JsonValueKind.Number) rungs.Add((p.Name, p.Value.GetDouble()));
        return rungs.Count == 0 ? fallback.Select(x => (x.Item1, x.Item2)).ToList() : rungs.OrderByDescending(r => SeverityLadder.Rank(r.Item1)).ToList();
    }

    /// <summary>The highest severity whose threshold the value reaches, or null when it reaches none.</summary>
    public static string? SeverityFor(IReadOnlyList<(string Severity, double Threshold)> ladder, double value)
    {
        foreach (var (severity, threshold) in ladder) if (value >= threshold) return severity;
        return null;
    }
}
