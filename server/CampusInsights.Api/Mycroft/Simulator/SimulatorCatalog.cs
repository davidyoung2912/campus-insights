using System.Text.RegularExpressions;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Mycroft.Simulator;

/// <summary>One scenario card of the Simulator (docs/mycroft-plan.md section 9.2). The text says what will change, who should hear and what to watch; "who" is never written here, it is resolved from the rule's audience policy.</summary>
public sealed record SimulatorScenario(int Number, string Code, string Title, string RuleCode, string ExpectedSeverity, bool TakesCount, IReadOnlyList<int> Counts,
    string WhatChanges, string WhatToWatch, string RecoverText, string WatchRoute, string WatchLabel, bool TakesProperty = true);

/// <summary>Where a simulator run stands. RUNNING while the procedure works, APPLIED after, REVERTED after Recover, FAILED when the procedure refused.</summary>
public static class SimRunStatus
{
    public const string Running = "RUNNING";
    public const string Applied = "APPLIED";
    public const string Reverted = "REVERTED";
    public const string Failed = "FAILED";
}

/// <summary>
/// The Simulator's scenario catalogue (M4: scenarios 1 and 2; M6: scenarios 3 to 6). Pure. The sizes below are <b>untuned starting values</b> chosen so the run lands on a known severity under the rule's own untuned service levels
/// (docs/kpi-fixtures.md section 48); a test runs the real rule over the data a scenario makes and checks the severity written here, so a changed service level cannot leave a stale card.
/// </summary>
public static class SimulatorCatalog
{
    public const string StallApplications = "STALL_APPLICATIONS";
    public const string CriticalWorkOrder = "CRITICAL_WORK_ORDER";
    public const string SlipPace = "SLIP_PACE";
    public const string ExpenseOverrun = "EXPENSE_OVERRUN";
    public const string StaleFeed = "STALE_FEED";
    public const string CaptureStall = "CAPTURE_STALL";

    /// <summary>How many beds below last year's pace the three newest snapshots are put: HIGH on the default ladder (10, 25, 50). Untuned.</summary>
    public const int PaceGapBeds = 30;

    /// <summary>How far over the month's operating expense budget the posted utility invoices take it, in percent: HIGH on the default ladder (5, 10, 20). Untuned.</summary>
    public const int ExpenseOverPercent = 12;

    /// <summary>The smallest variance the procedure will create, the same as the rule's materiality: below it the rule would raise nothing.</summary>
    public const decimal ExpenseMateriality = BudgetVarianceParameters.DefaultMaterialityAmount;

    /// <summary>The dataset scenario 5 makes late. It is the actuals feed, which the budget variance rule (and so scenario 4's finding) depends on.</summary>
    public const string FeedDataset = "FINANCIAL_ACTUALS";

    /// <summary>How long ago the stalled applications entered the stage: 2.5 times the 48-hour service level of APPLICATION_SUBMITTED, which is HIGH on the default ladder. Untuned.</summary>
    public const int StallAgeHours = 120;

    /// <summary>How many days ago the simulated critical work order was opened: the CRITICAL rung of the default ladder. Untuned.</summary>
    public const int WorkOrderAgeDays = 4;

    public const string StalledStage = "APPLICATION_SUBMITTED";
    public const string RecoveredStage = "APPROVED";

