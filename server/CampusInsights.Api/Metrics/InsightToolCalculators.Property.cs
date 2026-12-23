using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the property, finance and why-NOI tools.</summary>
public static partial class ToolCalculators
{
    private static decimal HalfUp(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static ToolResultData FunnelLeak(IReadOnlyList<PropertyFunnel> all, Guid? propertyId, ToolChooserData chooser)
    {
        var row = all.FirstOrDefault(p => p.Row.PropertyId == propertyId)?.Row;
        var stages = new[]
        {
            (Key: "apply", Name: "Prospect to application", Of: (Func<FunnelRow, decimal>)(r => r.EligibleProspects), Through: (Func<FunnelRow, decimal>)(r => r.ProspectsWithApplication)),
            (Key: "lease", Name: "Application to lease", Of: r => r.EligibleApplications, Through: r => r.ApplicationsWithLease),
        };
        var lines = stages.Select(s =>
        {
            var scope = Fraction(all.Sum(p => s.Through(p.Row)), all.Sum(p => s.Of(p.Row)));
            var own = row is null ? null : Fraction(s.Through(row), s.Of(row));
            decimal? lost = row is not null && own is not null && scope is { } rate ? Math.Round(rate * s.Of(row) - s.Through(row), 1, MidpointRounding.AwayFromZero) : null;
            return (s.Key, s.Name, Own: own, Scope: scope, Lost: lost);
        }).ToList();
        var worst = lines.Where(l => l.Lost > 0m).OrderByDescending(l => l.Lost).FirstOrDefault();
        return Insight("funnel-leak", new Dictionary<string, decimal>(),
            [.. lines.SelectMany(l => new[] { Fact(l.Key, l.Name + ", here", "PERCENT", l.Own), Fact(l.Key + "-scope", l.Name + ", all shown", "PERCENT", l.Scope), Fact(l.Key + "-short", l.Name + ", cases short", "NUMBER", l.Lost) })],
            "Cases whose window has passed, in the recent cohort. Cases short is the rate across the properties shown applied here, less what got through; below zero is ahead.",
            row is null ? "There is no funnel for this property." : worst.Name is null ? "No stage is behind the rate across the properties shown." : $"{worst.Name} loses most: {N1(worst.Lost!.Value)} cases short.",
            choosers: [chooser]);
    }

    public static ToolResultData OfflineCost(IReadOnlyList<PropertyOccupancy> properties, MetricValue rent, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var months = Typed(inputs, "months") ?? ScenarioParameters.TermMonths;
        var offline = properties.Where(p => p.Metrics.OfflineBeds.Value > 0m).Select(p => (p.PropertyId, p.PropertyName, Beds: p.Metrics.OfflineBeds.Value!.Value))
            .OrderByDescending(x => x.Beds).ThenBy(x => x.PropertyName, StringComparer.Ordinal).ToList();
        var known = properties.Any(p => p.Metrics.OfflineBeds.Value is not null);
        var beds = offline.Sum(x => x.Beds);
        return Insight("offline-cost", inputs,
            [Fact("beds", "Beds out of use", "BEDS", known ? beds : null), Fact("rent", "Average rent a month", "CURRENCY", rent.Value),
                Fact("cost", "Rent not earned", "CURRENCY", known && rent.Value is { } r ? HalfUp(beds * r * months) : null)],
            "Offline beds times the average contractual rent shown times the months. It assumes each bed would have been leased at that rent.",
            !known ? "There is no bed count." : offline.Count == 0 ? "No bed is out of use." : $"Start with {offline[0].PropertyName}: {N0(offline[0].Beds)} beds.",
            Rows("By property", ["Rent not earned"], rent.Value is not { } each ? [] : offline.Take(InsightToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.PropertyId.ToString("D"), $"{x.PropertyName} ({N0(x.Beds)} beds)", "CURRENCY", [HalfUp(x.Beds * each * months)]))),
            [new ToolInputValueData("months", months, !inputs.ContainsKey("months"))], currency: currency);
    }

