using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>One column of the records behind a figure. <see cref="Sql"/> is a hand-written fragment over the dataset's columns (alias <c>x</c>);
/// <see cref="Format"/> is TEXT, NUMBER, MONEY or DATE.</summary>
public sealed record RecordColumnDef(string Label, string Format, string Sql, string? Permission = null);

/// <summary>
/// The rows behind a dataset's figures (drill-through): what to show, in what order, which record page each row opens, and, by measure code,
/// which rows stand behind that figure. A measure that is not in <see cref="Where"/> stands on every row.
/// </summary>
public sealed record RecordsDef(IReadOnlyList<RecordColumnDef> Columns, string OrderSql, string LinkKind, string LinkColumn, IReadOnlyDictionary<string, string> Where);

public static class DataScopeRecords
{
    private static RecordColumnDef Text(string label, string column) => new(label, "TEXT", "x." + column);
    private static RecordColumnDef Number(string label, string column) => new(label, "NUMBER", "x." + column);
    private static RecordColumnDef Money(string label, string column, string? permission = null) => new(label, "MONEY", "x." + column, permission);
    private static RecordColumnDef Date(string label, string column) => new(label, "DATE", "x." + column);
    private static RecordColumnDef YesNo(string label, string column) => new(label, "TEXT", $"CASE WHEN x.{column} = 1 THEN N'Yes' ELSE N'No' END");

    private static RecordsDef ByProperty(IReadOnlyList<RecordColumnDef> columns, string order, Dictionary<string, string>? where = null) =>
        new(columns, order, RecordKinds.Property, "PropertyId", where ?? new Dictionary<string, string>());

    private static Dictionary<string, string> For(string predicate, params string[] measures) => measures.ToDictionary(m => m, _ => predicate, StringComparer.Ordinal);

