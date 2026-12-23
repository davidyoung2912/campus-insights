using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Record pages (industry expansion V6a). The permission depends on the kind, so the service checks it, then resolves the id inside the caller's property scope;
/// a record outside that scope is "not found".
/// </summary>
public static class RecordEndpoints
{
    public static RouteGroupBuilder MapRecordEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/records/{kind}/{recordId:guid}", async (string kind, Guid recordId, HttpContext http, ICurrentUser current, IAccessService access, IRecordService records, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await records.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), kind, recordId, ct), DataStatuses.Illustrative)))
            .RequirePermission().WithName("getRecord").WithTags("Records");
        return v1;
    }
}
