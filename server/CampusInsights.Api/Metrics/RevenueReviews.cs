using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Revenue that is earned but not billed, and money in and out around a lease (E28). Sums only; a share is a ratio of counts.</summary>
public static class RevenueReviews
{
    public const string NotBilled = "Month not billed";
    public const string BilledShort = "Billed short";
    public const string ConcessionOver = "Concession over contract";
    public const string NoCover = "No liability cover";

    public static decimal OverConcession(LeaseCheckRow l) => Math.Max(0, l.BilledConcession - l.ContractedConcession);
    public static decimal Missed(LeaseCheckRow l) => l.NotBilled + l.BilledShort + OverConcession(l);
    public static bool Clean(LeaseCheckRow l) => Missed(l) == 0 && l.HasCover;

    public static BuiltReview Assurance(ReviewPage page, AssuranceFacts f)
    {
        var leases = f.Leases;
        var contracted = leases.Sum(l => l.ScheduledRent - l.ContractedConcession);
        var billed = leases.Sum(l => l.BilledRent - l.BilledConcession);
        var clean = leases.Count(Clean);
        var recovered = f.Months.Sum(m => m.Recovered);

        page.Figure("checked", "Leases checked", "COUNT", leases.Count);
        page.Figure("clean", "Clean", "PERCENT", GrowthReviews.Ratio(clean, leases.Count, 4));
        page.Figure("missed", "Not billed as contracted", "CURRENCY", leases.Sum(Missed), "Months missed, short bills and extra concession");
        page.Figure("recovered", "Put right so far", "CURRENCY", recovered);
        page.Figure("cover", "Without liability cover", "COUNT", leases.Count(l => !l.HasCover));

        page.Shape("WATERFALL", "Contracted to billed, this year", "No charges have fallen due.", "CURRENCY", leases.Count == 0 ? [] : ReviewPage.Bridge(
            ("Contracted", contracted),
            [(NotBilled, -leases.Sum(l => l.NotBilled)), (BilledShort, -leases.Sum(l => l.BilledShort)), (ConcessionOver, -leases.Sum(OverConcession))],
            "Billed"));

        (string Type, Func<LeaseCheckRow, bool> Has, Func<LeaseCheckRow, decimal> Amount)[] types =
        [
            (NotBilled, l => l.NotBilled > 0, l => l.NotBilled), (BilledShort, l => l.BilledShort > 0, l => l.BilledShort),
            (ConcessionOver, l => OverConcession(l) > 0, OverConcession), (NoCover, l => !l.HasCover, _ => 0),
        ];
        var counts = types.Select(t => (t.Type, Count: leases.Count(t.Has))).Where(t => t.Count > 0).OrderByDescending(t => t.Count).ToList();
        page.Chart("PARETO", "Kinds of difference, by leases affected", "No differences.", ReviewPage.Series("types", "Leases", "COUNT", counts.Select(t => (t.Type, (decimal?)t.Count))));

        var months = f.Months.OrderBy(m => m.MonthStart).ToList();
        (string Label, Func<LeaseMonthRow, decimal> Value)[] flows = [("Found", m => m.Found), ("Put right", m => m.Recovered)];
        page.Chart("BAR", "Shortfall found and put right, by month", "No charges have fallen due.",
            [.. months.Count == 0 ? [] : flows.Select(s => ReviewPage.Series(s.Label, s.Label, "CURRENCY",
                months.Select(m => (m.MonthStart.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)s.Value(m)))))]);

        var properties = leases.Select(l => l.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("HEATMAP", "Differences by property and kind", "No differences.",
            [.. counts.Count == 0 ? [] : properties.Select(code => ReviewPage.Series(code, page.Name(code), "COUNT",
                types.Select(t => (t.Type, (decimal?)leases.Count(l => l.PropertyCode == code && t.Has(l))))))]);
        page.Chart("WAFFLE", "Leases checked and clean", "No leases to check.", ReviewPage.Series("clean", "Leases", "COUNT",
            leases.Count == 0 ? [] : [("Clean", (decimal?)clean), ("With a difference", leases.Count - clean)]));

        // A lease with something already raised about it is left to that record.
        var raised = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(LeaseCheckRow l) => page.Property(l.PropertyCode)?.PropertyId;

        page.List("under", "Not billed as contracted, largest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Not billed", "CURRENCY"), ("Short", "CURRENCY"), ("Total", "CURRENCY")],
            leases.Where(l => l.NotBilled + l.BilledShort > 0 && !raised.Contains(l.LeaseCode)).OrderByDescending(l => l.NotBilled + l.BilledShort).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), l.NotBilled, l.BilledShort, l.NotBilled + l.BilledShort],
                    l.LeaseCode, Property(l), Actions: ["request-backbill", "request-writeoff"], Amount: l.NotBilled + l.BilledShort)),
            "Every due month has been billed in full.");
        page.List("concessions", "Concessions applied past the contract", [("Lease", "TEXT"), ("Property", "TEXT"), ("Contracted", "CURRENCY"), ("Applied", "CURRENCY")],
            leases.Where(l => OverConcession(l) > 0 && !raised.Contains(l.LeaseCode)).OrderByDescending(OverConcession).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), l.ContractedConcession, l.BilledConcession], l.LeaseCode, Property(l),
                    Actions: ["end-concession"], Amount: OverConcession(l))),
            "No concession runs past its contract.");
        page.List("cover", "No liability cover on file", [("Lease", "TEXT"), ("Property", "TEXT")],
            leases.Where(l => !l.HasCover && !raised.Contains(l.LeaseCode)).OrderBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode)], l.LeaseCode, Property(l), Actions: ["record-cover"])),
            "Every lease has cover on file.");
        page.RecordList("adjustments", "Back-bills and write-offs", ["BACKBILL", "WRITE_OFF"], [("Amount", "CURRENCY", r => r.Amount)], "None asked for.");
        page.RecordList("corrections", "Concessions ended and cover recorded", ["CONCESSION_END", "COVER_RECORD"], [], "None recorded.");
        return page.Build("This year's fall leases: each month's scheduled rent up to the as-of date against what was billed, the contracted concession against what was applied, and cover on file. Differences are facts to check, not money owed until a person has looked. Back-bills and write-offs need a second person; nothing is posted or charged.");
    }
}
