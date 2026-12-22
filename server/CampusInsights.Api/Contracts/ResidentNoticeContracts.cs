namespace CampusInsights.Api.Contracts;

public sealed record NoticePartData(string Code, string Label);
public sealed record NoticeTemplateData(string Code, string Label, string Opening, IReadOnlyList<NoticePartData> Parts);
public sealed record ResidentNoticeData(Guid Id, Guid PropertyId, string PropertyName, string Template, string AudienceKind, string? AudienceCode, string Title, string Body, bool FamilyCopy, string State,
    string By, DateTime CreatedAtUtc, int? SentCount, string? IncidentReference, bool CanDecide, bool CanWithdraw);
public sealed record ResidentNoticeList(IReadOnlyList<ResidentNoticeData> Items, IReadOnlyList<NoticeTemplateData> Templates, IReadOnlyList<IncidentPlace> Properties,
    IReadOnlyList<IncidentPlace> Incidents);
public sealed record ResidentNoticeRequest(Guid PropertyId, string? Template, string? AudienceKind, string? AudienceCode, IReadOnlyDictionary<string, string>? Parts, bool FamilyCopy, Guid? IncidentId);
public sealed record ResidentNoticeDecisionRequest(bool Approve);
