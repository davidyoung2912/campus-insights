using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using K = CampusInsights.Api.Domain.LeasingTeamToolSpecs;
using R = CampusInsights.Api.Domain.LeasingManagerRules;
using P = CampusInsights.Api.Domain.LeasingManagerParameters;

namespace CampusInsights.Api.Metrics;

public static partial class ToolCalculators
{
    /// <summary>The back-solver's and capacity tool's starting target. Untuned.</summary>
    public const int LtDefaultTarget = 20;

    private const string LtManagerBasis = "Your assigned properties' own measures. They describe what was recorded; they promise nothing and say no cause.";

    private static (ManagerProperty? Picked, ToolChooserData Chooser) LtProperty(IReadOnlyList<ManagerProperty> properties, string? wanted) =>
        Choose(K.PropertyKey, "Property", properties, p => p.Id.ToString("N"), p => p.Name, wanted);

    /// <summary>The property the chooser is on.</summary>
    public static Guid? LtPropertyId(IReadOnlyList<ManagerProperty> properties, string? wanted) => LtProperty(properties, wanted).Picked?.Id;

    /// <summary>A recovery measure of a property as a ratio, or null when it cannot be measured. The pages hold it as a percentage.</summary>
    private static decimal? LtRate(ManagerRecovery r, Guid? property, string measure) =>
        r.CurrentValues.FirstOrDefault(v => v.PropertyId == property && v.MeasureCode == measure)?.Value is { } v ? v / 100m : null;

    private static int? LtNeeded(int? wanted, decimal? rate) => wanted is { } w && rate is > 0m ? (int)Math.Ceiling(w / rate.Value) : null;

    public static ToolResultData LtBackSolver(ManagerRecovery r, string? wanted, int? leases)
    {
        var (p, chooser) = LtProperty(r.Properties, wanted);
        var target = leases ?? LtDefaultTarget;
        var toLease = LtRate(r, p?.Id, "APPLICATION_TO_LEASE");
        var toApply = LtRate(r, p?.Id, "LEAD_TO_APPLICATION");
        var toTour = LtRate(r, p?.Id, "LEAD_TO_TOUR");
        var applications = LtNeeded(target, toLease);
        return LsgResult("leasing-lead-back-solver",
        [
            Fact("applications", "Applications needed", "COUNT", applications, ZeroDenominator),
            Fact("leads", "Prospects needed", "COUNT", LtNeeded(applications, toApply), ZeroDenominator),
            Fact("toLease", "Application to lease", "PERCENT", toLease),
            Fact("toApply", "Lead to application", "PERCENT", toApply),
            Fact("toTour", "Lead to tour, Campus Leasing leads", "PERCENT", toTour),
        ], [$"Leases wanted: {target}. Lead to tour is from Campus Leasing's own leads and is not multiplied into the leasing records' rates."], LtManagerBasis, p is null ? "No property is assigned to you." : null, choosers: [chooser]);
    }

    public static ToolResultData LtResponseBands(IReadOnlyList<ManagerProperty> properties, FunnelFactRows facts, string? wanted)
    {
        var (p, chooser) = LtProperty(properties, wanted);
        var leads = p is null ? [] : facts.Leads.Where(l => l.PropertyId == p.Id).ToList();
        double? Hours(FunnelLeadFact l) => l.ContactedAtUtc is { } c ? (c - l.CreatedAtUtc).TotalHours : null;
        var bands = new (string Label, Func<FunnelLeadFact, bool> In)[]
        {
            ("Replied within a day", l => Hours(l) is <= 24),
            ("Replied in 1 to 3 days", l => Hours(l) is > 24 and <= 72),
            ("Replied after 3 days", l => Hours(l) is > 72),
            ("No reply recorded", l => Hours(l) is null),
        };
        var rows = bands.SelectMany((b, i) =>
        {
            var mine = leads.Where(b.In).ToList();
            var applied = mine.Count(l => l.HasApplication);
            return new[]
            {
                new ToolTableRowData($"band{i}", $"{b.Label}: leads", "COUNT", [mine.Count]),
                new ToolTableRowData($"band{i}-rate", $"{b.Label}: applied", "PERCENT", [mine.Count == 0 ? null : Math.Round((decimal)applied / mine.Count, 3)]),
            };
        }).ToList();
        return LsgResult("leasing-lead-response-bands", [Fact("leads", "Leads measured", "COUNT", p is null ? null : leads.Count)],
            ["A description of what was recorded. Leads that are quicker to answer may differ in other ways, so this shows no cause."],
            $"Leads of the last {LeasingFunnelParameters.WindowDays} days, by calendar hours to the first reply.", leads.Count == 0 ? "No lead is recorded in this window." : null,
            table: leads.Count == 0 ? null : new ToolTableData("By response time", ["Value"], rows), choosers: [chooser]);
    }

