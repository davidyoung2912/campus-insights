using CampusInsights.Api.Mycroft.Capture;

namespace CampusInsights.Api.Mycroft;

/// <summary>
/// Configuration under <c>Mycroft</c>. <see cref="Enabled"/> is the master switch (the tests turn it off, like <c>Jobs:*</c>). Starting values are the demonstration's and untuned
/// (production polls every 5 to 15 seconds, plan section 5.1).
/// </summary>
public sealed class MycroftOptions
{
    public const string Section = "Mycroft";
    public bool Enabled { get; set; } = true;
    public CaptureOptions Capture { get; set; } = new();
    public RuleOptions Rules { get; set; } = new();
    public SimulatorOptions Simulator { get; set; } = new();
    public LiveOptions Live { get; set; } = new();
}

/// <summary>How often the delivery stage pushes new change-feed rows to connected browsers (M5). Starting value for the demonstration, untuned.</summary>
public sealed class LiveOptions
{
    public int PollMs { get; set; } = 700;
}

/// <summary>The demonstration Simulator (M4). It changes demonstration facts through four stored procedures, so it is on only where the demonstration database is (default true here, set false elsewhere).</summary>
public sealed class SimulatorOptions
{
    public bool Enabled { get; set; } = true;
}

/// <summary>How often the planner and evaluator stages look for work (M3). Starting values for the demonstration, untuned.</summary>
public sealed class RuleOptions
{
    public int PlannerPollMs { get; set; } = 1000;
    public int EvaluatorPollMs { get; set; } = 1000;
}

public sealed class CaptureOptions
{
    /// <summary><c>Simulated</c> (the demonstration) or <c>Cdc</c> (real SQL Server change data capture; not yet verified against a live instance).</summary>
    public string Provider { get; set; } = "Simulated";
    public int PollMs { get; set; } = 2000;
    /// <summary>Most change rows read from one instance in one read.</summary>
    public int BatchSize { get; set; } = 500;
    /// <summary>Most reads for one instance in one cycle, so a large backlog does not starve the other instances.</summary>
    public int MaxReadsPerCycle { get; set; } = 20;
    /// <summary>How often the simulated capture agent advances its watermark.</summary>
    public int AgentTickMs { get; set; } = 1500;
    public int LeaseSeconds { get; set; } = 30;

    public bool IsSimulated => !string.Equals(Provider, "Cdc", StringComparison.OrdinalIgnoreCase);
    public string ProviderCode => IsSimulated ? CaptureProviders.Simulated : CaptureProviders.SqlCdc;
}
