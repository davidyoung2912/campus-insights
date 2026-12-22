namespace CampusInsights.Api.Contracts;

public sealed record CasePerson(Guid UserId, string DisplayName);
public sealed record CaseSummary(Guid CaseId, string Title, Guid PropertyId, string PropertyName, string Stage, string LeadName, string? Stands, string? TurnName, DateOnly? NextDate,
    bool Lead, bool OfferedToMe, int OpenBlockers, DateTime OpenedAtUtc, DateTime? ClosedAtUtc);
public sealed record CaseLinkData(string SubjectType, Guid SubjectId, string Title, string? Status, string Route);
public sealed record CaseParticipantData(Guid UserId, string DisplayName, string DutyCode, string DutyLabel);
/// <summary>One line of the timeline. Kind is what the line is about, so the list can be filtered.</summary>
public sealed record CaseTimelineEntry(string Kind, string Text, string ByName, DateTime AtUtc);
public sealed record CaseDetail(Guid CaseId, string Title, Guid PropertyId, string PropertyName, string Stage, Guid LeadId, string LeadName, bool Lead, string? OfferedName, bool OfferedToMe,
    string? Stands, Guid? TurnUserId, string? TurnName, DateOnly? NextDate, string? Cause, bool CauseUnknown, string? Outcome, string? OutcomeText,
    decimal? StakeAmount, string? StakeBasis, string CurrencyCode, DateTime OpenedAtUtc, DateTime? ClosedAtUtc, bool CanEdit,
    IReadOnlyList<CaseLinkData> Links, int HiddenLinks, IReadOnlyList<CaseParticipantData> Participants, IReadOnlyList<CaseTimelineEntry> Timeline, IReadOnlyList<CasePerson> People);

public sealed record CaseTemplateData(string Code, string Label, string Title, IReadOnlyList<string> Duties);
public sealed record CaseProperty(Guid PropertyId, string Name);
public sealed record CaseDuty(string Code, string Label);
public sealed record CaseOptions(IReadOnlyList<CaseProperty> Properties, IReadOnlyList<CaseTemplateData> Templates, IReadOnlyList<CaseDuty> Duties);

public sealed record CaseCreateRequest(string? Title, Guid? PropertyId, string? TemplateCode, string? SourceType, Guid? SourceId, IReadOnlyList<string>? DutyCodes);
public sealed record CaseUpdateRequest(string? Title, string? Stands, Guid? TurnUserId, DateOnly? NextDate, decimal? StakeAmount, string? StakeBasis);
public sealed record CaseStageRequest(string? Stage, string? Cause, bool CauseUnknown, string? Outcome, string? OutcomeText);
public sealed record CaseLeadRequest(Guid UserId);
public sealed record CaseReturnRequest(string? Reason);
public sealed record CaseLinkRequest(string? SubjectType, Guid SubjectId);
public sealed record CaseParticipantRequest(Guid UserId, string? DutyCode);

public sealed record BlockerData(Guid BlockerId, string ItemType, Guid ItemId, string ItemTitle, string Kind, Guid? OnId, string? OnTitle, string? OnName, string? Note, string ByName,
    DateTime CreatedAtUtc, int Depth, bool First, bool CanClear);
public sealed record BlockerList(IReadOnlyList<BlockerData> Blockers, bool CanAdd, IReadOnlyList<CasePerson> People, IReadOnlyList<BlockerAction> Actions);
public sealed record BlockerAction(Guid ActionId, string Title);
public sealed record BlockerAddRequest(string? ItemType, Guid ItemId, string? Kind, Guid? OnActionId, Guid? OnUserId, string? Note);

public sealed record FigureTargetData(string DisplayName, bool Me);
public sealed record FigureQuestionData(Guid QuestionId, string AnchorKind, string AnchorCode, string RowRef, Guid? AcademicYearId, string? TermType, string Text, string AskedByName,
    DateTime AskedAtUtc, DateOnly RespondBy, IReadOnlyList<FigureTargetData> AskedOf, string? Answer, string? AnsweredByName, DateTime? AnsweredAtUtc, bool CanAnswer);
public sealed record FigureQuestions(IReadOnlyList<FigureQuestionData> Questions, IReadOnlyList<CasePerson> People, IReadOnlyList<CaseDuty> Duties);
public sealed record FigureAskRequest(Guid PropertyId, string? AnchorKind, string? AnchorCode, string? RowRef, Guid? AcademicYearId, string? TermType, string? Text,
    IReadOnlyList<Guid>? UserIds, string? DutyCode, DateOnly? RespondBy);
public sealed record FigureAnswerRequest(string? Text);
