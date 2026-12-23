using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The leasing pages the TA4 tools read, at the service level: one property, one plan and empty own pages. Anything a tool must not call is not supported.</summary>
public sealed class FakeLeasingPages : ILeasingPublicService, ILeasingProspectService, ILeasingApplicationService, ILeasingPartyService, ILeasingSupportService
{
    public static readonly Guid Property = Guid.Parse("e0000000-0000-0000-0000-000000000001");
    private static readonly DateOnly Reviewed = new(2026, 2, 1);

    public static LeasingPropertyDetail Detail() => new(Property, "Sample House", "North", "Sample University", "Sample", "Apartment", "Near campus", "A sample.", null, 2020, [],
        [new LeasingFloorPlanData("2x2", "Two bed", 2, 2m, 2, "PRIVATE", [10, 12])], "",
        new LeasingAvailability("Fall 2026", Reviewed, "HIGH", "Recently checked", "OPEN", "Open", [new LeasingPlanAvailability("2x2", "OPEN", "Open", 4, 1000m, Reviewed)], "Per bed a month", "ASK"),
        Reviewed,
        [
            new LeasingFactData("FEE", "Fees", "APPLICATION", "Application fee", "Once", 150m, "ONCE", Reviewed),
            new LeasingFactData("FEE", "Fees", "PARKING_PERMIT", "Parking permit", "Monthly", 50m, "MONTHLY", Reviewed),
            new LeasingFactData("DEPOSIT", "Deposit", "DEPOSIT", "Security deposit", "Held", 300m, "ONCE", Reviewed),
        ],
        [new LeasingNearbyData("CAMPUS", "Main gate", 8, 4, "Estimate", Reviewed)], []);

    public Task<LeasingPublicList> ListAsync(CancellationToken ct) => Task.FromResult(new LeasingPublicList(
        [new PublicPropertySummary(Property, "Sample House", "North", "Sample University", "Sample", "Apartment", "Near campus", null, 2020, [], [2], "OPEN", 1000m, ["PRIVATE"], [10, 12], ["Furnished"])], [], ["Fall 2026"], ""));
    public Task<LeasingPropertyDetail> DetailAsync(Guid propertyId, CancellationToken ct) => Task.FromResult(Detail());
    public Task<TourOffer> TourSlotsAsync(Guid propertyId, CancellationToken ct) => Task.FromResult(new TourOffer(Property, "Sample House", [new TourSlotData(new DateOnly(2026, 3, 4), "Wed 4 Mar", "14:00", "2:00 pm", 2)], 30, "", ""));

