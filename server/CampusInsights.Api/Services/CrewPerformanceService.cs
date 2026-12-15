using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ICrewPerformanceService
{
    /// <summary>Every company's scorecard at the properties the person may see.</summary>
    Task<CrewPerformanceData> ScopeAsync(UserRecord user, CancellationToken ct);
    /// <summary>The person's own company only.</summary>
    Task<CrewPerformanceData> OwnAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
}

/// <summary>
/// CRW6. Campus Crew measures (CRW-001..007) for the property side and for the vendor's own company. The property side reads only the properties in the person's scope (applied in SQL) and
/// never names a worker or a resident; a vendor sees only their own company, and only an administrator, dispatcher or supervisor of it. Every ratio is a ratio of sums (<see cref="CrewPerformance"/>).
/// Read-only: nothing here changes a job.
/// </summary>
public sealed class CrewPerformanceService(ICrewPerformanceStore store, IVendorService vendors, IClock clock) : ICrewPerformanceService
{
    private const string Note = "Measures cover jobs offered in the window. A company with few jobs is shown but not compared. They describe what was recorded, not why it happened, and none is a pay or contract term.";

    public async Task<CrewPerformanceData> ScopeAsync(UserRecord user, CancellationToken ct)
    {
        var (since, now) = Window();
        var rows = await store.ScopeAsync(user.Id, now, since, ct);
        return Build(rows, includeCompanies: true);
    }

    public async Task<CrewPerformanceData> OwnAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var company = await vendors.CompanyAsync(user, relationshipId, ct);
        if (!CrewJobRules.IsManager(company.RoleCode)) throw ApiException.Forbidden("Only an administrator, dispatcher or supervisor sees the company's performance.");
        var (since, now) = Window();
        var rows = await store.OwnAsync(user.Id, relationshipId, now, since, ct) ?? throw ApiException.NotFound();
        return Build(rows, includeCompanies: false);
    }

    private (DateTime Since, DateTime Now) Window() => (clock.UtcNow.AddDays(-CrewPerformanceParameters.WindowDays), clock.UtcNow);

    private CrewPerformanceData Build(CrewPerformanceRows rows, bool includeCompanies)
    {
        var today = clock.Today;
        var total = CrewFieldRules.ChecklistItems.Count;
        var overall = Card(null, includeCompanies ? "All companies in view" : "Your company", rows.Jobs, rows.Documents, today, total);
        var companies = !includeCompanies ? [] : rows.Jobs
            .GroupBy(j => (j.CompanyId, j.CompanyName)).OrderBy(g => g.Key.CompanyName, StringComparer.Ordinal)
            .Select(g => Card(g.Key.CompanyId, g.Key.CompanyName, g.ToList(), rows.Documents.Where(d => d.CompanyId == g.Key.CompanyId).ToList(), today, total)).ToList();
        return new CrewPerformanceData(DateOnly.FromDateTime(clock.UtcNow.AddDays(-CrewPerformanceParameters.WindowDays)), today, CrewPerformanceParameters.WindowDays, overall, companies, Note);
    }

    private static CrewScorecardData Card(Guid? id, string name, IReadOnlyCollection<CrewJobFact> jobs, IReadOnlyCollection<CrewDocumentFact> docs, DateOnly today, int checklistTotal) =>
        new(id, name, jobs.Count, CrewPerformance.IsSmallSample(jobs.Count),
            CrewPerformance.All(jobs, docs, today, checklistTotal).Select(m => new CrewMeasureData(m.Code, m.Title, m.Unit, m.Value, m.Numerator, m.Denominator, m.Status, m.Basis)).ToList());
}
