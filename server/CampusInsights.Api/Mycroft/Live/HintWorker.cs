using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Mycroft.Live;

/// <summary>
/// Turns change-feed rows into hub hints (plan 5.3). A hint names a finding by public id and a fixed kind, goes only to the person the row is for, and carries nothing else: the browser reads the
/// authorised view over REST. The bell and the briefing are told to read again when a row says so. The data administrator's group hears that something happened.
/// </summary>
public static class HintPusher
{
    public static async Task PushAsync(IHubContext<MycroftHub> hub, IReadOnlyList<ChangeRow> rows, CancellationToken ct)
    {
        foreach (var row in rows)
        {
            var person = hub.Clients.User(row.UserId.ToString());
            if (row.FindingId is { } finding) await person.SendAsync(HubHints.FindingChanged, new FindingHint(finding, row.Kind), ct);
            if (ChangeKinds.MakesBellItem(row.Kind)) await person.SendAsync(HubHints.NotificationCreated, new EmptyHint(), ct);
            await person.SendAsync(HubHints.BriefingChanged, new EmptyHint(), ct);
        }
        foreach (var activity in rows.Select(r => new ActivityHint(r.Kind, r.FindingId)).Distinct())
            await hub.Clients.Group(MycroftHub.AdminGroup).SendAsync(HubHints.AdminActivity, activity, ct);
    }
}

/// <summary>
/// The delivery stage's live half (plan 5.1): reads the change feed past the last row it pushed and pushes it, and closes the connections whose token has ended. It starts from the newest row, so a
/// restart does not replay old hints; whatever a client missed it gets from its change cursor.
/// </summary>
public sealed class HintWorker(IServiceScopeFactory scopes, IOptions<MycroftOptions> options, IHubContext<MycroftHub> hub, IMycroftConnections connections, ILogger<HintWorker> log)
    : StageWorker("Delivery", scopes, options, log)
{
    public const int BatchSize = 200;
    private long? last;
    private int generation;

    protected override TimeSpan PollInterval => TimeSpan.FromMilliseconds(Math.Max(200, Options.Value.Live.PollMs));

    protected override async Task TickAsync(IServiceProvider services, CancellationToken ct)
    {
        connections.AbortExpired(services.GetRequiredService<IClock>().UtcNow);
        var store = services.GetRequiredService<IMycroftChangeStore>();
        // A demonstration reset rebuilds the change feed from key 1, so a position remembered from before it points past the end.
        if (services.GetService<DemoResetGate>() is { } gate && gate.Generation != generation) { generation = gate.Generation; last = null; }
        last ??= await store.HeadAsync(ct);
        while (!ct.IsCancellationRequested)
        {
            var rows = await store.AfterAsync(last.Value, BatchSize, ct);
            if (rows.Count == 0) break;
            await HintPusher.PushAsync(hub, rows, ct);
            last = rows[^1].Key;
            if (rows.Count < BatchSize) break;
        }
    }
}
