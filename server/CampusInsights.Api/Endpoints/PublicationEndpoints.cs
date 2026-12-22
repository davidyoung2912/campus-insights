using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Publishing outward (collaboration C9). The staff routes need portfolio access, and the service applies the permission and scope of each kind of record. The owner routes need
/// <c>INVESTOR.READ</c> and reach only the publications of vehicles the caller holds. Vendors and partners read publications through their own job and evidence room routes.
/// </summary>
public static class PublicationEndpoints
{
    private const string Tag = "Shared outside";

    public static RouteGroupBuilder MapPublicationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/publications/targets", async (HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.TargetsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getPublicationTargets").WithTags(Tag);

        v1.MapGet("/publications", async (string? kind, Guid targetId, HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ExchangeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), kind, targetId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getExchange").WithTags(Tag);

        v1.MapPost("/publications/preview", async (PublishRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PreviewAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("previewPublication").WithTags(Tag);

        v1.MapPost("/publications", async (PublishRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PublishAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("publish").WithTags(Tag);

        v1.MapPost("/publications/{publicationId:guid}/withdraw", async (Guid publicationId, HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), publicationId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("withdrawPublication").WithTags(Tag);

        v1.MapPost("/publications/{publicationId:guid}/answers", async (Guid publicationId, PublicationNoteRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), publicationId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("answerPublication").WithTags(Tag);

        v1.MapGet("/owner/publications", async (HttpContext http, ICurrentUser current, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OwnerAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.InvestorRead).WithName("getOwnerPublications").WithTags(Tag);

        v1.MapPost("/owner/publications/{publicationId:guid}/acknowledge", async (Guid publicationId, HttpContext http, ICurrentUser current, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), publicationId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.InvestorRead).WithName("acknowledgePublication").WithTags(Tag);

        v1.MapPost("/owner/publications/{publicationId:guid}/questions", async (Guid publicationId, PublicationNoteRequest body, HttpContext http, ICurrentUser current, IPublicationService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), publicationId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.InvestorRead).WithName("askAboutPublication").WithTags(Tag);
        return v1;
    }
}