    private static Dictionary<string, string> All(params Dictionary<string, string>[] parts) => parts.SelectMany(p => p).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, RecordsDef> ByDataset = new Dictionary<string, RecordsDef>(StringComparer.Ordinal)
    {
        [DataScopeRegistry.Work.Code] = ByProperty(
            [Text("Work order", "WorkOrderCode"), Text("Property", "PropertyName"), Text("Category", "CategoryCode"), Text("Priority", "PriorityCode"), Text("Status", "StatusCode"),
             Date("Opened", "OpenedDate"), Date("Completed", "CompletedDate"), Text("Vendor", "VendorName"), Text("Repeat of", "RepeatOfCode"), Money("Cost", "CompletedCost", PermissionCodes.FinanceRead), Text("Summary", "Summary")],
            "x.OpenedDate DESC, x.WorkOrderCode",
            All(For("x.IsCompleted = 1", "COMPLETED", "COST", "COST_PER_ORDER", "DAYS", "ON_TARGET"), For("x.IsOpen = 1", "OPEN", "OPEN_AGE"), For("x.IsRepeat = 1", "REPEATS"))),

        [DataScopeRegistry.Results.Code] = ByProperty(
            [Date("Month", "MonthDate"), Text("Property", "PropertyName"), Text("Account", "AccountName"), Text("Category", "CategoryCode"),
             Money("Actual", "ActualAmount"), Money("Budget", "BudgetAmount"), Money("Forecast", "ForecastAmount")],
            "x.MonthDate DESC, x.PropertyName, x.AccountCode",
            All(For("x.NoiClassCode = N'OPERATING_EXPENSE'", "EXPENSE"), For("x.NoiClassCode IN (N'REVENUE', N'CONTRA_REVENUE')", "REVENUE"))),

        [DataScopeRegistry.Funnel.Code] = ByProperty(
            [Text("Prospect", "ProspectCode"), Text("Property", "PropertyName"), Text("Lead source", "LeadSourceName"), Date("First inquiry", "InquiryDate"),
             YesNo("Toured", "IsToured"), Text("Tour format", "TourFormatCode"), Text("Tour outcome", "TourOutcomeCode"), YesNo("Applied", "IsApplied"), YesNo("Leased", "IsLeased")],
            "x.InquiryDate DESC, x.ProspectCode",
            All(For("x.IsToured = 1", "TOURED"), For("x.IsApplied = 1", "APPLIED"), For("x.IsLeased = 1", "LEASED"))),

        [DataScopeRegistry.Turns.Code] = new(
            [Text("Unit", "UnitCode"), Text("Property", "PropertyName"), Text("Floor plan", "FloorPlanName"), Text("Status", "StatusCode"), Date("Move out", "MoveOutDate"),
             Date("Started", "StartedDate"), Date("Ready", "ReadyDate"), Number("Days to turn", "CycleDays"), Text("Delay reason", "DelayReasonCode"), Money("Cost", "ReadyCost")],
            "x.StartedDate DESC, x.PropertyName, x.UnitCode", RecordKinds.Unit, "UnitId",
            All(For("x.IsReady = 1", "READY", "DAYS", "ON_TIME", "COST", "COST_PER_TURN"), For("x.IsOpen = 1", "OPEN"), For("x.IsStaged = 1", "INSPECT_DAYS", "REPAIR_DAYS", "CLEAN_DAYS"))),

        [DataScopeRegistry.Occupancy.Code] = ByProperty(
            [Text("Property", "PropertyName"), Date("Month end", "SnapshotDate"), Number("Rentable beds", "RentableBeds"), Number("Occupied", "OccupiedBeds"),
             Number("Leased", "LeasedBeds"), Number("Available", "AvailableBeds"), Number("Offline", "OfflineBeds"),
             Money("Gross potential rent", "GrossPotentialRent", PermissionCodes.FinanceRead)],
            "x.PropertyName, x.SnapshotDate DESC"),

        [DataScopeRegistry.Leases.Code] = new(
            [Text("Lease", "LeaseCode"), Text("Property", "PropertyName"), Text("Type", "LeaseTypeName"), Text("Term", "TermTypeCode"), Text("New or renewal", "RenewalCode"),
             Date("Signed", "ExecutedDate"), Date("Starts", "StartDate"), Number("Beds", "Beds"), Money("Monthly rent", "MonthlyRent", PermissionCodes.FinanceRead),
             Money("Concessions", "ConcessionAmount", PermissionCodes.FinanceRead)],
            "x.ExecutedDate DESC, x.LeaseCode", RecordKinds.Lease, "LeaseId", new Dictionary<string, string>()),

        [DataScopeRegistry.Cancellations.Code] = new(
            [Text("Lease", "LeaseCode"), Text("Property", "PropertyName"), Text("Type", "LeaseTypeName"), Text("Term", "TermTypeCode"), Text("New or renewal", "RenewalCode"),
             Date("Signed", "ExecutedDate"), Number("Beds", "Beds"), Number("Days to cancellation", "CancelledAfterDays")],
            "x.ExecutedDate DESC, x.LeaseCode", RecordKinds.Lease, "LeaseId",
            All(For($"x.DaysSinceExecution >= {LeasingParameters.CancellationWindowDays}", "CANCEL_RATE", "PAST_WINDOW"),
                For($"x.DaysSinceExecution >= {LeasingParameters.CancellationWindowDays} AND x.CancelledAfterDays <= {LeasingParameters.CancellationWindowDays}", "CANCELLED", "CANCELLED_BEDS"),
                For($"x.DaysSinceExecution < {LeasingParameters.CancellationWindowDays}", "IN_WINDOW"))),

        [DataScopeRegistry.Receivables.Code] = ByProperty(
            [Text("Property", "PropertyName"), Date("Month end", "SnapshotDate"), Text("Age of balance", "AgingBucketCode"), Money("Open balance", "OpenBalance"), Money("Past due", "PastDueBalance")],
            "x.PropertyName, x.SnapshotDate DESC, x.AgingBucketCode",
            All(For("x.PastDueBalance <> 0", "PAST_DUE"))),

        [DataScopeRegistry.Renewals.Code] = ByProperty(
            [Text("Property", "PropertyName"), Text("Renewal cohort", "CohortName"), Date("Campaign", "EventDate"), Number("Could renew", "EligibleBeds"),
             Number("Offered", "OffersSentBeds"), Number("Accepted", "AcceptedBeds"), Number("Signed", "ExecutedRenewalBeds"), Number("Declined", "DeclinedBeds"), Number("Pending", "PendingBeds")],
            "x.EventDate DESC, x.PropertyName"),

        [DataScopeRegistry.Marketing.Code] = ByProperty(
            [Date("Date", "ActivityDate"), Text("Property", "PropertyName"), Text("Lead source", "LeadSourceName"), Money("Spend", "Spend"),
             Number("Prospects", "Prospects"), Number("Applications", "Applications"), Number("Leases", "Leases")],
            "x.ActivityDate DESC, x.PropertyName, x.LeadSourceName",
            All(For("x.Spend <> 0", "SPEND"), For("(x.Spend <> 0 OR x.Prospects = 1)", "COST_PER_LEAD"), For("(x.Spend <> 0 OR x.Applications = 1)", "COST_PER_APPLICATION"),
                For("(x.Spend <> 0 OR x.Leases = 1)", "COST_PER_LEASE"), For("(x.Prospects = 1 OR x.Leases = 1)", "CONVERSION"))),

        [DataScopeRegistry.Projects.Code] = ByProperty(
            [Text("Project", "ProjectName"), Text("Property", "PropertyName"), Text("Type", "ProjectTypeCode"), Text("Status", "ProjectStatusCode"), Date("Baseline start", "StartedDate"),
             Money("Approved budget", "ApprovedBudget"), Money("Spent", "SpentCost"), Money("Committed", "CommittedCost"), Money("Pending changes", "PendingChange")],
            "x.StartedDate DESC, x.ProjectName",
            All(For("x.PendingChange <> 0", "PENDING_CHANGE"))),

        [DataScopeRegistry.Milestones.Code] = ByProperty(
            [Text("Project", "ProjectName"), Text("Property", "PropertyName"), Text("Milestone", "MilestoneName"), Date("Baseline", "BaselineDate"), Date("Done", "ActualDate"),
             Text("Outcome", "StateCode"), Number("Days past baseline", "SlipDays")],
            "x.BaselineDate DESC, x.ProjectName",
            All(For("x.IsComplete = 1", "ON_TIME_RATE", "SLIP_DAYS"))),

        [DataScopeRegistry.Staffing.Code] = ByProperty(
            [Text("Property", "PropertyName"), Text("Role", "RoleCode"), Date("Week", "WeekDate"), Number("Scheduled hours", "ScheduledHours"), Number("Overtime hours", "OvertimeHours"), Number("Work items", "WorkItems")],
            "x.WeekDate DESC, x.PropertyName, x.RoleCode"),

        [DataScopeRegistry.Inspections.Code] = ByProperty(
            [Text("Inspection", "InspectionCode"), Text("Property", "PropertyName"), Text("Type", "InspectionTypeCode"), Date("Due", "DueDate"), Date("Completed", "CompletedDate"), Text("Result", "ResultCode")],
            "x.DueDate DESC, x.InspectionCode",
            All(For("x.IsCompleted = 1", "PASS_RATE"), For("x.IsOverdue = 1", "OVERDUE_INSPECTIONS"))),
    };

    public static RecordsDef For(DatasetDef dataset) => ByDataset[dataset.Code];
}