    public static readonly IReadOnlyList<SimulatorScenario> All =
    [
        new(1, StallApplications, "Applications stall in review", StageAging.RuleCode, SeverityLadder.High, true, [1, 2, 3, 5],
            "Open applications at the property you pick are put in the submitted stage and dated five days back, well past the stage's 48-hour service level.",
            "A finding for each application on the Mycroft findings page, then a bell item for each person the rule addresses. Open the property's leasing view to see the stage ageing.",
            "Recover moves the same applications on to the next stage, entered now. Mycroft needs two clear readings before it calls each finding recovered.",
            "/mycroft/findings", "Watch the findings"),
        new(2, CriticalWorkOrder, "A critical work order goes unattended", WorkOrderAging.RuleCode, SeverityLadder.Critical, false, [1],
            "A new critical work order is opened at the property you pick, dated four days back, and left open.",
            "One critical finding on the Mycroft findings page, then a bell item for each person the rule addresses. Open the property's facilities view to see the backlog.",
            "Recover completes the work order. The next reading finds nothing over the limit and the finding recovers.",
            "/mycroft/findings", "Watch the findings"),
        new(3, SlipPace, "Leasing pace slips", PaceShortfall.RuleCode, SeverityLadder.High, false, [1],
            $"The three newest weekly pace snapshots at the property you pick are set {PaceGapBeds} beds below what last year's pace at the same point would give, and the beds are counted as cancellations.",
            "One finding for the property on the Mycroft findings page, only once all three weekly readings show the gap (one dip is never enough), then a bell item for each person the rule addresses. Open the property's leasing view to see the pace curve fall.",
            "Recover puts the three snapshots back as they were. Mycroft needs two clear readings before it calls the finding recovered, so it closes in steps, not at once.",
            "/mycroft/findings", "Watch the findings"),
        new(4, ExpenseOverrun, "Utility invoices push expense over budget", BudgetVariance.RuleCode, SeverityLadder.High, false, [1],
            $"One utilities ledger line is posted at the property you pick, sized so that this month's operating expense stands {ExpenseOverPercent}% over the month's budget.",
            "One finding for the property and month on the Mycroft findings page, then a bell item for each person the rule addresses. Open the property's finance view to see expense against budget.",
            "Recover posts an equal and opposite line to the same day, so the month nets back to where it was. The original line stays on the ledger, as a real reversal would.",
            "/mycroft/findings", "Watch the findings"),
        new(5, StaleFeed, "The general ledger feed goes stale", DatasetFreshness.RuleCode, SeverityLadder.High, false, [1],
            $"The {FeedDataset.Replace('_', ' ').ToLowerInvariant()} dataset is marked stale through the same data operations the Data health page uses: a failed pipeline run, a stale status and a failed quality result.",
            "A finding about the dataset itself for the data owners. Run scenario 4 first, then this one: the budget finding is marked as based on data that is not current, and nobody is told again. Open Data health to see the dataset.",
            "Recover runs the reload. The dataset is current again, the budget finding returns to active at its next reading, and the dataset finding recovers.",
            "/mycroft/findings", "Watch the findings", false),
        new(6, CaptureStall, "Capture stalls, then catches up", CaptureLag.RuleCode, SeverityLadder.Low, false, [1],
            "The simulated capture agent is paused, as when the capture job of a real database is stopped. Nothing is lost: changes keep being recorded and wait to be read.",
            "Run scenario 1 or 2 while the agent is paused. Once a change has waited ten seconds a finding for the data owners appears, and it grows from low towards critical the longer the change waits. Open the Mycroft overview to see the agent paused.",
            "Recover resumes the agent. The waiting changes are read once each, in order and with no duplicates, the lag falls to nothing and the finding recovers after two clear readings.",
            "/mycroft/findings", "Watch the findings", false),
    ];

    public static SimulatorScenario? Find(string? code) => All.FirstOrDefault(s => string.Equals(s.Code, code, StringComparison.Ordinal));

    /// <summary>A plain name for a role code, for the card. An unknown role is shown as its code, never hidden.</summary>
    public static string RoleLabel(string roleCode) => roleCode switch
    {
        "PROPERTY_MANAGER" => "Property manager",
        "LEASING_MANAGER" => "Leasing manager",
        "REGIONAL_MANAGER" => "Regional manager",
        "FACILITIES" => "Facilities lead",
        "COO" => "Chief operating officer",
        "EXECUTIVE" => "Executive",
        "ASSET_MANAGER" => "Asset manager",
        "FINANCE" => "Finance",
        "DATA_ADMIN" => "Data administrator",
        _ => roleCode,
    };

    /// <summary>Who the rule's audience policy addresses at the scenario's severity: each role once, with the class it hears in (the strongest if a role appears twice).</summary>
    public static IReadOnlyList<(string RoleCode, string ClassCode)> WhoHears(IReadOnlyList<AudienceEntry> policy, string severity)
    {
        var order = new[] { AudienceRules.Owner, AudienceRules.Escalate, AudienceRules.Action, AudienceRules.Inform };
        var chosen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in policy.Where(e => SeverityLadder.AtLeast(severity, e.MinimumSeverity)))
            foreach (var role in entry.Roles)
                if (!chosen.TryGetValue(role, out var have) || Array.IndexOf(order, entry.ClassCode) < Array.IndexOf(order, have)) chosen[role] = entry.ClassCode;
        return chosen.OrderBy(c => Array.IndexOf(order, c.Value)).ThenBy(c => c.Key, StringComparer.Ordinal).Select(c => (c.Key, c.Value)).ToList();
    }

    /// <summary>Exactly the data the scenario makes, run through the real rule, so a test can check the card's severity. The stalled application is the one the procedure writes.</summary>
    public static string? ObservedSeverity(SimulatorScenario scenario, DateTime nowUtc, DateOnly today)
    {
        if (scenario.Code == SlipPace)
        {
            // Last year's pace gives 200 beds at this point on a target of 100 (scaled to 200 beds on this year's 100); the three newest readings sit PaceGapBeds below it.
            var rows = Enumerable.Range(1, 3).Select(rank => new PaceSnapshotRow(Guid.NewGuid(), "P-001", "Test Hall", 1, "FALL2027", today.AddDays(-7 * (rank - 1)), 273 - 7 * (rank - 1), 100, 200 - PaceGapBeds, 200, 100, rank)).ToList();
            return PaceShortfall.Observe(rows, PaceShortfallParameters.Parse("{}")).FirstOrDefault()?.Severity;
        }
        if (scenario.Code == ExpenseOverrun)
        {
            var budget = 250000m;
            var row = new ExpenseMonthRow(Guid.NewGuid(), "P-001", "Test Hall", 1, "USD", budget, budget * (100 + ExpenseOverPercent) / 100m, 0, "OPEN");
            return BudgetVariance.Observe([row], BudgetVarianceParameters.Parse("{}"), new DateOnly(today.Year, today.Month, 1)).FirstOrDefault()?.Severity;
        }
        if (scenario.Code == StaleFeed)
        {
            var row = new DatasetFreshnessRow(FeedDataset, "STALE", nowUtc.AddDays(-2), nowUtc.AddHours(-26));
            return DatasetFreshness.Observe([row], DatasetFreshnessParameters.Parse("{}"), nowUtc).FirstOrDefault()?.Severity;
        }
        if (scenario.Code == CaptureStall)
            return CaptureLag.Observe(new CaptureHealthRow("SIMULATED", "PAUSED", 3, 12, true), CaptureLagParameters.Parse("{}")).FirstOrDefault()?.Severity;
        if (scenario.Code == StallApplications)
        {
            var p = StageAgingParameters.Parse("{}");
            var row = new ApplicationStageRow("APP-SIM", 1, StalledStage, "IN_PROGRESS", nowUtc.AddHours(-StallAgeHours));
            return StageAging.Observe([row], p, nowUtc).FirstOrDefault()?.Severity;
        }
        var wp = WorkOrderAgingParameters.Parse("{}");
        var wo = new OpenWorkOrderRow(Guid.NewGuid(), "SIM-WO-000001", 1, "CRITICAL", "OPEN", today.AddDays(-WorkOrderAgeDays));
        return WorkOrderAging.Observe([wo], wp, today).FirstOrDefault()?.Severity;
    }
}

