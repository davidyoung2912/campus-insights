using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>The filters a saved view, a report or an export may carry, each checked and normalised. Public ids and plain codes only, never an internal key.</summary>
public static partial class FilterRules
{
    private static readonly string[] GuidKeys = ["regionId", "marketId", "campusId", "propertyId", "academicYearId", "agreementId", "analysisId"];
    private static readonly string[] DateKeys = ["fromDate", "toDate", "asOfDate"];

    [GeneratedRegex("^[A-Z_]{2,20}$")] private static partial Regex Code();

    /// <summary>The report builder's choices: a comma-separated list of measure codes, a grouping and a comparison.</summary>
    [GeneratedRegex("^[A-Z_]{2,40}(,[A-Z_]{2,40}){0,11}$")] private static partial Regex CodeList();

    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>([.. GuidKeys, .. DateKeys, "termType", "comparison", "measures", "groupBy", "compare", "fixedPeriod"], StringComparer.Ordinal);

    /// <summary>The normalised filters (sorted by key), or the first problem. A value must be a string, a plain value of the right shape; anything else is refused.</summary>
    public static (IReadOnlyDictionary<string, string>? Filters, string? Problem) Normalize(IEnumerable<KeyValuePair<string, JsonElement>> raw)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, el) in raw)
        {
            if (!Allowed.Contains(key)) return (null, $"The filter '{key}' is not allowed.");
            if (el.ValueKind == JsonValueKind.Null) continue;
            if (el.ValueKind != JsonValueKind.String) return (null, $"The filter '{key}' must be a text value.");
            var value = el.GetString()!.Trim();
            if (value.Length == 0) continue;
            if (GuidKeys.Contains(key) && !Guid.TryParseExact(value, "D", out _)) return (null, $"The filter '{key}' must be an id.");
            if (DateKeys.Contains(key) && !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) return (null, $"The filter '{key}' must be a date (yyyy-MM-dd).");
            if (key == "termType" && !Code().IsMatch(value)) return (null, "The filter 'termType' must be 2 to 20 capital letters or underscores.");
            if (key == "comparison" && !Code().IsMatch(value)) return (null, "The filter 'comparison' must be 2 to 20 capital letters or underscores.");
            if (key == "measures" && !CodeList().IsMatch(value)) return (null, "The filter 'measures' must be a list of measure codes.");
            if (key is "groupBy" or "compare" && !Code().IsMatch(value)) return (null, $"The filter '{key}' must be 2 to 20 capital letters or underscores.");
            if (key == "fixedPeriod" && value != ExportCatalog.Confirmed) return (null, "The filter 'fixedPeriod' must be CONFIRMED.");
            result[key] = value;
        }
        return (result, null);
    }

    public static string ToJson(IReadOnlyDictionary<string, string> filters) => JsonSerializer.Serialize(filters);

    public static IReadOnlyDictionary<string, string> FromJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                ? doc.RootElement.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String).ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal)
                : new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }
}

/// <summary>Which dashboards can be exported as a table, and the permissions each needs on top of <c>REPORTS.EXPORT</c> (the same ones the dashboard's own endpoint needs).</summary>
public static partial class ExportCatalog
{
    public const string Builder = "builder";

    /// <summary>A saved DataScope analysis as a report (pivot gaps P6): the definition names the analysis, never its arrangement, so each run reads it as it stands.</summary>
    public const string DataScope = "datascope", AnalysisWidget = "analysis", AnalysisKey = "analysisId", FixedPeriodKey = "fixedPeriod", Confirmed = "CONFIRMED";

    public static readonly IReadOnlyDictionary<string, string[]> Dashboards = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["leasing"] = [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead],
        ["regional"] = [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead],
        ["finance"] = [PermissionCodes.FinanceRead],
        ["facilities"] = [PermissionCodes.OperationsRead],
        ["marketing"] = [PermissionCodes.LeasingRead],
        ["procurement"] = [PermissionCodes.FinanceRead],
        ["development"] = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead],
        ["partnerships"] = [PermissionCodes.PartnerRead],
        ["investor"] = [PermissionCodes.InvestorRead],
        ["legal"] = [PermissionCodes.LegalRead],
        // Screen tables that are not a dashboard widget (P7): each is built by the service behind its screen, under the exporter's own scope (see ScreenTableCatalog).
        [ScreenTableCatalog.Forecast] = [PermissionCodes.PortfolioRead],
        [ScreenTableCatalog.Kpi] = [PermissionCodes.PortfolioRead],
        [ScreenTableCatalog.Ops] = [PermissionCodes.AdminData],
        // The report builder (R8). Each measure also needs its own permission, checked when the table is built.
        [Builder] = [PermissionCodes.PortfolioRead],
        // A saved analysis (P6). Its dataset and each figure are checked when the file is made.
        [DataScope] = [PermissionCodes.DataScopeUse],
    };

    [GeneratedRegex("^[a-z0-9-]{1,60}$")] private static partial Regex WidgetKey();

    public static bool IsWidgetKey(string? key) => key is not null && WidgetKey().IsMatch(key);

    /// <summary>Every permission the caller must hold to export this dashboard: <c>REPORTS.EXPORT</c> and the dashboard's own.</summary>
    public static IEnumerable<string> Required(string dashboard) => Dashboards[dashboard].Append(PermissionCodes.ReportsExport);
}

