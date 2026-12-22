using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>What the receiver answers. <see cref="Challenge"/> is Slack's URL check; <see cref="Body"/> is JSON sent back with the answer.</summary>
public sealed record SlackAnswer(int Status, string? Challenge = null, string? Body = null);

public interface ISlackReceiver
{
    Task<SlackAnswer> InteractionAsync(string body, string? timestamp, string? signature, CancellationToken ct);
    Task<SlackAnswer> EventAsync(string body, string? timestamp, string? signature, CancellationToken ct);
    Task<SlackAnswer> CommandAsync(string body, string? timestamp, string? signature, CancellationToken ct);
}

/// <summary>
/// The door Slack knocks on (SLK-030 to 032): check the signature over the raw body, then answer. A button press or an event is kept and run by the worker.
/// A command, shortcut or modal is run here, because what comes back must be in the answer or within three seconds. The simulated workspace comes through the same door.
/// </summary>
public sealed class SlackReceiver(ISlackInboundStore inbound, SlackOptions options, IClock clock, ILogger<SlackReceiver> log, ISlackInteractive? interactive = null) : ISlackReceiver
{
    /// <summary>The largest callback read.</summary>
    public const int MaxBodyBytes = 32 * 1024;

    private bool Signed(string body, string? timestamp, string? signature)
    {
        var result = SlackSecurity.Verify(options.SigningSecret, timestamp, signature, body, clock.UtcNow);
        // The reason only: never the body, the signature or the secret.
        if (result != SlackSignatureResult.Ok) log.LogWarning("Slack callback refused: {Reason}", result);
        return result == SlackSignatureResult.Ok;
    }

    public async Task<SlackAnswer> InteractionAsync(string body, string? timestamp, string? signature, CancellationToken ct)
    {
        if (!options.Simulated) return new SlackAnswer(StatusCodes.Status404NotFound);
        if (!Signed(body, timestamp, signature)) return new SlackAnswer(StatusCodes.Status401Unauthorized);
        const string prefix = "payload=";
        var json = body.StartsWith(prefix, StringComparison.Ordinal) ? Uri.UnescapeDataString(body[prefix.Length..].Replace('+', ' ')) : null;
        if (json is not null && interactive is not null)
        {
            switch (SlackInteractiveRules.PayloadType(json))
            {
                case "message_action":
                    if (SlackInteractiveRules.Shortcut(json) is not { } shortcut) return new SlackAnswer(StatusCodes.Status400BadRequest);
                    await interactive.ShortcutAsync(shortcut, ct);
                    return new SlackAnswer(StatusCodes.Status200OK);
                case "view_submission":
                    if (SlackInteractiveRules.Submission(json) is not { } submission) return new SlackAnswer(StatusCodes.Status400BadRequest);
                    return new SlackAnswer(StatusCodes.Status200OK, Body: await interactive.SubmitAsync(submission, ct));
            }
        }
        var press = json is null ? null : SlackPayloads.Press(json);
        if (press is null) return new SlackAnswer(StatusCodes.Status400BadRequest);
        await inbound.AddAsync("INTERACTION", press.DedupText, JsonSerializer.Serialize(press), clock.UtcNow, ct);
        return new SlackAnswer(StatusCodes.Status200OK);
    }

    public async Task<SlackAnswer> EventAsync(string body, string? timestamp, string? signature, CancellationToken ct)
    {
        if (!options.Simulated) return new SlackAnswer(StatusCodes.Status404NotFound);
        if (!Signed(body, timestamp, signature)) return new SlackAnswer(StatusCodes.Status401Unauthorized);
        var call = SlackPayloads.Event(body);
        if (call is { Type: "url_verification", Challenge: { } challenge }) return new SlackAnswer(StatusCodes.Status200OK, challenge);
        if (call is not { Type: "event_callback", EventId: { } id, WorkspaceRef: { } workspace, EventType: { } type }) return new SlackAnswer(StatusCodes.Status400BadRequest);
        await inbound.AddAsync("EVENT", $"E:{workspace}:{id}", JsonSerializer.Serialize(call with { Type = type, Challenge = null }), clock.UtcNow, ct);
        return new SlackAnswer(StatusCodes.Status200OK);
    }

    public async Task<SlackAnswer> CommandAsync(string body, string? timestamp, string? signature, CancellationToken ct)
    {
        if (!options.Simulated || interactive is null) return new SlackAnswer(StatusCodes.Status404NotFound);
        if (!Signed(body, timestamp, signature)) return new SlackAnswer(StatusCodes.Status401Unauthorized);
        if (SlackInteractiveRules.Command(body) is not { } command) return new SlackAnswer(StatusCodes.Status400BadRequest);
        return new SlackAnswer(StatusCodes.Status200OK, Body: await interactive.CommandAsync(command, ct));
    }
}
