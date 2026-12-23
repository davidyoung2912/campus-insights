namespace CampusInsights.Api.Contracts;

public sealed record MoveOutCheckData(string Code, string Label, string Detail, decimal? Estimate, bool Done);

public sealed record MoveOutAuditData(IReadOnlyList<MoveOutCheckData> Items, int Done, int Total, decimal EstimateOpen);

public sealed record MoveOutTimeData(int StartMinute, int Remaining, int Capacity = 0);

public sealed record MoveOutDayData(DateOnly Date, IReadOnlyList<MoveOutTimeData> Times);

public sealed record MoveOutBookingData(string Kind, DateOnly Date, int StartMinute);

public sealed record MoveOutStepData(string Code, string Label, bool Done);

/// <summary>A deduction. TouchpointId is the update where the resident confirms or disputes it; the move-in fields are what they recorded then, for comparison.</summary>
public sealed record DepositLineData(Guid TouchpointId, string Label, decimal Amount, string Explanation, string EvidenceCode, string Status, string? MoveInCondition, string? MoveInNote, string? MoveInPhotoCode);

public sealed record DepositData(decimal Held, decimal Agreed, decimal OnHold, decimal ToReturn, IReadOnlyList<DepositLineData> Lines);

public sealed record ForwardingData(string Line, string City, string State, string Zip);

public sealed record MoveOutData(DateOnly LeaseEnd, int DaysLeft, MoveOutAuditData Audit, IReadOnlyList<MoveOutDayData> Days, IReadOnlyList<MoveOutBookingData> Bookings,
    IReadOnlyList<MoveOutStepData> Steps, DepositData? Deposit, ForwardingData? Forwarding, IReadOnlyList<MoveOutCheckData> Bills, bool KeysReturned, bool Refunded,
    int? Pulse, bool? AlumniUpdates, bool DemoControls, string Note);

public sealed record MoveOutCheckRequest(bool Done);

public sealed record MoveOutBookRequest(DateOnly Date, int StartMinute);

public sealed record ForwardingRequest(string? Line, string? City, string? State, string? Zip);

public sealed record MoveOutPulseRequest(int Score, bool AlumniUpdates);

/// <summary>For the property team: a unit and its move-out times, never a resident.</summary>
public sealed record TurnMoveOutData(string UnitCode, DateOnly LeaseEnd, DateOnly? InspectionOn, DateOnly? KeysBookedOn, bool KeysReturned);

public sealed record TurnMoveOutsData(IReadOnlyList<TurnMoveOutData> Items, string Note);
