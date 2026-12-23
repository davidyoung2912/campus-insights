using System.Security.Cryptography;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.DeskRules;

namespace CampusInsights.Api.Services;

public interface IDeskService
{
    Task<DeskWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct);
    Task<DeskLookupData> LookupAsync(UserRecord user, DeskLookupRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> AddPackageAsync(UserRecord user, AddDeskPackageRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> ReleasePackageAsync(UserRecord user, Guid packageId, ReleaseDeskPackageRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> ResolveIssueAsync(UserRecord user, Guid issueId, ResolveDeskPackageIssueRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> CheckGuestAsync(UserRecord user, CheckDeskGuestRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> AddQuestionAsync(UserRecord user, AddDeskQuestionRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> CloseQuestionAsync(UserRecord user, Guid questionId, CancellationToken ct);
    Task<DeskWorkspaceData> CommentRequestAsync(UserRecord user, Guid requestId, AddDeskRequestCommentRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> FlagNoticeAsync(UserRecord user, AddDeskNoticeFlagRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> ArriveBookingAsync(UserRecord user, Guid bookingId, CancellationToken ct);
    Task<DeskWorkspaceData> ReleaseBookingAsync(UserRecord user, Guid bookingId, CancellationToken ct);
    Task<DeskWorkspaceData> AddCallbackAsync(UserRecord user, AddDeskCallbackRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> CallbackOutcomeAsync(UserRecord user, Guid callbackId, DeskCallbackOutcomeRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> AddHandoffAsync(UserRecord user, AddDeskHandoffRequest request, CancellationToken ct);
    Task<DeskWorkspaceData> AcknowledgeAsync(UserRecord user, Guid handoffId, CancellationToken ct);
}

/// <summary>
/// LVP4. The front desk of one property: the least a desk needs to answer, take in parcels, check guests, track callbacks and hand work on. A resident appears as a preferred name and a unit;
/// every lookup is logged. Audited with codes only.
/// </summary>
public sealed class DeskService(IDeskStore store, IAuditLog audit, IClock clock) : IDeskService
{
    private const string Note = "Demonstration data. Nothing is sent to a carrier, a phone or a door system, and the app is not monitored continuously.";

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static IReadOnlyList<DeskChoiceData> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new DeskChoiceData(x.Key, x.Value)).ToList();
    private static string Words(string code) => code[..1] + code[1..].ToLowerInvariant().Replace('_', ' ');
    private static string Time(int minute) => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute % 1440)).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
    private static string Text(string? value, int min, int max, string field)
    {
        var t = value?.Trim() ?? "";
        return t.Length >= min && t.Length <= max ? t : throw Bad(field, $"Use {min} to {max} characters.");
    }
    private static string Choice(IReadOnlyDictionary<string, string> map, string? code, string field) =>
        code is not null && map.ContainsKey(code) ? code : throw Bad(field, "Choose one of the listed options.");
    private DateOnly Date(DateOnly? date, int? offset) => date ?? clock.Today.AddDays(offset ?? 0);
    private static ApiException Gone() => ApiException.Conflict("That is no longer in a state that allows this. Refresh and try again.");

    private async Task<DeskSelfRow> SelfAsync(UserRecord user, CancellationToken ct) =>
        await store.SelfAsync(user.Id, clock.UtcNow, ct) ?? throw ApiException.Forbidden("This account has no front desk assignment.");

    private Task AuditAsync(UserRecord user, string code, Guid? id, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LIVING_DESK", id, AuditOutcome.Success, null, ct);

    /// <summary>One write: the step, its audit code and the refreshed workspace.</summary>
    private async Task<DeskWorkspaceData> DoneAsync(UserRecord user, DeskSelfRow me, bool ok, string code, Guid? id, CancellationToken ct)
    {
        if (!ok) throw Gone();
        await AuditAsync(user, code, id, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<DeskWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct) => await BuildAsync(await SelfAsync(user, ct), ct);

    private async Task<DeskWorkspaceData> BuildAsync(DeskSelfRow me, CancellationToken ct)
    {
        var today = clock.Today;
        var read = await store.ReadAsync(me, today, ct);
        var packages = read.Packages.Select(p =>
        {
            var received = Date(p.ReceivedDate, p.OffsetDays);
            return new DeskPackageData(p.Id, p.Resident, p.Unit, p.Carrier, p.Shelf, received, PackageRules.DaysWaiting(received, today), p.IssueId, p.IssueCode is null ? null : Words(p.IssueCode));
        }).ToList();
        var questions = read.Questions.Select(q => new DeskQuestionData(q.Id, R.CategoryOf(q.CategoryCode)?.Label ?? q.CategoryCode, R.CategoryOf(q.CategoryCode)?.RouteTo ?? "", q.SummaryText, q.Resident, q.Closed, q.AtUtc)).ToList();
        var callbacks = read.Callbacks.Select(c => new DeskCallbackData(c.Id, c.Resident, c.Unit, R.CategoryOf(c.TopicCode)?.Label ?? c.TopicCode, R.Methods[c.MethodCode], R.Urgencies[c.UrgencyCode], R.Windows[c.WindowCode],
            Words(c.StateCode), c.Owner, c.AtUtc)).ToList();
        var handoffs = read.Handoffs.Select(h => new DeskHandoffData(h.Id, R.Priorities[h.PriorityCode], h.BodyText, h.FromName, h.AcknowledgedName, h.AcknowledgedName is null && h.FromUserKey != me.UserKey, h.AtUtc)).ToList();

        var queue = new List<DeskQueueData>();
        foreach (var h in read.Handoffs.Where(h => h.AcknowledgedName is null))
            queue.Add(new("Handoff", h.BodyText, "Waiting for acknowledgement", R.Priorities[h.PriorityCode], h.FromName));
        foreach (var p in packages.Where(p => p.IssueId is not null))
            queue.Add(new("Parcel", $"{p.Issue} parcel for {p.Resident}", $"Unit {p.Unit}", R.Priorities["HIGH"], me.StaffName));
        foreach (var c in read.Callbacks.Where(c => c.StateCode is "OPEN" or "ATTEMPTED"))
            queue.Add(new("Callback", $"Call back {c.Resident}", $"{R.Windows[c.WindowCode]}, {Words(c.StateCode).ToLowerInvariant()}", R.Priorities[c.UrgencyCode == "URGENT" ? "HIGH" : "NORMAL"], c.Owner));
        foreach (var q in read.Questions.Where(q => !q.Closed))
            queue.Add(new("Question", R.CategoryOf(q.CategoryCode)?.Label ?? q.CategoryCode, q.SummaryText ?? "No details kept", R.Priorities[q.CategoryCode == "SAFETY" ? "HIGH" : "NORMAL"], R.CategoryOf(q.CategoryCode)?.RouteTo ?? ""));
        foreach (var p in packages.Where(p => p.IssueId is null && p.DaysHeld >= DailyParameters.PackageHoldDays))
            queue.Add(new("Parcel", $"Uncollected parcel for {p.Resident}", $"Held {p.DaysHeld} days, unit {p.Unit}", R.Priorities["NORMAL"], me.StaffName));
        var high = R.Priorities["HIGH"];

        var minute = (int)clock.UtcNow.TimeOfDay.TotalMinutes;
        var responses = read.Callbacks.Where(c => c.FirstAttemptedAtUtc is not null).Select(c => (c.FirstAttemptedAtUtc!.Value - c.AtUtc).TotalMinutes).OrderBy(x => x).ToList();
        int? median = responses.Count < R.MinimumGroup ? null : (int)Math.Round((responses[(responses.Count - 1) / 2] + responses[responses.Count / 2]) / 2, MidpointRounding.AwayFromZero);
        var summary = new DeskSummaryData(
            R.Categories.Select(c => new DeskCountData(c.Label, R.CohortCount(read.Questions.Count(q => q.CategoryCode == c.Code)))).ToList(),
            median, read.Handoffs.Count(h => h.AcknowledgedName is null), packages.Count(p => p.IssueId is not null),
            $"Counts under {R.MinimumGroup} are not shown exactly. A response time needs at least {R.MinimumGroup} callbacks.");

        return new DeskWorkspaceData(me.PropertyName, me.StaffName, queue.OrderBy(q => q.Priority == high ? 0 : 1).ToList(), packages,
            read.Guests.Select(g => new DeskGuestData(g.GuestName, Date(g.VisitDate, g.OffsetDays), g.Nights, g.Arrived)).ToList(), R.GuestGuidance,
            R.Categories.Select(c => new DeskCategoryData(c.Code, c.Label, c.Answer, c.RouteTo, c.Sensitive)).ToList(), questions,
            read.Notices.Select(n => new DeskNoticeData(n.Id, Words(n.CategoryCode), n.Title, n.BodyText, Date(n.PostedDate, n.OffsetDays), n.Flagged)).ToList(),
            read.Flags.Select(f => new DeskFlagData(R.FlagKinds[f.KindCode], f.NoteText, f.AtUtc)).ToList(),
            read.Bookings.Select(b => new DeskBookingData(b.Id, b.Amenity, $"{Time(b.StartMinute)} to {Time(b.StartMinute + b.SlotMinutes)}", b.Capacity, b.Resident, b.Arrived, b.Released, b.RulesText, b.StartMinute, b.StartMinute + b.SlotMinutes)).ToList(),
            R.Directory.Select(d => new DeskRouteData(d.Kind, d.Title, d.Contact, d.Scope, d.Steps, R.OpenAt(d, minute))).ToList(),
            callbacks, handoffs, summary, Choices(R.Carriers), Choices(R.Methods), Choices(R.Urgencies), Choices(R.Windows), Choices(R.Outcomes), Choices(R.Priorities), Choices(R.FlagKinds), Note);
    }

    public async Task<DeskLookupData> LookupAsync(UserRecord user, DeskLookupRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var term = Text(request.Term, R.MinSearch, 40, "term");
        var found = await store.FindAsync(me, term, R.MaxSearchResults, ct);
        await store.LogAsync(me, "RESIDENT_LOOKUP", clock.UtcNow, ct);
        await AuditAsync(user, "DESK_RESIDENT_LOOKUP", null, ct);
        var today = clock.Today;
        return new DeskLookupData(found.Residents.Select(r => new DeskResidentData(r.Ref, r.Name, r.Unit,
            R.ResidentState(Date(r.LeaseStartDate, r.LeaseStartOffsetDays), Date(r.LeaseEndDate, r.LeaseEndOffsetDays), today),
            found.Requests.Where(q => q.ProfileKey == r.ProfileKey).Select(q => new DeskRequestData(q.Id, Words(q.CategoryCode), Words(q.StatusCode), Date(q.CreatedDate, q.OffsetDays), R.Methods[q.ContactCode])).ToList())).ToList(),
            "This lookup was logged. Send money or lease questions to the billing or leasing team.");
    }

    public async Task<DeskWorkspaceData> AddPackageAsync(UserRecord user, AddDeskPackageRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var carrier = R.Carriers[Choice(R.Carriers, request.Carrier, "carrier")];
        var reference = request.LabelReference?.Trim();
        if (!R.ValidReference(reference)) throw Bad("labelReference", "Use 4 to 20 letters, numbers or hyphens from the label.");
        var shelf = Text(request.Shelf, 2, 10, "shelf");
        var code = PackageRules.PickupCode(RandomNumberGenerator.GetBytes(8));
        return await DoneAsync(user, me, await store.AddPackageAsync(me, request.ResidentRef, carrier, reference!, shelf, code, clock.Today, ct), "DESK_PACKAGE_RECEIVED", null, ct);
    }

    public async Task<DeskWorkspaceData> ReleasePackageAsync(UserRecord user, Guid packageId, ReleaseDeskPackageRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var code = Text(request.PickupCode, 4, 12, "pickupCode").ToUpperInvariant();
        if (!await store.ReleasePackageAsync(me, packageId, code, clock.Today, ct)) throw Bad("pickupCode", "That code does not match a waiting parcel.");
        return await DoneAsync(user, me, true, "DESK_PACKAGE_RELEASED", packageId, ct);
    }

    public async Task<DeskWorkspaceData> ResolveIssueAsync(UserRecord user, Guid issueId, ResolveDeskPackageIssueRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var reply = Text(request.Reply, R.MinReply, R.MaxReply, "reply");
        return await DoneAsync(user, me, await store.ResolveIssueAsync(me, issueId, reply, ct), "DESK_PACKAGE_ISSUE_RESOLVED", issueId, ct);
    }

    public async Task<DeskWorkspaceData> CheckGuestAsync(UserRecord user, CheckDeskGuestRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var code = Text(request.PassCode, 4, 12, "passCode").ToUpperInvariant();
        var pass = await store.PassAsync(me, code, ct);
        var today = clock.Today;
        var valid = pass is { Cancelled: false } && today >= Date(pass.VisitDate, pass.OffsetDays) && today < Date(pass.VisitDate, pass.OffsetDays).AddDays(pass.Nights);
        if (!valid) throw Bad("passCode", "That pass is not valid today.");
        await store.RecordArrivalAsync(me, pass!.Key, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "DESK_GUEST_ARRIVED", null, ct);
    }

    public async Task<DeskWorkspaceData> AddQuestionAsync(UserRecord user, AddDeskQuestionRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var category = R.CategoryOf(request.Category) ?? throw Bad("category", "Choose one of the listed options.");
        var summary = string.IsNullOrWhiteSpace(request.Summary) ? null : Text(request.Summary, R.MinSummary, R.MaxSummary, "summary");
        if (category.Sensitive && summary is not null) throw Bad("summary", "No details are kept for this category. Route it to the team.");
        return await DoneAsync(user, me, await store.AddQuestionAsync(me, category.Code, summary, request.ResidentRef, clock.UtcNow, ct), "DESK_QUESTION_ROUTED", null, ct);
    }

    public async Task<DeskWorkspaceData> CloseQuestionAsync(UserRecord user, Guid questionId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.CloseQuestionAsync(me, questionId, ct), "DESK_QUESTION_CLOSED", questionId, ct);
    }

    public async Task<DeskWorkspaceData> CommentRequestAsync(UserRecord user, Guid requestId, AddDeskRequestCommentRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var text = Text(request.Text, R.MinReply, R.MaxReply, "text");
        var contact = string.IsNullOrEmpty(request.Contact) ? null : Choice(R.Methods, request.Contact, "contact");
        return await DoneAsync(user, me, await store.CommentRequestAsync(me, requestId, text, contact, clock.Today, DailyParameters.MaxNotesPerRequest, ct), "DESK_REQUEST_COMMENT", requestId, ct);
    }

    public async Task<DeskWorkspaceData> FlagNoticeAsync(UserRecord user, AddDeskNoticeFlagRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var kind = Choice(R.FlagKinds, request.Kind, "kind");
        var note = Text(request.Note, R.MinFlag, R.MaxFlag, "note");
        if (kind == "CONTRADICTORY" && request.NoticeId is null) throw Bad("noticeId", "Choose the notice.");
        return await DoneAsync(user, me, await store.AddFlagAsync(me, kind, request.NoticeId, note, clock.UtcNow, ct), "DESK_NOTICE_FLAGGED", request.NoticeId, ct);
    }

    public async Task<DeskWorkspaceData> ArriveBookingAsync(UserRecord user, Guid bookingId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.ArriveBookingAsync(me, bookingId, clock.Today, ct), "DESK_BOOKING_ARRIVED", bookingId, ct);
    }

    public async Task<DeskWorkspaceData> ReleaseBookingAsync(UserRecord user, Guid bookingId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.ReleaseBookingAsync(me, bookingId, clock.Today, clock.UtcNow, ct), "DESK_BOOKING_RELEASED", bookingId, ct);
    }

    public async Task<DeskWorkspaceData> AddCallbackAsync(UserRecord user, AddDeskCallbackRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var topic = R.CategoryOf(request.Topic)?.Code ?? throw Bad("topic", "Choose one of the listed options.");
        var method = Choice(R.Methods, request.Method, "method");
        var urgency = Choice(R.Urgencies, request.Urgency, "urgency");
        var window = Choice(R.Windows, request.Window, "window");
        return await DoneAsync(user, me, await store.AddCallbackAsync(me, request.ResidentRef, topic, method, urgency, window, clock.UtcNow, ct), "DESK_CALLBACK_ADDED", null, ct);
    }

    public async Task<DeskWorkspaceData> CallbackOutcomeAsync(UserRecord user, Guid callbackId, DeskCallbackOutcomeRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var outcome = Choice(R.Outcomes, request.Outcome, "outcome");
        return await DoneAsync(user, me, await store.SetCallbackOutcomeAsync(me, callbackId, outcome, clock.UtcNow, ct), "DESK_CALLBACK_OUTCOME", callbackId, ct);
    }

    public async Task<DeskWorkspaceData> AddHandoffAsync(UserRecord user, AddDeskHandoffRequest request, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        var priority = Choice(R.Priorities, request.Priority, "priority");
        var text = Text(request.Text, R.MinHandoff, R.MaxHandoff, "text");
        await store.AddHandoffAsync(me, priority, text, clock.UtcNow, ct);
        return await DoneAsync(user, me, true, "DESK_HANDOFF_ADDED", null, ct);
    }

    public async Task<DeskWorkspaceData> AcknowledgeAsync(UserRecord user, Guid handoffId, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return await DoneAsync(user, me, await store.AcknowledgeAsync(me, handoffId, clock.UtcNow, ct), "DESK_HANDOFF_ACKNOWLEDGED", handoffId, ct);
    }
}
