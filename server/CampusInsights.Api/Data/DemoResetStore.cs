using System.Reflection;
using CampusInsights.Api.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

/// <summary>What the reset runner needs to know about the database it is about to rebuild.</summary>
public sealed record ResetTarget(string DatabaseName, bool Marked);

/// <summary>The reset's script files: the manifest and each file it names, embedded in the assembly at build time from db/ so the API and db/reset-db.ps1 run the same files.</summary>
public interface IResetScripts
{
    string Manifest();
    /// <summary>The text of a manifest file; null when it is not embedded.</summary>
    string? Script(string file);
}

public sealed class EmbeddedResetScripts : IResetScripts
{
    private const string Prefix = "demo-reset/";
    private static readonly Assembly Source = typeof(EmbeddedResetScripts).Assembly;

    public string Manifest() => Read("reset-manifest.json") ?? throw new InvalidOperationException("The reset manifest is not embedded in this build.");
    public string? Script(string file) => Read(file);

    private static string? Read(string file)
    {
        using var stream = Source.GetManifestResourceStream(Prefix + file);
        if (stream is null) return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

/// <summary>Runs reset scripts against the database. Its own connection string (<c>Demo:ResetConnectionString</c>) may name a more privileged login than the API normally uses.</summary>
public interface IResetExecutor
{
    Task<ResetTarget> InspectAsync(CancellationToken ct);
    /// <summary>Runs one script file, batch by batch, on one connection (so a SET in one batch holds for the next, as it does in sqlcmd). Throws on the first error.</summary>
    Task RunScriptAsync(string name, string script, CancellationToken ct);
    /// <summary>Drops every pooled connection, so none of them carries a plan or a session from before the rebuild.</summary>
    void ClearPools();
}

public sealed class SqlResetExecutor(string connectionString) : IResetExecutor
{
    /// <summary>The seed is one large transaction; this is the longest any batch may run.</summary>
    private const int CommandTimeoutSeconds = 1800;

    public async Task<ResetTarget> InspectAsync(CancellationToken ct)
    {
        await using var c = new SqlConnection(connectionString);
        await c.OpenAsync(ct);
        var row = await c.QuerySingleAsync<(string Name, bool Marked)>(new CommandDefinition("""
            SELECT DB_NAME() AS Name, CAST(CASE WHEN EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase') THEN 1 ELSE 0 END AS BIT) AS Marked
            """, cancellationToken: ct));
        return new ResetTarget(row.Name, row.Marked);
    }

    public async Task RunScriptAsync(string name, string script, CancellationToken ct)
    {
        await using var c = new SqlConnection(connectionString);
        await c.OpenAsync(ct);
        // The scripts are written for sqlcmd -I, which turns QUOTED_IDENTIFIER on (SqlClient does by default).
        foreach (var batch in DemoResetRules.SplitBatches(script))
            for (var i = 0; i < batch.Repeat; i++)
            {
                await using var cmd = c.CreateCommand();
                cmd.CommandText = batch.Text;
                cmd.CommandTimeout = CommandTimeoutSeconds;
                await cmd.ExecuteNonQueryAsync(ct);
            }
    }

    public void ClearPools() => SqlConnection.ClearAllPools();
}

/// <summary>What the reset writes into the new database, and the Mycroft-only wipe.</summary>
public interface IDemoResetStore
{
    /// <summary>Records a finished full reset in <c>mycroft.DemoReset</c> (the table was rebuilt by the reset itself, so this is the new database's first row).</summary>
    Task RecordAsync(string statusCode, string? stepCode, int stepsDone, int stepsTotal, string? failureText, DateTime startedUtc, DateTime completedUtc, CancellationToken ct);
    /// <summary>Clears what Mycroft has captured, evaluated, found and told people, in one transaction. Registries, rules, settings, checkpoints and the Simulator's own history stay.</summary>
    Task<MycroftStateCleared> ClearMycroftStateAsync(CancellationToken ct);
}

public sealed record MycroftStateCleared(int Findings, int Events);

public sealed class DapperDemoResetStore(IDbConnectionFactory db) : IDemoResetStore
{
    public async Task RecordAsync(string statusCode, string? stepCode, int stepsDone, int stepsTotal, string? failureText, DateTime startedUtc, DateTime completedUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO mycroft.DemoReset(StartedByUserKey, StartedAtUtc, CompletedAtUtc, StatusCode, StepCode, StepsDone, StepsTotal, FailureText)
            VALUES(NULL, @startedUtc, @completedUtc, @statusCode, @stepCode, @stepsDone, @stepsTotal, @failureText)
            """, new { startedUtc, completedUtc, statusCode, stepCode, stepsDone, stepsTotal, failureText }, cancellationToken: ct));
    }

    public async Task<MycroftStateCleared> ClearMycroftStateAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        async Task<int> Run(string sql) => await c.ExecuteAsync(new CommandDefinition(sql, transaction: tx, cancellationToken: ct));
        // Children before parents. The bell items Mycroft made are removed with the deliveries that point at them.
        await Run("DELETE FROM mycroft.NotificationDelivery");
        await Run("DELETE d FROM comm.Delivery d JOIN comm.Event e ON e.EventKey = d.EventKey WHERE e.SourceAppCode = N'MYCROFT'");
        // Slack cards point at those events, and replies and rewrites reuse them.
        await Run("DELETE o FROM comm.SlackOutbox o JOIN comm.Event e ON e.EventKey = o.EventKey WHERE e.SourceAppCode = N'MYCROFT'");
        await Run("DELETE FROM comm.SlackMessageReference WHERE SubjectTypeCode = N'FINDING'");
        await Run("DELETE FROM comm.Event WHERE SourceAppCode = N'MYCROFT'");
        await Run("DELETE FROM app.AppNotification WHERE NotificationTypeCode = N'MYCROFT_FINDING'");
        await Run("DELETE FROM mycroft.FindingNarrative");
        await Run("DELETE FROM mycroft.AiRun");
        await Run("DELETE FROM mycroft.FindingNote");
        // Conversations on the findings go with them.
        const string findingMessages = "SELECT m.MessageKey FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey = m.ThreadKey WHERE t.SubjectTypeCode = N'FINDING'";
        await Run("DELETE FROM comm.ThreadRead WHERE ThreadKey IN(SELECT ThreadKey FROM comm.Thread WHERE SubjectTypeCode = N'FINDING')");
        await Run($"DELETE FROM comm.Reaction WHERE MessageKey IN({findingMessages})");
        await Run($"DELETE FROM comm.Mention WHERE MessageKey IN({findingMessages})");
        await Run($"DELETE FROM comm.MessageRevision WHERE MessageKey IN({findingMessages})");
        await Run($"UPDATE comm.Message SET ParentMessageKey = NULL WHERE MessageKey IN({findingMessages})");
        await Run($"DELETE FROM comm.Message WHERE MessageKey IN({findingMessages})");
        await Run("DELETE FROM comm.Thread WHERE SubjectTypeCode = N'FINDING'");
        await Run("DELETE FROM mycroft.FindingInteraction");
        await Run("DELETE FROM mycroft.FindingAudience");
        await Run("DELETE FROM mycroft.FindingEvidence");
        await Run("DELETE FROM mycroft.FindingHistory");
        await Run("DELETE FROM mycroft.EvaluationRun");
        await Run("UPDATE mycroft.Finding SET ParentFindingKey = NULL WHERE ParentFindingKey IS NOT NULL");
        var findings = await Run("DELETE FROM mycroft.Finding");
        await Run("DELETE FROM mycroft.EvaluationQueue");
        await Run("DELETE FROM mycroft.EventProcessing");
        var events = await Run("DELETE FROM mycroft.EventInbox");
        await Run("DELETE FROM mycroft.EventQuarantine");
        await Run("DELETE FROM mycroft.ChangeFeed");
        await tx.CommitAsync(ct);
        return new MycroftStateCleared(findings, events);
    }
}
