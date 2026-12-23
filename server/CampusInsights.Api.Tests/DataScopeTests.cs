using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

public class DataScopeSpecTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);

    private static AnalysisSpec Spec(string? dataset = "WORK", string[]? rows = null, string[]? columns = null, string[]? measures = null, SpecFilter[]? filters = null,
        SpecPeriod? period = null, SpecSort? sort = null, int? top = null, DateOnly? asOf = null, string? method = null) =>
        new(dataset, method, rows ?? ["PROPERTY"], columns, measures ?? ["ORDERS"], filters, period, sort, top, asOf);

    private static string FailedField(AnalysisSpec spec) => Assert.Single(Assert.Throws<ApiException>(() => SpecValidator.Validate(spec, Today)).Errors!).Key;

    [Fact]
    public void Unknown_codes_are_rejected_by_field()
    {
        Assert.Equal("dataset", FailedField(Spec(dataset: "PAYROLL")));
        Assert.Equal("rows", FailedField(Spec(rows: ["PROPERTY; DROP TABLE dw.FactWorkOrder"])));
        Assert.Equal("columns", FailedField(Spec(columns: ["Nope"])));
        Assert.Equal("measures", FailedField(Spec(measures: ["SUM(1)"])));
        Assert.Equal("filters", FailedField(Spec(filters: [new("WorkOrderKey", ["1"])])));
        Assert.Equal("filters", FailedField(Spec(filters: [new("PROPERTY", ["42"])])));
        Assert.Equal("period.basis", FailedField(Spec(period: new(null, null, "CLOSED"))));
        Assert.Equal("sort.measure", FailedField(Spec(sort: new("COST", null))));
        Assert.Equal("method", FailedField(Spec(method: "COHORT")));
    }

    [Fact]
    public void Limits_are_enforced()
    {
        Assert.Equal("rows", FailedField(Spec(rows: ["REGION", "MARKET", "CAMPUS", "PROPERTY"])));
        Assert.Equal("columns", FailedField(Spec(columns: ["YEAR", "QUARTER", "MONTH"])));
        Assert.Equal("columns", FailedField(Spec(columns: ["PROPERTY"])));
        Assert.Equal("measures", FailedField(Spec(measures: [])));
        Assert.Equal("top", FailedField(Spec(top: DataScopeLimits.MaxTop + 1)));
        Assert.Equal("period.from", FailedField(Spec(period: new(new(2019, 1, 1), null, null))));
        Assert.Equal("filters", FailedField(Spec(filters: [new("CATEGORY", Enumerable.Range(0, DataScopeLimits.MaxFilterValues + 1).Select(i => $"C{i}").ToArray())])));
    }

    [Fact]
    public void Dates_too_early_to_work_with_are_refused_not_thrown()
    {
        Assert.Equal("asOfDate", FailedField(Spec(asOf: new DateOnly(1, 1, 1))));
        Assert.Equal("period.from", FailedField(Spec(period: new(null, new(1, 1, 1), null))));
        Assert.Equal("period.from", FailedField(Spec(period: new(new(1700, 1, 1), new(1701, 1, 1), null))));
    }

    [Fact]
    public void Filter_values_are_limited_in_all()
    {
        var many = Enumerable.Range(0, DataScopeLimits.MaxFilterValues).Select(i => $"C{i}").ToArray();
        string[] fields = ["CATEGORY", "PRIORITY", "STATUS", "PROPERTY_TYPE", "YEAR", "QUARTER"];
        Assert.Equal("filters", FailedField(Spec(filters: fields.Select(f => new SpecFilter(f, many)).ToArray())));
    }

    [Fact]
    public void Dates_default_to_twelve_months_and_never_pass_today()
    {
        var v = SpecValidator.Validate(Spec(asOf: new(2027, 3, 1), period: new(null, new(2027, 3, 1), null)), Today);
        Assert.Equal((Today, Today, new DateOnly(2025, 12, 7)), (v.AsOfDate, v.To, v.From));
    }

    [Fact]
    public void The_compiled_query_is_scoped_and_holds_no_client_value()
    {
        const string hostile = "HVAC') OR 1=1 --";
        var q = QueryCompiler.Compile(SpecValidator.Validate(
            Spec(rows: ["VENDOR", "CATEGORY"], columns: ["MONTH"], measures: ["COST_PER_ORDER", "ON_TARGET"], filters: [new("CATEGORY", [hostile]), new("VENDOR", ["none"])]), Today));
        Assert.Contains("sem.fnDsWork(@userKey, @utc, @asOf)", q.Sql);
        Assert.DoesNotContain(hostile, q.Sql);
        Assert.Contains("v.VendorId IS NULL", q.Sql);
        Assert.Contains("IN @f0", q.Sql);
        // Three row levels (0, 1, 2), each with and without the column.
        Assert.Contains("GROUPING SETS ((), (x.k2, x.l2), (x.k0, x.l0), (x.k0, x.l0, x.k2, x.l2), (x.k0, x.l0, x.k1, x.l1), (x.k0, x.l0, x.k1, x.l1, x.k2, x.l2))", q.Sql);
        Assert.Equal(["Cost", "Completed", "OnTime"], q.Parts);
        Assert.True(q.Money);
    }

    [Fact]
    public void Measures_agree_with_the_metric_registry()
    {
        foreach (var dataset in DataScopeRegistry.Datasets)
        {
            foreach (var m in dataset.Measures)
            {
                Assert.True(dataset.Parts.ContainsKey(m.Part), m.Code);
                if (m.Over is not null) Assert.True(dataset.Parts.ContainsKey(m.Over), m.Code);
                if (m.MetricCode is null) continue;
                var def = MetricRegistry.Get(m.MetricCode);
                Assert.Equal(def.UnitCode, m.Unit);
                Assert.Equal(def.AggregationRule == "RATIO_OF_SUMS", !m.AddsUp);
            }
            Assert.All(dataset.Dimensions.Where(d => d.Parent is not null), d => Assert.NotNull(dataset.Dimension(d.Parent!)));
        }
    }
}

