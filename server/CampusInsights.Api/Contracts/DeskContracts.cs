namespace CampusInsights.Api.Contracts;

// The front desk's workspace (LVP4). A resident appears as a preferred name and a unit; no lease term, balance, repair description or message is here.
public sealed record DeskChoiceData(string Code, string Label);
public sealed record DeskQueueData(string Kind, string Title, string Detail, string Priority, string Owner);
public sealed record DeskPackageData(Guid Id, string Resident, string Unit, string Carrier, string? Shelf, DateOnly Received, int DaysHeld, Guid? IssueId, string? Issue);
public sealed record DeskGuestData(string Guest, DateOnly Visit, int Nights, bool Arrived);
public sealed record DeskCategoryData(string Code, string Label, string Answer, string RouteTo, bool Sensitive);
public sealed record DeskQuestionData(Guid Id, string Category, string RouteTo, string? Summary, string? Resident, bool Closed, DateTime AtUtc);
public sealed record DeskNoticeData(Guid Id, string Category, string Title, string Body, DateOnly Posted, bool Flagged);
public sealed record DeskFlagData(string Kind, string Note, DateTime AtUtc);
public sealed record DeskBookingData(Guid Id, string Amenity, string Time, int Capacity, string Resident, bool Arrived, bool Released, string? Rules, int StartMinute = 0, int EndMinute = 0);
public sealed record DeskRouteData(string Kind, string Title, string Contact, string Scope, string Steps, bool OpenNow);
public sealed record DeskCallbackData(Guid Id, string Resident, string Unit, string Topic, string Method, string Urgency, string Window, string State, string Owner, DateTime AtUtc);
public sealed record DeskHandoffData(Guid Id, string Priority, string Text, string From, string? AcknowledgedBy, bool CanAcknowledge, DateTime AtUtc);
public sealed record DeskCountData(string Label, string Count);
public sealed record DeskSummaryData(IReadOnlyList<DeskCountData> Questions, int? MedianFirstResponseMinutes, int UnacknowledgedHandoffs, int PackageIssues, string Note);

public sealed record DeskWorkspaceData(string PropertyName, string StaffName, IReadOnlyList<DeskQueueData> Queue, IReadOnlyList<DeskPackageData> Packages, IReadOnlyList<DeskGuestData> Guests,
    IReadOnlyList<string> GuestGuidance, IReadOnlyList<DeskCategoryData> Categories, IReadOnlyList<DeskQuestionData> Questions, IReadOnlyList<DeskNoticeData> Notices, IReadOnlyList<DeskFlagData> Flags,
    IReadOnlyList<DeskBookingData> Bookings, IReadOnlyList<DeskRouteData> Directory, IReadOnlyList<DeskCallbackData> Callbacks, IReadOnlyList<DeskHandoffData> Handoffs, DeskSummaryData Summary,
    IReadOnlyList<DeskChoiceData> Carriers, IReadOnlyList<DeskChoiceData> Methods, IReadOnlyList<DeskChoiceData> Urgencies, IReadOnlyList<DeskChoiceData> Windows, IReadOnlyList<DeskChoiceData> Outcomes,
    IReadOnlyList<DeskChoiceData> Priorities, IReadOnlyList<DeskChoiceData> FlagKinds, string Note);

public sealed record DeskRequestData(Guid Id, string Category, string Status, DateOnly Reported, string Contact);
/// <summary><c>Ref</c> is the resident's public id, used only to record a parcel, a callback or a question.</summary>
public sealed record DeskResidentData(Guid Ref, string Name, string Unit, string State, IReadOnlyList<DeskRequestData> Requests);
public sealed record DeskLookupData(IReadOnlyList<DeskResidentData> Residents, string Note);

public sealed record DeskLookupRequest(string? Term);
public sealed record AddDeskPackageRequest(Guid ResidentRef, string? Carrier, string? LabelReference, string? Shelf);
public sealed record ReleaseDeskPackageRequest(string? PickupCode);
public sealed record ResolveDeskPackageIssueRequest(string? Reply);
public sealed record CheckDeskGuestRequest(string? PassCode);
public sealed record AddDeskQuestionRequest(string? Category, string? Summary, Guid? ResidentRef);
public sealed record AddDeskRequestCommentRequest(string? Text, string? Contact);
public sealed record AddDeskNoticeFlagRequest(string? Kind, Guid? NoticeId, string? Note);
public sealed record AddDeskCallbackRequest(Guid ResidentRef, string? Topic, string? Method, string? Urgency, string? Window);
public sealed record DeskCallbackOutcomeRequest(string? Outcome);
public sealed record AddDeskHandoffRequest(string? Priority, string? Text);