    public static ToolResultData LtTourCapacity(ManagerRecovery r, ManagerOperationsRows ops, DateOnly today, string? wanted, int? applications)
    {
        var (p, chooser) = LtProperty(r.Properties, wanted);
        var target = applications ?? LtDefaultTarget;
        var rate = LtRate(r, p?.Id, "TOUR_TO_APPLICATION");
        var needed = LtNeeded(target, rate);
        var key = ops.Properties.FirstOrDefault(x => x.PropertyId == p?.Id)?.PropertyKey;
        var windows = ops.Windows.Where(w => w.PropertyKey == key).ToList();
        int? places = null;
        if (key is not null)
        {
            places = 0;
            for (var d = today.AddDays(1); d <= today.AddDays(P.CapacityDaysAhead); d = d.AddDays(1)) places += windows.Where(w => w.Weekday == LeasingTourRules.Weekday(d)).Sum(w => w.Capacity);
        }
        return LsgResult("leasing-lead-tour-capacity",
        [
            Fact("tours", "Tours needed", "COUNT", needed, ZeroDenominator),
            Fact("places", $"Places in the next {P.CapacityDaysAhead} days", "COUNT", places),
            Fact("short", "Places short", "COUNT", needed is { } n && places is { } have ? Math.Max(0, n - have) : null),
            Fact("rate", "Tour to application", "PERCENT", rate),
        ], [$"Applications wanted: {target}. Places are the offered tour times; booked places are not taken off."], LtManagerBasis, p is null ? "No property is assigned to you." : null, choosers: [chooser]);
    }

    public static ToolResultData LtGuardrail(IReadOnlyList<ManagerProperty> properties, ManagerOperationsRows ops, string? wanted, decimal? amount, int? cap)
    {
        var (p, chooser) = LtProperty(properties, wanted);
        var key = ops.Properties.FirstOrDefault(x => x.PropertyId == p?.Id)?.PropertyKey;
        var programmes = ops.Concessions.Where(c => c.PropertyKey == key).ToList();
        var lines = new List<string>();
        var flagged = new List<string>();
        foreach (var c in programmes)
        {
            var own = R.PolicyFlags(c.AmountPerBed, c.BedCap, c.BedsUsed, c.MaxAmount, c.MaxCap);
            lines.Add($"{c.Name}: {Money(c.AmountPerBed)} a bed, {c.BedsUsed} of {c.BedCap} beds used. {(own.Count == 0 ? "Within policy." : string.Join("; ", own) + ".")}");
            if (amount is { } a && cap is { } k) flagged.AddRange(R.PolicyFlags(a, k, 0, c.MaxAmount, c.MaxCap));
        }
        var typed = amount is null || cap is null ? "Type an amount and a number of beds to check an offer."
            : programmes.Count == 0 ? "No approved policy is recorded for this property."
            : flagged.Count == 0 ? "Your offer is within the approved policy. That is not an approval."
            : $"Your offer is flagged: {string.Join("; ", flagged.Distinct()).ToLowerInvariant()}.";
        return LsgResult("leasing-lead-guardrail", [Fact("programmes", "Active programmes", "COUNT", p is null ? null : programmes.Count)], lines,
            "The approved policy of each active programme. Nothing here approves or changes an offer.", typed, choosers: [chooser]);
    }

