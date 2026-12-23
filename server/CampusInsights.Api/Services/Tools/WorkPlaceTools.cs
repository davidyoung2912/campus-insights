using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools of the other Work pages (TE7 parts 5 and 6). Each source is read as the person, by its own page's rules; nothing is written.</summary>
public sealed partial class ToolService
{
    /// <summary>The one named, else the first. One that is not in the person's list is a 404.</summary>
    private static (T? Item, ToolChooserData Chooser) Among<T>(IReadOnlyList<T> items, IReadOnlyDictionary<string, string> choices, string key, string label, Func<T, string> value, Func<T, string> name) where T : class
    {
        var item = Pick(items, choices, key, value);
        var shown = items.Take(50).ToList();
        if (item is not null && !shown.Contains(item)) shown.Insert(0, item);
        return (item, Chooser(key, label, shown, item, value, name));
    }

    // ---- announcements ----

    private async Task<IReadOnlyList<AnnouncementSummary>> StaffAnnouncementsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct) =>
        (await announcements.ListAsync(user, permissions, ct)).Items.Where(a => a.State == AnnouncementRules.Published && a.Audience == AnnouncementRules.Staff).ToList();

    private async Task<ToolRun> AnnouncementGapAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await StaffAnnouncementsAsync(user, permissions, ct)).Where(a => a.NeedsConfirm).OrderByDescending(a => a.Mine).ToList();
        var (item, chooser) = Among(list, choices, "announcement", "Announcement", a => a.Id.ToString(), a => a.Title);
        var detail = item is null ? null : await announcements.GetAsync(user, permissions, item.Id, ct);
        return Recorded(ToolCalculators.ConfirmationGap(detail, chooser), detail is not null);
    }

    private async Task<ToolRun> AnnouncementLeadAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var list = await announcements.ListAsync(user, permissions, ct);
        return Recorded(ToolCalculators.NoticeLead(list.Items, clock.Today), true);
    }

    private async Task<ToolRun> AnnouncementQuestionsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var list = await StaffAnnouncementsAsync(user, permissions, ct);
        var read = new List<AnnouncementDetail>();
        foreach (var a in list.Take(WorkToolParameters.DetailRead)) read.Add(await announcements.GetAsync(user, permissions, a.Id, ct));
        return Recorded(ToolCalculators.UnansweredQuestions(read, list.Count > read.Count), true);
    }

    // ---- incidents and notices ----

    private async Task<ToolRun> IncidentAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices,
        Func<IncidentDetail?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var list = (await incidents.ListAsync(user, permissions, ct)).Items;
        var (item, chooser) = Among(list, choices, "incident", "Incident", i => i.Id.ToString(), i => $"{i.Reference} {i.Title}");
        var detail = item is null ? null : await incidents.GetAsync(user, permissions, item.Id, ct);
        return Recorded(work(detail, chooser), detail is not null);
    }

    private async Task<ToolRun> NoticeCoverageAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await incidents.ListAsync(user, permissions, ct)).Items;
        var (item, chooser) = Among(list, choices, "incident", "Incident", i => i.Id.ToString(), i => $"{i.Reference} {i.Title}");
        var notices = (await residentNotices.ListAsync(user, ct)).Items;
        return Recorded(ToolCalculators.NoticeCoverage(item, notices, chooser), item is not null);
    }

    private async Task<ToolRun> NoticePlainAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await residentNotices.ListAsync(user, ct)).Items;
        var (item, chooser) = Among(list, choices, "notice", "Notice", n => n.Id.ToString(), n => $"{n.Title} ({n.PropertyName})");
        return Recorded(ToolCalculators.PlainReading(item, chooser), item is not null);
    }

    // ---- the day and field checks ----

    /// <summary>The day board of the property chosen or in scope, else the person's first. Null when they have none.</summary>
    private async Task<(DayBoard? Board, ToolChooserData Chooser)> PropertyDayAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var chosen = ChosenId(choices, "property") ?? s.Filter.PropertyId;
        DayBoard? board = null;
        try { board = await dayBoards.BoardAsync(user, permissions, chosen, ct); }
        catch (ApiException) when (chosen is null) { }
        return (board, Over("property", "Property", board?.Properties.Select(p => (p.Id, p.Name)) ?? [], board is null ? null : (board.PropertyId, board.PropertyName)));
    }

    private async Task<ToolRun> DayAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<DayBoard?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (board, chooser) = await PropertyDayAsync(user, permissions, s, choices, ct);
        return Recorded(work(board, chooser), board is not null);
    }

    private async Task<ToolRun> FieldAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<FieldChecksData?, string?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (board, chooser) = await PropertyDayAsync(user, permissions, s, choices, ct);
        var data = board is null ? null : await fieldChecks.ListAsync(user, permissions, board.PropertyId, ct);
        return Recorded(work(data, board?.PropertyName, chooser), data is not null);
    }

    // ---- places ----

    private static string PlaceKey(PlaceSummary p) => p.Id?.ToString() ?? p.DutyCode!;

    private Task<PlacePage> PlacePageAsync(UserRecord user, IReadOnlySet<string> permissions, PlaceSummary p, CancellationToken ct) =>
        places.PageAsync(user, permissions, p.Kind, p.Id, p.DutyCode, ct);

    private async Task<ToolRun> PlaceBriefAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await places.ListAsync(user, permissions, ct)).Places;
        var (item, chooser) = Among(list, choices, "place", "Place", PlaceKey, p => p.Name);
        var page = item is null ? null : await PlacePageAsync(user, permissions, item, ct);
        return Recorded(ToolCalculators.PlaceBrief(page, chooser), page is not null);
    }

    private async Task<ToolRun> QuietPlacesAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var list = (await places.ListAsync(user, permissions, ct)).Places;
        return Recorded(ToolCalculators.QuietPlaces(list, clock.Today, inputs), true);
    }

    private sealed record ThreadChoice(Guid Id, string Label);

    private async Task<ToolRun> ThreadActionAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var found = new List<ThreadChoice>();
        var busy = (await places.ListAsync(user, permissions, ct)).Places.Where(p => p.Conversations > 0 && !p.Archived).OrderByDescending(p => p.LastAtUtc).Take(WorkToolParameters.DetailRead);
        foreach (var p in busy) found.AddRange((await PlacePageAsync(user, permissions, p, ct)).Threads.Select(t => new ThreadChoice(t.Id, $"{t.Title} ({p.Name})")));
        // The conversation that is open may be in a quieter place than those read; the read below checks the person may see it.
        if (ChosenId(choices, "thread") is { } open && found.All(t => t.Id != open)) found.Insert(0, new ThreadChoice(open, "This conversation"));
        var (item, chooser) = Among(found, choices, "thread", "Conversation", t => t.Id.ToString(), t => t.Label);
        var view = item is null ? null : await threads.ReadAsync(user, permissions, ThreadSubjects.RoomThread, item.Id, null, ct);
        return Recorded(ToolCalculators.ThreadToAction(view, chooser), view is not null);
    }

    // ---- ahead ----

    private Task<Horizon> AheadAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct) =>
        horizons.HorizonAsync(user, permissions, WorkToolParameters.HorizonDays, ct);

    private async Task<ToolRun> HorizonToolAsync(UserRecord user, IReadOnlySet<string> permissions, Func<Horizon, ToolResultData> work, CancellationToken ct) =>
        Recorded(work(await AheadAsync(user, permissions, ct)), true);

    private sealed record AheadChoice(int Index, HorizonItem Item);

    private async Task<ToolRun> KnockOnAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var horizon = await AheadAsync(user, permissions, ct);
        var list = horizon.Items.Select((item, i) => new AheadChoice(i, item)).ToList();
        var (chosen, chooser) = Among(list, choices, "date", "Date", x => x.Index.ToString(CultureInfo.InvariantCulture),
            x => $"{x.Item.Date.ToString("d MMM", CultureInfo.InvariantCulture)}: {x.Item.Label} ({x.Item.PropertyName ?? "company-wide"})");
        return Recorded(ToolCalculators.KnockOn(chosen?.Item, horizon.Items, chooser), chosen is not null);
    }

    // ---- shared outside, handovers, answers, approvals ----

    private async Task<ToolRun> ReplyClockAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var targets = (await publications.TargetsAsync(user, permissions, ct)).Targets;
        return Recorded(ToolCalculators.ReplyClock(targets, clock.Today), true);
    }

    private async Task<ToolRun> HandoverWeightAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var offered = (await handovers.ListAsync(user, permissions, ct)).Where(h => h.Status == HandoverRules.Offered).ToList();
        var read = new List<HandoverDetail>();
        foreach (var h in offered.Take(WorkToolParameters.DetailRead)) read.Add(await handovers.GetAsync(user, permissions, h.Id, ct));
        return Recorded(ToolCalculators.HandoverWeight(read, offered.Count > read.Count), true);
    }

    private async Task<ToolRun> AnswersAsync(UserRecord user, IReadOnlySet<string> permissions, Func<IReadOnlyList<KnowledgeNoteData>, ToolResultData> work, CancellationToken ct)
    {
        var list = await knowledge.ListAsync(user, permissions, null, null, null, null, ct);
        return Recorded(work(list.Notes.Where(n => !n.Retired).ToList()), true);
    }

    private async Task<ToolRun> ApprovalsOrderAsync(UserRecord user, CancellationToken ct) =>
        Recorded(ToolCalculators.ApprovalOrder((await approvals.ApprovalsAsync(user, ct)).Items, clock.Today), true);
}
