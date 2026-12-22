namespace CampusInsights.Api.Contracts;

public sealed record AnnouncementSummary(Guid Id, string Audience, string Scope, string ScopeName, string Title, DateOnly EffectiveDate, DateOnly ExpiryDate, string State,
    string ByName, bool NeedsConfirm, bool MustConfirm, bool Confirmed, bool CanDecide, bool Mine);
public sealed record AnnouncementPlace(Guid Id, string Name);
public sealed record AnnouncementOption(string Code, string Label);
public sealed record AnnouncementList(IReadOnlyList<AnnouncementSummary> Items, bool CanCompose, bool CanCompanyWide,
    IReadOnlyList<AnnouncementPlace> Properties, IReadOnlyList<AnnouncementPlace> Regions, IReadOnlyList<AnnouncementOption> Duties, IReadOnlyList<AnnouncementOption> Sources);

/// <summary>Coverage by property, never by person (BRD-02).</summary>
public sealed record AnnouncementCoverage(string PlaceName, int Asked, int Confirmed, int Percent);
public sealed record AnnouncementQuestionData(Guid Id, string Text, DateTime AskedAtUtc, string? Answer, string? AnsweredByName, bool Mine, bool CanAnswer);
public sealed record AnnouncementDetail(AnnouncementSummary Announcement, string Body, string? SourceType, string? SourceText, bool PostToSlack, string? DutyLabel,
    bool CanAsk, bool CanRemind, bool CanWithdraw, IReadOnlyList<AnnouncementCoverage> Coverage, IReadOnlyList<AnnouncementQuestionData> Questions);

public sealed record AnnouncementRequest(string? Audience, string? Scope, Guid? PropertyId, Guid? RegionId, string? DutyCode, string? Title, string? Body,
    DateOnly? EffectiveDate, DateOnly? ExpiryDate, bool NeedsConfirm, bool PostToSlack, string? SourceType, string? SourceText);
public sealed record AnnouncementDecisionRequest(bool Approve);
public sealed record AnnouncementQuestionRequest(string? Text);
public sealed record AnnouncementAnswerRequest(string? Text);
