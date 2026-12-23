using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICollaborationHealthService
{
    /// <summary>The measures of how work moves across the apps (collaboration C10).</summary>
    Task<CollaborationHealthData> ReadAsync(UserRecord user, int? days, CancellationToken ct);
}

public sealed class CollaborationHealthService(IHealthMeasureStore store, IClock clock) : ICollaborationHealthService
{
    public async Task<CollaborationHealthData> ReadAsync(UserRecord user, int? days, CancellationToken ct)
    {
        var period = days ?? CommMeasures.DefaultDays;
        if (period is < 1 or > CommMeasures.MaxDays)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["days"] = [$"Choose 1 to {CommMeasures.MaxDays} days."] });
        var now = clock.UtcNow;
        return new CollaborationHealthData(period, CollaborationHealth.Calculate(await store.ReadAsync(user.Id, now, now.AddDays(-period), clock.Today, ct)));
    }
}
