using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Internet and building technology (E23): uptime and speed against what the provider promised. Providers and samples are invented.</summary>
public static class NetworkReviews
{
    /// <summary>Starting values, untuned: a building day under this share counts as out rather than degraded, and this many days are shown.</summary>
    public const decimal OutShare = 0.95m;
    public const int DaysShown = 60;

    /// <summary>2 up, 1 below target, 0 out.</summary>
    public static int State(decimal share, decimal target) => share < OutShare ? 0 : share < target ? 1 : 2;

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static DateOnly MonthOf(DateOnly d) => new(d.Year, d.Month, 1);
    private static string Month(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);

    public static BuiltReview Network(ReviewPage page, NetworkFacts f)
    {
        var promise = f.Services.ToDictionary(s => s.PropertyCode, StringComparer.Ordinal);
        var recent = f.Days.Where(d => d.ServiceDate > page.AsOf.AddDays(-30)).ToList();
        var breaches = recent.Where(d => promise.ContainsKey(d.PropertyCode) && d.UptimeShare < promise[d.PropertyCode].UptimeTarget)
            .GroupBy(d => d.PropertyCode).Select(g => (Property: g.Key, Days: g.Select(d => d.ServiceDate).Distinct().Count())).ToList();
        var open = f.Tickets.Where(t => t.ClosedDate is null).ToList();

        page.Figure("uptime", "Uptime, thirty days", "PERCENT", recent.Count == 0 ? null : Math.Round(recent.Average(d => d.UptimeShare), 4));
        page.Figure("speed", "Speed against promise, thirty days", "PERCENT", GrowthReviews.Ratio(recent.Sum(d => d.SampleMbps), recent.Sum(d => promise.TryGetValue(d.PropertyCode, out var s) ? s.PromisedMbps : 0), 4));
        page.Figure("breach", "Days below contract, thirty days", "COUNT", breaches.Sum(b => b.Days));
        page.Figure("credit", "Credit those days allow", "CURRENCY", breaches.Sum(b => b.Days * promise[b.Property].CreditPerDay));
        page.Figure("open", "Tickets open", "COUNT", open.Count);

        var worst = breaches.OrderByDescending(b => b.Days).ThenBy(b => b.Property, StringComparer.Ordinal).Select(b => b.Property).FirstOrDefault();
        page.Chart("UPTIME", worst is null ? "Uptime by building" : $"Uptime day by day: {page.Name(worst)}", "Every building met its contract.",
            [.. f.Days.Where(d => d.PropertyCode == worst && d.ServiceDate > page.AsOf.AddDays(-DaysShown)).GroupBy(d => d.BuildingName).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => ReviewPage.Series(g.Key, g.Key, "COUNT", g.OrderBy(d => d.ServiceDate).Select(d => (d.ServiceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)State(d.UptimeShare, promise[d.PropertyCode].UptimeTarget)))))]);
        var months = Enumerable.Range(0, 12).Select(i => MonthOf(page.AsOf).AddMonths(i - 11)).ToList();
        page.Chart("HORIZON", "Speed by building, month by month", "No samples.",
            [.. f.Days.GroupBy(d => (d.PropertyCode, d.BuildingName)).OrderBy(g => g.Key.PropertyCode, StringComparer.Ordinal).ThenBy(g => g.Key.BuildingName, StringComparer.Ordinal).Select(g =>
                ReviewPage.Series($"{g.Key.PropertyCode}-{g.Key.BuildingName}", $"{page.Name(g.Key.PropertyCode)}, {g.Key.BuildingName}", "COUNT",
                    months.Select(m => (Month(m), g.Where(d => MonthOf(d.ServiceDate) == m).Select(d => (decimal?)d.SampleMbps).DefaultIfEmpty().Average() is { } v ? Math.Round(v, 0) : (decimal?)null))))]);
        var measured = f.Services.Where(s => recent.Any(d => d.PropertyCode == s.PropertyCode)).OrderBy(s => s.PropertyCode, StringComparer.Ordinal).ToList();
        page.Chart("DUMBBELL", "Speed against the provider promise, thirty days (Mbps)", "No samples.",
            [.. measured.Count == 0 ? [] : new[]
            {
                ReviewPage.Series("promised", "Promised", "COUNT", measured.Select(s => (page.Name(s.PropertyCode), (decimal?)s.PromisedMbps))),
                ReviewPage.Series("measured", "Measured", "COUNT", measured.Select(s => (page.Name(s.PropertyCode), (decimal?)Math.Round((decimal)recent.Where(d => d.PropertyCode == s.PropertyCode).Average(d => d.SampleMbps), 0)))),
            }]);
        page.Shape("TREEMAP", "Tickets by cause, twelve months", "No tickets.", "COUNT",
            f.Tickets.GroupBy(t => t.CauseCode).Select(g => new ChartPoint(Words(g.Key), g.Count())).OrderByDescending(p => p.Y));
        var beds = f.Beds.Sum(b => b.Beds);
        page.Chart("AREA", "Devices a bed, month by month", "No device counts.", ReviewPage.Series("devices", "Devices a bed", "NUMBER", f.Days.Count == 0 || beds == 0 ? [] : months.Select(m =>
        {
            var daily = f.Days.Where(d => MonthOf(d.ServiceDate) == m).GroupBy(d => d.ServiceDate).Select(g => (decimal)g.Sum(d => d.DeviceCount)).ToList();
            return (Month(m), daily.Count == 0 ? (decimal?)null : Math.Round(daily.Average() / beds, 2));
        })));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("breaches", "Below the contract in the last thirty days", [("Property", "TEXT"), ("Provider", "TEXT"), ("Days", "COUNT"), ("Credit", "CURRENCY")],
            breaches.OrderByDescending(b => b.Days).ThenBy(b => b.Property, StringComparer.Ordinal).Select(b => new ReviewLine(b.Property,
                [page.Name(b.Property), promise[b.Property].ProviderName, b.Days, b.Days * promise[b.Property].CreditPerDay], $"Service at {page.Name(b.Property)}", Property(b.Property),
                Actions: ["open-provider-ticket", "claim-credit", "plan-upgrade", "send-network-notice"], Amount: b.Days * promise[b.Property].CreditPerDay)),
            "Every property met its contract.");
        page.List("tickets", "Open tickets, oldest first", [("Ticket", "TEXT"), ("Property", "TEXT"), ("Cause", "TEXT"), ("Opened", "DATE")],
            open.OrderBy(t => t.OpenedDate).ThenBy(t => t.TicketCode, StringComparer.Ordinal).Select(t => new ReviewLine(t.TicketCode,
                [t.TicketCode, page.Name(t.PropertyCode), Words(t.CauseCode), t.OpenedDate], $"Ticket {t.TicketCode}", Property(t.PropertyCode))),
            "No ticket is open.");
        page.RecordList("credits", "Service credit claims", ["SERVICE_CREDIT"], [("Credit", "CURRENCY", r => r.Amount)], "No credit has been claimed.");
        page.RecordList("work", "Tickets raised, upgrades and notices", ["PROVIDER_TICKET", "NETWORK_UPGRADE", "NETWORK_NOTICE"], [], "Nothing recorded here.");
        return page.Build("Invented daily samples to the as-of date. A credit is what the contract figure would allow and is not money received. A notice here is a record; nothing is sent.");
    }
}
