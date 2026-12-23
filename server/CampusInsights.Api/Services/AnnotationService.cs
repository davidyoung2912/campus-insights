using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IAnnotationService
{
    Task<AnnotationListData> ListAsync(UserRecord user, IReadOnlySet<string> permissions, AnnotationFilter filter, CancellationToken ct);
    Task<AnnotationData> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AnnotationCreateRequest request, CancellationToken ct);
    Task RemoveAsync(UserRecord user, IReadOnlySet<string> permissions, Guid annotationId, CancellationToken ct);
    Task<SearchData> SearchAsync(UserRecord user, IReadOnlySet<string> permissions, string? query, CancellationToken ct);
}

/// <summary>Annotations (ENT-009, REP-006) and cross-domain search (ENT-008). What a person can read, write or find follows their permissions and scope; the store applies scope in SQL.</summary>
public sealed class AnnotationService(IAnnotationStore store, IAuditLog audit, IClock clock) : IAnnotationService
{
    private const int ListLimit = 100;
    private static bool MetricKnown(string code) => MetricRegistry.All.Any(m => m.Code == code);

    public async Task<AnnotationListData> ListAsync(UserRecord user, IReadOnlySet<string> permissions, AnnotationFilter filter, CancellationToken ct)
    {
        var f = filter with { MetricCode = filter.MetricCode?.Trim().ToUpperInvariant(), Month = filter.Month is { } m ? AnnotationRules.MonthStart(m) : null };
        var rows = await store.ListAsync(user.Id, clock.UtcNow, permissions.Contains(PermissionCodes.PortfolioRead), f, ListLimit, ct);
        return new AnnotationListData(rows.Select(Map).ToList());
    }

    private static AnnotationData Map(AnnotationRow r) => new(r.AnnotationId, r.AuthorName, r.PropertyId, r.PropertyName, r.MetricCode,
        r.PeriodMonthStartDate is { } d ? DateOnly.FromDateTime(d) : null, r.ReportId, r.BodyText, r.CreatedAtUtc, r.IsMine);

    public async Task<AnnotationData> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AnnotationCreateRequest request, CancellationToken ct)
    {
        var problems = AnnotationRules.Problems(request.Body, request.PropertyId is not null, request.MetricCode, request.PeriodMonthStartDate, request.ReportId is not null, MetricKnown);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        var metric = string.IsNullOrWhiteSpace(request.MetricCode) ? null : request.MetricCode.Trim().ToUpperInvariant();
        var month = request.PeriodMonthStartDate is { } m ? AnnotationRules.MonthStart(m) : (DateOnly?)null;
        var (result, id) = await store.CreateAsync(user.Id, clock.UtcNow, permissions.Contains(PermissionCodes.PortfolioRead),
            new NewAnnotation(request.PropertyId, metric, month, request.ReportId, request.Body!.Trim()), ct);
        if (result == AnnotationResult.NotFound) throw ApiException.NotFound();
        if (result == AnnotationResult.Forbidden) throw ApiException.Forbidden();
        await audit.WriteAsync(user.ExternalSubject, "ANNOTATION_CREATED", "ANNOTATION", id, AuditOutcome.Success, new { metric, month, onReport = request.ReportId is not null }, ct);
        var list = await store.ListAsync(user.Id, clock.UtcNow, permissions.Contains(PermissionCodes.PortfolioRead), new AnnotationFilter(request.PropertyId, metric, month, request.ReportId), ListLimit, ct);
        return Map(list.FirstOrDefault(r => r.AnnotationId == id) ?? throw ApiException.NotFound());
    }

    public async Task RemoveAsync(UserRecord user, IReadOnlySet<string> permissions, Guid annotationId, CancellationToken ct)
    {
        var result = await store.RemoveAsync(user.Id, clock.UtcNow, permissions.Contains(PermissionCodes.AdminData), annotationId, ct);
        if (result != AnnotationResult.Ok) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "ANNOTATION_REMOVED", "ANNOTATION", annotationId, AuditOutcome.Success, null, ct);
    }

    public async Task<SearchData> SearchAsync(UserRecord user, IReadOnlySet<string> permissions, string? query, CancellationToken ct)
    {
        var pattern = AnnotationRules.SearchPattern(query);
        if (pattern is null) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["q"] = [$"Search for {AnnotationRules.MinSearchLength} to {AnnotationRules.MaxSearchLength} characters."] });
        var text = string.Join(' ', query!.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var canPortfolio = permissions.Contains(PermissionCodes.PortfolioRead);
        var canProjects = permissions.Contains(PermissionCodes.FinanceRead) && permissions.Contains(PermissionCodes.OperationsRead);
        var canReports = permissions.Contains(PermissionCodes.ReportsExport);

        var hits = (await store.SearchAsync(user.Id, clock.UtcNow, pattern, canPortfolio, canProjects, canReports, permissions, AnnotationRules.SearchPerKind, ct))
            .Select(r => new SearchHit(r.Kind, r.Id, r.Title, r.Subtitle, AnnotationRules.RouteFor(r.Kind, r.Id ?? Guid.Empty))).ToList();
        var kinds = new List<string>();
        if (canPortfolio) kinds.AddRange(["PROPERTY", "ACTION", "METRIC"]);
        if (canProjects) kinds.Add("PROJECT");
        if (canReports) kinds.Add("REPORT");
        if (canPortfolio) kinds.AddRange(["BUILDING", "UNIT", "CAMPUS"]);
        if (permissions.Contains(PermissionCodes.LeasingRead)) kinds.Add("LEASE");
        if (permissions.Contains(PermissionCodes.OperationsRead)) kinds.AddRange(["VENDOR", "EQUIPMENT"]);
        if (permissions.Contains(PermissionCodes.DealsRead)) kinds.Add("DEAL");

        // Metrics are the registry's own definitions, the same for everyone who can read the portfolio.
        if (canPortfolio)
            hits.AddRange(MetricRegistry.All
                .Where(m => m.Code.Contains(text, StringComparison.OrdinalIgnoreCase) || m.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Take(AnnotationRules.SearchPerKind)
                .Select(m => new SearchHit("METRIC", null, $"{m.Code} {m.Name}", m.DomainCode, AnnotationRules.RouteFor("METRIC", Guid.Empty))));
        return new SearchData(text, hits, kinds);
    }
}
