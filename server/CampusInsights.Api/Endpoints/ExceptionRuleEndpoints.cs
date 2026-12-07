using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Exception rules (<c>ADMIN.DATA</c>, Phase 16 part B): list the rules, change one, and run them. A run raises each breach once per rule, property and month.</summary>
public static partial class ExceptionRuleEndpoints
{
    private const string Tag = "Administration & Data Operations";

    [GeneratedRegex("^[A-Za-z0-9-]{3,40}$")]
    private static partial Regex RuleCodePattern();

    public static RouteGroupBuilder MapExceptionRuleEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/ops/exception-rules", async (HttpContext http, IExceptionRuleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listExceptionRules").WithTags(Tag);

        v1.MapPatch("/ops/exception-rules/{ruleCode}", async (string ruleCode, ExceptionRuleUpdateRequest body, HttpContext http, ICurrentUser current, IExceptionRuleService svc, IClock clock, CancellationToken ct) =>
        {
            if (!RuleCodePattern().IsMatch(ruleCode)) throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, await svc.UpdateAsync(await current.LoadAsync(ct), ruleCode, body, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("updateExceptionRule").WithTags(Tag);

        v1.MapPost("/ops/exception-rules/run", async (ExceptionRuleRunRequest? body, HttpContext http, ICurrentUser current, IExceptionRuleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RunAsync(await current.LoadAsync(ct), body?.AsOfDate, ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("runExceptionRules").WithTags(Tag);
        return v1;
    }
}
