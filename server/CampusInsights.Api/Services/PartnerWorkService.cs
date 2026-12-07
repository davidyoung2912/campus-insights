using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IPartnerWorkService
{
    Task<PartnerPackListData> PacksAsync(UserRecord user, Guid agreementId, CancellationToken ct);
    Task<PartnerPackListData> GeneratePackAsync(UserRecord user, Guid agreementId, PartnerPackRequest request, CancellationToken ct);
    Task<PartnerPackListData> ApprovePackAsync(UserRecord user, Guid agreementId, Guid packId, CancellationToken ct);
    Task<PartnerIssueListData> IssuesAsync(UserRecord user, Guid agreementId, CancellationToken ct);
    Task<PartnerIssueListData> CreateIssueAsync(UserRecord user, Guid agreementId, PartnerIssueRequest request, CancellationToken ct);
    Task<PartnerIssueListData> ResolveIssueAsync(UserRecord user, Guid agreementId, Guid issueId, PartnerIssueResolveRequest request, CancellationToken ct);
    Task<CommitmentsData> CommitmentsAsync(UserRecord user, Guid agreementId, CancellationToken ct);
}

/// <summary>
/// Partner KPI packs (a snapshot of an agreement's obligation counts for a period, with its version, approved by someone other than the generator), the issue log and commitment delivery. All of it
/// is reached through the agreement's own grant. Changes are audited.
/// </summary>
public sealed class PartnerWorkService(IPartnerWorkStore store, IPartnershipService partnerships, IAuditLog audit, IClock clock) : IPartnerWorkService
{
    private DateTime Now => clock.UtcNow;
    private DateOnly Today => DateOnly.FromDateTime(Now);
    private static ApiException Bad(IReadOnlyDictionary<string, string> p) => ApiException.Invalid(errors: p.ToDictionary(x => x.Key, x => new[] { x.Value }));

    public async Task<PartnerPackListData> PacksAsync(UserRecord user, Guid agreementId, CancellationToken ct) => await ListPacks(user, agreementId, ct);

    private async Task<PartnerPackListData> ListPacks(UserRecord user, Guid agreementId, CancellationToken ct)
    {
        var rows = await store.PacksAsync(user.Id, Now, agreementId, ct) ?? throw ApiException.NotFound();
        return new(rows.Select(r => new PartnerPackData(r.PackId, r.AgreementId, r.AgreementVersion, DateOnly.FromDateTime(r.PeriodFrom), DateOnly.FromDateTime(r.PeriodTo), r.DueInPeriod, r.CompletedInPeriod, r.OpenCount, r.OverdueCount,
            r.EvidenceIncompleteCount, r.OpenIssueCount, r.StatusCode, r.GeneratedByName, r.GeneratedAtUtc, r.ApprovedByName, r.ApprovedAtUtc, r.StatusCode == "DRAFT" && PartnerRules.MayApprovePack(user.Id, r.GeneratorKey))).ToList());
    }

    public async Task<PartnerPackListData> GeneratePackAsync(UserRecord user, Guid agreementId, PartnerPackRequest request, CancellationToken ct)
    {
        var (from, to) = partnerships.ResolvePeriod(Today, request.FromDate, request.ToDate);
        var result = await partnerships.PartnershipsAsync(user.Id, Today, from, to, new OccupancyFilter(null, null, null, null), ct);
        var a = result.Agreements.FirstOrDefault(x => x.Agreement.AgreementId == agreementId) ?? throw ApiException.NotFound();
        var f = a.Agreement;
        var snap = new PackSnapshot(from, to, PartnerRules.AgreementVersion(f.AgreementCode, f.EffectiveStart, f.EffectiveEnd, f.StatusCode), f.DueInPeriod, f.CompletedInPeriod, f.OpenCount, f.OverdueCount, f.EvidenceIncompleteCount);
        var id = await store.CreatePackAsync(user.Id, Now, agreementId, snap, ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "PARTNER_PACK_GENERATED", "PARTNER_PACK", id, AuditOutcome.Success, new { from, to }, ct);
        return await ListPacks(user, agreementId, ct);
    }

