namespace CampusInsights.Api.Contracts;

public sealed record DemoDateData(DateOnly Today, bool IsMoved, DateOnly Earliest, DateOnly Latest);
public sealed record DemoDateRequest(DateOnly? Date);
