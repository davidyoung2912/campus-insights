using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class ReportCollaborationTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 7);

    [Theory]
    [InlineData("WEEKLY", "2026-12-07", "2026-12-14")]
    [InlineData("MONTHLY", "2026-01-31", "2026-02-28")]
    [InlineData("MONTHLY", "2026-12-15", "2027-01-15")]
    [InlineData("QUARTERLY", "2026-11-30", "2027-02-28")]
    public void Next_moves_by_the_cadence(string cadence, string from, string expected) => Assert.Equal(DateOnly.Parse(expected), ReportCollaboration.Next(cadence, DateOnly.Parse(from)));

    [Fact]
    public void Rolling_after_a_late_meeting_lands_in_the_future_and_keeps_the_day()
    {
        // Planned for 31 January, held on time: February clamps, but rolling from the planned date again keeps the 31st in March.
        Assert.Equal(new DateOnly(2026, 2, 28), ReportCollaboration.Roll("MONTHLY", new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 31)));
        Assert.Equal(new DateOnly(2026, 3, 31), ReportCollaboration.Roll("MONTHLY", new DateOnly(2026, 1, 31), new DateOnly(2026, 3, 1)));
        // Held three weeks late: the next weekly meeting is the first planned one after the day held.
        Assert.Equal(new DateOnly(2026, 12, 14), ReportCollaboration.Roll("WEEKLY", new DateOnly(2026, 11, 16), new DateOnly(2026, 12, 7)));
        Assert.Equal(new DateOnly(2026, 4, 30), ReportCollaboration.Roll("QUARTERLY", new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 2)));
    }

    private static ReportCollaboration.AgendaInput Item(string? title = "Occupancy", string? route = "/performance", bool report = false) => new(title, route, report);

    [Fact]
    public void A_good_pack_has_no_problems() => Assert.Empty(ReportCollaboration.PackProblems("Monday review", "WEEKLY", Today, [Item()], Today));

    [Fact]
    public void Pack_problems_name_the_field()
    {
        Assert.Contains("title", ReportCollaboration.PackProblems(" ", "WEEKLY", Today, [Item()], Today).Keys);
        Assert.Contains("cadence", ReportCollaboration.PackProblems("t", "DAILY", Today, [Item()], Today).Keys);
        Assert.Contains("nextMeetingDate", ReportCollaboration.PackProblems("t", "WEEKLY", Today.AddDays(-1), [Item()], Today).Keys);
        Assert.Contains("nextMeetingDate", ReportCollaboration.PackProblems("t", "WEEKLY", null, [Item()], Today).Keys);
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, [], Today).Keys);
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, Enumerable.Repeat(Item(), 13).ToList(), Today).Keys);
    }

    [Fact]
    public void An_agenda_item_needs_a_title_an_allowed_view_or_a_report()
    {
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, [Item(title: "")], Today).Keys);
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, [Item(route: "https://evil.example")], Today).Keys);
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, [Item(route: "/admin")], Today).Keys);
        Assert.Contains("items", ReportCollaboration.PackProblems("t", "WEEKLY", Today, [Item(route: null)], Today).Keys);
        Assert.Empty(ReportCollaboration.PackProblems("t", "WEEKLY", Today, [Item(route: null, report: true)], Today));
    }

    [Fact]
    public void Every_agenda_route_is_an_in_app_path() => Assert.All(ReportCollaboration.AgendaRoutes, r => Assert.Matches(@"^/[a-z/]*$", r));

    [Theory]
    [InlineData("QUEUED", "QUEUED")]
    [InlineData("RUNNING", "QUEUED")]
    [InlineData("SUCCEEDED", "DELIVERED")]
    [InlineData("FAILED", "FAILED")]
    public void Delivery_status_follows_the_job(string job, string expected) => Assert.Equal(expected, ReportCollaboration.DeliveryStatus(job));

    [Fact]
    public void An_approver_is_neither_the_owner_nor_the_recipient()
    {
        Assert.True(ReportCollaboration.MayApproveRecipient(3, 1, 2));
        Assert.False(ReportCollaboration.MayApproveRecipient(1, 1, 2));
        Assert.False(ReportCollaboration.MayApproveRecipient(2, 1, 2));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private sealed class Store : IReportCollabStore
    {
        public CollabResult Add { get; set; } = CollabResult.Ok;
        public CollabResult Approve { get; set; } = CollabResult.Ok;
        public CollabResult Held { get; set; } = CollabResult.Ok;
        public List<RecipientRow> Rows { get; } = [new() { RecipientId = Guid.NewGuid(), ReportName = "R", RecipientName = "B", StatusCode = "REQUESTED", RequestedByName = "A", RequesterKey = 1, RecipientKey = 2 }];
        public Task<IReadOnlyList<RecipientRow>?> RecipientsAsync(long userKey, bool isAdmin, Guid reportId, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecipientRow>?>(Add == CollabResult.NotFound ? null : Rows);
        public Task<IReadOnlyList<PersonRow>> CandidatesAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PersonRow>>([new PersonRow { UserId = Guid.NewGuid(), DisplayName = "B" }]);
        public Task<IReadOnlyList<RecipientRow>> PendingRecipientsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<RecipientRow>>(Rows);
        public Task<(CollabResult Result, Guid? Id)> AddRecipientAsync(long userKey, DateTime now, Guid reportId, Guid recipientUserId, CancellationToken ct) => Task.FromResult((Add, Add == CollabResult.Ok ? (Guid?)Guid.NewGuid() : null));
        public Task<CollabResult> ApproveRecipientAsync(long deciderKey, DateTime now, Guid recipientId, CancellationToken ct) => Task.FromResult(Approve);
        public Task<CollabResult> RemoveRecipientAsync(long userKey, bool isAdmin, Guid recipientId, CancellationToken ct) => Task.FromResult(CollabResult.Ok);
        public Task<IReadOnlyList<DeliveryRow>?> DeliveriesAsync(long userKey, Guid reportId, int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<DeliveryRow>?>([new DeliveryRow { RecipientName = "B", ChannelCode = "IN_APP", JobStatus = "SUCCEEDED" }, new DeliveryRow { RecipientName = "C", ChannelCode = "IN_APP", JobStatus = "FAILED", FailureCode = "FORBIDDEN" }]);
        public Task<int> QueueDeliveriesAsync(Guid reportId, string requestJson, string exportType, DateTime now, CancellationToken ct) => Task.FromResult(0);
        public Task<(IReadOnlyList<PackRow> Packs, IReadOnlyList<AgendaRow> Items, IReadOnlyList<HeldRow> Held)> PacksAsync(long userKey, CancellationToken ct)
        {
            var id = Guid.NewGuid();
            return Task.FromResult<(IReadOnlyList<PackRow>, IReadOnlyList<AgendaRow>, IReadOnlyList<HeldRow>)>(([new PackRow { PackId = id, Title = "Monday", CadenceCode = "WEEKLY", NextMeetingDate = new DateTime(2026, 12, 14), IsActive = true }],
                [new AgendaRow { PackId = id, Position = 1, Title = "Occupancy", ViewRoute = "/performance" }], [new HeldRow { PackId = id, HeldOn = new DateTime(2026, 12, 7), HeldByName = "A" }]));
        }
        public Task<(CollabResult Result, Guid? Id)> CreatePackAsync(long userKey, DateTime now, PackSave p, CancellationToken ct) => Task.FromResult((CollabResult.Ok, (Guid?)Guid.NewGuid()));
        public Task<CollabResult> UpdatePackAsync(long userKey, Guid packId, PackSave p, CancellationToken ct) => Task.FromResult(CollabResult.Ok);
        public Task<CollabResult> RecordHeldAsync(long userKey, DateTime now, Guid packId, DateOnly heldOn, string? notes, CancellationToken ct) => Task.FromResult(Held);
        public Task<CollabResult> SetCoveredAsync(long userKey, Guid packId, IReadOnlyList<int> positions, DateOnly day, CancellationToken ct) => Task.FromResult(Held);
    }
    private static (ReportCollabService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new ReportCollabService(s, a, new Clock()), s, a); }
    private static UserRecord User(long id = 3) => new() { Id = id, PublicId = Guid.NewGuid(), ExternalSubject = $"u{id}", DisplayName = $"U{id}" };

    [Fact]
    public async Task Recipients_are_requested_and_audited_and_only_a_neutral_admin_can_approve()
    {
        var (svc, _, audit) = Make();
        await svc.AddRecipientAsync(User(1), Guid.NewGuid(), new RecipientAddRequest(Guid.NewGuid()), CancellationToken.None);
        Assert.Contains("REPORT_RECIPIENT_REQUESTED", audit.Types);
        Assert.True((await svc.PendingAsync(User(3), CancellationToken.None)).Items[0].CanApprove);
        Assert.False((await svc.PendingAsync(User(1), CancellationToken.None)).Items[0].CanApprove); // the owner
        Assert.False((await svc.PendingAsync(User(2), CancellationToken.None)).Items[0].CanApprove); // the recipient
        Assert.False((await svc.RecipientsAsync(User(3), false, Guid.NewGuid(), CancellationToken.None)).Items[0].CanApprove); // not an admin
        await Assert.ThrowsAsync<ApiException>(() => svc.AddRecipientAsync(User(1), Guid.NewGuid(), new RecipientAddRequest(null), CancellationToken.None));
    }

    [Theory]
    [InlineData(CollabResult.NotFound, 404)]
    [InlineData(CollabResult.InvalidRecipient, 400)]
    [InlineData(CollabResult.Conflict, 409)]
    [InlineData(CollabResult.Limit, 409)]
    public async Task Store_refusals_on_add_become_errors(CollabResult r, int status)
    {
        var (svc, store, audit) = Make();
        store.Add = r;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.AddRecipientAsync(User(1), Guid.NewGuid(), new RecipientAddRequest(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(status, ex.Status);
        Assert.Empty(audit.Types);
    }

    [Fact]
    public async Task Approval_by_a_party_is_refused()
    {
        var (svc, store, audit) = Make();
        store.Approve = CollabResult.SelfDecision;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.ApproveRecipientAsync(User(1), Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(403, ex.Status);
        Assert.Empty(audit.Types);
        store.Approve = CollabResult.Ok;
        await svc.ApproveRecipientAsync(User(3), Guid.NewGuid(), CancellationToken.None);
        Assert.Contains("REPORT_RECIPIENT_APPROVED", audit.Types);
    }

    [Fact]
    public async Task Deliveries_show_a_delivery_state_not_a_job_state()
    {
        var (svc, _, _) = Make();
        var d = await svc.DeliveriesAsync(User(1), Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(["DELIVERED", "FAILED"], d.Items.Select(i => i.StatusCode));
        Assert.Equal("FORBIDDEN", d.Items[1].FailureCode);
    }

    [Fact]
    public async Task A_pack_is_validated_saved_and_listed_with_its_agenda_and_meetings()
    {
        var (svc, _, audit) = Make();
        var req = new MeetingPackRequest("Monday", "weekly", new DateOnly(2026, 12, 14), null, [new AgendaItemRequest("Occupancy", "/performance", null)]);
        var list = await svc.CreatePackAsync(User(), req, CancellationToken.None);
        Assert.Contains("MEETING_PACK_CREATED", audit.Types);
        Assert.Equal("Occupancy", list.Items[0].Items[0].Title);
        Assert.Single(list.Items[0].Held);
        await Assert.ThrowsAsync<ApiException>(() => svc.CreatePackAsync(User(), req with { Items = [new AgendaItemRequest("x", "/not-allowed", null)] }, CancellationToken.None));
    }

    [Fact]
    public async Task A_meeting_cannot_be_recorded_before_it_is_held()
    {
        var (svc, store, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.RecordHeldAsync(User(), Guid.NewGuid(), new MeetingHeldRequest(Today.AddDays(1), null), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.RecordHeldAsync(User(), Guid.NewGuid(), new MeetingHeldRequest(null, null), CancellationToken.None));
        await svc.RecordHeldAsync(User(), Guid.NewGuid(), new MeetingHeldRequest(Today, "Agreed the plan"), CancellationToken.None);
        Assert.Contains("MEETING_HELD", audit.Types);
        store.Held = CollabResult.NotFound;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.RecordHeldAsync(User(), Guid.NewGuid(), new MeetingHeldRequest(Today, null), CancellationToken.None));
        Assert.Equal(404, ex.Status);
    }
}
