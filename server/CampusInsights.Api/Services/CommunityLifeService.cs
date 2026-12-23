using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICommunityLifeService
{
    Task<EventsData> EventsAsync(UserRecord user, CancellationToken ct);
    Task<EventsData> RsvpAsync(UserRecord user, Guid id, RsvpRequest request, CancellationToken ct);
    Task<EventsData> CancelRsvpAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<EventsData> SetInterestsAsync(UserRecord user, EventInterestsRequest request, CancellationToken ct);
    Task<AnnouncementsData> AnnouncementsAsync(UserRecord user, CancellationToken ct);
    Task<BoardData> BoardAsync(UserRecord user, CancellationToken ct);
    Task<BoardData> AddPostAsync(UserRecord user, NewPostRequest request, CancellationToken ct);
    Task<BoardData> ResolvePostAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<BoardData> ReportPostAsync(UserRecord user, Guid id, ReportPostRequest request, CancellationToken ct);
    Task<BoardData> DemoApprovePostAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<ClubsData> ClubsAsync(UserRecord user, CancellationToken ct);
    Task<ClubsData> JoinClubAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<ClubsData> LeaveClubAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<PackingData> PackingAsync(UserRecord user, CancellationToken ct);
    Task<PackingData> ClaimAsync(UserRecord user, string code, CancellationToken ct);
    Task<PackingData> ReleaseAsync(UserRecord user, string code, CancellationToken ct);
    Task<BillsData> BillsAsync(UserRecord user, CancellationToken ct);
    Task<BillsData> AddBillAsync(UserRecord user, NewBillRequest request, CancellationToken ct);
    Task<BillsData> DeleteBillAsync(UserRecord user, Guid id, CancellationToken ct);
}

