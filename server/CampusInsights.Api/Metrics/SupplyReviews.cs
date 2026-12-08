using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 33).</summary>
public static class SupplyParameters
{
    public const int RenewalWindowDays = 120;
    /// <summary>A purchase above this also needs <c>PLAN.APPROVE</c>.</summary>
    public const decimal PurchaseApprovalLimit = 50000m;
    public const decimal UtilityBandPercent = 15m;
    public const int UtilityMonths = 3;
}

/// <summary>Procurement and utilities (D5, D6). Every property in scope reports in one currency, so amounts are added.</summary>
public static class SupplyReviews
{
    /// <summary>The change from <paramref name="prior"/> as a ratio (0.2 is 20% more); null when there is nothing to compare with.</summary>
    public static decimal? Change(decimal current, decimal prior) => prior > 0 ? Math.Round((current - prior) / prior, 4, MidpointRounding.AwayFromZero) : null;

    public static bool OutsideBand(decimal? change) => change is { } c && Math.Abs(c) * 100 > SupplyParameters.UtilityBandPercent;

    /// <summary>The middle value; with an even count, halfway between the two in the middle.</summary>
    public static decimal Median(IReadOnlyList<decimal> values)
    {
        var sorted = values.Order().ToList();
        var n = sorted.Count;
        return n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2;
    }

    /// <summary>
    /// Why a utility's cost moved: price (what this year's use would have cost at last year's rate), occupancy (last year's use scaled by occupied beds) and use per occupied bed
    /// (the rest). The three add exactly to the change. Null when either year has no use or no occupied beds.
    /// </summary>
    public static (decimal Price, decimal Occupancy, decimal Use)? CostBridge(decimal thenCost, decimal thenUse, int thenBeds, decimal nowCost, decimal nowUse, int nowBeds)
    {
        if (thenUse <= 0 || nowUse <= 0 || thenBeds <= 0 || nowBeds <= 0) return null;
        var atThenRate = thenCost / thenUse * nowUse;
        var occupancy = thenCost * ((decimal)nowBeds / thenBeds - 1);
        return (nowCost - atThenRate, occupancy, atThenRate - thenCost - occupancy);
    }