    public static ToolResultData PlanRunway(PricingData? sheet, DateOnly asOf, ToolChooserData chooser)
    {
        var plans = (sheet?.FloorPlans ?? []).Select(f => (Plan: f, Left: f.NextYearSignedPercent is { } signed ? (decimal?)Math.Max(0m, Math.Round(f.TotalBeds * (1m - signed / 100m), MidpointRounding.AwayFromZero)) : null,
            Days: f.SoldOutDate is { } d ? (decimal?)(d.DayNumber - asOf.DayNumber) : null)).OrderByDescending(x => x.Left).ThenBy(x => x.Plan.FloorPlanName, StringComparer.Ordinal).ToList();
        var known = plans.Where(x => x.Left is not null).ToList();
        var slowest = known.FirstOrDefault(x => x.Left > 0m && x.Days is null);
        return Insight("plan-runway", new Dictionary<string, decimal>(),
            [Fact("open", "Beds still open", "BEDS", known.Count == 0 ? null : known.Sum(x => x.Left!.Value)), Fact("undated", "Plans with no sell-out date", "COUNT", plans.Count == 0 ? null : plans.Count(x => x.Days is null && x.Left != 0m))],
            (sheet is null ? "" : $"For {sheet.NextYearName}. ") + "Beds less the share signed. A sell-out date is the page's own estimate from the pace so far; a blank one means it gives none.",
            plans.Count == 0 ? "No floor plan is listed." : slowest.Plan is null ? "Every open plan has a sell-out date." : $"{slowest.Plan.FloorPlanName} has no sell-out date: {N0(slowest.Left!.Value)} beds open.",
            Rows("By floor plan", ["Beds open", "Days to sell out"], plans.Take(InsightToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.Plan.FloorPlanCode, x.Plan.FloorPlanName, "COUNT", [x.Left, x.Days]))),
            choosers: [chooser]);
    }

    public static ToolResultData CapacityCheck(PropertyStructureData? structure, MetricValue? counted, ToolChooserData chooser)
    {
        decimal? capacity = structure?.BedCapacity, sites = structure is { Sites.Count: > 0 } ? structure.Sites.Sum(s => s.BedCount) : null, beds = counted?.Value;
        return Insight("capacity-check", new Dictionary<string, decimal>(),
            [Fact("capacity", "Bed capacity", "BEDS", capacity), Fact("sites", "Beds across sites", "BEDS", sites), Fact("counted", "Beds in inventory", "BEDS", beds),
                Fact("site-gap", "Sites less capacity", "NUMBER", sites - capacity), Fact("count-gap", "Inventory less capacity", "NUMBER", beds - capacity)],
            "The property record's capacity, the sum of its sites and the latest inventory snapshot. Any difference is for the record's owner to settle.",
            structure is null ? "No property is chosen." : sites is null ? "No site is recorded." : sites == capacity && (beds is null || beds == capacity) ? "They agree." : "They do not agree.",
            Rows("Sites", ["Beds"], (structure?.Sites ?? []).Take(InsightToolParameters.ListLimit).Select(s => new ToolTableRowData(s.SiteName, s.SiteName, "BEDS", [s.BedCount]))),
            choosers: [chooser]);
    }

    /// <summary>Targets hold percentages from 0 to 100; <paramref name="now"/> gives each measure's figure as the pages do (a percentage as a fraction).</summary>
    public static ToolResultData TargetSanity(IReadOnlyList<PropertyTargetData> targets, IReadOnlyDictionary<string, decimal?> now, ToolChooserData chooser, string? currency)
    {
        var latest = targets.Where(t => t.StatusCode is "APPROVED" or "PROPOSED").GroupBy(t => t.MetricCode)
            .Select(g => g.OrderByDescending(t => t.AcademicYearCode, StringComparer.Ordinal).ThenByDescending(t => t.ProposedAtUtc).First())
            .OrderBy(t => t.MetricName, StringComparer.Ordinal).ToList();
        var rows = latest.Select(t =>
        {
            decimal target = t.Unit == "PERCENT" ? t.TargetValue / 100m : t.TargetValue;
            var at = now.GetValueOrDefault(t.MetricCode);
            return new ToolTableRowData(t.TargetId.ToString("D"), $"{t.MetricName}, {t.AcademicYearCode} ({t.StatusCode.ToLowerInvariant()})", t.Unit, [target, at, target - at]);
        }).ToList();
        return Insight("target-sanity", new Dictionary<string, decimal>(),
            [Fact("targets", "Targets checked", "COUNT", latest.Count), Fact("waiting", "Waiting for a decision", "COUNT", latest.Count(t => t.StatusCode == "PROPOSED"))],
            "The latest target on each measure. Now is today's physical occupancy, the term's preleasing, and NOI over the last twelve complete months. A target for a later year is not a forecast of it.",
            latest.Count == 0 ? "No target is set." : "The last column is what is left between now and each target.",
            Rows("Target and now", ["Target", "Now", "Still to go"], rows), choosers: [chooser], currency: currency);
    }

    public static ToolResultData RecordExpiry(IReadOnlyList<PropertyDocumentData> documents, DateOnly asOf, ToolChooserData chooser, IReadOnlyDictionary<string, decimal> inputs)
    {
        var days = Typed(inputs, "days") ?? InsightToolParameters.ExpiryDays;
        var dated = documents.Where(d => d.ValidToDate is not null).Select(d => (Document: d, Left: d.ValidToDate!.Value.DayNumber - asOf.DayNumber))
            .Where(x => x.Left <= days).OrderBy(x => x.Left).ThenBy(x => x.Document.Title, StringComparer.Ordinal).ToList();
        return Insight("record-expiry", inputs,
            [Fact("expired", "Expired", "COUNT", documents.Count == 0 ? null : dated.Count(x => x.Left < 0)), Fact("soon", "Running out", "COUNT", documents.Count == 0 ? null : dated.Count(x => x.Left >= 0))],
            "Records with an end date, past it or within the days shown. A record with no end date is not listed. This reads the register, not the documents.",
            documents.Count == 0 ? "No document is recorded." : dated.Count == 0 ? "None is expired or running out." : $"Start with {dated[0].Document.Title}.",
            Rows("Days left (below zero is past)", ["Days"], dated.Take(InsightToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Document.ReferenceCode, x.Document.Title, "NUMBER", [x.Left]))),
            [new ToolInputValueData("days", days, !inputs.ContainsKey("days"))], [chooser]);
    }

    public static ToolResultData NoiRunRate(IReadOnlyList<FinanceMonth> months, FinancePeriod period, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var recent = (int)(Typed(inputs, "recentMonths") ?? InsightToolParameters.RunRateMonths);
        var actual = months.Where(m => m.Noi is not null).OrderBy(m => m.MonthStart).ToList();
        var used = actual.TakeLast(recent).ToList();
        decimal? toDate = actual.Count == 0 ? null : actual.Sum(m => m.Noi!.Value), average = used.Count == 0 ? null : HalfUp(used.Sum(m => m.Noi!.Value) / used.Count);
        var left = 12 - period.ToMonth.Month;
        var budget = actual.Count > 0 && actual.All(m => m.BudgetNoi is not null) ? actual.Sum(m => m.BudgetNoi!.Value) : (decimal?)null;
        return Insight("noi-run-rate", inputs,
            [Fact("to-date", "NOI to date", "CURRENCY", toDate), Fact("budget", "Budget for the same months", "CURRENCY", budget), Fact("average", "Recent average a month", "CURRENCY", average),
                Fact("left", "Months left", "COUNT", left), Fact("year-end", "Year end at this rate", "CURRENCY", toDate + average * left)],
            "NOI for the months so far plus the recent monthly average for each month left in the calendar year. It takes no account of the season or the lease cycle, so it is not a forecast.",
            used.Count == 0 ? "There is no actual NOI." : $"From {used.Count} recent months.",
            used: [new ToolInputValueData("recentMonths", recent, !inputs.ContainsKey("recentMonths"))], currency: currency);
    }

    public static ToolResultData MonthBrief(IReadOnlyList<FinanceMonth> months, string currency)
    {
        var closed = months.Where(m => m.StatusCode is PeriodStatuses.Closed or PeriodStatuses.Restated && m.Noi is not null).MaxBy(m => m.MonthStart);
        var draft = closed is null ? null : string.Join("\n", new[]
        {
            $"{Month(closed.MonthStart)} ({closed.StatusCode!.ToLowerInvariant()})",
            closed.Revenue is { } r ? $"Revenue: {Money(r, currency)}." : null,
            closed.Expenses is { } e ? $"Expenses: {Money(e, currency)}." : null,
            $"Net operating income: {Money(closed.Noi!.Value, currency)}.",
            closed.BudgetNoi is { } b ? $"Against budget: {Money(Math.Abs(closed.Noi!.Value - b), currency)} {(closed.Noi.Value >= b ? "above" : "below")} {Money(b, currency)}." : "There is no budget for the month.",
        }.Where(x => x is not null));
        return Insight("month-brief", new Dictionary<string, decimal>(),
            [Fact("revenue", "Revenue", "CURRENCY", closed?.Revenue), Fact("expenses", "Expenses", "CURRENCY", closed?.Expenses), Fact("noi", "Net operating income", "CURRENCY", closed?.Noi),
                Fact("gap", "Against budget", "CURRENCY", closed?.Noi - closed?.BudgetNoi)],
            "The latest closed month in the period. Fixed sentences from the ledger; add the reasons yourself.",
            closed is null ? "No month in the period is closed." : null, currency: currency, draft: draft);
    }

    public static ToolResultData AccountWhatIf(AccountRow? account, decimal? noi, string currency, ToolChooserData chooser, IReadOnlyDictionary<string, decimal> inputs)
    {
        var percent = Typed(inputs, "changePercent");
        decimal? change = account is not null && percent is { } p ? HalfUp(account.Actual * p / 100m) : null;
        // More revenue helps NOI; more concession or expense takes from it.
        var effect = account?.NoiClassCode == NoiClasses.Revenue ? change : -change;
        return Insight("account-whatif", inputs,
            [Fact("actual", "Account to date", "CURRENCY", account?.Actual), Fact("change", "Change", "CURRENCY", change), Fact("noi", "NOI now", "CURRENCY", noi), Fact("after", "NOI after", "CURRENCY", noi + effect)],
            "The change applies to the amount to date. An account outside net operating income does not move it.",
            account is null ? "No account has actuals." : percent is null ? "Enter a change to see it." : null,
            choosers: [chooser], currency: currency);
    }

    public static ToolResultData PerBed(Guid? propertyId, IReadOnlyList<FinancePropertyResult> finance, IReadOnlyList<PropertyOccupancy> beds, string currency, ToolChooserData chooser)
    {
        var rentable = beds.Where(b => b.Metrics.RentableBeds.Value > 0m).ToDictionary(b => b.PropertyId, b => b.Metrics.RentableBeds.Value!.Value);
        var with = finance.Where(f => f.HasData && f.Revenue.Value is not null && f.Noi.Value is not null && rentable.ContainsKey(f.Property.PropertyId)).ToList();
        var own = with.Where(f => f.Property.PropertyId == propertyId).ToList();
        decimal? Each(IReadOnlyList<FinancePropertyResult> of, Func<FinancePropertyResult, decimal> value) =>
            of.Count == 0 ? null : HalfUp(of.Sum(value) / of.Sum(f => rentable[f.Property.PropertyId]));
        ToolTableRowData PerBedLine(string key, string label, Func<FinancePropertyResult, decimal> value)
        {
            decimal? here = Each(own, value), all = Each(with, value);
            return new ToolTableRowData(key, label, "CURRENCY", [here, all, here - all]);
        }
        var rows = new[] { PerBedLine("revenue", "Revenue a bed", f => f.Revenue.Value!.Value), PerBedLine("cost", "Cost a bed", f => f.Revenue.Value!.Value - f.Noi.Value!.Value), PerBedLine("noi", "NOI a bed", f => f.Noi.Value!.Value) };
        return Insight("per-bed", new Dictionary<string, decimal>(),
            [Fact("noi", "NOI a rentable bed", "CURRENCY", rows[2].Values[0]), Fact("portfolio", "All shown", "CURRENCY", rows[2].Values[1])],
            "Year to the last complete month over today's rentable beds. Cost is revenue less NOI. All shown is the sum of amounts over the sum of beds, this property included.",
            own.Count == 0 ? "This property has no figures and bed count to compare." : null,
            Rows("Here and all shown", ["Here", "All shown", "Difference"], rows), choosers: [chooser], currency: currency);
    }

    private static List<NoiTreeNode> Categories(NoiTreeNode? tree) => tree is null ? [] : tree.Children.SelectMany(s => s.Children).OrderBy(c => c.Impact).ThenBy(c => c.Label, StringComparer.Ordinal).ToList();

    /// <summary>The categories of the NOI tree, the most adverse first.</summary>
    public static IReadOnlyList<NoiTreeNode> NoiBranches(NoiTreeNode? tree) => Categories(tree);

    public static ToolResultData NoiBranch(NoiTreeNode? branch, string currency, ToolChooserData chooser)
    {
        static string Side(decimal impact) => impact >= 0m ? "raised" : "lowered";
        var properties = (branch?.Children ?? []).Take(3).ToList();
        var draft = branch is null ? null : string.Join("\n", new[] { $"{branch.Label}: {Side(branch.Impact)} NOI by {Money(Math.Abs(branch.Impact), currency)} against budget ({Money(branch.Actual, currency)} against {Money(branch.Budget, currency)})." }
            .Concat(properties.Select(p => $"- {p.Label}: {Side(p.Impact)} it by {Money(Math.Abs(p.Impact), currency)}{(p.Children.Count > 0 ? $", most through {p.Children[0].Label}" : "")}.")));
        return Insight("noi-branch", new Dictionary<string, decimal>(),
            [Fact("impact", "Effect on NOI", "CURRENCY", branch?.Impact), Fact("actual", "Actual", "CURRENCY", branch?.Actual), Fact("budget", "Budget", "CURRENCY", branch?.Budget)],
            "The measured difference from the approved budget, with the three largest properties. It says where, never why.",
            branch is null ? "There is no approved budget for these months." : branch.OwnerRole is { } owner ? $"Answered for by: {owner}." : null,
            Rows("By property", ["Effect on NOI"], (branch?.Children ?? []).Take(InsightToolParameters.ListLimit).Select(p => new ToolTableRowData(p.Label, p.Label, "CURRENCY", [p.Impact]))),
            choosers: [chooser], currency: currency, draft: draft);
    }

    public static ToolResultData NoiRecover(NoiTreeNode? tree, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var share = Typed(inputs, "sharePercent") ?? InsightToolParameters.RecoverPercent;
        var adverse = Categories(tree).Where(c => c.Impact < 0m).ToList();
        decimal? back = tree is null ? null : adverse.Sum(c => HalfUp(-c.Impact * share / 100m));
        return Insight("noi-recover", inputs,
            [Fact("variance", "NOI less budget", "CURRENCY", tree?.Impact), Fact("adverse", "Adverse categories", "CURRENCY", tree is null ? null : -adverse.Sum(c => c.Impact)),
                Fact("back", "Recovered", "CURRENCY", back), Fact("after", "NOI less budget after", "CURRENCY", tree?.Impact + back)],
            "The same share of every category that lowered NOI against budget. Whether any of it can be recovered is not known.",
            tree is null ? "There is no approved budget for these months." : adverse.Count == 0 ? "No category lowered NOI." : $"Most is in {adverse[0].Label}.",
            Rows("By category", ["Adverse", "Recovered"], adverse.Take(InsightToolParameters.ListLimit).Select(c => new ToolTableRowData(c.Label, c.Label, "CURRENCY", [-c.Impact, HalfUp(-c.Impact * share / 100m)]))),
            [new ToolInputValueData("sharePercent", share, !inputs.ContainsKey("sharePercent"))], currency: currency);
    }
}
