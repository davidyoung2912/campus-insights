using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ISeasonReader
{
    Task<SeasonData> GetAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
}

public interface ISeasonService : ISeasonReader
{
    Task<SeasonNoticeData> NoticeAsync(CancellationToken ct);
    Task<SeasonData> StartAsync(UserRecord user, IReadOnlySet<string> permissions, SeasonStartRequest request, CancellationToken ct);
    Task<SeasonData> DecideAsync(UserRecord user, IReadOnlySet<string> permissions, SeasonDecisionRequest request, CancellationToken ct);
    Task<SeasonData> AdvanceAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<SeasonData> EndAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<SeasonData> ResetAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
}

public sealed class SeasonService(ISeasonStore store, DemoDate demo, IAuditLog audit, IClock clock) : ISeasonService
{
    public const int LeaseMonths = 12;
    public const int DaysInWeek = 7;

    public async Task<SeasonNoticeData> NoticeAsync(CancellationToken ct)
    {
        var run = await store.LatestAsync(ct);
        var periods = await store.PeriodsAsync(ct);
        return run is null || run.StateCode == "RESET"
            ? new SeasonNoticeData(false, null, null, null, false, periods)
            : new SeasonNoticeData(true, Title(run.SeasonCode), run.WeekNo, run.TotalWeeks, run.StateCode == "ENDED", periods);
    }

