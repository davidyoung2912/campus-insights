using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services.Ai;

/// <summary>A tool the model may call: a name, a plain description, and a JSON schema for its arguments. Nothing here reads data.</summary>
public sealed record AiToolSpec(string Name, string Description, string InputSchemaJson);

/// <summary>What a tool gives back: JSON for the model, one plain sentence per fact for the offline assistant, and the supporting view for the answer's source list.</summary>
public sealed record AiToolOutput(string Json, IReadOnlyList<string> Facts, AiSource? Source, bool NotFound = false, IReadOnlyList<AiEvidenceTable>? Tables = null);

/// <summary>A pointer to the dashboard or list that supports a claim (AI-005). Public identifiers and routes only.</summary>
public sealed record AiSource(string SourceType, string Label, string? MetricCode, string Route, string PeriodLabel, Guid? ResourceId = null);

/// <summary>The scope a question was asked in (AI-003): the person's own scope, optionally narrowed by a property or region they picked, and the page they asked from (a catalogue entry, never free text).</summary>
public sealed record AiContext(Guid? PropertyId, Guid? RegionId, AiChartContext? Chart = null, WinstonPage? Page = null, string? Voice = null, string? PreviousQuestion = null, IReadOnlySet<string>? Permissions = null, string? SectionId = null, WinstonView? View = null, IReadOnlyList<WinstonTrailEntry>? Trail = null, WinstonTableState? Table = null, Guid? FindingId = null);

/// <summary>
/// The only way the assistant reaches data (AI-002). A short list of fixed tools, each a thin call to an existing scoped service as the signed-in user. There is no tool that takes SQL,
/// names a table, or changes a record, and the tool list is the fixed <see cref="AiToolNames.Approved"/> set. One instance serves one request and remembers what it ran.
/// </summary>
public interface IAiToolbox
{
    IReadOnlyList<AiToolSpec> Specs { get; }
    IReadOnlyList<string> ToolsUsed { get; }
    IReadOnlyList<AiSource> Sources { get; }
    /// <summary>Evidence tables the tools built from their own numbers, at most <see cref="EvidenceRows.MaxTables"/>.</summary>
    IReadOnlyList<AiEvidenceTable> Evidence { get; }
    DateOnly? AsOf { get; }
    string? WorstStatus { get; }
    Task<AiToolOutput> ExecuteAsync(string name, JsonElement input, AiContext context, CancellationToken ct);
}

