using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Cycles, read only.</summary>
public interface ICycleReader
{
    Task<CycleList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<CycleBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, Guid cycleId, CancellationToken ct);
}

public interface ICycleService : ICycleReader
{
    Task<CycleBoard> StartAsync(UserRecord user, IReadOnlySet<string> have, CycleStartRequest request, CancellationToken ct);
    Task<CycleBoard> CompleteAsync(UserRecord user, IReadOnlySet<string> have, Guid cycleId, Guid stepId, CycleCompleteRequest request, CancellationToken ct);
    Task<CycleList> ChangeStepAsync(UserRecord user, IReadOnlySet<string> have, string templateCode, string stepCode, CycleStepChangeRequest request, CancellationToken ct);
    Task<CycleList> AddStepAsync(UserRecord user, IReadOnlySet<string> have, string templateCode, CycleStepAddRequest request, CancellationToken ct);
    Task<int> SweepAsync(CancellationToken ct);
}

/// <summary>Operating cycles (collaboration C7). Time taken is reported by step, never by person.</summary>
public sealed class CycleService(ICycleStore store, IClock clock, IAuditLog audit) : ICycleService
{
    public static bool MayManage(IReadOnlySet<string> have) => have.Contains(PermissionCodes.ResponsibilityManage) || have.Contains(PermissionCodes.PlanApprove);

    public Task<int> SweepAsync(CancellationToken ct) => store.SweepAsync(clock.UtcNow, clock.Today, ct);

    /// <summary>The built-in templates with the managers' changes applied.</summary>
    private async Task<IReadOnlyList<(CycleTemplate Template, IReadOnlySet<string> Added)>> TemplatesAsync(CancellationToken ct)
    {
        var changes = (await store.ChangesAsync(ct)).ToLookup(c => c.TemplateCode);
        return CycleRules.Templates.Select(t =>
        {
            var mine = changes[t.Code].ToList();
            var steps = t.Steps.Select(s => mine.FirstOrDefault(c => c.StepCode == s.Code) is { } c ? s with { DueDay = c.DueDay } : s).ToList();
            var added = mine.Where(c => t.Steps.All(s => s.Code != c.StepCode)).ToList();
            steps.AddRange(added.Select(c => new CycleStepTemplate(c.StepCode, c.Title ?? c.StepCode, c.DutyCode, null, c.DueDay, c.PerProperty, null,
                c.AfterCodes.Split(',', StringSplitOptions.RemoveEmptyEntries))));
            return (t with { Steps = steps }, (IReadOnlySet<string>)added.Select(c => c.StepCode).ToHashSet(StringComparer.Ordinal));
        }).ToList();
    }

    private static string OwnerLabel(string? duty, string? role) => duty is not null ? ResponsibilityRules.Label(duty) : CycleRules.RoleLabel(role ?? "");

    private CycleSummary Summary(CycleRow c, IReadOnlyList<CycleStepRow> steps)
    {
        var template = CycleRules.Find(c.TemplateCode)!;
        var mine = steps.Where(s => s.CycleKey == c.CycleKey && s.Visible).ToList();
        return new CycleSummary(c.Id, c.TemplateCode, template.Label, CycleRules.PeriodLabel(template.Rhythm, c.PeriodStartDate), c.PeriodStartDate, mine.Count,
            mine.Count(s => s.StateCode == CycleRules.Done), mine.Count(s => s.StateCode != CycleRules.Done && s.DueDate < clock.Today), c.CompletedAtUtc is not null);
    }