public class DataScopeShaperTests
{
    private static ValidSpec Spec(int? top = null, string[]? measures = null, string[]? rows = null) =>
        SpecValidator.Validate(new("WORK", null, rows ?? ["CATEGORY"], null, measures ?? ["ORDERS", "DAYS"], null, null, null, top, null), new(2026, 12, 6));

    private static GroupRow Group(string? category, decimal orders, decimal completed, decimal days) =>
        new([category], [category], [category is null], new Dictionary<string, decimal> { ["Orders"] = orders, ["CompletionDays"] = days, ["Completed"] = completed });

    [Fact]
    public void A_ratio_is_computed_from_sums_and_other_folds_the_parts()
    {
        var r = ResultShaper.Shape(Spec(top: 1), [Group(null, 9, 6, 30), Group("HVAC", 5, 2, 2), Group("PLUMBING", 3, 3, 18), Group("PAINTING", 1, 1, 10)]);
        Assert.Equal(["HVAC", "Other"], r.Rows.Select(x => x.Path[0].Label));
        Assert.Equal(1m, r.Rows[0].Total[1].Value);
        Assert.True(r.Rows[1].IsOther);
        Assert.Equal((4m, 7m), (r.Rows[1].Total[0].Value, r.Rows[1].Total[1].Value)); // (18 + 10) / (3 + 1), not an average of averages
        Assert.Equal(5m, r.GrandTotal[1].Value);
        Assert.False(r.RowsTruncated);
    }

    [Fact]
    public void A_ratio_of_nothing_has_no_value()
    {
        var r = ResultShaper.Shape(Spec(), [Group(null, 2, 0, 0), Group("HVAC", 2, 0, 0)]);
        Assert.Null(r.GrandTotal[1].Value);
        Assert.Equal(ResultShaper.NoValue, r.GrandTotal[1].Reason);
    }

    [Fact]
    public void Rows_past_the_limit_are_folded_and_said_to_be()
    {
        var groups = new List<GroupRow> { Group(null, 600, 600, 600) };
        groups.AddRange(Enumerable.Range(0, 600).Select(i => Group($"C{i:000}", 1, 1, 1)));
        var r = ResultShaper.Shape(Spec(), groups);
        Assert.True(r.RowsTruncated);
        Assert.Equal(DataScopeLimits.MaxRows, r.Rows.Count);
        Assert.Equal(600m, r.Rows.Sum(x => x.Total[0].Value));
    }
}
