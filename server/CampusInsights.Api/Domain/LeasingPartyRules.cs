namespace CampusInsights.Api.Domain;

/// <summary>One person who has to sign: the applicant, or an accepted co-applicant or guarantor. Only the signature service's status is held.</summary>
public sealed record SignerState(string Label, string Status);

/// <summary>
/// LSG11 (pure, tested): the co-applicant and guarantor of an application, the fee and deposit, the signature statuses and when the application system may report a signed lease.
/// The signature service, the payment page and the invitation message are all simulated: nothing is sent, charged or signed. A payment's amount is the property's published figure, never a value from
/// the request, and no card or bank detail exists anywhere. <b>The limits are untuned</b> (docs/kpi-fixtures.md section 69).
/// </summary>
public static class LeasingPartyRules
{
    public const int InvitationDays = 14;

    public const string CoApplicant = "CO_APPLICANT", Guarantor = "GUARANTOR";
    public const string Pending = "PENDING", Accepted = "ACCEPTED", Revoked = "REVOKED", Expired = "EXPIRED";

    public const string ApplicationFee = "APPLICATION_FEE", SecurityDeposit = "SECURITY_DEPOSIT";
    public const string FeeDue = "DUE", FeePaid = "PAID", FeeNotYet = "NOT_YET";

    public const string NotSigned = "NOT_SIGNED", Signed = "SIGNED", SignatureDeclined = "DECLINED";

    public const string IncomeRequirement = "INCOME";

    public static bool IsKind(string? kind) => kind is CoApplicant or Guarantor;

    public static string KindLabel(string kind) => kind == Guarantor ? "Guarantor" : "Co-applicant";

    public static string EffectiveStatus(string stored, DateTime expiresAtUtc, DateTime nowUtc) => stored == Pending && expiresAtUtc <= nowUtc ? Expired : stored;

    /// <summary>A co-applicant joins an application before it is sent; a guarantor may be added until the lease is signed.</summary>
    public static bool CanInvite(string kind, bool open, DateTime? submittedAtUtc, string stage) =>
        open && stage != LeasingApplicationRules.LeaseExecuted && (kind == Guarantor || submittedAtUtc is null);

    /// <summary>An invitation that is still waiting can always be withdrawn; an accepted person can be removed only before the application is sent.</summary>
    public static bool CanRemove(string status, DateTime? submittedAtUtc) => status == Pending || (status == Accepted && submittedAtUtc is null);

    /// <summary>The documents a party gives: a co-applicant those of their own applicant type (the housing reference is the applicant's alone), a guarantor proof of income.</summary>
    public static IReadOnlyList<ApplicationRequirement> PartyDocuments(string kind, IReadOnlyList<ApplicationRequirement> requirements) =>
        requirements.Where(r => r.Kind == LeasingApplicationRules.Document && (kind == Guarantor ? r.Code == IncomeRequirement : r.Code != "HOUSING_REF")).ToList();

    public static bool PartyReady(string kind, string identity, string? applicantType, IReadOnlyList<ApplicationRequirement> documents, IReadOnlyDictionary<string, string> latest) =>
        identity == LeasingApplicationRules.Verified
        && (kind == Guarantor || applicantType is not null)
        && documents.All(d => latest.TryGetValue(d.Code, out var status) && status != LeasingApplicationRules.DocReplace);

