using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IProcessTimeReader
{
    Task<ProcessTimeData> ProcessTimeAsync(UserRecord user, Guid? propertyId, CancellationToken ct);
}

public interface IValueRecordReader
{
    Task<ValueRecordData> ValueRecordAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
}

public interface IInsightService : IProcessTimeReader, IValueRecordReader
{
    /// <summary>Looks at the sources now, keeps what is new and judges what changed, for what the person may read.</summary>
    Task<ValueRecordData> RefreshAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
}

public sealed class InsightService(IInsightStore store, IReviewService reviews, IAuditLog audit, IClock clock) : IInsightService
{
    public const int FindingRows = 100;

    private const string ProcessBasis =
        "Days between recorded steps, by step and team; no person is held or used. A year of history, synthetic. Before and after a change is two figures with their counts, not the effect of the change.";
    private const string ValueBasisText =
        "Measured: the source stopped showing it after action. Estimated: a stated rule. Not known: nothing is claimed. The three are never added together. The history is synthetic.";

    public async Task<ProcessTimeData> ProcessTimeAsync(UserRecord user, Guid? propertyId, CancellationToken ct)
    {
        var steps = await store.StepsAsync(user.Id, clock.UtcNow, clock.Today, propertyId, ct);
        return new ProcessTimeData(clock.Today, propertyId, ProcessTime.Build(steps, await store.ChangesAsync(ct), clock.Today), ProcessBasis);
    }

    private static List<string> Readable(IReadOnlySet<string> permissions) =>
        OpportunityReviews.Sources.Where(s => permissions.Contains(ReviewCatalog.Find(s)!.ReadPermission)).ToList();

    public async Task<ValueRecordData> ValueRecordAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var rows = await store.FindingsAsync(user.Id, clock.UtcNow, Readable(permissions), ct);
        var quarters = ValueRules.Quarters(rows.Select(r => new ValueFindingInput(r.FoundDate, r.FoundAmount, r.ActedDate, r.BasisCode, r.ValueAmount)).ToList());
        var findings = rows.Take(FindingRows).Select(r => new ValueFindingData(ReviewCatalog.Words(r.KindCode), r.SubjectCode, r.PropertyName, r.Title, r.FoundAmount, r.FoundDate,
            r.ActedDate, r.ClosedDate, r.BasisCode, r.ValueAmount, r.BasisText, $"/reviews/{r.ReviewCode}")).ToList();
        return new ValueRecordData(quarters, findings, rows.Count, permissions.Contains(PermissionCodes.ActionsWrite), ValueBasisText);
    }

    public async Task<ValueRecordData> RefreshAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        if (!permissions.Contains(PermissionCodes.ActionsWrite)) throw ApiException.Forbidden();
        var today = clock.Today;
        var codes = Readable(permissions);
        var (found, _) = await reviews.OpportunitiesAsync(user, ct);
        var rows = await store.FindingsAsync(user.Id, clock.UtcNow, codes, ct);
        var changes = Changes(found, rows, today);
        await store.SaveFindingsAsync(user.Id, clock.UtcNow, changes, ct);
        await audit.WriteAsync(user.ExternalSubject, "VALUE_RECORD_REFRESHED", "VALUE_RECORD", null, AuditOutcome.Success, new { changes = changes.Count }, ct);
        return await ValueRecordAsync(user, permissions, ct);
    }

    /// <summary>A new finding is kept from today. A kept one that was acted on, or that the source no longer shows, is judged again; a closed one is left as it was judged.</summary>
    public static IReadOnlyList<ValueChange> Changes(IReadOnlyList<Opportunity> found, IReadOnlyList<ValueFindingRow> rows, DateOnly today)
    {
        var shown = found.GroupBy(o => (o.Kind, o.Subject, o.PropertyCode)).ToDictionary(g => g.Key, g => g.First());
        var changes = new List<ValueChange>();
        var kept = new HashSet<(string, string, string)>();
        foreach (var r in rows)
        {
            var key = (r.KindCode, r.SubjectCode, r.PropertyCode);
            kept.Add(key);
            if (r.ClosedDate is not null) continue;
            var now = shown.GetValueOrDefault(key);
            var acted = r.ActedDate ?? (now?.Raised == true ? today : null);
            var verdict = ValueRules.Judge(GroupOf(r.KindCode), acted is not null, now is not null, r.FoundAmount);
            DateOnly? closed = now is null ? today : null;
            if (acted != r.ActedDate || closed is not null || verdict.Basis != r.BasisCode)
                changes.Add(new ValueChange(r.ValueFindingKey, r.KindCode, r.SubjectCode, r.PropertyCode, r.ReviewCode, r.Title, r.FoundAmount, r.FoundDate, acted, closed, verdict.Basis, verdict.Amount, verdict.Text));
        }
        foreach (var (key, o) in shown)
        {
            if (kept.Contains(key)) continue;
            var verdict = ValueRules.Judge(o.Group, o.Raised, true, o.Amount);
            changes.Add(new ValueChange(null, o.Kind, o.Subject, o.PropertyCode, o.ReviewCode, o.What.Length > 200 ? o.What[..200] : o.What, o.Amount, today, o.Raised ? today : null, null,
                verdict.Basis, verdict.Amount, verdict.Text));
        }
        return changes;
    }

    private static OpportunityGroup GroupOf(string kind) => kind switch
    {
        OpportunityReviews.UnfilledBeds or OpportunityReviews.NotRelet or OpportunityReviews.UnbilledAddOn => OpportunityGroup.Monthly,
        OpportunityReviews.TaxAppeal => OpportunityGroup.Estimate,
        OpportunityReviews.DepositDeadline or OpportunityReviews.EnergyPenalty => OpportunityGroup.AtRisk,
        _ => OpportunityGroup.Once,
    };
}
