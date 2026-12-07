using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services.Ai;

/// <summary>A tool the model may call: a name, a plain description, and a JSON schema for its arguments. Nothing here reads data.</summary>
public sealed record AiToolSpec(string Name, string Description, string InputSchemaJson);

/// <summary>What a tool gives back: JSON for the model, one plain sentence per fact for the offline assistant, and the supporting view for the answer's source list.</summary>
public sealed record AiToolOutput(string Json, IReadOnlyList<string> Facts, AiSource? Source, bool NotFound = false);

/// <summary>A pointer to the dashboard or list that supports a claim (AI-005). Public identifiers and routes only.</summary>
public sealed record AiSource(string SourceType, string Label, string? MetricCode, string Route, string PeriodLabel, Guid? ResourceId = null);

/// <summary>The scope a question was asked in (AI-003): the person's own scope, optionally narrowed by a property or region they picked.</summary>
public sealed record AiContext(Guid? PropertyId, Guid? RegionId, AiChartContext? Chart = null);

/// <summary>
/// The only way the assistant reaches data (AI-002). Four fixed tools, each a thin call to an existing scoped service as the signed-in user. There is no tool that takes SQL,
/// names a table, or changes a record, and the tool list is the fixed <see cref="AiToolNames.Approved"/> set. One instance serves one request and remembers what it ran.
/// </summary>
public interface IAiToolbox
{
    IReadOnlyList<AiToolSpec> Specs { get; }
    IReadOnlyList<string> ToolsUsed { get; }
    IReadOnlyList<AiSource> Sources { get; }
    DateOnly? AsOf { get; }
    string? WorstStatus { get; }
    Task<AiToolOutput> ExecuteAsync(string name, JsonElement input, AiContext context, CancellationToken ct);
}

public sealed class AiToolbox(IOccupancyService occupancy, IFinanceService finance, IForecastService forecasts, IAccessService access, IActionService actions, ICurrentUser current, IClock clock) : IAiToolbox
{
    private const string OccupancyRoute = "/performance";
    private const string ExceptionRoute = "/work";
    private readonly List<string> used = [];
    private readonly List<AiSource> sources = [];
    private DateOnly? asOf;
    private string? worst;

    private static readonly string ScopeProps =
        "\"propertyId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Optional property public id\"},\"regionId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Optional region public id\"}";

