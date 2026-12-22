using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>One pass over what came in: run each press and answer the person, and take note of events.</summary>
public static class SlackInbound
{
    /// <summary>Untuned.</summary>
    public const int BatchSize = 10;
    public const int MaxAttempts = 3;

    public static async Task<int> RunAsync(ISlackInboundStore store, ISlackActionHandler handler, ISlackApi api, IClock clock, ILogger log, ISlackInteractive interactive, CancellationToken ct)
    {
        var pending = await store.PendingAsync(BatchSize, ct);
        foreach (var item in pending)
        {
            try
            {
                if (item.KindCode == "EVENT")
                {
                    var call = JsonSerializer.Deserialize<SlackEventCall>(item.PayloadJson)!;
                    if (call.EventType is "app_uninstalled" or "tokens_revoked") await store.RevokeAsync(call.WorkspaceRef!, clock.UtcNow, ct);
                    else if (call is { EventType: "app_home_opened", UserRef: { } member }) await interactive.HomeOpenedAsync(call.WorkspaceRef!, member, ct);
                    else if (call.EventType == "link_shared") await interactive.LinkSharedAsync(call, ct);
                    await store.DoneAsync(item.Key, null, clock.UtcNow, ct);
                    continue;
                }
                var press = JsonSerializer.Deserialize<SlackPress>(item.PayloadJson)!;
                var outcome = await handler.HandleAsync(press, ct);
                await store.DoneAsync(item.Key, new SlackReceiptRow(item.Key, press, outcome.UserKey, outcome.ResultCode), clock.UtcNow, ct);
                // The answer is for the presser alone. Losing it costs nothing: the card follows the record.
                var text = SlackResults.Text(outcome.ResultCode);
                var blocks = JsonSerializer.Serialize(new object[] { new { type = "section", text = new { type = "mrkdwn", text } } });
                await api.PostEphemeralAsync(new SlackPost(press.ChannelRef, $"E-{item.Key}", text, blocks, press.MessageTs), press.UserRef, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception e)
            {
                log.LogError(e, "Slack callback could not be processed");
                await store.FailAsync(item.Key, e.GetType().Name, item.AttemptCount + 1 >= MaxAttempts, clock.UtcNow, ct);
            }
        }
        return pending.Count;
    }
}
