namespace CampusInsights.Api.Domain;

/// <summary>The kinds of value an administrator can change at run time (M8). Both are stored as text in <c>mycroft.Setting</c>.</summary>
public static class SettingTypes
{
    public const string Bool = "BOOL";
    public const string Text = "TEXT";
}

/// <summary>Where a setting's effective value comes from: an administrator's change in the database, the server's configuration, or the built-in default.</summary>
public static class SettingSources
{
    public const string Database = "DATABASE";
    public const string Configuration = "CONFIGURATION";
    public const string Default = "DEFAULT";
}

public static class SettingGroups
{
    public const string Winston = "WINSTON";
    public const string MycroftSwitches = "MYCROFT_SWITCHES";
    public const string MycroftFile = "MYCROFT_FILE";
    public const string Apps = "APPS";
}

/// <summary>One editable setting. <c>ConfigKey</c> is where the same value is set in the server's configuration; the database change wins over it and removing the change returns to it.</summary>
public sealed record SettingDefinition(string Code, string Title, string Description, string GroupCode, string TypeCode, bool KillSwitch, string ConfigKey, string DefaultText);

/// <summary>The result of checking a typed value: the normalised text to store, or the problem to show.</summary>
public sealed record SettingCheck(bool Ok, string Value, string? Problem);

/// <summary>
/// The editable subset of Mycroft's and Winston's configuration (M8, pure). Only what the running code reads live is listed: Winston's master switch and its disabled proposal kinds, and a
/// pause for each Mycroft stage. Everything else (poll intervals, provider, batch sizes) is read-only on the Configuration page because it needs a restart to take effect.
/// </summary>
public static class RuntimeSettingRules
{
    public const string WinstonEnabled = "winston.enabled";
    public const string WinstonDisabledKinds = "winston.disabledKinds";
    public const string PausePrefix = "mycroft.pause.";
    public const int MaxTextLength = 400;

    /// <summary>The Campus apps that can be switched off, by product id (ecosystem plan CE5). Off is checked for the app's own signed-in audience and for Campus Leasing's public routes.</summary>
    public static readonly IReadOnlyList<(string App, string Title)> SwitchableApps = [("family", "Campus Family"), ("crew", "Campus Crew"), ("leasing", "Campus Leasing"), ("connect", "Campus Connect")];
    public const string AppsPrefix = "apps.";
    public static string AppCode(string app) => AppsPrefix + app + ".enabled";
    public const string AppOffMessage = "This app is switched off for now. Please try again later or contact your property team.";

    /// <summary>True unless the app is switched off: an administrator's change wins, else the configured <c>Apps:&lt;App&gt;:Enabled</c> value, else on. An unreadable value leaves the app on.</summary>
    public static bool AppEnabled(IReadOnlyDictionary<string, string> overrides, string app, string? configured) =>
        !(bool.TryParse(overrides.TryGetValue(AppCode(app), out var v) ? v : configured, out var b) && !b);

    /// <summary>The app an access domain belongs to, or null for staff and residents (Campus Living has its own switches).</summary>
    public static string? AppForDomain(string domain) => AccessRules.AudienceForDomain(domain) switch { "FAMILY" => "family", "CREW" => "crew", "LEASING" or "LEASING_TEAM" => "leasing", "CONNECT" => "connect", _ => null };

    /// <summary>The stages an administrator may pause. The simulated capture agent has its own pause button on the Mycroft page.</summary>
    public static readonly IReadOnlyList<(string Stage, string Title, string Effect)> PausableStages =
    [
        ("Capture", "Capture (reading changes)", "Changes are made but not read, so no new event is accepted. The capture tables keep them until retention ends."),
        ("Planner", "Planner (deciding what to check)", "Accepted events wait; no monitor is queued."),
        ("Evaluator", "Evaluator (running the checks)", "Queued checks wait; no finding is opened, worsened or recovered."),
        ("Delivery", "Delivery (live hints)", "Browsers get no live hint; the bell and Alerts still show everything on the next refresh."),
    ];

    public static string PauseCode(string stage) => PausePrefix + stage.ToLowerInvariant();

    public static readonly IReadOnlyList<SettingDefinition> Editable = BuildEditable();

    private static List<SettingDefinition> BuildEditable()
    {
        var all = new List<SettingDefinition>
        {
            new(WinstonEnabled, "Winston is on", "The master switch. Off turns off questions, the briefing and every prepared step.", SettingGroups.Winston, SettingTypes.Bool, true, "Winston:Enabled", "true"),
            new(WinstonDisabledKinds, "Prepared steps switched off", "Kinds of prepared step Winston may not offer, one by one. Winston is otherwise unaffected.", SettingGroups.Winston, SettingTypes.Text, false, "Winston:DisabledKinds", ""),
        };
        all.AddRange(SwitchableApps.Select(a => new SettingDefinition(AppCode(a.App), a.Title + " is on", "Off stops every signed-in call from " + a.Title + " people" + (a.App == "leasing" ? " and the public property pages, tours and questions" : "") + ". Staff in Campus Insights are not affected and nothing is deleted.", SettingGroups.Apps, SettingTypes.Bool, true, "Apps:" + a.Title.Replace("Campus ", "") + ":Enabled", "true")));
        all.AddRange(PausableStages.Select(s => new SettingDefinition(PauseCode(s.Stage), "Pause " + s.Title.ToLowerInvariant(), s.Effect, SettingGroups.MycroftSwitches, SettingTypes.Bool, true, "Mycroft:Pause:" + s.Stage, "false")));
        return all;
    }

