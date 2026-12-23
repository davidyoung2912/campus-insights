using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Saved answers, search, earlier cases and saved case templates (collaboration C10). Staff only. Reads need PORTFOLIO.READ, writes ACTIONS.WRITE, reviewing a template RESPONSIBILITY.MANAGE.</summary>
public static class KnowledgeEndpoints
{
    public static RouteGroupBuilder MapKnowledgeEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Knowledge";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;
        const string manage = PermissionCodes.ResponsibilityManage;

        v1.MapGet("/knowledge", async (Guid? propertyId, string? dutyCode, string? playbookCode, Guid? noteId, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, dutyCode, playbookCode, noteId, ct))))
            .RequirePermission(read).WithName("listKnowledge").WithTags(tag);

        v1.MapPost("/knowledge", async (KnowledgeSaveRequest body, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SaveAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), null, body, ct))))
            .RequirePermission(write).WithName("createKnowledge").WithTags(tag);

        v1.MapPut("/knowledge/{noteId:guid}", async (Guid noteId, KnowledgeSaveRequest body, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SaveAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), noteId, body, ct))))
            .RequirePermission(write).WithName("updateKnowledge").WithTags(tag);

        v1.MapPost("/knowledge/{noteId:guid}/retire", async (Guid noteId, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RetireAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), noteId, ct))))
            .RequirePermission(write).WithName("retireKnowledge").WithTags(tag);

        v1.MapGet("/knowledge/earlier", async (string? question, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.EarlierAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), question, ct))))
            .RequirePermission(read).WithName("findEarlierAnswers").WithTags(tag);

        v1.MapGet("/knowledge/search", async (string? q, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SearchAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), q, ct))))
            .RequirePermission(read).WithName("searchKnowledge").WithTags(tag);

        v1.MapGet("/cases/{caseId:guid}/seen-before", async (Guid caseId, HttpContext http, ICurrentUser current, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SeenBeforeAsync(await current.LoadAsync(ct), caseId, ct))))
            .RequirePermission(read).WithName("listSeenBefore").WithTags(tag);

        v1.MapGet("/case-templates/saved", async (HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.TemplatesAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(read).WithName("listSavedCaseTemplates").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/template", async (Guid caseId, SaveCaseTemplateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ProposeTemplateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("proposeCaseTemplate").WithTags(tag);

        v1.MapPost("/case-templates/saved/{templateId:guid}/decide", async (Guid templateId, DecideCaseTemplateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IKnowledgeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DecideTemplateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), templateId, body, ct))))
            .RequirePermission(manage).WithName("decideCaseTemplate").WithTags(tag);

        return v1;
    }
}
