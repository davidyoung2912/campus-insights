using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>Predictions with a track record (industry expansion V7c). A prediction the person may not read is absent; property scope applies to its history and its test.</summary>
public static class PredictionEndpoints
{
    public const int MaxSubjects = 20;
    private const string Basis = "Each figure is the mean of past values, tried on the past first. It is not a promise, and it is about properties, never a person.";

    public static RouteGroupBuilder MapPredictionEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/predictions", async (HttpContext http, ICurrentUser cu, IAccessService access, IPredictionStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await cu.LoadAsync(ct);
            var permissions = await access.PermissionsAsync(ct);
            var shown = new List<PredictionData>();
            foreach (var kind in PredictionCatalog.All.Where(k => permissions.Contains(k.Permission)))
            {
                var history = await store.HistoryAsync(kind.Code, user.Id, clock.UtcNow, clock.Today, ct);
                var test = Predictions.Test(history, kind);
                // A withheld prediction carries its record and no figures.
                var subjects = test.Shown ? Predictions.Next(history) : [];
                var misses = Predictions.Misses(history);
                shown.Add(new PredictionData(kind.Code, kind.Title, kind.Owner, kind.Unit, kind.Method, test.Tests, test.TypicalMiss, test.RelativeMiss, kind.Limit, kind.RelativeLimit,
                    test.WithheldReason, subjects.Take(MaxSubjects).Select(s => new PredictedSubjectData(s.Subject, s.Value, s.HistoryCount)).ToList(), subjects.Count)
                {
                    Misses = misses.Select((m, i) => new PredictionMissData(PredictionCatalog.PeriodLabel(kind.Code, m.Period, misses.Count - 1 - i), kind.RelativeLimit ? m.Relative : m.Miss)).ToList(),
                });
            }
            return Results.Ok(Envelope.Of(http, clock, new PredictionList(clock.Today, shown, Basis), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getPredictions").WithTags("Predictions");

        return v1;
    }
}
