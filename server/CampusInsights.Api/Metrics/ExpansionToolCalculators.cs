using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the tools over the expansion data, all untuned (docs/kpi-fixtures.md section 39).</summary>
public static class ExpansionToolParameters
{
    /// <summary>The demonstration holds one currency; the review records carry no code of their own.</summary>
    public const string Currency = "USD";
    public const int DefaultInstalments = 3;
    public const int FirstInstalmentDays = 14;
    public const decimal DefaultTurnsPerDay = 4m;
    public const decimal DefaultReductionPercent = 10m;
    public const decimal DefaultHourlyRate = 28m;
    public const decimal DefaultHireCost = 55_000m;
    public const decimal OvertimeMultiplier = 1.5m;
    public const decimal FullTimeWeeklyHours = 40m;
}

/// <summary>The tools over pricing, collections, turns, equipment, contracts, utilities, market, debt and staffing: arithmetic and fixed sentences over records the scoped readers returned.</summary>
public static partial class ToolCalculators
{
    private static ToolInputValueData Used(string key, decimal? value, IReadOnlyDictionary<string, decimal> inputs) => new(key, value, !inputs.ContainsKey(key));

    public static ToolResultData RateCheck(FloorPlanPricing? plan, string currency, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var listed = plan?.NextRate ?? plan?.CurrentRate;
        var proposed = Typed(inputs, "proposedRate") ?? listed;
        decimal? yearly = plan is null || proposed is null || listed is null ? null : (proposed.Value - listed.Value) * plan.TotalBeds * 12m;
        decimal? premium = plan?.CompAverage is > 0m && proposed is not null ? (proposed.Value - plan.CompAverage.Value) / plan.CompAverage.Value : null;
        var working = new List<string>();
        if (plan is { CompLow: { } low, CompHigh: { } high }) working.Add($"Surveyed comparables run from {Money(low, currency)} to {Money(high, currency)} a month.");
        if (yearly is not null) working.Add($"{N0(plan!.TotalBeds)} beds times the difference from the listed {Money(listed!.Value, currency)}, for twelve months.");
        if (plan?.CurrentRate is { } now && proposed is { } p && !PricingPosition.WithinChangeLimit(now, p))
            working.Add($"This is more than {N1(PricingParameters.MaxChangePercent)}% from this year's {Money(now, currency)}, so it cannot be proposed on the pricing page.");
        return new ToolResultData("rate-check", inputs.Count > 0, currency, [Used("proposedRate", proposed, inputs)],
            [
                Fact("yearly", "Rent change a year, all beds let", "CURRENCY", yearly),
                Fact("premium", "Against the comparable average", "PERCENT", premium),
                Fact("listed", "Listed for next year", "CURRENCY", listed),
                Fact("market", "Comparable average", "CURRENCY", plan?.CompAverage),
                Fact("signed", "Signed for next year so far", "PERCENT", plan?.NextYearSignedPercent / 100m),
                Fact("fill", "Projected fill at the listed rent", "PERCENT", plan?.ProjectedFillPercent / 100m),
            ],
            null, null, working,
            "It assumes every bed lets at the new rate and says nothing about how demand would respond. Proposing a rate is done on the pricing page and needs a second person.",
            plan is null ? "There is no floor plan to check." : premium is { } m ? $"{plan.FloorPlanName} at this rate is {Percent(Math.Abs(m))} {(m >= 0m ? "above" : "below")} the comparable average." : null,
            Choosers: choosers);
    }

    public static ToolResultData PaymentPlan(CollectionAccountData? account, DateOnly asOf, string currency, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var count = (int)(Typed(inputs, "instalments") ?? ExpansionToolParameters.DefaultInstalments);
        decimal? each = account is null ? null : Math.Floor(account.PastDue / count * 100m) / 100m;
        string? draft = null;
        if (account is not null)
        {
            var first = asOf.AddDays(ExpansionToolParameters.FirstInstalmentDays);
            var lines = new List<string> { $"Payment plan for account {account.AccountCode}, unit {account.UnitCode}: {Money(account.PastDue, currency)} past due." };
            for (var i = 0; i < count; i++)
                lines.Add($"{Day(first.AddMonths(i))}: {Money(i == count - 1 ? account.PastDue - each!.Value * (count - 1) : each!.Value, currency)}");
            lines.Add(account.HasGuarantor ? "A guarantor is on file." : "No guarantor is on file.");
            draft = string.Join("\n", lines);
        }
        return new ToolResultData("payment-plan", inputs.Count > 0, currency, [Used("instalments", count, inputs)],
            [
                Fact("each", "Each instalment", "CURRENCY", each),
                Fact("past-due", "Past due", "CURRENCY", account?.PastDue),
                Fact("oldest", "Days the oldest charge is overdue", "COUNT", account?.OldestDays),
            ],
            null, null, [],
            "Equal monthly instalments of what is past due now, with no interest or fees; the last takes the odd cents. Nothing is recorded: log the promise on the collections page.",
            account is null ? "No account is past due here." : $"{N0(count)} payments clear {Money(account.PastDue, currency)}.", draft, choosers);
    }

