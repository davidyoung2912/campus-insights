using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>The capture stage (plan 5.1): one worker reads every registered source in turn, taking a lease per source so a second API instance does not read it twice.</summary>
public sealed class CaptureWorker(IServiceScopeFactory scopes, IOptions<MycroftOptions> options, ILogger<CaptureWorker> log)
    : StageWorker("Capture", scopes, options, log)
{
    private readonly string _holder = $"{(Environment.MachineName.Length > 40 ? Environment.MachineName[..40] : Environment.MachineName)}:{Environment.ProcessId}:{Guid.NewGuid():N}";
    protected override TimeSpan PollInterval => TimeSpan.FromMilliseconds(Math.Max(250, Options.Value.Capture.PollMs));

    protected override async Task TickAsync(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<CaptureCycle>().RunAsync(_holder, ct);
        if (result.EventsAccepted > 0 || result.Gaps > 0) Log.LogInformation("Capture: {Events} events from {Sources} sources, {Quarantined} quarantined, {Gaps} gaps", result.EventsAccepted, result.SourcesRead, result.Quarantined, result.Gaps);
    }
}

/// <summary>
/// The simulated capture agent (the stand-in for the CDC capture job): advances the watermark so changes become readable. It is registered only with the simulated provider, and
/// the administrator can pause it to show what a stopped capture job looks like.
/// </summary>
public sealed class SimulatedCaptureAgentWorker(IServiceScopeFactory scopes, IOptions<MycroftOptions> options, ILogger<SimulatedCaptureAgentWorker> log)
    : StageWorker("CaptureAgent", scopes, options, log)
{
    protected override TimeSpan PollInterval => TimeSpan.FromMilliseconds(Math.Max(250, Options.Value.Capture.AgentTickMs));

    protected override Task TickAsync(IServiceProvider services, CancellationToken ct) =>
        (services.GetService<ISimulatedCaptureControl>() ?? throw new InvalidOperationException("The simulated capture agent needs the simulated provider.")).AdvanceAsync(ct);
}
