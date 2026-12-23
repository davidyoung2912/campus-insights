using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>How a dimension's members are identified: a public id, a code, or a calendar period.</summary>
public enum DimensionKind { Id, Code, Time }

/// <summary>
/// One field a result can be broken down or filtered by. <see cref="KeySql"/> and <see cref="LabelSql"/> are hand-written fragments over the dataset's columns
/// (alias <c>v</c>; <c>{date}</c> is the chosen date column). They are the only SQL a request can select, and it selects them by <see cref="Code"/>.
/// </summary>
public sealed record DimensionDef(string Code, string Label, string Group, DimensionKind Kind, string KeySql, string LabelSql, string[] Synonyms, string? Parent = null, string? Column = null);

/// <summary>
/// One figure. A count or amount is the sum <see cref="Part"/>; a ratio is that sum over the sum <see cref="Over"/>, computed once in C# at every level.
/// <see cref="MetricCode"/> names the certified metric it agrees with on the same scope and dates, where there is one. <see cref="Permission"/> is a further
/// permission the figure needs beside its dataset's: money by vendor is a financial figure here as it is on the procurement pages.
/// </summary>
public sealed record MeasureDef(string Code, string Label, string Unit, string Better, string Part, string? Over, string? MetricCode, string Formula, string[] Synonyms, string? Permission = null)
{
    public bool AddsUp => Over is null;
}

/// <summary>A dataset: one scoped SQL function, the permission it needs, its dimensions, its summed parts and its measures.</summary>
public sealed record DatasetDef(string Code, string Label, string Description, string Permission, string FromSql,
    IReadOnlyDictionary<string, string> DateColumns, string DefaultBasis,
    IReadOnlyList<DimensionDef> Dimensions, IReadOnlyDictionary<string, string> Parts, IReadOnlyList<MeasureDef> Measures, string? CurrencyColumn = null)
{
    public DimensionDef? Dimension(string code) => Dimensions.FirstOrDefault(d => d.Code == code);
    public MeasureDef? Measure(string code) => Measures.FirstOrDefault(m => m.Code == code);
}

/// <summary>The catalogue of what DataScope can explore. Change the registry version when a definition changes meaning.</summary>
public static class DataScopeRegistry
{
    public const string Version = "1.0";
    public const string Unassigned = "none";
    public const string Count = "COUNT";
    public const string Currency = "CURRENCY";
    public const string Days = "DAYS";
    public const string Percent = "PERCENT";

    private const string Place = "WHERE";
    private const string When = "WHEN";
    private const string What = "WHAT";
    private const string Who = "WHO";

    private static DimensionDef Id(string code, string label, string group, string id, string name, string[] synonyms, string? parent = null) =>
        new(code, label, group, DimensionKind.Id, $"ISNULL(LOWER(CONVERT(NVARCHAR(36), v.{id})), N'{Unassigned}')", $"ISNULL(v.{name}, N'Unassigned')", synonyms, parent, id);

    private static DimensionDef Coded(string code, string label, string column, string[] synonyms) =>
        new(code, label, What, DimensionKind.Code, $"v.{column}", $"v.{column}", synonyms, null, column);

    private static DimensionDef Time(string code, string label, string sql, string[] synonyms, string? parent = null) =>
        new(code, label, When, DimensionKind.Time, sql, sql, synonyms, parent);

    public static readonly DatasetDef Work = new(
        "WORK", "Maintenance work", "Work orders: how many, what they cost and how long they took.", PermissionCodes.OperationsRead,
        "sem.fnDsWork(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["OPENED"] = "OpenedDate", ["COMPLETED"] = "CompletedDate" }, "OPENED",
        [
            Id("REGION", "Region", Place, "RegionId", "RegionName", ["regions"]),
            Id("MARKET", "Market", Place, "MarketId", "MarketName", ["markets", "city"], "REGION"),
            Id("CAMPUS", "Campus", Place, "CampusId", "CampusName", ["campuses", "university"], "MARKET"),
            Id("PROPERTY", "Property", Place, "PropertyId", "PropertyName", ["properties", "community"], "CAMPUS"),
            Coded("PROPERTY_TYPE", "Property type", "PropertyTypeCode", ["type of property"]),
            Time("YEAR", "Year", "CONVERT(CHAR(4), v.{date}, 126)", ["years", "annual"]),
            Time("QUARTER", "Quarter", "CONCAT(YEAR(v.{date}), N'-Q', DATEPART(QUARTER, v.{date}))", ["quarters", "quarterly"], "YEAR"),
            Time("MONTH", "Month", "CONVERT(CHAR(7), v.{date}, 126)", ["months", "monthly"], "QUARTER"),
            Coded("CATEGORY", "Category", "CategoryCode", ["trade", "type of work"]),
            Coded("PRIORITY", "Priority", "PriorityCode", ["urgency"]),
            Coded("STATUS", "Status", "StatusCode", ["state"]),
            Id("VENDOR", "Vendor", Who, "VendorId", "VendorName", ["vendors", "supplier", "contractor"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Orders"] = "COUNT_BIG(*)",
            ["Completed"] = "SUM(x.IsCompleted)",
            ["Open"] = "SUM(x.IsOpen)",
            ["OpenAgeDays"] = "SUM(CASE WHEN x.IsOpen = 1 THEN x.AgeDays ELSE 0 END)",
            ["Cost"] = "SUM(x.CompletedCost)",
            ["CompletionDays"] = "SUM(CASE WHEN x.IsCompleted = 1 THEN x.CompletionDays ELSE 0 END)",
            ["OnTime"] = "SUM(CASE WHEN x.IsCompleted = 1 AND x.CompletionDays <= CASE x.PriorityCode WHEN N'CRITICAL' THEN @slaCritical WHEN N'HIGH' THEN @slaHigh WHEN N'MEDIUM' THEN @slaMedium ELSE @slaLow END THEN 1 ELSE 0 END)",
        },
        [
            new("ORDERS", "Work orders", Count, "NONE", "Orders", null, null, "Work orders in the period", ["orders", "requests", "jobs"]),
            new("COMPLETED", "Completed", Count, "NONE", "Completed", null, null, "Work orders completed on or before the as-of date", ["finished", "closed"]),
            new("OPEN", "Still open", Count, "LOWER", "Open", null, MetricRegistry.OpenWorkOrders, "Not cancelled and not completed on the as-of date", ["open", "backlog"]),
            new("OPEN_AGE", "Age of open orders", Days, "LOWER", "OpenAgeDays", "Open", MetricRegistry.WorkOrderBacklogAge, "Days open in total / open work orders", ["backlog age"]),
            new("COST", "Completed cost", Currency, "LOWER", "Cost", null, null, "Actual cost of completed work orders", ["cost", "spend"], PermissionCodes.FinanceRead),
            new("COST_PER_ORDER", "Cost per completed order", Currency, "LOWER", "Cost", "Completed", null, "Completed cost / completed work orders", ["cost per order", "average cost"], PermissionCodes.FinanceRead),
            new("DAYS", "Days to complete", Days, "LOWER", "CompletionDays", "Completed", MetricRegistry.AverageResolutionTime, "Days from opened to completed / completed work orders", ["resolution time", "how long"]),
            new("ON_TARGET", "Completed on target", Percent, "HIGHER", "OnTime", "Completed", MetricRegistry.WorkOrderSlaCompliance, "Completed within the target days for their priority / completed work orders", ["sla", "on time"]),
        ],
        "CurrencyCode");

    public static readonly IReadOnlyList<DatasetDef> Datasets = [Work];

    public static DatasetDef? Dataset(string? code) => Datasets.FirstOrDefault(d => d.Code == code);
}