    public static ToolResultData MoveInPlan(TurnBoardData? board, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var perDay = Typed(inputs, "perDay") ?? ExpansionToolParameters.DefaultTurnsPerDay;
        var waiting = (board?.Items ?? []).Where(i => i.StageCode != TurnRisk.Ready).OrderBy(i => i.MoveInDate).ToList();
        var missed = 0;
        var working = new List<string>();
        var due = 0;
        foreach (var group in waiting.GroupBy(i => (i.MoveInDate, i.DaysToMoveIn)))
        {
            due += group.Count();
            var capacity = (int)Math.Floor(perDay * Math.Max(0, group.Key.DaysToMoveIn));
            missed = Math.Max(missed, due - capacity);
            working.Add($"{Day(group.Key.MoveInDate)}: {N0(due)} units to have ready by then, {N0(capacity)} possible.");
        }
        return new ToolResultData("move-in", inputs.Count > 0, null, [Used("perDay", perDay, inputs)],
            [
                Fact("missed", "Units that would miss their move-in", "COUNT", board is null ? null : missed),
                Fact("waiting", "Units not yet ready", "COUNT", board is null ? null : waiting.Count),
                Fact("late", "Already late", "COUNT", board?.Late),
                Fact("next", "Days to the next move-in", "COUNT", waiting.Count == 0 ? null : waiting[0].DaysToMoveIn),
            ],
            null, null, working.Take(6).ToList(),
            "Units are finished in move-in order at a steady number a day, every calendar day, whatever stage each is at. The data does not say how fast your crews are, so type your own.",
            board is null || waiting.Count == 0 ? "Nothing on the turn board is waiting." : missed == 0 ? $"At {N1(perDay)} a day every unit is ready in time." : $"At {N1(perDay)} a day, {Plural(missed, "unit misses", "units miss")} its move-in.",
            Choosers: choosers);
    }

    public static ToolResultData RepairOrReplace(EquipmentData? item, string currency, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var yearly = Typed(inputs, "yearlyRepair") ?? (item is null ? null : (decimal?)Math.Round(item.RepairCost / 2m, 2));
        var replacement = Typed(inputs, "replacementCost") ?? item?.ReplacementCost;
        decimal? years = yearly is > 0m && replacement is not null ? Math.Round(replacement.Value / yearly.Value, 1) : null;
        var draft = item is null ? null : string.Join("\n",
            $"{item.EquipmentCode} ({item.SystemCode.ToLowerInvariant()}), building {item.BuildingCode}, installed {item.InstallYear}.",
            $"Condition {item.ConditionScore} of 5, {Plural(item.Repairs, "repair", "repairs")} costing {Money(item.RepairCost, currency)} in 24 months.",
            $"Replacement estimate {Money(replacement!.Value, currency)}, planned for {item.ReplacementYear}.{(item.UnderWarranty ? " Still under warranty." : "")}");
        return new ToolResultData("repair-replace", inputs.Count > 0, currency, [Used("yearlyRepair", yearly, inputs), Used("replacementCost", replacement, inputs)],
            [
                Fact("years", "Years of repairs that equal a replacement", "SCORE", years, ZeroDenominator),
                Fact("yearly", "Repairs a year", "CURRENCY", yearly),
                Fact("replacement", "Replacement estimate", "CURRENCY", replacement),
                Fact("age", "Age in years", "COUNT", item?.AgeYears),
            ],
            null, null, item is { UnderWarranty: true } ? ["It is under warranty: check what the supplier owes before paying for a repair."] : [],
            "Replacement cost divided by a year of repairs, taken as half the last 24 months. It ignores downtime, energy use and the cost of money.",
            item is null ? "There is no equipment to check." : years is { } y ? $"A replacement costs the same as {N1(y)} years of repairs." : "No repairs in 24 months, so there is nothing to set against a replacement.",
            draft, choosers);
    }

