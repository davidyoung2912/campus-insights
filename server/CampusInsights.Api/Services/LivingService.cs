using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Switches for the Campus Living demonstration. <see cref="DemoControls"/> lets a demonstration resident move to the next lease phase; turn it off in any non-demo configuration.</summary>
public sealed record LivingOptions(bool DemoControls);

public interface ILivingService
{
    Task<LivingMeData> MeAsync(UserRecord user, CancellationToken ct);
    /// <summary>Records the current phase as seen, so the next read does not flag a change.</summary>
    Task<LivingMeData> MarkPhaseSeenAsync(UserRecord user, CancellationToken ct);
    /// <summary>Demonstration only: moves a demonstration resident into the next phase (audited).</summary>
    Task<LivingMeData> NextPhaseAsync(UserRecord user, CancellationToken ct);
}

/// <summary>A resident reads only their own record: the store resolves it from the signed-in user, so no resident identifier is ever sent or accepted.</summary>
public sealed class LivingService(ILivingStore store, IClock clock, IAuditLog audit, LivingOptions options) : ILivingService
{
    public async Task<LivingMeData> MeAsync(UserRecord user, CancellationToken ct) => Build(await SelfAsync(user, ct));

    public async Task<LivingMeData> MarkPhaseSeenAsync(UserRecord user, CancellationToken ct)
    {
        var self = await SelfAsync(user, ct);
        var stage = StageOf(self);
        if (self.LastSeenStageCode != stage) await store.SetLastSeenStageAsync(user.Id, stage, ct);
        self.LastSeenStageCode = stage;
        return Build(self);
    }

    public async Task<LivingMeData> NextPhaseAsync(UserRecord user, CancellationToken ct)
    {
        if (!options.DemoControls) throw ApiException.NotFound();
        var self = await SelfAsync(user, ct);
        if (!self.IsDemo) throw ApiException.Forbidden("Only a demonstration resident can move to the next phase.");
        var offsets = OffsetsOf(self);
        var from = LivingStageRules.Resolve(offsets);
        var plan = LivingStageRules.PlanNext(offsets) ?? throw ApiException.Conflict("This resident is already in the last phase.");
        if (!await store.ShiftDemoAsync(user.Id, plan.ShiftDays, plan.Clear, plan.Set, ct)) throw ApiException.Forbidden("Only a demonstration resident can move to the next phase.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_DEMO_NEXT_PHASE", "LIVING", null, AuditOutcome.Success, new { from, to = plan.TargetStage, shiftDays = plan.ShiftDays }, ct);
        return Build(await SelfAsync(user, ct));
    }

    private async Task<LivingSelf> SelfAsync(UserRecord user, CancellationToken ct) =>
        await store.SelfAsync(user.Id, clock.Today, ct) ?? throw ApiException.Forbidden("This account is not a Campus Living resident.");

    private LivingOffsets OffsetsOf(LivingSelf s) => LivingStageRules.FromDates(clock.Today, s.LeaseStart, s.LeaseEnd, s.MoveIn, s.Milestones);

    private string StageOf(LivingSelf s) => LivingStageRules.Resolve(OffsetsOf(s));

    private LivingMeData Build(LivingSelf s)
    {
        var today = clock.Today;
        var stageCode = StageOf(s);
        var config = LivingStageCatalog.For(stageCode);
        var tabs = LivingStageCatalog.TabsFor(stageCode)
            .Select(t => new LivingTabData(t.Key, t.Label, t.Route, t.Area, t.Pages.Select(p => new LivingPageData(p.Key, p.Label, p.Route, LivingStageCatalog.Availability(p))).ToList()))
            .ToList();
        var profile = new LivingProfileData(s.FirstName, s.PropertyName, s.PropertyCode, s.UnitCode, s.LeaseStart, s.LeaseEnd, s.MoveIn,
            Math.Max(0, s.MoveIn.DayNumber - today.DayNumber), Math.Max(0, s.LeaseEnd.DayNumber - today.DayNumber));
        return new LivingMeData(profile, new LivingStageData(stageCode, config.Label, config.Summary, LivingStageRules.Next(stageCode)), tabs,
            s.LastSeenStageCode is not null && s.LastSeenStageCode != stageCode, s.IsDemo, options.DemoControls && s.IsDemo, LivingStageCatalog.Version, today);
    }
}
