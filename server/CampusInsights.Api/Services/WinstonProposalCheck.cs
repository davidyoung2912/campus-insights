using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IWinstonProposalCheck
{
    Task<string?> ProblemAsync(UserRecord user, string kind, ProposalParams p, CancellationToken ct);
}

/// <summary>
/// The second half of a proposal preview: can this person reach the record the step names, and is it in a state the step applies to. It only reads, through the same scoped services and
/// stores the screens use, so Review fails early rather than Confirm failing late. The endpoint that Confirm calls still checks everything again; this decides nothing about access.
/// </summary>
public sealed class WinstonProposalCheck(IActionService actions, IReportStore reports, IReportCollabService collaboration, IPartnerWorkService partners, IDevelopmentGateService gates) : IWinstonProposalCheck
{
    public const string Unreachable = "That record is not available to you, or no longer exists.";

    public async Task<string?> ProblemAsync(UserRecord user, string kind, ProposalParams p, CancellationToken ct)
    {
        try
        {
            switch (kind)
            {
                case ProposalKinds.CommentAction:
                    await actions.GetActionAsync(user, p.ActionId!.Value, ct);
                    return null;
                case ProposalKinds.UpdateAction:
                    var action = await actions.GetActionAsync(user, p.ActionId!.Value, ct);
                    if (p.ActionStatusCode is { } next && !Lifecycle.CanMoveAction(action.StatusCode, next)) return $"An action that is {action.StatusCode} cannot move to {next}.";
                    if (p.AssigneeUserId is { } who)
                    {
                        if (action.PropertyId is not { } at || !(await actions.ListAssigneesAsync(user, at, ct)).Any(a => a.UserId == who)) return "That person cannot be given this action.";
                    }
                    return null;
                case ProposalKinds.UpdateException:
                    var exception = await actions.GetExceptionAsync(user, p.ExceptionId!.Value, ct);
                    return Lifecycle.CanMoveException(exception.StatusCode, p.StatusCode!) ? null : $"An exception that is {exception.StatusCode} cannot move to {p.StatusCode}.";
                case ProposalKinds.CreateAction:
                    if (p.ExceptionId is { } source) await actions.GetExceptionAsync(user, source, ct);
                    return null;
                case ProposalKinds.BulkActions:
                    foreach (var id in p.ExceptionIds!.Distinct())
                    {
                        var each = await actions.GetExceptionAsync(user, id, ct);
                        if (Lifecycle.ExceptionClosed(each.StatusCode)) return "One of those exceptions has been closed. Choose again.";
                    }
                    return null;
                case ProposalKinds.SubmitReport:
                case ProposalKinds.SetSchedule:
                case ProposalKinds.RequestRecipient:
                    if (await reports.GetReportAsync(user.Id, p.ReportId!.Value, ct) is not { } report) return Unreachable;
                    if (kind == ProposalKinds.SubmitReport && !ReportApproval.CanSubmit(report.AudienceCode, report.ApprovalStatusCode)) return "Only a draft or rejected partner or investor report can be submitted.";
                    if (kind == ProposalKinds.SetSchedule && !ReportApproval.MayExport(report.AudienceCode, report.ApprovalStatusCode)) return "This report must be approved before it can be scheduled.";
                    if (kind == ProposalKinds.RequestRecipient && !(await collaboration.CandidatesAsync(user, ct)).Items.Any(c => c.UserId == p.RecipientUserId)) return "That person cannot be asked for as a recipient.";
                    return null;
                case ProposalKinds.AddMeetingItem:
                case ProposalKinds.RecordMeeting:
                    if (p.PackId is not { } pack) return null;
                    return (await collaboration.PacksAsync(user, ct)).Items.Any(x => x.PackId == pack) ? null : Unreachable;
                case ProposalKinds.PartnerIssue:
                    await partners.IssuesAsync(user, p.AgreementId!.Value, ct);
                    return null;
                case ProposalKinds.GateEvidence:
                    var project = await gates.GatesAsync(user, p.ProjectId!.Value, ct);
                    return project.Gates.Any(g => g.GateId == p.GateId && g.StatusCode == "PENDING") ? null : "That gate is not waiting for a decision.";
                default:
                    return null;
            }
        }
        catch (ApiException e) when (e.Status is 403 or 404)
        {
            return Unreachable;
        }
    }
}
