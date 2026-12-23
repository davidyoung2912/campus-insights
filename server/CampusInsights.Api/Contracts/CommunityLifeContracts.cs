namespace CampusInsights.Api.Contracts;

public sealed record LifeOptionData(string Code, string Label);

// ---- Events ----------------------------------------------------------------------------------------------------

/// <summary>An event at the resident's own property. <see cref="SpotsLeft"/> is absent when there is no limit. <see cref="MyDiet"/> is the resident's own answer; nobody else's is ever sent.</summary>
public sealed record EventData(Guid Id, string Kind, string KindLabel, string Title, string Detail, string Place, DateOnly Date, int StartMinute, int EndMinute, int? SpotsLeft, string Status,
    IReadOnlyList<string> DietOffered, IReadOnlyList<string> MyDiet, bool CanRsvp, bool Interested, int? Capacity = null);

public sealed record EventsData(DateOnly Today, IReadOnlyList<EventData> Items, IReadOnlyList<LifeOptionData> Diets, int MaxUpcoming, int MaxDiet, string Note, IReadOnlyList<LifeOptionData> Kinds, IReadOnlyList<string> Interests);

public sealed record EventInterestsRequest(IReadOnlyList<string>? Kinds);

public sealed record RsvpRequest(IReadOnlyList<string>? Diet);

// ---- Announcements ---------------------------------------------------------------------------------------------

public sealed record AnnouncementData(Guid Id, string Category, string CategoryLabel, string Title, string Body, DateOnly Posted, bool Pinned, bool Earlier);

public sealed record AnnouncementsData(DateOnly Today, IReadOnlyList<AnnouncementData> Items, int Earlier);

// ---- Board -----------------------------------------------------------------------------------------------------

/// <summary>A board post. The author is never named: <see cref="Mine"/> says whether it is yours.</summary>
public sealed record BoardPostData(Guid Id, string Category, string CategoryLabel, string Title, string Body, DateOnly Posted, string State, string StateLabel, bool Mine, bool Reported,
    bool CanResolve, bool CanReport, bool CanDemoApprove);

public sealed record BoardData(IReadOnlyList<BoardPostData> Items, IReadOnlyList<LifeOptionData> Categories, IReadOnlyList<LifeOptionData> ReportReasons, int OpenMine, int MaxOpen, int MaxTitle, int MaxBody, string Note);

public sealed record NewPostRequest(string Category, string Title, string Body);

public sealed record ReportPostRequest(string Reason);

// ---- Clubs -----------------------------------------------------------------------------------------------------

public sealed record ClubData(Guid Id, string Code, string Name, string Blurb, string Meets, int Members, bool Mine);

public sealed record ClubsData(IReadOnlyList<ClubData> Items, int Joined, int MaxClubs);

// ---- Packing list and bill split -------------------------------------------------------------------------------

public sealed record PackingItemData(string Code, string Label, string Group, string? ClaimedBy, bool Mine);

public sealed record PackingData(bool HasHousehold, IReadOnlyList<PackingItemData> Items, int Claimed, string Note);

public sealed record BillData(Guid Id, string Kind, string KindLabel, decimal Amount, string PaidBy, bool Mine, DateOnly Date);

public sealed record BillPersonData(string Name, bool IsMe, decimal Paid, decimal Share, decimal Net);

public sealed record BillTransferData(string From, string To, decimal Amount, bool FromMe, bool ToMe);

public sealed record BillsData(bool HasHousehold, IReadOnlyList<BillData> Items, IReadOnlyList<BillPersonData> People, IReadOnlyList<BillTransferData> Settle, decimal Total,
    IReadOnlyList<LifeOptionData> Kinds, decimal MaxAmount, int MaxAgeDays, string Note);

public sealed record NewBillRequest(string Kind, decimal Amount, DateOnly? Date);
