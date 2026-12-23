using System.Security.Cryptography;
using System.Text;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public sealed record FamilyPaymentsFile(byte[] Bytes, string FileName, int Rows);

public interface IFamilyPayerService
{
    Task<FamilyPayerAuthorityData> AuthorityAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyPaymentsData> PaymentsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyPaymentsFile> ExportAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyAutopayViewData> AutopayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyAutopayViewData> SetAutopayAsync(UserRecord user, Guid? relationshipId, SetFamilyAutopayRequest request, CancellationToken ct);
    Task<FamilyAutopayViewData> EndAutopayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyRemindersData> RemindersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyRemindersData> SetReminderAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct);
    Task<FamilyPayerCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyPayerCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyPayerCaseRequest request, CancellationToken ct);
    Task<FamilyBillingAnswersData> AnswersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
}

/// <summary>
/// FAM10. A payer reads their own authority, payments, reminders and cases through their own PAYER relationship only. These stay open after the authority ends; the charges, payment and
/// notification routes do not (FamilyMoneyService and FamilyMoveInService check the same end date). Reminder choices and cases reuse the family tables of FAM4, FAM6 and FAM7.
/// </summary>
public sealed class FamilyPayerService(IFamilyPayerStore store, IFamilySupporterStore family, IAuditLog audit, IClock clock) : IFamilyPayerService
{
    public async Task<FamilyPayerAuthorityData> AuthorityAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var m = await store.MandateAsync(x.RelationshipKey, ct);
        FamilyPayerAuthorityRecordData? record = null;
        if (m is not null)
        {
            var from = DateOnly.FromDateTime(m.EffectiveDate);
            var to = DateOnly.FromDateTime(m.ExpiryDate);
            var state = FamilyPayerRules.State(from, to, clock.Today);
            record = new FamilyPayerAuthorityRecordData(m.SourceReference, FamilyPayerRules.BasisLabel(m.BasisCode), from, to, state, FamilyPayerRules.StateLabel(state));
        }
        // After the end the charges are closed, so the scope is not listed either.
        var scope = record?.State == FamilyPayerRules.Ended ? [] :
            (await store.ChargesAsync(x.ResidentProfileKey, ct)).Select(c => FamilyMoneyRules.ChargeTitle(c.ChargeCode)).Distinct().ToList();
        return new FamilyPayerAuthorityData(x.PropertyName, record, scope,
            "This comes from a simulated source. You may pay only the charges listed, and see nothing else of the resident's account. When the authority ends, charges and payment close; your history and receipts stay.", clock.Today);
    }

    public async Task<FamilyPaymentsData> PaymentsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var rows = await store.PaymentsAsync(x.RelationshipKey, ct);
        return new FamilyPaymentsData(FamilyMoneyRules.Currency, clock.UtcNow, rows.Select(Payment).ToList(),
            "Only your own payments are listed, with the states the simulated payment source reports. A refund or reversal is decided there, not here.");
    }

    public async Task<FamilyPaymentsFile> ExportAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var data = await PaymentsAsync(user, relationshipId, ct);
        var rows = data.Payments.Select(p => (IReadOnlyList<object?>)[p.TransactionReference, p.ChargeTitle, p.StatementReference, p.Amount, data.Currency, p.StatusLabel, p.ReceiptReference, p.CreatedAtUtc, p.UpdatedAtUtc]).ToList();
        var csv = CsvWriter.Write(["Campus Family: your own payments. A fictional demonstration."],
            ["Transaction reference", "Charge", "Statement reference", "Amount", "Currency", "Status", "Receipt", "Made (UTC)", "Last changed (UTC)"], rows);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_PAYMENTS_EXPORTED", "FamilyPaymentAttempt", null, AuditOutcome.Success, new { rows = rows.Count }, ct);
        return new FamilyPaymentsFile([.. new UTF8Encoding(true).GetPreamble(), .. Encoding.UTF8.GetBytes(csv)], "campus-family-payments.csv", rows.Count);
    }

    public async Task<FamilyAutopayViewData> AutopayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await AutopayViewAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyAutopayViewData> SetAutopayAsync(UserRecord user, Guid? relationshipId, SetFamilyAutopayRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var m = await store.MandateAsync(x.RelationshipKey, ct) ?? throw ApiException.Conflict("No payment authority is recorded for you, so autopay cannot be set.");
        if (FamilyPayerRules.ClosedReason(m.ExpiryDate, clock.Today) is { } closed) throw ApiException.Forbidden(closed);
        var errors = FamilyPayerRules.CheckAutopay(request.LimitAmount, request.EndDate, clock.Today, DateOnly.FromDateTime(m.ExpiryDate));
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await store.SetAutopayAsync(x.RelationshipKey, request.LimitAmount!.Value, request.EndDate!.Value, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_AUTOPAY_SET", "FamilyAutopay", null, AuditOutcome.Success, new { simulated = true }, ct);
        return await AutopayViewAsync(x, ct);
    }

    public async Task<FamilyAutopayViewData> EndAutopayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        if (!await store.EndAutopayAsync(x.RelationshipKey, clock.UtcNow, ct)) throw ApiException.Conflict("There is no autopay to end.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_AUTOPAY_ENDED", "FamilyAutopay", null, AuditOutcome.Success, null, ct);
        return await AutopayViewAsync(x, ct);
    }

    private async Task<FamilyAutopayViewData> AutopayViewAsync(PayerContext x, CancellationToken ct)
    {
        var m = await store.MandateAsync(x.RelationshipKey, ct);
        DateOnly? ends = m is null ? null : DateOnly.FromDateTime(m.ExpiryDate);
        var row = await store.AutopayAsync(x.RelationshipKey, ct);
        var mandate = row is null ? null : new FamilyAutopayData(row.LimitAmount, DateOnly.FromDateTime(row.EndDate), row.StartedAtUtc, DateOnly.FromDateTime(row.EndDate) < clock.Today);
        return new FamilyAutopayViewData(mandate, ends is { } d && d >= clock.Today, ends, FamilyPayerRules.MaxAutopayLimit,
            "A record of your choice only. No card or bank detail is asked for, and nothing is charged by itself in this demonstration. You can end it at any time.");
    }

    public async Task<FamilyRemindersData> RemindersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await ReminderDataAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyRemindersData> SetReminderAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var errors = FamilyPayerRules.CheckReminder(category, request.Enabled, request.Channel);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await family.SetPreferenceAsync(x.RelationshipKey, category, request.Enabled!.Value, request.Channel!, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CONTACT_CHANGED", "FamilyNotificationPref", null, AuditOutcome.Success,
            new { category, enabled = request.Enabled, channel = request.Channel }, ct);
        return await ReminderDataAsync(x, ct);
    }

    private async Task<FamilyRemindersData> ReminderDataAsync(PayerContext x, CancellationToken ct)
    {
        var chosen = (await family.PreferencesAsync(x.RelationshipKey, ct)).ToDictionary(p => p.CategoryCode);
        var categories = FamilyPayerRules.Reminders.Select(r => chosen.TryGetValue(r.Code, out var p)
            ? new FamilyReminderCategoryData(r.Code, r.Title, r.Explanation, p.IsEnabled, p.ChannelCode ?? FamilySupporterRules.DefaultChannel, p.UpdatedAtUtc)
            : new FamilyReminderCategoryData(r.Code, r.Title, r.Explanation, false, FamilySupporterRules.DefaultChannel, null)).ToList();
        var on = categories.Where(c => c.Enabled).ToDictionary(c => c.Code, c => FamilySupporterRules.ChannelLabel(c.Channel));

        var wouldSend = new List<FamilyContactLogData>();
        var mandate = await store.MandateAsync(x.RelationshipKey, ct);
        if (FamilyPayerRules.ClosedReason(mandate?.ExpiryDate, clock.Today) is null)
        {
            var today = clock.Today;
            if (on.TryGetValue(FamilyPayerRules.PayDue, out var due))
                foreach (var c in await store.ChargesAsync(x.ResidentProfileKey, ct))
                {
                    var state = FamilyMoneyRules.State(c.StatusCode, DateOnly.FromDateTime(c.DueDate), today);
                    if (state is FamilyMoneyRules.Overdue or FamilyMoneyRules.DueSoon)
                        wouldSend.Add(new(FamilyPayerRules.ReminderText(FamilyPayerRules.PayDue, c.ChargeCode, state == FamilyMoneyRules.Overdue), due));
                }
            foreach (var p in (await store.PaymentsAsync(x.RelationshipKey, ct)).Take(5))
            {
                var category = p.StatusCode switch
                {
                    FamilyPayerRules.Declined or FamilyPayerRules.Reversed => FamilyPayerRules.PayFailed,
                    FamilyPayerRules.Succeeded or FamilyPayerRules.Applied => FamilyPayerRules.PayConfirmed,
                    _ => null,
                };
                if (category is not null && on.TryGetValue(category, out var channel)) wouldSend.Add(new(FamilyPayerRules.ReminderText(category, p.ChargeCode), channel));
            }
        }
        return new FamilyRemindersData(categories, FamilySupporterRules.Channels.Select(c => new FamilyChannelData(c.Code, c.Label)).ToList(), wouldSend,
            "Each reminder is off until you turn it on. A reminder never states an amount. Nothing is emailed, texted or pushed: the list shows what would be.");
    }

    public async Task<FamilyPayerCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await CaseListAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyPayerCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyPayerCaseRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var own = (await store.PaymentsAsync(x.RelationshipKey, ct)).Select(p => p.ReferenceCode).ToList();
        var errors = FamilyPayerRules.CheckCase(request.TopicCode, request.Message, request.TransactionReference, own);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var reference = FamilySupporterRules.CaseReference(RandomNumberGenerator.GetBytes(6));
        var transaction = string.IsNullOrEmpty(request.TransactionReference) ? null : request.TransactionReference;
        if (!await store.AddCaseAsync(x.RelationshipKey, reference, request.TopicCode!, request.Message!.Trim(), transaction, FamilySupporterRules.MaxOpenCases, clock.UtcNow, ct))
            throw ApiException.Conflict($"You already have {FamilySupporterRules.MaxOpenCases} questions waiting for an answer.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CASE_OPENED", "FamilySupportCase", null, AuditOutcome.Success, new { topic = request.TopicCode }, ct);
        return await CaseListAsync(x, ct);
    }

    private async Task<FamilyPayerCasesData> CaseListAsync(PayerContext x, CancellationToken ct)
    {
        var cases = (await store.CasesAsync(x.RelationshipKey, ct)).Select(c => new FamilyCaseData(
            c.ReferenceCode, FamilyPayerRules.CaseTopicLabel(c.TopicCode), c.MessageText, c.StatusCode, c.AnswerText, c.CreatedAtUtc, c.AnsweredAtUtc, c.TransactionReference)).ToList();
        var own = (await store.PaymentsAsync(x.RelationshipKey, ct)).Select(p => p.ReferenceCode).ToList();
        return new FamilyPayerCasesData(FamilyPayerRules.CaseTopics.Select(t => new FamilyCaseTopicData(t.Code, t.Label)).ToList(), cases, own,
            "The property team sees that you are an authorized payer, what you write and the reference you choose. Never write card, bank or identity numbers. Nothing is approved or refunded here.");
    }

    public async Task<FamilyBillingAnswersData> AnswersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var mandate = await store.MandateAsync(x.RelationshipKey, ct);
        if (FamilyPayerRules.ClosedReason(mandate?.ExpiryDate, clock.Today) is { } closed) throw ApiException.Forbidden(closed);
        var charges = await store.ChargesAsync(x.ResidentProfileKey, ct);
        var answers = FamilyPayerRules.Answers(FamilyMoneyRules.BalanceDue(charges.Select(c => (c.Amount, c.StatusCode))), charges.Select(c => c.ChargeCode).ToList(),
            mandate is null ? null : DateOnly.FromDateTime(mandate.ExpiryDate));
        return new FamilyBillingAnswersData(answers.Select(a => new FamilyAnswerData(a.Code, a.Question, a.Text, a.Basis, true)).ToList(),
            "These are fixed answers about billing terms and your own charges. For anything else, ask a person from Payment support.");
    }

    private async Task<PayerContext> ContextAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await store.ContextAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.Forbidden("These pages are for an authorized payer.");

    private static FamilyPaymentData Payment(PayerPaymentRow p) => new(
        p.ReferenceCode, FamilyMoneyRules.ChargeTitle(p.ChargeCode), p.StatementReference, p.Amount, p.StatusCode, FamilyPayerRules.StatusLabel(p.StatusCode),
        p.ConfirmationReference, FamilyPayerRules.NextStep(p.StatusCode, p.ChargeStatusCode == FamilyMoneyRules.Due), p.CreatedAtUtc, p.UpdatedAtUtc);
}