    public static ToolResultData LtTargetGap(ManagerRecovery r, string? wanted, string? measure, decimal? target, int? weeks)
    {
        var (p, chooser) = LtProperty(r.Properties, wanted);
        var chosen = R.Measures.FirstOrDefault(m => m.Code == measure) ?? R.Measures[0];
        var now = LtRate(r, p?.Id, chosen.Code);
        var goal = target / 100m;
        decimal? gap = now is { } a && goal is { } t ? Math.Max(0m, chosen.LowerIsBetter ? a - t : t - a) : null;
        return LsgResult("leasing-lead-target-gap",
        [
            Fact("now", chosen.Label, "PERCENT", now),
            Fact("target", "Target", "PERCENT", goal),
            Fact("gap", "Still to go", "PERCENT", gap),
            Fact("week", "Needed each week", "PERCENT", gap is { } g && weeks is > 0 ? Math.Round(g / weeks.Value, 4) : null),
        ], [chosen.LowerIsBetter ? "Lower is better for this measure." : "Higher is better for this measure."], LtManagerBasis,
            target is null ? "Type a target." : gap == 0m ? "At or past the target now." : null, choosers: [chooser]);
    }

    public static ToolResultData LtOverdue(ManagerRecovery r, DateOnly today)
    {
        var open = r.Plans.Where(p => p.Status == "OPEN").ToList();
        var milestones = open.SelectMany(p => p.Milestones.Where(m => !m.Done && m.DueOn < today).Select(m => (m.DueOn, Text: $"{p.PropertyName}, {p.MeasureLabel}: milestone \"{m.Title}\" was due {Day(m.DueOn)} ({p.Owner})"))).ToList();
        var reviews = open.Where(p => p.ReviewOn < today).Select(p => (DueOn: p.ReviewOn, Text: $"{p.PropertyName}, {p.MeasureLabel}: plan review was due {Day(p.ReviewOn)} ({p.Owner})")).ToList();
        return LsgResult("leasing-lead-overdue",
        [
            Fact("milestones", "Milestones overdue", "COUNT", milestones.Count),
            Fact("reviews", "Plan reviews overdue", "COUNT", reviews.Count),
            Fact("unchecked", "Open plans never checked", "COUNT", open.Count(p => p.Checks.Count == 0)),
        ], LtCapped([.. milestones.Concat(reviews).OrderBy(x => x.DueOn).Select(x => x.Text)]), "Your open recovery plans.",
            open.Count == 0 ? "No plan is open." : milestones.Count + reviews.Count == 0 ? "Nothing is past its date." : null);
    }

    public static ToolResultData LtPeers(ManagerRecovery r, string? wanted)
    {
        var (p, chooser) = LtProperty(r.Properties, wanted);
        var rows = R.Measures.SelectMany(m =>
        {
            var others = r.CurrentValues.Where(v => v.MeasureCode == m.Code && v.PropertyId != p?.Id && v.Value is not null).Select(v => v.Value!.Value / 100m).Order().ToList();
            decimal? middle = others.Count == 0 ? null : (others[(others.Count - 1) / 2] + others[others.Count / 2]) / 2m;
            return new[] { new ToolTableRowData(m.Code, m.Label + (m.LowerIsBetter ? " (lower is better)" : ""), "PERCENT", [LtRate(r, p?.Id, m.Code), middle]) };
        }).ToList();
        return LsgResult("leasing-lead-peers", [Fact("others", "Other properties", "COUNT", p is null ? null : r.Properties.Count - 1)],
            ["The middle is the median of your other assigned properties that have the measure. Properties differ in size and mix."], LtManagerBasis,
            p is null ? "No property is assigned to you." : r.Properties.Count < 2 ? "There is no other property to compare with." : null,
            table: p is null ? null : new ToolTableData(p.Name, ["This property", "Middle of the others"], rows), choosers: [chooser]);
    }
}
