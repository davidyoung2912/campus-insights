namespace CampusInsights.Api.Contracts;

/// <summary>A fixed reason (code and plain title).</summary>
public sealed record CrewReviewReasonData(string Code, string Title);

/// <summary>
/// One job in the property's review queue. JobId and PropertyId are public ids. State is AWAITING, WITH_VENDOR or CLOSED. The picture codes are sample pictures (never files). Hours are the labour
/// hours the vendor recorded; nothing here is a price. The vendor company is a synthetic name; no worker or resident is named.
/// </summary>
public sealed record CrewReviewItemData(
    Guid JobId, string WorkOrderCode, Guid PropertyId, string PropertyName, string? UnitCode, string CategoryTitle, string Summary, string CompanyName,
    string State, string StateLabel, DateTime? CompletedAtUtc, int DaysWaiting, bool Late,
    int ChecklistDone, int ChecklistTotal, decimal LabourHours, int MaterialLines, IReadOnlyList<string> Pictures,
    int ReworkRounds, string? LastDecision, string? LastReasonCode, string? LastReasonTitle, DateTime? LastReviewedAtUtc,
    bool CanDecide, string? DecideBlock);

/// <summary>The review queue for the people the caller can see: finished jobs waiting, jobs sent back, and the latest decisions.</summary>
public sealed record CrewReviewQueueData(
    IReadOnlyList<CrewReviewItemData> Awaiting, IReadOnlyList<CrewReviewItemData> WithVendor, IReadOnlyList<CrewReviewItemData> Decided,
    bool CanWork, IReadOnlyList<CrewReviewReasonData> ReworkReasons, IReadOnlyList<CrewReviewReasonData> RejectReasons, int MaxReworkRounds, int LateAfterDays, string Note);

/// <summary>Decision is ACCEPTED, REWORK or REJECTED. ReasonCode is one of that decision's fixed reasons (none for an acceptance).</summary>
public sealed record CrewReviewDecisionRequest(string? Decision, string? ReasonCode);
