using System.Buffers.Text;
using System.Text;
using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

public static partial class ReferenceEndpoints
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    [GeneratedRegex("^[A-Za-z0-9_.-]{1,60}$")] private static partial Regex CodePattern();

    public static RouteGroupBuilder MapReferenceEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Reference";
        const string read = PermissionCodes.PortfolioRead;

        v1.MapGet("/regions", async (HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.RegionsAsync(u.Id, clock.UtcNow, ct)));
        }).RequirePermission(read).WithName("listRegions").WithTags(tag);

        v1.MapGet("/markets", async (Guid? regionId, HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.MarketsAsync(u.Id, clock.UtcNow, regionId, ct)));
        }).RequirePermission(read).WithName("listMarkets").WithTags(tag);

        v1.MapGet("/universities", async (HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.UniversitiesAsync(u.Id, clock.UtcNow, ct)));
        }).RequirePermission(read).WithName("listUniversities").WithTags(tag);

        v1.MapGet("/campuses", async (Guid? marketId, HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.CampusesAsync(u.Id, clock.UtcNow, marketId, ct)));
        }).RequirePermission(read).WithName("listCampuses").WithTags(tag);

        v1.MapGet("/properties", async (Guid? regionId, Guid? marketId, Guid? campusId, int? pageSize, string? cursor, string? sort,
            HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var size = pageSize ?? DefaultPageSize;
            if (size is < 1 or > MaxPageSize) throw ApiException.Invalid($"pageSize must be between 1 and {MaxPageSize}.");
            var order = DapperReferenceStore.PropertyOrders.TryGetValue(sort ?? "propertyName:asc", out var o) ? o : throw ApiException.Invalid("The sort value is not supported.");
            var skip = Paging.DecodeOffset(cursor);
            var u = await current.LoadAsync(ct);
            var (items, total) = await store.PropertiesAsync(u.Id, clock.UtcNow, new PropertyQuery(regionId, marketId, campusId, skip, size, order), ct);
            var hasMore = skip + size < total;
            var page = new PageInfo(size, hasMore, hasMore ? Paging.EncodeOffset(skip + size) : null, total);
            return Results.Ok(Envelope.Of(http, clock, new PagedData<PropertySummary>(items, page)));
        }).RequirePermission(read).WithName("listProperties").WithTags(tag);

        v1.MapGet("/properties/{propertyId:guid}", async (Guid propertyId, HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            // Out of scope and non-existent look the same: 404.
            var detail = await store.PropertyAsync(u.Id, clock.UtcNow, propertyId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(AnalyticEnvelope.Of(http, clock, detail, detail.DataFreshness ?? new DataFreshness(DataStatuses.Unavailable)));
        }).RequirePermission(read).WithName("getProperty").WithTags(tag);

        v1.MapGet("/properties/{propertyId:guid}/inventory", async (Guid propertyId, DateOnly? asOfDate, HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            var inv = await store.InventoryAsync(u.Id, clock.UtcNow, propertyId, asOfDate ?? clock.Today, ct) ?? throw ApiException.NotFound();
            var freshness = await store.FreshnessAsync("INVENTORY", ct);
            return Results.Ok(AnalyticEnvelope.Of(http, clock, inv, freshness, DateTime.SpecifyKind(inv.AsOfDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)));
        }).RequirePermission(read).WithName("getPropertyInventory").WithTags(tag);

        v1.MapGet("/academic-years", async (HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.AcademicYearsAsync(u.Id, clock.UtcNow, ct)));
        }).RequirePermission(read).WithName("listAcademicYears").WithTags(tag);

        v1.MapGet("/academic-terms", async (Guid? academicYearId, Guid? campusId, HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await store.AcademicTermsAsync(u.Id, clock.UtcNow, academicYearId, campusId, ct)));
        }).RequirePermission(read).WithName("listAcademicTerms").WithTags(tag);

        v1.MapGet("/metric-definitions", async (string? moduleCode, HttpContext http, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            if (moduleCode is not null && !CodePattern().IsMatch(moduleCode)) throw ApiException.Invalid("The module code is not valid.");
            return Results.Ok(Envelope.Of(http, clock, await store.MetricDefinitionsAsync(moduleCode?.ToUpperInvariant(), ct)));
        }).RequirePermission(read).WithName("listMetricDefinitions").WithTags(tag);

        v1.MapGet("/metric-definitions/{metricCode}", async (string metricCode, HttpContext http, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            if (!CodePattern().IsMatch(metricCode)) throw ApiException.NotFound();
            var def = await store.MetricDefinitionAsync(metricCode.ToUpperInvariant(), ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, def));
        }).RequirePermission(read).WithName("getMetricDefinition").WithTags(tag);

        v1.MapGet("/filters/context", async (HttpContext http, ICurrentUser current, IReferenceStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            var now = clock.UtcNow;
            var regions = await store.RegionsAsync(u.Id, now, ct);
            var markets = await store.MarketsAsync(u.Id, now, null, ct);
            var (properties, _) = await store.PropertiesAsync(u.Id, now, new PropertyQuery(null, null, null, 0, MaxPageSize, DapperReferenceStore.PropertyOrders["propertyName:asc"]), ct);
            var years = await store.AcademicYearsAsync(u.Id, now, ct);
            var terms = await store.AcademicTermsAsync(u.Id, now, null, null, ct);
            var today = clock.Today;
            var term = FilterDefaults.DefaultTerm(terms, today);
            var year = FilterDefaults.DefaultYear(years, term, today);
            return Results.Ok(Envelope.Of(http, clock, new FilterContextData(regions, markets, properties, years, terms, year?.AcademicYearId, term?.AcademicTermId)));
        }).RequirePermission(read).WithName("getFilterContext").WithTags(tag);

        return v1;
    }
}

/// <summary>Opaque cursors: the offset, base64url-encoded. Never a database key.</summary>
public static class Paging
{
    public static string EncodeOffset(int offset) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes("o:" + offset));

    public static int DecodeOffset(string? cursor)
    {
        if (string.IsNullOrEmpty(cursor)) return 0;
        try
        {
            var text = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor));
            if (text.StartsWith("o:", StringComparison.Ordinal) && int.TryParse(text.AsSpan(2), out var offset) && offset is >= 0 and <= 1_000_000) return offset;
        }
        catch (FormatException) { }
        throw ApiException.Invalid("The cursor is not valid.");
    }
}
