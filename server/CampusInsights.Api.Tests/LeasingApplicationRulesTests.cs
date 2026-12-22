using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingApplicationRules;

namespace CampusInsights.Api.Tests;

/// <summary>LSG10: the applicant checklist, sending, identity states and the status the source may report.</summary>
public class LeasingApplicationRulesTests
{
    private static readonly IReadOnlyList<ApplicationRequirement> Requirements =
    [
        new("DETAILS", "DETAILS", "Details", "", "", "APPLICANT", 3),
        new("ENROLMENT", "DOCUMENT", "Enrolment", "", "", "APPLICANT", 7),
        new("HOUSING_REF", "DOCUMENT", "Reference", "", "", "APPLICANT", 10),
        new("FEE", "FEE", "Fee", "", "", "APPLICANT", null),
    ];

    private static ApplicationFacts Facts(Dictionary<string, string>? documents = null, bool firstTime = false, string identity = R.Verified, DateTime? submitted = null, bool open = true) =>
        new("STUDENT", "FALL_2027", "PRIVATE", 12, firstTime, identity, new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), submitted, R.Started, open, documents ?? []);

    [Fact]
    public void Each_task_says_where_it_stands_and_when_it_is_due()
    {
        var tasks = R.Tasks(Requirements, Facts(new() { ["ENROLMENT"] = R.DocReplace }, firstTime: true));
        Assert.Equal([R.Completed, R.Waiting, R.Waived, R.Blocked], tasks.Select(t => t.Status).ToArray());
        Assert.Equal(new DateOnly(2026, 12, 8), tasks[1].DueDate);
        Assert.Null(tasks[3].DueDate);
    }

    [Fact]
    public void Sending_needs_identity_details_and_every_document_that_applies()
    {
        Assert.Equal("Check who you are first.", R.SubmitBlocked(Requirements, Facts(identity: R.Pending)));
        Assert.NotNull(R.SubmitBlocked(Requirements, Facts(new() { ["ENROLMENT"] = R.DocSubmitted })));
        Assert.Null(R.SubmitBlocked(Requirements, Facts(new() { ["ENROLMENT"] = R.DocSubmitted }, firstTime: true)));
        Assert.Null(R.SubmitBlocked(Requirements, Facts(new() { ["ENROLMENT"] = R.DocAccepted, ["HOUSING_REF"] = R.DocSubmitted })));
        Assert.NotNull(R.SubmitBlocked(Requirements, Facts(new() { ["ENROLMENT"] = R.DocReplace }, firstTime: true)));
        Assert.NotNull(R.SubmitBlocked(Requirements, Facts(submitted: DateTime.UnixEpoch)));
        Assert.NotNull(R.SubmitBlocked(Requirements, Facts(open: false)));
    }

    [Fact]
    public void The_source_reports_only_in_order_and_never_before_the_application_is_sent()
    {
        Assert.Empty(R.SourceReports(R.Started));
        Assert.Empty(R.SourceReports(R.ActionRequired));
        Assert.Equal([R.Awaiting, R.Approved, R.Declined], R.SourceReports(R.Submitted));
        Assert.Equal([R.LeasePreparation], R.SourceReports(R.Approved));
        Assert.False(R.CanReview(R.Approved));
    }

    [Fact]
    public void A_failed_identity_check_can_start_again()
    {
        Assert.True(R.CanStartIdentity(R.Failed));
        Assert.False(R.CanStartIdentity(R.Pending));
        Assert.Empty(R.IdentityReports(R.Verified));
    }

    [Fact]
    public void A_question_takes_a_listed_topic_and_no_contact_details()
    {
        Assert.Empty(R.CheckQuestion("STATUS", null));
        Assert.True(R.CheckQuestion("NOPE", null).ContainsKey("topic"));
        Assert.True(R.CheckQuestion("STATUS", "write to me at a@b.co").ContainsKey("note"));
        Assert.True(R.CheckQuestion("STATUS", "see www.example.test").ContainsKey("note"));
    }

    [Fact]
    public void A_decision_message_gives_no_reason_and_a_way_to_ask()
    {
        Assert.Contains("question", R.DecisionMessage(R.Declined)!.Value.Body);
        Assert.Null(R.DecisionMessage(R.Awaiting));
    }
}
