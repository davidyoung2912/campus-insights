namespace CampusInsights.Api.Contracts;

public sealed record HandoverSummary(Guid Id, Guid PropertyId, string PropertyName, string? DutyCode, Guid FromId, string FromName, Guid ToId, string ToName, string Status, string? Note, string? Reason,
    DateTime CreatedAtUtc, DateTime? AnsweredAtUtc, bool CanAnswer, bool CanWithdraw);

/// <summary>One thing in a pack. Kind is DUTY, EXCEPTION, CASE, ACTION, CHANNEL or ANSWER. Actions are listed and do not move.</summary>
public sealed record HandoverItem(string Kind, Guid? Id, string Label, string? Route, bool Moves);

public sealed record HandoverDetail(HandoverSummary Pack, IReadOnlyList<HandoverItem> Items, int MovedDuties, int MovedExceptions, int MovedCases, int MovedChannels, int MovedAnswers);

public sealed record HandoverPerson(Guid Id, string Name);
public sealed record HandoverProperty(Guid Id, string Name, IReadOnlyList<HandoverPerson> People);
public sealed record HandoverOptions(Guid MeId, bool CanOfferForOthers, IReadOnlyList<HandoverProperty> Properties);

public sealed record HandoverCreateRequest(Guid PropertyId, string? DutyCode, Guid ToUserId, Guid? FromUserId, string? Note);
public sealed record HandoverAnswerRequest(bool Accept, string? Reason);
