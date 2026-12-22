using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>A bed proposed for a resident, and why.</summary>
public sealed record BedProposal(string LeaseCode, string PropertyCode, string BedCode, string Why);

/// <summary>Room assignment (E3). Matching is a visible rule over two stated preferences and the floor plan signed for; no protected characteristic is held or used.</summary>
public static class AssignmentReviews
{
    /// <summary>The joining words of an accepted assignment's title, from which the bed it takes is read back.</summary>
    private const string To = " to bed ";

    public static bool Free(BedRow b) => b.LeaseCode is null && !b.WholeUnit;

    /// <summary>
    /// Residents longest signed first. Each gets a free bed at their property: one on the plan they signed for first, then a unit where everyone placed shares both preferences,
    /// then an empty unit, then any. A bed is proposed once.
    /// </summary>
    public static IReadOnlyList<BedProposal> Propose(IReadOnlyList<BedRow> beds, IReadOnlyList<ResidentToPlaceRow> waiting, IReadOnlySet<string> taken, int most)
    {
        var free = beds.Where(b => Free(b) && !taken.Contains(b.BedCode)).GroupBy(b => b.PropertyCode).ToDictionary(g => g.Key, g => g.OrderBy(b => b.BedCode, StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
        var sharing = beds.Where(b => b.LeaseCode is not null).GroupBy(b => (b.PropertyCode, b.UnitCode))
            .ToDictionary(g => g.Key, g => g.Select(b => (b.EarlyRiser, b.PrefersQuiet)).Distinct().ToList());
        var proposals = new List<BedProposal>();
        foreach (var r in waiting.OrderBy(r => r.SignedDate).ThenBy(r => r.LeaseCode, StringComparer.Ordinal))
        {
            if (proposals.Count == most) break;
            if (!free.TryGetValue(r.PropertyCode, out var open) || open.Count == 0) continue;
            int Fit(BedRow b) => !sharing.TryGetValue((b.PropertyCode, b.UnitCode), out var there) ? 1 : there.All(t => t == (r.EarlyRiser, r.PrefersQuiet)) ? 0 : 2;
            var best = open.Select(b => (Bed: b, Plan: b.FloorPlanName == r.FloorPlanName ? 0 : 1, Fit: Fit(b))).OrderBy(x => x.Plan).ThenBy(x => x.Fit).First();
            open.Remove(best.Bed);
            var key = (best.Bed.PropertyCode, best.Bed.UnitCode);
            if (!sharing.TryGetValue(key, out var now)) sharing[key] = now = [];
            now.Add((r.EarlyRiser, r.PrefersQuiet));
            var fit = best.Fit switch { 0 => "preferences match", 1 => "empty unit", _ => "preferences differ" };
            proposals.Add(new BedProposal(r.LeaseCode, r.PropertyCode, best.Bed.BedCode, $"{(best.Plan == 0 ? "Plan signed for" : "Another plan")}, {fit}"));
        }
        return proposals;
    }

    public static BuiltReview Assignments(ReviewPage page, AssignmentFacts f)
    {
        var waiting = f.Residents.Where(r => r.AssignedDate is null).ToList();
        var units = f.Beds.GroupBy(b => (b.PropertyCode, b.UnitCode))
            .Select(g => new { g.Key.PropertyCode, g.Key.UnitCode, Plan = g.First().FloorPlanName, Beds = g.Count(), Filled = g.Count(b => !Free(b)) }).ToList();
        var partly = units.Where(u => u.Filled > 0 && u.Filled < u.Beds).ToList();

        page.Figure("waiting", "Signed, no bed yet", "COUNT", waiting.Count, "For next fall");
        page.Figure("placed", "Placed", "PERCENT", GrowthReviews.Ratio(f.Residents.Count - waiting.Count, f.Residents.Count, 4));
        page.Figure("partly", "Units partly filled", "COUNT", partly.Count);
        page.Figure("changes", "Room change requests", "COUNT", f.Changes.Count, "This fall");

        var building = waiting.Count == 0 && f.Beds.Count == 0 ? null : f.Beds.GroupBy(b => (b.PropertyCode, b.BuildingName))
            .OrderByDescending(g => waiting.Count(r => r.PropertyCode == g.Key.PropertyCode)).ThenByDescending(g => g.Count(Free)).ThenBy(g => g.Key.PropertyCode, StringComparer.Ordinal)
            .ThenBy(g => g.Key.BuildingName, StringComparer.Ordinal).FirstOrDefault();
        page.Chart("ROOMBOARD", building is null ? "Beds by floor and unit" : $"Every bed, {page.Name(building.Key.PropertyCode)}, {building.Key.BuildingName}", "No beds.",
            [.. (building?.GroupBy(b => b.FloorNumber).OrderByDescending(g => g.Key).Select(floor => new ChartSeries($"f{floor.Key}", $"Floor {floor.Key}", "COUNT",
                floor.OrderBy(b => b.BedCode, StringComparer.Ordinal).Select(b => new ChartPoint(b.BedCode, Free(b) ? 0 : 2, b.BedCode, Group: b.UnitCode)).ToList())) ?? [])]);
        page.Chart("WAFFLE", "Units by how full they are for next fall", "No units.", ReviewPage.Series("units", "Units", "COUNT",
            units.Count == 0 ? [] :
            [
                ("Full", units.Count(u => u.Filled == u.Beds)), ("Partly filled", partly.Count), ("Empty", units.Count(u => u.Filled == 0)),
            ]));
        var plans = f.Beds.Select(b => b.FloorPlanName).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("STACKED_BAR", "Beds by floor plan for next fall", "No beds.",
            [.. plans.Count == 0 ? [] : new[] { ("Taken", false), ("Unfilled", true) }.Select(s => ReviewPage.Series(s.Item1, s.Item1, "BEDS",
                plans.Select(p => (p, (decimal?)f.Beds.Count(b => b.FloorPlanName == p && Free(b) == s.Item2)))))]);
        page.Chart("SCATTER", "Matched sharing against room change requests, by property", "No shared units this fall.", "Shared units with matching preferences", "Change requests per resident",
            new ChartSeries("match", "Properties", "PERCENT", f.Sharing.Select(s =>
                GrowthReviews.Ratio(s.MatchedUnits, s.SharedUnits, 4) is { } x && GrowthReviews.Ratio(s.ChangeRequests, s.Residents, 4) is { } y
                    ? new ChartPoint((double)x, (double)y, page.Name(s.PropertyCode)) : null).OfType<ChartPoint>().ToList(), "PERCENT"));

        static DateOnly Week(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        var weeks = f.Residents.Select(r => Week(r.SignedDate)).Distinct().Order().TakeLast(26).ToList();
        page.Chart("STACKED_AREA", "Next fall's residents: placed and waiting", "Nobody has signed for next fall.",
            [.. weeks.Count == 0 ? [] : new[] { ("Placed", true), ("Waiting", false) }.Select(s => ReviewPage.Series(s.Item1, s.Item1, "COUNT",
                weeks.Select(w => (w.ToString("dd MMM", CultureInfo.InvariantCulture),
                    (decimal?)f.Residents.Count(r => r.SignedDate <= w.AddDays(6) && (r.AssignedDate is { } a && a <= w.AddDays(6)) == s.Item2)))))]);

        var accepted = page.Of("BED_ASSIGNMENT").ToList();
        var placedHere = accepted.Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var takenHere = accepted.Select(r => r.Title.Split(To) is [_, var bed] ? bed : "").Where(b => b.Length > 0).ToHashSet(StringComparer.Ordinal);
        var held = page.Of("UNIT_HOLD").Where(r => ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var heldBeds = f.Beds.Where(b => held.Contains($"{b.PropertyCode}:{b.UnitCode}")).Select(b => b.BedCode);
        takenHere.UnionWith(heldBeds);
        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;

        page.List("proposals", "Proposed beds, longest signed first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Bed", "TEXT"), ("Why", "TEXT")],
            Propose(f.Beds, waiting.Where(r => !placedHere.Contains(r.LeaseCode)).ToList(), takenHere, ReviewPage.MaxRows).Select(p => new ReviewLine(p.LeaseCode,
                [p.LeaseCode, page.Name(p.PropertyCode), p.BedCode, p.Why], p.LeaseCode + To + p.BedCode, Property(p.PropertyCode), Actions: ["accept-bed"])),
            "Everyone signed has a bed, or no bed is free.");
        page.List("units", "Partly filled units, emptiest first", [("Unit", "TEXT"), ("Property", "TEXT"), ("Plan", "TEXT"), ("Filled", "NUMBER"), ("Beds", "NUMBER")],
            partly.Where(u => !held.Contains($"{u.PropertyCode}:{u.UnitCode}")).OrderBy(u => (decimal)u.Filled / u.Beds).ThenBy(u => u.UnitCode, StringComparer.Ordinal)
                .Select(u => new ReviewLine($"{u.PropertyCode}:{u.UnitCode}", [u.UnitCode, page.Name(u.PropertyCode), u.Plan, u.Filled, u.Beds],
                    $"Unit {u.UnitCode}", Property(u.PropertyCode), Actions: ["hold-unit"])),
            "No unit is partly filled.");
        page.List("requests", "Room change requests", [("Lease", "TEXT"), ("Property", "TEXT"), ("Bed", "TEXT"), ("Why", "TEXT"), ("Asked", "DATE")],
            f.Changes.Where(c => !handled.Contains(c.LeaseCode)).OrderBy(c => c.RequestedDate).ThenBy(c => c.LeaseCode, StringComparer.Ordinal).Select(c => new ReviewLine(c.LeaseCode,
                [c.LeaseCode, page.Name(c.PropertyCode), c.BedCode, ReviewCatalog.Words(c.ReasonCode), c.RequestedDate], c.LeaseCode, Property(c.PropertyCode), Actions: ["approve-move"])),
            "No requests are waiting.");
        page.RecordList("holds", "Units held", ["UNIT_HOLD"], [], "No unit is held.");
        page.RecordList("assigned", "Beds assigned here", ["BED_ASSIGNMENT", "ROOM_MOVE"], [], "None yet.");
        page.RecordList("asked", "Asked for by residents", ["ROOM_ASK", "MATCH_PREFS"], [], "Nothing is waiting.");
        return page.Build("Bed leases for next fall and the bed each resident is placed in. The proposal rule: longest signed first; the plan signed for; then a unit whose residents share both stated preferences (early riser, quiet), then an empty unit. No protected characteristic is held or used, and a person accepts each row.");
    }
}
