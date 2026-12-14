namespace CampusInsights.Api.Contracts;

/// <summary>
/// The staff side of Campus Living (CL7). Residents appear only as account and unit codes, never by name. Ids are public ids; a property is named by its public id, and an audience by
/// a business code.
/// </summary>
public sealed record CommsLineData(string? PropertyName, string? StageCode, int Issued, int Open, int Overdue, int Disputed, int AcknowledgementsIssued, int Acknowledged,
    decimal? AcknowledgementRatePercent, int Answered, decimal? AnswerDays);

public sealed record CommsStatusData(string Status, int Count);

public sealed record CommsOpenItemData(Guid TouchpointId, Guid PropertyId, string PropertyName, string AccountCode, string UnitCode, string TemplateCode, string Kind, string Category,
    string Status, string Title, DateOnly IssuedOn, DateOnly? DueOn, int DaysOpen, int? DaysOverdue, bool CanWithdraw);

public sealed record CommsTemplateData(string Code, string Kind, string Category, string Title, IReadOnlyList<string> Phases, int? DueDays, bool TakesDate, string Body);

public sealed record CommsBroadcastData(Guid BroadcastId, Guid PropertyId, string PropertyName, string TemplateCode, string TemplateTitle, string AudienceKind, string? AudienceCode,
    int AudienceSize, string Status, string RequestedByName, DateTime RequestedAtUtc, DateOnly? OnDate, int? SentCount, bool CanDecide);

/// <summary>The Resident communications page. <see cref="Basis"/> says how the figures are worked out, in one sentence.</summary>
public sealed record ResidentCommsData(
    CommsLineData Total, IReadOnlyList<CommsLineData> ByProperty, IReadOnlyList<CommsLineData> ByPhase, IReadOnlyList<CommsStatusData> Statuses,
    IReadOnlyList<CommsOpenItemData> OldestOpen, IReadOnlyList<CommsBroadcastData> Broadcasts, IReadOnlyList<CommsTemplateData> Templates,
    int ApprovalThreshold, bool CanSend, string Basis);

/// <summary>One staff send. <see cref="AudienceCode"/> is an account code, a unit code, a building code or a lease phase; <see cref="OnDate"/> only for a notice that takes a day.</summary>
public sealed record CommsSendRequest(string? TemplateCode, Guid PropertyId, string? AudienceKind, string? AudienceCode, DateOnly? OnDate);

/// <summary>
/// What a send would do (or did). <see cref="Status"/> is SENT, PENDING (waits for a second person) or, for a preview, WOULD_SEND or WOULD_WAIT. <see cref="NotInPhase"/> residents were
/// left out because the template does not apply to their lease phase.
/// </summary>
public sealed record CommsSendResult(string Status, int Audience, int NotInPhase, bool NeedsApproval, int ApprovalThreshold, Guid? BroadcastId, int Sent);

public sealed record CommsDecisionRequest(string? Decision);
