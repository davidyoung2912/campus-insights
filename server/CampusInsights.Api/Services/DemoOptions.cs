namespace CampusInsights.Api.Services;

/// <summary>
/// Configuration under <c>Demo</c>. <see cref="ResetEnabled"/> is off unless set, and is set in the demonstration environment only. <c>Demo:ResetConnectionString</c> (user-secrets or an environment
/// variable, never git) may name a login allowed to drop and create objects when the API's own is not.
/// </summary>
public sealed class DemoOptions
{
    public const string Section = "Demo";
    public bool ResetEnabled { get; set; }
    /// <summary>Run db/03-roles.sql too. Off by default: it needs rights to create database roles, which a shared host does not give.</summary>
    public bool ResetIncludeRoles { get; set; }
}
