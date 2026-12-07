namespace CampusInsights.Api.Contracts;

// Partner KPI packs, issue log and commitments (Phase 16 part E5). Public ids and names only.

public sealed record PartnerPackData(Guid PackId, Guid AgreementId, string AgreementVersion, DateOnly PeriodFrom, DateOnly PeriodTo, int DueInPeriod, int CompletedInPeriod, int OpenCount, int OverdueCount,
    int EvidenceIncompleteCount, int OpenIssueCount, string StatusCode, string GeneratedByName, DateTime GeneratedAtUtc, string? ApprovedByName, DateTime? ApprovedAtUtc, bool CanApprove);
public sealed record PartnerPackListData(IReadOnlyList<PartnerPackData> Items);
public sealed record PartnerPackRequest(DateOnly? FromDate, DateOnly? ToDate);

public sealed record PartnerIssueData(Guid IssueId, Guid AgreementId, string Title, string SeverityCode, string StatusCode, string RaisedByName, DateTime RaisedAtUtc, DateOnly? DueDate, DateTime? ResolvedAtUtc,
    string? ResolutionNote, bool IsOverdue);
public sealed record PartnerIssueListData(IReadOnlyList<PartnerIssueData> Items);
public sealed record PartnerIssueRequest(string? Title, string? SeverityCode, DateOnly? DueDate);
public sealed record PartnerIssueResolveRequest(string? ResolutionNote);

public sealed record CommitmentData(string CommitmentCode, string Description, decimal CommittedAmount, decimal DeliveredAmount, string CurrencyCode, DateOnly DueDate);
public sealed record CommitmentTotalData(string CurrencyCode, decimal CommittedAmount, decimal DeliveredAmount, decimal? DeliveredRatio);
public sealed record CommitmentsData(IReadOnlyList<CommitmentData> Items, IReadOnlyList<CommitmentTotalData> Totals, string Basis);
