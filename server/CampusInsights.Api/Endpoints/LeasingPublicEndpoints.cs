using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Leasing public content and lead capture (LSG1). Every route is anonymous (a prospect is not a signed-in person) and rate limited. Nothing here reads revenue, occupancy or a resident.
/// A lead is accepted only with consent at the current wording version and a passing (simulated) bot check.
/// </summary>
public static class LeasingPublicEndpoints
{
    public static RouteGroupBuilder MapLeasingPublicEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/public/properties", async (HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("listLeasingProperties");

        v1.MapGet("/leasing/public/properties/{propertyId:guid}", async (Guid propertyId, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DetailAsync(propertyId, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("getLeasingProperty");

        v1.MapGet("/leasing/public/lead-challenge", (HttpContext http, ILeasingPublicService svc, IClock clock) =>
                Results.Ok(Envelope.Of(http, clock, svc.Challenge(), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("getLeasingLeadChallenge");

        v1.MapPost("/leasing/public/leads", async (CreateLeasingLeadRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitLeadAsync(request ?? new CreateLeasingLeadRequest(null, null, null, null, null, null, false, null, null, null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("createLeasingLead");

        v1.MapGet("/leasing/public/answers", (HttpContext http, ILeasingPublicService svc, IClock clock) =>
                Results.Ok(Envelope.Of(http, clock, svc.Answers(), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("listLeasingAnswers");

        v1.MapPost("/leasing/public/questions", async (CreateLeasingQuestionRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitQuestionAsync(request ?? new CreateLeasingQuestionRequest(null, null, null, null, null, null, null, false, null, null, null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("createLeasingQuestion");

        v1.MapGet("/leasing/public/properties/{propertyId:guid}/tour-slots", async (Guid propertyId, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.TourSlotsAsync(propertyId, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("listLeasingTourSlots");

        v1.MapPost("/leasing/public/tours", async (CreateTourRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.BookTourAsync(request ?? new CreateTourRequest(null, null, null, null, null, null, null, false, null, null, null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("createLeasingTour");

        v1.MapPost("/leasing/public/tours/{reference:guid}/find", async (Guid reference, TourEmailRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.FindTourAsync(reference, request ?? new TourEmailRequest(null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("findLeasingTour");

        v1.MapPost("/leasing/public/tours/{reference:guid}/reschedule", async (Guid reference, RescheduleTourRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RescheduleTourAsync(reference, request ?? new RescheduleTourRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("rescheduleLeasingTour");

        v1.MapPost("/leasing/public/tours/{reference:guid}/cancel", async (Guid reference, TourEmailRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CancelTourAsync(reference, request ?? new TourEmailRequest(null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("cancelLeasingTour");
        return v1;
    }
}
