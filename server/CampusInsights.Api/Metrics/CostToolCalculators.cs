using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the tools over the V3 reviews, all untuned (docs/kpi-fixtures.md section 102).</summary>
public static class CostToolParameters
{
    public const decimal AppealReductionPercent = 8m;
    public const decimal AppealFeePercent = 20m;
    public const int AppealYears = 3;
    public const decimal ReceiptsDownPercent = 10m;
    public const int CashWeeks = 13;
    public const decimal DeductionsAvoidedPercent = 50m;
    public const decimal DamagePercent = 5m;
    public const decimal EnergyCutPercent = 10m;
    public const decimal RunwayDays = 90m;
    public const decimal ReplaceYears = 1m;
    public const decimal ExtraDays = 14m;
    public const decimal FallbackANight = 60m;
}

/// <summary>The tools over tax, cash, deals, agreements, emergencies, energy, licences, unit condition and openings. Arithmetic over records the scoped readers returned; nothing is written.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData AppealValueCheck(IReadOnlyList<TaxRow> assessments, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var reduction = Typed(inputs, "reductionPercent") ?? CostToolParameters.AppealReductionPercent;
        var fee = Typed(inputs, "feePercent") ?? CostToolParameters.AppealFeePercent;
        var open = assessments.Where(r => r.AppealDeadline >= asOf && r.FiledDate is null).ToList();
        var bills = open.Sum(TaxReviews.Bill);
        decimal? saving = open.Count == 0 ? null : open.Sum(r => TaxReviews.AppealValue(TaxReviews.Bill(r), reduction / 100m, fee / 100m, CostToolParameters.AppealYears));
        return Desk("appeal-value", inputs, [Used("reductionPercent", reduction, inputs), Used("feePercent", fee, inputs)],
            [Fact("open", "Assessments that can still be appealed", "COUNT", open.Count), Fact("bills", "Their expected bills", "CURRENCY", bills), Fact("saving", "Saved after fees, three years", "CURRENCY", saving)],
            [], "Assessments whose appeal date has not passed and have nothing filed. The reduction is your assumption, not a likely result.",
            open.Count == 0 ? "No appeal window is open." : $"A {N1(reduction)}% lower value would save {Money(saving!.Value, Usd)} over three years after fees.");
    }

    public static ToolResultData CashStress(IReadOnlyList<CashWeekRow> weeks, IReadOnlyDictionary<string, decimal> inputs)
    {
        var down = Typed(inputs, "receiptsDownPercent") ?? CostToolParameters.ReceiptsDownPercent;
        var ahead = weeks.GroupBy(w => w.PropertyCode).Select(g =>
        {
            var recent = g.OrderByDescending(w => w.WeekStart).Take(CostToolParameters.CashWeeks).ToList();
            var weekly = Math.Round(recent.Average(w => w.Receipts) * (1m - down / 100m) - recent.Average(w => w.Payments), 2);
            return (Now: recent[0].ClosingBalance, Later: recent[0].ClosingBalance + weekly * CostToolParameters.CashWeeks, Floor: recent[0].FloorBalance);
        }).ToList();
        decimal? now = ahead.Count == 0 ? null : ahead.Sum(a => a.Now);
        decimal? later = ahead.Count == 0 ? null : ahead.Sum(a => a.Later);
        var below = ahead.Count(a => a.Later < a.Floor);
        return Desk("cash-stress", inputs, [Used("receiptsDownPercent", down, inputs)],
            [Fact("now", "Cash now", "CURRENCY", now), Fact("later", "Cash in thirteen weeks", "CURRENCY", later), Fact("below", "Properties below their floor", "COUNT", below)],
            [], "The average week of the last thirteen repeated, with receipts lowered by your share. Tax bills and one-off items are not added.",
            later is { } l ? $"With receipts {N1(down)}% lower, cash in thirteen weeks would be {Money(l, Usd)}, with {N0(below)} properties below floor." : null);
    }

    public static ToolResultData DealPrice(IReadOnlyList<DealRow> deals, IReadOnlyDictionary<string, decimal> inputs)
    {
        var live = deals.Where(d => d.DirectionCode == "ACQUISITION" && d.StageCode is not ("CLOSED" or "DROPPED")).ToList();
        var asking = live.Sum(d => d.Price);
        var income = live.Sum(d => d.Price * d.CapRate);
        var rate = Typed(inputs, "capRatePercent") ?? (asking > 0m ? Math.Round(income / asking * 100m, 2) : (decimal?)null);
        decimal? value = rate is > 0m && live.Count > 0 ? Math.Round(income / (rate.Value / 100m), 0, MidpointRounding.AwayFromZero) : null;
        return Desk("deal-price", inputs, [Used("capRatePercent", rate, inputs)],
            [Fact("deals", "Acquisitions in progress", "COUNT", live.Count), Fact("asking", "Asking", "CURRENCY", asking), Fact("value", "Worth at your cap rate", "CURRENCY", value), Fact("gap", "Asking above that", "CURRENCY", asking - value)],
            [], "Each deal's income is its asking price times its quoted cap rate. It is a check on price, not a valuation.",
            value is { } v ? $"At a {N1(rate!.Value)}% cap rate the {N0(live.Count)} deals are worth {Money(v, Usd)} against {Money(asking, Usd)} asked." : "No acquisition is in progress.");
    }

    public static ToolResultData FeeAtRisk(IReadOnlyList<AgreementFeeRow> fees, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var avoided = Typed(inputs, "avoidPercent") ?? CostToolParameters.DeductionsAvoidedPercent;
        var year = fees.Where(x => x.MonthStart > asOf.AddMonths(-13)).ToList();
        var earned = year.Sum(x => x.BaseFee + x.IncentiveFee);
        var deducted = year.Sum(x => x.Deduction);
        var back = Math.Round(deducted * avoided / 100m, 2);
        return Desk("fee-at-risk", inputs, [Used("avoidPercent", avoided, inputs)],
            [Fact("fees", "Fees before deductions, a year", "CURRENCY", earned), Fact("deducted", "Deducted", "CURRENCY", deducted), Fact("back", "Kept by avoiding this share", "CURRENCY", back)],
            [], "The last twelve months of fees and deductions. Keeping a share assumes the measures behind it are met.",
            deducted == 0m ? "Nothing was deducted." : $"Avoiding {N1(avoided)}% of deductions would keep {Money(back, Usd)} a year.");
    }

    public static ToolResultData StormLoss(IReadOnlyList<ContinuityRow> plans, IReadOnlyDictionary<string, decimal> inputs)
    {
        var percent = Typed(inputs, "damagePercent") ?? CostToolParameters.DamagePercent;
        var damage = plans.Select(p => (Loss: Math.Round(p.InsuredValue * percent / 100m, 0, MidpointRounding.AwayFromZero), p.Deductible)).ToList();
        var total = damage.Sum(d => d.Loss);
        var kept = damage.Sum(d => EmergencyReviews.Retained(d.Loss, d.Deductible));
        return Desk("storm-loss", inputs, [Used("damagePercent", percent, inputs)],
            [Fact("sites", "Properties", "COUNT", plans.Count), Fact("damage", "Damage", "CURRENCY", total), Fact("kept", "Paid by us under deductibles", "CURRENCY", kept), Fact("insurer", "Above the deductibles", "CURRENCY", total - kept)],
            [], "The same share of insured value damaged at every property chosen. Cover, exclusions and limits are not modelled.",
            plans.Count == 0 ? null : $"At {N1(percent)}% damage, {Money(kept, Usd)} of {Money(total, Usd)} falls under the deductibles.");
    }

    public static ToolResultData EnergyPenalty(IReadOnlyList<EnergyYearRow> years, IReadOnlyDictionary<string, decimal> inputs)
    {
        var cut = Typed(inputs, "cutPercent") ?? CostToolParameters.EnergyCutPercent;
        var latestYear = years.Count == 0 ? 0 : years.Max(y => y.CalendarYear);
        var limited = years.Where(y => y.CalendarYear == latestYear && y.LimitIntensity is not null).ToList();
        decimal Charge(EnergyYearRow y, decimal share) => EnergyReviews.Penalty(EnergyReviews.Intensity(y.EnergyKbtu * (1m - share), y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt);
        var before = limited.Sum(y => Charge(y, 0m));
        var after = limited.Sum(y => Charge(y, cut / 100m));
        return Desk("energy-penalty", inputs, [Used("cutPercent", cut, inputs)],
            [Fact("properties", "Properties with a limit", "COUNT", limited.Count), Fact("before", "Estimated penalty now", "CURRENCY", before), Fact("after", "After the cut", "CURRENCY", after)],
            [], "The latest year's energy against each property's limit. The limits are synthetic and the penalty is an estimate.",
            limited.Count == 0 ? "No property chosen has a limit." : $"Using {N1(cut)}% less would take the estimate from {Money(before, Usd)} to {Money(after, Usd)}.");
    }

    public static ToolResultData LicenceRunway(LicenceFacts f, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var days = Typed(inputs, "days") ?? CostToolParameters.RunwayDays;
        var until = asOf.AddDays((int)days);
        var expired = f.Licences.Count(l => l.ExpiryDate < asOf);
        var due = f.Licences.Count(l => l.ExpiryDate >= asOf && l.ExpiryDate <= until);
        var train = f.Training.Sum(t => Math.Max(0, (int)Math.Ceiling(t.RoleCount * LicenceReviews.CoverageFloor) - t.TrainedCount));
        return Desk("licence-runway", inputs, [Used("days", days, inputs)],
            [Fact("expired", "Expired now", "COUNT", expired), Fact("due", "Expiring in this time", "COUNT", due), Fact("train", "People to train to the floor", "COUNT", train)],
            [], "Licences and certificates by expiry date, and staff training short of the coverage floor. Counts only, never names.",
            $"{N0(expired + due)} renewals to work in the next {N0(days)} days, counting those already expired.");
    }

    public static ToolResultData ReplaceBudget(IReadOnlyList<UnitConditionRow> units, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var years = Typed(inputs, "years") ?? CostToolParameters.ReplaceYears;
        var last = asOf.Year + (int)years - 1;
        var due = units.Where(u => ConditionReviews.DueYear(u.InstalledDate, asOf) <= last).ToList();
        return Desk("replace-budget", inputs, [Used("years", years, inputs)],
            [Fact("units", "Units due", "COUNT", due.Count), Fact("cost", "Cost", "CURRENCY", due.Sum(u => u.ReplacementCost)), Fact("poor", "Of them in poor condition", "COUNT", due.Count(u => u.ConditionCode == "POOR"))],
            [], "Furniture due by its age in the years chosen, at today's replacement cost.",
            due.Count == 0 ? "No furniture is due in that time." : $"{N0(due.Count)} units are due by {last}, costing {Money(due.Sum(u => u.ReplacementCost), Usd)}.");
    }

    public static ToolResultData OpeningSlip(OpeningFacts f, IReadOnlyDictionary<string, decimal> inputs)
    {
        var extra = (int)(Typed(inputs, "extraDays") ?? CostToolParameters.ExtraDays);
        var night = Typed(inputs, "nightlyCost") ?? CostToolParameters.FallbackANight;
        var opening = f.Items.GroupBy(i => i.PropertyCode).ToDictionary(g => g.Key, g => g.Min(i => i.OpeningDate), StringComparer.Ordinal);
        var late = f.Units.Where(u => u.ReadyDate is null && opening.ContainsKey(u.PropertyCode))
            .Select(u => (u.SignedBeds, Days: u.ForecastReadyDate.DayNumber + extra - opening[u.PropertyCode].DayNumber)).Where(x => x.Days > 0 && x.SignedBeds > 0).ToList();
        var beds = late.Sum(x => x.SignedBeds);
        var nights = late.Sum(x => x.SignedBeds * x.Days);
        return Desk("opening-slip", inputs, [Used("extraDays", extra, inputs), Used("nightlyCost", night, inputs)],
            [Fact("units", "Units not ready by the opening", "COUNT", late.Count), Fact("beds", "Signed beds affected", "COUNT", beds), Fact("nights", "Bed nights to cover", "COUNT", nights), Fact("cost", "Fallback housing", "CURRENCY", nights * night)],
            [], "Each unit's forecast ready date moved later by your days, against the planned opening. The nightly cost is your assumption.",
            beds == 0 ? "No signed bed is affected." : $"If the units slip {N0(extra)} more days, {N0(beds)} signed beds need {N0(nights)} nights, about {Money(nights * night, Usd)}.");
    }
}
