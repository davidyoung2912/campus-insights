namespace CampusInsights.Api.Mycroft.Hosting;

/// <summary>
/// Lets a demonstration reset (M7) stop the workers at a safe point. A worker enters before each tick and disposes what it gets back when the tick is over; while a reset runs, entering waits.
/// </summary>
public interface IDemoResetGate
{
    /// <summary>Waits while a reset is running, then counts one tick as running. Dispose the result when the tick ends.</summary>
    Task<IDisposable> EnterAsync(CancellationToken ct);
}

/// <summary>
/// The one gate (a singleton). <see cref="BeginAsync"/> closes it and waits, up to a limit, for the ticks already running to finish; <see cref="End"/> opens it. <see cref="Maintenance"/> is set only for the full
/// rebuild, and is what makes the API answer 503 to everything but the status and health routes.
/// </summary>
public sealed class DemoResetGate : IDemoResetGate
{
    private readonly object _lock = new();
    private TaskCompletionSource _open = Completed();
    private TaskCompletionSource _idle = Completed();
    private int _active;
    private bool _resetting;
    private bool _maintenance;

    private static TaskCompletionSource Completed()
    {
        var t = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        t.SetResult();
        return t;
    }

    private int _generation;

    /// <summary>Goes up by one each time a reset ends, so a worker that remembers a position in the data (the live hint stage) can tell the data was rebuilt under it and start again.</summary>
    public int Generation => Volatile.Read(ref _generation);

    public bool Resetting { get { lock (_lock) return _resetting; } }
    public bool Maintenance { get { lock (_lock) return _maintenance; } }

    public async Task<IDisposable> EnterAsync(CancellationToken ct)
    {
        while (true)
        {
            Task wait;
            lock (_lock)
            {
                if (!_resetting) { _active++; return new Tick(this); }
                wait = _open.Task;
            }
            await wait.WaitAsync(ct);
        }
    }

    /// <summary>Closes the gate. False when it was already closed (another reset is running). A tick that outlasts <paramref name="drain"/> is not waited for any longer.</summary>
    public async Task<bool> BeginAsync(bool maintenance, TimeSpan drain, CancellationToken ct)
    {
        Task idle;
        lock (_lock)
        {
            if (_resetting) return false;
            _resetting = true;
            _maintenance = maintenance;
            _open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_active == 0) _idle.TrySetResult();
            idle = _idle.Task;
        }
        try { await idle.WaitAsync(drain, ct); }
        catch (TimeoutException) { /* a stuck tick fails on its own once the data is gone */ }
        return true;
    }

    public void End()
    {
        lock (_lock)
        {
            _resetting = false;
            _maintenance = false;
            Interlocked.Increment(ref _generation);
            _open.TrySetResult();
        }
    }

    private void Leave()
    {
        lock (_lock)
        {
            _active--;
            if (_active == 0 && _resetting) _idle.TrySetResult();
        }
    }

    private sealed class Tick(DemoResetGate gate) : IDisposable
    {
        private int _done;
        public void Dispose() { if (Interlocked.Exchange(ref _done, 1) == 0) gate.Leave(); }
    }
}