    public async Task<SeasonData> GetAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var run = await store.LatestAsync(ct);
        return new SeasonData(run is null ? null : await ReadAsync(run, user, ct),
            SeasonCatalog.All.Select(s => new SeasonKindData(s.Code, s.Title, s.Description, s.DefaultWeeks)).ToList(),
            (run is null || run.StateCode == "RESET" ? SeasonCatalog.Levers : SeasonCatalog.LeversFor(run.SeasonCode))
                .Select(l => new SeasonLeverData(l.Code, l.Label, l.Unit, l.Min, l.Max, l.Standard)).ToList(),
            permissions.Contains(PermissionCodes.SeasonRun));
    }

    private async Task<SeasonRunData> ReadAsync(SeasonRunRow run, UserRecord user, CancellationToken ct)
    {
        var properties = await store.PropertiesAsync(run.RunKey, user.Id, clock.UtcNow, ct);
        var mine = properties.Select(p => p.PropertyKey).ToHashSet();
        var levers = (await store.LeversAsync(run.RunKey, ct)).Where(l => mine.Contains(l.PropertyKey)).ToList();
        var weeks = (await store.WeeksAsync(run.RunKey, ct)).ToLookup(w => w.PropertyKey);
        return new SeasonRunData(run.SeasonCode, Title(run.SeasonCode), run.StateCode, run.StartDate, run.SeasonDate, run.WeekNo, run.TotalWeeks, run.CheckResult, run.JournalRows, run.ResetMilliseconds,
            properties.Select(p =>
            {
                var now = Current(levers, p.PropertyKey, run.WeekNo + 1);
                var played = weeks[p.PropertyKey].ToList();
                var seeded = played.Sum(w => w.SeededLeases);
                var simulated = played.Sum(w => w.SimulatedLeases);
                return new SeasonPropertyData(p.PropertyId, p.PropertyName, now.RentPercent, now.Concession, now.FollowUp, now.ExtraHours, seeded, simulated,
                    played.Sum(w => w.ConcessionCost), played.Sum(w => w.LeasingCost),
                    Math.Round((simulated - seeded) * p.MonthlyRent * LeaseMonths * (1 + now.RentPercent / 100), 0),
                    now.Crews, played.Sum(w => w.WorkOpened), played.Sum(w => w.WorkDone), played.Sum(w => w.TurnsOpened), played.Sum(w => w.TurnsReady), played.Sum(w => w.OtherCost));
            }).ToList(),
            levers.Select(l => new SeasonDecisionData(l.WeekNo, l.PropertyName, l.LeverCode, l.LeverValue, l.ByName)).ToList())
        {
            Weeks = Enumerable.Range(1, run.WeekNo).Select(week => new SeasonWeekData(week, properties.Select(p =>
            {
                var upTo = weeks[p.PropertyKey].Where(w => w.WeekNo <= week).ToList();
                return new SeasonWeekPropertyData(p.PropertyId, p.PropertyName, upTo.Sum(w => w.SeededLeases), upTo.Sum(w => w.SimulatedLeases), upTo.Sum(w => w.WorkOpened), upTo.Sum(w => w.WorkDone));
            }).ToList())).ToList(),
        };
    }

    /// <summary>A choice holds until it is changed: the last one made for that week or an earlier one.</summary>
    private static SeasonLevers Current(IReadOnlyList<SeasonLeverRow> all, long propertyKey, int week)
    {
        decimal Value(string code) => all.LastOrDefault(l => l.PropertyKey == propertyKey && l.LeverCode == code && l.WeekNo <= week)?.LeverValue ?? SeasonCatalog.Lever(code)!.Standard;
        return new SeasonLevers(Value(SeasonCatalog.Rent), Value(SeasonCatalog.Concession), (int)Value(SeasonCatalog.FollowUp), Value(SeasonCatalog.Hours), (int)Value(SeasonCatalog.Crews));
    }

    public async Task<SeasonData> StartAsync(UserRecord user, IReadOnlySet<string> permissions, SeasonStartRequest request, CancellationToken ct)
    {
        var rule = SeasonCatalog.Find(request.SeasonCode ?? "") ?? throw Invalid("seasonCode", "Choose a season.");
        var weeks = request.Weeks ?? rule.DefaultWeeks;
        if (weeks is < SeasonCatalog.MinWeeks or > SeasonCatalog.MaxWeeks) throw Invalid("weeks", $"A season lasts {SeasonCatalog.MinWeeks} to {SeasonCatalog.MaxWeeks} weeks.");
        var today = clock.Today;
        if (today < DemoDate.Earliest || today.AddDays(weeks * DaysInWeek) > DemoDate.Latest) throw ApiException.Conflict("The synthetic data does not cover a season of that length from today.");
        var codes = await store.CodesAsync(request.PropertyIds ?? [], user.Id, clock.UtcNow, ct);
        if (codes.Count == 0) throw Invalid("propertyIds", "Choose at least one property.");
        var seed = (today.DayNumber * 31) + weeks;
        await store.StartAsync(rule.Code, seed, today, weeks, rule.ShockPercent, user.Id, clock.UtcNow, codes, ct);
        demo.Set(today);
        await audit.WriteAsync(user.ExternalSubject, "SEASON_STARTED", "SEASON", null, AuditOutcome.Success, new { season = rule.Code, weeks, properties = codes.Count }, ct);
        return await GetAsync(user, permissions, ct);
    }

    public async Task<SeasonData> DecideAsync(UserRecord user, IReadOnlySet<string> permissions, SeasonDecisionRequest request, CancellationToken ct)
    {
        var run = await RunningAsync(ct);
        if (run.WeekNo >= run.TotalWeeks) throw ApiException.Conflict("Every week has been played.");
        var lever = SeasonCatalog.LeversFor(run.SeasonCode).FirstOrDefault(l => l.Code == request.LeverCode) ?? throw Invalid("leverCode", "Choose what to change.");
        if (request.Value < lever.Min || request.Value > lever.Max || (lever.Code is SeasonCatalog.FollowUp or SeasonCatalog.Crews && request.Value != Math.Floor(request.Value)))
            throw Invalid("value", $"Choose a value from {lever.Min} to {lever.Max}.");
        var property = (await store.PropertiesAsync(run.RunKey, user.Id, clock.UtcNow, ct)).FirstOrDefault(p => p.PropertyId == request.PropertyId) ?? throw ApiException.NotFound();
        await store.SaveDecisionAsync(run.RunKey, run.WeekNo + 1, property.PropertyKey, lever.Code, request.Value, user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "SEASON_DECIDED", "PROPERTY", property.PropertyId, AuditOutcome.Success, new { lever = lever.Code, request.Value }, ct);
        return await GetAsync(user, permissions, ct);
    }

    public async Task<SeasonData> AdvanceAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var run = await RunningAsync(ct);
        if (run.WeekNo >= run.TotalWeeks) throw ApiException.Conflict("Every week has been played.");
        var week = run.WeekNo + 1;
        var to = run.SeasonDate.AddDays(DaysInWeek);
        var properties = await store.PropertiesAsync(run.RunKey, null, clock.UtcNow, ct);
        var levers = await store.LeversAsync(run.RunKey, ct);
        var seeded = await store.SeededPaceAsync(run.RunKey, ct);
        var leasing = SeasonCatalog.Find(run.SeasonCode)?.Leasing ?? true;
        var deltas = properties.Select(p =>
        {
            var chosen = Current(levers, p.PropertyKey, week);
            var r = SeasonRules.Week(seeded.GetValueOrDefault(p.PropertyCode, []), run.SeasonDate, to, chosen, (int)run.ShockPercent, run.RandomSeed, p.PropertyCode, week);
            // A season about work leaves signings as they were; only the hours cost money there.
            if (!leasing) r = new SeasonWeekResult(0, 0, 0, 0, 0, 0, r.LeasingCost);
            var w = SeasonRules.Work(run.SeasonCode, chosen, run.RandomSeed, p.PropertyCode, week);
            return new SeasonDelta(p.PropertyCode, r.LeaseChange, r.LeadChange, r.ApplicationChange, r.ConcessionCost, r.LeasingCost, r.Seeded, r.Simulated,
                w.WorkOrders, w.WorkCapacity, w.Turns, w.TurnCapacity, w.Utilities, w.Insurance, w.CrewCost);
        }).ToList();
        await store.AdvanceAsync(run.RunKey, week, to, deltas, ct);
        demo.Set(to);
        await audit.WriteAsync(user.ExternalSubject, "SEASON_ADVANCED", "SEASON", null, AuditOutcome.Success, new { week }, ct);
        return await GetAsync(user, permissions, ct);
    }

    public async Task<SeasonData> EndAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var run = await RunningAsync(ct);
        await store.EndAsync(run.RunKey, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "SEASON_ENDED", "SEASON", null, AuditOutcome.Success, new { week = run.WeekNo }, ct);
        return await GetAsync(user, permissions, ct);
    }

    public async Task<SeasonData> ResetAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var run = await store.LatestAsync(ct);
        if (run is null || run.StateCode == "RESET") throw ApiException.Conflict("No season is held, so there is nothing to reset.");
        await store.ResetAsync(clock.UtcNow, ct);
        demo.Set(run.StartDate == DateOnly.FromDateTime(clock.UtcNow) ? null : run.StartDate);
        await audit.WriteAsync(user.ExternalSubject, "SEASON_RESET", "SEASON", null, AuditOutcome.Success, new { week = run.WeekNo }, ct);
        return await GetAsync(user, permissions, ct);
    }

    private async Task<SeasonRunRow> RunningAsync(CancellationToken ct) =>
        await store.LatestAsync(ct) is { StateCode: "RUNNING" } run ? run : throw ApiException.Conflict("No season is running.");

    private static string Title(string code) => SeasonCatalog.Find(code)?.Title ?? code;

    private static ApiException Invalid(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>The season's date is stored with its run, not only in memory, so the date and the data still agree after a restart.</summary>
public sealed class SeasonDateRestore(IServiceScopeFactory scopes, DemoDate demo, ILogger<SeasonDateRestore> log) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var run = await scope.ServiceProvider.GetRequiredService<ISeasonStore>().LatestAsync(ct);
            if (run is not null && run.StateCode != "RESET") demo.Set(run.SeasonDate);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // A database without the season tables yet must not stop the API.
            log.LogWarning(e, "The season date could not be restored");
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
