namespace CampusInsights.Api.Domain;

/// <summary>The one source of "now" for the API. Tests pin it. The seeded data is "as of" 2026-12-01; business as-of dates come from the data, not from this clock.</summary>
public interface IClock
{
    DateTime UtcNow { get; }

    /// <summary>
    /// The business date the figures are worked out for. It is the real date unless the demonstration date has been moved. Sign-in, access expiry, audit and notification
    /// times always use <see cref="UtcNow"/>, which never moves.
    /// </summary>
    DateOnly Today => DateOnly.FromDateTime(UtcNow);
}

/// <summary>The moved demonstration date, if any. One for the whole demonstration, held in memory, so an API restart returns to the real date.</summary>
public sealed class DemoDate
{
    /// <summary>The dates the synthetic data covers.</summary>
    public static readonly DateOnly Earliest = new(2026, 12, 1);
    public static readonly DateOnly Latest = new(2027, 9, 30);

    private int _dayNumber;

    public DateOnly? Value => Volatile.Read(ref _dayNumber) is var n && n > 0 ? DateOnly.FromDayNumber(n) : null;
    public void Set(DateOnly? date) => Volatile.Write(ref _dayNumber, date?.DayNumber ?? 0);
}

public sealed class SystemClock(DemoDate demo) : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => demo.Value ?? DateOnly.FromDateTime(DateTime.UtcNow);
}
