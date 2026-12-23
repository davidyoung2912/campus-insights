using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools of the Work tab. Each source is read as the person, by its own page's rules; nothing is written.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? WorkTool(string code, UserRecord user, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "inbox-clear" => ClearQueueAsync(user, ct),
        "week-plan" => WeekPlanAsync(user, ct),
        "absence-gap" => AbsenceGapAsync(user, choices, ct),
        "actions-finish" => WillFinishAsync(user, scope, ct),
        "action-load" => ActionLoadAsync(user, scope, ct),
        "overdue-chase" => OverdueChaseAsync(user, scope, ct),
        "action-worked" => ActionWorkedAsync(user, scope, choices, ct),
        "date-move" => DateMoveAsync(user, permissions, scope, choices, ct),
        "status-draft" => StatusDraftAsync(user, permissions, scope, choices, ct),
        "case-ageing" => CaseAgeingAsync(user, scope, ct),
        "case-stake" => CaseStakeAsync(user, permissions, scope, ct),
        "case-stages" => CaseStagesAsync(user, permissions, scope, choices, ct),
        "case-summary" => CaseSummaryAsync(user, permissions, scope, choices, ct),
        "exception-exposure" => ExposureRankingAsync(user, scope, ct),
        "exception-repeats" => RepeatsAsync(user, scope, ct),
        "exception-unowned" => UnownedAsync(user, scope, ct),
        "exception-waiting" => ExceptionWaitingAsync(user, scope, choices, ct),
        "exception-similar" => SimilarAsync(user, scope, choices, ct),
        "cycle-finish" => CycleAsync(user, permissions, choices, ToolCalculators.CycleFinish, ct),
        "cycle-slow" => CycleAsync(user, permissions, choices, ToolCalculators.CycleSlow, ct),
        "cycle-backplan" => BackPlanAsync(user, permissions, choices, ct),
        "rollout-forecast" => RollOutAsync(user, choices, ToolCalculators.RollOutForecast, ct),
        "rollout-chase" => RollOutAsync(user, choices, ToolCalculators.RollOutChase, ct),
        "commentary-facts" => CommentaryAsync(user, permissions, scope, choices, ToolCalculators.CommentaryFacts, ct),
        "commentary-missing" => CommentaryAsync(user, permissions, scope, choices, ToolCalculators.CommentaryMissing, ct),
        "commentary-followed" => FollowedAsync(user, permissions, scope, choices, ct),
        "decision-weigh" => DecisionAsync(user, choices, (d, chooser) => ToolCalculators.WeighOptions(d, inputs, chooser), ct),
        "decision-votes" => DecisionAsync(user, choices, (d, chooser) => ToolCalculators.VotesLeft(d, clock.Today, chooser), ct),
        "decision-calibration" => CalibrationAsync(user, choices, ct),
        "decision-minute" => DecisionAsync(user, choices, ToolCalculators.MinuteDraft, ct),
        "announcement-gap" => AnnouncementGapAsync(user, permissions, choices, ct),
        "announcement-lead" => AnnouncementLeadAsync(user, permissions, ct),
        "announcement-questions" => AnnouncementQuestionsAsync(user, permissions, ct),
        "incident-clock" => IncidentAsync(user, permissions, choices, (d, chooser) => ToolCalculators.IncidentClock(d, clock.Today, clock.UtcNow, chooser), ct),
        "incident-handover" => IncidentAsync(user, permissions, choices, ToolCalculators.IncidentHandover, ct),
        "incident-roles" => IncidentAsync(user, permissions, choices, ToolCalculators.IncidentRoleGaps, ct),
        "notice-coverage" => NoticeCoverageAsync(user, permissions, choices, ct),
        "notice-plain" => NoticePlainAsync(user, choices, ct),
        "day-arrivals" => DayAsync(user, permissions, scope, choices, ToolCalculators.DayArrivalsLeft, ct),
        "day-carry" => DayAsync(user, permissions, scope, choices, ToolCalculators.DayCarryOver, ct),
        "day-brief" => DayAsync(user, permissions, scope, choices, ToolCalculators.ShiftBrief, ct),
        "field-stale" => FieldAsync(user, permissions, scope, choices, (f, name, chooser) => ToolCalculators.StaleUnits(f, name, clock.Today, inputs, FieldCheckService.MaxRecent, chooser), ct),
        "field-repeats" => FieldAsync(user, permissions, scope, choices, (f, name, chooser) => ToolCalculators.RepeatFindings(f, name, FieldCheckService.MaxRecent, chooser), ct),
        "place-brief" => PlaceBriefAsync(user, permissions, choices, ct),
        "place-quiet" => QuietPlacesAsync(user, permissions, inputs, ct),
        "thread-action" => ThreadActionAsync(user, permissions, choices, ct),
        "ahead-crunch" => HorizonToolAsync(user, permissions, ToolCalculators.CrunchWeeks, ct),
        "ahead-workdays" => HorizonToolAsync(user, permissions, ToolCalculators.WorkingDaysTo, ct),
        "ahead-knockon" => KnockOnAsync(user, permissions, choices, ct),
        "share-reply-clock" => ReplyClockAsync(user, permissions, ct),
        "handover-weight" => HandoverWeightAsync(user, permissions, ct),
        "answers-review" => AnswersAsync(user, permissions, notes => ToolCalculators.AnswersDue(notes, clock.Today), ct),
        "answers-gaps" => AnswersAsync(user, permissions, ToolCalculators.DutyGaps, ct),
        "approvals-order" => ApprovalsOrderAsync(user, ct),
        _ => null,
    };

    // ---- reading ----

    /// <summary>Pages of a queue, up to <see cref="WorkToolParameters.ReadPages"/>. Capped is true when there was more.</summary>
    private static async Task<(List<T> Items, bool Capped)> AllAsync<T>(Func<string?, Task<PagedData<T>>> read)
    {
        var items = new List<T>();
        string? cursor = null;
        for (var i = 0; i < WorkToolParameters.ReadPages; i++)
        {
            var page = await read(cursor);
            items.AddRange(page.Items);
            if (!page.Page.HasMore || page.Page.NextCursor is null) return (items, page.Page.HasMore);
            cursor = page.Page.NextCursor;
        }
        return (items, true);
    }

    private Task<(List<ActionItem> Items, bool Capped)> ActionsAsync(UserRecord user, Guid? propertyId, CancellationToken ct) =>
        AllAsync(cursor => queues.ListActionsAsync(user, new ActionFilter(propertyId, null, null, false), cursor, ActionService.MaxPageSize, ct));

    private Task<(List<ExceptionSummary> Items, bool Capped)> ExceptionsAsync(UserRecord user, ToolScope s, CancellationToken ct) =>
        AllAsync(cursor => queues.ListExceptionsAsync(user, new ExceptionFilter(s.Filter.RegionId, s.Filter.PropertyId, null, null), cursor, ActionService.MaxPageSize, ct));

    /// <summary>The id the person chose or has open, else null. A value that is not an id is a 404.</summary>
    private static Guid? ChosenId(IReadOnlyDictionary<string, string> choices, string key) =>
        !choices.TryGetValue(key, out var v) ? null : Guid.TryParse(v, out var id) ? id : throw ApiException.NotFound();

    /// <summary>A chooser over a list that always holds the item in use, even when the list did not reach it.</summary>
    private static ToolChooserData Over(string key, string label, IEnumerable<(Guid Id, string Name)> list, (Guid Id, string Name)? selected)
    {
        var options = list.Take(50).ToList();
        if (selected is { } s && options.All(o => o.Id != s.Id)) options.Insert(0, s);
        return new ToolChooserData(key, label, selected?.Id.ToString(), options.Select(o => new ToolOptionData(o.Id.ToString(), o.Name)).ToList());
    }

    /// <summary>The action named, else the first open one in scope. It is read by its own page's rules.</summary>
    private async Task<(ActionItem? Action, ToolChooserData Chooser)> ActionAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var open = (await queues.ListActionsAsync(user, new ActionFilter(s.Filter.PropertyId, null, null, false), null, ActionService.MaxPageSize, ct)).Items
            .Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList();
        var id = ChosenId(choices, "action") ?? open.FirstOrDefault()?.ActionId;
        var action = id is { } x ? await workItems.GetActionAsync(user, x, ct) : null;
        return (action, Over("action", "Action", open.Select(a => (a.ActionId, a.Title)), action is null ? null : (action.ActionId, action.Title)));
    }

    private Task<IReadOnlyList<CaseSummary>> OpenCasesAsync(UserRecord user, ToolScope s, CancellationToken ct) => cases.ListAsync(user, false, s.Filter.PropertyId, null, null, ct);

    private async Task<(CaseDetail? Case, ToolChooserData Chooser)> CaseAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var open = await OpenCasesAsync(user, s, ct);
        var id = ChosenId(choices, "case") ?? open.FirstOrDefault()?.CaseId;
        var found = id is { } x ? await cases.GetAsync(user, permissions, x, ct) : null;
        return (found, Over("case", "Case", open.Select(c => (c.CaseId, c.Title)), found is null ? null : (found.CaseId, found.Title)));
    }

    private async Task<(ExceptionDetail? Exception, ToolChooserData Chooser)> ExceptionAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var open = (await queues.ListExceptionsAsync(user, new ExceptionFilter(s.Filter.RegionId, s.Filter.PropertyId, null, null), null, ActionService.MaxPageSize, ct)).Items
            .Where(e => e.StatusCode is not (Lifecycle.Resolved or Lifecycle.Dismissed)).ToList();
        var id = ChosenId(choices, "exception") ?? open.FirstOrDefault()?.ExceptionId;
        var found = id is { } x ? await workItems.GetExceptionAsync(user, x, ct) : null;
        return (found, Over("exception", "Exception", open.Select(e => (e.ExceptionId, e.Title)), found is null ? null : (found.ExceptionId, found.Title)));
    }

    // ---- inbox ----

    private async Task<ToolRun> ClearQueueAsync(UserRecord user, CancellationToken ct)
    {
        var box = await inboxes.InboxAsync(user, ct);
        return Recorded(ToolCalculators.ClearQueue(box.NeedsMe, clock.Today, clock.UtcNow), true);
    }

    private async Task<ToolRun> WeekPlanAsync(UserRecord user, CancellationToken ct)
    {
        var box = await inboxes.InboxAsync(user, ct);
        return Recorded(ToolCalculators.WeekPlan([.. box.NeedsMe, .. box.ComingUp], clock.Today, clock.UtcNow), true);
    }

    private async Task<ToolRun> AbsenceGapAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var from = ChosenDay(choices, "from") ?? clock.Today;
        var to = ChosenDay(choices, "to") ?? from.AddDays(WorkToolParameters.SoonDays - 1);
        if (to.DayNumber - from.DayNumber > InboxRules.MaxSnoozeDays) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["to"] = [$"Choose at most {InboxRules.MaxSnoozeDays} days."] });
        var box = await inboxes.InboxAsync(user, ct);
        var cover = await inboxes.CoverAsync(user, ct);
        return Recorded(ToolCalculators.AbsenceGap([.. box.NeedsMe, .. box.ComingUp], box.Waiting, cover.Absences, clock.Today, clock.UtcNow, from, to), true);
    }

    private static DateOnly? ChosenDay(IReadOnlyDictionary<string, string> choices, string key) =>
        choices.TryGetValue(key, out var v) && DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    // ---- actions ----

    private async Task<ToolRun> WillFinishAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ActionsAsync(user, s.Filter.PropertyId, ct);
        return Recorded(ToolCalculators.WillFinish(items, clock.Today, capped), true);
    }

    private async Task<ToolRun> ActionLoadAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ActionsAsync(user, s.Filter.PropertyId, ct);
        return Recorded(ToolCalculators.ActionLoad(items, user.PublicId, clock.Today, capped), true);
    }

    private async Task<ToolRun> OverdueChaseAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ActionsAsync(user, s.Filter.PropertyId, ct);
        return Recorded(ToolCalculators.OverdueChase(items, clock.Today, capped), true);
    }

    private async Task<ToolRun> ActionWorkedAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (action, chooser) = await ActionAsync(user, s, choices, ct);
        var outcome = action is null ? null : (await outcomes.GetAsync(user, action.ActionId, ct)).Outcome;
        return Recorded(ToolCalculators.ActionWorked(action, outcome, clock.Today, chooser), action is not null);
    }

    private async Task<ToolRun> DateMoveAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (action, chooser) = await ActionAsync(user, s, choices, ct);
        var newDate = ChosenDay(choices, "newDate") ?? action?.DueDate?.AddDays(WorkToolParameters.DefaultMoveDays);
        var waiting = new List<string>();
        ActionOutcome? outcome = null;
        if (action is not null)
        {
            outcome = (await outcomes.GetAsync(user, action.ActionId, ct)).Outcome;
            // A blocker is listed on the item that waits, so the blocked work at the property is looked through.
            var held = new List<(string Type, Guid Id, string Title)>();
            if (action.PropertyId is { } property)
            {
                var (items, _) = await ActionsAsync(user, property, ct);
                held.AddRange(items.Where(a => a.StatusCode == Lifecycle.Blocked && a.ActionId != action.ActionId).Select(a => (BlockerRules.ItemAction, a.ActionId, a.Title)));
                held.AddRange((await cases.ListAsync(user, false, property, null, null, ct)).Where(c => c.OpenBlockers > 0).Select(c => (BlockerRules.ItemCase, c.CaseId, c.Title)));
            }
            foreach (var item in held.Take(WorkToolParameters.DetailRead))
                if ((await blockers.ListAsync(user, permissions, item.Type, item.Id, ct)).Blockers.Any(b => b.OnId == action.ActionId)) waiting.Add(item.Title);
        }
        return Recorded(ToolCalculators.DateMove(action, newDate, waiting, outcome, clock.Today, chooser), action is not null);
    }

    private async Task<ToolRun> StatusDraftAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (action, chooser) = await ActionAsync(user, s, choices, ct);
        IReadOnlyList<BlockerData> waiting = [];
        ActionComment? last = null;
        if (action is not null)
        {
            if (action.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)) waiting = (await blockers.ListAsync(user, permissions, BlockerRules.ItemAction, action.ActionId, ct)).Blockers;
            last = (await workItems.ListCommentsAsync(user, action.ActionId, ct)).OrderByDescending(c => c.CreatedAtUtc).FirstOrDefault();
        }
        return Recorded(ToolCalculators.StatusDraft(action, waiting, last, clock.Today, chooser), action is not null);
    }

    // ---- cases ----

    private async Task<ToolRun> CaseAgeingAsync(UserRecord user, ToolScope s, CancellationToken ct) =>
        Recorded(ToolCalculators.CaseAgeing(await OpenCasesAsync(user, s, ct), clock.Today), true);

    private async Task<ToolRun> CaseStakeAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, CancellationToken ct)
    {
        var open = await OpenCasesAsync(user, s, ct);
        var details = new List<CaseDetail>();
        foreach (var c in open.Take(WorkToolParameters.DetailRead)) details.Add(await cases.GetAsync(user, permissions, c.CaseId, ct));
        return Recorded(ToolCalculators.CaseStake(details, open.Count), true);
    }

    private async Task<ToolRun> CaseStagesAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (found, chooser) = await CaseAsync(user, permissions, s, choices, ct);
        return Recorded(ToolCalculators.CaseStages(found, clock.Today, chooser), found is not null);
    }

    private async Task<ToolRun> CaseSummaryAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (found, chooser) = await CaseAsync(user, permissions, s, choices, ct);
        return Recorded(ToolCalculators.CaseSummaryText(found, clock.Today, chooser), found is not null);
    }

    // ---- exceptions ----

    private async Task<ToolRun> ExposureRankingAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ExceptionsAsync(user, s, ct);
        return Recorded(ToolCalculators.ExposureRanking(items.Where(e => e.StatusCode is not (Lifecycle.Resolved or Lifecycle.Dismissed)).ToList(), capped), true);
    }

    private async Task<ToolRun> RepeatsAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ExceptionsAsync(user, s, ct);
        return Recorded(ToolCalculators.Repeats(items, capped), true);
    }

    private async Task<ToolRun> UnownedAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var (items, capped) = await ExceptionsAsync(user, s, ct);
        var (actions, more) = await ActionsAsync(user, s.Filter.PropertyId, ct);
        var withAction = actions.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled) && a.ExceptionId is not null).Select(a => a.ExceptionId!.Value).ToHashSet();
        return Recorded(ToolCalculators.Unowned(items.Where(e => e.StatusCode is not (Lifecycle.Resolved or Lifecycle.Dismissed)).ToList(), withAction, capped || more), true);
    }

    private async Task<ToolRun> ExceptionWaitingAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (found, chooser) = await ExceptionAsync(user, s, choices, ct);
        return Recorded(ToolCalculators.ExceptionWaiting(found, clock.Today, chooser), found is not null);
    }

    private async Task<ToolRun> SimilarAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (found, chooser) = await ExceptionAsync(user, s, choices, ct);
        List<ExceptionSummary> others = [];
        List<ActionItem> actions = [];
        var capped = false;
        if (found is not null)
        {
            // Every property the person can see, not only the page's: what worked elsewhere is the point.
            var (all, more) = await ExceptionsAsync(user, s with { Filter = new OccupancyFilter(null, null, null, null) }, ct);
            others = all.Where(e => e.ExceptionId != found.ExceptionId && (found.MetricCode is null ? e.Title == found.Title : e.MetricCode == found.MetricCode)).ToList();
            (actions, var rest) = await ActionsAsync(user, null, ct);
            capped = more || rest;
        }
        return Recorded(ToolCalculators.Similar(found, others, actions, capped, chooser), found is not null);
    }

    // ---- commentary ----

    /// <summary>The board of the month chosen, else the last one, cut to the page's property or region.</summary>
    private async Task<(CommentaryBoard Board, ToolChooserData Chooser)> CommentaryBoardAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var board = await commentary.BoardAsync(user, permissions, ChosenDay(choices, "period"), ct);
        static string Value(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var chooser = new ToolChooserData("period", "Month", Value(board.PeriodStart),
            board.Periods.Select(p => new ToolOptionData(Value(p), p.ToString("MMMM yyyy", CultureInfo.InvariantCulture))).ToList());
        return (Within(board, s), chooser);
    }

    private static CommentaryBoard Within(CommentaryBoard board, ToolScope s) => board with
    {
        Places = board.Places.Where(p => (s.Filter.PropertyId is not { } property || p.PlaceId == property)
            && (s.Filter.RegionId is not { } region || p.RegionId == region || p.PlaceId == region)).ToList(),
    };

    private async Task<ToolRun> CommentaryAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<CommentaryBoard, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (board, chooser) = await CommentaryBoardAsync(user, permissions, s, choices, ct);
        return Recorded(work(board, chooser), board.Places.Count > 0);
    }

    private async Task<ToolRun> FollowedAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (board, chooser) = await CommentaryBoardAsync(user, permissions, s, choices, ct);
        var before = Within(await commentary.BoardAsync(user, permissions, board.PeriodStart.AddMonths(-1), ct), s);
        return Recorded(ToolCalculators.CommentaryFollowed(before, board, chooser), board.Places.Count > 0);
    }

    // ---- decisions ----

    /// <summary>The request named, else the first that needs the person, else the first still open. Only people named on a request can read it.</summary>
    private async Task<(DecisionAskDetail? Decision, ToolChooserData Chooser)> ChosenDecisionAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await decisions.ListAsync(user, ct)).Items;
        var id = ChosenId(choices, "decision") ?? (list.FirstOrDefault(d => d.NeedsMe)
            ?? list.FirstOrDefault(d => d.Status is DecisionAskRules.Open or DecisionAskRules.Returned) ?? list.FirstOrDefault())?.Id;
        var found = id is { } x ? await decisions.GetAsync(user, x, ct) : null;
        var chooser = Over("decision", "Decision", list.Select(d => (d.Id, d.Title)), found is null ? null : (found.Summary.Id, found.Summary.Title));
        return (found, chooser);
    }

    private async Task<ToolRun> DecisionAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, Func<DecisionAskDetail?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (found, chooser) = await ChosenDecisionAsync(user, choices, ct);
        return Recorded(work(found, chooser), found is not null);
    }

    private async Task<ToolRun> CalibrationAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (found, chooser) = await ChosenDecisionAsync(user, choices, ct);
        var calibration = found?.Kind is null ? null : await decisions.CalibrationAsync(ct);
        return Recorded(ToolCalculators.Calibration(found, calibration, chooser), found is not null);
    }

    // ---- cycles and roll-outs ----

    private async Task<ToolRun> CycleAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices,
        Func<CycleBoard?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var list = (await cycles.ListAsync(user, permissions, ct)).Items.OrderBy(c => c.Complete).ThenByDescending(c => c.PeriodStart).ToList();
        var id = ChosenId(choices, "cycle") ?? list.FirstOrDefault()?.Id;
        var board = id is { } x ? await cycles.BoardAsync(user, permissions, x, ct) : null;
        static string Name(CycleSummary c) => $"{c.Label}, {c.PeriodLabel}";
        var chooser = Over("cycle", "Cycle", list.Select(c => (c.Id, Name(c))), board is null ? null : (board.Cycle.Id, Name(board.Cycle)));
        return Recorded(work(board, chooser), board is not null);
    }

    private async Task<ToolRun> BackPlanAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var templates = (await cycles.ListAsync(user, permissions, ct)).Templates;
        var template = Pick(templates, choices, "template", t => t.Code);
        var next = new DateOnly(clock.Today.Year, clock.Today.Month, 1).AddMonths(1);
        var data = ToolCalculators.BackPlan(template, ChosenDay(choices, "start") ?? next, Chooser("template", "Cycle", templates, template, t => t.Code, t => t.Label));
        return Recorded(data, template is not null);
    }

    private async Task<ToolRun> RollOutAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, Func<RollOutDetail?, DateOnly, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var list = await rollOuts.ListAsync(user, ct);
        var id = ChosenId(choices, "rollOut") ?? (list.FirstOrDefault(r => r.Open > 0) ?? list.FirstOrDefault())?.Id;
        var found = id is { } x ? await rollOuts.GetAsync(user, x, ct) : null;
        var chooser = Over("rollOut", "Roll-out", list.Select(r => (r.Id, r.Title)), found is null ? null : (found.Summary.Id, found.Summary.Title));
        return Recorded(work(found, clock.Today, chooser), found is not null);
    }
}
