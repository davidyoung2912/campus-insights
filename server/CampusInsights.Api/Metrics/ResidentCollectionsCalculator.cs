namespace CampusInsights.Api.Metrics;

/// <summary>One charge on a resident account. Open on a date means due on or before it and not yet paid or written off by then.</summary>
public sealed record ResidentChargeFact(long AccountKey, string ChargeTypeCode, DateOnly DueDate, decimal Amount, decimal PaidAmount, DateOnly? PaidDate, decimal WrittenOffAmount);

public sealed record AccountPosition(long AccountKey, decimal OpenBalance, decimal PastDue, int OldestDays, string BucketCode);

/// <summary>Pure rules over resident charges: aging, how accounts moved between age buckets and how fast each month's rent was collected (docs/kpi-fixtures.md section 30).</summary>
public static class ResidentCollectionsCalculator
{
    public const string Current = "CURRENT";
    public const string Days30 = "1_30";
    public const string Days60 = "31_60";
    public const string Days90 = "61_90";
    public const string Over90 = "90_PLUS";
    public static readonly IReadOnlyList<string> Buckets = [Current, Days30, Days60, Days90, Over90];
    /// <summary>The roll-rate comparison looks this many days back (a starting value).</summary>
    public const int RollDays = 30;

    public static string Bucket(int daysPastDue) => daysPastDue <= 0 ? Current : daysPastDue <= 30 ? Days30 : daysPastDue <= 60 ? Days60 : daysPastDue <= 90 ? Days90 : Over90;

    /// <summary>What was still owed on a charge at the end of a day; zero before it was due. A write-off counts from whenever it was recorded.</summary>
    public static decimal OpenAt(ResidentChargeFact c, DateOnly asOf)
        => c.DueDate > asOf ? 0 : c.Amount - (c.PaidDate is { } p && p <= asOf ? c.PaidAmount : 0) - c.WrittenOffAmount;

    /// <summary>Each account with something open, bucketed by its oldest open charge.</summary>
    public static IReadOnlyList<AccountPosition> Positions(IEnumerable<ResidentChargeFact> charges, DateOnly asOf)
        => charges.Select(c => (c, Open: OpenAt(c, asOf))).Where(x => x.Open > 0).GroupBy(x => x.c.AccountKey).Select(g =>
        {
            var oldest = g.Max(x => asOf.DayNumber - x.c.DueDate.DayNumber);
            return new AccountPosition(g.Key, g.Sum(x => x.Open), g.Where(x => x.c.DueDate < asOf).Sum(x => x.Open), Math.Max(oldest, 0), Bucket(oldest));
        }).ToList();

    /// <summary>Accounts by the bucket they were in <see cref="RollDays"/> days ago and the one they are in now. An account with nothing open then or now counts as current.</summary>
    public static IReadOnlyList<(string From, string To, int Accounts)> RollRates(IReadOnlyList<ResidentChargeFact> charges, DateOnly asOf)
    {
        var before = Positions(charges, asOf.AddDays(-RollDays)).ToDictionary(p => p.AccountKey, p => p.BucketCode);
        var after = Positions(charges, asOf).ToDictionary(p => p.AccountKey, p => p.BucketCode);
        return before.Keys.Union(after.Keys)
            .Select(k => (From: before.GetValueOrDefault(k, Current), To: after.GetValueOrDefault(k, Current)))
            .GroupBy(x => x).Select(g => (g.Key.From, g.Key.To, g.Count()))
            .OrderBy(x => Index(x.From)).ThenBy(x => Index(x.To)).ToList();
    }

    private static int Index(string bucket) => Buckets.ToList().IndexOf(bucket);

    /// <summary>For each rent due date: the share collected within 5 days, within 30 days and so far. A window that has not finished has no value, never a low one.</summary>
    public static IReadOnlyList<(DateOnly DueDate, decimal Billed, decimal? Day5, decimal? Day30, decimal? ToDate)> Curve(IEnumerable<ResidentChargeFact> charges, DateOnly asOf)
        => charges.Where(c => c.ChargeTypeCode == "RENT" && c.DueDate <= asOf).GroupBy(c => c.DueDate).OrderBy(g => g.Key).Select(g =>
        {
            var billed = g.Sum(c => c.Amount);
            decimal? Within(int days) => g.Key.AddDays(days) > asOf ? null
                : PricingPosition.Percent(g.Where(c => c.PaidDate is { } p && p <= g.Key.AddDays(days)).Sum(c => c.PaidAmount), billed);
            return (g.Key, billed, Within(5), Within(30), PricingPosition.Percent(g.Where(c => c.PaidDate is { } p && p <= asOf).Sum(c => c.PaidAmount), billed));
        }).ToList();

    /// <summary>A promise is broken when its date has passed and the account still owes something past due.</summary>
    public static bool PromiseBroken(DateOnly? promiseDate, decimal pastDue, DateOnly asOf) => promiseDate is { } d && d < asOf && pastDue > 0;
}
