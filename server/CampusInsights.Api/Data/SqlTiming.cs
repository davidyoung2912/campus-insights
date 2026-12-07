using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

/// <summary>
/// How much SQL one API request used: the time the server spent running commands and the number of server round trips. The request timing middleware opens one per request
/// (<see cref="Begin"/>); every connection opened while it is current adds its figures when it is disposed. No SQL text and no parameter value is recorded.
/// </summary>
public sealed class SqlTiming
{
    private static readonly AsyncLocal<SqlTiming?> Ambient = new();
    private long _ms;
    private long _calls;

    public static SqlTiming? Current => Ambient.Value;
    public long Milliseconds => Interlocked.Read(ref _ms);
    public long Calls => Interlocked.Read(ref _calls);

    public static SqlTiming Begin() => Ambient.Value = new SqlTiming();

    public void Add(long ms, long calls)
    {
        Interlocked.Add(ref _ms, ms);
        Interlocked.Add(ref _calls, calls);
    }
}

/// <summary>
/// A connection that reads SqlClient's own statistics (execution time and round trips) when it is disposed and adds them to the request's <see cref="SqlTiming"/>. Everything
/// else is handed to the real connection, so Dapper and transactions behave as before.
/// </summary>
public sealed class TimedConnection : DbConnection
{
    private readonly SqlConnection _inner;
    private readonly SqlTiming? _timing;
    private bool _reported;

    public TimedConnection(SqlConnection inner, SqlTiming? timing)
    {
        _inner = inner;
        _timing = timing;
        if (timing is not null) inner.StatisticsEnabled = true;
    }

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get => _inner.ConnectionString; set => _inner.ConnectionString = value; }
    public override string Database => _inner.Database;
    public override string DataSource => _inner.DataSource;
    public override string ServerVersion => _inner.ServerVersion;
    public override ConnectionState State => _inner.State;
    public override void ChangeDatabase(string databaseName) => _inner.ChangeDatabase(databaseName);
    public override void Close() { Report(); _inner.Close(); }
    public override void Open() => _inner.Open();
    public override Task OpenAsync(CancellationToken cancellationToken) => _inner.OpenAsync(cancellationToken);
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => _inner.BeginTransaction(isolationLevel);
    protected override DbCommand CreateDbCommand() => _inner.CreateCommand();

    private void Report()
    {
        if (_reported || _timing is null) return;
        _reported = true;
        var stats = _inner.RetrieveStatistics();
        _timing.Add(stats["ExecutionTime"] is long ms ? ms : 0, stats["ServerRoundtrips"] is long calls ? calls : 0);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Report();
            _inner.Dispose();
        }
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        Report();
        await _inner.DisposeAsync();
        await base.DisposeAsync();
    }
}