/// <summary>Checks a Simulator request. Parameters come from lists (a property code, a count), never free text.</summary>
public static partial class SimulatorRules
{
    [GeneratedRegex("^[A-Za-z0-9-]{1,30}$")]
    private static partial Regex PropertyPattern();

    public static (SimulatorScenario? Scenario, string? PropertyCode, int Count, string? Problem) Check(string? scenarioCode, string? propertyCode, int? count)
    {
        var scenario = SimulatorCatalog.Find(scenarioCode);
        if (scenario is null) return (null, null, 0, "Choose one of the listed scenarios.");
        if (!scenario.TakesProperty) return (scenario, null, 1, null); // a dataset or the capture agent: no property, one change
        if (propertyCode is null || !PropertyPattern().IsMatch(propertyCode)) return (scenario, null, 0, "Choose a property from the list.");
        var n = scenario.TakesCount ? count ?? scenario.Counts[0] : 1;
        if (!scenario.Counts.Contains(n)) return (scenario, propertyCode, n, "Choose one of the listed counts.");
        return (scenario, propertyCode, n, null);
    }

    /// <summary>The sentence a finished run leaves in its record: counts and codes only.</summary>
    public static string EffectText(SimulatorScenario scenario, string propertyCode, IReadOnlyList<string> codes, bool recovered)
    {
        var shown = string.Join(", ", codes.Take(5)) + (codes.Count > 5 ? $" and {codes.Count - 5} more" : "");
        if (scenario.Code == SimulatorCatalog.StallApplications)
            return recovered ? $"{codes.Count} application(s) at {propertyCode} moved on to the next stage: {shown}." : $"{codes.Count} application(s) at {propertyCode} set to the submitted stage and dated {SimulatorCatalog.StallAgeHours} hours back: {shown}.";
        if (scenario.Code == SimulatorCatalog.SlipPace)
            return recovered ? $"{codes.Count} pace snapshot(s) at {propertyCode} put back as they were." : $"{codes.Count} pace snapshot(s) at {propertyCode} set {SimulatorCatalog.PaceGapBeds} beds below last year's pace.";
        if (scenario.Code == SimulatorCatalog.ExpenseOverrun)
            return recovered ? $"The utilities line {shown} at {propertyCode} was reversed." : $"Utilities line {shown} posted at {propertyCode}, taking this month's operating expense {SimulatorCatalog.ExpenseOverPercent}% over budget.";
        if (scenario.Code == SimulatorCatalog.StaleFeed)
            return recovered ? $"The {SimulatorCatalog.FeedDataset} dataset was reloaded and is current." : $"The {SimulatorCatalog.FeedDataset} dataset was marked stale.";
        if (scenario.Code == SimulatorCatalog.CaptureStall)
            return recovered ? "The capture agent was resumed." : "The capture agent was paused.";
        return recovered ? $"Work order {shown} at {propertyCode} completed." : $"Critical work order {shown} opened at {propertyCode}, dated {SimulatorCatalog.WorkOrderAgeDays} days back.";
    }
}