/// <summary>
/// Community life for the signed-in resident (plan CL10b): events and RSVP with dietary tags, building announcements, the moderated board with lost and found, clubs, the household's shared
/// packing list and bill split. The server decides what is shown and what is allowed; the client only draws it. Audit entries carry codes and counts, never a post, a diet or an amount.
/// </summary>
public sealed class CommunityLifeService(ICommunityLifeStore store, ICommunityStore community, ILivingStore living, LivingOptions options, IClock clock, IAuditLog audit) : ICommunityLifeService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");
    private static LifeOptionData O(LifeOption o) => new(o.Code, o.Label);

    private Task AuditAsync(UserRecord u, string action, object detail, CancellationToken ct) => audit.WriteAsync(u.ExternalSubject, action, "LIVING", null, AuditOutcome.Success, detail, ct);

    // ---- Events -------------------------------------------------------------------------------------------------

    private async Task<EventsData> BuildEvents(UserRecord user, CancellationToken ct)
    {
        var rows = await store.EventsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var interests = await store.InterestsAsync(user.Id, ct);
        var items = rows.Select(e =>
        {
            var status = CommunityLifeRules.EventStatus(e.Date, clock.Today, e.Capacity, e.Going, e.Mine);
            var kind = CommunityLifeRules.Kind(e.Kind);
            return new EventData(e.Id, e.Kind, kind?.Label ?? e.Kind, e.Title, e.Detail, e.Place, e.Date, e.StartMinute, e.StartMinute + e.Duration, CommunityLifeRules.SpotsLeft(e.Capacity, e.Going), status,
                CommunityLifeRules.SplitCodes(e.DietOffered, CommunityLifeRules.Diets), CommunityLifeRules.SplitCodes(e.MyDiet, CommunityLifeRules.Diets), status is "OPEN" or "GOING", interests.Contains(e.Kind), e.Capacity);
        }).ToList();
        return new EventsData(clock.Today, items, CommunityLifeRules.Diets.Select(O).ToList(), CommunityLifeParameters.MaxUpcomingRsvps, CommunityLifeParameters.MaxDietTags, CommunityLifeRules.EventNote,
            CommunityLifeRules.EventKinds.Select(O).ToList(), interests);
    }

    public Task<EventsData> EventsAsync(UserRecord user, CancellationToken ct) => BuildEvents(user, ct);

    public async Task<EventsData> RsvpAsync(UserRecord user, Guid id, RsvpRequest request, CancellationToken ct)
    {
        var problem = CommunityLifeRules.CheckDiet(request.Diet);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        var diet = request.Diet is { Count: > 0 } ? string.Join(',', request.Diet) : null;
        var outcome = await store.RsvpAsync(user.Id, id, diet, CommunityLifeParameters.MaxUpcomingRsvps, clock.Today, ct);
        switch (outcome)
        {
            case RsvpOutcome.NoSuchEvent: throw ApiException.NotFound();
            case RsvpOutcome.Past: throw ApiException.Conflict("This event has already happened.");
            case RsvpOutcome.Full: throw ApiException.Conflict("This event is full.");
            case RsvpOutcome.TooMany: throw ApiException.Conflict($"You can hold {CommunityLifeParameters.MaxUpcomingRsvps} places at a time. Cancel one first.");
        }
        await AuditAsync(user, "LIVING_EVENT_RSVP", new { diet = request.Diet?.Count ?? 0 }, ct);
        return await BuildEvents(user, ct);
    }

    public async Task<EventsData> SetInterestsAsync(UserRecord user, EventInterestsRequest request, CancellationToken ct)
    {
        var kinds = (request.Kinds ?? []).Distinct().ToList();
        if (kinds.Any(k => CommunityLifeRules.Kind(k) is null)) throw Bad("kinds", "Pick from the kinds listed.");
        if (!await store.SetInterestsAsync(user.Id, kinds, ct)) throw NotResident();
        await AuditAsync(user, "LIVING_EVENT_INTERESTS", new { count = kinds.Count }, ct);
        return await BuildEvents(user, ct);
    }

    public async Task<EventsData> CancelRsvpAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!await store.CancelRsvpAsync(user.Id, id, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "LIVING_EVENT_UNRSVP", new { }, ct);
        return await BuildEvents(user, ct);
    }

    // ---- Announcements ------------------------------------------------------------------------------------------

    public async Task<AnnouncementsData> AnnouncementsAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.AnnouncementsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var items = rows.Select(a => new AnnouncementData(a.Id, a.Category, CommunityLifeRules.AnnouncementCategories.FirstOrDefault(c => c.Code == a.Category)?.Label ?? a.Category, a.Title, a.Body, a.Posted, a.Pinned,
            CommunityLifeRules.IsEarlier(a.Posted, clock.Today, a.Pinned))).ToList();
        return new AnnouncementsData(clock.Today, items, items.Count(i => i.Earlier));
    }

    // ---- Board --------------------------------------------------------------------------------------------------

    private async Task<BoardData> BuildBoard(UserRecord user, CancellationToken ct)
    {
        var rows = await store.BoardAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var demo = options.DemoControls && (await living.SelfAsync(user.Id, clock.Today, ct))?.IsDemo == true;
        var items = rows.Where(r => CommunityLifeRules.BoardVisible(r.State, r.Mine)).Select(r => new BoardPostData(r.Id, r.Category,
            CommunityLifeRules.BoardCategories.FirstOrDefault(c => c.Code == r.Category)?.Label ?? r.Category, r.Title, r.Body, r.Posted, r.State, CommunityLifeRules.StateLabel(r.State), r.Mine, r.Reported,
            CommunityLifeRules.CanResolve(r.State, r.Mine), CommunityLifeRules.CanReport(r.State, r.Mine, r.Reported), demo && r.Mine && r.State == "PENDING")).ToList();
        var open = rows.Count(r => r.Mine && r.State is "PENDING" or "PUBLISHED" or "HELD");
        return new BoardData(items, CommunityLifeRules.BoardCategories.Select(O).ToList(), CommunityLifeRules.ReportReasons.Select(O).ToList(), open, CommunityLifeParameters.MaxOpenPosts,
            CommunityLifeParameters.MaxTitle, CommunityLifeParameters.MaxBody, CommunityLifeRules.BoardNote);
    }

    public Task<BoardData> BoardAsync(UserRecord user, CancellationToken ct) => BuildBoard(user, ct);

    public async Task<BoardData> AddPostAsync(UserRecord user, NewPostRequest request, CancellationToken ct)
    {
        var problem = CommunityLifeRules.CheckPost(request.Category, request.Title, request.Body);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        if (await store.AddPostAsync(user.Id, request.Category, request.Title.Trim(), request.Body.Trim(), CommunityLifeParameters.MaxOpenPosts, clock.Today, ct) == PostOutcome.TooMany)
            throw ApiException.Conflict($"You can have {CommunityLifeParameters.MaxOpenPosts} open posts at a time. Close one first.");
        await AuditAsync(user, "LIVING_BOARD_POST", new { category = request.Category }, ct);
        return await BuildBoard(user, ct);
    }

    public async Task<BoardData> ResolvePostAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!await store.ResolvePostAsync(user.Id, id, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "LIVING_BOARD_RESOLVE", new { }, ct);
        return await BuildBoard(user, ct);
    }

    public async Task<BoardData> ReportPostAsync(UserRecord user, Guid id, ReportPostRequest request, CancellationToken ct)
    {
        if (CommunityLifeRules.ReportReasons.All(r => r.Code != request.Reason)) throw Bad("reason", "Pick a reason from the list.");
        switch (await store.ReportPostAsync(user.Id, id, request.Reason, CommunityLifeParameters.ReportsToHold, ct))
        {
            case PostReportOutcome.NoSuchPost: throw ApiException.NotFound();
            case PostReportOutcome.Already: throw ApiException.Conflict("You have already reported this post.");
        }
        await AuditAsync(user, "LIVING_BOARD_REPORT", new { reason = request.Reason }, ct);
        return await BuildBoard(user, ct);
    }

    /// <summary>Demonstration only: the property team approves the resident's own pending post, standing in for moderation that is not built here.</summary>
    public async Task<BoardData> DemoApprovePostAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!options.DemoControls) throw ApiException.NotFound();
        var self = await living.SelfAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        if (!self.IsDemo) throw ApiException.Forbidden("Only a demonstration resident can do this.");
        if (!await store.DemoApprovePostAsync(user.Id, id, ct)) throw ApiException.Conflict("There is no pending post of yours with this id.");
        await AuditAsync(user, "LIVING_BOARD_DEMO_APPROVE", new { }, ct);
        return await BuildBoard(user, ct);
    }

    // ---- Clubs --------------------------------------------------------------------------------------------------

    private async Task<ClubsData> BuildClubs(UserRecord user, CancellationToken ct)
    {
        var rows = await store.ClubsAsync(user.Id, ct) ?? throw NotResident();
        return new ClubsData(rows.Select(k => new ClubData(k.Id, k.Code, k.Name, k.Blurb, k.Meets, k.Members, k.Mine)).ToList(), rows.Count(k => k.Mine), CommunityLifeParameters.MaxClubs);
    }

    public Task<ClubsData> ClubsAsync(UserRecord user, CancellationToken ct) => BuildClubs(user, ct);

    public async Task<ClubsData> JoinClubAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        switch (await store.JoinClubAsync(user.Id, id, CommunityLifeParameters.MaxClubs, ct))
        {
            case ClubOutcome.NoSuchClub: throw ApiException.NotFound();
            case ClubOutcome.Already: throw ApiException.Conflict("You are already in this club.");
            case ClubOutcome.TooMany: throw ApiException.Conflict($"You can be in {CommunityLifeParameters.MaxClubs} clubs at a time. Leave one first.");
        }
        await AuditAsync(user, "LIVING_CLUB_JOIN", new { }, ct);
        return await BuildClubs(user, ct);
    }

    public async Task<ClubsData> LeaveClubAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!await store.LeaveClubAsync(user.Id, id, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "LIVING_CLUB_LEAVE", new { }, ct);
        return await BuildClubs(user, ct);
    }

    // ---- Packing list -------------------------------------------------------------------------------------------

    private static string Name(IReadOnlyList<MemberRow> all, MemberRow m) => m.IsMe ? "You" : HouseholdRules.DisplayName(m.FirstName, m.Shared, all.ToList().IndexOf(m) + 1);

    private async Task<PackingData> BuildPacking(UserRecord user, CancellationToken ct)
    {
        var all = await community.MembersAsync(user.Id, ct) ?? throw NotResident();
        if (!all.Any(m => m.IsMe)) return new PackingData(false, [], 0, CommunityLifeRules.PackingNote);
        var claims = (await store.ClaimsAsync(user.Id, ct) ?? throw NotResident()).ToDictionary(c => c.ItemCode, c => all.FirstOrDefault(m => m.Key == c.MemberKey));
        var items = CommunityLifeRules.Packing.Select(i =>
        {
            claims.TryGetValue(i.Code, out var by);
            return new PackingItemData(i.Code, i.Label, i.Group, by is null ? null : Name(all, by), by?.IsMe == true);
        }).ToList();
        return new PackingData(true, items, items.Count(i => i.ClaimedBy is not null), CommunityLifeRules.PackingNote);
    }

    public Task<PackingData> PackingAsync(UserRecord user, CancellationToken ct) => BuildPacking(user, ct);

    public async Task<PackingData> ClaimAsync(UserRecord user, string code, CancellationToken ct)
    {
        if (CommunityLifeRules.FindItem(code) is null) throw ApiException.NotFound();
        switch (await store.ClaimAsync(user.Id, code, ct))
        {
            case ClaimOutcome.NoHousehold: throw ApiException.Conflict("No household is recorded for you yet.");
            case ClaimOutcome.Taken: throw ApiException.Conflict("Someone in your household has already claimed this.");
        }
        await AuditAsync(user, "LIVING_PACKING_CLAIM", new { item = code }, ct);
        return await BuildPacking(user, ct);
    }

    public async Task<PackingData> ReleaseAsync(UserRecord user, string code, CancellationToken ct)
    {
        if (CommunityLifeRules.FindItem(code) is null) throw ApiException.NotFound();
        if (!await store.ReleaseAsync(user.Id, code, ct)) throw ApiException.Conflict("You have not claimed this item.");
        await AuditAsync(user, "LIVING_PACKING_RELEASE", new { item = code }, ct);
        return await BuildPacking(user, ct);
    }

    // ---- Bill split ---------------------------------------------------------------------------------------------

    private static decimal Money(long cents) => cents / 100m;

    private async Task<BillsData> BuildBills(UserRecord user, CancellationToken ct)
    {
        var kinds = CommunityLifeRules.BillKinds.Select(O).ToList();
        var all = await community.MembersAsync(user.Id, ct) ?? throw NotResident();
        if (!all.Any(m => m.IsMe)) return new BillsData(false, [], [], [], 0, kinds, CommunityLifeParameters.MaxBillAmount, CommunityLifeParameters.MaxBillAgeDays, CommunityLifeRules.BillNote);
        var rows = await store.BillsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        int Pos(long key) => all.ToList().FindIndex(m => m.Key == key);
        var paid = rows.Select(b => (Pos(b.PaidByKey), CommunityLifeRules.ToCents(b.Amount))).ToList();
        var net = CommunityLifeRules.Balances(paid, all.Count);
        var paidBy = new long[all.Count];
        foreach (var (who, cents) in paid) if (who >= 0) paidBy[who] += cents;
        var people = all.Select((m, i) => new BillPersonData(Name(all, m), m.IsMe, Money(paidBy[i]), Money(paidBy[i] - net[i]), Money(net[i]))).ToList();
        var settle = CommunityLifeRules.Settle(net).Select(t => new BillTransferData(people[t.From].Name, people[t.To].Name, Money(t.Cents), people[t.From].IsMe, people[t.To].IsMe)).ToList();
        var items = rows.Select(b =>
        {
            var who = all.FirstOrDefault(m => m.Key == b.PaidByKey);
            return new BillData(b.Id, b.Kind, CommunityLifeRules.BillKinds.FirstOrDefault(k => k.Code == b.Kind)?.Label ?? b.Kind, b.Amount, who is null ? "Roommate" : Name(all, who), who?.IsMe == true, b.Date);
        }).Reverse().ToList();
        return new BillsData(true, items, people, settle, Money(paid.Sum(p => p.Item2)), kinds, CommunityLifeParameters.MaxBillAmount, CommunityLifeParameters.MaxBillAgeDays, CommunityLifeRules.BillNote);
    }

    public Task<BillsData> BillsAsync(UserRecord user, CancellationToken ct) => BuildBills(user, ct);

    public async Task<BillsData> AddBillAsync(UserRecord user, NewBillRequest request, CancellationToken ct)
    {
        var date = request.Date ?? clock.Today;
        var problem = CommunityLifeRules.CheckBill(request.Kind, request.Amount, date, clock.Today);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        if (!await store.AddBillAsync(user.Id, request.Kind, request.Amount, date, ct)) throw ApiException.Conflict("No household is recorded for you yet.");
        await AuditAsync(user, "LIVING_BILL_ADD", new { kind = request.Kind }, ct);
        return await BuildBills(user, ct);
    }

    public async Task<BillsData> DeleteBillAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!await store.DeleteBillAsync(user.Id, id, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "LIVING_BILL_DELETE", new { }, ct);
        return await BuildBills(user, ct);
    }
}
