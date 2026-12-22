using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Monthly contract rent signed for the year in progress, and a year of concessions and bad debt from the ledger.</summary>
public sealed record RentBridgeFacts(decimal SignedMonthlyRent, decimal Concessions, decimal BadDebt);

/// <summary>One floor plan's effective rate for one academic year.</summary>
public sealed record PlanYearRate(string FloorPlanName, string AcademicYearName, decimal? Rate);

/// <summary>One property's next-year effective rate for a floor plan name, across the properties the person can see.</summary>
public sealed record PlanRate(string FloorPlanName, decimal? Rate);

/// <summary>A unit's turn as the charts read it.</summary>
public sealed record TurnShape(string UnitCode, string BuildingCode, int FloorNumber, string StageCode, string RiskCode, DateOnly MoveOutDate, DateOnly MoveInDate, int DaysInStage);

/// <summary>Work orders opened for one unit and category in the recent window.</summary>
public sealed record RecentWork(string BuildingCode, string UnitCode, string CategoryCode, int Orders);

/// <summary>Preventive visits due on one day, and how many were missed or late.</summary>
public sealed record PreventiveDay(DateOnly DueDate, int Due, int Missed);

/// <summary>The charts on the pricing, collections, turn and maintenance pages (D1 to D4). Pure: the pages draw what is here.</summary>
public static class WorklistCharts
{
    private const int TimelineRows = 25;

    private static ChartWidget One(string type, string title, string empty, string unit, IEnumerable<ChartPoint> points, string? xLabel = null, string? yLabel = null)
    {
        var list = points.ToList();
        return new ChartWidget(type, title, list.Count > 0 ? [new ChartSeries(title, title, unit, list)] : [], XAxisLabel: xLabel, YAxisLabel: yLabel, EmptyMessage: empty);
    }

    private static string Month(DateOnly d) => d.ToString("MMM yy", CultureInfo.InvariantCulture);
    private static string ShortDay(DateOnly d) => d.ToString("d MMM", CultureInfo.InvariantCulture);

