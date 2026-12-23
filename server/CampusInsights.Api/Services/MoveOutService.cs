using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IMoveOutService
{
    Task<MoveOutData> GetAsync(UserRecord user, CancellationToken ct);
    Task<MoveOutData> CheckAsync(UserRecord user, string itemCode, MoveOutCheckRequest request, CancellationToken ct);
    Task<MoveOutData> BookAsync(UserRecord user, string kind, MoveOutBookRequest request, CancellationToken ct);
    Task<MoveOutData> ForwardingAsync(UserRecord user, ForwardingRequest request, CancellationToken ct);
    Task<MoveOutData> PulseAsync(UserRecord user, MoveOutPulseRequest request, CancellationToken ct);
    Task<MoveOutData> DemoAdvanceAsync(UserRecord user, CancellationToken ct);
    Task<TurnMoveOutsData> ForPropertyAsync(long userKey, Guid propertyId, CancellationToken ct);
}

/// <summary>
/// Move-out for the signed-in resident (plan CL12), and the unit-level list the turn board shows. A deduction is confirmed or disputed through its update (the touchpoint rules), never
/// here. Keys and refunds are simulated; nothing moves money. Audit entries carry codes only, never an address.
/// </summary>
public sealed class MoveOutService(IMoveOutStore store, IMoveInStore milestones, ITouchpointStore touchpoints, LivingOptions options, IClock clock, IAuditLog audit) : IMoveOutService
{
    public const string Note = "Estimates are what a charge might be, not a quote. Times, keys and refunds in this demonstration are simulated: no money moves and no door is involved.";
    public const string TurnNote = "Times residents booked in Campus Living, by unit. It moves no turn stage.";

    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private async Task<MoveOutRead> ReadAsync(UserRecord user, CancellationToken ct) => await store.ReadAsync(user.Id, clock.Today, ct) ?? throw NotResident();

    public async Task<MoveOutData> GetAsync(UserRecord user, CancellationToken ct) => Build(await ReadAsync(user, ct));

    private MoveOutData Build(MoveOutRead r)
    {
        var today = clock.Today;
        var audit = MoveOutRules.Audit.Select(a => new MoveOutCheckData(a.Code, a.Label, a.Standard, a.Estimate, r.Checks.Contains(a.Code))).ToList();
        var days = MoveOutRules.Dates(r.LeaseEnd, today).Select(d =>
        {
            var before = r.LeaseEnd.DayNumber - d.DayNumber;
            // The limit is per kind; the count shown is the fuller of the two, so a time offered as free is free for either.
            return new MoveOutDayData(d, MoveOutRules.Times.Select(m => new MoveOutTimeData(m, Math.Max(0, MoveOutParameters.BookingsPerTime -
                r.Taken.Where(t => t.DaysBeforeEnd == before && t.StartMinute == m).Select(t => t.Count).DefaultIfEmpty(0).Max()), MoveOutParameters.BookingsPerTime)).ToList());
        }).ToList();
        var bookings = r.Bookings.Select(b => new MoveOutBookingData(b.KindCode, r.LeaseEnd.AddDays(-b.DaysBeforeEnd), b.StartMinute)).ToList();
        var steps = new List<MoveOutStepData>
        {
            new("NOTICE", "Move-out started", true),
            new("INSPECTION", "Inspection booked", r.Bookings.Any(b => b.KindCode == MoveOutKinds.Inspection)),
            new("KEYS", "Keys returned", r.KeysReturned),
            new("REFUND", "Deposit returned", r.Refunded),
        };
        DepositData? deposit = null;
        ForwardingData? forwarding = null;
        if (r.Deposit is { } d)
        {
            var f = MoveOutRules.Figures(d.HeldAmount, r.Lines.Select(l => (l.Amount, l.Status)));
            deposit = new DepositData(f.Held, f.Agreed, f.OnHold, f.ToReturn, r.Lines.Select(l => new DepositLineData(l.TouchpointId, l.Label, l.Amount, l.Explanation, l.EvidenceCode, l.Status,
                l.MoveInCondition, l.MoveInNote, l.MoveInPhotoCode)).ToList());
            if (d.ForwardLine is not null) forwarding = new ForwardingData(d.ForwardLine, d.ForwardCity ?? "", d.ForwardState ?? "", d.ForwardZip ?? "");
        }
        return new MoveOutData(r.LeaseEnd, Math.Max(0, r.LeaseEnd.DayNumber - today.DayNumber),
            new MoveOutAuditData(audit, audit.Count(x => x.Done), audit.Count, audit.Where(x => !x.Done).Sum(x => x.Estimate ?? 0m)),
            days, bookings, steps, deposit, forwarding,
            MoveOutRules.Bills.Select(b => new MoveOutCheckData(b.Code, b.Label, b.Why, null, r.Checks.Contains(b.Code))).ToList(),
            r.KeysReturned, r.Refunded, r.Deposit?.PulseScore, r.Deposit?.AlumniUpdates, options.DemoControls && r.IsDemo, Note);
    }

    public async Task<MoveOutData> CheckAsync(UserRecord user, string itemCode, MoveOutCheckRequest request, CancellationToken ct)
    {
        if (!MoveOutRules.KnownCheck(itemCode)) throw ApiException.NotFound();
        if (!await store.SetCheckAsync(user.Id, itemCode, request.Done, ct)) throw NotResident();
        return await GetAsync(user, ct);
    }

