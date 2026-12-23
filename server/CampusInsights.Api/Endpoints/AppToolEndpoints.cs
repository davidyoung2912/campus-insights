using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;
using A = CampusInsights.Api.Domain.AppToolAudiences;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The tool drawer of the apps with no Insights workspace (docs/tool-expansion-plan.md, TA0). Each audience has its own list and run routes behind its own permission; the visitor's are
/// anonymous and rate limited and read only the public pages' data. Running changes nothing and stores nothing. The routes are written out so `npm run api:check` can read them.
/// </summary>
public static class AppToolEndpoints
{
    public static RouteGroupBuilder MapAppToolEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/living/tools", (HttpContext http, IClock clock) => List(A.Living, http, clock))
            .RequirePermission(PermissionCodes.LivingUse).WithTags("Campus Living").WithName("listLivingTools");
        v1.MapPost("/living/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ILivingToolService svc, IClock clock, CancellationToken ct) => RunLiving(code, body, http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.LivingUse).WithTags("Campus Living").WithName("runLivingTool");

        v1.MapGet("/living/household-member/tools", (HttpContext http, IClock clock) => List(A.Household, http, clock))
            .RequirePermission(PermissionCodes.HouseholdUse).WithTags("Campus Living").WithName("listHouseholdTools");
        v1.MapPost("/living/household-member/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ITeamToolService svc, IClock clock, CancellationToken ct) => RunHousehold(code, body, http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.HouseholdUse).WithTags("Campus Living").WithName("runHouseholdTool");

        v1.MapGet("/living/team/tools", (HttpContext http, IAccessService access, IClock clock, CancellationToken ct) => ListTeam(http, access, clock, ct))
            .RequireAnyPermission(PermissionCodes.LivingTeamUse, PermissionCodes.LivingDeskUse, PermissionCodes.LivingAssistantUse, PermissionCodes.LivingManageUse).WithTags("Campus Living").WithName("listLivingTeamTools");
        v1.MapPost("/living/team/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IAccessService access, ITeamToolService svc, IClock clock, CancellationToken ct) => RunTeam(code, body, http, current, access, svc, clock, ct))
            .RequireAnyPermission(PermissionCodes.LivingTeamUse, PermissionCodes.LivingDeskUse, PermissionCodes.LivingAssistantUse, PermissionCodes.LivingManageUse).WithTags("Campus Living").WithName("runLivingTeamTool");

        v1.MapGet("/family/tools", (HttpContext http, ICurrentUser current, IFamilyToolService svc, IClock clock, CancellationToken ct) => ListFamily(http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.FamilyUse).WithTags("Campus Family").WithName("listFamilyTools");
        v1.MapPost("/family/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IFamilyToolService svc, IClock clock, CancellationToken ct) => RunFamily(code, body, http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.FamilyUse).WithTags("Campus Family").WithName("runFamilyTool");

        v1.MapGet("/leasing/public/tools-calc", (HttpContext http, IClock clock) => List(A.LeasingVisitor, http, clock))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags("Campus Leasing").WithName("listLeasingVisitorTools");
        v1.MapPost("/leasing/public/tools-calc/{code}/run", (string code, ToolRunRequest body, HttpContext http, ILeasingToolService svc, IClock clock, CancellationToken ct) => RunVisitor(code, body, http, svc, clock, ct))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags("Campus Leasing").WithName("runLeasingVisitorTool");

        v1.MapGet("/leasing/me/tools", (HttpContext http, ICurrentUser current, ILeasingToolService svc, IClock clock, CancellationToken ct) => ListLeasing(http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.LeasingUse).WithTags("Campus Leasing").WithName("listLeasingMeTools");
        v1.MapPost("/leasing/me/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ILeasingToolService svc, IClock clock, CancellationToken ct) => RunLeasing(code, body, http, current, svc, clock, ct))
            .RequirePermission(PermissionCodes.LeasingUse).WithTags("Campus Leasing").WithName("runLeasingMeTool");

        v1.MapGet("/leasing/team/tools", (HttpContext http, IAccessService access, IClock clock, CancellationToken ct) => ListLeasingTeam(http, access, clock, ct))
            .RequireAnyPermission(PermissionCodes.LeasingTeamUse, PermissionCodes.LeasingTeamLeads, PermissionCodes.LeasingTeamTours, PermissionCodes.LeasingTeamManage, PermissionCodes.LeasingTeamMarketing).WithTags("Campus Leasing").WithName("listLeasingTeamTools");
        v1.MapPost("/leasing/team/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IAccessService access, ILeasingTeamToolService svc, IClock clock, CancellationToken ct) => RunLeasingTeam(code, body, http, current, access, svc, clock, ct))
            .RequireAnyPermission(PermissionCodes.LeasingTeamUse, PermissionCodes.LeasingTeamLeads, PermissionCodes.LeasingTeamTours, PermissionCodes.LeasingTeamManage, PermissionCodes.LeasingTeamMarketing).WithTags("Campus Leasing").WithName("runLeasingTeamTool");

        v1.MapGet("/crew/tools", (HttpContext http, IClock clock) => List(A.Crew, http, clock))
            .RequirePermission(PermissionCodes.CrewUse).WithTags("Campus Crew").WithName("listCrewTools");
        v1.MapPost("/crew/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, IClock clock) => Run(A.Crew, code, body, http, clock))
            .RequirePermission(PermissionCodes.CrewUse).WithTags("Campus Crew").WithName("runCrewTool");

        v1.MapGet("/connect/tools", (HttpContext http, IClock clock) => List(A.Connect, http, clock))
            .RequirePermission(PermissionCodes.ConnectUse).WithTags("Campus Connect").WithName("listConnectTools");
        v1.MapPost("/connect/tools/{code}/run", (string code, ToolRunRequest body, HttpContext http, IClock clock) => Run(A.Connect, code, body, http, clock))
            .RequirePermission(PermissionCodes.ConnectUse).WithTags("Campus Connect").WithName("runConnectTool");

        return v1;
    }

    private static IResult List(string audience, HttpContext http, IClock clock) =>
        Results.Ok(Envelope.Of(http, clock, new ToolListData(AppToolCatalog.Version, AppToolCatalog.For(audience).Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));

    /// <summary>The tool, if the audience has it, with what was typed and picked once both pass the catalogue's rules.</summary>
    private static (ToolSpec Tool, Dictionary<string, decimal> Inputs, Dictionary<string, string> Choices) Checked(string audience, string code, ToolRunRequest body)
    {
        var tool = AppToolCatalog.Find(audience, code) ?? throw ApiException.NotFound();
        var inputs = body.Inputs ?? [];
        var choices = body.Choices ?? [];
        if (ToolCatalog.Problem(tool, inputs, body.PropertyIds ?? [], choices) is { } p) throw ApiException.Invalid(p.Problem, new Dictionary<string, string[]> { [p.Field] = [p.Problem] });
        return (tool, inputs, choices);
    }

    private static async Task<IResult> RunLiving(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ILivingToolService svc, IClock clock, CancellationToken ct)
    {
        var (tool, inputs, choices) = Checked(A.Living, code, body);
        var result = await svc.RunAsync(await current.LoadAsync(ct), tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    private static async Task<IResult> RunHousehold(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ITeamToolService svc, IClock clock, CancellationToken ct)
    {
        var (tool, _, _) = Checked(A.Household, code, body);
        var result = await svc.RunHouseholdAsync(await current.LoadAsync(ct), tool.Code, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    /// <summary>The team route serves several roles: each tool names the permission its role holds, and a person is told of no other.</summary>
    private static bool Holds(ToolSpec tool, IReadOnlySet<string> have) => tool.Permissions.All(have.Contains);

    private static async Task<IResult> ListTeam(HttpContext http, IAccessService access, IClock clock, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        return Results.Ok(Envelope.Of(http, clock, new ToolListData(AppToolCatalog.Version, AppToolCatalog.For(A.LivingTeam).Where(t => Holds(t, have)).Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));
    }

    private static async Task<IResult> RunTeam(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IAccessService access, ITeamToolService svc, IClock clock, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        if (AppToolCatalog.Find(A.LivingTeam, code) is not { } found || !Holds(found, have)) throw ApiException.NotFound();
        var (tool, inputs, choices) = Checked(A.LivingTeam, code, body);
        var result = await svc.RunTeamAsync(await current.LoadAsync(ct), have, tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    /// <summary>The Leasing team route serves four roles, as the Living team's does.</summary>
    private static async Task<IResult> ListLeasingTeam(HttpContext http, IAccessService access, IClock clock, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        return Results.Ok(Envelope.Of(http, clock, new ToolListData(AppToolCatalog.Version, AppToolCatalog.For(A.LeasingTeam).Where(t => Holds(t, have)).Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));
    }

    private static async Task<IResult> RunLeasingTeam(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IAccessService access, ILeasingTeamToolService svc, IClock clock, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        if (AppToolCatalog.Find(A.LeasingTeam, code) is not { } found || !Holds(found, have)) throw ApiException.NotFound();
        var (tool, inputs, choices) = Checked(A.LeasingTeam, code, body);
        var result = AppToolRunner.Run(tool.Code, inputs) ?? await svc.RunAsync(await current.LoadAsync(ct), tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    /// <summary>The family route serves five relationships: each tool names those that get it, and a person is told of no other.</summary>
    private static async Task<IResult> ListFamily(HttpContext http, ICurrentUser current, IFamilyToolService svc, IClock clock, CancellationToken ct)
    {
        var role = await svc.RoleAsync(await current.LoadAsync(ct), ct);
        return Results.Ok(Envelope.Of(http, clock, new ToolListData(AppToolCatalog.Version, AppToolCatalog.For(A.Family).Where(t => t.Personas.Contains(role)).Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));
    }

    private static async Task<IResult> RunFamily(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, IFamilyToolService svc, IClock clock, CancellationToken ct)
    {
        var user = await current.LoadAsync(ct);
        var role = await svc.RoleAsync(user, ct);
        if (AppToolCatalog.Find(A.Family, code) is not { } found || !found.Personas.Contains(role)) throw ApiException.NotFound();
        var (tool, inputs, choices) = Checked(A.Family, code, body);
        var result = await svc.RunAsync(user, role, tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    /// <summary>The visitor's calculator needs only what was typed; the rest read the public pages.</summary>
    private static async Task<IResult> RunVisitor(string code, ToolRunRequest body, HttpContext http, ILeasingToolService svc, IClock clock, CancellationToken ct)
    {
        var (tool, inputs, choices) = Checked(A.LeasingVisitor, code, body);
        var result = AppToolRunner.Run(tool.Code, inputs) ?? await svc.RunAsync(null, null, tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    /// <summary>The prospects' route serves five relationships, as Family's does.</summary>
    private static async Task<IResult> ListLeasing(HttpContext http, ICurrentUser current, ILeasingToolService svc, IClock clock, CancellationToken ct)
    {
        var role = await svc.RoleAsync(await current.LoadAsync(ct), ct);
        return Results.Ok(Envelope.Of(http, clock, new ToolListData(AppToolCatalog.Version, AppToolCatalog.For(A.Leasing).Where(t => t.Personas.Contains(role)).Select(ToolMapper.Map).ToList()), DataStatuses.Illustrative));
    }

    private static async Task<IResult> RunLeasing(string code, ToolRunRequest body, HttpContext http, ICurrentUser current, ILeasingToolService svc, IClock clock, CancellationToken ct)
    {
        var user = await current.LoadAsync(ct);
        var role = await svc.RoleAsync(user, ct);
        if (AppToolCatalog.Find(A.Leasing, code) is not { } found || !found.Personas.Contains(role)) throw ApiException.NotFound();
        var (tool, inputs, choices) = Checked(A.Leasing, code, body);
        var result = AppToolRunner.Run(tool.Code, inputs) ?? await svc.RunAsync(user, role, tool.Code, inputs, choices, ct) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }

    private static IResult Run(string audience, string code, ToolRunRequest body, HttpContext http, IClock clock)
    {
        var (tool, inputs, _) = Checked(audience, code, body);
        var result = AppToolRunner.Run(tool.Code, inputs) ?? throw ApiException.NotFound();
        return Results.Ok(Envelope.Of(http, clock, result, DataStatuses.Illustrative));
    }
}
