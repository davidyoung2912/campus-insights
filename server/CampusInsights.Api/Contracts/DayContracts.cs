namespace CampusInsights.Api.Contracts;

public sealed record DayPlace(Guid Id, string Name);
public sealed record DayChoice(string Code, string Label);
public sealed record DayPerson(Guid Id, string Name);

public sealed record DayArrivals(int Booked, int Arrived);
public sealed record DayTour(TimeOnly Time, int Visitors);
public sealed record DayWork(string Code, string Priority, string Category, string Summary, string? VendorStatus);
public sealed record DayVisit(string WorkOrderCode, string Window, string Status, int StartMinute = 0, int EndMinute = 0);
public sealed record DayDeadline(string Title, DateOnly DueDate, bool Overdue);
public sealed record DayCover(string AwayName, string CoverName, DateOnly Until);

public sealed record DayEntryData(Guid Id, string Type, string DutyCode, string DutyLabel, string? UnitCode, string Text, DateOnly DueDate, string ByName, DateTime CreatedAtUtc,
    string? ToName, string? AcknowledgedByName, DateTime? AcknowledgedAtUtc, bool Done, bool Overdue, bool CanAcknowledge);
public sealed record DayCheck(Guid Id, string Title, string Cadence, string DutyCode, string DutyLabel, bool Ticked, string? TickedByName, DateOnly? MissedDate);

/// <summary>The morning board for one property (DAY-01): read from records, nothing typed to make it.</summary>
public sealed record DayBoard(Guid PropertyId, string PropertyName, DateOnly Date, IReadOnlyList<DayPlace> Properties, bool CanWrite,
    DayArrivals Arrivals, IReadOnlyList<DayTour> Tours, IReadOnlyList<DayWork> Urgent, IReadOnlyList<DayVisit> Visits, IReadOnlyList<DayDeadline> Deadlines, IReadOnlyList<DayCover> Cover,
    IReadOnlyList<DayEntryData> Entries, IReadOnlyList<DayCheck> Checks, IReadOnlyList<DayChoice> Duties, IReadOnlyList<DayChoice> EntryTypes, IReadOnlyList<DayPerson> People);

public sealed record DayEntryRequest(Guid PropertyId, string? Type, string? DutyCode, string? UnitCode, string? Text, DateOnly? DueDate);
public sealed record DayPassRequest(string? DutyCode, Guid? UserId);
public sealed record DayCheckRequest(Guid PropertyId, string? Title, string? Cadence, string? DutyCode);
public sealed record DayTickRequest(bool Done);
