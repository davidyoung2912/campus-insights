using System.Security.Cryptography;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.AssistantRules;

namespace CampusInsights.Api.Services;

public interface IAssistantService
{
    Task<AssistantWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct);
    Task<AssistantWorkspaceData> AcknowledgeShiftAsync(UserRecord user, Guid shiftId, CancellationToken ct);
    Task<AssistantWorkspaceData> RequestShiftAsync(UserRecord user, Guid shiftId, AssistantShiftRequestRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> DoneStepAsync(UserRecord user, Guid dutyId, Guid stepId, CancellationToken ct);
    Task<AssistantWorkspaceData> CompleteDutyAsync(UserRecord user, Guid dutyId, CompleteAssistantDutyRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> EscalateDutyAsync(UserRecord user, Guid dutyId, EscalateAssistantDutyRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> SetEventStepAsync(UserRecord user, Guid eventId, string stepCode, SetAssistantEventStepRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> NewCodeAsync(UserRecord user, Guid eventId, CancellationToken ct);
    Task<AssistantWorkspaceData> AddInspectionAsync(UserRecord user, AddAssistantInspectionRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> AddAnnouncementAsync(UserRecord user, AddAssistantAnnouncementRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> AddConcernAsync(UserRecord user, AddAssistantConcernRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> AddHandoffAsync(UserRecord user, AddAssistantHandoffRequest request, CancellationToken ct);
    Task<AssistantWorkspaceData> AcknowledgeHandoffAsync(UserRecord user, Guid handoffId, CancellationToken ct);
    Task<EventCheckInData> CheckInAsync(UserRecord user, Guid eventId, EventCheckInRequest request, CancellationToken ct);
}

/// <summary>
/// LVP5. The community assistant's own assignment at one property: shifts, duties, events, common areas, announcements waiting for approval, concern routing and handoffs. No resident is named;
/// audited with codes only. An ended appointment is refused on every call.
/// </summary>
public sealed class AssistantService(IAssistantStore store, IAuditLog audit, IClock clock) : IAssistantService
{
    private const string Note = "Demonstration data. Nothing is sent to residents or to a scheduling or maintenance system, and the app is not monitored continuously.";

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException Gone() => ApiException.Conflict("That is no longer in a state that allows this. Refresh and try again.");
    private static IReadOnlyList<AssistantChoiceData> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new AssistantChoiceData(x.Key, x.Value)).ToList();
    private static string Time(int minute) => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute % 1440)).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
    private static string Span(int start, int end) => $"{Time(start)} to {Time(end)}";
    private static string Words(string code) => code[..1] + code[1..].ToLowerInvariant().Replace('_', ' ');
    private static string Text(string? value, int min, int max, string field)
    {
        var t = value?.Trim() ?? "";
        return t.Length >= min && t.Length <= max ? t : throw Bad(field, $"Use {min} to {max} characters.");
    }
    private static string Choice(IReadOnlyDictionary<string, string> map, string? code, string field) =>
        code is not null && map.ContainsKey(code) ? code : throw Bad(field, "Choose one of the listed options.");

    private async Task<AssistantSelfRow> SelfAsync(UserRecord user, CancellationToken ct) =>
        await store.SelfAsync(user.Id, clock.Today, clock.UtcNow, ct) ?? throw ApiException.Forbidden("This account has no current community assistant appointment.");

    private Task AuditAsync(UserRecord user, string code, Guid? id, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LIVING_ASSISTANT", id, AuditOutcome.Success, null, ct);

    /// <summary>One write: the step, its audit code and the refreshed workspace.</summary>
    private async Task<AssistantWorkspaceData> DoneAsync(UserRecord user, AssistantSelfRow me, bool ok, string code, Guid? id, CancellationToken ct)
    {
        if (!ok) throw Gone();
        await AuditAsync(user, code, id, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<AssistantWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct) => await BuildAsync(await SelfAsync(user, ct), ct);

    private Task<AssistantRead> ReadAsync(AssistantSelfRow me, CancellationToken ct) => store.ReadAsync(me, clock.Today, R.EventDaysAhead, ct);

    private static string? Blocked(string? courseCode, AssistantRead read, DateOnly today)
    {
        if (courseCode is null) return null;
        var row = read.Training.FirstOrDefault(t => t.CourseCode == courseCode);
        var state = R.TrainingState(row?.CompletedDate, row?.ExpiresDate, today);
        return state == "Current" ? null : $"Needs {R.CourseOf(courseCode)?.Label ?? courseCode} ({state.ToLowerInvariant()}). Ask your supervisor.";
    }

    private async Task<AssistantWorkspaceData> BuildAsync(AssistantSelfRow me, CancellationToken ct)
    {
        var today = clock.Today;
        var now = clock.UtcNow;
        var minute = (int)now.TimeOfDay.TotalMinutes;
        var read = await ReadAsync(me, ct);
        var mine = read.Shifts.Where(s => s.Mine).ToList();
        var duties = read.Duties.Select(d => new AssistantDutyData(d.Id, d.Title, d.PurposeText, d.PlaceText, d.DueDate, Time(d.DueMinute), d.SafetyText, d.EscalationText, d.EvidenceRequired, Words(d.StateCode),
            d.StateCode == "OPEN" && R.Overdue(d.DueDate, d.DueMinute, today, minute), d.StateCode == "OPEN" ? Blocked(d.CourseCode, read, today) : null,
            read.Steps.Where(s => s.DutyKey == d.Key).Select(s => new AssistantStepData(s.Id, s.StepText, s.Done)).ToList())).ToList();
        var events = read.Events.Select(e =>
        {
            var live = e.CodeText is not null && e.ExpiresAtUtc > now && e.EventDate == today;
            var steps = R.EventSteps.Select(s =>
            {
                var done = read.EventSteps.FirstOrDefault(x => x.EventKey == e.Key && x.StepCode == s.Code);
                return new AssistantEventStepData(s.Code, s.Phase, s.Label, done is not null, done?.ExceptionText);
            }).ToList();
            return new AssistantEventData(e.Id, e.Title, e.PlaceText, e.EventDate, Span(e.StartMinute, e.StartMinute + e.DurationMinutes), e.EventDate == today, e.Going, e.Capacity, e.Attended,
                live ? e.CodeText : null, live ? e.ExpiresAtUtc : null, steps);
        }).ToList();
        var assignment = new AssistantAssignmentData("Community assistant", me.StartDate, me.EndDate, me.EndDate.DayNumber - today.DayNumber,
            mine.Any(s => s.ShiftDate == today && minute >= s.StartMinute && minute < s.EndMinute),
            ["Staff pages close for this account.", "Shifts, duties and drafts are no longer shown.", "Work records are kept for audit."]);
        var training = R.Courses.Select(course =>
        {
            var row = read.Training.FirstOrDefault(t => t.CourseCode == course.Code);
            return new AssistantTrainingData(course.Label, row?.CourseVersion ?? "", row?.CompletedDate, row?.ExpiresDate, R.TrainingState(row?.CompletedDate, row?.ExpiresDate, today), row?.ValidatedByText, course.Certification);
        }).ToList();

        return new AssistantWorkspaceData(me.PropertyName, me.StaffName, assignment,
            mine.Select(s => new AssistantShiftData(s.Id, s.ShiftDate, Span(s.StartMinute, s.EndMinute), s.RoleText, s.Acknowledged, s.RequestKind is null ? null : $"{R.ShiftRequestKinds[s.RequestKind]}: {(s.DecisionCode is null ? "waiting for a supervisor" : LivingManagerRules.ShiftDecisions[s.DecisionCode].ToLowerInvariant())}")).ToList(),
            read.Shifts.Where(s => !s.Mine).Select(s => new AssistantCoverData(s.StaffName, s.ShiftDate, Span(s.StartMinute, s.EndMinute), s.RoleText)).ToList(),
            duties, events, R.ListVersion,
            R.Areas.Select(a => new AssistantAreaData(a.Code, a.Label, a.Items.Select(i => new AssistantChoiceData(i.Code, i.Label)).ToList())).ToList(),
            InspectionCatalog.SamplePhotos.Select(p => new AssistantChoiceData(p.Code, p.Label)).ToList(),
            read.Inspections.Select(i => new AssistantInspectionData(i.Id, R.AreaOf(i.AreaCode)?.Label ?? i.AreaCode, i.AtUtc,
                i.FailedCodes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(f => R.AreaOf(i.AreaCode)?.Items.FirstOrDefault(x => x.Code == f).Label ?? f).ToList(), i.NoteText,
                InspectionCatalog.SamplePhotos.FirstOrDefault(p => p.Code == i.PhotoCode).Label, i.FiledRef)).ToList(),
            R.Templates.Select(t => new AssistantTemplateData(t.Code, t.Title, t.Body)).ToList(), Choices(R.Audiences),
            read.Announcements.Select(a => new AssistantAnnouncementData(a.Id, a.Title, a.BodyText, R.Audiences[a.AudienceCode],
                a.StateCode == "PENDING" ? "Waiting for approval" : Words(a.StateCode), a.AtUtc)).ToList(),
            R.Concerns.Select(c => new AssistantConcernCategoryData(c.Code, c.Label, c.RouteTo)).ToList(), Choices(R.Places), Choices(R.Urgencies),
            read.Concerns.Select(c => new AssistantConcernData(c.Id, R.Concern(c.CategoryCode)?.Label ?? c.CategoryCode, R.Places[c.PlaceCode], R.Urgencies[c.UrgencyCode], c.Danger,
                R.Concern(c.CategoryCode)?.RouteTo ?? "", c.AtUtc)).ToList(),
            read.Handoffs.Select(h => new AssistantHandoffData(h.Id, DeskRules.Priorities[h.PriorityCode], h.BodyText, h.FromName, h.AcknowledgedName, h.AcknowledgedName is null && h.FromUserKey != me.UserKey, h.AtUtc)).ToList(),
            training, Choices(R.ShiftRequestKinds), Choices(DeskRules.Priorities), Note);
    }

    public async Task<AssistantWorkspaceData> AcknowledgeShiftAsync(UserRecord user, Guid shiftId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.AcknowledgeShiftAsync(me, shiftId, clock.UtcNow, ct), "ASSISTANT_SHIFT_ACKNOWLEDGED", shiftId, ct);
    }

    public async Task<AssistantWorkspaceData> RequestShiftAsync(UserRecord user, Guid shiftId, AssistantShiftRequestRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var kind = Choice(R.ShiftRequestKinds, request.Kind, "kind");
        var note = Text(request.Note, R.MinNote, R.MaxNote, "note");
        return await DoneAsync(user, me, await store.RequestShiftAsync(me, shiftId, kind, note, clock.UtcNow, ct), "ASSISTANT_SHIFT_REQUEST", shiftId, ct);
    }

    /// <summary>The duty, when it is the caller's and no course blocks it.</summary>
    private async Task<AssistantDutyRow> DutyAsync(AssistantSelfRow me, Guid dutyId, CancellationToken ct)
    {
        var read = await ReadAsync(me, ct);
        var duty = read.Duties.FirstOrDefault(d => d.Id == dutyId) ?? throw ApiException.NotFound();
        return Blocked(duty.CourseCode, read, clock.Today) is { } why ? throw ApiException.Conflict(why) : duty;
    }

    public async Task<AssistantWorkspaceData> DoneStepAsync(UserRecord user, Guid dutyId, Guid stepId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        await DutyAsync(me, dutyId, ct);
        return await DoneAsync(user, me, await store.DoneStepAsync(me, dutyId, stepId, clock.UtcNow, ct), "ASSISTANT_DUTY_STEP", dutyId, ct);
    }

    public async Task<AssistantWorkspaceData> CompleteDutyAsync(UserRecord user, Guid dutyId, CompleteAssistantDutyRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var duty = await DutyAsync(me, dutyId, ct);
        var evidence = string.IsNullOrWhiteSpace(request.EvidenceReference) ? null : request.EvidenceReference.Trim();
        if ((duty.EvidenceRequired && evidence is null) || (evidence is not null && !DeskRules.ValidReference(evidence)))
            throw Bad("evidenceReference", "Use 4 to 20 letters, numbers or hyphens.");
        return await DoneAsync(user, me, await store.CompleteDutyAsync(me, dutyId, evidence, clock.UtcNow, ct), "ASSISTANT_DUTY_DONE", dutyId, ct);
    }

    public async Task<AssistantWorkspaceData> EscalateDutyAsync(UserRecord user, Guid dutyId, EscalateAssistantDutyRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var note = Text(request.Note, R.MinNote, R.MaxNote, "note");
        return await DoneAsync(user, me, await store.EscalateDutyAsync(me, dutyId, note, clock.UtcNow, ct), "ASSISTANT_DUTY_ESCALATED", dutyId, ct);
    }

    public async Task<AssistantWorkspaceData> SetEventStepAsync(UserRecord user, Guid eventId, string stepCode, SetAssistantEventStepRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        if (R.EventSteps.All(s => s.Code != stepCode)) throw ApiException.NotFound();
        var exception = string.IsNullOrWhiteSpace(request.Exception) ? null : Text(request.Exception, R.MinNote, R.MaxNote, "exception");
        return await DoneAsync(user, me, await store.SetEventStepAsync(me, eventId, stepCode, request.Done, exception, clock.UtcNow, ct), "ASSISTANT_EVENT_STEP", eventId, ct);
    }

    public async Task<AssistantWorkspaceData> NewCodeAsync(UserRecord user, Guid eventId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var code = R.CheckInCode(RandomNumberGenerator.GetBytes(8));
        return await DoneAsync(user, me, await store.SetCodeAsync(me, eventId, code, clock.Today, clock.UtcNow.AddMinutes(R.CodeMinutes), ct), "ASSISTANT_CHECKIN_CODE", eventId, ct);
    }

    public async Task<AssistantWorkspaceData> AddInspectionAsync(UserRecord user, AddAssistantInspectionRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var area = R.AreaOf(request.Area) ?? throw Bad("area", "Choose one of the listed areas.");
        if (request.ListVersion != R.ListVersion) throw ApiException.Conflict("The checklist has changed since this draft was made. Start the inspection again.");
        var passed = request.Passed ?? [];
        var failed = request.Failed ?? [];
        if (!R.Answers(area, passed, failed)) throw Bad("failed", "Answer every item on the list.");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : Text(request.Note, R.MinNote, R.MaxNote, "note");
        var photo = string.IsNullOrEmpty(request.PhotoCode) ? null
            : InspectionCatalog.SamplePhotos.Any(p => p.Code == request.PhotoCode) ? request.PhotoCode : throw Bad("photoCode", "Pick one of the sample photos.");
        var filed = failed.Count == 0 ? null : "CA-" + R.CheckInCode(RandomNumberGenerator.GetBytes(8));
        await store.AddInspectionAsync(me, area.Code, R.ListVersion, string.Join(',', passed), string.Join(',', failed), note, photo, filed, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "ASSISTANT_INSPECTION", null, ct);
    }

    public async Task<AssistantWorkspaceData> AddAnnouncementAsync(UserRecord user, AddAssistantAnnouncementRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var template = R.TemplateOf(request.Template) ?? throw Bad("template", "Choose one of the approved templates.");
        var audience = Choice(R.Audiences, request.Audience, "audience");
        await store.AddAnnouncementAsync(me, template.Code, audience, template.Title, template.Body, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "ASSISTANT_ANNOUNCEMENT_DRAFTED", null, ct);
    }

    public async Task<AssistantWorkspaceData> AddConcernAsync(UserRecord user, AddAssistantConcernRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var category = R.Concern(request.Category) ?? throw Bad("category", "Choose one of the listed options.");
        var place = Choice(R.Places, request.Place, "place");
        var urgency = Choice(R.Urgencies, request.Urgency, "urgency");
        await store.AddConcernAsync(me, category.Code, place, urgency, request.Danger, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "ASSISTANT_CONCERN_ROUTED", null, ct);
    }

    public async Task<AssistantWorkspaceData> AddHandoffAsync(UserRecord user, AddAssistantHandoffRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var priority = Choice(DeskRules.Priorities, request.Priority, "priority");
        var text = Text(request.Text, DeskRules.MinHandoff, DeskRules.MaxHandoff, "text");
        await store.AddHandoffAsync(me, priority, text, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "ASSISTANT_HANDOFF_ADDED", null, ct);
    }

    public async Task<AssistantWorkspaceData> AcknowledgeHandoffAsync(UserRecord user, Guid handoffId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.AcknowledgeHandoffAsync(me, handoffId, clock.UtcNow, ct), "ASSISTANT_HANDOFF_ACKNOWLEDGED", handoffId, ct);
    }

    public async Task<EventCheckInData> CheckInAsync(UserRecord user, Guid eventId, EventCheckInRequest request, CancellationToken ct)
    {
        var code = (request.Code?.Trim() ?? "").ToUpperInvariant();
        if (code.Length != 6) throw Bad("code", "The code has 6 characters.");
        var result = await store.CheckInAsync(user.Id, eventId, code, clock.Today, clock.UtcNow, ct);
        if (result == CheckInResult.NoMatch) throw Bad("code", "That code does not match this event now. Ask staff for the current code.");
        if (result == CheckInResult.Recorded) await audit.WriteAsync(user.ExternalSubject, "LIVING_EVENT_CHECKIN", "LIVING_EVENT", eventId, AuditOutcome.Success, null, ct);
        return new EventCheckInData(result == CheckInResult.Recorded ? "You are checked in." : "You were already checked in.");
    }
}
