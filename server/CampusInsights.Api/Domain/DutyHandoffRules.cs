namespace CampusInsights.Api.Domain;

/// <summary>
/// Passing an item to a duty from any staff app (RSP-08). The person who receives it accepts, finishes or returns it; the sender only sees where it has got to. Pure.
/// </summary>
public static class DutyHandoffRules
{
    public const string Insights = "INSIGHTS";
    public const string LivingTeam = "LIVING_TEAM";
    public const string LeasingTeam = "LEASING_TEAM";

    public const string Sent = "SENT";
    public const string Accepted = "ACCEPTED";
    public const string Done = "DONE";
    public const string Returned = "RETURNED";

    public const string Accept = "ACCEPT";
    public const string Finish = "DONE";
    public const string Return = "RETURN";

    public const int MinText = 10, MaxText = 300;
    /// <summary>How long a finished or returned item stays in the sender's inbox. Starting value, untuned.</summary>
    public const int ResultDays = 7;

    public static string? Text(string? text) => text?.Trim() is { Length: >= MinText and <= MaxText } t ? t : null;

    /// <summary>The state an item moves to, or null when the step is not open from where it is.</summary>
    public static string? Next(string status, string action) => (status, action) switch
    {
        (Sent, Accept) => Accepted,
        (Accepted, Finish) => Done,
        (Sent or Accepted, Return) => Returned,
        _ => null,
    };

    /// <summary>Where the sender's notice opens.</summary>
    public static string SenderRoute(string sourceApp) => sourceApp switch { LivingTeam => "/living/team", LeasingTeam => "/leasing", _ => "/work" };
}
