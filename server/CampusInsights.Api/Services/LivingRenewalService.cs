using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ILivingRenewalService
{
    Task<LivingRenewalData> OfferAsync(UserRecord user, CancellationToken ct);
    Task<LivingRenewalData> DecideAsync(UserRecord user, RenewalDecisionRequest request, CancellationToken ct);
    Task<LivingRenewalGroupData> GroupAsync(UserRecord user, CancellationToken ct);
    Task<(int PropertiesInScope, RenewalIntentionsData Data)> IntentionsAsync(long userKey, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>
/// The renewal pages for the signed-in resident (plan CL11), and the counts Campus Insights sees. The server works out the rate and the closing date; the client only draws them.
/// Audit entries carry the answer code, never the reason.
/// </summary>
public sealed class LivingRenewalService(ILivingRenewalStore store, ITouchpointStore touchpoints, IClock clock, IAuditLog audit) : ILivingRenewalService
{
    private const string DecisionRequestTemplate = "REQ_RENEWAL_DECISION";

    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");

    private static RenewalTerms Terms(RenewalOfferRow o) =>
        new(o.CurrentRent, o.EarlyRent, o.StandardRent, o.TransferRent, o.UpgradeRent, o.OfferedOn.AddDays(o.EarlyDays), o.OfferedOn.AddDays(o.OpenDays));

    private async Task<RenewalRead> ReadAsync(UserRecord user, CancellationToken ct)
    {
        var read = await store.ReadAsync(user.Id, clock.Today, ct);
        return read.Resident ? read : throw NotResident();
    }

    private LivingRenewalData Build(RenewalOfferRow? o)
    {
        var reasons = LivingRenewalRules.ExitReasons.Select(r => new RenewalReasonData(r.Code, r.Label)).ToList();
        if (o is null)
            return new LivingRenewalData("NONE", null, [], null, false, reasons, LivingRenewalRules.Wording, LivingRenewalParameters.WordingVersion, LivingRenewalRules.Note);
        var today = clock.Today;
        var t = Terms(o);
        var status = LivingRenewalRules.Status(t.ClosesOn, today, o.Answer is not null);
        var offer = new RenewalOfferTermsData(o.OfferedOn, t.EarlyBy, Math.Max(0, t.EarlyBy.DayNumber - today.DayNumber), t.ClosesOn, Math.Max(0, t.ClosesOn.DayNumber - today.DayNumber),
            o.CurrentRent, o.EarlyRent, o.StandardRent, o.TermMonths, o.LeaseEnd.AddDays(1));
        var options = LivingRenewalRules.Answers.Select(a => new RenewalOptionData(a.Code, a.Label, a.Description, LivingRenewalRules.Rent(a.Code, t, today))).ToList();
        var decision = o.Answer is null ? null : new RenewalDecisionData(o.Answer, LivingRenewalRules.Answers.FirstOrDefault(a => a.Code == o.Answer)?.Label ?? o.Answer,
            o.DecidedRent, o.Reason, o.DecidedOn ?? o.OfferedOn);
        return new LivingRenewalData(status, offer, options, decision, status != "CLOSED", reasons, LivingRenewalRules.Wording, LivingRenewalParameters.WordingVersion, LivingRenewalRules.Note);
    }

    public async Task<LivingRenewalData> OfferAsync(UserRecord user, CancellationToken ct) => Build((await ReadAsync(user, ct)).Offer);

    public async Task<LivingRenewalData> DecideAsync(UserRecord user, RenewalDecisionRequest request, CancellationToken ct)
    {
        var problem = LivingRenewalRules.Check(request.Answer, request.Reason, request.Confirmed, request.WordingVersion);
        if (problem is { } p) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { [p.Field] = [p.Message] });
        var offer = (await ReadAsync(user, ct)).Offer ?? throw ApiException.Conflict("There is no renewal offer to answer yet.");
        var today = clock.Today;
        var terms = Terms(offer);
        if (today > terms.ClosesOn) throw ApiException.Conflict("This offer has closed. Speak to the property team.");
        var reason = string.IsNullOrEmpty(request.Reason) ? null : request.Reason;
        if (!await store.SaveAsync(user.Id, today, request.Answer, LivingRenewalRules.Rent(request.Answer, terms, today), reason, request.WordingVersion!, ct))
            throw ApiException.Conflict("This offer changed. Reload and try again.");
        await CloseRequestAsync(user.Id, ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_RENEWAL_DECISION", "LIVING", null, AuditOutcome.Success, new { answer = request.Answer }, ct);
        return Build((await ReadAsync(user, ct)).Offer);
    }

    /// <summary>Answering here does what the "decide on your offer" request asked, so it is marked done.</summary>
    private async Task CloseRequestAsync(long userKey, CancellationToken ct)
    {
        foreach (var row in await touchpoints.ListAsync(userKey, clock.Today, ct))
        {
            if (row.TemplateCode != DecisionRequestTemplate) continue;
            if (TouchpointLifecycle.Next(row.KindCode, row.StatusCode, TouchpointActions.Complete) is not { } step) continue;
            await touchpoints.ApplyAsync(userKey, row.PublicId,
                new TouchpointChange(row.StatusCode, step.To, step.EventCode, "IN_APP", TouchpointActors.Resident, null, null, 0), clock.UtcNow, ct);
        }
    }

    public async Task<LivingRenewalGroupData> GroupAsync(UserRecord user, CancellationToken ct)
    {
        var all = await store.GroupAsync(user.Id, ct) ?? throw NotResident();
        var people = all.Select((m, i) => new RenewalMemberData(m.IsMe ? "You" : HouseholdRules.DisplayName(m.FirstName, m.Shared, i + 1), m.IsMe, m.Answered)).ToList();
        return new LivingRenewalGroupData(people.Count > 0, people, people.Count(x => x.Answered), people.Count, LivingRenewalRules.GroupNote);
    }

    public async Task<(int PropertiesInScope, RenewalIntentionsData Data)> IntentionsAsync(long userKey, OccupancyFilter filter, CancellationToken ct)
    {
        var read = await store.IntentionsAsync(userKey, clock.UtcNow, filter, ct);
        var answers = LivingRenewalRules.Answers.Select(a => new RenewalCountData(a.Code, a.Label, read.Rows.Where(r => r.Answer == a.Code).Sum(r => r.Count))).ToList();
        var reasons = LivingRenewalRules.ExitReasons.Select(x => new RenewalCountData(x.Code, x.Label, read.Rows.Where(r => r.Reason == x.Code).Sum(r => r.Count)))
            .Where(x => x.Count > 0).ToList();
        return (read.PropertiesInScope, new RenewalIntentionsData(answers.Sum(a => a.Count), answers, reasons,
            "What demonstration residents have said in Campus Living. Counts only, as they stand today. An answer is an intention, not a signed renewal."));
    }
}