    Task<ProspectData> ILeasingProspectService.GetAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new ProspectData("Sam", "s***@example.test", false, null, "Not verified yet", null, "", "1",
        [], [], 5, null, null, false, null, "", new ProspectPreferencesData(false, null, null, "")));
    public Task<ProspectTourList> ToursAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new ProspectTourList(false, [], ""));

    Task<ApplicantWorkspace> ILeasingApplicationService.GetAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new ApplicantWorkspace(false, "", null, null, null, false, null, null, null, null, false,
        null, true, "There is no application to show.", null, [], [], [], [], false, null, [], [], "", "1", new ApplicationOptionsData([], [], [], [], [], [], []), ""));
    Task<PartyWorkspace> ILeasingPartyService.GetAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new PartyWorkspace(false, "", null, null, null, null, false, null, null, null, null, true,
        "There is no application to show.", null, false, [], [], [], [], false, [], "", "1", new ApplicationOptionsData([], [], [], [], [], [], []), ""));

    public Task<ProspectShareList> SharesAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new ProspectShareList([], [], [], [], 3, 14, 60, ""));
    public Task<SupporterHomeData> HomeAsync(UserRecord user, CancellationToken ct) => Task.FromResult(new SupporterHomeData([], [], new SupporterPreferencesData([], "EMAIL", []), [],
        new SupportChoicesData([], [], [], [], [], 500), ""));
    public Task<SupportPropertyData> PropertyAsync(Guid propertyId, CancellationToken ct) => Task.FromResult(new SupportPropertyData(Property, "Sample House", [], Detail().Facts, null, ""));

    LeadChallengeData ILeasingPublicService.Challenge() => throw new NotSupportedException();
    Task<LeasingLeadReceipt> ILeasingPublicService.SubmitLeadAsync(CreateLeasingLeadRequest request, CancellationToken ct) => throw new NotSupportedException();
    LeasingAnswerList ILeasingPublicService.Answers() => throw new NotSupportedException();
    Task<LeasingQuestionReceipt> ILeasingPublicService.SubmitQuestionAsync(CreateLeasingQuestionRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourBookingData> ILeasingPublicService.BookTourAsync(CreateTourRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourBookingData> ILeasingPublicService.FindTourAsync(Guid reference, TourEmailRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourBookingData> ILeasingPublicService.RescheduleTourAsync(Guid reference, RescheduleTourRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<TourBookingData> ILeasingPublicService.CancelTourAsync(Guid reference, TourEmailRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<IReadOnlyList<TourBookingData>> ILeasingPublicService.ToursForVerifiedEmailAsync(string email, CancellationToken ct) => throw new NotSupportedException();
    Task<VerificationStarted> ILeasingProspectService.StartVerificationAsync(UserRecord user, StartVerificationRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.ConfirmVerificationAsync(UserRecord user, ConfirmVerificationRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.SaveContactAsync(UserRecord user, ContactChoicesRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.SavePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.RemovePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.ApplyAsync(UserRecord user, ApplyRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.ReportAsync(UserRecord user, Guid handoffId, SimulatedReportRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.NotePlaceAsync(UserRecord user, Guid propertyId, SavedNoteRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.SavePreferencesAsync(UserRecord user, ProspectPreferencesRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectData> ILeasingProspectService.ForgetAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.SaveDetailsAsync(UserRecord user, ApplicationDetailsRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.StartIdentityAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.SubmitAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.ReportStatusAsync(UserRecord user, ApplicationStatusRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.AskAsync(UserRecord user, ApplicationQuestionRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<CreatedPartyInvitation> ILeasingApplicationService.InviteAsync(UserRecord user, PartyInviteRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.RemovePartyAsync(UserRecord user, Guid partyId, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.PayAsync(UserRecord user, string feeCode, CancellationToken ct) => throw new NotSupportedException();
    Task<ApplicantWorkspace> ILeasingApplicationService.SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyInvitationPreview> ILeasingPartyService.PreviewAsync(string token, CancellationToken ct) => throw new NotSupportedException();
    Task<AcceptPartyInvitationResult> ILeasingPartyService.AcceptAsync(string token, AcceptPartyInvitationRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.StartIdentityAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.SaveDetailsAsync(UserRecord user, PartyDetailsRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<PartyWorkspace> ILeasingPartyService.SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectShareList> ILeasingSupportService.CreateShareAsync(UserRecord user, CreateShareRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectShareList> ILeasingSupportService.NotesAsync(UserRecord user, Guid shareId, ShareNotesRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectShareList> ILeasingSupportService.RevokeAsync(UserRecord user, Guid shareId, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectShareList> ILeasingSupportService.RevokeAllAsync(UserRecord user, CancellationToken ct) => throw new NotSupportedException();
    Task<ProspectShareList> ILeasingSupportService.ConfirmFamilyAsync(UserRecord user, Guid shareId, FamilyConfirmRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<SupporterHomeData> ILeasingSupportService.PartyAsync(UserRecord user, Guid shareId, SupporterPartyRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<SupporterHomeData> ILeasingSupportService.CallbackAsync(UserRecord user, CallbackRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<SupporterHomeData> ILeasingSupportService.PreferencesAsync(UserRecord user, SupporterPreferencesRequest request, CancellationToken ct) => throw new NotSupportedException();
    Task<CostEstimateData> ILeasingSupportService.CostsAsync(Guid propertyId, string? planCode, int? months, bool parking, bool pet, CancellationToken ct) => throw new NotSupportedException();
}
