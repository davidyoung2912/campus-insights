using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Baseline forecasts and forecast versions (Phase 13a). A baseline is computed live for the caller's scope and labelled BASELINE. A version stores one baseline as it was computed: drafted by someone
/// holding <c>FORECAST.MANAGE</c>, reviewed and then published by other people holding <c>FORECAST.PUBLISH</c>, and then never changed. A version is visible only to people whose own scope covers
/// every property in it. Scenarios and the accuracy report are in <see cref="ScenarioEndpoints"/>.
/// </summary>
public static class ForecastEndpoints
{
    public const int MaxNoteLength = 500;
    public const int MaxListSize = 100;
    private const string Tag = "Forecasting";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    public static RouteGroupBuilder MapForecastEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/forecasts/baselines/leasing-pace", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IForecastService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.PaceAsync(u.Id, asOf, termType, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.Properties.Count);
            return AnalyticsEndpoints.Respond(http, clock, ForecastMapper.Map(r), r.Quality, r.Forecast?.ForecastNet is not null, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getLeasingPaceForecast").WithTags(Tag);

        v1.MapGet("/forecasts/baselines/occupancy", async ([AsParameters] AnalyticsQuery q, int? horizonMonths, HttpContext http, ICurrentUser current, IForecastService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.OccupancyAsync(u.Id, asOf, horizonMonths ?? BaselineParameters.DefaultHorizonMonths, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.Properties.Count);
            return AnalyticsEndpoints.Respond(http, clock, ForecastMapper.Map(r), r.Quality, r.Forecast.LatestMonth is not null, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getOccupancyForecast").WithTags(Tag);

        v1.MapGet("/forecasts/versions", async (string? modelCode, string? statusCode, int? pageSize, HttpContext http, ICurrentUser current, IForecastVersionStore store, IClock clock, CancellationToken ct) =>
        {
            if (modelCode is not null && !ForecastLifecycle.Models.Contains(modelCode)) throw ApiException.Invalid("modelCode must be LEASING_PACE or OCCUPANCY.");
            if (statusCode is not null && statusCode is not (ForecastLifecycle.Draft or ForecastLifecycle.Reviewed or ForecastLifecycle.Published or ForecastLifecycle.Superseded or ForecastLifecycle.Discarded))
                throw ApiException.Invalid("statusCode must be DRAFT, REVIEWED, PUBLISHED, SUPERSEDED or DISCARDED.");
            var u = await current.LoadAsync(ct);
            var rows = await store.ListAsync(u.Id, clock.UtcNow, modelCode, statusCode, Math.Clamp(pageSize ?? 50, 1, MaxListSize), ct);
            return Results.Ok(Envelope.Of(http, clock, new ForecastVersionList(rows.Select(r => ForecastMapper.Map(r, u.Id)).ToList()), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("listForecastVersions").WithTags(Tag);

        v1.MapGet("/forecasts/versions/{versionId:guid}", async (Guid versionId, HttpContext http, ICurrentUser current, IForecastVersionStore store, IClock clock, CancellationToken ct) =>
        {
            var u = await current.LoadAsync(ct);
            var row = await store.GetAsync(u.Id, clock.UtcNow, versionId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, new ForecastVersionDetailData(ForecastMapper.Map(row, u.Id), JsonDocument.Parse(row.ResultJson).RootElement.Clone()), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getForecastVersion").WithTags(Tag);

        v1.MapPost("/forecasts/versions", async (CreateForecastVersionRequest body, HttpContext http, ICurrentUser current, IForecastService svc, IForecastVersionStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var model = body.ModelCode?.Trim().ToUpperInvariant();
            if (model is null || !ForecastLifecycle.Models.Contains(model)) throw ApiException.Invalid("modelCode must be LEASING_PACE or OCCUPANCY.", new Dictionary<string, string[]> { ["modelCode"] = ["Use LEASING_PACE or OCCUPANCY."] });
            if (body.Note is { Length: > MaxNoteLength }) throw ApiException.Invalid($"The note must be {MaxNoteLength} characters or fewer.");
            var user = await current.LoadAsync(ct);
            var asOf = body.AsOfDate ?? DateOnly.FromDateTime(clock.UtcNow);
            var filter = new OccupancyFilter(body.RegionId, body.MarketId, body.CampusId, body.PropertyId);
            string subject, json;
            IReadOnlyList<ScopedProperty> properties;
            int? horizon = null;
            if (model == ForecastLifecycle.LeasingPace)
            {
                var termType = (body.TermType ?? AnalyticsEndpoints.DefaultTermType).Trim().ToUpperInvariant();
                var r = await svc.PaceAsync(user.Id, asOf, termType, filter, ct);
                if (r.Forecast?.ForecastNet is null) throw ApiException.Conflict("There is no leasing-pace forecast for this scope and date, so there is nothing to store.");
                subject = $"{termType}:{r.Forecast.YearCode}";
                properties = r.Properties;
                json = JsonSerializer.Serialize(ForecastMapper.Map(r), Json);
            }
            else
            {
                horizon = body.HorizonMonths ?? BaselineParameters.DefaultHorizonMonths;
                var r = await svc.OccupancyAsync(user.Id, asOf, horizon.Value, filter, ct);
                if (r.Forecast.LatestMonth is null || r.Forecast.Months.All(m => m.Rate is null)) throw ApiException.Conflict("There is no occupancy forecast for this scope and date, so there is nothing to store.");
                subject = "MONTHLY";
                properties = r.Properties;
                json = JsonSerializer.Serialize(ForecastMapper.Map(r), Json);
            }
            if (properties.Count == 0) throw ApiException.NotFound();
            var ids = properties.Select(p => p.PropertyId).ToList();
            var row = await store.CreateAsync(user.Id, clock.UtcNow, new NewForecastVersion(model, subject, ForecastLifecycle.ScopeSignature(ids), asOf, horizon, json, body.Note?.Trim(), ids), ct) ?? throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "FORECAST_VERSION_CREATED", "FORECAST_VERSION", row.VersionId, AuditOutcome.Success, new { model, subject, version = row.VersionNumber, properties = ids.Count }, ct);
            return Results.Created($"/api/v1/forecasts/versions/{row.VersionId}", Envelope.Of(http, clock, ForecastMapper.Map(row, user.Id), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage).WithName("createForecastVersion").WithTags(Tag);

        v1.MapPost("/forecasts/versions/{versionId:guid}/review", (Guid versionId, HttpContext http, ICurrentUser current, IForecastVersionStore store, IAuditLog audit, IClock clock, CancellationToken ct)
            => Move(versionId, ForecastLifecycle.Draft, ForecastLifecycle.Reviewed, "FORECAST_VERSION_REVIEWED", http, current, store, audit, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.ForecastPublish).WithName("reviewForecastVersion").WithTags(Tag);

        v1.MapPost("/forecasts/versions/{versionId:guid}/publish", (Guid versionId, HttpContext http, ICurrentUser current, IForecastVersionStore store, IAuditLog audit, IClock clock, CancellationToken ct)
            => Move(versionId, ForecastLifecycle.Reviewed, ForecastLifecycle.Published, "FORECAST_VERSION_PUBLISHED", http, current, store, audit, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.ForecastPublish).WithName("publishForecastVersion").WithTags(Tag);

        v1.MapPost("/forecasts/versions/{versionId:guid}/discard", async (Guid versionId, HttpContext http, ICurrentUser current, IForecastVersionStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var row = await store.GetAsync(user.Id, clock.UtcNow, versionId, ct) ?? throw ApiException.NotFound();
            if (ForecastLifecycle.DiscardProblem(row.StatusCode, row.AuthorKey == user.Id) is { } problem) throw Problem(problem);
            if (!await store.TransitionAsync(user.Id, clock.UtcNow, versionId, row.StatusCode, ForecastLifecycle.Discarded, ct)) throw ApiException.Conflict("The version has already moved on.");
            await audit.WriteAsync(user.ExternalSubject, "FORECAST_VERSION_DISCARDED", "FORECAST_VERSION", versionId, AuditOutcome.Success, null, ct);
            return Results.Ok(Envelope.Of(http, clock, ForecastMapper.Map(row with { StatusCode = ForecastLifecycle.Discarded }, user.Id), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.ForecastManage).WithName("discardForecastVersion").WithTags(Tag);

        return v1;
    }

    private static async Task<IResult> Move(Guid versionId, string from, string to, string auditEvent, HttpContext http, ICurrentUser current, IForecastVersionStore store, IAuditLog audit, IClock clock, CancellationToken ct)
    {
        var user = await current.LoadAsync(ct);
        var row = await store.GetAsync(user.Id, clock.UtcNow, versionId, ct) ?? throw ApiException.NotFound();
        var isAuthor = row.AuthorKey == user.Id;
        var problem = to == ForecastLifecycle.Reviewed ? ForecastLifecycle.ReviewProblem(row.StatusCode, isAuthor) : ForecastLifecycle.PublishProblem(row.StatusCode, isAuthor);
        if (problem is { } p) throw Problem(p);
        if (!await store.TransitionAsync(user.Id, clock.UtcNow, versionId, from, to, ct)) throw ApiException.Conflict("The version has already moved on.");
        await audit.WriteAsync(user.ExternalSubject, auditEvent, "FORECAST_VERSION", versionId, AuditOutcome.Success, new { model = row.ModelCode, subject = row.SubjectCode, version = row.VersionNumber }, ct);
        var moved = await store.GetAsync(user.Id, clock.UtcNow, versionId, ct) ?? row with { StatusCode = to };
        return Results.Ok(Envelope.Of(http, clock, ForecastMapper.Map(moved, user.Id), DataStatuses.Illustrative));
    }

    internal static ApiException Problem((string Code, string Message) p) =>
        p.Code == ErrorCodes.Forbidden ? ApiException.Forbidden(p.Message) : ApiException.Conflict(p.Message);
}