    /// <summary>A party's own checklist: the identity check, their details (co-applicant only), their documents and their signature.</summary>
    public static IReadOnlyList<ApplicationTask> PartyTasks(string kind, string identity, string? applicantType, IReadOnlyList<ApplicationRequirement> documents,
        IReadOnlyDictionary<string, string> latest, string signature, string stage)
    {
        static ApplicationTask Task(string code, string title, string explain, string status, string note) =>
            new(new ApplicationRequirement(code, code, title, explain, "Campus Leasing", "APPLICANT", null), status, note, null);
        const string done = LeasingApplicationRules.Completed, todo = LeasingApplicationRules.Waiting, blocked = LeasingApplicationRules.Blocked;
        var verified = identity == LeasingApplicationRules.Verified;
        var list = new List<ApplicationTask>
        {
            Task("IDENTITY", "Check who you are", "An identity service checks you before you add anything.", verified ? done : todo, LeasingApplicationRules.IdentityNote(identity)),
        };
        if (kind == CoApplicant)
            list.Add(Task("DETAILS", "Your details", "What best describes you decides which documents you need.", applicantType is null ? todo : done, applicantType is null ? "Choose what best describes you." : "Saved."));
        foreach (var d in documents)
        {
            var (status, note) = !latest.TryGetValue(d.Code, out var v) ? (todo, "Nothing sent yet.")
                : v == LeasingApplicationRules.DocReplace ? (todo, "A replacement is needed. See Corrections.")
                : (done, v == LeasingApplicationRules.DocAccepted ? "Accepted." : "Sent, waiting for the property to review it.");
            list.Add(new ApplicationTask(d, status, note, null));
        }
        list.Add(signature == Signed ? Task("SIGNATURE", "Sign the lease", "Signing happens in a signature service.", done, "You signed.")
            : Task("SIGNATURE", "Sign the lease", "Signing happens in a signature service.", stage == LeasingApplicationRules.LeasePreparation ? todo : blocked,
                stage == LeasingApplicationRules.LeasePreparation ? "Sign on the signature page." : "Signing comes after the lease is prepared."));
        return list;
    }

    /// <summary>Whether a published fee can be paid now. The application fee is paid once the details are saved; the deposit only after an approval.</summary>
    public static string FeeState(string code, bool paid, bool detailsDone, string stage)
    {
        if (paid) return FeePaid;
        var due = code == SecurityDeposit
            ? stage is LeasingApplicationRules.Approved or LeasingApplicationRules.LeasePreparation
            : detailsDone && stage != LeasingApplicationRules.Declined;
        return due ? FeeDue : FeeNotYet;
    }

    public static bool CanSign(string stage, string status) => stage == LeasingApplicationRules.LeasePreparation && status != Signed;

    public static string SignatureLabel(string status) => status switch { Signed => "Signed", SignatureDeclined => "Declined", _ => "Not signed" };

    /// <summary>Why the application system cannot yet report a signed lease, or null when it can.</summary>
    public static string? LeaseBlocked(bool guarantorRequired, bool hasReadyGuarantor, bool partiesReady, bool invitationWaiting, IReadOnlyList<SignerState> signers, bool depositDue)
    {
        if (invitationWaiting) return "An invitation is still waiting. It must be accepted or withdrawn.";
        if (guarantorRequired && !hasReadyGuarantor) return "A guarantor must be invited and finish their part.";
        if (!partiesReady) return "Everyone on the application must finish their part.";
        if (signers.Any(s => s.Status != Signed)) return "Everyone on the application must sign.";
        return depositDue ? "The security deposit is not paid." : null;
    }

    public static string PaymentReference(Guid id) => "SIM-PAY-" + id.ToString("N")[..8].ToUpperInvariant();

    public static string SignatureReference(Guid id) => "SIM-SIGN-" + id.ToString("N")[..8].ToUpperInvariant();

    public static IReadOnlyList<string> WillSee(string kind) => kind == Guarantor
        ? ["The property applied for and where the application stands", "Your own identity check, proof of income and signature"]
        : ["The property applied for and where the application stands", "Your own identity check, details, documents and signature"];

    public static IReadOnlyList<string> WillNotSee() =>
        ["The applicant's details, documents and messages", "Payments made by the applicant", "Screening results or underwriting"];

    public static IReadOnlyDictionary<string, string[]> CheckAcceptance(string? displayName, string? password, bool confirmed)
    {
        var errors = new Dictionary<string, string[]>();
        var name = displayName?.Trim() ?? "";
        if (name.Length is < 1 or > 80) errors["displayName"] = ["Enter the name you want shown, up to 80 characters."];
        if (password is null || password.Length < FamilyInvitationRules.MinPasswordLength) errors["password"] = [$"Use at least {FamilyInvitationRules.MinPasswordLength} characters."];
        else if (password.Length > 200) errors["password"] = ["Use at most 200 characters."];
        if (!confirmed) errors["confirmed"] = ["Confirm that you have reviewed what you will and will not see."];
        return errors;
    }
}
