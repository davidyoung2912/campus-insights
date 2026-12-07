namespace CampusInsights.Api.Domain;

/// <summary>The one source of "now" for the API. Tests pin it. The seeded data is "as of" 2026-12-01; business as-of dates come from the data, not from this clock.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
