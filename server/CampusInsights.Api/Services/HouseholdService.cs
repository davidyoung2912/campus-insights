using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.RoommateRules;

namespace CampusInsights.Api.Services;

public interface IHouseholdService
{
    Task<HouseholdWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct);
    Task<HouseholdWorkspaceData> AddTaskAsync(UserRecord user, AddHouseholdTaskRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> CompleteTaskAsync(UserRecord user, Guid taskId, CancellationToken ct);
    Task<HouseholdWorkspaceData> AddNoteAsync(UserRecord user, Guid taskId, AddHouseholdNoteRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> SaveArrivalAsync(UserRecord user, SaveHouseholdArrivalRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> SaveObservationAsync(UserRecord user, string areaCode, SaveHouseholdObservationRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> ReplyBookingAsync(UserRecord user, Guid bookingId, ReplyHouseholdBookingRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> SaveCardAsync(UserRecord user, SaveHouseholdCardRequest request, CancellationToken ct);
    Task<HouseholdWorkspaceData> LeaveAsync(UserRecord user, CancellationToken ct);
    /// <summary>Demonstration only: puts a member who left back, so the account can be shown again.</summary>
    Task<HouseholdWorkspaceData> ReturnAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// LVP3. A roommate's view of a household: only what members chose to share, the member's own tasks, arrival, observations and card, and the property's general guide and notices.
/// Leaving ends access at once: every write is refused and the workspace is empty. Audited with codes only.
/// </summary>
public sealed class HouseholdService(IHouseholdStore store, IAuditLog audit, IClock clock) : IHouseholdService
{
    private const string Note = "Residents choose what appears here. Balances, leases, repair descriptions and messages are never shown. Photos are samples and nothing is sent to a real system.";

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private async Task<HouseholdSelfRow> SelfAsync(UserRecord user, CancellationToken ct) =>
        await store.SelfAsync(user.Id, ct) ?? throw ApiException.Forbidden("This account is not linked to a household.");

    private async Task<HouseholdSelfRow> ActiveAsync(UserRecord user, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        return me.ExitedAtUtc is null ? me : throw ApiException.Forbidden("You have left this household.");
    }

    private Task AuditAsync(UserRecord user, string code, Guid? id, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LIVING_HOUSEHOLD", id, AuditOutcome.Success, null, ct);

    private DateOnly Date(DateOnly? date, int? offset) => date ?? clock.Today.AddDays(offset ?? 0);
    private static string Time(int minute) => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute)).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
    private static string Words(string code) => code[..1] + code[1..].ToLowerInvariant().Replace('_', ' ');
    private static IReadOnlyList<HouseholdChoiceData> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new HouseholdChoiceData(x.Key, x.Value)).ToList();

    /// <summary>The people as this member may see them: a member who has not chosen to share is "Roommate N".</summary>
    private static List<(long Key, HouseholdMemberData Data)> People(HouseholdSelfRow me, IReadOnlyList<HouseholdPersonRow> rows) => rows.Select((p, i) =>
    {
        var mine = p.Key == me.MemberKey;
        var named = mine || p.Shared;
        return (p.Key, new HouseholdMemberData(i + 1, named ? p.FirstName : $"Roommate {i + 1}", p.Leaseholder ? "Leaseholder" : "Roommate", mine, named ? p.IntroText : null));
    }).ToList();

    public async Task<HouseholdWorkspaceData> WorkspaceAsync(UserRecord user, CancellationToken ct) => await BuildAsync(await SelfAsync(user, ct), ct);

    private async Task<HouseholdWorkspaceData> BuildAsync(HouseholdSelfRow me, CancellationToken ct)
    {
        var basis = me.SourceCode == "HOUSEHOLD_OCCUPANCY" ? "Listed as an occupant of this home. Not a leaseholder." : "Invited to this household. Not a leaseholder.";
        var since = DateOnly.FromDateTime(me.SinceUtc);
        if (me.ExitedAtUtc is not null)
            return new HouseholdWorkspaceData("LEFT", me.HouseholdLabel, me.PropertyName, basis, since, [], [], [], [], [], new HouseholdMyArrivalData(null, null, false), [], null, [],
                new HouseholdSharingData(false, null), [], [], [], Note);

        var read = await store.ReadAsync(me, ct);
        var people = People(me, read.People);
        var byKey = people.ToDictionary(p => p.Key, p => p.Data);
        string Name(long key) => byKey.TryGetValue(key, out var m) ? m.Name : "A former member";

        var tasks = read.Tasks.Select(t => new HouseholdTaskData(t.Id, t.Title, t.Assignee is { } a && byKey.TryGetValue(a, out var who) ? who.No : null, t.Assignee is { } x ? Name(x) : null,
            t.DueDate is null && t.OffsetDays is null ? null : Date(t.DueDate, t.OffsetDays), t.Done, t.IsPrivate,
            t.Creator == me.MemberKey || t.Assignee == me.MemberKey || t.Assignee is null,
            read.Notes.Where(n => n.TaskKey == t.Key).Select(n => new HouseholdNoteData(Name(n.MemberKey), n.Text, n.AtUtc)).ToList())).ToList();

        var arrivals = new List<HouseholdArrivalData>();
        foreach (var s in read.Slots.Where(s => s.MemberKey != me.MemberKey))
            arrivals.Add(s.StartMinute is { } start
                ? new HouseholdArrivalData(Name(s.MemberKey), false, Date(s.SlotDate, s.OffsetDays), Time(start))
                : new HouseholdArrivalData(Name(s.MemberKey), false, null, null));
        arrivals.AddRange(read.Plans.Select(p => new HouseholdArrivalData(Name(p.MemberKey), p.MemberKey == me.MemberKey, p.ArrivalDate, R.Windows.GetValueOrDefault(p.WindowCode, p.WindowCode))));

        var mine = read.Plans.FirstOrDefault(p => p.MemberKey == me.MemberKey);
        var card = read.People.FirstOrDefault(p => p.Key == me.MemberKey);
        var seen = R.Areas.Select(a =>
        {
            var o = read.Observations.FirstOrDefault(x => x.AreaCode == a.Key);
            return new HouseholdObservationData(a.Key, a.Value, o?.ConditionCode, o?.NoteText, o?.PhotoCode);
        }).ToList();
        var notices = read.Notices.Select(n => new HouseholdNoticeData(Words(n.CategoryCode), n.Title, n.BodyText, Date(n.PostedDate, n.OffsetDays)))
            .Where(n => n.Posted <= clock.Today).OrderByDescending(n => n.Posted).Take(20).ToList();

        return new HouseholdWorkspaceData("ACTIVE", me.HouseholdLabel, me.PropertyName, basis, since, people.Select(p => p.Data).ToList(), tasks,
            read.Requests.Select(r => new HouseholdRequestData(r.Id, Name(r.By), Words(r.CategoryCode), Words(r.StatusCode), Date(r.CreatedDate, r.OffsetDays))).ToList(),
            read.Bookings.Select(b => new HouseholdBookingData(b.Id, Name(b.By), b.Amenity, Date(b.BookDate, b.OffsetDays), Time(b.StartMinute), b.ReplyCode)).ToList(),
            arrivals, new HouseholdMyArrivalData(mine?.ArrivalDate, mine?.WindowCode, mine?.Shared ?? false), seen,
            read.Guide is { } g ? new HouseholdGuideData(g.ArrivalText, g.ParkingText, g.LoadingText, g.ServicesText, g.ReviewedOn) : null,
            notices, new HouseholdSharingData(card?.Shared ?? false, card?.IntroText), read.Log.Select(l => new HouseholdLogData(Words(l.ActionCode), l.AtUtc)).ToList(),
            Choices(R.Windows), Choices(R.Photos), Note);
    }

    public async Task<HouseholdWorkspaceData> AddTaskAsync(UserRecord user, AddHouseholdTaskRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!R.TitleOk(request.Title)) throw Bad("title", $"Give the task {R.TitleMin} to {R.TitleMax} characters.");
        if (!R.DueOk(request.Due, clock.Today)) throw Bad("due", "Choose a date from today to a year ahead.");
        var read = await store.ReadAsync(me, ct);
        if (read.Tasks.Count(t => !t.Done) >= R.MaxOpenTasks) throw ApiException.Conflict("There are too many open tasks. Finish one first.");
        long? assignee = null;
        if (request.AssigneeNo is { } no)
        {
            if (no < 1 || no > read.People.Count) throw Bad("assigneeNo", "Choose someone in the household.");
            assignee = read.People[no - 1].Key;
            if (request.Private && assignee != me.MemberKey) throw Bad("assigneeNo", "A private task can only be yours.");
        }
        await store.AddTaskAsync(me, request.Title!.Trim(), assignee, request.Due, request.Private, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_TASK", null, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> CompleteTaskAsync(UserRecord user, Guid taskId, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!await store.CompleteTaskAsync(me, taskId, clock.UtcNow, ct)) throw ApiException.NotFound("That task is not open to you.");
        await AuditAsync(user, "LIVING_HOUSEHOLD_TASK_DONE", taskId, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> AddNoteAsync(UserRecord user, Guid taskId, AddHouseholdNoteRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!R.NoteOk(request.Text)) throw Bad("text", $"Write {R.NoteMin} to {R.NoteMax} characters.");
        if (!await store.AddNoteAsync(me, taskId, request.Text!.Trim(), R.MaxNotesPerTask, ct)) throw ApiException.NotFound("That task is not open for messages.");
        await AuditAsync(user, "LIVING_HOUSEHOLD_NOTE", taskId, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> SaveArrivalAsync(UserRecord user, SaveHouseholdArrivalRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (request.Date is not { } date || !R.ArrivalOk(date, clock.Today)) throw Bad("date", $"Choose a date from today to {R.ArrivalDaysAhead} days ahead.");
        if (request.Window is null || !R.Windows.ContainsKey(request.Window)) throw Bad("window", "Choose a time of day.");
        await store.SaveArrivalAsync(me, date, request.Window, request.Shared, ct);
        await store.LogAsync(me, request.Shared ? "ARRIVAL_SHARED" : "ARRIVAL_PRIVATE", clock.UtcNow, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_ARRIVAL", null, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> SaveObservationAsync(UserRecord user, string areaCode, SaveHouseholdObservationRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!R.Areas.ContainsKey(areaCode)) throw ApiException.NotFound("That area was not found.");
        if (!R.ObservationOk(request.Condition, request.Note)) throw Bad("note", $"Choose a condition. A defect needs {R.NoteMin} to {R.ObservationMax} characters.");
        if (request.PhotoCode is not null && !R.Photos.ContainsKey(request.PhotoCode)) throw Bad("photoCode", "Choose one of the sample photos.");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await store.SaveObservationAsync(me, areaCode, request.Condition!, note, request.PhotoCode, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_OBSERVATION", null, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> ReplyBookingAsync(UserRecord user, Guid bookingId, ReplyHouseholdBookingRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!await store.ReplyBookingAsync(me, bookingId, request.Coming ? "COMING" : "NOT_COMING", ct)) throw ApiException.NotFound("That booking was not found.");
        await AuditAsync(user, "LIVING_HOUSEHOLD_BOOKING_REPLY", bookingId, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> SaveCardAsync(UserRecord user, SaveHouseholdCardRequest request, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        if (!R.IntroOk(request.Intro)) throw Bad("intro", $"Keep the introduction to {R.IntroMax} characters.");
        await store.SaveCardAsync(me, request.Shared, string.IsNullOrWhiteSpace(request.Intro) ? null : request.Intro.Trim(), ct);
        await store.LogAsync(me, request.Shared ? "CARD_SHARED" : "CARD_HIDDEN", clock.UtcNow, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_SHARING", null, ct);
        return await BuildAsync(me, ct);
    }

    public async Task<HouseholdWorkspaceData> LeaveAsync(UserRecord user, CancellationToken ct)
    {
        var me = await ActiveAsync(user, ct);
        await store.SetExitedAsync(me, clock.UtcNow, ct);
        await store.LogAsync(me, "LEFT_HOUSEHOLD", clock.UtcNow, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_LEAVE", null, ct);
        return await BuildAsync(await SelfAsync(user, ct), ct);
    }

    public async Task<HouseholdWorkspaceData> ReturnAsync(UserRecord user, CancellationToken ct)
    {
        var me = await SelfAsync(user, ct);
        if (me.ExitedAtUtc is null) throw ApiException.Conflict("You are already in the household.");
        await store.SetExitedAsync(me, null, ct);
        await store.LogAsync(me, "RETURNED", clock.UtcNow, ct);
        await AuditAsync(user, "LIVING_HOUSEHOLD_RETURN", null, ct);
        return await BuildAsync(await SelfAsync(user, ct), ct);
    }
}
