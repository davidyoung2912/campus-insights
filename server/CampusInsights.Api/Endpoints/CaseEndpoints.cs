using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Cases, blockers and questions on figures (collaboration C3). Staff only. Reads need PORTFOLIO.READ; changing a case needs ACTIONS.WRITE.</summary>
public static class CaseEndpoints
{
    public static RouteGroupBuilder MapCaseEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Cases";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/cases", async (string? state, Guid? propertyId, string? subjectType, Guid? subjectId, HttpContext http, ICurrentUser current, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), state == "closed", propertyId, subjectType, subjectId, ct))))
            .RequirePermission(read).WithName("listCases").WithTags(tag);

        v1.MapGet("/cases/options", async (HttpContext http, ICurrentUser current, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OptionsAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(read).WithName("getCaseOptions").WithTags(tag);

        v1.MapPost("/cases", async (CaseCreateRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(write).WithName("createCase").WithTags(tag);

        v1.MapGet("/cases/{caseId:guid}", async (Guid caseId, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, ct))))
            .RequirePermission(read).WithName("getCase").WithTags(tag);

        v1.MapGet("/cases/{caseId:guid}/linkable", async (Guid caseId, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LinkableAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, ct))))
            .RequirePermission(write).WithName("listCaseLinkable").WithTags(tag);

        v1.MapPut("/cases/{caseId:guid}", async (Guid caseId, CaseUpdateRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.UpdateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("updateCase").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/stage", async (Guid caseId, CaseStageRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StageAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("moveCaseStage").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/lead", async (Guid caseId, CaseLeadRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OfferLeadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("offerCaseLead").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/lead/accept", async (Guid caseId, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerLeadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, true, null, ct))))
            .RequirePermission(write).WithName("acceptCaseLead").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/lead/return", async (Guid caseId, CaseReturnRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerLeadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, false, body.Reason, ct))))
            .RequirePermission(write).WithName("returnCaseLead").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/links", async (Guid caseId, CaseLinkRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LinkAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("addCaseLink").WithTags(tag);

        v1.MapDelete("/cases/{caseId:guid}/links/{subjectType}/{subjectId:guid}", async (Guid caseId, string subjectType, Guid subjectId, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.UnlinkAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, subjectType, subjectId, ct))))
            .RequirePermission(write).WithName("removeCaseLink").WithTags(tag);

        v1.MapPost("/cases/{caseId:guid}/participants", async (Guid caseId, CaseParticipantRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddParticipantAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, body, ct))))
            .RequirePermission(write).WithName("addCaseParticipant").WithTags(tag);

        v1.MapDelete("/cases/{caseId:guid}/participants/{userId:guid}", async (Guid caseId, Guid userId, HttpContext http, ICurrentUser current, IAccessService access, ICaseService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RemoveParticipantAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), caseId, userId, ct))))
            .RequirePermission(write).WithName("removeCaseParticipant").WithTags(tag);

        v1.MapGet("/blockers", async (string? itemType, Guid itemId, HttpContext http, ICurrentUser current, IAccessService access, IBlockerService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), itemType, itemId, ct))))
            .RequirePermission(read).WithName("listBlockers").WithTags(tag);

        v1.MapPost("/blockers", async (BlockerAddRequest body, HttpContext http, ICurrentUser current, IAccessService access, IBlockerService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(write).WithName("addBlocker").WithTags(tag);

        // The person being waited on may clear it without the right to change actions; the service checks which of the two it is.
        v1.MapPost("/blockers/{blockerId:guid}/clear", async (Guid blockerId, ICurrentUser current, IAccessService access, IBlockerService svc, CancellationToken ct) =>
        {
            await svc.ClearAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), blockerId, ct);
            return Results.NoContent();
        }).RequirePermission(read).WithName("clearBlocker").WithTags(tag);

        v1.MapGet("/figure-questions", async (Guid propertyId, string? anchorKind, string? anchorCode, HttpContext http, ICurrentUser current, IAccessService access, IFigureQuestionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, anchorKind, anchorCode, ct))))
            .RequirePermission(read).WithName("listFigureQuestions").WithTags(tag);

        v1.MapPost("/figure-questions", async (FigureAskRequest body, HttpContext http, ICurrentUser current, IAccessService access, IFigureQuestionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(read).WithName("askFigureQuestion").WithTags(tag);

        v1.MapPut("/figure-questions/{questionId:guid}/answer", async (Guid questionId, FigureAnswerRequest body, ICurrentUser current, IAccessService access, IFigureQuestionService svc, CancellationToken ct) =>
        {
            await svc.AnswerAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), questionId, body, ct);
            return Results.NoContent();
        }).RequirePermission(read).WithName("answerFigureQuestion").WithTags(tag);

        return v1;
    }
}
