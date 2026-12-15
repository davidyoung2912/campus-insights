using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew company and vendor directory (CRW1). <c>/crew/company</c> needs <c>CREW.USE</c> and names no company: it is the person's own crew relationship. The directory and the
/// suspend and reinstate routes need <c>ADMIN.ACCESS</c> (the platform administrator), are audited, and take public ids only.
/// </summary>
public static class VendorEndpoints
{
    public static RouteGroupBuilder MapVendorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/crew/company", async (HttpContext http, ICurrentUser current, IVendorService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompanyAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Crew").RequirePermission(PermissionCodes.CrewUse).WithName("getCrewCompany");

        v1.MapGet("/admin/vendors", async (HttpContext http, IVendorService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DirectoryAsync(ct), DataStatuses.Illustrative)))
            .WithTags("Campus Crew").RequirePermission(PermissionCodes.AdminAccess).WithName("listVendors");

        v1.MapPost("/admin/vendors/{organizationId:guid}/status", async (Guid organizationId, SetVendorStatusRequest? request, HttpContext http, ICurrentUser current, IVendorService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetOrganizationStatusAsync(await current.LoadAsync(ct), organizationId, request ?? new SetVendorStatusRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Crew").RequirePermission(PermissionCodes.AdminAccess).WithName("setVendorStatus");

        v1.MapPost("/admin/vendors/workers/{workerId:guid}/status", async (Guid workerId, SetVendorStatusRequest? request, HttpContext http, ICurrentUser current, IVendorService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetWorkerStatusAsync(await current.LoadAsync(ct), workerId, request ?? new SetVendorStatusRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Crew").RequirePermission(PermissionCodes.AdminAccess).WithName("setVendorWorkerStatus");
        return v1;
    }
}
