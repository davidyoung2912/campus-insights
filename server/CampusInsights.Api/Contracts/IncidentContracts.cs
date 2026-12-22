namespace CampusInsights.Api.Contracts;

public sealed record IncidentCode(string Code, string Label);
public sealed record IncidentPlace(Guid Id, string Name);
public sealed record IncidentSummary(Guid Id, string Reference, string Title, string Type, string Severity, string State, IReadOnlyList<string> Properties, DateTime DeclaredAtUtc, bool ReportLate,
    bool CheckWaiting);
public sealed record IncidentList(IReadOnlyList<IncidentSummary> Items, bool CanDeclare, IReadOnlyList<IncidentPlace> Properties, IReadOnlyList<IncidentCode> Types,
    IReadOnlyList<IncidentCode> Severities);

public sealed record IncidentRoleView(string Code, string Label, string Holder, string? OfferedTo, bool CanOffer, bool CanAccept);
public sealed record IncidentTaskView(Guid Id, string Phase, string Role, string Title, DateOnly? Due, bool Done, string? DoneBy);
public sealed record IncidentLogView(string Kind, string Text, string? By, DateTime AtUtc);
public sealed record IncidentReportView(int Number, string Happening, string Doing, string Next, string By, DateTime AtUtc);
/// <summary>INC-05: who has said they are reachable and safe. Names are listed only for the lead and incident managers.</summary>
public sealed record IncidentCheckView(int Asked, int Answered, bool MineWaiting, IReadOnlyList<string> Waiting);
public sealed record IncidentStatusView(string? Text, string? State, bool CanWrite, bool CanApprove);
public sealed record IncidentReviewView(string WentWell, string ToChange, string? Playbook, string By, DateTime AtUtc);
public sealed record IncidentPerson(Guid Id, string Name);

public sealed record IncidentDetail(IncidentSummary Summary, IReadOnlyList<IncidentRoleView> Roles, IReadOnlyList<IncidentTaskView> Tasks, IReadOnlyList<IncidentLogView> Log,
    IReadOnlyList<IncidentReportView> Reports, DateTime? ReportDueAtUtc, IncidentCheckView Check, IncidentStatusView Status, IncidentReviewView? Review,
    IReadOnlyList<IncidentPerson> People, bool CanWrite, bool CanReport, bool CanManage);

/// <summary>INC-06: the line shown where work is affected.</summary>
public sealed record IncidentStatusLine(Guid Id, string Reference, string Property, string Severity, string Text);
public sealed record IncidentStatusList(IReadOnlyList<IncidentStatusLine> Items);

public sealed record IncidentDeclareRequest(string? Type, string? Severity, string? Title, IReadOnlyList<Guid>? PropertyIds);
public sealed record IncidentTextRequest(string? Text);
public sealed record IncidentTaskRequest(string? Role, string? Title);
public sealed record IncidentTickRequest(bool Done);
public sealed record IncidentReportRequest(string? Happening, string? Doing, string? Next);
public sealed record IncidentOfferRequest(Guid UserId);
public sealed record IncidentSeverityRequest(string? Severity);
public sealed record IncidentReviewRequest(string? WentWell, string? ToChange, string? Playbook, IReadOnlyList<string>? FollowUps);
