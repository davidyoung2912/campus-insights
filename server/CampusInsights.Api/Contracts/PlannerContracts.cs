using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

public sealed record PlannerInputData(string Name, string Label, int Value, int Min, int Max);

public sealed record PlannerData(string PlannerCode, string Title, string Owner, string Description, bool NeedsProperty, bool CanAccept, IReadOnlyList<PlannerInputData> Inputs);

public sealed record PlannerList(IReadOnlyList<PlannerData> Planners, IReadOnlyList<SavedPlanData> Recent);

public sealed record SavedPlanData(Guid PlanId, string PlannerCode, string Title, string? PropertyName, string Goal, string ByName, DateOnly BusinessDate, int Lines);

public sealed record PlanRequest(Guid? PropertyId, IReadOnlyDictionary<string, string?>? Values);

/// <summary>Only the keys of the lines to keep are sent. The server works the proposal out again and saves its own lines.</summary>
public sealed record PlanAcceptRequest(Guid? PropertyId, IReadOnlyDictionary<string, string?>? Values, IReadOnlyList<string>? Keys);

public sealed record PlanData(string PlannerCode, PlanProposal Proposal, bool CanAccept, string Note);

/// <summary>Raised counts the review records made; the messages say why any line was not raised.</summary>
public sealed record PlanAcceptData(Guid PlanId, int Saved, int Raised, IReadOnlyList<string> Messages);
