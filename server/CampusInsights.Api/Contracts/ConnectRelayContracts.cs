namespace CampusInsights.Api.Contracts;

/// <summary>An approved link shown to a resident or family member. Host is the site name, so a person sees where it goes before opening it. Nothing says who added or approved it.</summary>
public sealed record ConnectLinkShownData(Guid Id, string Kind, string KindTitle, string Title, string Url, string Host, string Source);

/// <summary>
/// An emergency notice relayed from the designated system. Source says where it came from; IssuedAtUtc is the source's own time and RelayedAtUtc when it reached this product. Freshness is CURRENT
/// or EARLIER and FreshnessLabel says it plainly. It is never a service notice and Campus Insights does not word it.
/// </summary>
public sealed record ConnectNoticeShownData(
    Guid Id, string Category, string CategoryTitle, string Note, string SourceCode, string Source, DateTime IssuedAtUtc, DateTime RelayedAtUtc, DateTime? EndsAtUtc, string Freshness, string FreshnessLabel);

/// <summary>What Campus Living and Campus Family show from Campus Connect for the person's own property (CON5). Empty lists mean nothing is shared, never an error.</summary>
public sealed record ConnectRelayShownData(DateTime AsOfUtc, string? PropertyName, IReadOnlyList<ConnectNoticeShownData> Notices, IReadOnlyList<ConnectLinkShownData> Links, string LinksNote, string NoticesNote);

public sealed record ConnectLinkStaffData(
    Guid Id, string Kind, string KindTitle, string Title, string Url, string Host, string Status, string StatusTitle, DateOnly AddedOn, DateOnly? ApprovedOn, bool CanApprove, string? ApproveBlockedReason);

public sealed record ConnectNoticeStaffData(
    Guid Id, string Category, string CategoryTitle, string Note, string SourceCode, string Source, DateTime IssuedAtUtc, DateTime RelayedAtUtc, DateTime? EndsAtUtc, string Status, bool Shown, string Freshness, string FreshnessLabel);

/// <summary>One agreement as Campus staff see its links and relayed notices. CanLink and CanRelay are false (with a reason) when access is not in force or the agreement does not permit that product.</summary>
public sealed record ConnectRelayAgreementData(
    Guid AgreementId, string OrganizationName, string AgreementCode, string PropertyName, string State, string StateLabel, bool CanLink, string? LinkReason, bool CanRelay, string? RelayReason,
    IReadOnlyList<ConnectLinkStaffData> Links, IReadOnlyList<ConnectNoticeStaffData> Notices);

public sealed record ConnectRelayStaffData(DateTime AsOfUtc, IReadOnlyList<ConnectRelayAgreementData> Agreements, string Note);

/// <summary>Kind is RESOURCE or CALENDAR. The address must be a plain https address of a named site.</summary>
public sealed record CreateConnectLinkRequest(Guid? AgreementId, string? Kind, string? Title, string? Url);

/// <summary>Category is CLOSURE, WEATHER, SAFETY or OUTAGE; Source is UNIVERSITY_ALERT, CITY_ALERT or PROPERTY_OPS. IssuedAtUtc is the source's own issue time; EndsAtUtc is optional.</summary>
public sealed record RelayConnectNoticeRequest(Guid? AgreementId, string? Category, string? Source, string? Note, DateTime? IssuedAtUtc, DateTime? EndsAtUtc);