    public static IReadOnlyList<ChartWidget> Pricing(IReadOnlyList<FloorPlanPricing> plans, DateOnly today, DateOnly? termStart, RentBridgeFacts? rent,
        IReadOnlyList<PlanYearRate>? history = null, IReadOnlyList<PlanRate>? spread = null)
    {
        var charts = new List<ChartWidget>
        {
            One("SCATTER", "Price against signing, by floor plan", "No surveyed rents to compare with.", "PERCENT",
                plans.Where(p => p is { PremiumPercent: not null, NextYearSignedPercent: not null })
                    .Select(p => new ChartPoint((double)p.PremiumPercent!.Value, (double)(p.NextYearSignedPercent!.Value / 100), p.FloorPlanName)),
                "Rent above the surveyed average, percent", "Beds signed for next year"),
            One("RANGE", "Next year's rent within the surveyed range", "No surveyed rents.", "CURRENCY",
                plans.Where(p => p is { NextRate: not null, CompLow: not null, CompHigh: not null })
                    .Select(p => new ChartPoint(p.FloorPlanName, (double)p.NextRate!.Value, Low: (double)p.CompLow!.Value, High: (double)p.CompHigh!.Value))),
        };

        var sellOut = plans.Where(p => p.SoldOutDate is not null)
            .Select(p => new ChartPoint(p.FloorPlanName, (double?)(p.ProjectedFillPercent / 100), Low: ReviewPage.Day(today), High: ReviewPage.Day(p.SoldOutDate!.Value))).ToList();
        if (sellOut.Count > 0 && termStart is { } start && start > today)
            sellOut.Add(new ChartPoint("Move-in", 1, Low: ReviewPage.Day(today), High: ReviewPage.Day(start)));
        charts.Add(One("TIMELINE", "Projected sell-out against move-in", "No floor plan is projected to sell out.", "PERCENT", sellOut));

        var priced = plans.Where(p => p.CurrentRate is not null).ToList();
        IReadOnlyList<ChartPoint> bridge = [];
        if (rent is not null && priced.Count > 0)
        {
            // Annual figures. Signed beds at list rate are last year's signed share of each plan's beds.
            decimal Annual(FloorPlanPricing p, decimal beds) => beds * p.CurrentRate!.Value * 12;
            var potential = priced.Sum(p => Annual(p, p.TotalBeds));
            var signedAtList = priced.Sum(p => Annual(p, p.TotalBeds * (p.LastYearLeasedPercent ?? 0) / 100));
            bridge = ReviewPage.Bridge(("Potential rent", potential),
                [("Vacant beds", signedAtList - potential), ("Signed below or above list", rent.SignedMonthlyRent * 12 - signedAtList), ("Concessions", -rent.Concessions), ("Bad debt", -rent.BadDebt)],
                "Rent expected");
        }
        charts.Add(One("WATERFALL", "From potential rent to rent expected, a year", "No rate card for this year.", "CURRENCY", bridge));

        var compared = plans.Where(p => p is { NextRate: not null, CompAverage: not null }).ToList();
        ChartSeries Rent(string id, string name, Func<FloorPlanPricing, decimal> value) => new(id, name, "CURRENCY", compared.Select(p => new ChartPoint(p.FloorPlanName, (double)value(p))).ToList());
        charts.Add(new ChartWidget("DUMBBELL", "Asking rent against comparables",
            compared.Count == 0 ? [] : [Rent("comparables", "Surveyed average", p => p.CompAverage!.Value), Rent("asking", "Next year's rent", p => p.NextRate!.Value)],
            EmptyMessage: "No surveyed rents to compare with."));
        var years = (history ?? []).Where(r => r.Rate is not null).Select(r => r.AcademicYearName).Distinct().Order(StringComparer.Ordinal).ToList();
        charts.Add(new ChartWidget("HEATMAP", "Rate by floor plan and academic year",
            (history ?? []).Where(r => r.Rate is not null).GroupBy(r => r.FloorPlanName).OrderBy(g => g.Key, StringComparer.Ordinal).Select((g, i) => new ChartSeries($"rates-{i + 1}", g.Key, "CURRENCY",
                years.Select(y => new ChartPoint(y, (double?)g.FirstOrDefault(r => r.AcademicYearName == y)?.Rate)).ToList())).ToList(),
            "Monthly rent a bed, after approved changes.", EmptyMessage: "No rate cards."));
        charts.Add(One("RANGE", "Next year's rent by plan, across your properties", "No rate cards.", "CURRENCY",
            (spread ?? []).Where(r => r.Rate is not null).GroupBy(r => r.FloorPlanName).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
            {
                var rates = g.Select(r => r.Rate!.Value).ToList();
                return new ChartPoint(g.Key, (double)SupplyReviews.Median(rates), $"{g.Key}: {rates.Count} {(rates.Count == 1 ? "property" : "properties")}",
                    Low: (double)rates.Min(), High: (double)rates.Max());
            })));
        return charts;
    }

    public static IReadOnlyList<ChartWidget> Collections(IReadOnlyList<ResidentChargeFact> charges, IReadOnlyList<(string? StageCode, DateOnly? PromiseDate, bool Broken)> cases, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var cohorts = charges.Where(c => c.DueDate < today).GroupBy(c => new DateOnly(c.DueDate.Year, c.DueDate.Month, 1)).OrderByDescending(g => g.Key).Take(6).OrderBy(g => g.Key).ToList();
        var cohort = cohorts.Select(g =>
        {
            var billed = g.Sum(c => c.Amount - c.WrittenOffAmount);
            var points = Enumerable.Range(0, 4).Select(after =>
            {
                var end = g.Key.AddMonths(after + 1).AddDays(-1);
                // A month that has not finished yet has no figure.
                var value = g.Key.AddMonths(after) > thisMonth || billed <= 0 ? (decimal?)null
                    : Math.Round(g.Where(c => c.PaidDate is { } d && d <= end && d <= today).Sum(c => c.PaidAmount) / billed, 4);
                return new ChartPoint(after == 0 ? "Same month" : $"{after} after", (double?)value);
            }).ToList();
            return new ChartSeries(Month(g.Key), Month(g.Key), "PERCENT", points);
        }).ToList();

        var open = charges.Where(c => c.DueDate < today).GroupBy(c => c.ChargeTypeCode)
            .Select(g => (Type: g.Key, PastDue: g.Sum(c => c.Amount - c.PaidAmount - c.WrittenOffAmount))).Where(x => x.PastDue > 0).OrderByDescending(x => x.PastDue);
        var promised = cases.Where(c => c.PromiseDate is not null || c.StageCode == "PLAN").ToList();
        var health = new (string Label, int Count)[]
        {
            ("On a plan, not yet due", promised.Count(c => !c.Broken && c.PromiseDate >= today)),
            ("Promise broken", promised.Count(c => c.Broken)),
            ("Promise date passed, nothing owed", promised.Count(c => !c.Broken && c.PromiseDate < today)),
            ("On a plan, no promise date", promised.Count(c => c.PromiseDate is null)),
        };

        return
        [
            new ChartWidget("GRID", "Share collected, by month billed and months after", cohort, EmptyMessage: "Nothing has fallen due."),
            One("BAR", "Past due by charge type", "Nothing is past due.", "CURRENCY", open.Select(x => new ChartPoint(ReviewCatalog.Words(x.Type), (double)x.PastDue))),
            One("BAR", "Payment plans and promises", "No plans or promises.", "COUNT", promised.Count == 0 ? [] : health.Select(h => new ChartPoint(h.Label, h.Count))),
            Survival(charges, today),
            DaysLate(charges, today),
            AgingMix(charges, today),
        ];
    }

    /// <summary>Starting values, untuned: the survival curve's step and reach, and the width of a days-late bin.</summary>
    private const int SurvivalStep = 5;
    private const int SurvivalDays = 90;
    private const int LateBin = 5;

    /// <summary>For each month's charges, the share of the billed amount still unpaid so many days after its due date, followed only as far as every charge in it has had.</summary>
    private static ChartWidget Survival(IReadOnlyList<ResidentChargeFact> charges, DateOnly today)
    {
        var series = charges.Where(c => c.DueDate < today).GroupBy(c => new DateOnly(c.DueDate.Year, c.DueDate.Month, 1)).OrderByDescending(g => g.Key).Take(5).OrderBy(g => g.Key)
            .Select(g =>
            {
                var billed = g.Sum(c => c.Amount - c.WrittenOffAmount);
                var reach = Math.Min(SurvivalDays, today.DayNumber - g.Max(c => c.DueDate).DayNumber);
                var points = billed <= 0 ? [] : Enumerable.Range(0, reach / SurvivalStep + 1).Select(i => i * SurvivalStep).Select(day => new ChartPoint($"Day {day}",
                    (double)Math.Round(1 - Math.Min(billed, g.Where(c => c.PaidDate is { } p && p.DayNumber - c.DueDate.DayNumber <= day).Sum(c => c.PaidAmount)) / billed, 4))).ToList();
                return new ChartSeries(Month(g.Key), Month(g.Key), "PERCENT", points);
            }).Where(s => s.Points.Count > 0).ToList();
        return new ChartWidget("SURVIVAL", "Balances still unpaid, by days since due", series,
            "Each line is one month's charges: the share of the amount not yet paid. A charge paid early counts as paid on day 0. Recent months stop sooner.",
            "Days since due", "Still unpaid", "Nothing has fallen due.");
    }

    private static ChartWidget DaysLate(IReadOnlyList<ResidentChargeFact> charges, DateOnly today)
    {
        var days = charges.Where(c => c.DueDate < today && c.PaidDate is { } p && p <= today && c.PaidAmount >= c.Amount - c.WrittenOffAmount && c.PaidAmount > 0)
            .Select(c => Math.Max(0, c.PaidDate!.Value.DayNumber - c.DueDate.DayNumber)).ToList();
        var bins = days.Count == 0 ? [] : Enumerable.Range(0, days.Max() / LateBin + 1).Select(i => new ChartPoint($"{i * LateBin} to {i * LateBin + LateBin - 1}",
            days.Count(d => d / LateBin == i))).ToList();
        return One("HISTOGRAM", "How many days late charges are paid", "No charge has been paid in full.", "COUNT", bins, "Days after the due date", "Charges paid");
    }

    /// <summary>Accounts' open balances by the age of each account's oldest unpaid charge.</summary>
    private static ChartWidget AgingMix(IReadOnlyList<ResidentChargeFact> charges, DateOnly today)
    {
        var positions = ResidentCollectionsCalculator.Positions(charges, today);
        return One("DONUT", "Open balance by age", "Nothing is open.", "CURRENCY", ResidentCollectionsCalculator.Buckets
            .Select(b => new ChartPoint(AgeName(b), (double)positions.Where(p => p.BucketCode == b).Sum(p => p.OpenBalance))).Where(p => p.Y > 0));
    }

    private static string AgeName(string bucket) => bucket switch
    {
        ResidentCollectionsCalculator.Current => "Not yet late", ResidentCollectionsCalculator.Days30 => "1 to 30 days", ResidentCollectionsCalculator.Days60 => "31 to 60 days",
        ResidentCollectionsCalculator.Days90 => "61 to 90 days", _ => "Over 90 days",
    };

    /// <summary>State on the stack plan: 0 late, 1 at risk, 2 ready, 3 on track.</summary>
    private static int State(string risk) => risk switch { TurnRisk.Late => 0, TurnRisk.AtRisk => 1, TurnRisk.Ready => 2, _ => 3 };

    public static IReadOnlyList<ChartWidget> Turns(IReadOnlyList<TurnShape> turns, DateOnly today)
    {
        var charts = new List<ChartWidget>();
        foreach (var building in turns.GroupBy(t => t.BuildingCode).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var floors = building.GroupBy(t => t.FloorNumber).OrderByDescending(g => g.Key).Select(g => new ChartSeries($"f{g.Key}", $"Floor {g.Key}", "COUNT",
                g.OrderBy(t => t.UnitCode, StringComparer.Ordinal)
                    .Select(t => new ChartPoint(t.UnitCode, State(t.RiskCode), t.RiskCode == TurnRisk.OnTrack ? $"On track, {ReviewCatalog.Words(t.StageCode)}" : ReviewCatalog.Words(t.RiskCode))).ToList())).ToList();
            charts.Add(new ChartWidget("STACK", $"Stack plan, {building.Key}", floors, EmptyMessage: "No turns."));
        }

        var open = turns.Where(t => t.RiskCode != TurnRisk.Ready).ToList();
        var dates = open.Select(t => t.MoveInDate).Distinct().Order().Take(14).ToList();
        charts.Add(new ChartWidget("GRID", "Units still to finish, by building and move-in day",
            open.GroupBy(t => t.BuildingCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new ChartSeries(g.Key, g.Key, "COUNT",
                dates.Select(d => new ChartPoint(ShortDay(d), g.Count(t => t.MoveInDate == d))).ToList())).ToList(), EmptyMessage: "Every unit is ready."));
        charts.Add(One("RANGE", "Days spent so far in each stage", "Every unit is ready.", "DAYS",
            TurnRisk.Stages.Where(s => s != TurnRisk.Ready).Select(stage =>
            {
                var days = open.Where(t => t.StageCode == stage).Select(t => (decimal)t.DaysInStage).ToList();
                return days.Count == 0 ? null : new ChartPoint(ReviewCatalog.Words(stage), (double)SupplyReviews.Median(days), Low: (double)days.Min(), High: (double)days.Max());
            }).OfType<ChartPoint>()));
        charts.Add(One("TIMELINE", "Late and at-risk units, move-out to move-in", "No unit is late or at risk.", "DAYS",
            open.Where(t => t.RiskCode != TurnRisk.OnTrack).OrderBy(t => t.MoveInDate).ThenBy(t => t.UnitCode, StringComparer.Ordinal).Take(TimelineRows)
                .Select(t => new ChartPoint($"{t.UnitCode}, {ReviewCatalog.Words(t.StageCode)}", t.DaysInStage, Low: ReviewPage.Day(t.MoveOutDate), High: ReviewPage.Day(t.MoveInDate)))));
        return charts;
    }

    public static IReadOnlyList<ChartWidget> Maintenance(IReadOnlyList<EquipmentData> equipment, IReadOnlyList<RecentWork> recent, IReadOnlyList<PreventiveDay> visits, DateOnly today)
    {
        var repeats = recent.Where(w => w.Orders >= 2).ToList();
        var categories = repeats.Select(w => w.CategoryCode).Distinct().Order(StringComparer.Ordinal).ToList();
        var grid = repeats.GroupBy(w => w.BuildingCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new ChartSeries(g.Key, g.Key, "COUNT",
            categories.Select(c => new ChartPoint(ReviewCatalog.Words(c), g.Count(w => w.CategoryCode == c))).ToList())).ToList();

        var first = today.AddDays(-181);
        var byDay = visits.ToDictionary(v => v.DueDate);
        var calendar = visits.Count == 0 ? [] : Enumerable.Range(0, 182).Select(first.AddDays)
            .Select(d => new ChartPoint(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), byDay.TryGetValue(d, out var v) ? v.Missed : null)).ToList();

        return
        [
            new ChartWidget("BUBBLE", "Equipment age, repair cost and count",
                equipment.Any(e => e.Repairs > 0) ? [new ChartSeries("equipment", "Repair cost", "CURRENCY",
                    equipment.Where(e => e.Repairs > 0).Select(e => new ChartPoint(e.AgeYears, (double)e.RepairCost, e.EquipmentCode, Size: e.Repairs)).ToList(), "COUNT")] : [],
                "Age across, repair cost up, and the number of repairs as the area. Equipment with no repair is not shown.", "Age in years", "Repair cost", "No equipment has been repaired."),
            One("PARETO", "What the work is, last 90 days", "No work orders.", "COUNT",
                recent.GroupBy(w => w.CategoryCode).Select(g => (g.Key, Orders: g.Sum(w => w.Orders))).OrderByDescending(x => x.Orders)
                    .Select(x => new ChartPoint(ReviewCatalog.Words(x.Key), x.Orders))),
            new ChartWidget("GRID", "Units with repeat work, by building and kind", grid, EmptyMessage: "No unit has had the same kind of work twice."),
            One("SCATTER", "Equipment age against repair cost, two years", "No equipment.", "CURRENCY",
                equipment.Select(e => new ChartPoint(e.AgeYears, (double)e.RepairCost, e.EquipmentCode)), "Age in years", "Repair cost"),
            One("CALENDAR", "Preventive visits missed or late, by due date", "No visits were due.", "COUNT", calendar),
            One("TIMELINE", "Replacement of equipment to watch", "Nothing is on the watch list.", "CURRENCY",
                equipment.Where(e => e.Watch).OrderBy(e => e.ReplacementYear).ThenByDescending(e => e.ReplacementCost).Take(TimelineRows)
                    .Select(e => new ChartPoint(e.EquipmentCode, (double)e.ReplacementCost, Low: ReviewPage.Day(today),
                        High: ReviewPage.Day(new DateOnly(Math.Max(e.ReplacementYear, today.Year), 12, 31))))),
        ];
    }
}
