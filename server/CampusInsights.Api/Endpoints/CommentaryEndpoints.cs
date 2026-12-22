using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Write-once commentary (collaboration C7). The service decides what each person may read, write and review.</summary>
public static class CommentaryEndpoints
{
    public static RouteGroupBuilder MapCommentaryEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Commentary";

        v1.MapGet("/commentary", async (DateOnly? period, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.BoardAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), period, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getCommentary").WithTags(tag);

        v1.MapPut("/commentary", async (CommentaryRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SaveAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("saveCommentary").WithTags(tag);

        v1.MapPost("/commentary/{commentaryId:guid}/submit", async (Guid commentaryId, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SubmitAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), commentaryId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("submitCommentary").WithTags(tag);

        v1.MapPost("/commentary/{commentaryId:guid}/review", async (Guid commentaryId, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReviewAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), commentaryId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("reviewCommentary").WithTags(tag);

        v1.MapPost("/commentary/{commentaryId:guid}/return", async (Guid commentaryId, CommentaryReturnRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReturnAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), commentaryId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("returnCommentary").WithTags(tag);

        v1.MapPost("/commentary/{commentaryId:guid}/lock", async (Guid commentaryId, HttpContext http, ICurrentUser current, IAccessService access, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LockAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), commentaryId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("lockCommentary").WithTags(tag);

        v1.MapGet("/partnerships/{agreementId:guid}/packs/{packId:guid}/commentary", async (Guid agreementId, Guid packId, HttpContext http, ICurrentUser current, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PackBlocksAsync(await current.LoadAsync(ct), agreementId, packId, ct))))
            .RequirePermission(PermissionCodes.PartnerRead).WithName("listPartnerPackCommentary").WithTags(tag);

        v1.MapPut("/partnerships/{agreementId:guid}/packs/{packId:guid}/commentary", async (Guid agreementId, Guid packId, PackBlockRequest body, HttpContext http, ICurrentUser current, ICommentaryService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ChoosePackBlocksAsync(await current.LoadAsync(ct), agreementId, packId, body, ct))))
            .RequirePermission(PermissionCodes.PartnerRead).WithName("choosePartnerPackCommentary").WithTags(tag);
        return v1;
    }
}
