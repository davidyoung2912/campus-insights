using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using K = CampusInsights.Api.Domain.LeasingTeamToolSpecs;

namespace CampusInsights.Api.Metrics;

public static partial class ToolCalculators
{
    /// <summary>The route timer's starting minutes at each stop and walking minutes. Untuned.</summary>
    public const int LtStopMinutes = 4, LtWalkMinutes = 10;

    private const string LtDayBasis = "Tours at your assigned properties, in property time. Messages are recorded and never sent; the access provider is simulated.";

    private static ToolChooserData LtDayChooser(TourDay day)
    {
        var dates = day.Dates.Select(d => new ToolOptionData(d.Date.ToString("yyyy-MM-dd"), d.Label)).ToList();
        var selected = day.Date.ToString("yyyy-MM-dd");
        if (dates.All(d => d.Value != selected)) dates.Insert(0, new(selected, day.DayLabel));
        return new(K.DayKey, "Day", selected, dates);
    }

    private static IEnumerable<TourDayTour> LtLive(TourDay day) => day.Tours.Where(t => t.Status != "CANCELLED");

    public static ToolResultData LtRunSheet(TourDay day)
    {
        var tours = LtLive(day).ToList();
        var blocks = tours.GroupBy(t => string.IsNullOrEmpty(t.HostName) ? "No host yet" : t.HostName!).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new[] { $"{g.Key}:" }.Concat(g.Select(t =>
                $"- {t.TimeLabel}, {t.PropertyName}: {t.GivenName}, party of {t.PartySize}, meet at {t.MeetingPoint}{(string.IsNullOrEmpty(t.AccessNeed) ? "" : $". Access need: {t.AccessNeed}")}")));
        return LsgResult("leasing-day-run-sheet", [Fact("tours", "Tours", "COUNT", tours.Count), Fact("nohost", "With no host", "COUNT", tours.Count(t => string.IsNullOrEmpty(t.HostName)))],
            [], LtDayBasis, tours.Count == 0 ? $"No tours on {day.DayLabel}." : null,
            tours.Count == 0 ? null : Lines([$"Run sheet, {day.DayLabel}"], blocks.SelectMany(b => b)), choosers: [LtDayChooser(day)]);
    }

    public static ToolResultData LtLoad(TourDay day)
    {
        var rows = day.Capacity.Select((s, i) => new ToolTableRowData($"slot{i}", $"{s.PropertyName}, {s.TimeLabel}{(s.HostName is null ? "" : $", {s.HostName}")}", "COUNT", [s.Capacity, s.Booked])).ToList();
        var places = day.Capacity.Sum(s => s.Capacity);
        var booked = day.Capacity.Sum(s => s.Booked);
        var hosts = LtLive(day).GroupBy(t => string.IsNullOrEmpty(t.HostName) ? "No host yet" : t.HostName!).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => $"{g.Key}: {g.Count()} tour{(g.Count() == 1 ? "" : "s")}").ToList();
        return LsgResult("leasing-day-load",
        [
            Fact("places", "Places offered", "COUNT", day.Capacity.Count == 0 ? null : places),
            Fact("booked", "Booked", "COUNT", day.Capacity.Count == 0 ? null : booked),
            Fact("full", "Times at or over capacity", "COUNT", day.Capacity.Count == 0 ? null : day.Capacity.Count(s => s.Booked >= s.Capacity)),
        ], hosts, LtDayBasis, day.Capacity.Count == 0 ? $"No tour times are offered on {day.DayLabel}." : null,
            table: rows.Count == 0 ? null : new ToolTableData("By time", ["Places", "Booked"], rows), choosers: [LtDayChooser(day)]);
    }

    private static (TourDayProperty? Picked, ToolChooserData Chooser) LtDayProperty(TourDay day, string? wanted) =>
        Choose(K.PropertyKey, "Property", day.Properties, p => p.PropertyId.ToString("N"), p => p.Name, wanted);

    public static ToolResultData LtRouteTimer(TourDay day, string? wanted, int? atStop, int? walking)
    {
        var (p, chooser) = LtDayProperty(day, wanted);
        var stop = atStop ?? LtStopMinutes;
        var walk = walking ?? LtWalkMinutes;
        int? total = p is null || p.Stops.Count == 0 ? null : p.Stops.Count(s => s.Closed is null) * stop + walk;
        return LsgResult("leasing-day-route-timer",
        [
            Fact("stops", "Open stops", "COUNT", p?.Stops.Count(s => s.Closed is null)),
            Fact("minutes", "Minutes in all", "COUNT", total),
            Fact("slot", "Minutes in a tour time", "COUNT", LeasingTourRules.SlotMinutes),
        ], [$"{stop} minutes at each open stop and {walk} walking. A closed stop is left out."], "Your typed minutes over the property's route. No time is recorded on a route.",
            total is null ? "No route is recorded for this property." : total > LeasingTourRules.SlotMinutes ? "This runs longer than a tour time." : "This fits in a tour time.", choosers: [chooser]);
    }

    public static ToolResultData LtTalkingPoints(TourDay day, string? wanted)
    {
        var (p, chooser) = LtDayProperty(day, wanted);
        var stops = p?.Stops ?? [];
        var draft = p is null || stops.Count == 0 ? null : Lines([$"{p.Name} route{(p.ReviewedOn is { } d ? $", reviewed {Day(d)}" : "")}"],
            stops.Select(s => s.Closed is { } closed ? $"- {s.Name}: CLOSED, {closed}{(s.Alternative is null ? "" : $". Instead: {s.Alternative}")}"
                : $"- {s.Name}: {s.Points}{(s.NeedsLiveCheck ? " (CHECK LIVE before saying this)" : "")}"));
        return LsgResult("leasing-day-talking-points", [Fact("check", "Stops to check live", "COUNT", p is null ? null : stops.Count(s => s.NeedsLiveCheck && s.Closed is null))], [], LtDayBasis,
            draft is null ? "No route is recorded for this property." : null, draft, choosers: [chooser]);
    }

    public static ToolResultData LtBlockers(TourDay day)
    {
        var lines = day.Properties.Select(p =>
        {
            var c = p.Closeout;
            var blockers = new List<string>();
            if (c.Unrecorded > 0) blockers.Add($"{c.Unrecorded} with no outcome");
            if (c.OpenExceptions > 0) blockers.Add($"{c.OpenExceptions} exception{(c.OpenExceptions == 1 ? "" : "s")} open");
            if (c.CredentialsToCheck > 0) blockers.Add($"{c.CredentialsToCheck} credential{(c.CredentialsToCheck == 1 ? "" : "s")} to check");
            return c.ClosedAtUtc is not null ? $"{p.Name}: closed." : blockers.Count == 0 ? $"{p.Name}: {(c.CanClose ? "ready to close." : "nothing outstanding.")}" : $"{p.Name}: {string.Join(", ", blockers)}.";
        }).ToList();
        return LsgResult("leasing-day-blockers",
        [
            Fact("unrecorded", "Tours with no outcome", "COUNT", day.Properties.Sum(p => p.Closeout.Unrecorded)),
            Fact("exceptions", "Open exceptions", "COUNT", day.Properties.Sum(p => p.Closeout.OpenExceptions)),
            Fact("credentials", "Credentials to check", "COUNT", day.Properties.Sum(p => p.Closeout.CredentialsToCheck)),
        ], lines, "A day can be closed once every booked tour has an outcome.", choosers: [LtDayChooser(day)]);
    }

    public static ToolResultData LtCredentials(TourDay day)
    {
        var held = day.Tours.Where(t => t.Credential is not null).OrderBy(t => t.Credential!.State == "ACTIVE" ? 0 : 1).ThenBy(t => t.TimeLabel, StringComparer.Ordinal).ToList();
        return LsgResult("leasing-day-credentials",
        [
            Fact("active", "Valid today", "COUNT", held.Count(t => t.Credential!.State == "ACTIVE")),
            Fact("upcoming", "Not yet valid", "COUNT", held.Count(t => t.Credential!.State == "UPCOMING")),
            Fact("past", "Window passed or cancelled", "COUNT", held.Count(t => t.Credential!.State is "EXPIRED" or "REVOKED")),
        ], LtCapped([.. held.Select(t => $"{t.TimeLabel}, {t.PropertyName}, {t.GivenName}: {t.Credential!.StateLabel}, {t.Credential.WindowText}")]), day.CredentialNote,
            held.Count == 0 ? $"No credential is issued for {day.DayLabel}." : null, choosers: [LtDayChooser(day)]);
    }

    public static ToolResultData LtRebook(TourDay day)
    {
        var missed = day.Missed.Concat(day.Tours).Where(t => t.Status == "NO_SHOW").DistinctBy(t => t.Id).OrderBy(t => t.Date).ToList();
        var offer = missed.Where(t => t.FollowUp != "NONE" && t.CanMove).ToList();
        return LsgResult("leasing-day-rebook", [Fact("missed", "No-shows", "COUNT", missed.Count), Fact("offer", "May be offered a new time", "COUNT", offer.Count)],
            LtCapped([.. offer.Select(t => $"{Day(t.Date)} {t.TimeLabel}, {t.PropertyName}: {t.GivenName}, by {(t.FollowUp == "PHONE" ? "phone" : "email")}{(t.CanMessage.Contains("RESCHEDULE_OFFER") ? "" : ", no new offer may be recorded now")}")]),
            "People who asked for no follow-up are left out. Record an offer on the page.", offer.Count == 0 ? "Nobody is waiting for a new time." : null, choosers: [LtDayChooser(day)]);
    }
}
