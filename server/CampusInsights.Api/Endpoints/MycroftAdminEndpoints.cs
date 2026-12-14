using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The data administrator's view of Mycroft's capture and inbox (M2): the overview, the registered sources, the accepted events and the quarantine (all <c>ADMIN.DATA</c>), and pausing
/// or resuming the simulated capture agent (<c>ADMIN.DATA</c> and <c>MYCROFT.ADMIN</c>, audited).
/// </summary>
public static partial class MycroftAdminEndpoints
{
    private const string Tag = "Mycroft Administration";

    [GeneratedRegex("^[A-Za-z0-9]{1,60}$")]
    private static partial Regex CodePattern();

    private static readonly string[] Categories =
    [
        "SourceRowChanged", "DomainOperationCompleted", "SourceBatchCompleted", "DataQualityEvaluated", "MetricDefinitionChanged", "AuthorizationChanged", "ScheduledEvaluationDue", "MycroftOperationalStateChanged",
    ];

    public static RouteGroupBuilder MapMycroftAdminEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/admin/mycroft/overview", async (HttpContext http, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.OverviewAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftOverview").WithTags(Tag);

        v1.MapGet("/admin/mycroft/sources", async (HttpContext http, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SourcesAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listMycroftSources").WithTags(Tag);

        v1.MapGet("/admin/mycroft/events", async (string? sourceCode, string? categoryCode, int? limit, HttpContext http, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
        {
            if (sourceCode is not null && !CodePattern().IsMatch(sourceCode)) throw ApiException.Invalid("sourceCode is not valid.", new Dictionary<string, string[]> { ["sourceCode"] = ["Use a source code from the sources list."] });
            if (categoryCode is not null && !Categories.Contains(categoryCode)) throw ApiException.Invalid("categoryCode is not valid.", new Dictionary<string, string[]> { ["categoryCode"] = ["Use one of the event categories."] });
            return Results.Ok(Envelope.Of(http, clock, await svc.EventsAsync(sourceCode, categoryCode, MycroftAdminService.ClampLimit(limit), ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("listMycroftEvents").WithTags(Tag);

        v1.MapGet("/admin/mycroft/quarantine", async (int? limit, HttpContext http, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.QuarantineAsync(MycroftAdminService.ClampLimit(limit), ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listMycroftQuarantine").WithTags(Tag);

        v1.MapPost("/admin/mycroft/capture/pause", async (HttpContext http, ICurrentUser current, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SetCapturePausedAsync(await current.LoadAsync(ct), true, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("pauseMycroftCapture").WithTags(Tag);

        v1.MapPost("/admin/mycroft/capture/resume", async (HttpContext http, ICurrentUser current, IMycroftAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SetCapturePausedAsync(await current.LoadAsync(ct), false, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("resumeMycroftCapture").WithTags(Tag);

        v1.MapPost("/admin/mycroft/rebaseline", async (MycroftRebaselineRequest body, HttpContext http, ICurrentUser current, IRebaselineService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RebaselineAsync(await current.LoadAsync(ct), body.Confirm, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("rebaselineMycroft").WithTags(Tag);
        return v1;
    }
}
