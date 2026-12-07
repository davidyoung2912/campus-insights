using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Approval before distribution (E14-S06), pure. An INTERNAL report needs no approval. A PARTNER or INVESTOR report may only be authored by someone holding that audience's own read grant
/// (a separate grant, never inherited from portfolio access), must be submitted, and can be exported only once somebody else holding <c>REPORTS.APPROVE</c> has approved it. A report can be edited only while it is a draft or
/// rejected (an INTERNAL report always), so an approved report cannot change after approval.
/// </summary>
public static class ReportApproval
{
    public const string Draft = "DRAFT";
    public const string Pending = "PENDING_APPROVAL";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";

    public const string Internal = "INTERNAL";
    public const string Partner = "PARTNER";
    public const string Investor = "INVESTOR";

    public static readonly IReadOnlySet<string> Audiences = new HashSet<string>([Internal, Partner, Investor], StringComparer.Ordinal);

    public static bool NeedsApproval(string audience) => audience != Internal;

    /// <summary>The read grant an author needs for the audience, or null for INTERNAL.</summary>
    public static string? AuthorPermission(string audience) => audience switch { Partner => PermissionCodes.PartnerRead, Investor => PermissionCodes.InvestorRead, _ => null };

    /// <summary>A report may be edited (renamed, redefined, given another audience) unless it is an outside report that is waiting for a decision or already approved: an approved report cannot change after approval.</summary>
    public static bool CanEdit(string audience, string status) => !NeedsApproval(audience) || status is Draft or Rejected;

    public static bool CanSubmit(string audience, string status) => NeedsApproval(audience) && status is Draft or Rejected;

    /// <summary>An export may be queued, run or downloaded: always for INTERNAL, only once APPROVED otherwise.</summary>
    public static bool MayExport(string audience, string status) => !NeedsApproval(audience) || status == Approved;

    /// <summary>The problem with a decision, or null when it may go ahead. The approver must not be the author, and the report must be waiting.</summary>
    public static string? DecisionProblem(string status, bool approverIsAuthor) =>
        approverIsAuthor ? "An author cannot approve or reject their own report." : status != Pending ? "Only a report waiting for approval can be decided." : null;
}
