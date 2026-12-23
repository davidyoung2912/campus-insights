using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;

namespace CampusInsights.Api.Services;

public interface IMycroftActivityReader
{
    Task<MycroftActivitySummary> SummaryAsync(CancellationToken ct);
}

public interface IMycroftActivityService : IMycroftActivityReader
{
    Task<MycroftActivityList> ActivityAsync(string? kind, int? windowHours, int limit, CancellationToken ct);
}

/// <summary>"What Mycroft has done" for the data administrator (M4): a filtered timeline and the overview's numbers. Reads only.</summary>
public sealed class MycroftActivityService(IMycroftActivityStore store, IClock clock) : IMycroftActivityService
{
    public async Task<MycroftActivityList> ActivityAsync(string? kind, int? windowHours, int limit, CancellationToken ct)
    {
        var window = MycroftActivityRules.ClampWindow(windowHours);
        var since = clock.UtcNow.AddHours(-window);
        var kinds = kind is null ? MycroftActivityRules.Kinds : [kind];
        var branches = new List<IReadOnlyList<MycroftActivityItem>>();
        foreach (var k in kinds) branches.Add((await store.BranchAsync(k, since, limit, ct)).Select(i => i with { AtUtc = DateTime.SpecifyKind(i.AtUtc, DateTimeKind.Utc) }).ToList());
        return new MycroftActivityList(MycroftActivityRules.Merge(branches, limit), limit, window);
    }

    public async Task<MycroftActivitySummary> SummaryAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var since = now.AddHours(-MycroftActivityRules.BucketHours);
        var capture = (await store.CaptureTimesAsync(since, ct)).Select(t => DateTime.SpecifyKind(t, DateTimeKind.Utc));
        var changes = (await store.FindingChangeTimesAsync(since, ct)).Select(t => DateTime.SpecifyKind(t, DateTimeKind.Utc));
        return new MycroftActivitySummary(await store.FindingCountsAsync(ct), MycroftActivityRules.Buckets(capture, now), MycroftActivityRules.Buckets(changes, now), await store.FailedDeliveriesAsync(ct));
    }
}