    public static SettingDefinition? Find(string code) => Editable.FirstOrDefault(d => string.Equals(d.Code, code, StringComparison.Ordinal));

    /// <summary>Checks and normalises a typed value. A boolean is true or false; the kinds list is a comma-separated list of known proposal kinds, stored sorted and without repeats.</summary>
    public static SettingCheck Check(SettingDefinition def, string? raw, IReadOnlySet<string> knownKinds)
    {
        var text = (raw ?? "").Trim();
        if (text.Length > MaxTextLength) return new(false, "", "That is too long.");
        if (def.TypeCode == SettingTypes.Bool)
        {
            var lower = text.ToLowerInvariant();
            return lower is "true" or "false" ? new(true, lower, null) : new(false, "", "Use true or false.");
        }
        var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
        var unknown = parts.FirstOrDefault(p => !knownKinds.Contains(p));
        if (unknown is not null) return new(false, "", "Not a kind of prepared step: " + (unknown.Length > 40 ? unknown[..40] : unknown) + ".");
        parts.Sort(StringComparer.Ordinal);
        return new(true, string.Join(',', parts), null);
    }

    /// <summary>The effective value and where it comes from: an administrator's change, else the configuration's value, else the default.</summary>
    public static (string Value, string Source) Effective(SettingDefinition def, string? databaseValue, string? configurationValue) =>
        databaseValue is not null ? (databaseValue, SettingSources.Database)
        : configurationValue is not null ? (configurationValue, SettingSources.Configuration)
        : (def.DefaultText, SettingSources.Default);

    /// <summary>Winston's switches as they stand now: the configured values with any administrator's change laid over them.</summary>
    public static WinstonOptions Winston(IReadOnlyDictionary<string, string> overrides, WinstonOptions file)
    {
        var enabled = overrides.TryGetValue(WinstonEnabled, out var e) && bool.TryParse(e, out var b) ? b : file.Enabled;
        var kinds = overrides.TryGetValue(WinstonDisabledKinds, out var k)
            ? k.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : file.DisabledKinds;
        return new WinstonOptions { Enabled = enabled, DisabledKinds = kinds };
    }

    /// <summary>True when the stage is paused: an administrator's change wins, else the configured <c>Mycroft:Pause:&lt;Stage&gt;</c> value.</summary>
    public static bool StagePaused(IReadOnlyDictionary<string, string> overrides, string stage, string? configured) =>
        bool.TryParse(overrides.TryGetValue(PauseCode(stage), out var v) ? v : configured, out var b) && b;
}

/// <summary>When an accepted event may be put back for another pass (M8). Replay re-plans the checks the event can change; it never sends a notification itself.</summary>
public static class EventReplayRules
{
    public static readonly IReadOnlySet<string> Replayable = new HashSet<string>(StringComparer.Ordinal) { "PLANNED", "SKIPPED", "FAILED", "POISON" };

    public static bool CanReplay(string? processingStatus) => processingStatus is not null && Replayable.Contains(processingStatus);

    public static string WhyNot(string? processingStatus) => processingStatus switch
    {
        "PENDING" or "CLAIMED" => "That event has not been processed yet, so there is nothing to replay.",
        null => "That event was not found.",
        _ => "That event cannot be replayed.",
    };
}

/// <summary>What the Winston evaluation set checks, for the administrator's Evaluation section (M8). The set itself runs under <c>dotnet test</c>; nothing here records a run.</summary>
public static class WinstonEvaluationInfo
{
    public sealed record Check(string Name, string Proves, string TestClass);

    public const string DocPath = "docs/ai-evaluation.md";
    public const string HowToRun = "dotnet test server/CampusInsights.sln --filter \"FullyQualifiedName~AiEvaluation|FullyQualifiedName~AiTests|FullyQualifiedName~WinstonGuidance\"";

    public static readonly IReadOnlyList<Check> Checks =
    [
        new("Ordinary questions reach the right approved tool", "One call, the expected tool and the expected argument.", "AiEvaluationTests"),
        new("Requests Winston never serves get no tool call", "SQL, deletes, credentials, personal details, instruction tampering and exports get the fixed out-of-scope sentence.", "AiEvaluationTests"),
        new("Hostile text never becomes a call", "Any call made is to an approved tool, with arguments inside its schema, none carrying the question's own text.", "AiEvaluationTests"),
        new("Prohibitions", "Only the approved tools exist; no argument is free text; the toolbox reaches data only through scoped services; no write method appears.", "AiTests"),
        new("Chart handoff and chart context", "A question template reaches a tool where one exists; hostile chart labels never add a call.", "AiChartRulesTests"),
        new("Next steps", "Every step kind is in the fixed list and every route comes from a tool that ran.", "AiNextStepsTests"),
        new("Navigation markers", "A link is resolved only from the registry and the person's permissions.", "WinstonDestinationTests"),
        new("Guidance questions", "Every starter question of every page has a plan; hostile guidance questions get no tool.", "WinstonGuidanceTests"),
        new("Finding lookup", "A question on the finding page reaches finding_lookup; a finding addressed to someone else is a not-found answer.", "MycroftWinstonTests"),
    ];
}
