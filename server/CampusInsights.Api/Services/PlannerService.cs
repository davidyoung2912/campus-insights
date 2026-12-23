using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IPlannerService
{
    Task<PlannerList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<PlanData> ProposeAsync(UserRecord user, IReadOnlySet<string> permissions, string code, PlanRequest request, CancellationToken ct);
    Task<PlanAcceptData> AcceptAsync(UserRecord user, IReadOnlySet<string> permissions, string code, PlanAcceptRequest request, CancellationToken ct);
}

public sealed class PlannerService(IPlannerStore store, IReviewService reviews, IAuditLog audit, IClock clock) : IPlannerService
{
    public const int RecentPlans = 10;
    public const int MaxLines = 100;

    private sealed record Worked(PlannerRule Rule, PlannerProperty? Property, PlanProposal Proposal, DateOnly? MoveDay);

    public async Task<PlannerList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var mine = PlannerCatalog.All.Where(p => p.ReadPermissions.All(permissions.Contains)).ToList();
        var recent = await store.ListAsync(user.Id, clock.UtcNow, mine.Select(p => p.Code).ToList(), RecentPlans, ct);
        return new PlannerList(
            mine.Select(p => new PlannerData(p.Code, p.Title, p.Owner, p.Description, p.NeedsProperty, permissions.Contains(p.AcceptPermission),
                p.Inputs.Select(i => new PlannerInputData(i.Name, i.Label, i.Value, i.Min, i.Max)).ToList())).ToList(),
            recent.Select(r => new SavedPlanData(r.PlanId, r.PlannerCode, PlannerCatalog.Find(r.PlannerCode)?.Title ?? r.PlannerCode, r.PropertyName, r.Goal, r.ByName, r.BusinessDate, r.Lines)).ToList());
    }

    public async Task<PlanData> ProposeAsync(UserRecord user, IReadOnlySet<string> permissions, string code, PlanRequest request, CancellationToken ct)
    {
        var worked = await WorkAsync(user, permissions, code, request.PropertyId, request.Values, ct);
        var note = code switch
        {
            PlannerCatalog.Rooms => "Accepting saves the plan and assigns each kept bed.",
            PlannerCatalog.Capital => "Accepting saves the plan and sets the priority of each kept request.",
            PlannerCatalog.MoveDays => "Accepting saves the plan and records the staffing for the day.",
            _ => "Accepting saves the plan. Nothing else changes.",
        };
        return new PlanData(code, worked.Proposal, permissions.Contains(worked.Rule.AcceptPermission), note);
    }

    public async Task<PlanAcceptData> AcceptAsync(UserRecord user, IReadOnlySet<string> permissions, string code, PlanAcceptRequest request, CancellationToken ct)
    {
        var rule = PlannerCatalog.Find(code) ?? throw ApiException.NotFound();
        if (!permissions.Contains(rule.AcceptPermission)) throw ApiException.Forbidden();
        var keys = (request.Keys ?? []).Where(k => !string.IsNullOrWhiteSpace(k)).ToHashSet(StringComparer.Ordinal);
        if (keys.Count is 0 or > MaxLines) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["keys"] = [$"Keep between 1 and {MaxLines} lines."] });

        var worked = await WorkAsync(user, permissions, code, request.PropertyId, request.Values, ct);
        // Only lines the proposal still holds are saved, in its order; one that has moved on is reported, not guessed at.
        var kept = worked.Proposal.Lines.Where(l => keys.Contains(l.Key)).ToList();
        if (kept.Count == 0) throw ApiException.Conflict("The proposal has changed. Ask for it again.");

        var id = await store.SaveAsync(code, worked.Property?.PropertyKey, worked.Proposal.Goal, user.Id, clock.Today, clock.UtcNow,
            kept.Select(l => (l.Key, string.Join(" | ", l.Cells))).ToList(), ct);
        await audit.WriteAsync(user.ExternalSubject, "PLAN_ACCEPTED", "PLAN", id, AuditOutcome.Success, new { planner = code, lines = kept.Count }, ct);

        var (raised, messages) = await RaiseAsync(user, worked, kept, request.PropertyId, ct);
        if (keys.Count > kept.Count) messages.Add($"{keys.Count - kept.Count} lines had changed and were not saved.");
        return new PlanAcceptData(id, kept.Count, raised, messages);
    }

    private async Task<(int Raised, List<string> Messages)> RaiseAsync(UserRecord user, Worked worked, List<PlanLineProposal> kept, Guid? propertyId, CancellationToken ct)
    {
        var raised = 0;
        var messages = new List<string>();
        async Task Try(string label, string review, string action, string? rowRef, Dictionary<string, string?>? values)
        {
            try
            {
                await reviews.ActAsync(user, review, action, new ReviewActionRequest(propertyId, rowRef, values), ct);
                raised++;
            }
            catch (ApiException e)
            {
                messages.Add($"{label}: {e.Message}");
            }
        }

        switch (worked.Rule.Code)
        {
            case PlannerCatalog.Rooms:
                foreach (var line in kept) await Try(line.Key, "assignments", "accept-bed", line.Key, null);
                break;
            case PlannerCatalog.Capital:
                var priority = 0;
                foreach (var line in kept.Take(99))
                    await Try(line.Cells[1], "capital", "rank-request", line.Key, new() { ["thirdAmount"] = (++priority).ToString(CultureInfo.InvariantCulture) });
                break;
            case PlannerCatalog.MoveDays when worked.MoveDay is { } day:
                var staff = kept.Max(l => int.Parse(l.Cells[3], CultureInfo.InvariantCulture));
                if (staff > 0)
                    await Try("Staffing", "movedays", "plan-staffing", null, new()
                    {
                        ["propertyId"] = propertyId?.ToString(), ["targetDate"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["amount"] = staff.ToString(CultureInfo.InvariantCulture),
                    });
                break;
        }
        return (raised, messages);
    }

    private async Task<Worked> WorkAsync(UserRecord user, IReadOnlySet<string> permissions, string code, Guid? propertyId, IReadOnlyDictionary<string, string?>? input, CancellationToken ct)
    {
        var rule = PlannerCatalog.Find(code) ?? throw ApiException.NotFound();
        if (!rule.ReadPermissions.All(permissions.Contains)) throw ApiException.Forbidden();
        var (values, errors) = PlannerCatalog.Read(rule, input);
        if (rule.NeedsProperty && propertyId is null) errors["propertyId"] = ["Choose a property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        PlannerProperty? property = null;
        if (propertyId is { } id) property = await store.PropertyAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();
        var key = property?.PropertyKey ?? 0;
        var today = clock.Today;

        DateOnly? moveDay = null;
        PlanProposal proposal;
        switch (rule.Code)
        {
            case PlannerCatalog.Rooms:
                // The assignment review already applies the stated matching rule, so the planner and the page can never disagree.
                var review = await reviews.GetAsync(user, "assignments", propertyId, ct);
                var rows = review.Lists.FirstOrDefault(l => l.Key == "proposals")?.Rows ?? [];
                var waiting = review.Figures.FirstOrDefault(f => f.Key == "waiting")?.Value ?? 0;
                var lines = rows.Select(r => new PlanLineProposal(r.RowRef, [Text(r, 0), Text(r, 2), Text(r, 3)])).ToList();
                proposal = new PlanProposal("A bed for everyone signed for next fall",
                    ["Longest signed first", "The floor plan signed for, then shared preferences", "Held units are not offered", "No protected characteristic is used"],
                    ["Lease", "Bed", "Why"], lines, waiting > lines.Count ? [new PlanUnmet($"{waiting - lines.Count} residents", "No free bed to propose, or the list is longer than one page")] : []);
                break;
            case PlannerCatalog.Turns:
                proposal = Planners.Turns(await store.TurnsAsync(key, today, ct), values["crews"], today);
                break;
            case PlannerCatalog.MoveDays:
                var (day, slots) = await store.MoveDayAsync(key, today, ct);
                moveDay = day;
                proposal = Planners.MoveDay(slots, values["perStaff"]);
                break;
            case PlannerCatalog.Technician:
                proposal = Planners.Technician(await store.JobsAsync(key, today, ct), values["perDay"], today);
                break;
            case PlannerCatalog.Capital:
                var capital = await reviews.GetAsync(user, "capital", propertyId, ct);
                var headroom = capital.Figures.FirstOrDefault(f => f.Key == "headroom")?.Value;
                proposal = Planners.Capital(await store.CapitalAsync(user.Id, clock.UtcNow, property?.PropertyKey, ct), values["budget"], headroom?.ToString("0.00x", CultureInfo.InvariantCulture));
                break;
            default:
                proposal = Planners.Vendors(await store.QuotesAsync(key, today, ct), today);
                break;
        }
        if (proposal.Lines.Count > MaxLines)
            proposal = proposal with { Lines = proposal.Lines.Take(MaxLines).ToList(), Unmet = [.. proposal.Unmet, new PlanUnmet($"{proposal.Lines.Count - MaxLines} further lines", $"A plan holds {MaxLines}")] };
        return new Worked(rule, property, proposal, moveDay);
    }

    private static string Text(ReviewListRow row, int column) => Convert.ToString(row.Cells.GetValueOrDefault($"c{column}"), CultureInfo.InvariantCulture) ?? "";
}
