using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The tool drawer's calculating tools (docs/tool-drawer-plan.md, T2). Any signed-in person may ask for the list, which holds only the tools their permissions allow; running one checks
/// those permissions again. Running changes nothing and stores nothing.
/// </summary>
public static class ToolEndpoints
{
    private const string Tag = "Tools";

    public static RouteGroupBuilder MapToolEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/tools", async (HttpContext http, IAccessService access, IClock clock, CancellationToken ct) =>
        {
            var offered = ToolCatalog.For(await access.PermissionsAsync(ct));
            return Results.Ok(Envelope.Of(http, clock, new ToolListData(ToolCatalog.Version, offered.Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));
        }).RequirePermission().WithName("listTools").WithTags(Tag);

        v1.MapPost("/tools/{code}/run", async (string code, ToolRunRequest body, HttpContext http, IAccessService access, ICurrentUser current, IToolService tools, IClock clock, CancellationToken ct) =>
        {
            var tool = ToolCatalog.Find(code) ?? throw ApiException.NotFound();
            var have = await access.PermissionsAsync(ct);
            if (!ToolCatalog.Allows(tool, have)) throw ApiException.Forbidden();

            var inputs = body.Inputs ?? new Dictionary<string, decimal>();
            var propertyIds = body.PropertyIds ?? [];
            var choices = body.Choices ?? new Dictionary<string, string>();
            if (ToolCatalog.Problem(tool, inputs, propertyIds, choices) is { } p) throw ApiException.Invalid(p.Problem, new Dictionary<string, string[]> { [p.Field] = [p.Problem] });
            var (filters, problem) = FilterRules.Normalize(body.Filters ?? new Dictionary<string, JsonElement>());
            if (filters is null) throw ApiException.Invalid(problem!, new Dictionary<string, string[]> { ["filters"] = [problem!] });

            var scope = Scope(filters, clock);
            var user = await current.LoadAsync(ct);
            var run = await tools.RunAsync(user, have, tool, scope, inputs, propertyIds, choices, ct);
            return AnalyticsEndpoints.Respond(http, clock, run.Data, run.Quality, run.HasValue, scope.AsOf, scope.Filter);
        }).RequirePermission().WithName("runTool").WithTags(Tag);

        return v1;
    }

    private static ToolScope Scope(IReadOnlyDictionary<string, string> f, IClock clock)
    {
        Guid? Id(string key) => f.TryGetValue(key, out var v) ? Guid.Parse(v) : null;
        var asOf = f.TryGetValue("asOfDate", out var d) ? DateOnly.ParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture) : DateOnly.FromDateTime(clock.UtcNow);
        return new ToolScope(asOf, f.GetValueOrDefault("termType") ?? AnalyticsEndpoints.DefaultTermType, Id("academicYearId"),
            new OccupancyFilter(Id("regionId"), Id("marketId"), Id("campusId"), Id("propertyId")));
    }
}