    public async Task<PartnerPackListData> ApprovePackAsync(UserRecord user, Guid agreementId, Guid packId, CancellationToken ct)
    {
        var r = await store.ApprovePackAsync(user.Id, Now, packId, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("That pack has already been approved.");
        if (r == PartnerResult.SelfDecision) throw ApiException.Forbidden("A pack is approved by someone other than the person who generated it.");
        await audit.WriteAsync(user.ExternalSubject, "PARTNER_PACK_APPROVED", "PARTNER_PACK", packId, AuditOutcome.Success, null, ct);
        return await ListPacks(user, agreementId, ct);
    }

    public async Task<PartnerIssueListData> IssuesAsync(UserRecord user, Guid agreementId, CancellationToken ct) => await ListIssues(user, agreementId, ct);

    private async Task<PartnerIssueListData> ListIssues(UserRecord user, Guid agreementId, CancellationToken ct)
    {
        var rows = await store.IssuesAsync(user.Id, Now, agreementId, ct) ?? throw ApiException.NotFound();
        return new(rows.Select(i =>
        {
            DateOnly? due = i.DueDate is { } d ? DateOnly.FromDateTime(d) : null;
            return new PartnerIssueData(i.IssueId, i.AgreementId, i.Title, i.SeverityCode, i.StatusCode, i.RaisedByName, i.RaisedAtUtc, due, i.ResolvedAtUtc, i.ResolutionNote, PartnerRules.IsOverdue(i.StatusCode, due, Today));
        }).ToList());
    }

    public async Task<PartnerIssueListData> CreateIssueAsync(UserRecord user, Guid agreementId, PartnerIssueRequest request, CancellationToken ct)
    {
        var severity = request.SeverityCode?.Trim().ToUpperInvariant();
        var problems = PartnerRules.IssueProblems(request.Title, severity, request.DueDate, Today);
        if (problems.Count > 0) throw Bad(problems);
        var id = await store.CreateIssueAsync(user.Id, Now, agreementId, request.Title!.Trim(), severity!, request.DueDate, ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "PARTNER_ISSUE_RAISED", "PARTNER_ISSUE", id, AuditOutcome.Success, new { severity }, ct);
        return await ListIssues(user, agreementId, ct);
    }

    public async Task<PartnerIssueListData> ResolveIssueAsync(UserRecord user, Guid agreementId, Guid issueId, PartnerIssueResolveRequest request, CancellationToken ct)
    {
        var note = request.ResolutionNote?.Trim();
        if (string.IsNullOrEmpty(note)) throw Bad(new Dictionary<string, string> { ["resolutionNote"] = "Say how the issue was resolved." });
        if (note.Length > PartnerRules.MaxNoteLength) throw Bad(new Dictionary<string, string> { ["resolutionNote"] = $"Keep the note to {PartnerRules.MaxNoteLength} characters." });
        var r = await store.ResolveIssueAsync(user.Id, Now, issueId, note, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("That issue is already resolved.");
        await audit.WriteAsync(user.ExternalSubject, "PARTNER_ISSUE_RESOLVED", "PARTNER_ISSUE", issueId, AuditOutcome.Success, null, ct);
        return await ListIssues(user, agreementId, ct);
    }

    public async Task<CommitmentsData> CommitmentsAsync(UserRecord user, Guid agreementId, CancellationToken ct)
    {
        var rows = await store.CommitmentsAsync(user.Id, Now, agreementId, ct) ?? throw ApiException.NotFound();
        var totals = PartnerRules.DeliveryByCurrency(rows.Select(r => (r.CurrencyCode, r.CommittedAmount, r.DeliveredAmount)));
        return new(rows.Select(r => new CommitmentData(r.CommitmentCode, r.Description, r.CommittedAmount, r.DeliveredAmount, r.CurrencyCode, DateOnly.FromDateTime(r.DueDate))).ToList(),
            totals.Select(t => new CommitmentTotalData(t.Currency, t.Committed, t.Delivered, t.Ratio)).ToList(),
            "Delivered is a share of committed, per currency, as a ratio of sums. Commitments are synthetic and approved; amounts in different currencies are never added together.");
    }
}
