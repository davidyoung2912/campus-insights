namespace CampusInsights.Api.Domain;

/// <summary>
/// Slack is on only as a simulation (SIM-02): `Slack:Mode` = Simulated. Anything else turns it off, because there is no real adapter in this build.
/// </summary>
public sealed record SlackOptions(bool Simulated, string AppBaseUrl)
{
    /// <summary>Signs and checks inbound calls (SLK-030). From user-secrets (<c>Slack:SigningSecret</c>); a simulation without one makes its own for the life of the process.</summary>
    public string SigningSecret { get; init; } = "";

    public const string SimulatedMode = "Simulated";
    public static readonly SlackOptions Off = new(false, "");

    public static SlackOptions From(string? mode, string? appBaseUrl, string? signingSecret = null)
    {
        var simulated = string.Equals(mode, SimulatedMode, StringComparison.OrdinalIgnoreCase);
        var secret = !string.IsNullOrEmpty(signingSecret) ? signingSecret
            : simulated ? Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)) : "";
        return new SlackOptions(simulated, appBaseUrl ?? "") { SigningSecret = secret };
    }
}
