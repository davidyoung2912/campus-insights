using CampusInsights.Api.Domain;
using P = CampusInsights.Api.Domain.LeasingPartyRules;
using R = CampusInsights.Api.Domain.LeasingApplicationRules;

namespace CampusInsights.Api.Tests;

/// <summary>LSG11: who may be invited or removed, a party's own steps, fees, signatures and when a signed lease may be reported.</summary>
public class LeasingPartyRulesTests
{
    private static readonly IReadOnlyList<ApplicationRequirement> Requirements =
    [
        new("ENROLMENT", "DOCUMENT", "Enrolment", "", "", "APPLICANT", 7),
        new("INCOME", "DOCUMENT", "Income", "", "", "APPLICANT", 7),
        new("HOUSING_REF", "DOCUMENT", "Reference", "", "", "APPLICANT", 10),
        new("FEE", "FEE", "Fee", "", "", "APPLICANT", null),
    ];

    [Fact]
    public void A_co_applicant_joins_before_sending_and_a_guarantor_until_the_lease_is_signed()
    {
        Assert.True(P.CanInvite(P.CoApplicant, true, null, R.Started));
        Assert.False(P.CanInvite(P.CoApplicant, true, DateTime.UnixEpoch, R.Submitted));
        Assert.True(P.CanInvite(P.Guarantor, true, DateTime.UnixEpoch, R.Approved));
        Assert.False(P.CanInvite(P.Guarantor, true, DateTime.UnixEpoch, R.LeaseExecuted));
        Assert.False(P.CanInvite(P.Guarantor, false, null, R.Started));
        Assert.True(P.CanRemove(P.Pending, DateTime.UnixEpoch));
        Assert.False(P.CanRemove(P.Accepted, DateTime.UnixEpoch));
        Assert.Equal(P.Expired, P.EffectiveStatus(P.Pending, DateTime.UnixEpoch, DateTime.UnixEpoch.AddDays(1)));
    }

    [Fact]
    public void Each_party_gives_only_their_own_documents()
    {
        Assert.Equal(["ENROLMENT", "INCOME"], P.PartyDocuments(P.CoApplicant, Requirements).Select(r => r.Code).ToArray());
        Assert.Equal(["INCOME"], P.PartyDocuments(P.Guarantor, Requirements).Select(r => r.Code).ToArray());
    }

    [Fact]
    public void A_party_is_ready_when_checked_and_every_document_is_in()
    {
        var documents = P.PartyDocuments(P.Guarantor, Requirements);
        var sent = new Dictionary<string, string> { ["INCOME"] = R.DocSubmitted };
        Assert.True(P.PartyReady(P.Guarantor, R.Verified, null, documents, sent));
        Assert.False(P.PartyReady(P.Guarantor, R.Pending, null, documents, sent));
        Assert.False(P.PartyReady(P.CoApplicant, R.Verified, null, [], sent));
        Assert.False(P.PartyReady(P.Guarantor, R.Verified, null, documents, new Dictionary<string, string> { ["INCOME"] = R.DocReplace }));
    }

    [Fact]
    public void A_fee_is_due_only_at_its_step_and_once()
    {
        Assert.Equal(P.FeeNotYet, P.FeeState(P.ApplicationFee, false, false, R.Started));
        Assert.Equal(P.FeeDue, P.FeeState(P.ApplicationFee, false, true, R.Started));
        Assert.Equal(P.FeeNotYet, P.FeeState(P.SecurityDeposit, false, true, R.Submitted));
        Assert.Equal(P.FeeDue, P.FeeState(P.SecurityDeposit, false, true, R.Approved));
        Assert.Equal(P.FeePaid, P.FeeState(P.SecurityDeposit, true, true, R.LeasePreparation));
    }

    [Fact]
    public void A_signed_lease_needs_everyone_and_the_deposit()
    {
        SignerState[] signed = [new("You", P.Signed)];
        Assert.Null(P.LeaseBlocked(false, false, true, false, signed, false));
        Assert.NotNull(P.LeaseBlocked(true, false, true, false, signed, false));
        Assert.NotNull(P.LeaseBlocked(false, false, false, false, signed, false));
        Assert.NotNull(P.LeaseBlocked(false, false, true, true, signed, false));
        Assert.NotNull(P.LeaseBlocked(false, false, true, false, [new("You", P.SignatureDeclined)], false));
        Assert.NotNull(P.LeaseBlocked(false, false, true, false, signed, true));
        Assert.Empty(R.SourceReports(R.LeasePreparation));
        Assert.Equal([R.LeaseExecuted], R.SourceReports(R.LeasePreparation, leaseReady: true));
        Assert.True(P.CanSign(R.LeasePreparation, P.SignatureDeclined));
        Assert.False(P.CanSign(R.Approved, P.NotSigned));
    }

    [Fact]
    public void An_invitation_is_accepted_only_with_a_name_a_password_and_a_confirmation()
    {
        Assert.Empty(P.CheckAcceptance("Robin", "a-long-enough-phrase", true));
        Assert.Equal(3, P.CheckAcceptance(" ", "short", false).Count);
    }
}