    public async Task<MoveOutData> BookAsync(UserRecord user, string kind, MoveOutBookRequest request, CancellationToken ct)
    {
        var code = kind.ToUpperInvariant();
        if (!MoveOutRules.IsKind(code)) throw ApiException.NotFound();
        var read = await ReadAsync(user, ct);
        if (read.KeysReturned) throw ApiException.Conflict("Your keys are already returned.");
        if (!MoveOutRules.Dates(read.LeaseEnd, clock.Today).Contains(request.Date)) throw Bad("date", "Pick one of the days offered.");
        if (!MoveOutRules.Times.Contains(request.StartMinute)) throw Bad("startMinute", "Pick one of the times offered.");
        if (!await store.BookAsync(user.Id, code, read.LeaseEnd.DayNumber - request.Date.DayNumber, request.StartMinute, MoveOutParameters.BookingsPerTime, ct))
            throw ApiException.Conflict("That time is full. Pick another.");
        if (code == MoveOutKinds.Keys) await CompleteRequestAsync(user.Id, "REQ_KEY_RETURN", ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_MOVEOUT_BOOK", "LIVING", null, AuditOutcome.Success, new { kind = code, date = request.Date, startMinute = request.StartMinute }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<MoveOutData> ForwardingAsync(UserRecord user, ForwardingRequest request, CancellationToken ct)
    {
        string? line = request.Line?.Trim(), city = request.City?.Trim(), state = request.State?.Trim().ToUpperInvariant(), zip = request.Zip?.Trim();
        if (MoveOutRules.CheckForwarding(line, city, state, zip) is { } p) throw Bad(p.Field, p.Message);
        await ReadAsync(user, ct);
        if (!await store.SetForwardingAsync(user.Id, line!, city!, state!, zip!, ct)) throw ApiException.Conflict("No deposit is recorded for you, so there is nowhere to send one.");
        await CompleteRequestAsync(user.Id, "REQ_FORWARDING_ADDRESS", ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_MOVEOUT_FORWARDING", "LIVING", null, AuditOutcome.Success, new { }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<MoveOutData> PulseAsync(UserRecord user, MoveOutPulseRequest request, CancellationToken ct)
    {
        if (request.Score is < 1 or > 5) throw Bad("score", "Choose 1 to 5.");
        var read = await ReadAsync(user, ct);
        if (!read.KeysReturned) throw ApiException.Conflict("The check-in opens after you hand your keys back.");
        if (!await store.SetPulseAsync(user.Id, request.Score, request.AlumniUpdates, ct)) throw ApiException.Conflict("There is nothing to answer for your lease.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_MOVEOUT_PULSE", "LIVING", null, AuditOutcome.Success, new { score = request.Score }, ct);
        return await GetAsync(user, ct);
    }

    /// <summary>Stands in for the front desk and the property's accounts, for a demonstration resident only: keys first, then the deposit.</summary>
    public async Task<MoveOutData> DemoAdvanceAsync(UserRecord user, CancellationToken ct)
    {
        if (!options.DemoControls) throw ApiException.NotFound();
        var read = await ReadAsync(user, ct);
        if (!read.IsDemo) throw ApiException.Forbidden("This is for demonstration residents only.");
        if (read.Refunded) throw ApiException.Conflict("The deposit is already returned.");
        if (!read.KeysReturned && read.Bookings.All(b => b.KindCode != MoveOutKinds.Keys)) throw ApiException.Conflict("Book your key return first.");
        var next = read.KeysReturned ? LivingMilestones.DepositSettled : LivingMilestones.KeysReturned;
        await milestones.SetMilestoneAsync(user.Id, next, true, clock.Today, ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_MOVEOUT_DEMO_ADVANCE", "LIVING", null, AuditOutcome.Success, new { milestone = next }, ct);
        return await GetAsync(user, ct);
    }

    /// <summary>Doing the thing here does what the matching request asked, so it is marked done.</summary>
    private async Task CompleteRequestAsync(long userKey, string template, CancellationToken ct)
    {
        foreach (var row in await touchpoints.ListAsync(userKey, clock.Today, ct))
        {
            if (row.TemplateCode != template) continue;
            if (TouchpointLifecycle.Next(row.KindCode, row.StatusCode, TouchpointActions.Complete) is not { } step) continue;
            await touchpoints.ApplyAsync(userKey, row.PublicId,
                new TouchpointChange(row.StatusCode, step.To, step.EventCode, "IN_APP", TouchpointActors.Resident, null, null, 0), clock.UtcNow, ct);
        }
    }

    public async Task<TurnMoveOutsData> ForPropertyAsync(long userKey, Guid propertyId, CancellationToken ct)
    {
        var rows = await store.ForPropertyAsync(userKey, clock.UtcNow, clock.Today, propertyId, ct) ?? throw ApiException.NotFound();
        return new TurnMoveOutsData(rows.Select(r => new TurnMoveOutData(r.UnitCode, r.LeaseEnd,
            r.InspectionDaysBefore is { } i ? r.LeaseEnd.AddDays(-i) : null, r.KeysDaysBefore is { } k ? r.LeaseEnd.AddDays(-k) : null, r.KeysReturned)).ToList(), TurnNote);
    }
}
