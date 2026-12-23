using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the staffing, risk, emergency and licence review tools. Staffing is by role and property: nobody is named or ranked.</summary>
public static partial class ToolCalculators
{
    private static (string? Role, ToolChooserData Chooser) ChosenRole(IReadOnlyList<StaffPositionRow> positions, IReadOnlyDictionary<string, string> choices)
    {
        var roles = positions.GroupBy(p => p.RoleCode).OrderByDescending(g => g.Sum(p => p.BudgetedFte - p.FilledFte)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        var item = (choices.TryGetValue("role", out var wanted) ? roles.FirstOrDefault(x => x == wanted) : null) ?? roles.FirstOrDefault();
        return (item, new ToolChooserData("role", "Role", item, roles.Select(x => new ToolOptionData(x, ReviewCatalog.Words(x))).ToList()));
    }

    public static ToolResultData VacancyCoverage(IReadOnlyList<StaffPositionRow> positions, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var (role, chooser) = ChosenRole(positions, choices);
        var mine = positions.Where(p => p.RoleCode == role).ToList();
        var budgeted = mine.Sum(p => p.BudgetedFte);
        var filled = mine.Sum(p => p.FilledFte);
        var vacant = Math.Max(0m, budgeted - filled);
        var fills = Typed(inputs, "fills") ?? vacant;
        return ReviewResult("vacancy-coverage", inputs,
            [Fact("vacant", "Vacant posts", "NUMBER", role is null ? null : vacant), Fact("now", "Filled, share of budget", "PERCENT", Fraction(filled, budgeted)),
                Fact("after", "After the fills", "PERCENT", Fraction(filled + fills, budgeted))],
            "Full time equivalents across the properties in view. A filled post may still be in training.",
            role is null ? "No positions are budgeted." : null,
            used: [Used("fills", fills, inputs)], choosers: [chooser]);
    }

    public static ToolResultData LoadAfterHire(PeopleFacts facts, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var (role, chooser) = ChosenRole(facts.Positions, choices);
        var weeks = facts.Weeks.Where(w => w.WeekStartDate <= asOf).Select(w => w.WeekStartDate).Distinct().OrderDescending().Take(WorkforceRiskParameters.OvertimeWeeks).ToHashSet();
        var items = facts.Weeks.Where(w => w.RoleCode == role && weeks.Contains(w.WeekStartDate)).Sum(w => w.WorkItems);
        var filled = facts.Positions.Where(p => p.RoleCode == role).Sum(p => p.FilledFte);
        var hires = Typed(inputs, "hires") ?? 1m;
        decimal? Each(decimal posts) => posts <= 0m || weeks.Count == 0 ? null : Math.Round(items / (decimal)weeks.Count / posts, 1, MidpointRounding.AwayFromZero);
        return ReviewResult("load-after-hire", inputs,
            [Fact("now", "Work items a week each, now", "NUMBER", Each(filled)), Fact("after", "After hiring", "NUMBER", Each(filled + hires))],
            $"The role's work items over the last {WorkforceRiskParameters.OvertimeWeeks} weeks, shared evenly over its filled posts. It says nothing about any one person.",
            role is null ? "No positions are budgeted." : null,
            used: [Used("hires", hires, inputs)], choosers: [chooser]);
    }

    public static ToolResultData PayrollEffect(PeopleFacts facts, Func<string, string> name)
    {
        var rows = facts.Payroll.Select(p =>
        {
            var positions = facts.Positions.Where(x => x.PropertyCode == p.PropertyCode).ToList();
            var filled = positions.Sum(x => x.FilledFte);
            var vacant = Math.Max(0m, positions.Sum(x => x.BudgetedFte) - filled);
            return (p.PropertyCode, p.Actual, p.Budget, Vacant: vacant, Extra: filled > 0m ? ReviewCents(p.Actual / filled * vacant) : (decimal?)null);
        }).Where(x => x.Extra is not null).OrderByDescending(x => x.Extra).ThenBy(x => x.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("payroll-effect", new Dictionary<string, decimal>(),
            [Fact("vacant", "Vacant posts", "NUMBER", rows.Sum(x => x.Vacant)), Fact("extra", "Added a year, estimate", "CURRENCY", rows.Count == 0 ? null : rows.Sum(x => x.Extra!.Value)),
                Fact("room", "Budget less actual, last 12 months", "CURRENCY", rows.Count == 0 ? null : rows.Sum(x => x.Budget - x.Actual))],
            "Each property's payroll and benefits per filled post, times its vacant posts. Roles are paid differently and no individual pay is held, so treat it as rough. Overtime saved is not taken off.",
            rows.Count == 0 ? "No payroll is recorded." : null,
            Rows("Added a year by property", ["Estimate", "Vacant"], rows.Where(x => x.Vacant > 0m).Take(ReviewToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.PropertyCode, name(x.PropertyCode), "CURRENCY", [x.Extra, x.Vacant]))));
    }

    public static ToolResultData MitigationScore(IReadOnlyList<RiskItemRow> risks, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var ordered = risks.OrderByDescending(r => WorkforceRiskReviews.RiskScore(r.Likelihood, r.Impact)).ThenBy(r => r.RiskCode, StringComparer.Ordinal).ToList();
        var (item, chooser) = Chosen(ordered, choices, "Risk", r => r.RiskCode, r => $"{r.Title}, {name(r.PropertyCode)}");
        decimal? before = item is null ? null : WorkforceRiskReviews.RiskScore(item.Likelihood, item.Impact);
        decimal? after = item is null ? null : (Typed(inputs, "likelihood") ?? item.Likelihood) * (Typed(inputs, "impact") ?? item.Impact);
        var high = risks.Count(r => WorkforceRiskReviews.RiskScore(r.Likelihood, r.Impact) >= WorkforceRiskParameters.HighRiskScore);
        var highAfter = high - (before >= WorkforceRiskParameters.HighRiskScore && after < WorkforceRiskParameters.HighRiskScore ? 1 : 0)
            + (before < WorkforceRiskParameters.HighRiskScore && after >= WorkforceRiskParameters.HighRiskScore ? 1 : 0);
        return ReviewResult("mitigation-score", inputs,
            [Fact("before", "Score now", "COUNT", before), Fact("after", "Score you expect", "COUNT", after), Fact("high", "High risks now", "COUNT", high), Fact("highafter", "High risks then", "COUNT", highAfter)],
            $"Likelihood times impact; {WorkforceRiskParameters.HighRiskScore} or more is high. What a mitigation will achieve is your judgement, not a finding. The review is recorded on the page.",
            item is null ? "No risk is registered." : null, choosers: [chooser]);
    }

    public static ToolResultData ClaimsPremium(RiskFacts facts, DateOnly asOf)
    {
        var premium = facts.Policies.Where(p => p.ExpiryDate >= asOf).Sum(p => p.AnnualPremium);
        var claims = facts.Claims.Where(c => c.ClaimDate <= asOf).ToList();
        var year = claims.Where(c => c.ClaimDate > asOf.AddYears(-1)).Sum(c => c.Amount);
        return ReviewResult("claims-premium", new Dictionary<string, decimal>(),
            [Fact("premium", "Premium a year, policies in force", "CURRENCY", premium), Fact("claims", "Claims, last 12 months", "CURRENCY", year), Fact("ratio", "Claims to premium", "PERCENT", Fraction(year, premium))],
            "Claimed amounts, whatever their state, beside today's premium. It is not the insurer's loss ratio, and earlier premiums are not held.",
            premium == 0m ? "No policy is in force." : null,
            Rows("Claims by year", ["Amount", "Claims"], claims.GroupBy(c => c.ClaimDate.Year).OrderByDescending(g => g.Key)
                .Select(g => new ToolTableRowData($"y{g.Key}", $"{g.Key}", "CURRENCY", [g.Sum(c => c.Amount), g.Count()]))));
    }

    public static ToolResultData RelocationRoom(IReadOnlyList<EmergencyEventRow> events, IReadOnlyList<BenchmarkRow> occupancy, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices)
    {
        var ordered = events.OrderByDescending(e => e.BedsOutNow).ThenByDescending(e => e.StartDate).ThenBy(e => e.EventCode, StringComparer.Ordinal).ToList();
        var property = properties.ToDictionary(p => p.PropertyCode, StringComparer.Ordinal);
        var (item, chooser) = Chosen(ordered, choices, "Event", e => e.EventCode,
            e => $"{ReviewCatalog.Words(e.HazardCode)} at {(property.TryGetValue(e.PropertyCode, out var p) ? p.PropertyName : e.PropertyCode)}, {Day(e.StartDate)}");
        var campus = item is not null && property.TryGetValue(item.PropertyCode, out var own) ? own.CampusName : null;
        // The latest month each property has figures for.
        var free = occupancy.GroupBy(o => o.PropertyCode).Select(g => g.OrderByDescending(o => o.MonthStart).First())
            .Where(o => o.PropertyCode != item?.PropertyCode && property.ContainsKey(o.PropertyCode))
            .Select(o => (Property: property[o.PropertyCode], Free: Math.Max(0m, o.Denominator - o.Numerator)))
            .Where(x => x.Free > 0m).OrderBy(x => x.Property.CampusName == campus ? 0 : 1).ThenByDescending(x => x.Free).ThenBy(x => x.Property.PropertyCode, StringComparer.Ordinal).ToList();
        var near = free.Where(x => x.Property.CampusName == campus).Sum(x => x.Free);
        return ReviewResult("relocation-room", new Dictionary<string, decimal>(),
            [Fact("out", "Beds out now", "COUNT", item?.BedsOutNow), Fact("near", "Empty beds on the same campus", "COUNT", item is null ? null : near), Fact("all", "Empty beds anywhere in view", "COUNT", item is null ? null : free.Sum(x => x.Free))],
            "Rentable beds not occupied at the latest monthly snapshot. A bed may be leased, unfit or in a shared unit that cannot take the person: check before moving anyone. This is not emergency dispatch.",
            item is null ? "No event is recorded." : null,
            Rows("Same campus first", ["Empty beds"], free.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Property.PropertyCode,
                $"{x.Property.PropertyName}, {x.Property.CampusName}", "COUNT", [x.Free]))), choosers: [chooser]);
    }

    public static ToolResultData DrillCalendar(IReadOnlyList<ContinuityRow> plans, DateOnly asOf, Func<string, string> name)
    {
        // Never done is due now.
        var rows = plans.SelectMany(p => new (string Code, string What, DateOnly Due)[]
            {
                (p.PropertyCode, "Drill", p.LastDrillDate?.AddDays(EmergencyReviews.DrillDays) ?? asOf),
                (p.PropertyCode, "Plan review", p.PlanReviewedDate?.AddDays(EmergencyReviews.PlanDays) ?? asOf),
            }).OrderBy(x => x.Due).ThenBy(x => x.Code, StringComparer.Ordinal).ThenBy(x => x.What, StringComparer.Ordinal).ToList();
        return ReviewResult("drill-calendar", new Dictionary<string, decimal>(),
            [Fact("overdue", "Overdue", "COUNT", rows.Count(x => x.Due < asOf)), Fact("soon", $"Due within {EmergencyReviews.WarnDays} days", "COUNT", rows.Count(x => x.Due >= asOf && x.Due <= asOf.AddDays(EmergencyReviews.WarnDays)))],
            $"A drill is due {EmergencyReviews.DrillDays} days after the last and a plan review {EmergencyReviews.PlanDays} days after; one never recorded is shown as due now. The number is days from the as-of date.",
            rows.Count == 0 ? "No property has a plan on file." : null,
            Rows("Soonest first", ["Days"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Code}-{x.What}", $"{x.What}, {name(x.Code)}, {Day(x.Due)}", "COUNT", [x.Due.DayNumber - asOf.DayNumber]))));
    }

    /// <summary>How many more must be trained for the share to reach the floor.</summary>
    private static int StillToTrain(TrainingRow t) => Math.Max(0, (int)Math.Ceiling(t.RoleCount * LicenceReviews.CoverageFloor) - t.TrainedCount);

    public static ToolResultData TrainingFloor(IReadOnlyList<TrainingRow> training, Func<string, string> name)
    {
        var rows = training.Select(t => (Row: t, More: StillToTrain(t))).Where(x => x.More > 0)
            .OrderByDescending(x => x.More).ThenBy(x => x.Row.PropertyCode, StringComparer.Ordinal).ThenBy(x => x.Row.CourseCode, StringComparer.Ordinal).ToList();
        return ReviewResult("training-floor", new Dictionary<string, decimal>(),
            [Fact("people", "Places to train", "COUNT", rows.Sum(x => x.More)), Fact("courses", "Property courses below the floor", "COUNT", rows.Count)],
            $"To reach {N0(LicenceReviews.CoverageFloor * 100m)}% of the role at each property, a starting value. One person short on two courses counts twice.",
            rows.Count == 0 ? "Every course is at the floor." : null,
            Rows("To train", ["People"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Row.PropertyCode}-{x.Row.CourseCode}",
                $"{ReviewCatalog.Words(x.Row.CourseCode)}, {name(x.Row.PropertyCode)}", "COUNT", [x.More]))));
    }

    public static ToolResultData SignOffReady(LicenceFacts facts, DateOnly asOf, Func<string, string> name)
    {
        var codes = facts.Licences.Select(l => l.PropertyCode).Concat(facts.Training.Select(t => t.PropertyCode)).Distinct();
        var rows = codes.Select(code => (Code: code,
                Expired: facts.Licences.Count(l => l.PropertyCode == code && l.ExpiryDate < asOf),
                Courses: facts.Training.Count(t => t.PropertyCode == code && StillToTrain(t) > 0),
                Rules: facts.Rules.Count(r => r.AnchorPropertyCode == code && r.AssessedDate is null && r.EffectiveDate <= asOf)))
            .OrderByDescending(x => x.Expired + x.Courses + x.Rules).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        var ready = rows.Count(x => x.Expired + x.Courses + x.Rules == 0);
        return ReviewResult("sign-off-ready", new Dictionary<string, decimal>(),
            [Fact("ready", "Properties with nothing outstanding", "COUNT", ready), Fact("not", "With something outstanding", "COUNT", rows.Count - ready)],
            "Expired licences, courses below the floor and rule changes in force and not assessed. Nothing outstanding here is not a legal opinion; a person signs off.",
            rows.Count == 0 ? "No licence or training is recorded." : null,
            Rows("Outstanding", ["Expired", "Courses", "Rules"], rows.Where(x => x.Expired + x.Courses + x.Rules > 0).Take(ReviewToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.Code, name(x.Code), "COUNT", [x.Expired, x.Courses, x.Rules]))));
    }
}
