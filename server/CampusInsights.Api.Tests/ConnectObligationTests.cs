using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class ConnectObligationTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("COMPLETE", "COMPLETE", true)]
    [InlineData("ACCEPTED", "ACCEPTED", true)]
    [InlineData("COMPLETE", "INCOMPLETE", false)]
    [InlineData("IN_PROGRESS", "COMPLETE", false)]
    public void An_obligation_is_complete_only_with_its_evidence(string status, string evidence, bool expected) =>
        Assert.Equal(expected, ConnectObligationRules.IsComplete(status, evidence));

    [Fact]
    public void Timing_follows_the_due_date_and_the_as_of_date()
    {
        Assert.Equal("DONE", ConnectObligationRules.Timing(Today.AddDays(-30), true, Today));
        Assert.Equal("OVERDUE", ConnectObligationRules.Timing(Today.AddDays(-1), false, Today));
        Assert.Equal("DUE_SOON", ConnectObligationRules.Timing(Today, false, Today));
        Assert.Equal("DUE_SOON", ConnectObligationRules.Timing(Today.AddDays(ConnectObligationRules.DueSoonDays), false, Today));
        Assert.Equal("UPCOMING", ConnectObligationRules.Timing(Today.AddDays(ConnectObligationRules.DueSoonDays + 1), false, Today));
    }

    [Theory]
    [InlineData("DOC-RPT-2026.Q4", true)]
    [InlineData("abc", true)]
    [InlineData("ab", false)]
    [InlineData("https://x.test/a", false)]
    [InlineData("DOC 1", false)]
    [InlineData("-DOC1", false)]
    [InlineData("", false)]
    public void A_reference_code_is_a_code_never_a_link(string code, bool ok) => Assert.Equal(ok, ConnectObligationRules.ReferenceProblem(code) is null);

    [Fact]
    public void A_reference_code_has_a_length_range()
    {
        Assert.Null(ConnectObligationRules.ReferenceProblem(new string('A', ConnectObligationRules.ReferenceMax)));
        Assert.NotNull(ConnectObligationRules.ReferenceProblem(new string('A', ConnectObligationRules.ReferenceMax + 1)));
    }

    [Fact]
    public void A_note_holds_no_address_or_link()
    {
        Assert.Null(ConnectObligationRules.NoteProblem(null));
        Assert.Null(ConnectObligationRules.NoteProblem("Held on site."));
        Assert.NotNull(ConnectObligationRules.NoteProblem("write to a@b.test"));
        Assert.NotNull(ConnectObligationRules.NoteProblem("see https://x.test"));
        Assert.NotNull(ConnectObligationRules.NoteProblem("see www.x.test"));
        Assert.NotNull(ConnectObligationRules.NoteProblem(new string('x', 201)));
    }

    [Fact]
    public void A_record_needs_a_known_kind_and_owner()
    {
        Assert.Null(ConnectObligationRules.RecordProblem("MINUTES", "CAMPUS"));
        Assert.NotNull(ConnectObligationRules.RecordProblem("NOTES", "CAMPUS"));
        Assert.NotNull(ConnectObligationRules.RecordProblem("DECISION", "THEM"));
        Assert.NotNull(ConnectObligationRules.RecordProblem(null, null));
    }

    [Fact]
    public void Evidence_is_refused_for_a_complete_obligation_or_when_one_is_waiting()
    {
        Assert.Null(ConnectObligationRules.SubmitProblem(false, false));
        Assert.NotNull(ConnectObligationRules.SubmitProblem(true, false));
        Assert.NotNull(ConnectObligationRules.SubmitProblem(false, true));
    }

    [Fact]
    public void Every_return_reason_has_a_sentence_for_the_partner() =>
        Assert.All(ConnectObligationRules.ReturnReasons, r => Assert.False(string.IsNullOrWhiteSpace(ConnectObligationRules.ReasonTitle(r))));

    private static ConnectAgreementRow Agreement() => new() { PublicId = Guid.NewGuid(), AgreementCode = "P3-X" };

    [Fact]
    public void The_register_counts_what_is_outstanding_and_orders_the_calendar_by_date()
    {
        var b = new ConnectObligationBundle();
        b.Obligations.Add(new ConnectObligationRow { Code = "A", Name = "Done one", DueDate = new DateTime(2026, 10, 31), Status = "COMPLETE", EvidenceStatus = "COMPLETE" });
        b.Obligations.Add(new ConnectObligationRow { Code = "B", Name = "Late one", DueDate = new DateTime(2026, 12, 1), Status = "IN_PROGRESS", EvidenceStatus = "NOT_STARTED" });
        b.Obligations.Add(new ConnectObligationRow { Code = "C", Name = "Soon one", DueDate = new DateTime(2026, 12, 20), Status = "OPEN", EvidenceStatus = "NOT_STARTED" });
        b.Evidence.Add(new ConnectEvidenceRow { Id = Guid.NewGuid(), ObligationCode = "C", Title = "t", ReferenceCode = "DOC-1", Status = "SUBMITTED", SubmittedAtUtc = new DateTime(2026, 12, 13) });
        b.Records.Add(new ConnectRecordRow { Id = Guid.NewGuid(), Kind = "REMEDIATION", Title = "Fix", OwnerSide = "PARTNER", DueDate = new DateTime(2026, 12, 16), Status = "OPEN", CreatedAtUtc = new DateTime(2026, 12, 10) });
        var d = ConnectObligationService.Build(Agreement(), b, Today, true);
        Assert.Equal(new ConnectObligationCountsData(3, 1, 1, 1, 1, 1), d.Counts);
        Assert.Equal(["B", "Fix", "C"], d.Calendar.Select(c => c.Reference == "Remediation step" ? c.Title : c.Reference!).ToArray());
        Assert.False(d.Obligations.Single(o => o.Code == "A").CanSubmitEvidence);
        Assert.True(d.Obligations.Single(o => o.Code == "B").CanSubmitEvidence);
        Assert.False(d.Obligations.Single(o => o.Code == "C").CanSubmitEvidence);
    }

    [Fact]
    public void A_partner_without_the_submit_entitlement_is_offered_no_form()
    {
        var b = new ConnectObligationBundle();
        b.Obligations.Add(new ConnectObligationRow { Code = "B", Name = "Late one", DueDate = new DateTime(2026, 12, 1), Status = "OPEN", EvidenceStatus = "NOT_STARTED" });
        var o = ConnectObligationService.Build(Agreement(), b, Today, false).Obligations.Single();
        Assert.False(o.CanSubmitEvidence);
        Assert.Null(o.SubmitBlockedReason);
    }

    [Fact]
    public void A_returned_submission_shows_its_fixed_reason_and_a_waiting_one_none()
    {
        var b = new ConnectObligationBundle();
        b.Obligations.Add(new ConnectObligationRow { Code = "B", Name = "n", DueDate = new DateTime(2026, 12, 1), Status = "OPEN", EvidenceStatus = "NOT_STARTED" });
        b.Evidence.Add(new ConnectEvidenceRow { Id = Guid.NewGuid(), ObligationCode = "B", Title = "t", ReferenceCode = "DOC-2", Status = "RETURNED", ReturnReason = "INCOMPLETE", SubmittedAtUtc = new DateTime(2026, 12, 2), ReviewedAtUtc = new DateTime(2026, 12, 3) });
        var s = ConnectObligationService.Build(Agreement(), b, Today, true).Obligations.Single().Submissions.Single();
        Assert.Equal(ConnectObligationRules.ReasonTitle("INCOMPLETE"), s.ReturnReason);
        Assert.Equal("Sent back", s.StatusLabel);
    }
}
