namespace CampusInsights.Api.Contracts;

public sealed record KnowledgeNoteData(Guid Id, string Title, string Question, string Answer, Guid? PropertyId, string? PropertyName, string? DutyCode, string? PlaybookCode, string SourceType, Guid? SourceId,
    Guid OwnerId, string OwnerName, DateOnly ReviewDate, bool ReviewDue, bool Retired, DateTime UpdatedAtUtc, bool CanChange);

public sealed record KnowledgeProperty(Guid Id, string Name);
public sealed record KnowledgeList(IReadOnlyList<KnowledgeNoteData> Notes, IReadOnlyList<KnowledgeProperty> Properties, bool CanWrite, bool CanWriteCompany);

/// <summary>No property means company-wide. Without a review date it is asked again in 180 days.</summary>
public sealed record KnowledgeSaveRequest(string? Title, string? Question, string? Answer, Guid? PropertyId, string? DutyCode, string? PlaybookCode, string? SourceType, Guid? SourceId, DateOnly? ReviewDate);

/// <summary>Kind is NOTE, CONVERSATION, DECISION or ANNOUNCEMENT.</summary>
public sealed record KnowledgeHit(string Kind, Guid Id, string Title, string Snippet, string Route, DateOnly Date);

public sealed record SeenBeforeCase(Guid Id, string Title, Guid PropertyId, string PropertyName, string? Outcome, string? Cause, string? OutcomeText, DateTime ClosedAtUtc);

public sealed record SavedCaseTemplate(Guid Id, string Label, string Title, IReadOnlyList<string> DutyCodes, string State, Guid CaseId, string ProposedByName, string? Reason, bool CanDecide);
public sealed record SaveCaseTemplateRequest(string? Label);
public sealed record DecideCaseTemplateRequest(bool Approve, string? Reason);