    /// <summary>The fixed tool list. Static, so a test can inspect it without building the toolbox.</summary>
    public static IReadOnlyList<AiToolSpec> All { get; } =
    [
        new(AiToolNames.MetricLookup, "Look up one approved occupancy or finance metric for the person's scope: the value, what is behind it, its status and the as-of date. Finance metrics need finance access. leased_occupancy_forecast reads the baseline forecast: the next months' range and how far its past predictions missed.",
            "{\"type\":\"object\",\"properties\":{\"metric\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"physical_occupancy\",\"available_beds\",\"rentable_beds\",\"offline_beds\",\"total_inventory\",\"operating_revenue\",\"operating_expenses\",\"noi\",\"noi_margin\",\"leased_occupancy_forecast\"]},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"}," + ScopeProps + "},\"required\":[\"metric\"],\"additionalProperties\":false}"),
        new(AiToolNames.VarianceContributors, "Rank what moved a measure most. For leased_occupancy: the properties that moved it between an earlier date and the as-of date. For noi_vs_budget: the NOI bridge categories that explain actual NOI against budget (finance access needed). The ranking is computed by the API.",
            "{\"type\":\"object\",\"properties\":{\"measure\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"noi_vs_budget\"]},\"days\":{\"type\":\"integer\",\"minimum\":7,\"maximum\":90,\"description\":\"Days back to compare with; default 30\"},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"}," + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.PropertyComparison, "List properties by leased occupancy, or by how far NOI is from budget (measure noi_vs_budget, finance access needed), highest or lowest first.",
            "{\"type\":\"object\",\"properties\":{\"measure\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"noi_vs_budget\"]},\"order\":{\"type\":\"string\",\"enum\":[\"highest\",\"lowest\"]},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"},\"regionId\":{\"type\":\"string\",\"format\":\"uuid\"}},\"additionalProperties\":false}"),
        new(AiToolNames.ExceptionSummary, "Summarise the person's open exceptions (up to a fixed number), as the exceptions list returns them.",
            "{\"type\":\"object\",\"properties\":{\"severity\":{\"type\":\"string\",\"enum\":[\"LOW\",\"MEDIUM\",\"HIGH\",\"CRITICAL\"]}," + ScopeProps + "},\"additionalProperties\":false}"),
    ];

    public IReadOnlyList<AiToolSpec> Specs => All;
    public IReadOnlyList<string> ToolsUsed => used;
    public IReadOnlyList<AiSource> Sources => sources;
    public DateOnly? AsOf => asOf;
    public string? WorstStatus => worst;

    public async Task<AiToolOutput> ExecuteAsync(string name, JsonElement input, AiContext context, CancellationToken ct)
    {
        // A name outside the approved list never runs, whatever the model asks for.
        if (!AiToolNames.Approved.Contains(name)) return Fail($"There is no tool called {name}.");
        used.Add(name);
        var user = await current.LoadAsync(ct);
        var date = DateArg(input, "asOfDate") ?? DateOnly.FromDateTime(clock.UtcNow);
        var property = GuidArg(input, "propertyId") ?? context.PropertyId;
        var region = GuidArg(input, "regionId") ?? context.RegionId;
        var output = name switch
        {
            AiToolNames.MetricLookup when string.Equals(StrArg(input, "metric"), "leased_occupancy_forecast", StringComparison.OrdinalIgnoreCase) => await ForecastAsync(user.Id, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.MetricLookup when FinanceMetrics.Contains((StrArg(input, "metric") ?? "").ToLowerInvariant()) => await FinanceMetricAsync(user.Id, StrArg(input, "metric")!, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.MetricLookup => await MetricAsync(user.Id, StrArg(input, "metric"), date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.VarianceContributors when string.Equals(StrArg(input, "measure"), "noi_vs_budget", StringComparison.OrdinalIgnoreCase) => await NoiBridgeAsync(user.Id, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.VarianceContributors => await VarianceAsync(user.Id, IntArg(input, "days") ?? 30, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.PropertyComparison when string.Equals(StrArg(input, "measure"), "noi_vs_budget", StringComparison.OrdinalIgnoreCase) => await NoiGapByPropertyAsync(user.Id, StrArg(input, "order"), date, new OccupancyFilter(RegionId: region), ct),
            AiToolNames.PropertyComparison => await ComparisonAsync(user.Id, StrArg(input, "order"), date, new OccupancyFilter(RegionId: region), ct),
            _ => await ExceptionsAsync(user, StrArg(input, "severity"), property, region, ct),
        };
        if (output.Source is { } s) sources.Add(s);
        return output;
    }

    private async Task<AiToolOutput> MetricAsync(long userKey, string? metric, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        var r = await occupancy.OccupancyAsync(userKey, date, filter, ct);
        if (filter.PropertyId is not null && r.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        Note(r.AsOf, r.Status);
        var m = r.Metrics;
        var (label, value, isRatio) = (metric ?? "").ToLowerInvariant() switch
        {
            "leased_occupancy" => ("Leased occupancy", m.LeasedOccupancy, true),
            "physical_occupancy" => ("Physical occupancy", m.PhysicalOccupancy, true),
            "available_beds" => ("Available beds", m.AvailableBeds, false),
            "rentable_beds" => ("Rentable beds", m.RentableBeds, false),
            "offline_beds" => ("Offline beds", m.OfflineBeds, false),
            "total_inventory" => ("Total physical inventory", m.TotalPhysicalInventory, false),
            _ => ("", null!, false),
        };
        if (value is null) return Fail("metric must be one of leased_occupancy, physical_occupancy, available_beds, rentable_beds, offline_beds, total_inventory, operating_revenue, operating_expenses, noi, noi_margin, leased_occupancy_forecast.");

        var shown = value.Value is { } v ? (isRatio ? AiFormat.Percent(v) : AiFormat.Count(v)) : null;
        var fact = shown is null
            ? $"{label} has no value for this scope on {r.AsOf:yyyy-MM-dd} ({value.Reason}); it is not zero."
            : $"{label} is {shown} on {r.AsOf:yyyy-MM-dd} across {r.PropertiesWithData} of {r.PropertiesInScope} properties in scope (status {r.Status}).";
        var json = JsonSerializer.Serialize(new { metricCode = value.MetricCode, label, value = value.Value, numerator = value.Numerator, denominator = value.Denominator, unavailableReason = value.Reason?.ToString(),
            asOf = r.AsOf, status = r.Status.ToString(), propertiesInScope = r.PropertiesInScope, propertiesWithData = r.PropertiesWithData, warnings = r.Warnings }, Json);
        return new AiToolOutput(json, [fact], new AiSource("METRIC", label, value.MetricCode, OccupancyRoute, $"as of {r.AsOf:yyyy-MM-dd}"));
    }

    private static readonly HashSet<string> FinanceMetrics = ["operating_revenue", "operating_expenses", "noi", "noi_margin"];
    private const string FinanceRoute = "/finance";

    /// <summary>A finance metric for the year to date of the last complete month, through the same service as the finance dashboard. Needs <c>FINANCE.READ</c>; the amount is in the scope's currency and is never added across currencies.</summary>
    private async Task<AiToolOutput> FinanceMetricAsync(long userKey, string metric, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.FinanceRead)) return Fail("Your role does not include finance figures.");
        var period = finance.ResolvePeriod(date, null, null);
        var r = await finance.FinanceAsync(userKey, date, period, filter, ct);
        if (filter.PropertyId is not null && r.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        Note(r.AsOf, r.Status);
        var m = r.Metrics;
        var (label, value, isRatio) = metric switch
        {
            "operating_revenue" => ("Operating revenue", m.OperatingRevenue, false),
            "operating_expenses" => ("Operating expenses", m.OperatingExpenses, false),
            "noi" => ("Net operating income", m.Noi, false),
            _ => ("NOI margin", m.NoiMargin, true),
        };
        var span = $"{period.FromMonth:yyyy-MM} to {period.ToMonth:yyyy-MM}";
        var shown = value.Value is { } v ? (isRatio ? AiFormat.Percent(v) : $"{AiFormat.Count(v)} {r.CurrencyCode}") : null;
        var fact = shown is null
            ? $"{label} has no value for this scope for {span} ({value.Reason}); it is not zero."
            : $"{label} is {shown} for {span} across {r.PropertiesWithData} of {r.PropertiesInScope} properties in scope (status {r.Status}).";
        var json = JsonSerializer.Serialize(new { metricCode = value.MetricCode, label, value = value.Value, numerator = value.Numerator, denominator = value.Denominator, currency = r.CurrencyCode,
            unavailableReason = value.Reason?.ToString(), period = span, status = r.Status.ToString(), propertiesInScope = r.PropertiesInScope, propertiesWithData = r.PropertiesWithData, warnings = r.Warnings }, Json);
        return new AiToolOutput(json, [fact], new AiSource("METRIC", label, value.MetricCode, FinanceRoute, span));
    }

    /// <summary>The NOI bridge for the year to date of the last complete month: each category's effect on NOI against budget, largest first. The API's own bridge, whose parts add up to the total.</summary>
    private async Task<AiToolOutput> NoiBridgeAsync(long userKey, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.FinanceRead)) return Fail("Your role does not include finance figures.");
        var period = finance.ResolvePeriod(date, null, null);
        var r = await finance.FinanceAsync(userKey, date, period, filter, ct);
        if (filter.PropertyId is not null && r.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        Note(r.AsOf, r.Status);
        var span = $"{period.FromMonth:yyyy-MM} to {period.ToMonth:yyyy-MM}";
        var b = r.Bridge;
        var source = new AiSource("METRIC", "NOI against budget", MetricRegistry.Noi, FinanceRoute, span);
        if (b.Variance is null) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "There is no approved budget for this scope and period, so NOI cannot be compared." }, Json),
            [$"NOI cannot be compared with budget for {span}: there is no approved budget for this scope."], null);

        var steps = b.Steps.OrderByDescending(s => Math.Abs(s.NoiImpact)).Take(AiLimits.ListLimit).ToList();
        string Money(decimal v) => v.ToString("+#,##0;-#,##0;0", System.Globalization.CultureInfo.InvariantCulture) + " " + r.CurrencyCode;
        var facts = new List<string> { $"NOI was {Money(b.Variance.Value)} against budget for {span} (actual {AiFormat.Count(b.Ending ?? 0)}, budget {AiFormat.Count(b.Starting ?? 0)} {r.CurrencyCode}; status {r.Status})." };
        facts.AddRange(steps.Take(3).Select(s => $"{s.Label} changed NOI by {Money(s.NoiImpact)}."));
        var json = JsonSerializer.Serialize(new { period = span, currency = r.CurrencyCode, actualNoi = b.Ending, budgetNoi = b.Starting, variance = b.Variance, reconciles = b.Reconciles, unexplained = b.Unexplained,
            status = r.Status.ToString(), steps = steps.Select(s => new { s.Label, s.Section, s.Actual, s.Budget, noiImpact = s.NoiImpact }) }, Json);
        return new AiToolOutput(json, facts, source);
    }

    /// <summary>Properties by actual NOI minus budget NOI for the year to date of the last complete month. A property with no budget is left out, not shown as zero. Needs <c>FINANCE.READ</c>.</summary>
    private async Task<AiToolOutput> NoiGapByPropertyAsync(long userKey, string? order, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.FinanceRead)) return Fail("Your role does not include finance figures.");
        var period = finance.ResolvePeriod(date, null, null);
        var r = await finance.FinanceAsync(userKey, date, period, filter, ct);
        Note(r.AsOf, r.Status);
        var span = $"{period.FromMonth:yyyy-MM} to {period.ToMonth:yyyy-MM}";
        var lowest = !string.Equals(order, "highest", StringComparison.OrdinalIgnoreCase);
        var ranked = r.Properties.Where(p => p.NoiVsBudget.Amount.HasValue).ToList();
        ranked = (lowest ? ranked.OrderBy(p => p.NoiVsBudget.Amount) : ranked.OrderByDescending(p => p.NoiVsBudget.Amount)).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal).Take(AiLimits.ListLimit).ToList();
        var source = new AiSource("METRIC", "NOI against budget by property", MetricRegistry.Noi, FinanceRoute, span);
        if (ranked.Count == 0) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "No property in scope has both NOI and an approved budget for this period." }, Json),
            [$"No property in your scope has both NOI and an approved budget for {span}."], null);

        string Money(decimal v) => v.ToString("+#,##0;-#,##0;0", System.Globalization.CultureInfo.InvariantCulture) + " " + r.CurrencyCode;
        var facts = ranked.Take(3).Select(p => $"{p.Property.PropertyName} is {Money(p.NoiVsBudget.Amount!.Value)} against its NOI budget.").ToList();
        facts.Insert(0, $"{(lowest ? "Furthest below" : "Furthest above")} NOI budget for {span}, of {r.Properties.Count(p => p.NoiVsBudget.Amount.HasValue)} properties with a budget (status {r.Status}):");
        var json = JsonSerializer.Serialize(new { period = span, currency = r.CurrencyCode, order = lowest ? "lowest" : "highest", status = r.Status.ToString(),
            properties = ranked.Select(p => new { propertyId = p.Property.PropertyId, p.Property.PropertyCode, p.Property.PropertyName, noi = p.Noi.Value, budgetGap = p.NoiVsBudget.Amount }) }, Json);
        return new AiToolOutput(json, facts, source);
    }

    /// <summary>The seasonal baseline for leased occupancy: a baseline, not a commitment. Gives the next few months' value and range and the backtest error (WAPE), so a question about confidence has a governed answer. Read only.</summary>
    private async Task<AiToolOutput> ForecastAsync(long userKey, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        var r = await forecasts.OccupancyAsync(userKey, date, BaselineParameters.DefaultHorizonMonths, filter, ct);
        if (filter.PropertyId is not null && r.Properties.Count == 0) return Fail("That property was not found in your scope.");
        Note(date, r.Status);
        var f = r.Forecast;
        var source = new AiSource("FORECAST", "Occupancy baseline forecast", MetricRegistry.LeasedOccupancy, "/analysis", $"next {r.HorizonMonths} months");
        var months = f.Months.Where(m => m.Rate.HasValue).Take(AiLimits.ListLimit).ToList();
        if (f.LatestMonth is null || months.Count == 0) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "There is not enough occupancy history for this scope to build a baseline." }, Json),
            ["There is not enough occupancy history in your scope to build a baseline forecast."], null);

        var last = months[^1];
        var facts = new List<string> { $"The baseline puts leased occupancy at {AiFormat.Percent(last.Rate!.Value)} in {last.Month:yyyy-MM}" + (last.Low is { } lo && last.High is { } hi ? $" (range {AiFormat.Percent(lo)} to {AiFormat.Percent(hi)})." : ".") };
        facts.Add(f.Backtest.Wape is { } w ? $"Its past predictions missed by {AiFormat.Percent(w)} on average over {f.Backtest.Count} months (weighted absolute error)." : "It has too little history to measure how far its past predictions missed.");
        facts.Add("This is a baseline from past patterns, not a published forecast.");
        var json = JsonSerializer.Serialize(new { latestMonth = f.LatestMonth, latestRate = f.LatestRate, status = r.Status.ToString(), isBaseline = true, backtestWape = f.Backtest.Wape, backtestBias = f.Backtest.Bias, backtestMonths = f.Backtest.Count,
            months = months.Select(m => new { month = m.Month, rate = m.Rate, low = m.Low, high = m.High }) }, Json);
        return new AiToolOutput(json, facts, source);
    }

    private async Task<AiToolOutput> VarianceAsync(long userKey, int days, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        days = Math.Clamp(days, 7, 90);
        var earlier = date.AddDays(-days);
        var now = await occupancy.OccupancyAsync(userKey, date, filter, ct);
        if (filter.PropertyId is not null && now.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        var then = await occupancy.OccupancyAsync(userKey, earlier, filter, ct);
        Note(now.AsOf, now.Status);
        var v = OccupancyVarianceRanker.Rank(then, now, AiLimits.ListLimit);
        if (v is null) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "Leased occupancy has no value on one of the two dates." }, Json),
            [$"Leased occupancy cannot be compared between {earlier:yyyy-MM-dd} and {date:yyyy-MM-dd}: one of the dates has no value."], null);

        var facts = new List<string> { $"Leased occupancy moved {AiFormat.Points(v.Change)} from {AiFormat.Percent(v.FromRate)} on {earlier:yyyy-MM-dd} to {AiFormat.Percent(v.ToRate)} on {date:yyyy-MM-dd}." };
        facts.AddRange(v.Contributors.Take(3).Select(c => $"{c.PropertyName} contributed {AiFormat.Points(c.PointChange)}."));
        var json = JsonSerializer.Serialize(new { fromDate = earlier, toDate = date, fromRate = v.FromRate, toRate = v.ToRate, changePoints = v.Change * 100m,
            contributors = v.Contributors.Select(c => new { propertyId = c.PropertyId, c.PropertyCode, c.PropertyName, contributionPoints = c.PointChange * 100m }), unexplainedPoints = v.Unexplained * 100m }, Json);
        return new AiToolOutput(json, facts, new AiSource("METRIC", "Leased occupancy movement", MetricRegistry.LeasedOccupancy, OccupancyRoute, $"{earlier:yyyy-MM-dd} to {date:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> ComparisonAsync(long userKey, string? order, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        var r = await occupancy.OccupancyAsync(userKey, date, filter, ct);
        Note(r.AsOf, r.Status);
        var lowest = string.Equals(order, "lowest", StringComparison.OrdinalIgnoreCase);
        var ranked = r.Properties.Where(p => p.Metrics.LeasedOccupancy.Value.HasValue).ToList();
        ranked = (lowest ? ranked.OrderBy(p => p.Metrics.LeasedOccupancy.Value) : ranked.OrderByDescending(p => p.Metrics.LeasedOccupancy.Value)).ThenBy(p => p.PropertyCode, StringComparer.Ordinal).Take(AiLimits.ListLimit).ToList();
        if (ranked.Count == 0) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "No property in scope has leased occupancy on this date." }, Json),
            [$"No property in your scope has a leased occupancy figure on {r.AsOf:yyyy-MM-dd}."], null);

        var facts = ranked.Take(3).Select(p => $"{p.PropertyName} is at {AiFormat.Percent(p.Metrics.LeasedOccupancy.Value!.Value)} leased.").ToList();
        facts.Insert(0, $"{(lowest ? "Lowest" : "Highest")} leased occupancy on {r.AsOf:yyyy-MM-dd}, of {r.PropertiesWithData} properties with data:");
        var json = JsonSerializer.Serialize(new { asOf = r.AsOf, order = lowest ? "lowest" : "highest", status = r.Status.ToString(),
            properties = ranked.Select(p => new { propertyId = p.PropertyId, p.PropertyCode, p.PropertyName, leasedOccupancy = p.Metrics.LeasedOccupancy.Value,
                leasedBeds = p.Metrics.LeasedOccupancy.Numerator, rentableBeds = p.Metrics.LeasedOccupancy.Denominator }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("METRIC", "Leased occupancy by property", MetricRegistry.LeasedOccupancy, OccupancyRoute, $"as of {r.AsOf:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> ExceptionsAsync(UserRecord user, string? severity, Guid? property, Guid? region, CancellationToken ct)
    {
        var level = severity?.ToUpperInvariant();
        if (level is not null && !Lifecycle.Levels.Contains(level)) return Fail("severity must be LOW, MEDIUM, HIGH or CRITICAL.");
        var page = await actions.ListExceptionsAsync(user, new ExceptionFilter(region, property, Lifecycle.Open, level), null, AiLimits.ListLimit, ct);
        var items = page.Items;
        var today = DateOnly.FromDateTime(clock.UtcNow);
        Note(today, MetricStatus.Current);
        if (items.Count == 0) return new AiToolOutput(JsonSerializer.Serialize(new { count = 0 }, Json), ["There are no open exceptions in your scope."],
            new AiSource("EXCEPTION", "Open exceptions", null, ExceptionRoute, $"as of {today:yyyy-MM-dd}"));

        var facts = new List<string> { $"There are {items.Count} open exceptions shown (up to {AiLimits.ListLimit}):" };
        facts.AddRange(items.Take(5).Select(e => $"{e.SeverityCode}: {e.Title}{(e.PropertyName is null ? "" : $" at {e.PropertyName}")}."));
        var json = JsonSerializer.Serialize(new { count = items.Count, exceptions = items.Select(e => new { exceptionId = e.ExceptionId, e.SeverityCode, e.StatusCode, e.Title, e.PropertyName, e.MetricCode, e.EstimatedExposure, e.CurrencyCode }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("EXCEPTION", "Open exceptions", null, ExceptionRoute, $"as of {today:yyyy-MM-dd}", items[0].ExceptionId));
    }

    private void Note(DateOnly date, MetricStatus status)
    {
        asOf = asOf is { } a && a > date ? a : date;
        var s = status.ToString().ToUpperInvariant();
        worst = worst is null || Rank(s) > Rank(worst) ? s : worst;
    }

    private static int Rank(string status) => status switch { "FAILED" => 5, "STALE" => 4, "PARTIAL" => 3, "PROVISIONAL" => 2, "SYNTHETIC" => 1, _ => 0 };

    private static AiToolOutput Fail(string message) => new(JsonSerializer.Serialize(new { error = message }, Json), [message], null, NotFound: true);

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    private static string? StrArg(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static int? IntArg(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
    private static Guid? GuidArg(JsonElement e, string key) => StrArg(e, key) is { } s && System.Guid.TryParse(s, out var g) ? g : null;
    private static DateOnly? DateArg(JsonElement e, string key) => StrArg(e, key) is { } s && DateOnly.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
}
