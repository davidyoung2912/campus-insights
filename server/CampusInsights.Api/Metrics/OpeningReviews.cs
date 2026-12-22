using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Opening a new building (E27): what the date depends on, which units will be ready and which signed beds are affected if they are not.</summary>
public static class OpeningReviews
{
    public static int Slip(OpeningItemRow i) => i.ForecastDate.DayNumber - i.PlannedDate.DayNumber;

    /// <summary>Done (2), on plan (1) or forecast later than planned (0).</summary>
    public static int State(OpeningItemRow i) => i.CompletedDate is not null ? 2 : Slip(i) > 0 ? 0 : 1;

    /// <summary>
    /// The chain that sets the end date: the item that finishes last, then whichever of the items it waits for finishes latest, back to one that waits for nothing.
    /// </summary>
    public static IReadOnlyList<string> CriticalChain(IReadOnlyList<OpeningItemRow> items)
    {
        var by = items.ToDictionary(i => i.ItemCode, StringComparer.Ordinal);
        var chain = new List<string>();
        var next = items.OrderByDescending(i => i.ForecastDate).ThenBy(i => i.ItemCode, StringComparer.Ordinal).FirstOrDefault();
        while (next is not null && !chain.Contains(next.ItemCode))
        {
            chain.Add(next.ItemCode);
            next = Waits(next).Where(by.ContainsKey).Select(c => by[c]).OrderByDescending(i => i.ForecastDate).ThenBy(i => i.ItemCode, StringComparer.Ordinal).FirstOrDefault();
        }
        return chain;
    }

