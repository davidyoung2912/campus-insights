namespace CampusInsights.Api.Mycroft.Hosting;

/// <summary>
/// Lets a demonstration reset (M7) stop the workers at a safe point. Every worker asks before each tick. Until M7 it is a no-op.
/// </summary>
public interface IDemoResetGate
{
    /// <summary>Completes at once when nothing is resetting, and when the reset is over otherwise.</summary>
    Task WaitWhileResettingAsync(CancellationToken ct);
}

public sealed class NoOpDemoResetGate : IDemoResetGate
{
    public Task WaitWhileResettingAsync(CancellationToken ct) => Task.CompletedTask;
}
