using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Signed leases that do not stay as signed (E2): cancellations and no-shows before and at move-in, transfers and early ends after it.</summary>
public static class LeaseChangeReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const int ArrivalWindowDays = 60;
    public const int InPlaceDays = 84;
    public const int InPlaceStep = 7;

    public static bool Gone(SignedLeaseRow l) => l.ChangeTypeCode is "CANCELLATION" or "NO_SHOW" or "EARLY_END";

    public static BuiltReview Changes(ReviewPage page, ChangeFacts f)
    {
        var current = f.Leases.Where(l => !l.IsNext).ToList();
        var next = f.Leases.Where(l => l.IsNext).ToList();
        var nextSigned = next.Sum(l => l.Beds);
        var nextLost = next.Where(Gone).Sum(l => l.Beds);
        int Lost(string type) => current.Where(l => l.ChangeTypeCode == type).Sum(l => l.Beds);
        var unconfirmed = next.Where(l => !Gone(l) && l.ConfirmedDate is null && l.StartDate.DayNumber - page.AsOf.DayNumber <= ArrivalWindowDays).ToList();
        var fallen = f.Leases.Where(Gone).ToList();

        page.Figure("signed", "Signed for next fall", "BEDS", nextSigned);
        page.Figure("melt", "Lost before move-in", "PERCENT", GrowthReviews.Ratio(nextLost, nextSigned, 4), "Of next fall's signed beds");
        page.Figure("changes", "Changes this year", "COUNT", current.Count(l => l.ChangeTypeCode is not null));
        page.Figure("recovered", "Rent recovered by re-letting", "CURRENCY", fallen.Sum(l => l.RecoveredAmount ?? 0));
        page.Figure("unconfirmed", "Arrivals not confirmed", "BEDS", unconfirmed.Sum(l => l.Beds), $"Within {ArrivalWindowDays} days of move-in");

        var series = new[] { ("Next fall", next), ("This fall", current) }.Select(c => new ChartSeries(c.Item1, c.Item1, "PERCENT",
            LeasingWorkReviews.Undecided(c.Item2.Select(l => (l.SignedDate, l.ChangeTypeCode is "CANCELLATION" ? l.ChangeDate : null)).ToList(), page.AsOf, InPlaceDays, InPlaceStep)
                .Select(p => new ChartPoint($"Week {p.Day / InPlaceStep}", (double)p.Share)).ToList())).Where(s => s.Points.Count > 0).ToArray();
        page.Chart("SURVIVAL", "Signed leases still in place, by weeks since signing", "No lease was signed long enough ago.", "Weeks since signing", "Still in place", series);

        page.Shape("WATERFALL", "This fall: signed to still living here", "No leases this fall.", "BEDS", current.Count == 0 ? [] : ReviewPage.Bridge(
            ("Signed", current.Sum(l => l.Beds)),
            [("Cancelled", -Lost("CANCELLATION")), ("Did not arrive", -Lost("NO_SHOW")), ("Left early", -Lost("EARLY_END"))], "In place"));

        var reasons = f.Leases.Where(l => l.ReasonCode is not null).GroupBy(l => l.ReasonCode!).OrderByDescending(g => g.Count()).ToList();
        page.Chart("DIVERGING", "Why leases change, before and after move-in", "No changes recorded.",
            [.. reasons.Count == 0 ? [] : new[] { ("Before move-in", false), ("After move-in", true) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "COUNT",
                reasons.Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Count(l => (l.ChangeDate >= l.StartDate) == side.Item2)))))]);
        page.Chart("CALENDAR", "Changes by day, last three months", "No changes in the last three months.", ReviewPage.Series("changes", "Changes", "COUNT",
            f.Leases.Where(l => l.ChangeDate > page.AsOf.AddDays(-91)).GroupBy(l => l.ChangeDate!.Value).OrderBy(g => g.Key)
                .Select(g => (g.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)g.Count()))));

        var months = next.Select(l => new DateOnly(l.SignedDate.Year, l.SignedDate.Month, 1)).Distinct().Order().ToList();
        DateOnly End(DateOnly m) => m.AddMonths(1).AddDays(-1);
        page.Chart("AREA", "Next fall: signed and still in place", "Nothing signed for next fall.",
            [.. months.Count == 0 ? [] : new[]
            {
                ReviewPage.Series("gross", "Signed", "BEDS", months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)next.Where(l => l.SignedDate <= End(m)).Sum(l => l.Beds)))),
                ReviewPage.Series("net", "Still in place", "BEDS", months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture),
                    (decimal?)next.Where(l => l.SignedDate <= End(m) && !(Gone(l) && l.ChangeDate <= End(m))).Sum(l => l.Beds)))),
            }]);

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(SignedLeaseRow l) => page.Property(l.PropertyCode)?.PropertyId;
        page.List("arrivals", "Arrivals not confirmed, soonest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Moves in", "DATE"), ("Signed", "DATE")],
            unconfirmed.Where(l => !handled.Contains(l.LeaseCode)).OrderBy(l => l.StartDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal).Select(l => new ReviewLine(l.LeaseCode,
                [l.LeaseCode, page.Name(l.PropertyCode), l.StartDate, l.SignedDate], l.LeaseCode, Property(l), Actions: ["confirm-arrival", "record-cancellation"], Amount: l.MonthlyRent)),
            "Nobody due soon is unconfirmed.");
        page.List("to-relet", "Fallen through and not re-let", [("Lease", "TEXT"), ("Property", "TEXT"), ("What", "TEXT"), ("Why", "TEXT"), ("When", "DATE"), ("Rent", "CURRENCY")],
            fallen.Where(l => l.RecoveredAmount is null && !handled.Contains(l.LeaseCode)).OrderByDescending(l => l.ChangeDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), ReviewCatalog.Words(l.ChangeTypeCode!), ReviewCatalog.Words(l.ReasonCode!), l.ChangeDate, l.MonthlyRent],
                    l.LeaseCode, Property(l), Actions: ["offer-relet", "reopen-bed", "request-fee-waiver"], Amount: l.MonthlyRent)),
            "Everything that fell through has been re-let.");
        page.List("transfers", "Transfers, newest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Why", "TEXT"), ("When", "DATE")],
            current.Where(l => l.ChangeTypeCode == "TRANSFER" && !handled.Contains(l.LeaseCode)).OrderByDescending(l => l.ChangeDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), ReviewCatalog.Words(l.ReasonCode!), l.ChangeDate], l.LeaseCode, Property(l), Actions: ["request-fee-waiver"])),
            "No transfers.");
        page.RecordList("waivers", "Releases and fee waivers", ["FEE_WAIVER"], [], "None asked for.");
        page.RecordList("relets", "Re-lets offered", ["RELET_OFFER"], [], "None offered.");
        page.RecordList("recorded", "Recorded here", ["ARRIVAL_CONFIRMED", "CANCELLATION_REQUEST", "BED_REOPEN"], [], "Nothing recorded.");
        page.RecordList("asked", "Asked for by residents", ["CANCEL_REQUEST", "ARRIVAL_CONFIRM"], [], "Nothing is waiting.");
        return page.Build("Signed leases for this fall and next, with what the sales records say has happened by the as-of date. What is recorded here is kept beside them and does not change the published occupancy or leasing measures.");
    }
}