public sealed class AiToolbox(IOccupancyService occupancy, IFinanceService finance, IForecastService forecasts, IAccessService access, IActionService actions, ICurrentUser current, IClock clock,
    IDashboardService dashboards, ILeasingService leasing, IFinanceDashboardService financeDashboard, IFacilitiesDashboardService facilitiesDashboard, IFacilitiesService facilities, IMarketingService marketing,
    IAssetDashboardService assetDashboard, IProcurementDashboardService procurementDashboard, IExpenseService expenses, IDevelopmentDashboardService developmentDashboard,
    IPartnershipDashboardService partnershipDashboard, IPartnershipService partnerships, IMycroftFindingService findings,
    IInboxService inbox, ICaseService cases, IResponsibilityService responsibility, IKnowledgeService knowledge, IHandoverService handovers) : IAiToolbox
{
    private const string OccupancyRoute = "/performance";
    private const string ExceptionRoute = "/work";
    private readonly List<string> used = [];
    private readonly List<AiSource> sources = [];
    private readonly List<AiEvidenceTable> tables = [];
    private DateOnly? asOf;
    private string? worst;

    private static readonly string ScopeProps =
        "\"propertyId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Optional property public id\"},\"regionId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Optional region public id\"}";

    /// <summary>The fixed tool list. Static, so a test can inspect it without building the toolbox.</summary>
    public static IReadOnlyList<AiToolSpec> All { get; } =
    [
        new(AiToolNames.MetricLookup, "Look up one approved metric for the person's scope, by the short names below or by any registry code: the value, what is behind it, its status and the as-of date. Finance metrics need finance access. leased_occupancy_forecast reads the baseline forecast: the next months' range and how far its past predictions missed.",
            "{\"type\":\"object\",\"properties\":{\"metric\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"physical_occupancy\",\"available_beds\",\"rentable_beds\",\"offline_beds\",\"total_inventory\",\"operating_revenue\",\"operating_expenses\",\"noi\",\"noi_margin\",\"leased_occupancy_forecast\"]},\"code\":{\"type\":\"string\",\"enum\":" + EnumJson(MetricRegistry.All.Select(m => m.Code).ToList()) + ",\"description\":\"Any registry metric code; used instead of metric\"},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"}," + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.VarianceContributors, "Rank what moved a measure most. For leased_occupancy: the properties that moved it between an earlier date and the as-of date. For noi_vs_budget: the NOI bridge categories that explain actual NOI against budget (finance access needed). For leasing_pace_gap: leasing pace against the same point last year split by property (leasing access needed), with the funnel stage rates of the properties furthest from the gap's direction. The ranking is computed by the API.",
            "{\"type\":\"object\",\"properties\":{\"measure\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"noi_vs_budget\",\"leasing_pace_gap\"]},\"days\":{\"type\":\"integer\",\"minimum\":7,\"maximum\":90,\"description\":\"Days back to compare with; default 30\"},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"}," + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.PropertyComparison, "List properties by leased occupancy, or by how far NOI is from budget (measure noi_vs_budget, finance access needed), highest or lowest first. With cohort similar, compare one property (propertyId) with the other properties in its region and rentable-bed band that the person can see.",
            "{\"type\":\"object\",\"properties\":{\"measure\":{\"type\":\"string\",\"enum\":[\"leased_occupancy\",\"noi_vs_budget\"]},\"order\":{\"type\":\"string\",\"enum\":[\"highest\",\"lowest\"]},\"cohort\":{\"type\":\"string\",\"enum\":[\"all\",\"similar\"],\"description\":\"similar: one property against the others in its region and bed-count band; needs propertyId\"},\"propertyId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"The property to compare, for cohort similar\"},\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"},\"regionId\":{\"type\":\"string\",\"format\":\"uuid\"}},\"additionalProperties\":false}"),
        new(AiToolNames.ExceptionSummary, "Summarise the person's open exceptions (up to a fixed number), as the exceptions list returns them.",
            "{\"type\":\"object\",\"properties\":{\"severity\":{\"type\":\"string\",\"enum\":[\"LOW\",\"MEDIUM\",\"HIGH\",\"CRITICAL\"]}," + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.PageSnapshot, "Read what a page's own dashboard shows, through the same service the page uses: its headline measures with value, target, prior period and status, and its top ranked rows. Only the pages listed can be read, and only with the access the page needs.",
            "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"string\",\"enum\":" + EnumJson(WinstonPageCatalogue.SnapshotKeys) + "},\"widget\":{\"type\":\"string\",\"enum\":" + EnumJson(AiTableWidgets.ReadableKeys) + ",\"description\":\"Optional: read one table of that page (its rows and totals) instead of the headline measures\"}," + ScopeProps + ",\"asOfDate\":{\"type\":\"string\",\"format\":\"date\"}},\"required\":[\"page\"],\"additionalProperties\":false}"),
        new(AiToolNames.GlossaryLookup, "Quote the approved definition, formula, unit and caveat of one metric from the metric registry. Definitions are quoted, never recalled.",
            "{\"type\":\"object\",\"properties\":{\"metric\":{\"type\":\"string\",\"enum\":" + EnumJson(MetricRegistry.All.Select(m => m.Code).ToList()) + "}},\"required\":[\"metric\"],\"additionalProperties\":false}"),
        new(AiToolNames.HowDoI, "Quote the product's own help for a page: what it is for and how to do the usual things on it. A fixed help text, not a search.",
            "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"string\",\"enum\":" + EnumJson(WinstonPageCatalogue.Keys) + "}},\"required\":[\"page\"],\"additionalProperties\":false}"),
        new(AiToolNames.WorkQueue, "List the signed-in person's own open actions (overdue first) and, if asked, their open exceptions, as the work lists return them.",
            "{\"type\":\"object\",\"properties\":{\"kind\":{\"type\":\"string\",\"enum\":[\"all\",\"actions\",\"exceptions\"]}," + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.FindingLookup, "Read one Mycroft finding addressed to the signed-in person: its title, severity, state, the evidence behind it (actual, threshold, as-of, freshness) and how it changed. Only a finding in the person's own audience and scope can be read. Pass the findingId given for the page; never invent one. Comments written by people are not returned.",
            "{\"type\":\"object\",\"properties\":{\"findingId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Public id of the finding\"}},\"required\":[\"findingId\"],\"additionalProperties\":false}"),
        new(AiToolNames.WaitingOn, "What is waiting on the signed-in person, or what they are waiting for from others, as their inbox lists it.",
            "{\"type\":\"object\",\"properties\":{\"side\":{\"type\":\"string\",\"enum\":[\"needs_me\",\"waiting\",\"both\"]}},\"additionalProperties\":false}"),
        new(AiToolNames.CaseCatchUp, "Where the open cases the person can see stand: stage, lead, next date and how many blockers. Causes, notes and conversations written by people are not returned.",
            "{\"type\":\"object\",\"properties\":{" + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.WhoHandles, "Who is primary and backup for each duty at one property, from the responsibility map. Needs a property.",
            "{\"type\":\"object\",\"properties\":{" + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.SavedAnswers, "List the titles of saved answers (how we do things) the person can read, with their review dates. The answers themselves are read on the screen, not here.",
            "{\"type\":\"object\",\"properties\":{" + ScopeProps + "},\"additionalProperties\":false}"),
        new(AiToolNames.DraftNote, "Draft a short note from record counts and titles for the person to copy and send themselves: a handover note for their work at a property, or a status note on a property's open cases. Nothing is sent or saved. Needs a property.",
            "{\"type\":\"object\",\"properties\":{\"kind\":{\"type\":\"string\",\"enum\":[\"handover\",\"status\"]}," + ScopeProps + "},\"additionalProperties\":false}"),
    ];

    private static string EnumJson(IReadOnlyList<string> values) => "[" + string.Join(",", values.Select(v => "\"" + v + "\"")) + "]";

    public IReadOnlyList<AiToolSpec> Specs => All;
    public IReadOnlyList<string> ToolsUsed => used;
    public IReadOnlyList<AiSource> Sources => sources;
    public IReadOnlyList<AiEvidenceTable> Evidence => tables;
    public DateOnly? AsOf => asOf;
    public string? WorstStatus => worst;

    public async Task<AiToolOutput> ExecuteAsync(string name, JsonElement input, AiContext context, CancellationToken ct)
    {
        // A name outside the approved list never runs, whatever the model asks for.
        if (!AiToolNames.Approved.Contains(name)) return Fail($"There is no tool called {name}.");
        used.Add(name);
        var user = await current.LoadAsync(ct);
        var date = DateArg(input, "asOfDate") ?? clock.Today;
        var property = GuidArg(input, "propertyId") ?? context.PropertyId;
        var region = GuidArg(input, "regionId") ?? context.RegionId;
        var output = name switch
        {
            AiToolNames.MetricLookup when StrArg(input, "code") is { } code => await RegistryMetricAsync(user, code, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.MetricLookup when string.Equals(StrArg(input, "metric"), "leased_occupancy_forecast", StringComparison.OrdinalIgnoreCase) => await ForecastAsync(user.Id, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.MetricLookup when FinanceMetrics.Contains((StrArg(input, "metric") ?? "").ToLowerInvariant()) => await FinanceMetricAsync(user.Id, StrArg(input, "metric")!, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.MetricLookup => await MetricAsync(user.Id, StrArg(input, "metric"), date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.VarianceContributors when string.Equals(StrArg(input, "measure"), "noi_vs_budget", StringComparison.OrdinalIgnoreCase) => await NoiBridgeAsync(user.Id, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.VarianceContributors when string.Equals(StrArg(input, "measure"), "leasing_pace_gap", StringComparison.OrdinalIgnoreCase) => await PaceGapAsync(user.Id, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.VarianceContributors => await VarianceAsync(user.Id, IntArg(input, "days") ?? 30, date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.PropertyComparison when string.Equals(StrArg(input, "cohort"), "similar", StringComparison.OrdinalIgnoreCase) => await SimilarAsync(user.Id, property, date, ct),
            AiToolNames.PropertyComparison when string.Equals(StrArg(input, "measure"), "noi_vs_budget", StringComparison.OrdinalIgnoreCase) => await NoiGapByPropertyAsync(user.Id, StrArg(input, "order"), date, new OccupancyFilter(RegionId: region), ct),
            AiToolNames.PropertyComparison => await ComparisonAsync(user.Id, StrArg(input, "order"), date, new OccupancyFilter(RegionId: region), ct),
            AiToolNames.PageSnapshot => await SnapshotAsync(user, StrArg(input, "page"), StrArg(input, "widget"), date, new OccupancyFilter(RegionId: region, PropertyId: property), ct),
            AiToolNames.GlossaryLookup => Glossary(StrArg(input, "metric")),
            AiToolNames.HowDoI => await HowDoIAsync(StrArg(input, "page"), ct),
            AiToolNames.WorkQueue => await WorkQueueAsync(user, StrArg(input, "kind"), property, region, ct),
            AiToolNames.FindingLookup => await FindingAsync(user, GuidArg(input, "findingId"), ct),
            AiToolNames.WaitingOn => await WaitingAsync(user, StrArg(input, "side"), ct),
            AiToolNames.CaseCatchUp => await CasesAsync(user, property, ct),
            AiToolNames.WhoHandles => await WhoAsync(user, property, ct),
            AiToolNames.SavedAnswers => await AnswersAsync(user, property, ct),
            AiToolNames.DraftNote => await DraftAsync(user, StrArg(input, "kind"), property, ct),
            _ => await ExceptionsAsync(user, StrArg(input, "severity"), property, region, ct),
        };
        if (output.Source is { } s) sources.Add(s);
        if (output.Tables is { } t) tables.AddRange(t.Take(EvidenceRows.MaxTables - tables.Count));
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
        var table = EvidenceRows.Table("NOI against budget, by bridge category", $"{span}; effect on NOI in {r.CurrencyCode}, largest first; the categories add up to the total",
            steps.Select(s => EvidenceRows.Known(s.Label, Money(s.NoiImpact), null, s.Section, number: s.NoiImpact)));
        return new AiToolOutput(json, facts, source, Tables: [table]);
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
        var table = EvidenceRows.Table($"{(lowest ? "Furthest below" : "Furthest above")} NOI budget by property", $"{span}; actual NOI less budget NOI in {r.CurrencyCode}",
            ranked.Select(p => EvidenceRows.Known(p.Property.PropertyName, Money(p.NoiVsBudget.Amount!.Value), null, null, p.Property.PropertyId, p.NoiVsBudget.Amount)));
        return new AiToolOutput(json, facts, source, Tables: [table]);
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

    /// <summary>
    /// Leasing pace against the same point last year, split by property, so "where is the gap" has a governed answer. The split is exact (the contributions add up to LEA-012). For the properties that most explain
    /// the gap it adds the funnel stage rates over the default cohort window beside the scope's own, as observations only: the tool never says what caused a gap. Read only.
    /// </summary>
    private async Task<AiToolOutput> PaceGapAsync(long userKey, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.LeasingRead)) return Fail("Your role does not include leasing figures.");
        var year = await leasing.ResolveYearAsync(null, "FALL", date, ct);
        if (year is null) return Fail("No academic year covers that date.");
        var s = await leasing.SummaryAsync(userKey, date, year, "FALL", filter, ct);
        if (filter.PropertyId is not null && s.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        Note(s.AsOf, s.Quality.Status);
        var g = PaceGapCalculator.Calculate(s.Properties.Select(p => p.Row));
        var source = new AiSource("METRIC", "Leasing pace against the same point last year", MetricRegistry.PriorYearPaceDelta, OccupancyRoute, $"as of {s.AsOf:yyyy-MM-dd}");
        if (g.Gap is not { } gap || g.CurrentPace is not { } cur || g.PriorPace is not { } prior) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "No property in scope has a pace snapshot now and one at the matched day last year.", excluded = g.Excluded }, Json),
            ["Leasing pace cannot be compared with last year for this scope: no property has a snapshot both now and at the matched day last year."], null);

        var top = g.Contributors.Take(AiLimits.ListLimit).ToList();
        var facts = new List<string> { $"Leasing pace is {AiFormat.Percent(cur)} against {AiFormat.Percent(prior)} at the same point last year, {AiFormat.Points(gap)}, across {g.Matched} properties with a comparison (net leased beds over target rentable beds; status {s.Quality.Status})." };
        foreach (var c in top.Take(3))
            facts.Add($"{c.PropertyName} contributed {AiFormat.Points(c.Contribution)} ({c.NetLeasedBeds} net leased beds against {c.PriorNetLeasedBeds} last year)."
                + (c.LikeForLike ? "" : $" Its target changed from {(c.PriorTargetBeds?.ToString() ?? "an unknown number")} to {c.TargetBeds} beds, so this comparison is not like for like."));
        if (g.Excluded.Count > 0) facts.Add($"{g.Excluded.Count} properties have no snapshot at the matched day last year (or none now) and are left out of the gap; that is unknown, not zero.");

        var stageRows = new List<object>();
        var stageEvidence = new List<AiEvidenceRow>();
        if (filter.PropertyId is null && top.Count > 0)
        {
            var since = date.AddDays(-LeasingParameters.DefaultCohortDays);
            var scope = await leasing.FunnelAsync(userKey, date, since, date, filter, ct);
            foreach (var c in top.Take(PaceGapParameters.MaxStageProperties))
            {
                var f = await leasing.FunnelAsync(userKey, date, since, date, new OccupancyFilter(PropertyId: c.PropertyId), ct);
                var (l2a, a2l) = (f.Metrics.LeadToApplication.Value, f.Metrics.ApplicationToLease.Value);
                var (sl2a, sa2l) = (scope.Metrics.LeadToApplication.Value, scope.Metrics.ApplicationToLease.Value);
                stageRows.Add(new { propertyId = c.PropertyId, c.PropertyCode, leadToApplication = l2a, applicationToLease = a2l, scopeLeadToApplication = sl2a, scopeApplicationToLease = sa2l });
                string Rate(decimal? v) => v is { } x ? AiFormat.Percent(x) : "no value";
                void Stage(string name, decimal? rate, decimal? scopeRate)
                {
                    var against = $"{Rate(scopeRate)} across the same scope";
                    stageEvidence.Add(rate is { } a && scopeRate is { } b && a < b ? EvidenceRows.Indicated($"{c.PropertyName}: {name}", Rate(rate), against, "Below the scope's rate. A measured relationship, not a cause.", rate)
                        : EvidenceRows.Known($"{c.PropertyName}: {name}", Rate(rate), against, null, c.PropertyId, rate));
                }
                Stage("lead to application", l2a, sl2a);
                Stage("application to lease", a2l, sa2l);
                facts.Add($"{c.PropertyName}: lead to application {Rate(l2a)} and application to lease {Rate(a2l)}, against {Rate(sl2a)} and {Rate(sa2l)} across the same scope (last {LeasingParameters.DefaultCohortDays} days, matured cohorts only).");
            }
        }
        facts.Add("These are measured contributions to the gap and observed stage rates, not causes.");
        var json = JsonSerializer.Serialize(new { asOf = s.AsOf, basis = "TARGET_RENTABLE_BEDS", status = s.Quality.Status.ToString(), currentPace = cur, priorYearPace = prior, gapPoints = gap * 100m, matched = g.Matched, unexplainedPoints = g.Unexplained * 100m,
            contributors = top.Select(c => new { propertyId = c.PropertyId, c.PropertyCode, c.PropertyName, c.NetLeasedBeds, c.PriorNetLeasedBeds, c.BasisBeds, contributionPoints = c.Contribution * 100m, likeForLike = c.LikeForLike }),
            excluded = g.Excluded, stages = stageRows }, Json);
        var evidence = new List<AiEvidenceTable>
        {
            EvidenceRows.Table("Leasing pace gap by property", $"As of {s.AsOf:yyyy-MM-dd}; points of the {AiFormat.Points(gap)} gap against the same point last year, largest first",
                top.Select(c => EvidenceRows.Known(c.PropertyName, AiFormat.Points(c.Contribution), $"{c.NetLeasedBeds} net leased beds against {c.PriorNetLeasedBeds} last year",
                    c.LikeForLike ? null : $"Target changed from {(c.PriorTargetBeds?.ToString() ?? "an unknown number")} to {c.TargetBeds} beds: not like for like.", c.PropertyId, c.Contribution))),
        };
        if (stageEvidence.Count > 0) evidence.Add(EvidenceRows.Table("Funnel stage rates", $"Last {LeasingParameters.DefaultCohortDays} days, matured cohorts only", stageEvidence));
        return new AiToolOutput(json, facts, source, Tables: evidence);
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
        var table = EvidenceRows.Table("What moved leased occupancy", $"{earlier:yyyy-MM-dd} to {date:yyyy-MM-dd}; points of the group's change, largest first",
            v.Contributors.Select(c => EvidenceRows.Known(c.PropertyName, AiFormat.Points(c.PointChange), null, null, c.PropertyId, c.PointChange)));
        return new AiToolOutput(json, facts, new AiSource("METRIC", "Leased occupancy movement", MetricRegistry.LeasedOccupancy, OccupancyRoute, $"{earlier:yyyy-MM-dd} to {date:yyyy-MM-dd}"), Tables: [table]);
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
        var rows = ranked.Select(p => EvidenceRows.Known(p.PropertyName, AiFormat.Percent(p.Metrics.LeasedOccupancy.Value!.Value), $"{(long)(p.Metrics.LeasedOccupancy.Numerator ?? 0)} of {(long)(p.Metrics.LeasedOccupancy.Denominator ?? 0)} rentable beds leased", null, p.PropertyId, p.Metrics.LeasedOccupancy.Value));
        var table = EvidenceRows.Table($"{(lowest ? "Lowest" : "Highest")} leased occupancy by property", $"As of {r.AsOf:yyyy-MM-dd}; leased beds over rentable beds", rows);
        return new AiToolOutput(json, facts, new AiSource("METRIC", "Leased occupancy by property", MetricRegistry.LeasedOccupancy, OccupancyRoute, $"as of {r.AsOf:yyyy-MM-dd}"), Tables: [table]);
    }

    /// <summary>
    /// One property beside the others in its region and rentable-bed band, among the properties the person can see (the cohort rule is <see cref="PeerCohortRules"/>). The property is a public id from the
    /// question's context or the call; the comparison is read as the signed-in person, so a property they cannot see is not found and peers they cannot see are not in the cohort.
    /// </summary>
    private async Task<AiToolOutput> SimilarAsync(long userKey, Guid? property, DateOnly date, CancellationToken ct)
    {
        if (property is null) return Fail("Name a property to compare, or ask from a property page.");
        var r = await occupancy.OccupancyAsync(userKey, date, new OccupancyFilter(), ct);
        Note(r.AsOf, r.Status);
        var input = r.Properties.Select(p => new PeerInput(p.PropertyId, p.PropertyCode, p.PropertyName, p.RegionId, p.RegionName, (int?)p.Metrics.LeasedOccupancy.Denominator, (int?)p.Metrics.LeasedOccupancy.Numerator)).ToList();
        var c = PeerCohortRules.Compare(input, property.Value);
        var source = new AiSource("METRIC", "Leased occupancy compared with similar properties", MetricRegistry.LeasedOccupancy, OccupancyRoute, $"as of {r.AsOf:yyyy-MM-dd}");
        if (c.Status == PeerCohortStatus.NoSubject) return Fail("That property was not found in your scope.");
        if (c.Status == PeerCohortStatus.NoValue) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "The property has no occupancy snapshot on or before this date." }, Json),
            [$"{c.SubjectName} has no occupancy snapshot on or before {r.AsOf:yyyy-MM-dd}, so it cannot be compared; that is unknown, not zero."], null);
        var basis = $"Same region ({c.RegionName}) and {c.BandLabel}, among the properties you can see";
        if (c.Status == PeerCohortStatus.TooFew) return new AiToolOutput(JsonSerializer.Serialize(new { available = false, reason = "Too few similar properties with a value.", cohort = basis, peers = c.Peers.Count }, Json),
            [$"{c.SubjectName} has fewer than {PeerCohortParameters.MinPeers} similar properties you can see ({basis.ToLowerInvariant()}), so no comparison is made."], null);

        var facts = new List<string>
        {
            $"{c.SubjectName} is at {AiFormat.Percent(c.Subject!.Rate)} leased; the {c.Peers.Count} similar properties ({basis.ToLowerInvariant()}) are at {AiFormat.Percent(c.PeerRate!.Value)} together, so it is {AiFormat.Points(c.Gap!.Value)} against them (as of {r.AsOf:yyyy-MM-dd}).",
            $"It ranks {c.Rank} of {c.Size} by leased occupancy in that group.",
            "Similar means the same region and rentable-bed band only. It says nothing about why two properties differ.",
        };
        if (c.PeersWithoutValue > 0) facts.Add($"{c.PeersWithoutValue} similar properties have no snapshot and are left out; that is unknown, not zero.");
        var members = new[] { c.Subject! }.Concat(c.Peers).OrderByDescending(m => m.Rate).ThenBy(m => m.Code, StringComparer.Ordinal).ToList();
        var table = EvidenceRows.Table("Leased occupancy against similar properties", $"{basis}; as of {r.AsOf:yyyy-MM-dd}",
            members.Select(m => EvidenceRows.Known(m.PropertyId == property ? m.Name + " (this property)" : m.Name, AiFormat.Percent(m.Rate), $"{m.LeasedBeds} of {m.RentableBeds} rentable beds leased", null, m.PropertyId, m.Rate)));
        var json = JsonSerializer.Serialize(new { asOf = r.AsOf, status = r.Status.ToString(), cohort = new { region = c.RegionName, band = c.BandLabel, peers = c.Peers.Count, c.PeersWithoutValue },
            subject = new { propertyId = c.Subject!.PropertyId, c.Subject.Name, leasedOccupancy = c.Subject.Rate, c.Subject.LeasedBeds, c.Subject.RentableBeds },
            peerLeasedOccupancy = c.PeerRate, gapPoints = c.Gap * 100m, rank = c.Rank, size = c.Size,
            peers = c.Peers.Select(m => new { propertyId = m.PropertyId, m.Name, leasedOccupancy = m.Rate, m.LeasedBeds, m.RentableBeds }) }, Json);
        return new AiToolOutput(json, facts, source, Tables: [table]);
    }

    private async Task<AiToolOutput> ExceptionsAsync(UserRecord user, string? severity, Guid? property, Guid? region, CancellationToken ct)
    {
        var level = severity?.ToUpperInvariant();
        if (level is not null && !Lifecycle.Levels.Contains(level)) return Fail("severity must be LOW, MEDIUM, HIGH or CRITICAL.");
        var page = await actions.ListExceptionsAsync(user, new ExceptionFilter(region, property, Lifecycle.Open, level), null, AiLimits.ListLimit, ct);
        var items = page.Items;
        var today = clock.Today;
        Note(today, MetricStatus.Current);
        if (items.Count == 0) return new AiToolOutput(JsonSerializer.Serialize(new { count = 0 }, Json), ["There are no open exceptions in your scope."],
            new AiSource("EXCEPTION", "Open exceptions", null, ExceptionRoute, $"as of {today:yyyy-MM-dd}"));

        var facts = new List<string> { $"There are {items.Count} open exceptions shown (up to {AiLimits.ListLimit}):" };
        facts.AddRange(items.Take(5).Select(e => $"{e.SeverityCode}: {e.Title}{(e.PropertyName is null ? "" : $" at {e.PropertyName}")}."));
        var json = JsonSerializer.Serialize(new { count = items.Count, exceptions = items.Select(e => new { exceptionId = e.ExceptionId, e.SeverityCode, e.StatusCode, e.Title, e.PropertyName, e.MetricCode, e.EstimatedExposure, e.CurrencyCode }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("EXCEPTION", "Open exceptions", null, ExceptionRoute, $"as of {today:yyyy-MM-dd}", items[0].ExceptionId));
    }


    // ---- Guidance reads (Winston everywhere, X1): the page itself, a definition, the product's help, the person's own queue ----

    /// <summary>The pages <c>page_snapshot</c> reads: the route the answer points at and every permission the page's own endpoint requires.</summary>
    private static readonly Dictionary<string, (string Route, string[] Permissions)> SnapshotPages = new()
    {
        ["performance"] = ("/performance", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["finance"] = ("/finance", [PermissionCodes.FinanceRead]),
        ["facilities"] = ("/facilities", [PermissionCodes.OperationsRead]),
        ["marketing"] = ("/marketing", [PermissionCodes.LeasingRead]),
        ["procurement"] = ("/procurement", [PermissionCodes.FinanceRead]),
        ["asset"] = ("/asset", [PermissionCodes.FinanceRead]),
        ["development"] = ("/development", [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead]),
        ["partnerships"] = ("/partnerships", [PermissionCodes.PartnerRead]),
    };

    /// <summary>Which snapshot pages can carry a registry metric, by its domain. A domain with no entry (investor, legal, enterprise, forecast) is not readable here and the answer says where to look.</summary>
    private static readonly Dictionary<string, string[]> DomainPages = new(StringComparer.Ordinal)
    {
        ["OCCUPANCY"] = ["performance"], ["LEASING"] = ["performance"], ["RENEWALS"] = ["performance"], ["REVENUE"] = ["performance", "finance"],
        ["FINANCE"] = ["finance"], ["FACILITIES"] = ["facilities"], ["MARKETING"] = ["marketing"], ["EXPENSES"] = ["procurement"],
        ["ASSET"] = ["asset"], ["DEVELOPMENT"] = ["development"], ["PARTNERSHIP"] = ["partnerships"],
    };

    /// <summary>The dashboard behind a page key, read through the service the page itself uses. Null when the person lacks the page's access or the page cannot be built for this date.</summary>
    private async Task<(DashboardResult? Result, string? Problem)> LoadSnapshotAsync(UserRecord user, string page, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        var info = SnapshotPages[page];
        var permissions = await access.PermissionsAsync(ct);
        if (!info.Permissions.All(permissions.Contains)) return (null, "Your role does not include that page's figures.");
        var scope = new ScopeContext(RegionIds: filter.RegionId is { } r ? [r] : null, PropertyIds: filter.PropertyId is { } p ? [p] : null);
        switch (page)
        {
            case "performance":
                var year = await leasing.ResolveYearAsync(null, "FALL", date, ct);
                if (year is null) return (null, "There is no academic year for that date.");
                var request = new DashboardRequest(date, year, "FALL", filter, (date.AddDays(-LeasingParameters.DefaultCohortDays), date), scope);
                return (filter.PropertyId is not null ? await dashboards.PropertyAsync(user.Id, request, ct) : await dashboards.LeasingAsync(user.Id, request, ct), null);
            case "finance":
                return (await financeDashboard.FinanceAsync(user.Id, date, finance.ResolvePeriod(date, null, null), filter, scope, ct), null);
            case "facilities":
                var fp = facilities.ResolvePeriod(date, null, null);
                return (await facilitiesDashboard.FacilitiesAsync(user.Id, date, fp.From, fp.To, filter, scope, ct), null);
            case "marketing":
                var mp = marketing.ResolvePeriod(date, null, null);
                return (await facilitiesDashboard.MarketingAsync(user.Id, date, mp.From, mp.To, filter, scope, ct), null);
            case "procurement":
                var pp = expenses.ResolvePeriod(date, null, null);
                return (await procurementDashboard.ProcurementAsync(user.Id, date, pp.From, pp.To, filter, scope, ct), null);
            case "asset":
                return (await assetDashboard.AssetAsync(user.Id, date, finance.ResolvePeriod(date, null, null), filter, scope, ct), null);
            case "development":
                return (await developmentDashboard.DevelopmentAsync(user.Id, date, filter, scope, ct), null);
            default:
                var tp = partnerships.ResolvePeriod(date, null, null);
                return (await partnershipDashboard.PartnershipsAsync(user.Id, date, tp.From, tp.To, filter, scope, ct), null);
        }
    }

    /// <summary>What a page's dashboard shows, read through the service the page itself uses, so the two cannot disagree. Needs the page's own permissions; a property outside the person's scope is not found.</summary>
    private async Task<AiToolOutput> SnapshotAsync(UserRecord user, string? page, string? widget, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (page is null || !SnapshotPages.TryGetValue(page, out var info)) return Fail("page must be one of " + string.Join(", ", SnapshotPages.Keys) + ".");
        var (result, problem) = await LoadSnapshotAsync(user, page, date, filter, ct);
        if (result is null) return Fail(problem ?? "That page could not be read.");
        if (filter.PropertyId is not null && result.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
        Note(date, result.Quality.Status);
        var data = result.Data;
        if (widget is not null) return TableSnapshot(page, widget, info.Route, date, result);
        var kpis = data.Kpis.Take(AiLimits.ListLimit).ToList();
        var facts = new List<string> { $"{data.Title} as of {date:yyyy-MM-dd} (status {result.Quality.Status.ToString().ToUpperInvariant()}):" };
        facts.AddRange(kpis.Select(k => KpiFact(k.Metric, k.Title)));
        var rankings = data.Widgets.Where(w => w.WidgetType == "RANKING" && w.Items is { Count: > 0 }).Take(2).ToList();
        foreach (var w in rankings)
            facts.Add($"{w.Title}: " + string.Join("; ", w.Items!.Take(3).Select(i => $"{Item(i, "label")} {Item(i, "value")}".Trim())) + ".");
        var json = JsonSerializer.Serialize(new
        {
            page, title = data.Title, asOf = date, status = result.Quality.Status.ToString(), warnings = result.Quality.Warnings,
            measures = kpis.Select(k => new { k.Key, k.Title, metricCode = k.Metric.Code, unit = k.Metric.Unit, value = k.Metric.Value, target = k.Metric.TargetValue, prior = k.Metric.PriorValue, variance = k.Metric.Variance,
                trend = k.Metric.Trend, favorability = k.Metric.Favorability, certification = k.Metric.CertificationStatus, unavailableReason = k.Metric.UnavailableReason }),
            rankings = rankings.Select(w => new { w.Title, rows = w.Items!.Take(5).Select(i => new { label = Item(i, "label"), value = Item(i, "value"), unit = Item(i, "unit") }) }),
        }, Json);
        return new AiToolOutput(json, facts, new AiSource("DASHBOARD", data.Title, null, info.Route, $"as of {date:yyyy-MM-dd}"));
    }

    /// <summary>
    /// One table of a page, as the page's own service built it for this person: column labels, the first rows and the server's totals. Totals are the server's and only for additive columns; a blank is
    /// reported as no value, never zero. The browser's sort, filter and hidden columns are not applied, so the answer is about the whole table.
    /// </summary>
    private AiToolOutput TableSnapshot(string page, string widget, string route, DateOnly date, DashboardResult result)
    {
        if (!AiTableWidgets.ByPage.TryGetValue(page, out var keys) || !keys.Contains(widget)) return Fail("widget must be one of the tables on that page: " + string.Join(", ", AiTableWidgets.ByPage.GetValueOrDefault(page) ?? []) + ".");
        var table = result.Data.Widgets.FirstOrDefault(w => w.Key == widget)?.Table;
        if (table is null) return Fail("That table is not on the page for this scope.");
        var shown = table.Rows.Take(AiLimits.ListLimit).ToList();
        var cols = table.Columns.Take(8).ToList();
        string Cell(IReadOnlyDictionary<string, object?> row, string key) => row.TryGetValue(key, out var v) && v is not null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "" : "no value";
        var facts = new List<string> { $"{table.Title} as of {date:yyyy-MM-dd}: {table.TotalRows ?? table.Rows.Count:N0} rows" + (shown.Count < table.Rows.Count ? $", the first {shown.Count} read." : ".") };
        facts.AddRange(shown.Take(5).Select(r => string.Join(", ", cols.Select(c => $"{c.Label} {Cell(r, c.Key)}")) + "."));
        if (table.Totals is { } totals)
            facts.Add("Totals: " + string.Join("; ", cols.Where(c => c.Aggregation == "SUM").Select(c => $"{c.Label} {(totals.TryGetValue(c.Key, out var t) && t is not null ? Convert.ToString(t, System.Globalization.CultureInfo.InvariantCulture) : "no value")}")) + ".");
        var json = JsonSerializer.Serialize(new
        {
            page, widget, title = table.Title, asOf = date, status = result.Quality.Status.ToString(), warnings = result.Quality.Warnings, totalRows = table.TotalRows ?? table.Rows.Count,
            columns = cols.Select(c => new { c.Key, c.Label, c.DataType, c.Aggregation, c.MetricCode }),
            rows = shown.Select(r => cols.ToDictionary(c => c.Key, c => r.TryGetValue(c.Key, out var v) ? v : null)),
            totals = table.Totals,
        }, Json);
        return new AiToolOutput(json, facts, new AiSource("DASHBOARD", table.Title, null, route, $"as of {date:yyyy-MM-dd}"));
    }

    /// <summary>
    /// Any registry metric (the widened <c>metric_lookup</c>): the registry says which domain it belongs to, a fixed table says which page shows that domain, and the value is the card the page
    /// itself draws for that code, so the answer and the page cannot disagree. A metric the person's access or the page's cards do not reach says so instead of guessing.
    /// </summary>
    private async Task<AiToolOutput> RegistryMetricAsync(UserRecord user, string code, DateOnly date, OccupancyFilter filter, CancellationToken ct)
    {
        if (!MetricRegistry.TryGet(code, out var def) || def is null) return Fail("code must be a registry code such as OCC-004.");
        if (!DomainPages.TryGetValue(def.DomainCode, out var pages))
            return Fail($"{def.Name} ({def.Code}) is not read through Winston; open its own page to see it. Its definition is in the glossary.");
        string? last = null;
        foreach (var page in pages)
        {
            var (result, problem) = await LoadSnapshotAsync(user, page, date, filter, ct);
            if (result is null) { last = problem; continue; }
            if (filter.PropertyId is not null && result.PropertiesInScope == 0) return Fail("That property was not found in your scope.");
            var card = result.Data.Kpis.FirstOrDefault(k => string.Equals(k.Metric.Code, code, StringComparison.Ordinal));
            if (card is null) continue;
            Note(date, result.Quality.Status);
            var m = card.Metric;
            var json = JsonSerializer.Serialize(new { metricCode = m.Code, label = card.Title, unit = m.Unit, value = m.Value, numerator = m.Numerator, denominator = m.Denominator, target = m.TargetValue, prior = m.PriorValue,
                variance = m.Variance, trend = m.Trend, certification = m.CertificationStatus, unavailableReason = m.UnavailableReason, asOf = date, status = result.Quality.Status.ToString(), warnings = result.Quality.Warnings }, Json);
            return new AiToolOutput(json, [KpiFact(m, card.Title), $"Status {result.Quality.Status.ToString().ToUpperInvariant()} as of {date:yyyy-MM-dd}."],
                new AiSource("METRIC", card.Title, m.Code, SnapshotPages[page].Route, $"as of {date:yyyy-MM-dd}"));
        }
        return Fail(last ?? $"{def.Name} ({def.Code}) is not shown as a card on a page you can read for this scope. Its definition is in the glossary.");
    }

    private static string Item(IReadOnlyDictionary<string, object?> row, string key) => row.TryGetValue(key, out var v) && v is not null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "" : "";

    private static string KpiFact(KpiMetric m, string title)
    {
        if (m.Value is not { } v) return $"{title} has no value ({m.UnavailableReason ?? "unavailable"}); it is not zero.";
        var shown = m.Unit switch
        {
            "PERCENT" => AiFormat.Percent(v),
            "PERCENT_POINTS" => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " points",
            "DAYS" => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " days",
            "HOURS" => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " hours",
            "RATIO" => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x",
            "SCORE" => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
            _ => AiFormat.Count(v),
        };
        var text = $"{title} is {shown}";
        if (m.TargetValue is { } t) text += $" (target {(m.Unit == "PERCENT" ? AiFormat.Percent(t) : AiFormat.Count(t))})";
        return text + (m.CertificationStatus is "ILLUSTRATIVE" ? "; not yet certified." : ".");
    }

    private static AiToolOutput Glossary(string? code)
    {
        if (code is null || !MetricRegistry.TryGet(code, out var m) || m is null) return Fail("metric must be a registry code such as OCC-004.");
        var facts = new List<string> { $"{m.Name} ({m.Code}): {m.Definition}", $"Formula: {m.Formula}. Aggregated as {m.AggregationRule.Replace('_', ' ').ToLowerInvariant()}.", $"If the denominator is zero: {m.ZeroDenominatorBehavior}" };
        var json = JsonSerializer.Serialize(new { metricCode = m.Code, name = m.Name, domain = m.DomainCode, definition = m.Definition, formula = m.Formula, unit = m.UnitCode, aggregation = m.AggregationRule,
            dateBasis = m.DateBasis, zeroDenominator = m.ZeroDenominatorBehavior, certification = m.CertificationStatusCode, version = m.Version }, Json);
        return new AiToolOutput(json, facts, new AiSource("DEFINITION", m.Name, m.Code, "/me/glossary", $"definition v{m.Version}"));
    }

    private async Task<AiToolOutput> HowDoIAsync(string? page, CancellationToken ct)
    {
        if (page is null || !WinstonPageCatalogue.TryGet(page, out var entry) || entry is null) return Fail("page must be one of the pages Winston knows.");
        var permissions = await access.PermissionsAsync(ct);
        if (!entry.Permissions.All(permissions.Contains)) return Fail("Your role does not include that page.");
        Note(clock.Today, MetricStatus.Current);
        var route = entry.Route.Contains(':') ? "/" + entry.Route.Split('/', StringSplitOptions.RemoveEmptyEntries)[0] : entry.Route;
        var json = JsonSerializer.Serialize(new { page = entry.Key, title = entry.Title, help = entry.Guide }, Json);
        return new AiToolOutput(json, entry.Guide.Select(g => $"{entry.Title}: {g}").ToList(), new AiSource("HELP", $"{entry.Title} help", null, route, "product help"));
    }

    /// <summary>The person's own open work: actions assigned to them, overdue first, and optionally their open exceptions. Scope is applied by the action service.</summary>
    private async Task<AiToolOutput> WorkQueueAsync(UserRecord user, string? kind, Guid? property, Guid? region, CancellationToken ct)
    {
        var want = (kind ?? "all").ToLowerInvariant();
        if (want is not ("all" or "actions" or "exceptions")) return Fail("kind must be all, actions or exceptions.");
        var today = clock.Today;
        Note(today, MetricStatus.Current);
        var facts = new List<string>();
        object? actionJson = null, exceptionJson = null;
        if (want is "all" or "actions")
        {
            var page = await actions.ListActionsAsync(user, new ActionFilter(property, null, null, AssignedToMe: true), null, 100, ct);
            var live = page.Items.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).OrderByDescending(a => a.IsOverdue).ThenBy(a => a.DueDate ?? DateOnly.MaxValue).ToList();
            var overdue = live.Count(a => a.IsOverdue);
            facts.Add(live.Count == 0 ? "You have no open actions assigned to you." : $"You have {live.Count} open actions assigned to you, {overdue} overdue.");
            facts.AddRange(live.Take(3).Select(a => $"{(a.IsOverdue ? "Overdue: " : "")}{a.Title}{(a.DueDate is { } d ? $", due {d:yyyy-MM-dd}" : "")}{(a.PropertyName is null ? "" : $" at {a.PropertyName}")}."));
            actionJson = new { open = live.Count, overdue, items = live.Take(AiLimits.ListLimit).Select(a => new { actionId = a.ActionId, a.Title, a.PriorityCode, a.StatusCode, a.DueDate, a.IsOverdue, a.PropertyName }) };
        }
        if (want is "all" or "exceptions")
        {
            var page = await actions.ListExceptionsAsync(user, new ExceptionFilter(region, property, Lifecycle.Open, null), null, AiLimits.ListLimit, ct);
            facts.Add(page.Items.Count == 0 ? "There are no open exceptions in your scope." : $"There are {page.Items.Count} open exceptions shown (up to {AiLimits.ListLimit}).");
            facts.AddRange(page.Items.Take(3).Select(e => $"{e.SeverityCode}: {e.Title}{(e.PropertyName is null ? "" : $" at {e.PropertyName}")}."));
            exceptionJson = new { count = page.Items.Count, items = page.Items.Select(e => new { exceptionId = e.ExceptionId, e.SeverityCode, e.Title, e.PropertyName, e.EstimatedExposure, e.CurrencyCode }) };
        }
        var json = JsonSerializer.Serialize(new { actions = actionJson, exceptions = exceptionJson }, Json);
        return new AiToolOutput(json, facts, new AiSource("WORK", "Your work queue", null, "/work", $"as of {today:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> WaitingAsync(UserRecord user, string? side, CancellationToken ct)
    {
        var want = (side ?? "both").ToLowerInvariant();
        if (want is not ("needs_me" or "waiting" or "both")) return Fail("side must be needs_me, waiting or both.");
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.PortfolioRead)) return Fail("Your role does not include the work inbox.");
        var data = await inbox.InboxAsync(user, ct);
        Note(clock.Today, MetricStatus.Current);
        var facts = new List<string>();
        object Rows(IReadOnlyList<InboxRow> rows) => rows.Take(AiLimits.ListLimit).Select(r => new { r.Title, r.Place, r.DueDate, r.WithName, r.Reason, r.Route });
        if (want is "needs_me" or "both")
        {
            facts.Add(data.NeedsMe.Count == 0 ? "Nothing is waiting on you." : $"{data.NeedsMe.Count} items are waiting on you.");
            facts.AddRange(data.NeedsMe.Take(3).Select(r => $"{r.Title}{(r.Place is null ? "" : $" at {r.Place}")}{(r.DueDate is { } d ? $", due {d:yyyy-MM-dd}" : "")}."));
        }
        if (want is "waiting" or "both")
        {
            facts.Add(data.Waiting.Count == 0 ? "You are not waiting on anyone." : $"You are waiting on others for {data.Waiting.Count} items.");
            facts.AddRange(data.Waiting.Take(3).Select(r => $"{r.Title}{(r.WithName is null ? "" : $", with {r.WithName}")}."));
        }
        var json = JsonSerializer.Serialize(new
        {
            needsMe = want == "waiting" ? null : Rows(data.NeedsMe), needsMeCount = data.NeedsMe.Count,
            waiting = want == "needs_me" ? null : Rows(data.Waiting), waitingCount = data.Waiting.Count,
        }, Json);
        return new AiToolOutput(json, facts, new AiSource("WORK", "Your inbox", null, "/work", $"as of {clock.Today:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> CasesAsync(UserRecord user, Guid? property, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.PortfolioRead)) return Fail("Your role does not include cases.");
        var rows = (await cases.ListAsync(user, false, property, null, null, ct)).OrderByDescending(c => c.Lead || c.OfferedToMe).ToList();
        Note(clock.Today, MetricStatus.Current);
        var facts = new List<string> { rows.Count == 0 ? "There are no open cases in your scope." : $"There are {rows.Count} open cases in your scope, {rows.Count(c => c.Lead)} led by you." };
        // Titles, stages, names and dates only: what people wrote about a case stays on its screen.
        facts.AddRange(rows.Take(3).Select(c => $"{c.Title} at {c.PropertyName}: {c.Stage.ToLowerInvariant()}, led by {c.LeadName}{(c.NextDate is { } d ? $", next date {d:yyyy-MM-dd}" : "")}{(c.OpenBlockers > 0 ? $", {c.OpenBlockers} blockers" : "")}."));
        var json = JsonSerializer.Serialize(new { count = rows.Count, items = rows.Take(AiLimits.ListLimit).Select(c => new { c.CaseId, c.Title, c.PropertyName, c.Stage, c.LeadName, c.NextDate, c.OpenBlockers, c.Lead }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("CASES", "Open cases", null, "/work?tab=cases", $"as of {clock.Today:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> WhoAsync(UserRecord user, Guid? property, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.PortfolioRead)) return Fail("Your role does not include the responsibility map.");
        if (property is not { } id) return Fail("Choose a property first, then ask who handles it.");
        IReadOnlyList<DutyWho> who;
        try { who = await responsibility.WhoAsync(user, id, ct); }
        catch (ApiException e) when (e.Status == StatusCodes.Status404NotFound) { return Fail("That property was not found in your scope."); }
        Note(clock.Today, MetricStatus.Current);
        var named = who.Where(w => w.Primary is not null).ToList();
        var facts = new List<string> { named.Count == 0 ? "Nobody is named for any duty there." : $"{named.Count} of {who.Count} duties have someone named there." };
        facts.AddRange(named.Take(AiLimits.ListLimit).Select(w => $"{w.Label}: {w.Primary!.DisplayName}{(w.Backup is null ? ", no backup" : $", backup {w.Backup.DisplayName}")}."));
        var json = JsonSerializer.Serialize(new { duties = who.Select(w => new { w.Label, primary = w.Primary?.DisplayName, backup = w.Backup?.DisplayName }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("RESPONSIBILITY", "Who handles what", null, "/me/responsibilities", $"as of {clock.Today:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> AnswersAsync(UserRecord user, Guid? property, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        if (!have.Contains(PermissionCodes.PortfolioRead)) return Fail("Your role does not include saved answers.");
        var notes = (await knowledge.ListAsync(user, have, property, null, null, null, ct)).Notes.Where(n => !n.Retired).ToList();
        Note(clock.Today, MetricStatus.Current);
        var facts = new List<string> { notes.Count == 0 ? "There are no saved answers you can read." : $"There are {notes.Count} saved answers you can read; the newest are listed." };
        facts.AddRange(notes.Take(3).Select(n => $"{n.Title}{(n.PropertyName is null ? "" : $" ({n.PropertyName})")}{(n.ReviewDue ? ", due for review" : "")}."));
        var json = JsonSerializer.Serialize(new { count = notes.Count, items = notes.Take(AiLimits.ListLimit).Select(n => new { n.Id, n.Title, n.PropertyName, n.ReviewDate, n.ReviewDue }) }, Json);
        return new AiToolOutput(json, facts, new AiSource("KNOWLEDGE", "Saved answers", null, "/work/answers", $"as of {clock.Today:yyyy-MM-dd}"));
    }

    private async Task<AiToolOutput> DraftAsync(UserRecord user, string? kind, Guid? property, CancellationToken ct)
    {
        var want = (kind ?? "status").ToLowerInvariant();
        if (want is not ("handover" or "status")) return Fail("kind must be handover or status.");
        var have = await access.PermissionsAsync(ct);
        if (!have.Contains(PermissionCodes.ActionsWrite)) return Fail("Your role does not include drafting notes.");
        if (property is not { } id) return Fail("Choose a property first, then ask for a draft.");
        var lines = new List<string>();
        string route;
        if (want == "handover")
        {
            IReadOnlyList<HandoverItem> items;
            try { items = await handovers.PreviewAsync(user, have, id, null, null, ct); }
            catch (ApiException e) when (e.Status == StatusCodes.Status404NotFound) { return Fail("That property was not found in your scope."); }
            foreach (var group in items.GroupBy(i => i.Kind))
                lines.Add($"{group.Count()} {group.Key.ToLowerInvariant()}{(group.Count() == 1 ? "" : "s")}: {string.Join("; ", group.Take(3).Select(i => i.Label))}.");
            route = "/work/handovers";
        }
        else
        {
            var rows = await cases.ListAsync(user, false, id, null, null, ct);
            lines.AddRange(rows.Take(AiLimits.ListLimit).Select(c => $"{c.Title}: {c.Stage.ToLowerInvariant()}{(c.NextDate is { } d ? $", next date {d:yyyy-MM-dd}" : "")}{(c.OpenBlockers > 0 ? $", waiting on {c.OpenBlockers}" : "")}."));
            route = "/work?tab=cases";
        }
        Note(clock.Today, MetricStatus.Current);
        var draft = lines.Count == 0 ? "There is nothing open to put in a note." : $"{(want == "handover" ? "Handing over" : "Where things stand")} on {clock.Today:yyyy-MM-dd}. {string.Join(" ", lines)}";
        var facts = new List<string> { "A draft to copy and change. Nothing has been sent or saved.", draft };
        return new AiToolOutput(JsonSerializer.Serialize(new { draft, sent = false }, Json), facts, new AiSource("WORK", want == "handover" ? "Handover" : "Open cases", null, route, $"as of {clock.Today:yyyy-MM-dd}"));
    }

    /// <summary>
    /// One Mycroft finding, through the same service the finding screen uses, so the audience, the scope and the evaluator's permission are all checked as the signed-in person. Only the finding's own
    /// facts go back: the people's comments and the colleague list are never put in front of a model.
    /// </summary>
    private async Task<AiToolOutput> FindingAsync(UserRecord user, Guid? findingId, CancellationToken ct)
    {
        if (findingId is null) return Fail("findingId must be the public id of a finding addressed to you.");
        MycroftFindingDetail d;
        try { d = await findings.DetailAsync(user, await access.PermissionsAsync(ct), findingId.Value, ct); }
        catch (ApiException e) when (e.Status == StatusCodes.Status404NotFound) { return Fail("That finding was not found in your scope."); }
        var f = d.Finding;
        Note(DateOnly.FromDateTime(f.LastEvaluatedAtUtc), f.State == "QUALIFIED" ? MetricStatus.Partial : MetricStatus.Current);
        var facts = new List<string> { $"{f.Title} ({f.Severity.ToLowerInvariant()}, {f.State.Replace('_', ' ').ToLowerInvariant()}). {f.Summary}" };
        if (f.QualifiedReason is { } why) facts.Add($"It is qualified: {why}.");
        facts.AddRange(d.Evidence.Take(3).Select(e => $"{e.Label}: {(e.Actual is { } a ? a.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "no value")} {e.Unit}{(e.Threshold is { } t ? $" against a threshold of {t.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}" : "")}, as of {e.AsOfUtc:yyyy-MM-dd HH:mm} UTC{(e.Limitation is { } l ? $" ({l})" : "")}."));
        var json = JsonSerializer.Serialize(new
        {
            findingId = f.Id, rule = f.RuleCode, title = f.Title, summary = f.Summary, severity = f.Severity, state = f.State, qualifiedReason = f.QualifiedReason, property = f.PropertyName, propertyCode = f.PropertyCode,
            openedAtUtc = f.OpenedAtUtc, lastEvaluatedAtUtc = f.LastEvaluatedAtUtc, occurrences = f.OccurrenceCount,
            evidence = d.Evidence.Take(AiLimits.ListLimit).Select(e => new { e.Label, e.MetricCode, e.Actual, e.Threshold, e.Baseline, e.Numerator, e.Denominator, e.Unit, e.Period, asOfUtc = e.AsOfUtc, e.Freshness, e.Completeness, e.Limitation }),
            history = d.History.Take(AiLimits.ListLimit).Select(h => new { h.FromState, h.ToState, h.Severity, h.Reason, atUtc = h.OccurredAtUtc }),
        }, Json);
        return new AiToolOutput(json, facts, new AiSource("FINDING", f.Title, null, $"/findings/{f.Id}", $"as of {f.LastEvaluatedAtUtc:yyyy-MM-dd}", f.Id));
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