    public async Task<CycleList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var cycles = await store.CyclesAsync(ct);
        var steps = await store.StepsAsync(user.Id, clock.UtcNow, null, ct);
        var templates = (await TemplatesAsync(ct)).Select(x => new CycleTemplateData(x.Template.Code, x.Template.Label, x.Template.Rhythm, x.Template.FromStart,
            x.Template.Steps.Select(s => new CycleTemplateStepData(s.Code, s.Title, s.DutyCode, OwnerLabel(s.DutyCode, s.RoleCode), s.DueDay, s.PerProperty, s.Evidence is not null,
                x.Added.Contains(s.Code), s.After)).ToList())).ToList();
        return new CycleList(cycles.Where(c => CycleRules.Find(c.TemplateCode) is not null).Select(c => Summary(c, steps)).ToList(), templates,
            ResponsibilityRules.Duties.Select(d => new CycleDuty(d.Code, d.Label)).ToList(), MayManage(have));
    }

    public async Task<CycleBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, Guid cycleId, CancellationToken ct)
    {
        var cycles = await store.CyclesAsync(ct);
        var cycle = cycles.FirstOrDefault(c => c.Id == cycleId && CycleRules.Find(c.TemplateCode) is not null) ?? throw ApiException.NotFound();
        var all = await store.StepsAsync(user.Id, clock.UtcNow, null, ct);
        var steps = all.Where(s => s.CycleKey == cycle.CycleKey).ToList();
        var states = steps.Select(s => s.State).ToList();
        var expected = CycleRules.Expected(states, clock.Today);
        var manages = MayManage(have);
        var waiting = states.Where(s => s.State != CycleRules.Done).ToList();

        var rows = steps.Where(s => s.Visible).Select(s =>
        {
            var open = s.StateCode != CycleRules.Done;
            var holds = open ? waiting.Where(w => CycleRules.Before(w, states).Any(b => b.Key == s.StepKey))
                .Select(w => steps.First(x => x.StepKey == w.Key).Title).Distinct().ToList() : [];
            return new CycleStepData(s.Id, s.StepCode, s.Title, s.PropertyId, s.PropertyName, OwnerLabel(s.DutyCode, s.RoleCode), s.OwnerName, s.DueDate, s.StateCode,
                open && s.DueDate < clock.Today, open ? expected[s.StepKey] : null, s.EvidenceCode is not null,
                s.StateCode == CycleRules.Open && s.EvidenceCode is null && (s.OwnerUserKey == user.Id || manages), holds, s.NoteText, s.CompletedAtUtc);
        }).ToList();

        var previous = cycles.Where(c => c.TemplateCode == cycle.TemplateCode && c.PeriodStartDate < cycle.PeriodStartDate).OrderByDescending(c => c.PeriodStartDate).FirstOrDefault();
        var before = previous is null ? [] : all.Where(s => s.CycleKey == previous.CycleKey).ToList();
        static decimal? Days(IEnumerable<CycleStepRow> rows)
        {
            var taken = rows.Where(r => r.OpenedAtUtc is not null && r.CompletedAtUtc is not null).Select(r => (decimal)(r.CompletedAtUtc!.Value - r.OpenedAtUtc!.Value).TotalDays).ToList();
            return taken.Count == 0 ? null : Math.Round(taken.Sum() / taken.Count, 1, MidpointRounding.AwayFromZero);
        }
        var times = steps.GroupBy(s => s.StepCode).Select(g => new CycleStepTime(g.Key, g.First().Title, Days(g), Days(before.Where(b => b.StepCode == g.Key)))).ToList();

        return new CycleBoard(Summary(cycle, all), clock.Today, rows, steps.Count == 0 ? null : steps.Max(s => s.DueDate), expected.Count == 0 ? null : expected.Values.Max(), times);
    }

    public async Task<CycleBoard> StartAsync(UserRecord user, IReadOnlySet<string> have, CycleStartRequest r, CancellationToken ct)
    {
        Require(have);
        var template = (await TemplatesAsync(ct)).Select(x => x.Template).FirstOrDefault(t => t.Code == r.TemplateCode) ?? throw Invalid("templateCode", "Choose a cycle.");
        if (r.PeriodStart is not { } start) throw Invalid("periodStart", "Choose the period.");
        if (CycleRules.PeriodProblem(template.Rhythm, start) is { } problem) throw Invalid("periodStart", problem);
        var id = await store.StartAsync(user.Id, clock.UtcNow, template, start, ct) ?? throw ApiException.Conflict("That period already has this cycle.");
        await audit.WriteAsync(user.ExternalSubject, "CYCLE_STARTED", "CYCLE", id, AuditOutcome.Success, new { template.Code, start }, ct);
        await SweepAsync(ct);
        return await BoardAsync(user, have, id, ct);
    }

    public async Task<CycleBoard> CompleteAsync(UserRecord user, IReadOnlySet<string> have, Guid cycleId, Guid stepId, CycleCompleteRequest r, CancellationToken ct)
    {
        var cycle = (await store.CyclesAsync(ct)).FirstOrDefault(c => c.Id == cycleId) ?? throw ApiException.NotFound();
        var step = (await store.StepsAsync(user.Id, clock.UtcNow, cycle.CycleKey, ct)).FirstOrDefault(s => s.Id == stepId && s.Visible) ?? throw ApiException.NotFound();
        if (step.EvidenceCode is not null) throw ApiException.Conflict("This step completes itself from the records.");
        if (step.OwnerUserKey != user.Id && !MayManage(have)) throw ApiException.Forbidden("The step's owner or a manager completes it.");
        var note = r.Note?.Trim();
        if (note?.Length > 300) throw Invalid("note", "Keep the note to 300 characters.");
        if (!await store.CompleteAsync(step.StepKey, user.Id, clock.UtcNow, string.IsNullOrEmpty(note) ? null : note, ct)) throw ApiException.Conflict("The step is not open.");
        await audit.WriteAsync(user.ExternalSubject, "CYCLE_STEP_COMPLETED", "CYCLE_STEP", stepId, AuditOutcome.Success, null, ct);
        await SweepAsync(ct);
        return await BoardAsync(user, have, cycleId, ct);
    }

    public async Task<CycleList> ChangeStepAsync(UserRecord user, IReadOnlySet<string> have, string templateCode, string stepCode, CycleStepChangeRequest r, CancellationToken ct)
    {
        Require(have);
        var template = (await TemplatesAsync(ct)).Select(x => x.Template).FirstOrDefault(t => t.Code == templateCode) ?? throw ApiException.NotFound();
        var step = template.Steps.FirstOrDefault(s => s.Code == stepCode) ?? throw ApiException.NotFound();
        CheckDay(r.DueDay);
        await store.SaveChangeAsync(user.Id, clock.UtcNow, new CycleTemplateChange
        {
            TemplateCode = templateCode, StepCode = stepCode, Title = step.Title, DutyCode = step.DutyCode, DueDay = r.DueDay, PerProperty = step.PerProperty, AfterCodes = string.Join(",", step.After),
        }, ct);
        await audit.WriteAsync(user.ExternalSubject, "CYCLE_TEMPLATE_CHANGED", "CYCLE_TEMPLATE", null, AuditOutcome.Success, new { templateCode, stepCode, r.DueDay }, ct);
        return await ListAsync(user, have, ct);
    }

    public async Task<CycleList> AddStepAsync(UserRecord user, IReadOnlySet<string> have, string templateCode, CycleStepAddRequest r, CancellationToken ct)
    {
        Require(have);
        var template = (await TemplatesAsync(ct)).Select(x => x.Template).FirstOrDefault(t => t.Code == templateCode) ?? throw ApiException.NotFound();
        var title = r.Title?.Trim() ?? "";
        if (title.Length is < CycleRules.MinTitleLength or > CycleRules.MaxTitleLength) throw Invalid("title", $"Use {CycleRules.MinTitleLength} to {CycleRules.MaxTitleLength} characters.");
        if (!ResponsibilityRules.IsDuty(r.DutyCode)) throw Invalid("dutyCode", "Choose who does it.");
        CheckDay(r.DueDay);
        var after = (r.After ?? []).Distinct().ToList();
        if (after.Any(a => template.Steps.All(s => s.Code != a))) throw Invalid("after", "Choose steps of this cycle.");
        var code = $"ADDED_{template.Steps.Count + 1}";
        await store.SaveChangeAsync(user.Id, clock.UtcNow, new CycleTemplateChange
        {
            TemplateCode = templateCode, StepCode = code, Title = title, DutyCode = r.DutyCode, DueDay = r.DueDay, PerProperty = r.PerProperty, AfterCodes = string.Join(",", after),
        }, ct);
        await audit.WriteAsync(user.ExternalSubject, "CYCLE_TEMPLATE_CHANGED", "CYCLE_TEMPLATE", null, AuditOutcome.Success, new { templateCode, stepCode = code }, ct);
        return await ListAsync(user, have, ct);
    }

    private static void Require(IReadOnlySet<string> have)
    {
        if (!MayManage(have)) throw ApiException.Forbidden("Starting and changing cycles is a manager's job.");
    }

    private static void CheckDay(int day)
    {
        if (Math.Abs(day) > CycleRules.MaxDueDay) throw Invalid("dueDay", $"Use a day within {CycleRules.MaxDueDay} of the period.");
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
