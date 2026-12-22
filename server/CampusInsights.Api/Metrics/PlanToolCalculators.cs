using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values of the V5 planners. All untuned (docs/industry-expansion-v5-plan.md).</summary>
public static class PlanToolParameters
{
    public const decimal SellCostPercent = 2m;
    public const decimal YearsHeld = 5m;
    public const decimal IncomeGrowthPercent = 2m;
    public const decimal DiscountPercent = 8m;
}

/// <summary>The planners added by V5. Arithmetic over figures the scoped readers returned; nothing is written and nothing is recommended.</summary>
public static partial class ToolCalculators
{
    /// <summary>Selling today against holding for some years and selling then, both in today's money. Before debt and capital spending.</summary>
    public static ToolResultData HoldSell(string currency, MetricValue impliedCapRate, IReadOnlyDictionary<string, decimal> inputs)
    {
        var rate = Typed(inputs, "capRatePercent") / 100m ?? impliedCapRate.Value;
        var cost = Typed(inputs, "sellCostPercent") ?? PlanToolParameters.SellCostPercent;
        var years = (int)(Typed(inputs, "years") ?? PlanToolParameters.YearsHeld);
        var growth = Typed(inputs, "growthPercent") ?? PlanToolParameters.IncomeGrowthPercent;
        var discount = Typed(inputs, "discountPercent") ?? PlanToolParameters.DiscountPercent;
        var noi = impliedCapRate.HasValue ? impliedCapRate.Numerator : null;

        decimal? sellNow = null, income = null, saleLater = null, hold = null;
        if (noi is { } n && rate is > 0m)
        {
            var keep = 1m - cost / 100m;
            sellNow = Cents(n / rate.Value * keep);
            decimal yearly = n, factor = 1m, present = 0m;
            for (var i = 0; i < years; i++)
            {
                factor *= 1m + discount / 100m;
                present += yearly / factor;
                yearly *= 1m + growth / 100m;
            }
            income = Cents(present);
            saleLater = Cents(yearly / rate.Value * keep / factor);
            hold = income + saleLater;
        }

        var working = new List<string>();
        if (noi is null) working.Add("This needs twelve closed months of NOI and a value estimate, and this scope does not have both.");
        else if (sellNow is null) working.Add("The cap rate is not above zero, so no value follows from it.");
        else working.Add($"Trailing NOI {Money(noi.Value, currency)} at {N1(rate!.Value * 100m)}% less {N1(cost)}% selling cost is {Money(sellNow.Value, currency)}. Holding {N0(years)} years gives {Money(income!.Value, currency)} of income and {Money(saleLater!.Value, currency)} from a later sale, both in today's money.");

        return new ToolResultData("hold-sell", inputs.Count > 0, currency,
            [
                new ToolInputValueData("capRatePercent", rate is { } r ? Math.Round(r * 100m, 2) : null, !inputs.ContainsKey("capRatePercent")),
                new ToolInputValueData("sellCostPercent", cost, !inputs.ContainsKey("sellCostPercent")),
                new ToolInputValueData("years", years, !inputs.ContainsKey("years")),
                new ToolInputValueData("growthPercent", growth, !inputs.ContainsKey("growthPercent")),
                new ToolInputValueData("discountPercent", discount, !inputs.ContainsKey("discountPercent")),
            ],
            [
                Fact("sellNow", "Sell now", "CURRENCY", sellNow),
                Fact("income", "Income while held", "CURRENCY", income),
                Fact("saleLater", "Later sale", "CURRENCY", saleLater),
                Fact("hold", "Hold, then sell", "CURRENCY", hold),
                Fact("difference", "Holding less selling", "CURRENCY", hold - sellNow),
            ],
            null, null, working, "The same cap rate is used for both sales. Before debt, tax and capital spending; growth and discount rates are stand-ins. Not advice.",
            sellNow is null ? "Not enough data to compare." : hold >= sellNow ? "On these inputs holding is worth more than selling now." : "On these inputs selling now is worth more than holding.");
    }

    /// <summary>What a missed date is costing or may cost, one line a source. The lines are different kinds of thing and are never added.</summary>
    public static ToolResultData PenaltyExposure(DepositFacts? deposits, EnergyFacts? energy, LicenceFacts? licences, DateOnly asOf)
    {
        var facts = new List<ToolFactData>();
        if (deposits is not null)
        {
            var late = deposits.Deposits.Where(d => d.ReturnedDate is null && d.DeadlineDate < asOf).ToList();
            facts.Add(Fact("lateDeposits", "Deposits past their deadline", "COUNT", late.Count));
            facts.Add(Fact("lateHeld", "Held on those deposits", "CURRENCY", late.Sum(d => d.HeldAmount)));
        }
        if (energy is not null)
        {
            var year = energy.Years.Count == 0 ? 0 : energy.Years.Max(y => y.CalendarYear);
            facts.Add(Fact("energy", "Estimated energy penalty a year", "CURRENCY", energy.Years.Where(y => y.CalendarYear == year && y.LimitFromYear <= asOf.Year + EnergyReviews.WarnYears)
                .Sum(y => EnergyReviews.Penalty(EnergyReviews.Intensity(y.EnergyKbtu, y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt))));
        }
        if (licences is not null) facts.Add(Fact("licences", "Licences and certificates expired", "COUNT", licences.Licences.Count(l => l.ExpiryDate < asOf)));

        return Desk("penalty-exposure", new Dictionary<string, decimal>(), [], [.. facts], [],
            "Only the lines your role may read. Deadlines and energy limits are synthetic, the penalty is an estimate, and none of this is legal advice.",
            "Each line is a separate exposure and they are not added together.");
    }
}
