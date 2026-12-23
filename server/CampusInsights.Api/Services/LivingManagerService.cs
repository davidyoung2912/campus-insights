using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LivingManagerRules;

namespace CampusInsights.Api.Services;

public interface ILivingManagerService
{
    Task<LivingManagerWorkspaceData> WorkspaceAsync(UserRecord user, Guid? propertyId, CancellationToken ct);
    Task<(byte[] Bytes, string FileName)> ExportAsync(UserRecord user, Guid? propertyId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddEntryAsync(UserRecord user, Guid? propertyId, AddLivingManagerEntryRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> ApproveEntryAsync(UserRecord user, Guid? propertyId, Guid entryId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddEventAsync(UserRecord user, Guid? propertyId, AddLivingManagerEventRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> CancelEventAsync(UserRecord user, Guid? propertyId, Guid eventId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddClosureAsync(UserRecord user, Guid? propertyId, AddLivingManagerClosureRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> EndClosureAsync(UserRecord user, Guid? propertyId, Guid closureId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> ReplyRecoveryAsync(UserRecord user, Guid? propertyId, Guid caseId, ReplyLivingManagerRecoveryRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> CompleteCallbackAsync(UserRecord user, Guid? propertyId, Guid callbackId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddPulseAsync(UserRecord user, Guid? propertyId, AddLivingManagerPulseRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddDutyAsync(UserRecord user, Guid? propertyId, AddLivingManagerDutyRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> DecideShiftAsync(UserRecord user, Guid? propertyId, Guid shiftId, DecideLivingManagerShiftRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AcknowledgeHandoffAsync(UserRecord user, Guid? propertyId, Guid handoffId, CancellationToken ct);
    Task<LivingManagerWorkspaceData> DecideAnnouncementAsync(UserRecord user, Guid? propertyId, Guid announcementId, DecideLivingManagerAnnouncementRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> SetRuleAsync(UserRecord user, Guid? propertyId, string ruleCode, SetLivingManagerLifecycleRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> HandFindingAsync(UserRecord user, Guid? propertyId, string findingCode, HandLivingManagerFindingRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> AddUpdateAsync(UserRecord user, Guid? propertyId, AddLivingManagerUpdateRequest request, CancellationToken ct);
    Task<LivingManagerWorkspaceData> PublishUpdateAsync(UserRecord user, Guid? propertyId, Guid updateId, CancellationToken ct);
}

/// <summary>The community manager's pages (LVP6). Measures are computed here from counts; a ratio with no denominator is "Unavailable", and small groups are not shown as numbers.</summary>
public sealed class LivingManagerService(ILivingManagerStore store, IAuditLog audit, IClock clock) : ILivingManagerService
{
    private const string Note = "Demonstration data. Nothing is sent outside Campus Living: posted notices, events and questions appear only in the demonstration app.";
    private const string Unavailable = "Unavailable";

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException Gone() => ApiException.Conflict("That is no longer in a state that allows this. Refresh and try again.");
    private static IReadOnlyList<LivingManagerChoiceData> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new LivingManagerChoiceData(x.Key, x.Value)).ToList();
    private static string Time(int minute) => new TimeOnly(minute / 60 % 24, minute % 60).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
    private static string Span(int start, int end) => $"{Time(start)} to {Time(end)}";
    private static string Words(string code) => code.Length == 0 ? "" : code[..1] + code[1..].ToLowerInvariant().Replace('_', ' ');
    private static string Text(string? value, int min, int max, string field)
    {
        var t = value?.Trim() ?? "";
        return t.Length >= min && t.Length <= max ? t : throw Bad(field, $"Use {min} to {max} characters.");
    }
    private static string Choice(IReadOnlyDictionary<string, string> map, string? code, string field) =>
        code is not null && map.ContainsKey(code) ? code : throw Bad(field, "Choose one of the listed options.");

    /// <summary>The chosen property when the manager holds it; the first one when none is chosen. Another property is simply not found.</summary>
    private async Task<(LivingManagerPropertyRow Me, IReadOnlyList<LivingManagerPropertyRow> All)> SelfAsync(UserRecord user, Guid? propertyId, CancellationToken ct)
    {
        var all = await store.PropertiesAsync(user.Id, clock.UtcNow, ct);
        if (all.Count == 0) throw ApiException.Forbidden("This account has no property as a community manager.");
        var me = propertyId is null ? all[0] : all.FirstOrDefault(p => p.PropertyId == propertyId) ?? throw ApiException.NotFound();
        return (me, all);
    }

    private Task<LivingManagerRead> ReadAsync(LivingManagerPropertyRow me, CancellationToken ct) => store.ReadAsync(me, clock.Today, R.EventDaysAhead, R.PatternDays, ct);

    private static IReadOnlyList<(string Code, string Title, string Basis)> FindingsOf(LivingManagerRead read, DateOnly today)
    {
        var list = new List<(string, string, string)>();
        foreach (var g in read.Requests.GroupBy(q => q.CategoryCode).Where(g => g.Count() >= DeskRules.MinimumGroup).OrderByDescending(g => g.Count()))
            list.Add(($"REPAIR_{g.Key}", $"{Words(g.Key)} repairs recur", $"{g.Count()} requests in the last {R.PatternDays} days."));
        var overdue = read.Recovery.Count(k => k.StatusCode == "OPEN" && today.DayNumber - k.OpenedDate.DayNumber > R.OverdueRecoveryDays);
        if (overdue > 0) list.Add(("RECOVERY_OVERDUE", "Recovery cases are waiting too long", $"{overdue} open for more than {R.OverdueRecoveryDays} days."));
        foreach (var a in read.Amenities.Where(a => a.Waiting > 0))
            list.Add(($"WAIT_{a.Id.ToString("N")[..8]}", $"{a.Label} has a waitlist", $"{a.Waiting} waiting from today."));
        foreach (var c in read.Counts.Where(c => c.Source == "INSPECTION"))
            list.Add(($"INSPECT_{c.Code}", $"{AssistantRules.AreaOf(c.Code)?.Label ?? Words(c.Code)} failed an inspection", $"{c.Count} inspections with a problem in the last {R.PatternDays} days."));
        return list;
    }

    private static LivingManagerMeasureData Share(string label, decimal? percent, int numerator, int denominator, string definition) => percent is null
        ? new(label, Unavailable, definition)
        : new(label, $"{percent}%", definition, percent, numerator, denominator);

    private IReadOnlyList<LivingManagerMeasureData> MeasuresOf(LivingManagerRead read)
    {
        var today = clock.Today;
        var rated = read.Requests.Where(q => q.Rating is not null).ToList();
        var done = R.Percent(read.Requests.Count(q => q.StatusCode == "DONE"), read.Requests.Count);
        var response = R.Percent(read.Pulses.Sum(p => p.Answered), read.Pulses.Sum(p => p.Sent));
        var soon = read.Events.Where(e => !e.Cancelled && e.EventDate <= today.AddDays(30)).ToList();
        return
        [
            new("Repair requests", DeskRules.CohortCount(read.Requests.Count), $"Requests reported in the last {R.PatternDays} days."),
            Share("Repairs completed", done is null || read.Requests.Count < DeskRules.MinimumGroup ? null : done, read.Requests.Count(q => q.StatusCode == "DONE"), read.Requests.Count, "Done requests divided by all requests in the same period."),
            new("Average repair rating", rated.Count < DeskRules.MinimumGroup ? Unavailable : ((decimal)rated.Sum(q => q.Rating!.Value) / rated.Count).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), $"Sum of ratings divided by rated requests; shown from {DeskRules.MinimumGroup} ratings."),
            new("Open recovery cases", read.Recovery.Count(k => k.StatusCode == "OPEN").ToString(System.Globalization.CultureInfo.InvariantCulture), "Cases opened by residents and not yet closed."),
            new("Events in the next 30 days", soon.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), "Published events that are not cancelled."),
            new("Places taken at those events", soon.Sum(e => e.Going).ToString(System.Globalization.CultureInfo.InvariantCulture), "Replies of going, added across the same events."),
            Share("Question response rate", response is null || read.Pulses.Sum(p => p.Sent) < DeskRules.MinimumGroup ? null : response, read.Pulses.Sum(p => p.Answered), read.Pulses.Sum(p => p.Sent), "Answers divided by questions sent, across all questions."),
        ];
    }

    private async Task<LivingManagerWorkspaceData> BuildAsync(LivingManagerPropertyRow me, IReadOnlyList<LivingManagerPropertyRow> all, CancellationToken ct)
    {
        var read = await ReadAsync(me, ct);
        var today = clock.Today;
        var handed = read.Handed.ToDictionary(h => h.FindingCode, h => h.OwnerCode);

        var pulses = read.Pulses.Select(p => new LivingManagerPulseData(p.Id, p.QuestionText, p.AtUtc, p.Sent, DeskRules.CohortCount(p.Answered),
            p.Sent < DeskRules.MinimumGroup ? null : R.Percent(p.Answered, p.Sent),
            p.Answered < DeskRules.MinimumGroup ? null : Math.Round((decimal)p.RatingSum / p.Answered, 1, MidpointRounding.AwayFromZero))).ToList();

        var lifecycle = R.Lifecycle.Select(rule =>
        {
            var paused = read.PausedRules.Contains(rule.Code);
            var due = paused ? 0 : read.Leases.Count(l => R.Due(rule, l.StartDate, l.EndDate, today) && !(rule.Code == "RENEWAL" && l.Answered));
            return new LivingManagerLifecycleData(rule.Code, rule.Label, rule.DaysBefore, rule.FromStart ? "lease start" : "lease end", rule.Suppression, paused, DeskRules.CohortCount(due));
        }).ToList();

        var patterns = read.Requests.GroupBy(q => q.CategoryCode).Select(g => (Source: "Repair requests", Label: Words(g.Key), Count: g.Count()))
            .Concat(read.Counts.Select(c => c.Source switch
            {
                "PARCEL" => (Source: "Parcel problems", Label: Words(c.Code), c.Count),
                "CONCERN" => (Source: "Staff concerns", Label: AssistantRules.Concern(c.Code)?.Label ?? Words(c.Code), c.Count),
                "QUESTION" => (Source: "Desk questions", Label: DeskRules.CategoryOf(c.Code)?.Label ?? Words(c.Code), c.Count),
                _ => (Source: "Failed inspections", Label: AssistantRules.AreaOf(c.Code)?.Label ?? Words(c.Code), c.Count),
            }))
            .OrderBy(p => p.Source, StringComparer.Ordinal).ThenByDescending(p => p.Count).ThenBy(p => p.Label, StringComparer.Ordinal)
            .Select(p => new LivingManagerPatternData(p.Source, p.Label, DeskRules.CohortCount(p.Count))).ToList();

        var actions = read.Actions.Select(a => new LivingManagerActionData(a.Id, a.Kind == "DUTY" ? $"Completed task: {a.Label}" : $"Closed {Words(a.Label).ToLowerInvariant()} recovery case")).ToList();

        return new LivingManagerWorkspaceData(me.PropertyId, me.PropertyName, all.Select(p => new LivingManagerPropertyData(p.PropertyId, p.PropertyName)).ToList(), me.StaffName, today,
            read.Directory.Select(d => new LivingManagerDirectoryData(d.Id, d.Title, d.DetailText, d.OwnerText, d.EffectiveDate, d.ReviewDate, Words(d.StateCode), d.ReviewDate <= today.AddDays(R.ReviewSoonDays))).ToList(),
            Choices(R.EventKinds),
            read.Events.Select(e => new LivingManagerEventData(e.Id, R.EventKinds.GetValueOrDefault(e.KindCode, e.KindCode), e.Title, e.PlaceText, e.EventDate, Span(e.StartMinute, e.StartMinute + e.DurationMinutes), e.Going, e.Capacity, e.Cancelled)).ToList(),
            Choices(R.ClosureReasons),
            read.Amenities.Select(a => new LivingManagerAmenityData(a.Id, a.Label, a.Capacity, a.BookingsAhead, a.Waiting, a.Released,
                read.Closures.Where(c => c.AmenityId == a.Id).Select(c => new LivingManagerClosureData(c.Id, c.FromDate, c.ToDate, R.ClosureReasons.GetValueOrDefault(c.ReasonCode, c.ReasonCode))).ToList())).ToList(),
            read.Recovery.Select(k => new LivingManagerRecoveryData(k.Id, Words(k.CategoryCode), k.ReasonText, k.OpenedDate, today.DayNumber - k.OpenedDate.DayNumber, Words(k.StatusCode), k.ReplyText)).ToList(),
            read.Requests.Where(q => q.Rating is <= R.LowRating).Select(q => new LivingManagerLowRatingData(Words(q.CategoryCode), q.Rating!.Value, q.RatingNote, q.Reported)).ToList(),
            read.Callbacks.Select(c => new LivingManagerCallbackData(c.Id, DeskRules.CategoryOf(c.TopicCode)?.Label ?? Words(c.TopicCode), c.Unit, DeskRules.Urgencies.GetValueOrDefault(c.UrgencyCode, c.UrgencyCode), c.AtUtc)).ToList(),
            pulses, read.AssistantName,
            read.Duties.Select(d => new LivingManagerDutyData(d.Id, d.Title, d.PlaceText, d.DueDate, Time(d.DueMinute), Words(d.StateCode), d.EscalationNote, d.EvidenceRef)).ToList(),
            read.ShiftRequests.Select(s => new LivingManagerShiftRequestData(s.ShiftId, s.StaffName, s.ShiftDate, Span(s.StartMinute, s.EndMinute), AssistantRules.ShiftRequestKinds.GetValueOrDefault(s.KindCode, s.KindCode), s.NoteText,
                s.DecisionCode is null ? "Waiting" : R.ShiftDecisions.GetValueOrDefault(s.DecisionCode, s.DecisionCode))).ToList(),
            read.Handoffs.Select(h => new LivingManagerHandoffData(h.Id, DeskRules.Priorities[h.PriorityCode], h.BodyText, h.FromName, h.AcknowledgedName, h.AcknowledgedName is null && h.FromUserKey != me.UserKey, h.AtUtc)).ToList(),
            read.Concerns.Select(c => new LivingManagerConcernData(c.Id, AssistantRules.Concern(c.CategoryCode)?.Label ?? c.CategoryCode, AssistantRules.Places.GetValueOrDefault(c.PlaceCode, c.PlaceCode),
                AssistantRules.Urgencies.GetValueOrDefault(c.UrgencyCode, c.UrgencyCode), c.Danger, c.AtUtc)).ToList(),
            read.Announcements.Select(a => new LivingManagerAnnouncementData(a.Id, a.Title, a.BodyText, AssistantRules.Audiences.GetValueOrDefault(a.AudienceCode, a.AudienceCode),
                a.StateCode == "PENDING" ? "Waiting for approval" : Words(a.StateCode), a.AtUtc)).ToList(),
            read.NoticeFlags.Select(f => new LivingManagerNoticeFlagData(DeskRules.FlagKinds.GetValueOrDefault(f.KindCode, f.KindCode), f.Title, f.NoteText, f.AtUtc)).ToList(),
            read.Broadcasts.Select(b => new LivingManagerBroadcastData(TouchpointCatalog.Find(b.TemplateCode)?.Title ?? b.TemplateCode, Words(b.StatusCode), b.AudienceSize, b.AtUtc)).ToList(),
            lifecycle, patterns,
            FindingsOf(read, today).Select(f => new LivingManagerFindingData(f.Code, f.Title, f.Basis, handed.TryGetValue(f.Code, out var owner) ? R.FindingOwners.GetValueOrDefault(owner, owner) : null)).ToList(),
            Choices(R.FindingOwners), actions,
            read.Updates.Select(u => new LivingManagerUpdateData(u.Id, u.YouSaidText, u.WeDidText, u.ActionKind == "DUTY" ? "Completed task" : "Closed recovery case", Words(u.StateCode))).ToList(),
            MeasuresOf(read), Note);
    }

    private async Task<LivingManagerWorkspaceData> DoneAsync(UserRecord user, LivingManagerPropertyRow me, IReadOnlyList<LivingManagerPropertyRow> all, bool ok, string code, Guid? id, CancellationToken ct)
    {
        if (!ok) throw Gone();
        await audit.WriteAsync(user.ExternalSubject, code, "LIVING_MANAGER", id, AuditOutcome.Success, null, ct);
        return await BuildAsync(me, all, ct);
    }

    public async Task<LivingManagerWorkspaceData> WorkspaceAsync(UserRecord user, Guid? propertyId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await BuildAsync(me, all, ct);
    }

    public async Task<(byte[] Bytes, string FileName)> ExportAsync(UserRecord user, Guid? propertyId, CancellationToken ct)
    {
        var (me, _) = await SelfAsync(user, propertyId, ct);
        var measures = MeasuresOf(await ReadAsync(me, ct));
        var rows = measures.Select(m => (IReadOnlyList<object?>)new object?[] { m.Label, m.Value, m.Definition }).ToList();
        string[] notes = ["Synthetic demonstration data.", $"{me.PropertyName}. Aggregates only.", $"As of {clock.Today:yyyy-MM-dd}."];
        await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT", null, AuditOutcome.Success, new { dashboard = "living-experience", rows = rows.Count }, ct);
        return (System.Text.Encoding.UTF8.GetBytes(CsvWriter.Write(notes, ["Measure", "Value", "Definition"], rows)), "resident-experience.csv");
    }

    public async Task<LivingManagerWorkspaceData> AddEntryAsync(UserRecord user, Guid? propertyId, AddLivingManagerEntryRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var title = Text(request.Title, R.MinTitle, R.MaxEntryTitle, "title");
        var detail = Text(request.Detail, R.MinDetail, R.MaxDetail, "detail");
        var owner = Text(request.Owner, R.MinTitle, R.MaxOwner, "owner");
        var effective = request.Effective ?? throw Bad("effective", "Choose a date.");
        var review = request.Review ?? throw Bad("review", "Choose a date.");
        if (review <= effective) throw Bad("review", "Review the entry after it takes effect.");
        await store.AddEntryAsync(me, title, detail, owner, effective, review, ct);
        return await DoneAsync(user, me, all, true, "MANAGER_ENTRY_ADDED", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> ApproveEntryAsync(UserRecord user, Guid? propertyId, Guid entryId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.ApproveEntryAsync(me, entryId, clock.UtcNow, ct), "MANAGER_ENTRY_APPROVED", entryId, ct);
    }

    public async Task<LivingManagerWorkspaceData> AddEventAsync(UserRecord user, Guid? propertyId, AddLivingManagerEventRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var kind = Choice(R.EventKinds, request.Kind, "kind");
        var title = Text(request.Title, R.MinTitle, R.MaxEventTitle, "title");
        var detail = Text(request.Detail, R.MinDetail, R.MaxDetail, "detail");
        var place = Text(request.Place, R.MinTitle, R.MaxPlace, "place");
        var date = request.Date ?? throw Bad("date", "Choose a date.");
        if (date < clock.Today || date > clock.Today.AddDays(R.MaxEventDaysOut)) throw Bad("date", $"Choose a date in the next {R.MaxEventDaysOut} days.");
        if (request.StartMinute is < 0 or > 1439) throw Bad("startMinute", "Choose a time of day.");
        if (request.DurationMinutes is < R.MinDuration or > R.MaxDuration) throw Bad("durationMinutes", $"Use {R.MinDuration} to {R.MaxDuration} minutes.");
        if (request.Capacity is < 1 or > R.MaxCapacity) throw Bad("capacity", $"Use 1 to {R.MaxCapacity}, or leave it empty.");
        await store.AddEventAsync(me, kind, title, detail, place, date, request.StartMinute, request.DurationMinutes, request.Capacity, ct);
        return await DoneAsync(user, me, all, true, "MANAGER_EVENT_PUBLISHED", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> CancelEventAsync(UserRecord user, Guid? propertyId, Guid eventId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.CancelEventAsync(me, eventId, clock.UtcNow, ct), "MANAGER_EVENT_CANCELLED", eventId, ct);
    }

    public async Task<LivingManagerWorkspaceData> AddClosureAsync(UserRecord user, Guid? propertyId, AddLivingManagerClosureRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var reason = Choice(R.ClosureReasons, request.Reason, "reason");
        var from = request.From ?? throw Bad("from", "Choose a date.");
        var to = request.To ?? throw Bad("to", "Choose a date.");
        if (from < clock.Today) throw Bad("from", "Start today or later.");
        if (to < from || to.DayNumber - from.DayNumber >= R.MaxClosureDays) throw Bad("to", $"End on or after the start, within {R.MaxClosureDays} days.");
        return await DoneAsync(user, me, all, await store.AddClosureAsync(me, request.AmenityId, from, to, reason, ct), "MANAGER_AMENITY_CLOSED", request.AmenityId, ct);
    }

    public async Task<LivingManagerWorkspaceData> EndClosureAsync(UserRecord user, Guid? propertyId, Guid closureId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.EndClosureAsync(me, closureId, clock.UtcNow, ct), "MANAGER_AMENITY_REOPENED", closureId, ct);
    }

    public async Task<LivingManagerWorkspaceData> ReplyRecoveryAsync(UserRecord user, Guid? propertyId, Guid caseId, ReplyLivingManagerRecoveryRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var reply = Text(request.Reply, R.MinReply, R.MaxReply, "reply");
        return await DoneAsync(user, me, all, await store.ReplyRecoveryAsync(me, caseId, reply, request.Close, clock.Today, ct), request.Close ? "MANAGER_RECOVERY_CLOSED" : "MANAGER_RECOVERY_REPLIED", caseId, ct);
    }

    public async Task<LivingManagerWorkspaceData> CompleteCallbackAsync(UserRecord user, Guid? propertyId, Guid callbackId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.CompleteCallbackAsync(me, callbackId, ct), "MANAGER_CALLBACK_COMPLETED", callbackId, ct);
    }

    public async Task<LivingManagerWorkspaceData> AddPulseAsync(UserRecord user, Guid? propertyId, AddLivingManagerPulseRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var question = Text(request.Question, R.MinQuestion, R.MaxQuestion, "question");
        var sent = await store.AddPulseAsync(me, question, clock.Today, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "MANAGER_PULSE_PUBLISHED", "LIVING_MANAGER", null, AuditOutcome.Success, new { sent }, ct);
        return await BuildAsync(me, all, ct);
    }

    public async Task<LivingManagerWorkspaceData> AddDutyAsync(UserRecord user, Guid? propertyId, AddLivingManagerDutyRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var title = Text(request.Title, R.MinTitle, R.MaxEntryTitle, "title");
        var purpose = Text(request.Purpose, R.MinDetail, R.MaxDetail, "purpose");
        var place = Text(request.Place, R.MinTitle, R.MaxPlace, "place");
        var due = request.Due ?? throw Bad("due", "Choose a date.");
        if (due < clock.Today || due > clock.Today.AddDays(R.MaxEventDaysOut)) throw Bad("due", $"Choose a date in the next {R.MaxEventDaysOut} days.");
        if (request.DueMinute is < 0 or > 1439) throw Bad("dueMinute", "Choose a time of day.");
        if (!await store.AddDutyAsync(me, title, purpose, place, due, request.DueMinute, request.EvidenceRequired, clock.Today, ct))
            throw ApiException.Conflict("No community assistant is appointed to this property on that date.");
        return await DoneAsync(user, me, all, true, "MANAGER_DUTY_ASSIGNED", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> DecideShiftAsync(UserRecord user, Guid? propertyId, Guid shiftId, DecideLivingManagerShiftRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var decision = Choice(R.ShiftDecisions, request.Decision, "decision");
        return await DoneAsync(user, me, all, await store.DecideShiftAsync(me, shiftId, decision, clock.UtcNow, ct), "MANAGER_SHIFT_DECIDED", shiftId, ct);
    }

    public async Task<LivingManagerWorkspaceData> AcknowledgeHandoffAsync(UserRecord user, Guid? propertyId, Guid handoffId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.AcknowledgeHandoffAsync(me, handoffId, clock.UtcNow, ct), "MANAGER_HANDOFF_ACKNOWLEDGED", handoffId, ct);
    }

    public async Task<LivingManagerWorkspaceData> DecideAnnouncementAsync(UserRecord user, Guid? propertyId, Guid announcementId, DecideLivingManagerAnnouncementRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.DecideAnnouncementAsync(me, announcementId, request.Approve, clock.Today, ct),
            request.Approve ? "MANAGER_ANNOUNCEMENT_APPROVED" : "MANAGER_ANNOUNCEMENT_RETURNED", announcementId, ct);
    }

    public async Task<LivingManagerWorkspaceData> SetRuleAsync(UserRecord user, Guid? propertyId, string ruleCode, SetLivingManagerLifecycleRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var rule = R.Rule(ruleCode) ?? throw ApiException.NotFound();
        await store.SetRuleAsync(me, rule.Code, request.Paused, ct);
        return await DoneAsync(user, me, all, true, "MANAGER_LIFECYCLE_SET", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> HandFindingAsync(UserRecord user, Guid? propertyId, string findingCode, HandLivingManagerFindingRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var owner = Choice(R.FindingOwners, request.Owner, "owner");
        if (FindingsOf(await ReadAsync(me, ct), clock.Today).All(f => f.Code != findingCode)) throw ApiException.NotFound();
        return await DoneAsync(user, me, all, await store.HandFindingAsync(me, findingCode, owner, clock.UtcNow, ct), "MANAGER_FINDING_HANDED", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> AddUpdateAsync(UserRecord user, Guid? propertyId, AddLivingManagerUpdateRequest request, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        var youSaid = Text(request.YouSaid, R.MinDetail, R.MaxDetail, "youSaid");
        var weDid = Text(request.WeDid, R.MinDetail, R.MaxDetail, "weDid");
        if (!await store.AddUpdateAsync(me, youSaid, weDid, request.ActionId, clock.UtcNow, ct)) throw Bad("actionId", "Choose a completed action at this property.");
        return await DoneAsync(user, me, all, true, "MANAGER_UPDATE_DRAFTED", null, ct);
    }

    public async Task<LivingManagerWorkspaceData> PublishUpdateAsync(UserRecord user, Guid? propertyId, Guid updateId, CancellationToken ct)
    {
        var (me, all) = await SelfAsync(user, propertyId, ct);
        return await DoneAsync(user, me, all, await store.PublishUpdateAsync(me, updateId, clock.Today, ct), "MANAGER_UPDATE_PUBLISHED", updateId, ct);
    }
}