    public static ToolResultData RenewalPrice(ContractRow? contract, string? propertyName, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        const string currency = ExpansionToolParameters.Currency;
        var change = Typed(inputs, "changePercent") ?? 0m;
        decimal? renewed = contract is null ? null : Math.Round(contract.AnnualValue * (1m + change / 100m), 2);
        var covered = contract is not null && contract.InsuranceExpiryDate >= asOf;
        var draft = contract is null ? null : string.Join("\n",
            $"{contract.VendorName}, {contract.CategoryCode.ToLowerInvariant().Replace('_', ' ')} at {propertyName}.",
            $"Now {Money(contract.AnnualValue, currency)} a year, ending {Day(contract.EndDate)}.",
            $"At {N1(change)}% it would be {Money(renewed!.Value, currency)} a year.",
            covered ? $"Insurance certificate valid to {Day(contract.InsuranceExpiryDate)}." : $"Insurance certificate lapsed on {Day(contract.InsuranceExpiryDate)}: ask for a new one first.");
        return new ToolResultData("renewal-price", inputs.Count > 0, currency, [Used("changePercent", change, inputs)],
            [
                Fact("renewed", "A year at the new price", "CURRENCY", renewed),
                Fact("difference", "Change a year", "CURRENCY", renewed - contract?.AnnualValue),
                Fact("days", "Days until it ends", "COUNT", contract is null ? null : contract.EndDate.DayNumber - asOf.DayNumber),
                Fact("current", "A year now", "CURRENCY", contract?.AnnualValue),
            ],
            null, null, contract is not null && !covered ? ["The insurance certificate has lapsed."] : [],
            "The annual value changed by the percentage. It ignores volume changes and one-off costs of switching vendor.",
            contract is null ? "There is no contract in view." : $"{contract.VendorName} ends {Day(contract.EndDate)}.", draft, choosers);
    }

    /// <summary>The readings are one meter's (a building and a utility).</summary>
    public static ToolResultData UtilitySaving(IReadOnlyList<UtilityRow> readings, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        const string currency = ExpansionToolParameters.Currency;
        var cut = Typed(inputs, "reductionPercent") ?? ExpansionToolParameters.DefaultReductionPercent;
        var year = readings.Where(r => r.MonthStartDate <= asOf && r.MonthStartDate > asOf.AddMonths(-12)).ToList();
        decimal? cost = year.Count == 0 ? null : year.Sum(r => r.Cost);
        decimal? used = year.Count == 0 ? null : year.Sum(r => r.Consumption);
        var estimated = year.Count(r => r.IsEstimated);
        return new ToolResultData("utility-saving", inputs.Count > 0, currency, [Used("reductionPercent", cut, inputs)],
            [
                Fact("saving", "Saved a year", "CURRENCY", cost * cut / 100m),
                Fact("units", "Units saved a year", "COUNT", used is null ? null : Math.Round(used.Value * cut / 100m, 0)),
                Fact("cost", "Cost, last 12 months", "CURRENCY", cost),
                Fact("estimated", "Months estimated, not read", "COUNT", year.Count == 0 ? null : estimated),
            ],
            null, null, year.Count == 0 ? [] : [$"{N0(year.Count)} months of readings, {Day(year.Min(r => r.MonthStartDate))} to {Day(year.Max(r => r.MonthStartDate))}."],
            "The last twelve months' cost less the percentage, at the prices paid then. Weather and occupancy are not adjusted for.",
            cost is null ? "There are no readings for this meter." : $"Using {N1(cut)}% less would save {Money(Math.Round(cost.Value * cut / 100m, 2), currency)} a year.", Choosers: choosers);
    }

    public static ToolResultData DemandCheck(EnrolmentRow? latest, int pipelineBeds, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var change = Typed(inputs, "enrolmentPercent") ?? 0m;
        var added = Typed(inputs, "newBeds") ?? pipelineBeds;
        decimal? Per(decimal beds, decimal students) => students > 0m ? Math.Round(beds * 100m / students, 1) : null;
        decimal? students = latest is null ? null : Math.Round(latest.Enrolment * (1m + change / 100m), 0);
        decimal? beds = latest is null ? null : latest.MarketBeds + added;
        var now = latest is null ? null : Per(latest.MarketBeds, latest.Enrolment);
        var then = students is null ? null : Per(beds!.Value, students.Value);
        return new ToolResultData("demand-check", inputs.Count > 0, null, [Used("enrolmentPercent", change, inputs), Used("newBeds", added, inputs)],
            [
                Fact("after", "Beds per 100 students after", "SCORE", then, ZeroDenominator),
                Fact("now", "Beds per 100 students now", "SCORE", now, ZeroDenominator),
                Fact("pipeline", "Beds in the pipeline", "COUNT", latest is null ? null : pipelineBeds),
            ],
            latest is null ? null : new ToolComparisonData($"Fall {latest.FallYear}", "With your changes",
                [Line("students", "Students", "COUNT", latest.Enrolment, students), Line("beds", "Beds in the market", "COUNT", latest.MarketBeds, beds)]),
            null, [],
            "Surveyed market beds over enrolment. The pipeline is every project listed for the campus, whatever its stage; a proposal may never be built.",
            now is null || then is null ? "There is no enrolment for this campus." : $"Beds per 100 students would go from {N1(now.Value)} to {N1(then.Value)}.", Choosers: choosers);
    }