    public static BuiltReview Contracts(ReviewPage page, ContractFacts f)
    {
        var window = page.AsOf.AddDays(SupplyParameters.RenewalWindowDays);
        var ending = f.Contracts.Where(c => (c.EndDate >= page.AsOf && c.EndDate <= window) || c.InsuranceExpiryDate < page.AsOf)
            .OrderBy(c => c.InsuranceExpiryDate < page.AsOf ? 0 : 1).ThenBy(c => c.EndDate).ToList();
        var toCheck = f.Invoices.Where(i => (!i.HasOrder || i.SharedReference) && page.Latest("INVOICE_CHECK", i.InvoiceCode) is null).OrderByDescending(i => i.ReceivedDate).ToList();
        var budget = f.Spend.Sum(s => s.Budget);
        var used = f.Spend.Sum(s => s.Invoiced + s.Committed);

        page.Figure("invoiced", "Invoiced this year", "CURRENCY", f.Spend.Sum(s => s.Invoiced));
        page.Figure("committed", "Ordered, not invoiced", "CURRENCY", f.Spend.Sum(s => s.Committed));
        page.Figure("used", "Of contract budget used", "PERCENT", budget > 0 ? used / budget : null);
        page.Figure("ending", "Contracts to act on", "COUNT", ending.Count, $"Ending within {SupplyParameters.RenewalWindowDays} days or without current insurance");

        page.Shape("BAR", "Invoiced and committed against budget", "No budget for this year.", "CURRENCY",
            f.Spend.Select(s => new ChartPoint(ReviewCatalog.Words(s.CategoryCode), (double)(s.Invoiced + s.Committed), Target: (double)s.Budget)));
        page.Chart("PARETO", "Vendor spend this year", "No invoices yet.",
            ReviewPage.Series("spend", "Invoiced", "CURRENCY", f.Vendors.Select(v => (v.VendorName, (decimal?)v.Spend))));
        page.Shape("RANGE", "Contract value a bed, across properties", "No contracts.", "CURRENCY",
            f.Contracts.Where(c => c.EndDate >= page.AsOf && page.Property(c.PropertyCode) is { Beds: > 0 }).GroupBy(c => c.CategoryCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
            {
                var perBed = g.Select(c => Math.Round(c.AnnualValue / page.Property(c.PropertyCode)!.Beds, 2)).ToList();
                return new ChartPoint(ReviewCatalog.Words(g.Key), (double)Median(perBed), Low: (double)perBed.Min(), High: (double)perBed.Max());
            }));
        page.Shape("TIMELINE", "Contracts ending in the next year", "No contract ends in the next year.", "COUNT",
            f.Contracts.Where(c => c.EndDate >= page.AsOf && c.EndDate <= page.AsOf.AddYears(1)).OrderBy(c => c.EndDate).Take(25)
                .Select(c => new ChartPoint($"{ReviewCatalog.Words(c.CategoryCode)}, {page.Name(c.PropertyCode)}", c.EndDate.DayNumber - c.StartDate.DayNumber,
                    Low: ReviewPage.Day(c.StartDate), High: ReviewPage.Day(c.EndDate))));
        page.Chart("LINE", "Days from invoice received to paid", "Nothing has been paid this year.",
            ReviewPage.Series("days", "Average days", "DAYS", f.Payments.OrderBy(p => p.MonthStartDate)
                .Select(p => (p.MonthStartDate.ToString("MMM yy", CultureInfo.InvariantCulture), GrowthReviews.Ratio(p.Days, p.Invoices, 1)))));

        page.RecordList("requests", "Purchase requests", ["PURCHASE_REQUEST"],
            [("Amount", "CURRENCY", r => r.Amount), ("Category", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? ""))], "No purchase requests.",
            (r, rule) => rule.To != ReviewStatus.Approved || (r.Amount ?? 0) <= SupplyParameters.PurchaseApprovalLimit || page.May(PermissionCodes.PlanApprove));
        page.List("contracts", "Contracts ending or uninsured", [("Contract", "TEXT"), ("Vendor", "TEXT"), ("Property", "TEXT"), ("Annual value", "CURRENCY"), ("Ends", "DATE"), ("Insured until", "DATE")],
            ending.Select(c => new ReviewLine(c.ContractCode, [c.ContractCode, c.VendorName, page.Name(c.PropertyCode), c.AnnualValue, c.EndDate, c.InsuranceExpiryDate],
                $"{ReviewCatalog.Words(c.CategoryCode)} contract with {c.VendorName}", page.Property(c.PropertyCode)?.PropertyId, Actions: ["start-renewal"])),
            "No contract needs action.");
        page.RecordList("renewals", "Renewals and tenders", ["CONTRACT_RENEWAL"], [("Route", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Decide by", "DATE", r => r.TargetDate)], "None under way.");
        page.List("invoices", "Invoices to check", [("Invoice", "TEXT"), ("Vendor", "TEXT"), ("Property", "TEXT"), ("Amount", "CURRENCY"), ("Received", "DATE"), ("Why", "TEXT")],
            toCheck.Select(i => new ReviewLine(i.InvoiceCode, [i.InvoiceCode, i.VendorName, page.Name(i.PropertyCode), i.Amount, i.ReceivedDate,
                    i.SharedReference ? "Vendor reference used twice" : "No purchase order"],
                $"Invoice {i.InvoiceCode}", page.Property(i.PropertyCode)?.PropertyId, Actions: ["check-invoice"])),
            "Every invoice matches an order.");
        var year = page.AsOf.Year;
        page.List("scorecard", "Vendor scorecard", [("Vendor", "TEXT"), ("Property", "TEXT"), ("Invoiced", "CURRENCY"), ("Invoices", "NUMBER"), ("Without an order", "NUMBER"), ("Days to pay", "NUMBER")],
            f.Scores.OrderByDescending(v => v.ToCheck).ThenByDescending(v => v.Spend).Select(v => new ReviewLine($"VEND-{v.VendorCode}-{v.PropertyCode}-{year}",
                [v.VendorName, page.Name(v.PropertyCode), v.Spend, v.Invoices, v.ToCheck, GrowthReviews.Ratio(v.PaidDays, v.Paid, 1)],
                $"{v.VendorName} at {page.Name(v.PropertyCode)}, {year}", page.Property(v.PropertyCode)?.PropertyId, Actions: ["review-vendor"])),
            "No vendor has invoiced this year.");
        page.RecordList("reviewed", "Scorecard reviews", ["VENDOR_REVIEW"], [("Outcome", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? ""))], "None recorded.");
        page.Command("request-purchase");
        return page.Build("Spend is this calendar year's invoices up to the as-of date; committed is ordered and not yet invoiced. A request above $50,000 needs a capital approver.");
    }

    public static BuiltReview Utilities(ReviewPage page, UtilityFacts f)
    {
        var readings = f.Readings;
        // The last complete month before the as-of date, so a part month is never compared with a whole one.
        var last = new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(-1);
        var from = last.AddMonths(-11);
        var year = readings.Where(r => r.MonthStartDate >= from && r.MonthStartDate <= last).ToList();
        var before = readings.Where(r => r.MonthStartDate >= from.AddMonths(-12) && r.MonthStartDate <= last.AddMonths(-12)).ToList();
        var recentFrom = last.AddMonths(1 - SupplyParameters.UtilityMonths);

        var flags = readings.GroupBy(r => (r.PropertyCode, r.BuildingCode, r.UtilityCode)).Select(g =>
        {
            var now = g.Where(r => r.MonthStartDate >= recentFrom && r.MonthStartDate <= last).ToList();
            var then = g.Where(r => r.MonthStartDate >= recentFrom.AddMonths(-12) && r.MonthStartDate <= last.AddMonths(-12)).ToList();
            var complete = now.Count == SupplyParameters.UtilityMonths && then.Count == SupplyParameters.UtilityMonths;
            return (g.Key.PropertyCode, g.Key.BuildingCode, g.Key.UtilityCode, Now: now.Sum(r => r.Consumption), Then: then.Sum(r => r.Consumption), Cost: now.Sum(r => r.Cost),
                Change: complete ? Change(now.Sum(r => r.Consumption), then.Sum(r => r.Consumption)) : null, Estimated: now.Count(r => r.IsEstimated));
        }).Where(x => OutsideBand(x.Change)).OrderByDescending(x => x.Change).ToList();

        var cost = year.Sum(r => r.Cost);
        page.Figure("cost", "Utility cost, 12 months", "CURRENCY", year.Count == 0 ? null : cost);
        page.Figure("change", "Against the year before", "PERCENT", Change(cost, before.Sum(r => r.Cost)));
        page.Figure("flags", "Outside the expected band", "COUNT", flags.Count, $"{SupplyParameters.UtilityMonths} months more than {SupplyParameters.UtilityBandPercent}% from last year");
        page.Figure("estimated", "Estimated readings", "PERCENT", year.Count == 0 ? null : (decimal)year.Count(r => r.IsEstimated) / year.Count);

        var months = Enumerable.Range(0, 12).Select(i => from.AddMonths(i)).ToList();
        string Label(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);
        decimal? Total(IReadOnlyList<UtilityRow> rows, DateOnly month)
        {
            var found = rows.Where(r => r.UtilityCode == "ELECTRIC" && r.MonthStartDate == month).ToList();
            return found.Count == 0 ? null : found.Sum(r => r.Consumption);
        }
        var band = SupplyParameters.UtilityBandPercent / 100;
        page.Shape("CONTROL", "Electricity used, against what last year suggests", "No readings.", "COUNT",
            months.Select(m =>
            {
                var (now, then) = (Total(year, m), Total(before, m.AddMonths(-12)));
                return new ChartPoint(Label(m), (double?)now, Low: (double?)(then * (1 - band)), High: (double?)(then * (1 + band)));
            }));
        var occupied = f.Occupied.ToDictionary(o => o.MonthStartDate, o => o.OccupiedBeds);
        page.Chart("LINE", "Electricity used per occupied bed", "No readings.",
            ReviewPage.Series("intensity", "Per occupied bed", "COUNT", months.Select(m => (Label(m), occupied.TryGetValue(m, out var beds) ? GrowthReviews.Ratio(Total(year, m) ?? 0, beds, 1) : null))));
        page.Chart("SCATTER", "Electricity used against heating and cooling degree days", "No readings.", "Degree days in the month", "Electricity used",
            new ChartSeries("weather", "Months", "COUNT", months.Where(m => Total(year, m) is not null)
                .Select(m => new ChartPoint(year.First(r => r.MonthStartDate == m).DegreeDays, (double)Total(year, m)!.Value, Label(m))).ToList()));

        var thenBeds = months.Sum(m => occupied.GetValueOrDefault(m.AddMonths(-12)));
        var nowBeds = months.Sum(m => occupied.GetValueOrDefault(m));
        var bridges = year.GroupBy(r => r.UtilityCode).Select(g =>
        {
            var then = before.Where(r => r.UtilityCode == g.Key).ToList();
            return CostBridge(then.Sum(r => r.Cost), then.Sum(r => r.Consumption), thenBeds, g.Sum(r => r.Cost), g.Sum(r => r.Consumption), nowBeds);
        }).ToList();
        page.Shape("WATERFALL", "Why utility cost moved on the year before", "Needs two full years.", "CURRENCY",
            bridges.Count > 0 && bridges.All(b => b is not null)
                ? ReviewPage.Bridge(("Year before", before.Sum(r => r.Cost)),
                    [("Price", bridges.Sum(b => b!.Value.Price)), ("Occupied beds", bridges.Sum(b => b!.Value.Occupancy)), ("Use per occupied bed", bridges.Sum(b => b!.Value.Use))], "Last 12 months")
                : []);
        page.Chart("BAR", "Cost by utility, 12 months", "No readings.",
            ReviewPage.Series("cost", "Cost", "CURRENCY", year.GroupBy(r => r.UtilityCode).OrderByDescending(g => g.Sum(r => r.Cost)).Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Sum(r => r.Cost)))));

