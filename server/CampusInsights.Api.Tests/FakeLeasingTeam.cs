using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>A small invented desk, tour day, manager and marketing picture for the Campus Leasing team tools. Every write throws: a tool never makes one.</summary>
public sealed class FakeLeasingTeam : ILeasingDeskService, ILeasingTourDayService, ILeasingManagerService, ILeasingMarketingService, ILeasingManagerStore, ILeasingFunnelStore
{
    public static readonly Guid Property = FakeLeasingPages.Property;
    public static readonly Guid Lead = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    private static readonly Guid Other = Guid.Parse("e1000000-0000-0000-0000-000000000002");
    public static readonly DateOnly Today = new(2026, 3, 2);
    private static readonly DateTime Then = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    public static DeskInbox Inbox() => new(
    [
        new(Lead, Property, "Sample House", "Sam", Then, Then, ["INQUIRY"], "EMAIL", null, null, false, "Get back to them", new DateOnly(2026, 3, 1), null, null, false, 1, null),
        new(Other, Property, "Sample House", "Sam", Then, Then, ["TOUR"], "NONE", null, "Alex", false, null, null, null, null, true, null, null),
    ], [new(Lead, Other, "Sam", "Sam", "Sample House", "The same given name.", null)], [], [], 24, "");

    Task<DeskInbox> ILeasingDeskService.InboxAsync(UserRecord user, CancellationToken ct) => Task.FromResult(Inbox());
    Task<DeskLeadCard> ILeasingDeskService.CardAsync(UserRecord user, Guid leadId, CancellationToken ct) => Task.FromResult(new DeskLeadCard(Inbox().Leads[0], "s***@example.test", null,
        [new("Term", "Fall", false)], "You may email me about this.", ["EMAIL"], false, [new(Then, "INQUIRY", "Asked about a room", null, "Website")], 1, [new("EMAIL", "Email")], [], [], [], Today, Today.AddDays(60), ""));
    Task<DeskShareCard> ILeasingDeskService.ShareCardAsync(UserRecord user, Guid leadId, string? planCode, CancellationToken ct) => Task.FromResult(new DeskShareCard(Property, "Sample House", "B2", "Two bed",
        [new("B2", "Two bed")], 1000m, Today, "Rent per bed.", "Fall", "Beds open", 4, Today, "Recent", [], ""));
    Task<DeskActivity> ILeasingDeskService.ActivityAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new DeskActivity([], ""));
    Task<DeskQualityData> ILeasingDeskService.QualityAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new DeskQualityData([], 1, 0, 0, 30, ""));

    public static TourDay Day() => new(Today, "Mon 2 Mar", Today, [new(Today, "Mon 2 Mar", 0)], [], [], [new(Property, "Sample House", "14:00", "2:00 pm", 2, 1, null)],
    [
        new(Property, "Sample House", "Lobby", null, null, 1, null, false, [new("ROOM", "Model unit", "Two bedrooms.", true, null, null), new("AMENITY", "Gym", "Open daily.", false, null, null)], [], [], null,
            new TourDayCloseout(0, 0, 0, 0, 0, 0, 0, 0, null, null, null, true)),
    ], [], [], [], [], [], [], "Simulated.", "");

    Task<TourDay> ILeasingTourDayService.DayAsync(UserRecord user, DateOnly? date, CancellationToken ct) => Task.FromResult(Day());

    public static ManagerRecovery Recovery() => new(Today, [new(Property, "Sample House")], [], [], [], [], [],
    [
        new(Property, "APPLICATION_TO_LEASE", 50m), new(Property, "LEAD_TO_APPLICATION", 25m), new(Property, "LEAD_TO_TOUR", 40m), new(Property, "TOUR_TO_APPLICATION", 50m),
    ], [], [], "");

    Task<ManagerRecovery> ILeasingManagerService.RecoveryAsync(UserRecord user, CancellationToken ct) => Task.FromResult(Recovery());

    public static ManagerOperationsRows Operations() => new([new MgrPropertyRow { PropertyKey = 1, PropertyId = Property, Name = "Sample House" }], [],
        [new MgrWindowRow { PropertyKey = 1, Weekday = 1, Capacity = 2 }], [], [],
        [new MgrConcessionRow { PropertyKey = 1, Name = "Fall offer", AmountPerBed = 100m, BedCap = 10, BedsUsed = 2, MaxAmount = 150m, MaxCap = 20 }]);

    Task<ManagerOperationsRows> ILeasingManagerStore.OperationsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly from, DateOnly to, CancellationToken ct) => Task.FromResult(Operations());
    Task<ManagerRecoveryRows> ILeasingManagerStore.RecoveryAsync(long userKey, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();

    public static FunnelFactRows Facts() => new(
    [
        new(Property, "SH", "Sample House", Then, Then.AddHours(2), 0, false, true),
        new(Property, "SH", "Sample House", Then, null, 0, false, false),
    ], [], [], []);

    Task<FunnelFactRows> ILeasingFunnelStore.FactsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly today, CancellationToken ct) => Task.FromResult(Facts());

    private static MarketingCampaign Campaign(int n, decimal spent, int leads) => new(Guid.Parse($"e2000000-0000-0000-0000-00000000000{n}"), $"CAMP{n}", $"Campaign {n}", Property, "Sample House", "PAID", "Paid", null,
        Today.AddDays(-30), Today.AddDays(30), 2000m, spent, 1000m, "ON", null, 0, 0, leads, $"/leasing/landing/CAMP{n}", []);

    public static MarketingWorkspace Workspace() => new(Today, [new(Property, "Sample House")], [], [], [], [], [Campaign(1, 1000m, 4), Campaign(2, 600m, 6)], [], [], [], [], null, [], [], [], [], "Two a month.", [], "");

    Task<MarketingWorkspace> ILeasingMarketingService.WorkspaceAsync(UserRecord user, CancellationToken ct) => Task.FromResult(Workspace());

    Task<DeskLeadCard> ILeasingDeskService.OwnerAsync(UserRecord user, Guid leadId, DeskOwnerRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskLeadCard> ILeasingDeskService.MatchAsync(UserRecord user, Guid leadId, DeskMatchRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskLeadCard> ILeasingDeskService.InteractionAsync(UserRecord user, Guid leadId, DeskInteractionRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskLeadCard> ILeasingDeskService.NextStepAsync(UserRecord user, Guid leadId, DeskNextStepRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task ILeasingDeskService.LostAsync(UserRecord user, Guid leadId, LeadLostRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskLeadCard> ILeasingDeskService.StepDoneAsync(UserRecord user, Guid leadId, DeskStepDoneRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskLeadCard> ILeasingDeskService.ShareAsync(UserRecord user, Guid leadId, DeskShareRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskTourBoard> ILeasingDeskService.ToursAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskTourBoard> ILeasingDeskService.BookTourAsync(UserRecord user, Guid leadId, DeskBookTourRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskTourBoard> ILeasingDeskService.ChangeTourAsync(UserRecord user, Guid bookingId, DeskTourChangeRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskEscalationList> ILeasingDeskService.EscalationsAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<DeskEscalationList> ILeasingDeskService.HandleAsync(UserRecord user, Guid escalationId, DeskHandleRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.CheckInAsync(UserRecord user, Guid bookingId, TourCheckInRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.WalkInAsync(UserRecord user, TourWalkInRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.HostAsync(UserRecord user, Guid bookingId, TourHostRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.OutcomeAsync(UserRecord user, Guid bookingId, TourOutcomeRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.CredentialAsync(UserRecord user, Guid bookingId, TourCredentialRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.ReadinessAsync(UserRecord user, TourReadinessRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.MessageAsync(UserRecord user, Guid bookingId, TourMessageRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.MoveAsync(UserRecord user, Guid bookingId, TourMoveRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.ExceptionAsync(UserRecord user, Guid bookingId, TourExceptionRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.CloseExceptionAsync(UserRecord user, Guid exceptionId, TourExceptionCloseRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourDay> ILeasingTourDayService.CloseDayAsync(UserRecord user, TourCloseoutRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<SelfGuidedData> ILeasingTourDayService.SelfGuidedAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerMeasures> ILeasingManagerService.MeasuresAsync(UserRecord user, Guid? propertyId, int? extraPlaces, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.ReviewFindingAsync(UserRecord user, Guid findingId, LeasingFindingReviewRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.AddPlanAsync(UserRecord user, LeasingPlanRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.MilestoneAsync(UserRecord user, Guid planId, Guid milestoneId, bool done, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.CheckAsync(UserRecord user, Guid planId, string? note, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.CloseAsync(UserRecord user, Guid planId, string? status, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.DraftBriefAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ManagerRecovery> ILeasingManagerService.ApproveBriefAsync(UserRecord user, Guid briefId, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.AddContentAsync(UserRecord user, LeasingContentRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.ContentStepAsync(UserRecord user, Guid versionId, string step, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.AddCampaignAsync(UserRecord user, LeasingCampaignRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.MapSourceAsync(UserRecord user, LeasingSourceMapRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.AddLandingAsync(UserRecord user, Guid campaignId, LeasingLandingRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.LandingStepAsync(UserRecord user, Guid pageId, string step, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.AddExperimentAsync(UserRecord user, Guid campaignId, LeasingExperimentRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.ExperimentStepAsync(UserRecord user, Guid experimentId, string step, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.ReplyAsync(UserRecord user, Guid feedbackId, string? reply, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.SendAsync(UserRecord user, Guid campaignId, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.DraftPackAsync(UserRecord user, LeasingPackRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<MarketingWorkspace> ILeasingMarketingService.PackStepAsync(UserRecord user, Guid packId, string step, CancellationToken ct) => throw new NotSupportedException();
    Task<PublicLandingPage> ILeasingMarketingService.LandingAsync(string code, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> ILeasingManagerStore.ReviewFindingAsync(long userKey, long findingKey, string state, long? ownerKey, string? reason, DateOnly? deferUntil, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<Guid?> ILeasingManagerStore.AddPlanAsync(long userKey, NewRecoveryPlan plan, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> ILeasingManagerStore.SetMilestoneAsync(long userKey, Guid planId, Guid milestoneId, bool done, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> ILeasingManagerStore.AddCheckAsync(long userKey, Guid planId, DateOnly today, decimal? value, string? note, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> ILeasingManagerStore.ClosePlanAsync(long userKey, Guid planId, string status, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<Guid> ILeasingManagerStore.AddBriefAsync(long userKey, DateOnly weekStart, string content, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> ILeasingManagerStore.ApproveBriefAsync(long userKey, Guid briefId, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<FunnelWorkRows> ILeasingFunnelStore.WorkAsync(long userKey, DateTime nowUtc, DateOnly today, int limit, CancellationToken ct) => throw new NotSupportedException();
    Task<FunnelChange> ILeasingFunnelStore.MarkContactedAsync(long userKey, Guid leadId, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    Task<FunnelChange> ILeasingFunnelStore.RecordOutcomeAsync(long userKey, Guid bookingId, string outcome, DateTime nowUtc, DateOnly today, CancellationToken ct) => throw new NotSupportedException();
    Task<FunnelChange> ILeasingFunnelStore.MarkQuestionAnsweredAsync(long userKey, Guid questionId, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
}