    public static ToolResultData Refinance(LoanRow? loan, CovenantRow? test, string? propertyName, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        const string currency = ExpansionToolParameters.Currency;
        var rate = Typed(inputs, "ratePercent") ?? loan?.RatePercent;
        decimal? extra = loan is null || rate is null ? null : Math.Round(loan.Balance * (rate.Value - loan.RatePercent) / 100m, 2);
        decimal? service = test is null || extra is null ? null : test.TrailingDebtService + extra.Value;
        decimal? Cover(decimal? s) => test is not null && s is > 0m ? Math.Round(test.TrailingNoi / s.Value, 2) : null;
        var now = Cover(test?.TrailingDebtService);
        var then = Cover(service);
        decimal? limit = loan is { Balance: > 0m, MinimumDscr: > 0m } && test is not null
            ? Math.Round(loan.RatePercent + (test.TrailingNoi / loan.MinimumDscr - test.TrailingDebtService) / loan.Balance * 100m, 2) : null;
        return new ToolResultData("refinance", inputs.Count > 0, currency, [Used("ratePercent", rate, inputs)],
            [
                Fact("cover", "Cover at this rate", "SCORE", then),
                Fact("minimum", "Lender's minimum", "SCORE", loan?.MinimumDscr),
                Fact("limit", "Rate at which cover reaches it (%)", "SCORE", limit),
                Fact("cover-now", "Cover at the last test", "SCORE", now),
                Fact("extra", "Extra debt service a year", "CURRENCY", extra),
                Fact("balance", "Balance", "CURRENCY", loan?.Balance),
            ],
            null, null, loan is null ? [] : [$"{loan.LenderName}, {propertyName}: {N1(loan.RatePercent)}% now, matures {Day(loan.MaturityDate)}."],
            "Interest on the whole balance moves with the rate and nothing else changes. It is not a loan quote and ignores fees, amortisation and a new term.",
            then is null || loan is null ? "There is no covenant test to work from." : then >= loan.MinimumDscr ? $"Cover would be {then:0.00} times, above the {loan.MinimumDscr:0.00} minimum." : $"Cover would be {then:0.00} times, under the {loan.MinimumDscr:0.00} minimum.",
            Choosers: choosers);
    }

    /// <summary>The weeks are one role's at one property, newest first or not; the latest <see cref="WorkforceRiskParameters.OvertimeWeeks"/> are used.</summary>
    public static ToolResultData OvertimeOrHire(IReadOnlyList<StaffWeekRow> weeks, StaffPositionRow? position, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        const string currency = ExpansionToolParameters.Currency;
        var rate = Typed(inputs, "hourlyRate") ?? ExpansionToolParameters.DefaultHourlyRate;
        var hire = Typed(inputs, "hireCost") ?? ExpansionToolParameters.DefaultHireCost;
        var recent = weeks.OrderByDescending(w => w.WeekStartDate).Take(WorkforceRiskParameters.OvertimeWeeks).ToList();
        decimal? hours = recent.Count == 0 ? null : Math.Round(recent.Sum(w => w.OvertimeHours) / recent.Count, 1);
        decimal? yearly = hours is null ? null : Math.Round(hours.Value * 52m * rate * ExpansionToolParameters.OvertimeMultiplier, 0);
        var vacant = position is null ? (decimal?)null : position.BudgetedFte - position.FilledFte;
        return new ToolResultData("overtime-hire", inputs.Count > 0, currency, [Used("hourlyRate", rate, inputs), Used("hireCost", hire, inputs)],
            [
                Fact("overtime", "Overtime a year at this rate", "CURRENCY", yearly),
                Fact("hire", "One hire a year", "CURRENCY", hire),
                Fact("fte", "Overtime as full-time people", "SCORE", hours is null ? null : Math.Round(hours.Value / ExpansionToolParameters.FullTimeWeeklyHours, 1)),
                Fact("hours", "Overtime hours a week", "SCORE", hours),
                Fact("vacant", "Budgeted posts not filled", "SCORE", vacant),
            ],
            null, null, recent.Count == 0 ? [] : [$"Average of the last {recent.Count} weeks, paid at {ExpansionToolParameters.OvertimeMultiplier} times the rate."],
            "Pay rates and the cost of a hire are not in the data, so the starting values are stand-ins: type your own. Recruiting time and training are ignored.",
            yearly is null ? "There are no recorded weeks for this role." : yearly > hire ? $"At this level overtime costs more than a hire, by {Money(yearly.Value - hire, currency)} a year." : $"At this level overtime costs less than a hire, by {Money(hire - yearly.Value, currency)} a year.",
            Choosers: choosers);
    }
}
