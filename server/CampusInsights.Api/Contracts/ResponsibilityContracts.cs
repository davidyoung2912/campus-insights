namespace CampusInsights.Api.Contracts;

// Responsibility and exception owners (collaboration C0). Public GUIDs, codes and names only.

public sealed record DutyInfo(string DutyCode, string Label);
public sealed record DutyScope(string ScopeTypeCode, Guid ScopeId, string Name, bool CanManage);
public sealed record DutyAssignment(string DutyCode, string ScopeTypeCode, Guid ScopeId, Guid PrimaryUserId, string PrimaryName, Guid? BackupUserId, string? BackupName);
public sealed record DutyGapItem(Guid PropertyId, string PropertyName, string DutyCode, bool NoPrimary);
public sealed record ResponsibilityOverview(IReadOnlyList<DutyInfo> Duties, IReadOnlyList<DutyScope> Scopes, IReadOnlyList<DutyAssignment> Assignments, IReadOnlyList<DutyGapItem> Gaps);

public sealed record DutyPerson(Guid UserId, string DisplayName, string ScopeTypeCode);
public sealed record DutyWho(string DutyCode, string Label, DutyPerson? Primary, DutyPerson? Backup);

public sealed record ResponsibilitySetRequest(string? ScopeTypeCode, Guid? ScopeId, string? DutyCode, Guid? PrimaryUserId, Guid? BackupUserId);

public sealed record OwnershipHistoryItem(string OwnerName, string SourceCode, string? EndCode, string? Reason, DateTime AssignedAtUtc);
public sealed record ExceptionOwnership(Guid ExceptionId, string DutyCode, string DutyLabel, Guid? OwnerUserId, string? OwnerName, bool IsMine, bool CanAssign, string? SourceCode,
    DateTime? AssignedAtUtc, DateTime? AcknowledgedAtUtc, int NotMineCount, IReadOnlyList<OwnershipHistoryItem> History);

public sealed record OwnershipAssignRequest(Guid? UserId, string? Reason);
public sealed record OwnershipReturnRequest(string? Reason);