        page.List("flags", "Buildings to look at", [("Building", "TEXT"), ("Property", "TEXT"), ("Utility", "TEXT"), ("Used", "NUMBER"), ("Last year", "NUMBER"), ("Change", "PERCENT"), ("Estimated reads", "NUMBER")],
            flags.Select(x => new ReviewLine($"UTL-{x.BuildingCode}-{x.UtilityCode}-{last:yyyyMM}", [x.BuildingCode, page.Name(x.PropertyCode), ReviewCatalog.Words(x.UtilityCode), x.Now, x.Then, x.Change, x.Estimated],
                $"{ReviewCatalog.Words(x.UtilityCode)} use in {x.BuildingCode}", page.Property(x.PropertyCode)?.PropertyId, Actions: ["open-investigation"])),
            "Every building is within the expected band.");
        page.RecordList("investigations", "Investigations", ["INVESTIGATION"],
            [("Expected saving a month", "CURRENCY", r => r.SecondAmount), ("Use since the fix", "PERCENT", r => SinceFix(r, readings))], "No investigations.");
        page.List("overage", "Use above the resident cap", [("Building", "TEXT"), ("Property", "TEXT"), ("Utility", "TEXT"), ("Month", "DATE"), ("Cap", "NUMBER"), ("Used", "NUMBER"), ("Over, in money", "CURRENCY"), ("Accounts", "NUMBER")],
            f.Overage.OrderByDescending(o => o.MonthStartDate).ThenByDescending(o => o.OverageAmount).Select(o => new ReviewLine(o.OverageCode,
                [o.BuildingCode, page.Name(o.PropertyCode), ReviewCatalog.Words(o.UtilityCode), o.MonthStartDate, o.CapQuantity, o.ActualQuantity, o.OverageAmount, o.AccountCount],
                $"{ReviewCatalog.Words(o.UtilityCode)} overage, {o.BuildingCode}, {o.MonthStartDate.ToString("MMM yy", CultureInfo.InvariantCulture)}", page.Property(o.PropertyCode)?.PropertyId,
                Actions: page.Latest("OVERAGE_BILLING", o.OverageCode) is { StatusCode: ReviewStatus.Approved } ? [] : ["propose-billing"], Amount: o.OverageAmount)),
            "No building is over its cap.");
        page.RecordList("billing", "Overage billing", ["OVERAGE_BILLING"], [("Amount", "CURRENCY", r => r.Amount)], "Nothing proposed.");
        page.List("tariffs", "Tariffs", [("Utility", "TEXT"), ("From", "DATE"), ("Lowest rate", "NUMBER"), ("Highest rate", "NUMBER")],
            f.Tariffs.OrderBy(t => t.UtilityCode, StringComparer.Ordinal).ThenByDescending(t => t.EffectiveFromDate)
                .Select(t => new ReviewLine($"{t.UtilityCode}-{t.EffectiveFromDate:yyyyMMdd}", [ReviewCatalog.Words(t.UtilityCode), t.EffectiveFromDate, t.LowRate, t.HighRate], t.UtilityCode)),
            "No tariffs.");
        return page.Build("The expected band is the same month a year earlier, give or take 15%, with no weather adjustment. Use since the fix compares monthly use after it with the three months before, and is a change observed, not proof of the cause. Approving overage billing records the decision; it posts no charge to a resident account.");
    }

    /// <summary>Average monthly use after the month a fix was recorded, against the three months before it. Null until a later month has a reading.</summary>
    private static decimal? SinceFix(ReviewRecordRow fix, IReadOnlyList<UtilityRow> readings)
    {
        var parts = fix.SubjectCode?.Split('-') ?? [];
        if (fix.StatusCode != ReviewStatus.Done || fix.DecidedDate is not { } done || parts.Length < 4) return null;
        var (building, utility) = (string.Join('-', parts[1..^2]), parts[^2]);
        var month = new DateOnly(done.Year, done.Month, 1);
        var mine = readings.Where(r => r.BuildingCode == building && r.UtilityCode == utility).ToList();
        var after = mine.Where(r => r.MonthStartDate > month).ToList();
        var before = mine.Where(r => r.MonthStartDate < month && r.MonthStartDate >= month.AddMonths(-SupplyParameters.UtilityMonths)).ToList();
        return after.Count == 0 || before.Count == 0 ? null : Change(after.Average(r => r.Consumption), before.Average(r => r.Consumption));
    }
}
