using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Mycroft findings (M3). A person with <c>MYCROFT.READ</c> reads the findings addressed to them, inside their own scope, and acknowledges them; the data administrator (<c>ADMIN.DATA</c>)
/// reads every finding and the rule registry. Findings are addressed by public id; the screens that draw them arrive in M5.
/// </summary>
public static class MycroftFindingEndpoints
{
    private const string Tag = "Mycroft Findings";

    private static ApiException Bad(string field, string message) => ApiException.Invalid($"{field} is not valid.", new Dictionary<string, string[]> { [field] = [message] });

    private static (string Scope, string? Severity, int Limit) Filters(string? scope, string? severity, int? limit)
    {
        var s = scope ?? "open";
        if (!MycroftFindingService.Scopes.Contains(s)) throw Bad("scope", "Use open, recovered or all.");
        if (severity is not null && !SeverityLadder.IsValid(severity)) throw Bad("severity", "Use a severity from INFORMATIONAL to CRITICAL.");
        return (s, severity, MycroftFindingService.ClampLimit(limit));
    }

    public static RouteGroupBuilder MapMycroftFindingEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/mycroft/findings", async (string? scope, string? severity, int? limit, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
        {
            var f = Filters(scope, severity, limit);
            return Results.Ok(Envelope.Of(http, clock, await svc.MineAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), f.Scope, f.Severity, f.Limit, ct)));
        }).RequirePermission(PermissionCodes.MycroftRead).WithName("listMycroftFindings").WithTags(Tag);

        // What a chart marks (Phase 27 C4): the findings of the monitor linked to a metric, for the people already in its audience. Read-only.
        v1.MapGet("/mycroft/chart-markers", async (string metricCode, Guid? propertyId, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ChartMarkersAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), metricCode, propertyId, ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("listMycroftChartMarkers").WithTags(Tag);

        v1.MapGet("/mycroft/findings/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DetailAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("getMycroftFinding").WithTags(Tag);

        v1.MapGet("/mycroft/findings/{id:guid}/evidence", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.EvidenceAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("listMycroftFindingEvidence").WithTags(Tag);

        v1.MapPost("/mycroft/findings/{id:guid}/acknowledgements", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("acknowledgeMycroftFinding").WithTags(Tag);

        v1.MapPost("/mycroft/findings/{id:guid}/comments", async (Guid id, MycroftCommentRequest body, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CommentAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body.Text, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("commentOnMycroftFinding").WithTags(Tag);

        v1.MapPost("/mycroft/findings/{id:guid}/assignments", async (Guid id, MycroftAssignRequest body, HttpContext http, ICurrentUser current, IAccessService access, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AssignAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body.AssigneeId, body.Note, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("assignMycroftFinding").WithTags(Tag);

        // The change cursor (plan 5.4): what happened to my findings since the cursor I hold. A missed hint, a closed tab or an offline phone loses nothing.
        v1.MapGet("/mycroft/changes", async (string? after, HttpContext http, ICurrentUser current, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ChangesAsync(await current.LoadAsync(ct), after, ct))))
            .RequirePermission(PermissionCodes.MycroftRead).WithName("listMycroftChanges").WithTags(Tag);

        v1.MapGet("/admin/mycroft/findings", async (string? scope, string? severity, string? ruleCode, int? limit, HttpContext http, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
        {
            var f = Filters(scope, severity, limit);
            if (ruleCode is not null && !System.Text.RegularExpressions.Regex.IsMatch(ruleCode, "^[A-Z]{2,6}-[0-9]{3}$")) throw Bad("ruleCode", "Use a rule code such as LEAS-001.");
            return Results.Ok(Envelope.Of(http, clock, await svc.AdminFindingsAsync(f.Scope, f.Severity, ruleCode, f.Limit, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("listMycroftAdminFindings").WithTags(Tag);

        v1.MapGet("/admin/mycroft/rules", async (HttpContext http, IMycroftFindingService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RulesAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listMycroftRules").WithTags(Tag);
        return v1;
    }
}
