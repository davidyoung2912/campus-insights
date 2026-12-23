using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Endpoints;

/// <summary>The demonstration date: anyone signed in can read it, a data administrator can move it within the dates the synthetic data covers.</summary>
public static class DemoDateEndpoints
{
    public static RouteGroupBuilder MapDemoDateEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Demonstration";

        v1.MapGet("/demo/date", (HttpContext http, DemoDate demo, IClock clock) => Results.Ok(Envelope.Of(http, clock, Read(demo, clock), DataStatuses.Illustrative)))
            .RequirePermission().WithName("getDemoDate").WithTags(tag);

        v1.MapPut("/demo/date", async (DemoDateRequest body, HttpContext http, DemoDate demo, IClock clock, ICurrentUser current, IAuditLog audit, ISeasonStore seasons, CancellationToken ct) =>
        {
            // While a season is held its date is part of its data, so only the season moves it.
            if (await seasons.LatestAsync(ct) is { StateCode: not "RESET" }) throw ApiException.Conflict("A season is held. Its date moves with it until it is reset.");
            if (body.Date is { } d && (d < DemoDate.Earliest || d > DemoDate.Latest))
                throw ApiException.Invalid("Some values are not valid.", new Dictionary<string, string[]> { ["date"] = [$"Choose a date from {DemoDate.Earliest:yyyy-MM-dd} to {DemoDate.Latest:yyyy-MM-dd}."] });
            var user = await current.LoadAsync(ct);
            demo.Set(body.Date);
            await audit.WriteAsync(user.ExternalSubject, "DEMO_DATE_SET", "DEMO", null, AuditOutcome.Success, new { date = body.Date?.ToString("yyyy-MM-dd") }, ct);
            return Results.Ok(Envelope.Of(http, clock, Read(demo, clock)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("setDemoDate").WithTags(tag);

        return v1;
    }

    private static DemoDateData Read(DemoDate demo, IClock clock) => new(clock.Today, demo.Value is not null, DemoDate.Earliest, DemoDate.Latest);
}
