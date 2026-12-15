namespace CampusInsights.Api.Contracts;

public sealed record InterestData(string Code, string Label);

/// <summary>A roommate who chose to share: first name, a short intro and interest codes. Nothing else about them is sent.</summary>
public sealed record RoommateData(string FirstName, string Intro, IReadOnlyList<string> Interests);

public sealed record SharingData(bool Shared, string Intro, IReadOnlyList<string> Interests);

/// <summary><see cref="NotShared"/> counts the roommates who have not chosen to share. They are not named.</summary>
public sealed record HouseholdData(bool HasHousehold, IReadOnlyList<RoommateData> Roommates, int NotShared, SharingData Mine, IReadOnlyList<InterestData> Interests, int MaxIntro, int MaxInterests, string Note);

public sealed record SaveSharingRequest(bool Shared, string? Intro, IReadOnlyList<string>? Interests);

public sealed record AgreementOptionData(string Code, string Label);

public sealed record AgreementTopicData(string Code, string Label, IReadOnlyList<AgreementOptionData> Options);

public sealed record AgreementChoiceData(string Topic, string TopicLabel, string Option, string OptionLabel);

public sealed record AgreementPersonData(string Name, bool IsMe, bool Confirmed);

/// <summary>Status is NONE, WAITING (someone has not confirmed) or IN_FORCE (everyone has). A non-binding household understanding, never a lease term.</summary>
public sealed record HouseholdAgreementData(bool HasHousehold, IReadOnlyList<AgreementTopicData> Topics, int? Version, string Status, IReadOnlyList<AgreementChoiceData> Choices,
    IReadOnlyList<AgreementPersonData> People, bool CanConfirm, bool CanDemoConfirm, string Note);

public sealed record AgreementChoiceInput(string Topic, string Option);

public sealed record ProposeAgreementRequest(IReadOnlyList<AgreementChoiceInput> Choices);

public sealed record ChoreData(string Code, string Label, string Assignee, bool Mine, bool Done);

public sealed record ChoresData(bool HasHousehold, DateOnly WeekStart, DateOnly WeekEnd, IReadOnlyList<ChoreData> Chores, string Note);