/// <summary>
/// Tables on a screen that no dashboard widget draws, exported through the same endpoint. A pseudo-dashboard (<c>forecast</c>, <c>kpi</c>, <c>ops</c>) holds only these; <c>development/comparison</c> and
/// <c>partnerships/commitments</c> add one table to a real dashboard. Access grants and requests and service notices are never listed: they are people and operations data.
/// </summary>
public static class ScreenTableCatalog
{
    public const string Forecast = "forecast", Kpi = "kpi", Ops = "ops";
    public const string Versions = "versions", Accuracy = "accuracy", Comparison = "comparison", Commitments = "commitments", ExceptionRules = "exception-rules";

    public static readonly IReadOnlySet<(string Dashboard, string Widget)> Fixed = new HashSet<(string, string)>
    {
        (Forecast, Versions), (Forecast, Accuracy), ("development", Comparison), ("partnerships", Commitments), (Ops, ExceptionRules),
    };

    /// <summary>A pseudo-dashboard: it has no dashboard behind it, so only its listed tables exist.</summary>
    public static bool IsScreenOnly(string dashboard) => dashboard is Forecast or Kpi or Ops;

    /// <summary>The KPI table is one per measure: the widget key is the lower-case metric code (OCC-001 is occ-001).</summary>
    public static bool Handles(ExportSpec spec) => spec.Dashboard == Kpi || Fixed.Contains((spec.Dashboard, spec.Widget));
}

/// <summary>One export: a dashboard, one of its table widgets and the filters. The same shape is stored in a report definition and in an export job's request.</summary>
public sealed record ExportSpec(string Dashboard, string Widget, IReadOnlyDictionary<string, string> Filters)
{
    public string ToJson() => JsonSerializer.Serialize(new { dashboard = Dashboard, widget = Widget, filters = Filters });

    /// <summary>The spec from a definition or request object, or the first problem.</summary>
    public static (ExportSpec? Spec, string? Problem) Parse(JsonElement definition, IReadOnlyDictionary<string, string>? overrides = null)
    {
        if (definition.ValueKind != JsonValueKind.Object) return (null, "The definition must be an object.");
        if (!definition.TryGetProperty("dashboard", out var d) || d.ValueKind != JsonValueKind.String || !ExportCatalog.Dashboards.ContainsKey(d.GetString()!))
            return (null, "The definition needs a dashboard: " + string.Join(", ", ExportCatalog.Dashboards.Keys) + ".");
        if (!definition.TryGetProperty("widget", out var w) || w.ValueKind != JsonValueKind.String || !ExportCatalog.IsWidgetKey(w.GetString()))
            return (null, "The definition needs a widget key (lower-case letters, digits and hyphens).");
        IReadOnlyDictionary<string, string> filters = new Dictionary<string, string>();
        if (definition.TryGetProperty("filters", out var f))
        {
            if (f.ValueKind != JsonValueKind.Object) return (null, "The filters must be an object.");
            var (normal, problem) = FilterRules.Normalize(f.EnumerateObject().Select(p => KeyValuePair.Create(p.Name, p.Value)));
            if (problem is not null) return (null, problem);
            filters = normal!;
        }
        if (overrides is { Count: > 0 }) filters = filters.Concat(overrides).GroupBy(kv => kv.Key).ToDictionary(g => g.Key, g => g.Last().Value);
        if (d.GetString() == ExportCatalog.DataScope && (w.GetString() != ExportCatalog.AnalysisWidget || !filters.ContainsKey(ExportCatalog.AnalysisKey)))
            return (null, "A DataScope report names a saved analysis.");
        return (new ExportSpec(d.GetString()!, w.GetString()!, filters), null);
    }
}

/// <summary>Saved-view validation: name, module and filters.</summary>
public static class SavedViewRules
{
    public const int MaxNameLength = 120;
    public static readonly IReadOnlySet<string> Modules = new HashSet<string>(["LEASING", "OCCUPANCY", "FINANCE", "FACILITIES", "MARKETING", "PROCUREMENT", "DEVELOPMENT", "PARTNERSHIPS", "INVESTOR", "LEGAL", "PORTFOLIO"], StringComparer.Ordinal);

    public static string? ValidateName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "The view needs a name." : name.Trim().Length > MaxNameLength ? $"The name must not be longer than {MaxNameLength} characters." : null;

    public static string? ValidateModule(string? module) =>
        module is not null && Modules.Contains(module) ? null : "The module must be one of: " + string.Join(", ", Modules.Order(StringComparer.Ordinal)) + ".";
}
