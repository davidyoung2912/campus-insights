namespace CampusInsights.Api.Data;

// Risk and insurance: what the review reads.

public sealed class IncidentRow
{
    public string IncidentCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string CategoryCode { get; set; } = "";
    public string SeverityCode { get; set; } = "";
}

public sealed class InspectionRow
{
    public string InspectionCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string InspectionTypeCode { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public string? ResultCode { get; set; }
}

public sealed class PolicyRow
{
    public string PolicyCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CoverCode { get; set; } = "";
    public decimal AnnualPremium { get; set; }
    public decimal LimitAmount { get; set; }
    public DateOnly ExpiryDate { get; set; }
}

public sealed class ClaimRow
{
    public DateOnly ClaimDate { get; set; }
    public decimal Amount { get; set; }
    public string ClaimStatusCode { get; set; } = "";
}

public sealed class RiskItemRow
{
    public string RiskCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string Title { get; set; } = "";
    public int Likelihood { get; set; }
    public int Impact { get; set; }
    public string OwnerRoleCode { get; set; } = "";
    public DateOnly NextReviewDate { get; set; }
}

public sealed record RiskFacts(IReadOnlyList<IncidentRow> Incidents, IReadOnlyList<InspectionRow> Inspections, IReadOnlyList<PolicyRow> Policies, IReadOnlyList<ClaimRow> Claims,
    IReadOnlyList<RiskItemRow> Risks);

public sealed partial class DapperReviewStore
{
    public async Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var incidents = await Query<IncidentRow>(Scoped + """
            SELECT i.IncidentCode, sp.PropertyCode, i.IncidentDate, i.CategoryCode, i.SeverityCode FROM dw.FactSafetyIncident i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.IncidentDate > @YearAgo AND i.IncidentDate <= @AsOf
            """, args, ct);
        var inspections = await Query<InspectionRow>(Scoped + """
            SELECT i.InspectionCode, sp.PropertyCode, i.InspectionTypeCode, i.DueDate, i.CompletedDate, i.ResultCode FROM dw.FactSafetyInspection i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.DueDate >= @TwoYearsAgo
            """, args, ct);
        var policies = await Query<PolicyRow>(Scoped + """
            SELECT k.PolicyCode, sp.PropertyCode, k.CoverCode, k.AnnualPremium, k.LimitAmount, k.ExpiryDate FROM dw.FactInsurancePolicy k JOIN sp ON sp.PropertyKey = k.PropertyKey
            """, args, ct);
        var claims = await Query<ClaimRow>(Scoped + """
            SELECT c.ClaimDate, c.Amount, c.ClaimStatusCode FROM dw.FactInsuranceClaim c
            JOIN dw.FactInsurancePolicy k ON k.InsurancePolicyKey = c.InsurancePolicyKey JOIN sp ON sp.PropertyKey = k.PropertyKey WHERE c.ClaimDate <= @AsOf
            """, args, ct);
        var risks = await Query<RiskItemRow>(Scoped + """
            SELECT r.RiskCode, sp.PropertyCode, r.Title, r.Likelihood, r.Impact, r.OwnerRoleCode, r.NextReviewDate FROM dw.FactRiskItem r JOIN sp ON sp.PropertyKey = r.PropertyKey
            """, args, ct);
        return new RiskFacts(incidents, inspections, policies, claims, risks);
    }
}