    private static string[] Waits(OpeningItemRow i) => i.DependsOn.Split(',', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Signed beds in units not ready by the opening: those already ready are safe, others count if their forecast is after it.</summary>
    public static int AffectedBeds(IEnumerable<OpeningUnitRow> units, DateOnly opening) => units.Where(u => u.ReadyDate is null && u.ForecastReadyDate > opening).Sum(u => u.SignedBeds);

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static string Day(DateOnly d) => d.ToString("d MMM", CultureInfo.InvariantCulture);

    public static BuiltReview Openings(ReviewPage page, OpeningFacts f)
    {
        var opening = f.Items.Count == 0 ? (DateOnly?)null : f.Items[0].OpeningDate;
        var finish = f.Items.Count == 0 ? (DateOnly?)null : f.Items.Max(i => i.ForecastDate);
        var chain = CriticalChain(f.Items).ToHashSet(StringComparer.Ordinal);
        var open = f.Items.Where(i => i.CompletedDate is null).ToList();
        var affected = opening is { } o ? AffectedBeds(f.Units, o) : 0;

        page.Figure("days", "Days to the planned opening", "COUNT", opening is { } p ? p.DayNumber - page.AsOf.DayNumber : null, opening is { } q ? Day(q) : null);
        page.Figure("slip", "Forecast finish after it", "COUNT", opening is { } r && finish is { } s ? Math.Max(0, s.DayNumber - r.DayNumber) : null, "Days");
        page.Figure("late", "Items forecast late", "COUNT", open.Count(i => Slip(i) > 0));
        page.Figure("ready", "Units ready", "PERCENT", GrowthReviews.Ratio(f.Units.Count(u => u.ReadyDate is not null), f.Units.Count, 4));
        page.Figure("affected", "Signed beds affected", "BEDS", affected, "Units not ready by the opening");

        page.Shape("CRITICALPATH", "What the opening date depends on", "Nothing is opening.", "COUNT", f.Items.Select(i => new ChartPoint(i.ItemCode, State(i), i.Title,
            Low: ReviewPage.Day(i.StartDate), High: ReviewPage.Day(i.ForecastDate), Group: chain.Contains(i.ItemCode) ? "CRITICAL" : null,
            Links: Waits(i).Select(c => new ChartPointLink(c)).ToList())));

        page.Shape("AREA", "Punch items still open, week by week", "No punch list yet.", "COUNT", f.Punch.OrderBy(w => w.WeekStart).Select(w => new ChartPoint(Day(w.WeekStart), w.OpenItems)));

        page.Chart("ROOMBOARD", "Units by floor: ready, on time or late", "No units listed.",
            [.. f.Units.GroupBy(u => u.FloorNumber).OrderByDescending(g => g.Key).Select(g => new ChartSeries($"f{g.Key}", $"Floor {g.Key}", "COUNT",
                g.OrderBy(u => u.UnitLabel, StringComparer.Ordinal).Select(u => new ChartPoint(u.UnitLabel, u.ReadyDate is not null ? 2 : u.ForecastReadyDate <= opening ? 1 : 0,
                    Label: u.UnitLabel[^2..], Group: $"Floor {g.Key}")).ToList()))]);

        page.Chart("STATUS", "Readiness by workstream", "Nothing is opening.",
            [.. f.Items.GroupBy(i => i.WorkstreamCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new ChartSeries(g.Key, Words(g.Key), "COUNT",
                g.OrderBy(i => i.PlannedDate).Select(i => new ChartPoint(i.Title, State(i), Label: i.CompletedDate is not null ? "Done" : Slip(i) > 0 ? $"{Slip(i)} days late" : "On plan")).ToList()))]);

        page.Shape("RANGE", "When each workstream finishes, in days from the planned opening", "Nothing is opening.", "DAYS", f.Items.GroupBy(i => i.WorkstreamCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var days = g.Select(i => i.ForecastDate.DayNumber - i.OpeningDate.DayNumber).Order().ToList();
            return new ChartPoint(Words(g.Key), (double)ScreeningReviews.Quantile(days, 0.5m), Low: days[0], High: days[^1]);
        }));

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var accepted = page.Of("UNIT_ACCEPTED").Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("items", "Open items, latest forecast first", [("Item", "TEXT"), ("Workstream", "TEXT"), ("Planned", "DATE"), ("Forecast", "DATE"), ("Critical", "TEXT")],
            open.OrderByDescending(i => i.ForecastDate).ThenBy(i => i.ItemCode, StringComparer.Ordinal).Select(i => new ReviewLine(i.ItemCode,
                [i.Title, Words(i.WorkstreamCode), i.PlannedDate, i.ForecastDate, chain.Contains(i.ItemCode) ? "Yes" : ""], $"{i.Title} at {page.Name(i.PropertyCode)}", Property(i.PropertyCode),
                Actions: handled.Contains(i.ItemCode) ? ["close-item"] : Slip(i) > 0 ? ["close-item", "declare-risk"] : ["close-item"])),
            "Everything is done.");
        page.List("units", "Units not ready by the opening, with signed beds first", [("Unit", "TEXT"), ("Floor", "COUNT"), ("Forecast ready", "DATE"), ("Signed beds", "COUNT")],
            f.Units.Where(u => u.ReadyDate is null && u.ForecastReadyDate > opening).OrderByDescending(u => u.SignedBeds).ThenBy(u => u.UnitLabel, StringComparer.Ordinal).Select(u => new ReviewLine(u.UnitLabel,
                [u.UnitLabel, u.FloorNumber, u.ForecastReadyDate, u.SignedBeds], $"Unit {u.UnitLabel} at {page.Name(u.PropertyCode)}", Property(u.PropertyCode),
                Actions: u.SignedBeds == 0 || handled.Contains(u.UnitLabel) ? [] : ["propose-fallback"], Amount: u.SignedBeds)),
            "Every unit will be ready.");
        page.List("accept", "Ready units to accept", [("Unit", "TEXT"), ("Floor", "COUNT"), ("Ready", "DATE")],
            f.Units.Where(u => u.ReadyDate is not null && !accepted.Contains(u.UnitLabel)).OrderBy(u => u.ReadyDate).ThenBy(u => u.UnitLabel, StringComparer.Ordinal).Select(u => new ReviewLine(u.UnitLabel,
                [u.UnitLabel, u.FloorNumber, u.ReadyDate], $"Unit {u.UnitLabel} at {page.Name(u.PropertyCode)}", Property(u.PropertyCode), Actions: ["accept-unit"])),
            "No ready unit is waiting.");
        page.Command("notify-leaseholders");
        page.RecordList("decisions", "Dates at risk and fallback housing", ["DATE_AT_RISK", "FALLBACK_HOUSING"], [], "Nothing has been declared.");
        page.RecordList("recorded", "Closed, accepted and told", ["ITEM_CLOSED", "UNIT_ACCEPTED", "LEASEHOLDERS_TOLD"], [], "Nothing recorded.");
        return page.Build("The opening programme, units and punch list as of the as-of date, for the building now being built. A forecast date is the team's own. Telling leaseholders is a record only: nothing is sent.");
    }
}
