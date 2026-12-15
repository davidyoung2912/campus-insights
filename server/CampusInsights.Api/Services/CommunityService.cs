using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICommunityService
{
    Task<HouseholdData> HouseholdAsync(UserRecord user, CancellationToken ct);
    Task<HouseholdData> SaveSharingAsync(UserRecord user, SaveSharingRequest request, CancellationToken ct);
    Task<HouseholdAgreementData> AgreementAsync(UserRecord user, CancellationToken ct);
    Task<HouseholdAgreementData> ProposeAsync(UserRecord user, ProposeAgreementRequest request, CancellationToken ct);
    Task<HouseholdAgreementData> ConfirmAsync(UserRecord user, CancellationToken ct);
    Task<HouseholdAgreementData> DemoConfirmAsync(UserRecord user, CancellationToken ct);
    Task<ChoresData> ChoresAsync(UserRecord user, CancellationToken ct);
    Task<ChoresData> MarkChoreDoneAsync(UserRecord user, string code, CancellationToken ct);
}

/// <summary>
/// The household pages for the signed-in resident (plan CL10): who shares what, the household's own agreement and the chore rota. The server decides who is shown, who has confirmed
/// and who has which chore; the client only draws it. Audit entries carry codes and counts, never an intro or a name.
/// </summary>
public sealed class CommunityService(ICommunityStore store, ILivingStore living, LivingOptions options, IClock clock, IAuditLog audit) : ICommunityService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");
    private static ApiException NoHousehold() => ApiException.Conflict("No household is recorded for you yet.");

    private async Task<IReadOnlyList<MemberRow>> MembersAsync(UserRecord user, CancellationToken ct) => await store.MembersAsync(user.Id, ct) ?? throw NotResident();

    private static string Name(IReadOnlyList<MemberRow> all, MemberRow m) => m.IsMe ? "You" : HouseholdRules.DisplayName(m.FirstName, m.Shared, all.ToList().IndexOf(m) + 1);

    // ---- Introductions ------------------------------------------------------------------------------------------

    private async Task<HouseholdData> BuildHousehold(UserRecord user, CancellationToken ct)
    {
        var all = await MembersAsync(user, ct);
        var me = all.FirstOrDefault(m => m.IsMe);
        var others = all.Where(m => !m.IsMe).ToList();
        var shown = others.Where(m => m.Shared).Select(m => new RoommateData(m.FirstName, m.Intro ?? "", HouseholdRules.SplitInterests(m.Interests))).ToList();
        var mine = me is null ? new SharingData(false, "", []) : new SharingData(me.Shared, me.Intro ?? "", HouseholdRules.SplitInterests(me.Interests));
        return new HouseholdData(me is not null, shown, others.Count - shown.Count, mine, HouseholdRules.Interests.Select(i => new InterestData(i.Code, i.Label)).ToList(),
            CommunityParameters.MaxIntro, CommunityParameters.MaxInterests, HouseholdRules.SharingNote);
    }

    public Task<HouseholdData> HouseholdAsync(UserRecord user, CancellationToken ct) => BuildHousehold(user, ct);

    public async Task<HouseholdData> SaveSharingAsync(UserRecord user, SaveSharingRequest request, CancellationToken ct)
    {
        var problem = HouseholdRules.CheckSharing(request.Intro, request.Interests);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        var all = await MembersAsync(user, ct);
        if (!all.Any(m => m.IsMe)) throw NoHousehold();
        var intro = string.IsNullOrWhiteSpace(request.Intro) ? null : request.Intro.Trim();
        var interests = request.Interests is { Count: > 0 } ? string.Join(',', request.Interests) : null;
        if (!await store.SaveSharingAsync(user.Id, request.Shared, intro, interests, ct)) throw NoHousehold();
        await audit.WriteAsync(user.ExternalSubject, "LIVING_HOUSEHOLD_SHARING", "LIVING", null, AuditOutcome.Success, new { shared = request.Shared, interests = request.Interests?.Count ?? 0 }, ct);
        return await BuildHousehold(user, ct);
    }

    // ---- Agreement ----------------------------------------------------------------------------------------------

    private async Task<HouseholdAgreementData> BuildAgreement(UserRecord user, CancellationToken ct)
    {
        var all = await MembersAsync(user, ct);
        var topics = HouseholdRules.Topics.Select(t => new AgreementTopicData(t.Code, t.Label, t.Options.Select(o => new AgreementOptionData(o.Code, o.Label)).ToList())).ToList();
        var me = all.FirstOrDefault(m => m.IsMe);
        if (me is null) return new HouseholdAgreementData(false, topics, null, "NONE", [], [], false, false, HouseholdRules.AgreementNote);
        var read = await store.AgreementAsync(user.Id, ct) ?? throw NotResident();
        var confirmed = read.ConfirmedKeys.ToHashSet();
        var people = all.Select(m => new AgreementPersonData(Name(all, m), m.IsMe, confirmed.Contains(m.Key))).ToList();
        var choices = read.Choices is null ? [] : HouseholdRules.Decode(read.Choices).Select(c =>
        {
            var t = HouseholdRules.Topics.FirstOrDefault(x => x.Code == c.Topic);
            return t is null ? null : new AgreementChoiceData(t.Code, t.Label, c.Option, t.Options.FirstOrDefault(o => o.Code == c.Option)?.Label ?? c.Option);
        }).OfType<AgreementChoiceData>().ToList();
        var status = HouseholdRules.AgreementStatus(read.Version is not null, people.Count(p => p.Confirmed), people.Count);
        var iConfirmed = confirmed.Contains(me.Key);
        return new HouseholdAgreementData(true, topics, read.Version, status, choices, people, read.Version is not null && !iConfirmed, options.DemoControls && status == "WAITING", HouseholdRules.AgreementNote);
    }

    public Task<HouseholdAgreementData> AgreementAsync(UserRecord user, CancellationToken ct) => BuildAgreement(user, ct);

    public async Task<HouseholdAgreementData> ProposeAsync(UserRecord user, ProposeAgreementRequest request, CancellationToken ct)
    {
        var choices = (request.Choices ?? []).Select(c => (c.Topic, c.Option)).ToList();
        var problem = HouseholdRules.CheckChoices(choices);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        var all = await MembersAsync(user, ct);
        if (!all.Any(m => m.IsMe)) throw NoHousehold();
        if (!await store.ProposeAsync(user.Id, HouseholdRules.Encode(choices), ct)) throw NoHousehold();
        await audit.WriteAsync(user.ExternalSubject, "LIVING_AGREEMENT_PROPOSE", "LIVING", null, AuditOutcome.Success, new { topics = choices.Count }, ct);
        return await BuildAgreement(user, ct);
    }

    public async Task<HouseholdAgreementData> ConfirmAsync(UserRecord user, CancellationToken ct)
    {
        var read = await store.AgreementAsync(user.Id, ct) ?? throw NotResident();
        if (read.Version is not { } version) throw ApiException.Conflict("There is no agreement to confirm yet.");
        if (!await store.ConfirmAsync(user.Id, version, ct)) throw ApiException.Conflict("You have already confirmed this version, or it changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_AGREEMENT_CONFIRM", "LIVING", null, AuditOutcome.Success, new { version }, ct);
        return await BuildAgreement(user, ct);
    }

    /// <summary>Demonstration only: the other members confirm, standing in for roommates who have no account here.</summary>
    public async Task<HouseholdAgreementData> DemoConfirmAsync(UserRecord user, CancellationToken ct)
    {
        if (!options.DemoControls) throw ApiException.NotFound();
        var self = await living.SelfAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        if (!self.IsDemo) throw ApiException.Forbidden("Only a demonstration resident can do this.");
        var read = await store.AgreementAsync(user.Id, ct) ?? throw NotResident();
        if (read.Version is not { } version) throw ApiException.Conflict("There is no agreement to confirm yet.");
        await store.ConfirmOthersAsync(user.Id, version, ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_AGREEMENT_DEMO_CONFIRM", "LIVING", null, AuditOutcome.Success, new { version }, ct);
        return await BuildAgreement(user, ct);
    }

    // ---- Chores -------------------------------------------------------------------------------------------------

    private async Task<ChoresData> BuildChores(UserRecord user, CancellationToken ct)
    {
        var all = await MembersAsync(user, ct);
        var week = HouseholdRules.WeekStart(clock.Today);
        if (all.Count == 0 || !all.Any(m => m.IsMe)) return new ChoresData(false, week, week.AddDays(6), [], HouseholdRules.ChoreNote);
        var done = (await store.ChoresDoneAsync(user.Id, week, ct) ?? throw NotResident()).Select(d => d.ChoreCode).ToHashSet();
        var chores = HouseholdRules.Chores.Select((c, i) =>
        {
            var who = all[HouseholdRules.Assignee(i, week, all.Count)];
            return new ChoreData(c.Code, c.Label, Name(all, who), who.IsMe, done.Contains(c.Code));
        }).ToList();
        return new ChoresData(true, week, week.AddDays(6), chores, HouseholdRules.ChoreNote);
    }

    public Task<ChoresData> ChoresAsync(UserRecord user, CancellationToken ct) => BuildChores(user, ct);

    public async Task<ChoresData> MarkChoreDoneAsync(UserRecord user, string code, CancellationToken ct)
    {
        var all = await MembersAsync(user, ct);
        var index = HouseholdRules.Chores.ToList().FindIndex(c => c.Code == code);
        if (index < 0) throw ApiException.NotFound();
        var week = HouseholdRules.WeekStart(clock.Today);
        if (!all.Any(m => m.IsMe)) throw NoHousehold();
        if (!all[HouseholdRules.Assignee(index, week, all.Count)].IsMe) throw ApiException.Forbidden("This chore is on someone else's turn this week.");
        if (!await store.MarkChoreDoneAsync(user.Id, code, week, ct)) throw ApiException.Conflict("This chore is already marked done for the week.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_CHORE_DONE", "LIVING", null, AuditOutcome.Success, new { chore = code }, ct);
        return await BuildChores(user, ct);
    }
}
