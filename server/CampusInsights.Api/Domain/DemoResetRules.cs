using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>One step of the reset manifest (db/reset-manifest.json): a script file and what kind of step it is.</summary>
public sealed record ResetStep(string File, string Kind);

/// <summary>One batch of a script, run <see cref="Repeat"/> times (a <c>GO 5</c> line).</summary>
public sealed record SqlBatch(string Text, int Repeat);

/// <summary>Why a reset was refused. Kind says which answer the caller gets: a switched-off or wrong-database reset is a conflict, a wrong phrase is a validation error.</summary>
public sealed record ResetRefusal(string Kind, string Message)
{
    public const string Disabled = "DISABLED";
    public const string WrongDatabase = "WRONG_DATABASE";
    public const string WrongPhrase = "WRONG_PHRASE";
}

/// <summary>
/// The pure rules of the in-app demonstration reset (Mycroft M7, docs/mycroft-plan.md section 9): the typed phrases, the guard order, reading the shared manifest and splitting a script into batches
/// the way sqlcmd does. Nothing here touches a database.
/// </summary>
public static class DemoResetRules
{
    public const string FullPhrase = "RESET DEMONSTRATION";
    public const string MycroftPhrase = "RESET MYCROFT";

    /// <summary>The database name the scripts accept without the extended-property mark (the same rule as db/00-drop-all.sql).</summary>
    public const string DatabaseName = "CampusInsights";

    /// <summary>After a reset ends, the next one waits this long. Starting value, untuned.</summary>
    public const int CooldownSeconds = 60;

    /// <summary>How long the workers get to finish the tick they are in before the reset starts anyway. Starting value, untuned.</summary>
    public const int DrainSeconds = 15;

    public static class Kinds
    {
        public const string Drop = "drop";
        public const string Schema = "schema";
        public const string Seed = "seed";
        public const string Verify = "verify";
        public const string Capture = "capture";
        public const string Roles = "roles";
    }

    /// <summary>The guards, in the order the plan lists them. Null means every guard holds.</summary>
    public static ResetRefusal? Refusal(bool enabled, string databaseName, bool marked, string? typed, string expectedPhrase)
    {
        if (!enabled) return new(ResetRefusal.Disabled, "Resetting the demonstration data is switched off on this server (Demo:ResetEnabled).");
        if (!marked && !string.Equals(databaseName, DatabaseName, StringComparison.OrdinalIgnoreCase))
            return new(ResetRefusal.WrongDatabase, "This database is not a Campus Insights demonstration database, so it will not be reset.");
        if (!string.Equals(typed?.Trim(), expectedPhrase, StringComparison.Ordinal))
            return new(ResetRefusal.WrongPhrase, $"Type {expectedPhrase} to confirm.");
        return null;
    }

    /// <summary>Seconds still to wait before another reset may start; 0 when it may.</summary>
    public static int CooldownRemaining(DateTime? lastEndedUtc, DateTime nowUtc)
    {
        if (lastEndedUtc is null) return 0;
        var left = CooldownSeconds - (int)Math.Floor((nowUtc - lastEndedUtc.Value).TotalSeconds);
        return Math.Max(0, left);
    }

    public static IReadOnlyList<ResetStep> ParseManifest(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var steps = new List<ResetStep>();
        foreach (var s in doc.RootElement.GetProperty("steps").EnumerateArray())
            steps.Add(new ResetStep(s.GetProperty("file").GetString() ?? "", s.GetProperty("kind").GetString() ?? ""));
        return steps;
    }

    /// <summary>
    /// The steps the API runs. The verify script only prints results for a person to read, so it is left out; the roles script needs rights to create database roles, so it runs only when asked
    /// (<c>Demo:ResetIncludeRoles</c>). Everything else runs in the manifest's order.
    /// </summary>
    public static IReadOnlyList<ResetStep> Plan(IReadOnlyList<ResetStep> manifest, bool includeRoles) =>
        manifest.Where(s => s.Kind != Kinds.Verify && (includeRoles || s.Kind != Kinds.Roles)).ToList();

    private static readonly Regex GoLine = new(@"^\s*GO(?:\s+(?<n>\d+))?\s*(?:--.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Directive = new(@"^\s*:(r|setvar|on|out|connect|exit|quit|ed|error|reset|list|listvar|serverlist|perftrace|xml|help)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <summary>A sqlcmd-only directive (<c>:r</c>, <c>:setvar</c>, <c>:on error</c>...) the in-app runner cannot honour; the first one found, or null.</summary>
    public static string? DirectiveIn(string script)
    {
        var m = Directive.Match(script);
        return m.Success ? m.Value.Trim() : null;
    }

    /// <summary>Splits a script on lines that are only <c>GO</c> (optionally with a count or a trailing comment), as sqlcmd does. A <c>GO</c> inside a line of other text, a comment line or a word such as GOTO is not a separator.</summary>
    public static IReadOnlyList<SqlBatch> SplitBatches(string script)
    {
        var batches = new List<SqlBatch>();
        var current = new System.Text.StringBuilder();
        void Flush(int repeat)
        {
            var text = current.ToString();
            current.Clear();
            if (text.Trim().Length > 0) batches.Add(new SqlBatch(text, repeat));
        }
        foreach (var line in script.TrimStart((char)0xFEFF).Split('\n'))
        {
            var clean = line.TrimEnd('\r');
            var m = GoLine.Match(clean);
            if (m.Success) Flush(m.Groups["n"].Success ? Math.Max(1, int.Parse(m.Groups["n"].Value)) : 1);
            else current.Append(clean).Append('\n');
        }
        Flush(1);
        return batches;
    }
}
