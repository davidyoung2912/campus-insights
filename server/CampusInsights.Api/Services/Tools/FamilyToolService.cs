using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using F = CampusInsights.Api.Domain.FamilyToolSpecs;

namespace CampusInsights.Api.Services;

public interface IFamilyToolService
{
    /// <summary>The code of the person's family relationship, the one their pages are drawn for.</summary>
    Task<string> RoleAsync(UserRecord user, CancellationToken ct);

    /// <summary>Runs one tool for that relationship. The caller has already checked the relationship gets it. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunAsync(UserRecord user, string role, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Reads for the Campus Family tools (docs/tool-expansion-plan.md, TA3). Every read is the relationship's own page service, resolved from the token, so a tool shows nothing a page would
/// not, a closed or unshared page stays closed or unshared, and a shared read is recorded for the resident as a page view is. Nothing is paid, signed, reported or sent.
/// </summary>
public sealed class FamilyToolService(IConstituentService constituents, IFamilyMoneyService money, IFamilyPayerService payer, IFamilyWorkService work, IFamilyGuarantorService guarantor,
    IFamilyMoveInService moveIn, IFamilySupporterService supporter, IFamilyDelegateService delegates, IFamilySharingService sharing, IClock clock) : IFamilyToolService
{
    public async Task<string> RoleAsync(UserRecord user, CancellationToken ct) => (await constituents.MeAsync(user, "family", null, ct)).Relationship.Code;

    public async Task<ToolResultData?> RunAsync(UserRecord user, string role, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var today = clock.Today;
        string? Chosen(string key) => choices.TryGetValue(key, out var v) ? v : null;
        DateOnly? Date(string key) => DateOnly.TryParseExact(Chosen(key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        decimal? Number(string key) => inputs.TryGetValue(key, out var v) ? v : null;

        Task<FamilyChargesData> Charges() => money.ChargesAsync(user, null, ct);
        Task<FamilyTasksData> Tasks() => work.TasksAsync(user, null, ct);
        Task<FamilyGuarantyData> Guaranty() => guarantor.GuarantyAsync(user, null, ct);
        Task<FamilySupportTasksData> GivenTasks() => role == F.Delegate ? delegates.TasksAsync(user, null, ct) : supporter.TasksAsync(user, null, ct);

        switch (code)
        {
            case "family-due-by": return ToolCalculators.FamilyDueBy(today, await Charges(), Date("by"));
            case "family-amount-covers": return ToolCalculators.FamilyAmountCovers(await Charges(), Number("amount"));
            case "family-autopay-check": return ToolCalculators.FamilyAutopayCheck(today, await payer.AutopayAsync(user, null, ct), await Charges());
            case "family-year-paid": return ToolCalculators.FamilyYearPaid(today, await Charges());
            case "family-payment-finder": return ToolCalculators.FamilyPaymentFinder(await payer.PaymentsAsync(user, null, ct), Chosen("find"));
            case "family-authority-runway":
            {
                var authority = await payer.AuthorityAsync(user, null, ct);
                // Charges close when the authority ends; the record does not.
                var charges = authority.Record?.State == FamilyPayerRules.Ended ? null : await Charges();
                return ToolCalculators.FamilyAuthorityRunway(today, authority, charges);
            }
            case "family-dispute-draft": return ToolCalculators.FamilyDisputeDraft(await payer.PaymentsAsync(user, null, ct), Chosen("payment"));

            case "family-do-by": return ToolCalculators.FamilyDoBy(today, await Tasks());
            case "family-insurance-cover": return ToolCalculators.FamilyInsuranceCover(await Tasks(), await Guaranty());
            case "family-obligation-changes": return ToolCalculators.FamilyObligationChanges(await Guaranty());
            case "family-limit-charges": return ToolCalculators.FamilyLimitCharges(await Guaranty(), await Charges());
            case "family-receipt-pack": return ToolCalculators.FamilyReceiptPack(await Tasks(), await Charges());

            case "family-leave-by":
            {
                var (shared, appointment) = await ArrivalAsync(user, role, ct);
                return ToolCalculators.FamilyLeaveBy(today, shared, appointment, (int?)Number(F.TravelMinutes), (int?)Number(F.BufferMinutes) ?? F.DefaultBufferMinutes);
            }
            case "family-still-to-do": return ToolCalculators.FamilyStillToDo(today, await moveIn.MoveInAsync(user, null, ct), await Tasks(), await Charges());
            case "family-new-notices":
            {
                var page = await moveIn.MoveInAsync(user, null, ct);
                return ToolCalculators.FamilyNewNotices(today, [.. page.Notices, .. page.Arrival], Date("since"));
            }

            case "family-countdown": return ToolCalculators.FamilyCountdown(today, await GivenTasks(), await sharing.ScopeAsync(user, null, ct));
            case "family-packing-trip": return ToolCalculators.FamilyPackingTrip(await supporter.ArrivalAsync(user, null, ct), await GivenTasks());
            case "family-who-handles": return ToolCalculators.FamilyWhoHandles(Chosen("about"));
            case "family-before-end":
                return ToolCalculators.FamilyBeforeEnd(today, await sharing.ScopeAsync(user, null, ct), await GivenTasks(), await supporter.CasesAsync(user, null, ct));

            case "family-arrival-timeline":
                return ToolCalculators.FamilyArrivalTimeline(await delegates.ArrivalAsync(user, null, ct), await GivenTasks(), await delegates.PickupsAsync(user, null, ct));
            case "family-delay-check": return ToolCalculators.FamilyDelayCheck(await delegates.ArrivalAsync(user, null, ct), today, Date("day"), Chosen("time"));
            case "family-pickup-card": return ToolCalculators.FamilyPickupCard(await delegates.PickupsAsync(user, null, ct));
            case "family-handover-note": return ToolCalculators.FamilyHandoverNote(await GivenTasks(), await delegates.ReceiptAsync(user, null, ct));

            case "family-my-dates": return ToolCalculators.FamilyMyDates(today, await DatesAsync(user, role, ct));
            case "family-what-can-see": return await WhatCanSeeAsync(user, role, ct);
            case "family-question-builder":
            {
                var (topics, property) = role switch
                {
                    F.Guarantor => (FamilyGuarantyRules.CaseTopics, (await Guaranty()).PropertyName),
                    F.Payer => (FamilyPayerRules.CaseTopics, (await payer.AuthorityAsync(user, null, ct)).PropertyName),
                    _ => (FamilySupporterRules.CaseTopics, (await constituents.MeAsync(user, "family", null, ct)).Relationship.PropertyName),
                };
                return ToolCalculators.FamilyQuestionBuilder(topics, property, Chosen("topic"), Chosen("question"));
            }
            case "family-notification-summary": return await NotificationsAsync(user, role, ct);
            default: return null;
        }
    }

    /// <summary>Whether the arrival time is shared with a supporter or delegate, and the time if it is.</summary>
    private async Task<(bool Shared, FamilyAppointmentData? Appointment)> ArrivalAsync(UserRecord user, string role, CancellationToken ct)
    {
        if (role == F.Delegate)
        {
            var theirs = await delegates.ArrivalAsync(user, null, ct);
            return (theirs.AppointmentShared, theirs.Appointment);
        }
        var shared = await supporter.ArrivalAsync(user, null, ct);
        return (shared.AppointmentShared, shared.Appointment);
    }

    private async Task<IReadOnlyList<DatedLine>> DatesAsync(UserRecord user, string role, CancellationToken ct)
    {
        var dates = new List<DatedLine>();
        async Task AddCharges() => dates.AddRange((await money.ChargesAsync(user, null, ct)).Charges.Where(c => c.State != FamilyMoneyRules.Paid).Select(c => new DatedLine(c.DueDate, $"{c.Title} due")));

        switch (role)
        {
            case F.Guarantor:
                dates.AddRange((await work.TasksAsync(user, null, ct)).Tasks.Where(t => t.State != FamilyTaskRules.Done).Select(t => new DatedLine(t.DueDate, t.Title)));
                await AddCharges();
                if ((await guarantor.GuarantyAsync(user, null, ct)).Record is { } g) dates.Add(new(g.EndDate, "Guaranty record ends"));
                break;
            case F.Payer:
                var authority = await payer.AuthorityAsync(user, null, ct);
                if (authority.Record is { } r) dates.Add(new(r.ExpiryDate, "Your authority ends"));
                if (authority.Record?.State != FamilyPayerRules.Ended) await AddCharges();
                if ((await payer.AutopayAsync(user, null, ct)).Mandate is { } m) dates.Add(new(m.EndDate, "Autopay ends"));
                break;
            default:
                var given = role == F.Delegate ? await delegates.TasksAsync(user, null, ct) : await supporter.TasksAsync(user, null, ct);
                dates.AddRange(given.Tasks.Where(t => t.State != FamilyTaskRules.Done).Select(t => new DatedLine(t.DueDate, t.Title)));
                var (_, appointment) = await ArrivalAsync(user, role, ct);
                if (appointment is not null) dates.Add(new(appointment.Date, "Arrival"));
                if ((await sharing.ScopeAsync(user, null, ct)).LastDay is { } last) dates.Add(new(last, "Last day of your access"));
                break;
        }
        return dates;
    }

    private async Task<ToolResultData> WhatCanSeeAsync(UserRecord user, string role, CancellationToken ct)
    {
        var today = clock.Today;
        if (role is F.Supporter or F.Delegate)
        {
            var scope = await sharing.ScopeAsync(user, null, ct);
            return ToolCalculators.FamilyWhatCanSee(scope.Shared.Select(t => t.Label).ToList(), [.. scope.NotShared.Select(t => t.Label), .. scope.Never], scope.LastDay, scope.EndsAtMoveIn, today);
        }
        DateOnly? until = role switch
        {
            F.Guarantor => (await guarantor.GuarantyAsync(user, null, ct)).Record?.EndDate,
            F.Payer => (await payer.AuthorityAsync(user, null, ct)).Record?.ExpiryDate,
            _ => null,
        };
        IReadOnlyList<string> sees = role switch
        {
            F.Guarantor => ["Your guaranty and the documents you are a party to", "Your tasks and the charges raised for a guarantor", "Move-in logistics and building notices"],
            F.Payer => ["The charges you are authorized to pay", "Your own payments, receipts and questions"],
            _ => ["Emergency building notices and your own contact choices"],
        };
        IReadOnlyList<string> never = role switch
        {
            F.Guarantor => ["The resident's full account history", "Service requests, messages or community activity"],
            F.Payer => ["Documents, signing or move-in information", "Maintenance or resident details"],
            _ => ["Money, the lease, documents or move-in tasks"],
        };
        return ToolCalculators.FamilyWhatCanSee(sees, never, until, false, today);
    }

    private async Task<ToolResultData> NotificationsAsync(UserRecord user, string role, CancellationToken ct)
    {
        switch (role)
        {
            case F.Guarantor:
                var n = await moveIn.NotificationsAsync(user, null, ct);
                return ToolCalculators.FamilyNotificationSummary(n.Categories.Select(c => (c.Title, c.Enabled)).ToList(), n.Log.Where(l => l.Sent).Select(l => l.Text).ToList());
            case F.Payer:
                var p = await payer.RemindersAsync(user, null, ct);
                return ToolCalculators.FamilyNotificationSummary(p.Categories.Select(c => (c.Title, c.Enabled)).ToList(), p.WouldSend.Select(l => l.Text).ToList());
            case F.Supporter:
                var s = await supporter.ContactAsync(user, null, ct);
                return ToolCalculators.FamilyNotificationSummary(s.Categories.Select(c => (c.Title, c.Enabled)).ToList(), s.WouldSend.Select(l => l.Text).ToList());
            default:
                var d = await delegates.NoticesAsync(user, null, ct);
                return ToolCalculators.FamilyNotificationSummary(d.Categories.Select(c => (c.Title, c.Enabled)).ToList(), []);
        }
    }
}
