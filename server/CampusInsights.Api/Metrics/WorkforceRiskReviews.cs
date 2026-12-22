using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 36).</summary>
public static class WorkforceRiskParameters
{
    public const int OvertimeWeeks = 4;
    public const decimal HighOvertimePercent = 8m;
    public const int PolicyWindowDays = 90;
    public const int IncidentDays = 90;
    public const int HighRiskScore = 12;
    public const int WorkloadWeeks = 12;
    public const int CalendarDays = 182;
}

/// <summary>Staffing by role (D11) and coded risk records (D12). No person, pay, narrative or document appears in either.</summary>
public static class WorkforceRiskReviews
{
    public static decimal? OvertimeShare(decimal overtime, decimal scheduled) => GrowthReviews.Ratio(overtime, scheduled, 4);

    public static int RiskScore(int likelihood, int impact) => likelihood * impact;

    public static BuiltReview People(ReviewPage page, PeopleFacts f)
    {
        var weeks = f.Weeks.Where(w => w.WeekStartDate <= page.AsOf).ToList();
        var recent = weeks.Select(w => w.WeekStartDate).Distinct().OrderByDescending(d => d).Take(WorkforceRiskParameters.OvertimeWeeks).ToHashSet();
        var latest = weeks.Where(w => recent.Contains(w.WeekStartDate)).ToList();
        var rows = f.Positions.Select(p =>
        {
            var mine = latest.Where(w => w.PropertyCode == p.PropertyCode && w.RoleCode == p.RoleCode).ToList();
            return (Position: p, Share: OvertimeShare(mine.Sum(w => w.OvertimeHours), mine.Sum(w => w.ScheduledHours)),
                Load: GrowthReviews.Ratio(mine.Sum(w => w.WorkItems), mine.Count * p.FilledFte, 1));
        }).Where(x => x.Position.FilledFte < x.Position.BudgetedFte || x.Share * 100 > WorkforceRiskParameters.HighOvertimePercent)
          .OrderByDescending(x => x.Position.BudgetedFte - x.Position.FilledFte).ThenByDescending(x => x.Share ?? 0).ToList();

        page.Figure("vacant", "Vacant positions", "SCORE", f.Positions.Sum(p => p.BudgetedFte - p.FilledFte), "Full-time equivalents");
        page.Figure("filled", "Positions filled", "PERCENT", GrowthReviews.Ratio(f.Positions.Sum(p => p.FilledFte), f.Positions.Sum(p => p.BudgetedFte), 4));
        page.Figure("overtime", "Overtime, last 4 weeks", "PERCENT", OvertimeShare(latest.Sum(w => w.OvertimeHours), latest.Sum(w => w.ScheduledHours)), "Of scheduled hours");
        page.Figure("waiting", "Requests waiting", "COUNT", page.Records.Count(r => r.StatusCode == ReviewStatus.Pending));

        page.Chart("LINE", "Overtime hours by week", "No hours recorded.",
            ReviewPage.Series("overtime", "Overtime hours", "HOURS", weeks.GroupBy(w => w.WeekStartDate).OrderBy(g => g.Key)
                .Select(g => (g.Key.ToString("d MMM", CultureInfo.InvariantCulture), (decimal?)g.Sum(w => w.OvertimeHours)))));
        var roles = f.Positions.GroupBy(p => p.RoleCode).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        page.Chart("BAR", "Budgeted and filled positions by role", "No positions.",
            ReviewPage.Series("budgeted", "Budgeted", "SCORE", roles.Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Sum(p => p.BudgetedFte)))),
            ReviewPage.Series("filled", "Filled", "SCORE", roles.Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Sum(p => p.FilledFte)))));

        var weekStarts = weeks.Select(w => w.WeekStartDate).Distinct().Order().TakeLast(WorkforceRiskParameters.WorkloadWeeks).ToList();
        var filledByRole = f.Positions.GroupBy(p => p.RoleCode).ToDictionary(g => g.Key, g => g.Sum(p => p.FilledFte));
        page.Chart("GRID", "Work items a filled position, by role and week", "No hours recorded.",
            [.. filledByRole.Keys.Order(StringComparer.Ordinal).Select(role => ReviewPage.Series(role, ReviewCatalog.Words(role), "COUNT", weekStarts.Select(d =>
                (d.ToString("d MMM", CultureInfo.InvariantCulture), GrowthReviews.Ratio(weeks.Where(w => w.RoleCode == role && w.WeekStartDate == d).Sum(w => w.WorkItems), filledByRole[role], 1)))))]);
        var hourWeeks = weeks.Select(w => w.WeekStartDate).Distinct().Order().TakeLast(WorkforceRiskParameters.WorkloadWeeks).ToList();
        page.Chart("HEATMAP", "Overtime hours by role and week", "No hours recorded.",
            [.. weeks.Select(w => w.RoleCode).Distinct().Order(StringComparer.Ordinal).Select(role => ReviewPage.Series("hours-" + role, ReviewCatalog.Words(role), "HOURS", hourWeeks.Select(d =>
                (d.ToString("d MMM", CultureInfo.InvariantCulture), weeks.Any(w => w.RoleCode == role && w.WeekStartDate == d) ? weeks.Where(w => w.RoleCode == role && w.WeekStartDate == d).Sum(w => w.OvertimeHours) : (decimal?)null))))]);
        var payroll = f.Payroll.OrderByDescending(p => Math.Abs(p.Actual - p.Budget)).ToList();
        page.Shape("WATERFALL", "Payroll: budget to actual, 12 months, by property", "No payroll recorded.", "CURRENCY",
            payroll.Count == 0 ? [] : ReviewPage.Bridge(("Budget", payroll.Sum(p => p.Budget)), payroll.Select(p => (page.Name(p.PropertyCode), p.Actual - p.Budget)), "Actual"));
        page.Chart("SCATTER", "Beds for each filled position, by property", "No positions.", "Beds", "Beds a filled position",
            new ChartSeries("ratio", "Properties", "COUNT", f.Positions.GroupBy(p => p.PropertyCode).Select(g =>
            {
                var beds = page.Property(g.Key)?.Beds ?? 0;
                var perPosition = GrowthReviews.Ratio(beds, g.Sum(p => p.FilledFte), 1);
                return beds > 0 && perPosition is { } y ? new ChartPoint(beds, (double)y, page.Name(g.Key)) : null;
            }).OfType<ChartPoint>().ToList()));

        page.RecordList("seasons", "Seasonal staffing plans", ["SEASON_PLAN"],
            [("Role", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Extra positions", "NUMBER", r => r.Amount), ("Starting", "DATE", r => r.TargetDate)], "No plans.");
        page.List("gaps", "Roles under strain", [("Property", "TEXT"), ("Role", "TEXT"), ("Budgeted", "NUMBER"), ("Filled", "NUMBER"), ("Overtime", "PERCENT"), ("Work items a person a week", "NUMBER")],
            rows.Select(x => new ReviewLine($"STF-{x.Position.PropertyCode}-{x.Position.RoleCode}",
                [page.Name(x.Position.PropertyCode), ReviewCatalog.Words(x.Position.RoleCode), x.Position.BudgetedFte, x.Position.FilledFte, x.Share, x.Load], x.Position.RoleCode)),
            "Every role is filled and overtime is low.");
        page.RecordList("requisitions", "Requisitions", ["REQUISITION"],
            [("Role", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Positions", "NUMBER", r => r.Amount), ("Needed by", "DATE", r => r.TargetDate)], "No requisitions.");
        page.RecordList("overtime", "Overtime requests", ["OVERTIME"],
            [("Role", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Hours", "NUMBER", r => r.Amount), ("Week of", "DATE", r => r.TargetDate)], "None asked for.");
        page.Command("open-requisition");
        page.Command("request-overtime");
        page.Command("plan-season");
        return page.Build("Staffing is by role and property. No employee is named and no individual pay is held, so a payroll difference is shown by property and is not split into pay rate and hours.");
    }

    /// <summary>Starting values, untuned: the fewest claims a spread is shown for, and its number of equal bins.</summary>
    private const int ClaimsForSpread = 8;
    private const int ClaimBinCount = 5;

    public static IReadOnlyList<ChartPoint> ClaimBins(IReadOnlyList<decimal> amounts)
    {
        if (amounts.Count < ClaimsForSpread) return [];
        var width = Math.Max(1000m, Math.Ceiling(amounts.Max() / ClaimBinCount / 1000m) * 1000m);
        int Bin(decimal amount) => Math.Min(ClaimBinCount - 1, (int)(amount / width));
        return Enumerable.Range(0, ClaimBinCount).Select(i => new ChartPoint(
            $"{(i * width).ToString("N0", CultureInfo.InvariantCulture)} to {((i + 1) * width).ToString("N0", CultureInfo.InvariantCulture)}", amounts.Count(a => Bin(a) == i))).ToList();
    }

    public static BuiltReview Risk(ReviewPage page, RiskFacts f)
    {
        var yearAgo = page.AsOf.AddYears(-1);
        var incidents = f.Incidents.Where(i => i.IncidentDate > yearAgo && i.IncidentDate <= page.AsOf).ToList();
        bool Completed(InspectionRow i) => i.CompletedDate is { } d && d <= page.AsOf;
        // Overdue now, or the latest completed inspection of that type at that property failed.
        var trouble = f.Inspections.GroupBy(i => (i.PropertyCode, i.InspectionTypeCode)).SelectMany(g =>
        {
            var overdue = g.Where(i => i.DueDate < page.AsOf && !Completed(i));
            var last = g.Where(Completed).OrderByDescending(i => i.CompletedDate).FirstOrDefault();
            return last?.ResultCode == "FAIL" ? overdue.Append(last) : overdue;
        }).OrderBy(i => i.DueDate).ToList();
        var edge = page.AsOf.AddDays(WorkforceRiskParameters.PolicyWindowDays);
        var expiring = f.Policies.Where(p => p.ExpiryDate <= edge).OrderBy(p => p.ExpiryDate).ToList();
        var claims = f.Claims.Where(c => c.ClaimDate <= page.AsOf).ToList();
        DateOnly NextReview(RiskItemRow r) => page.Latest("RISK_REVIEW", r.RiskCode)?.TargetDate ?? r.NextReviewDate;
        var risks = f.Risks.OrderByDescending(r => RiskScore(r.Likelihood, r.Impact)).ThenBy(NextReview).ToList();

        page.Figure("incidents", "Incidents, 12 months", "COUNT", incidents.Count);
        page.Figure("inspections", "Inspections overdue or failed", "COUNT", trouble.Count);
        page.Figure("high", "High risks", "COUNT", risks.Count(r => RiskScore(r.Likelihood, r.Impact) >= WorkforceRiskParameters.HighRiskScore), $"Likelihood times impact {WorkforceRiskParameters.HighRiskScore} or more");
        page.Figure("claims", "Open claims", "CURRENCY", claims.Where(c => c.ClaimStatusCode == "OPEN").Sum(c => c.Amount));

        page.Chart("LINE", "Incidents by month", "No incidents.",
            ReviewPage.Series("incidents", "Incidents", "COUNT", incidents.GroupBy(i => new DateOnly(i.IncidentDate.Year, i.IncidentDate.Month, 1)).OrderBy(g => g.Key)
                .Select(g => (g.Key.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)g.Count()))));
        page.Chart("BAR", "Incidents by kind", "No incidents.",
            ReviewPage.Series("kinds", "Incidents", "COUNT", incidents.GroupBy(i => i.CategoryCode).OrderByDescending(g => g.Count()).Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Count()))));
        page.Chart("BAR", "Claim cost by year", "No claims.",
            ReviewPage.Series("claims", "Claimed", "CURRENCY", claims.GroupBy(c => c.ClaimDate.Year).OrderBy(g => g.Key).Select(g => (g.Key.ToString(CultureInfo.InvariantCulture), (decimal?)g.Sum(c => c.Amount)))));

        page.Chart("GRID", "Risks by likelihood and impact", "The register is empty.",
            risks.Count == 0 ? [] : [.. Enumerable.Range(1, 5).Reverse().Select(likelihood => new ChartSeries($"l{likelihood}", $"Likelihood {likelihood}", "COUNT",
                Enumerable.Range(1, 5).Select(impact => new ChartPoint($"Impact {impact}", risks.Count(r => r.Likelihood == likelihood && r.Impact == impact))).ToList()))]);
        var byDay = incidents.GroupBy(i => i.IncidentDate).ToDictionary(g => g.Key, g => g.Count());
        var first = page.AsOf.AddDays(1 - WorkforceRiskParameters.CalendarDays);
        page.Chart("CALENDAR", "Incidents by day, six months", "No incidents.",
            new ChartSeries("daily", "Incidents", "COUNT", Enumerable.Range(0, WorkforceRiskParameters.CalendarDays).Select(first.AddDays)
                .Select(d => new ChartPoint(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), byDay.GetValueOrDefault(d))).ToList()));
        page.Chart("BAR", "Inspections done on time, due in the last 12 months", "No inspections.",
            ReviewPage.Series("ontime", "Done by the due date", "PERCENT", f.Inspections.Where(i => i.DueDate > yearAgo && i.DueDate <= page.AsOf).GroupBy(i => i.InspectionTypeCode)
                .OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (ReviewCatalog.Words(g.Key), GrowthReviews.Ratio(g.Count(i => Completed(i) && i.CompletedDate <= i.DueDate), g.Count(), 4)))));

        page.Shape("HISTOGRAM", "Claim size spread", $"Fewer than {ClaimsForSpread} claims, too few to show a spread.", "COUNT", ClaimBins(claims.Select(c => c.Amount).ToList()));

        page.List("register", "Risk register", [("Property", "TEXT"), ("Risk", "TEXT"), ("Likelihood of 5", "NUMBER"), ("Impact of 5", "NUMBER"), ("Score", "NUMBER"), ("Owner", "TEXT"), ("Review by", "DATE")],
            risks.Select(r => new ReviewLine(r.RiskCode, [page.Name(r.PropertyCode), r.Title, r.Likelihood, r.Impact, RiskScore(r.Likelihood, r.Impact), ReviewCatalog.Words(r.OwnerRoleCode), NextReview(r)],
                $"{r.Title}, {page.Name(r.PropertyCode)}", page.Property(r.PropertyCode)?.PropertyId, Actions: ["review-risk"])),
            "The register is empty.");
        page.List("inspections", "Inspections overdue or failed", [("Property", "TEXT"), ("Inspection", "TEXT"), ("Due", "DATE"), ("State", "TEXT")],
            trouble.Select(i => new ReviewLine(i.InspectionCode, [page.Name(i.PropertyCode), ReviewCatalog.Words(i.InspectionTypeCode), i.DueDate, Completed(i) ? "Failed" : "Overdue"],
                $"{ReviewCatalog.Words(i.InspectionTypeCode)} at {page.Name(i.PropertyCode)}", page.Property(i.PropertyCode)?.PropertyId, Actions: ["corrective-action"])),
            "Nothing is overdue or failed.");
        page.List("serious", "High severity incidents, 90 days", [("Incident", "TEXT"), ("Property", "TEXT"), ("Kind", "TEXT"), ("Date", "DATE")],
            incidents.Where(i => i.SeverityCode == "HIGH" && i.IncidentDate > page.AsOf.AddDays(-WorkforceRiskParameters.IncidentDays)).OrderByDescending(i => i.IncidentDate)
                .Select(i => new ReviewLine(i.IncidentCode, [i.IncidentCode, page.Name(i.PropertyCode), ReviewCatalog.Words(i.CategoryCode), i.IncidentDate],
                    $"{ReviewCatalog.Words(i.CategoryCode)} incident {i.IncidentCode}", page.Property(i.PropertyCode)?.PropertyId, Actions: ["corrective-action"])),
            "No high severity incident.");
        page.List("policies", "Policies expiring", [("Property", "TEXT"), ("Cover", "TEXT"), ("Premium", "CURRENCY"), ("Limit", "CURRENCY"), ("Expires", "DATE")],
            expiring.Select(p => new ReviewLine(p.PolicyCode, [page.Name(p.PropertyCode), ReviewCatalog.Words(p.CoverCode), p.AnnualPremium, p.LimitAmount, p.ExpiryDate],
                $"{ReviewCatalog.Words(p.CoverCode)} cover at {page.Name(p.PropertyCode)}", page.Property(p.PropertyCode)?.PropertyId, Actions: ["renew-policy"])),
            "No policy expires within 90 days.");
        page.RecordList("corrective", "Corrective actions", ["CORRECTIVE"], [("Due", "DATE", r => r.TargetDate)], "None recorded.");
        page.RecordList("renewals", "Policy renewals", ["POLICY_RENEWAL"], [], "None under way.");
        return page.Build("Incidents and inspections are codes and dates only: no names, descriptions or documents. Evidence is a reference code.");
    }
}
