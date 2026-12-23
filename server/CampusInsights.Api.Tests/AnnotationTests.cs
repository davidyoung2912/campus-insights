using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class AnnotationTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
    private static bool Known(string c) => c is "OCC-005" or "FIN-003";

    [Fact]
    public void A_note_needs_a_body_and_an_anchor()
    {
        Assert.Empty(AnnotationRules.Problems("Occupancy dipped after the fire alarm.", true, null, null, false, Known));
        Assert.Contains("body", AnnotationRules.Problems(" ", true, null, null, false, Known).Keys);
        Assert.Contains("body", AnnotationRules.Problems(new string('x', 1001), true, null, null, false, Known).Keys);
        Assert.Contains("anchor", AnnotationRules.Problems("ok", false, null, null, false, Known).Keys);
        Assert.Empty(AnnotationRules.Problems("ok", false, "OCC-005", null, false, Known));
    }

    [Fact]
    public void Metric_codes_must_be_known_and_a_report_note_stands_alone()
    {
        Assert.Contains("metricCode", AnnotationRules.Problems("ok", false, "ZZZ-999", null, false, Known).Keys);
        Assert.Contains("metricCode", AnnotationRules.Problems("ok", false, "not a code", null, false, Known).Keys);
        Assert.Contains("anchor", AnnotationRules.Problems("ok", true, null, null, true, Known).Keys);
        Assert.Empty(AnnotationRules.Problems("ok", false, null, null, true, Known));
        Assert.Empty(AnnotationRules.Problems("ok", false, null, new DateOnly(2026, 11, 1), false, Known));
    }

    [Fact]
    public void A_month_is_the_first_of_the_month() => Assert.Equal(new DateOnly(2026, 11, 1), AnnotationRules.MonthStart(new DateOnly(2026, 11, 19)));

    [Theory]
    [InlineData(null, null)]
    [InlineData("a", null)]
    [InlineData("  ab  ", "%ab%")]
    [InlineData("a  b", "%a b%")]
    [InlineData("50%_off", "%50\\%\\_off%")]
    [InlineData("[x]", "%\\[x]%")]
    [InlineData("a\\b", "%a\\\\b%")]
    public void Search_text_is_trimmed_and_wildcards_are_escaped(string? text, string? expected) => Assert.Equal(expected, AnnotationRules.SearchPattern(text));

    [Fact]
    public void Search_text_has_a_length_limit() => Assert.Null(AnnotationRules.SearchPattern(new string('a', 81)));

    [Fact]
    public void Routes_carry_public_ids_only()
    {
        var id = Guid.NewGuid();
        Assert.Equal($"/performance/properties/{id}", AnnotationRules.RouteFor("PROPERTY", id));
        Assert.Equal($"/work/actions/{id}", AnnotationRules.RouteFor("ACTION", id));
        Assert.Equal("/", AnnotationRules.RouteFor("OTHER", id));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private sealed class Store : IAnnotationStore
    {
        public AnnotationResult Create { get; set; } = AnnotationResult.Ok;
        public AnnotationResult Remove { get; set; } = AnnotationResult.Ok;
        public Guid Last { get; private set; }
        public string? LastPattern { get; private set; }
        public bool? PortfolioSeen { get; private set; }
        public List<SearchRow> SearchRows { get; } = [new() { Kind = "PROPERTY", Id = Guid.NewGuid(), Title = "Harborstone Flats", Subtitle = "E-001, East" }];
        public Task<IReadOnlyList<AnnotationRow>> ListAsync(long userKey, DateTime now, bool canPortfolio, AnnotationFilter filter, int take, CancellationToken ct)
        {
            PortfolioSeen = canPortfolio;
            return Task.FromResult<IReadOnlyList<AnnotationRow>>([new AnnotationRow { AnnotationId = Last, AuthorName = "A", BodyText = "x", CreatedAtUtc = Now, IsMine = true, MetricCode = filter.MetricCode }]);
        }
        public Task<(AnnotationResult Result, Guid? Id)> CreateAsync(long userKey, DateTime now, bool canPortfolio, NewAnnotation n, CancellationToken ct) { Last = Guid.NewGuid(); return Task.FromResult((Create, Create == AnnotationResult.Ok ? (Guid?)Last : null)); }
        public Task<AnnotationResult> RemoveAsync(long userKey, DateTime now, bool isAdmin, Guid annotationId, CancellationToken ct) => Task.FromResult(Remove);
        public Task<IReadOnlyList<SearchRow>> SearchAsync(long userKey, DateTime now, string pattern, bool canPortfolio, bool canProjects, bool canReports, IReadOnlySet<string> permissions, int perKind, CancellationToken ct) { LastPattern = pattern; return Task.FromResult<IReadOnlyList<SearchRow>>(SearchRows); }
    }
    private static (AnnotationService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new AnnotationService(s, a, new Clock()), s, a); }
    private static UserRecord User() => new() { Id = 1, PublicId = Guid.NewGuid(), ExternalSubject = "u1", DisplayName = "U1" };
    private static readonly IReadOnlySet<string> Reader = new HashSet<string> { "PORTFOLIO.READ" };

    [Fact]
    public async Task A_note_is_created_listed_back_and_audited()
    {
        var (svc, _, audit) = Make();
        var n = await svc.CreateAsync(User(), Reader, new AnnotationCreateRequest(null, "occ-005", new DateOnly(2026, 11, 19), null, " Dip explained "), CancellationToken.None);
        Assert.Equal("OCC-005", n.MetricCode);
        Assert.Contains("ANNOTATION_CREATED", audit.Types);
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateAsync(User(), Reader, new AnnotationCreateRequest(null, null, null, null, "no anchor"), CancellationToken.None));
    }

    [Theory]
    [InlineData(AnnotationResult.NotFound, 404)]
    [InlineData(AnnotationResult.Forbidden, 403)]
    public async Task Store_refusals_become_errors_and_are_not_audited(AnnotationResult r, int status)
    {
        var (svc, store, audit) = Make();
        store.Create = r;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.CreateAsync(User(), new HashSet<string>(), new AnnotationCreateRequest(null, "OCC-005", null, null, "x"), CancellationToken.None));
        Assert.Equal(status, ex.Status);
        Assert.Empty(audit.Types);
    }

    [Fact]
    public async Task Removing_someone_elses_note_is_not_found()
    {
        var (svc, store, audit) = Make();
        await svc.RemoveAsync(User(), Reader, Guid.NewGuid(), CancellationToken.None);
        Assert.Contains("ANNOTATION_REMOVED", audit.Types);
        store.Remove = AnnotationResult.NotFound;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.RemoveAsync(User(), Reader, Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(404, ex.Status);
    }

    [Fact]
    public async Task Search_rejects_short_text_and_reports_the_kinds_it_covered()
    {
        var (svc, store, _) = Make();
        var bad = await Assert.ThrowsAsync<ApiException>(() => svc.SearchAsync(User(), Reader, "a", CancellationToken.None));
        Assert.Equal(400, bad.Status);
        var r = await svc.SearchAsync(User(), Reader, "occupancy", CancellationToken.None);
        Assert.Equal("%occupancy%", store.LastPattern);
        Assert.Contains("PROPERTY", r.KindsSearched);
        Assert.DoesNotContain("PROJECT", r.KindsSearched);
        Assert.DoesNotContain("REPORT", r.KindsSearched);
        Assert.Contains(r.Hits, h => h.Kind == "METRIC" && h.Title.StartsWith("OCC-"));
        Assert.Contains(r.Hits, h => h.Kind == "PROPERTY" && h.Route.StartsWith("/performance/properties/"));
    }

    [Fact]
    public async Task Someone_without_portfolio_access_finds_no_metrics_or_properties()
    {
        var (svc, _, _) = Make();
        var r = await svc.SearchAsync(User(), new HashSet<string> { "REPORTS.EXPORT" }, "occupancy", CancellationToken.None);
        Assert.Equal(["REPORT"], r.KindsSearched);
        Assert.DoesNotContain(r.Hits, h => h.Kind == "METRIC");
    }
}
