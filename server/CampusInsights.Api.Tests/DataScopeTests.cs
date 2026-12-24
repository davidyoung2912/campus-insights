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
    public void Leaving_members_out_keeps_the_rows_with_nothing_in_the_field()
    {
        var q = QueryCompiler.Compile(SpecValidator.Validate(
            Spec(filters: [new("CATEGORY", ["HVAC"], true), new("VENDOR", [Guid.NewGuid().ToString()], true), new("PROPERTY", ["none"], true)]), Today));
        Assert.Contains("IS NULL OR", q.Sql);
        Assert.Contains("NOT IN @f0_", q.Sql);
        Assert.Contains("(v.VendorId IS NULL OR v.VendorId NOT IN @f1_)", q.Sql);
        Assert.Contains("(v.PropertyId IS NOT NULL)", q.Sql);
    }

    [Fact]
    public void Freshness_takes_the_worst_status_and_the_oldest_load()
    {
        var loaded = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var read = DataScopeFeeds.Read([new("CURRENT", loaded.AddDays(1)), new("STALE", loaded)], new DateOnly(2026, 11, 30));
        Assert.Equal(("STALE", (DateTime?)loaded, true), (read.Status, read.RefreshedAtUtc, read.PeriodComplete));
        Assert.False(DataScopeFeeds.Read([new("CURRENT", loaded)], new DateOnly(2026, 12, 1)).PeriodComplete);
        Assert.Equal(DataScopeFeeds.NotRecorded, DataScopeFeeds.Read([], Today).Status);
        Assert.All(DataScopeFeeds.ByDataset.Keys, code => Assert.NotNull(DataScopeRegistry.Datasets.Concat(TeamDatasets.Leasing.Select(d => d.Def)).FirstOrDefault(d => d.Code == code)));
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

public class DataScopeRecordsTests
{
    private static ValidSpec Spec(string dataset, string measure, SpecFilter[]? filters = null) =>
        SpecValidator.Validate(new(dataset, null, null, null, [measure], filters, null, null, null, null), new(2026, 12, 6));

    [Fact]
    public void Every_dataset_names_the_records_behind_its_figures()
    {
        // A dataset about people shows no records.
        foreach (var dataset in DataScopeRegistry.Datasets.Where(d => d.MinimumGroup is null))
        {
            var records = DataScopeRecords.For(dataset);
            Assert.NotEmpty(records.Columns);
            Assert.NotNull(RecordKinds.Find(records.LinkKind));
            Assert.All(records.Where.Keys, code => Assert.NotNull(dataset.Measure(code)));
        }
    }

    [Fact]
    public void Records_are_narrowed_to_the_figure_and_values_stay_parameters()
    {
        var spec = Spec("WORK", "DAYS", [new("CATEGORY", ["HVAC' OR 1=1 --"])]);
        var records = DataScopeRecords.For(spec.Dataset);
        var q = QueryCompiler.CompileRecords(spec, records, records.Columns, DataScopeLimits.MaxRecords);
        Assert.Contains("x.IsCompleted = 1", q.Sql);
        Assert.Contains("COUNT_BIG(*) OVER()", q.Sql);
        Assert.DoesNotContain("1=1", q.Sql);
        Assert.Equal(DataScopeLimits.MaxRecords, q.Parameters["take"]);
    }

    [Fact]
    public void A_snapshot_keeps_the_latest_position_of_each_property()
    {
        var spec = Spec("OCCUPANCY", "PHYSICAL");
        var records = DataScopeRecords.For(spec.Dataset);
        var q = QueryCompiler.CompileRecords(spec, records, records.Columns, 10);
        Assert.Contains("MAX(v.SnapshotDate) OVER (PARTITION BY v.PropertyId) AS mall", q.Sql);
        Assert.Contains("x.SnapshotDate = x.mall", q.Sql);
    }
}

public class DataScopeSnapshotTests
{
    private static ValidSpec Spec(string[] rows, string[]? columns = null, string measure = "PHYSICAL") =>
        SpecValidator.Validate(new("OCCUPANCY", null, rows, columns, [measure], null, null, null, null, null), new(2026, 12, 6));

    [Fact]
    public void A_position_is_the_latest_snapshot_in_each_group_and_never_a_sum_over_time()
    {
        var q = QueryCompiler.Compile(Spec(["PROPERTY"], ["MONTH"]));
        Assert.Contains("MAX(v.SnapshotDate) OVER (PARTITION BY v.PropertyId) AS mall", q.Sql);
        Assert.Contains("SUM(CASE WHEN x.SnapshotDate = x.mall THEN x.OccupiedBeds END) AS [Occupied]", q.Sql);
        Assert.Contains("SUM(CASE WHEN x.SnapshotDate = x.m1 THEN x.OccupiedBeds END) AS [Occupied@1]", q.Sql);
        Assert.Equal("Occupied", QueryCompiler.LatestColumn(q.Keys, [false, true], "Occupied"));
        Assert.Equal("Occupied@1", QueryCompiler.LatestColumn(q.Keys, [false, false], "Occupied"));
    }

    [Fact]
    public void The_finest_time_field_decides_which_snapshot_is_latest()
    {
        var q = QueryCompiler.Compile(Spec(["YEAR", "MONTH"]));
        Assert.Equal("Leased@0", QueryCompiler.LatestColumn(q.Keys, [false, true], "Leased"));
        Assert.Equal("Leased@1", QueryCompiler.LatestColumn(q.Keys, [false, false], "Leased"));
    }

    [Fact]
    public void Months_left_out_of_a_position_are_not_added_into_Other()
    {
        var spec = Spec([], ["MONTH"], "RENTABLE");
        var groups = Enumerable.Range(0, DataScopeLimits.MaxColumns + 3).Select(i => new DateOnly(2024, 1, 1).AddMonths(i).ToString("yyyy-MM"))
            .Select(m => new GroupRow([m], [m], [false], new Dictionary<string, decimal> { ["Rentable"] = 100 })).ToList();
        var r = ResultShaper.Shape(spec, groups);
        Assert.True(r.ColumnsTruncated);
        Assert.DoesNotContain(r.Columns, c => c.IsOther);
    }

    [Fact]
    public void A_position_offers_no_share_of_time_and_no_running_total()
    {
        Assert.Equal([DataScopeLens.Rank, DataScopeLens.Index], DataScopeRegistry.Occupancy.Lenses);
        Assert.Equal([DataScopeLens.Rank, DataScopeLens.Index], DataScopeRegistry.Receivables.Lenses);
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

    [Fact]
    public void Two_column_fields_give_each_first_member_a_subtotal()
    {
        var spec = SpecValidator.Validate(new("WORK", null, ["CATEGORY"], ["PRIORITY", "STATUS"], ["ORDERS"], null, null, null, null, null), new(2026, 12, 6));
        Assert.Contains("GROUPING SETS ((), (x.k1, x.l1), (x.k1, x.l1, x.k2, x.l2),", QueryCompiler.Compile(spec).Sql);
        static GroupRow Of(string? priority, string? status, decimal orders) =>
            new([null, priority, status], [null, priority, status], [true, priority is null, status is null], new Dictionary<string, decimal> { ["Orders"] = orders });
        var r = ResultShaper.Shape(spec, [Of(null, null, 9), Of("HIGH", null, 7), Of("LOW", null, 2), Of("HIGH", "OPEN", 3), Of("HIGH", "DONE", 4), Of("LOW", "OPEN", 2)]);
        Assert.Equal(["HIGH/DONE", "HIGH/OPEN", "HIGH", "LOW/OPEN", "LOW"], r.Columns.Select(c => string.Join('/', c.Path.Select(m => m.Key))));
        Assert.Equal([false, false, true, false, true], r.Columns.Select(c => c.IsSubtotal));
        Assert.Equal([4m, 3m, 7m, 2m, 2m], r.ColumnTotals.Select(c => c[0].Value!.Value));
        Assert.Equal(9m, r.GrandTotal[0].Value);
    }

    [Fact]
    public void Rows_outside_a_figure_filter_go_into_other_and_totals_stay()
    {
        var spec = SpecValidator.Validate(new("WORK", null, ["CATEGORY"], null, ["ORDERS"], null, null, null, null, null, Keep: [new("ORDERS", 3, null)]), new(2026, 12, 6));
        var r = ResultShaper.Shape(spec, [Group(null, 9, 0, 0), Group("HVAC", 5, 0, 0), Group("PLUMBING", 3, 0, 0), Group("PAINTING", 1, 0, 0)]);
        Assert.Equal(["HVAC", "PLUMBING", "Other"], r.Rows.Select(x => x.Path[0].Label));
        Assert.Equal((1m, 9m, 1), (r.Rows[2].Total[0].Value, r.GrandTotal[0].Value, r.RowsLeftOut));
    }

    [Fact]
    public void A_figure_filter_is_refused_where_it_would_show_a_hidden_group()
    {
        static void Refused(AnalysisSpec spec) => Assert.Equal("keep", Assert.Single(Assert.Throws<ApiException>(() => SpecValidator.Validate(spec, new(2026, 12, 6))).Errors!).Key);
        Refused(new("SERVICE", null, ["TOPIC"], null, ["REQUESTS"], null, null, null, null, null, Keep: [new("REQUESTS", 5, null)]));
        Refused(new("WORK", null, ["CATEGORY"], null, ["ORDERS"], null, null, null, null, null, Keep: [new("COST", 5, null)]));
        Refused(new("WORK", null, [], null, ["ORDERS"], null, null, null, null, null, Keep: [new("ORDERS", 5, null)]));
        Refused(new("WORK", null, ["CATEGORY"], null, ["ORDERS"], null, null, null, null, null, Keep: [new("ORDERS", 5, 1)]));
    }

    [Fact]
    public void A_sum_with_a_row_missing_has_no_value_rather_than_a_partial_one()
    {
        var spec = SpecValidator.Validate(new("OCCUPANCY", null, ["PROPERTY"], null, ["POTENTIAL_RENT"], null, null, null, null, null), new(2026, 12, 6));
        static GroupRow At(string? key, decimal potential, decimal gap) =>
            new([key], [key], [key is null], new Dictionary<string, decimal> { ["Potential"] = potential, ["PotentialGap"] = gap }, false, "USD");
        var r = ResultShaper.Shape(spec, [At(null, 30000, 1), At("a", 30000, 0), At("b", 0, 1)]);
        Assert.Equal(30000m, r.Rows.Single(x => x.Path[0].Key == "a").Total[0].Value);
        Assert.Null(r.Rows.Single(x => x.Path[0].Key == "b").Total[0].Value);
        Assert.Null(r.GrandTotal[0].Value);
        Assert.Contains("x.GrossPotentialRent IS NULL", QueryCompiler.Compile(spec).Sql);
    }

    [Fact]
    public void A_cancellation_rate_counts_only_leases_past_the_window()
    {
        var spec = SpecValidator.Validate(new("CANCELLATIONS", null, ["PROPERTY"], null, ["CANCEL_RATE", "IN_WINDOW"], null, null, null, null, null), new(2026, 11, 30));
        static GroupRow Of(string? key, decimal mature, decimal cancelled, decimal pending) =>
            new([key], [key], [key is null], new Dictionary<string, decimal> { ["Mature"] = mature, ["Cancelled"] = cancelled, ["Pending"] = pending });
        var r = ResultShaper.Shape(spec, [Of(null, 8, 1, 2), Of("a", 4, 1, 2), Of("b", 4, 0, 0)]);
        Assert.Equal(0.125m, r.GrandTotal[0].Value);
        Assert.Equal(0.25m, r.Rows.Single(x => x.Path[0].Key == "a").Total[0].Value);
        var sql = QueryCompiler.Compile(spec).Sql;
        Assert.Contains("x.DaysSinceExecution >= 30 AND x.CancelledAfterDays <= 30", sql);
        Assert.Contains("sem.fnDsCancellations(@userKey, @utc, @asOf)", sql);
    }
}

public class DataScopeLensTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);

    private static AnalysisSpec Results(string[]? rows = null, string[]? columns = null, string[]? measures = null, string? compare = null, string? lens = null, SpecPeriod? period = null) =>
        new("RESULTS", null, rows ?? ["ACCOUNT"], columns, measures ?? ["EXPENSE"], null, period, null, null, null, compare, lens);

    private static GroupRow Group(string? key, decimal actual, decimal? budget) =>
        new([key], [key], [key is null], new Dictionary<string, decimal> { ["Expense"] = actual }, false, "USD",
            budget is null ? new Dictionary<string, decimal>() : new Dictionary<string, decimal> { ["Expense"] = budget.Value });

    private static string FailedField(AnalysisSpec spec) => Assert.Single(Assert.Throws<ApiException>(() => SpecValidator.Validate(spec, Today)).Errors!).Key;

    [Fact]
    public void Operating_results_cover_whole_complete_months()
    {
        var v = SpecValidator.Validate(Results(period: new(new(2026, 6, 15), new(2026, 12, 3), null)), Today);
        Assert.Equal((new DateOnly(2026, 6, 1), new DateOnly(2026, 11, 30)), (v.From, v.To));
        var before = SpecValidator.Validate(Results(compare: "PRIOR_PERIOD", period: new(new(2026, 6, 1), null, null)), Today).Earlier();
        Assert.Equal((new DateOnly(2025, 12, 1), new DateOnly(2026, 5, 31), 6), (before.From, before.To, before.ShiftMonths));
    }

    [Fact]
    public void A_comparison_or_lens_that_does_not_fit_is_refused()
    {
        Assert.Equal("compare", FailedField(new("WORK", null, ["CATEGORY"], null, ["OPEN"], null, null, null, null, null, "PRIOR_YEAR")));
        Assert.Equal("compare", FailedField(new("WORK", null, ["CATEGORY"], null, ["ORDERS"], null, null, null, null, null, "BUDGET")));
        Assert.Equal("compare", FailedField(Results(rows: ["MONTH"], compare: "PRIOR_PERIOD")));
        Assert.Equal("lens", FailedField(Results(compare: "BUDGET", lens: "SHARE")));
        Assert.Equal("lens", FailedField(Results(measures: ["MARGIN"], lens: "SHARE")));
        Assert.Equal("lens", FailedField(Results(lens: "RUNNING")));
    }

    [Fact]
    public void A_budget_comparison_sums_both_columns_and_an_absent_budget_is_not_zero()
    {
        var spec = SpecValidator.Validate(Results(compare: "BUDGET"), Today);
        var q = QueryCompiler.Compile(spec);
        Assert.Contains("THEN x.ActualAmount", q.Sql);
        Assert.Contains("AS [cmp_Expense]", q.Sql);
        Assert.DoesNotContain("{amount}", q.Sql);

        var r = ResultShaper.Shape(spec, [Group(null, 30, 20), Group("5100", 25, 20), Group("5200", 5, null)]);
        Assert.Equal((20m, 5m, 0.25m), (r.Rows[0].Total[0].Compare, r.Rows[0].Total[0].Change, r.Rows[0].Total[0].ChangePercent));
        Assert.Null(r.Rows[1].Total[0].Compare);
        Assert.Null(r.Rows[1].Total[0].Change);
    }

    [Fact]
    public void The_year_before_is_moved_forward_so_months_line_up()
    {
        var q = QueryCompiler.CompileEarlier(SpecValidator.Validate(Results(rows: ["MONTH"], compare: "PRIOR_YEAR"), Today));
        Assert.Contains("DATEADD(MONTH, @shift, v.MonthDate)", q.Sql);
        Assert.Equal(12, q.Parameters["shift"]);
    }

    [Fact]
    public void Share_and_running_total_keep_the_figure_they_came_from()
    {
        var share = SpecValidator.Validate(Results(lens: "SHARE"), Today);
        var r = Lenses.Apply(share, ResultShaper.Shape(share, [Group(null, 40, null), Group("5100", 30, null), Group("5200", 10, null)]));
        Assert.Equal((0.75m, 30m, 40m), (r.Rows[0].Total[0].Value, r.Rows[0].Total[0].Numerator, r.Rows[0].Total[0].Denominator));

        var running = SpecValidator.Validate(Results(rows: ["MONTH"], lens: "RUNNING"), Today);
        var t = Lenses.Apply(running, ResultShaper.Shape(running, [Group(null, 6, null), Group("2026-01", 1, null), Group("2026-02", 2, null), Group("2026-03", 3, null)]));
        Assert.Equal([1m, 3m, 6m], t.Rows.Select(x => x.Total[0].Value!.Value));
    }

    [Fact]
    public void Per_bed_divides_by_the_average_month_end_beds()
    {
        var spec = SpecValidator.Validate(Results(lens: "PER_BED"), Today);
        var beds = new Dictionary<string, BedSum> { [""] = new(1200, 1100, 12) };
        var r = Lenses.Apply(spec, ResultShaper.Shape(spec, [Group(null, 500, null), Group("5100", 500, null)]), beds);
        // An account is not a place, so every account is over the same 100 beds.
        Assert.Equal(5m, r.Rows[0].Total[0].Value);
    }

    [Fact]
    public void Explain_ranks_the_cut_the_change_is_concentrated_in_first()
    {
        var spec = SpecValidator.Validate(Results(compare: "BUDGET"), Today);
        ExplainCut? Cut(string field, params GroupRow[] groups) =>
            Explainer.Cut(spec.Measures[0], spec.Dataset.Dimension(field)!, ResultShaper.Shape(spec, groups).Rows);

        var account = Cut("ACCOUNT", Group(null, 160, 100), Group("Utilities", 90, 40), Group("Repairs", 35, 30), Group("Payroll", 35, 30));
        var month = Cut("MONTH", Group(null, 160, 100), Group("2026-06", 70, 50), Group("2026-07", 45, 25), Group("2026-08", 45, 25));
        var ranked = Explainer.Rank([month, account]);
        Assert.Equal("ACCOUNT", ranked[0].Field);
        Assert.Equal(("Utilities", 50m), (ranked[0].Members[0].Label, ranked[0].Members[0].Change));
        Assert.Equal(60m, ranked[0].Members.Sum(m => m.Change));
    }

    [Fact]
    public void Mix_and_rate_add_to_the_change_in_a_ratio()
    {
        var work = SpecValidator.Validate(new("WORK", null, ["CATEGORY"], null, ["DAYS"], null, null, null, null, null, "PRIOR_YEAR"), Today);
        static GroupRow Days(string? key, decimal n1, decimal d1, decimal n0, decimal d0) => new([key], [key], [key is null],
            new Dictionary<string, decimal> { ["CompletionDays"] = n1, ["Completed"] = d1 }, false, null,
            new Dictionary<string, decimal> { ["CompletionDays"] = n0, ["Completed"] = d0 });
        var r = ResultShaper.Shape(work, [Days(null, 70, 10, 40, 10), Days("HVAC", 60, 6, 20, 4), Days("PLUMBING", 10, 4, 20, 6)]);
        var cut = Explainer.Cut(work.Measures[0], work.Dataset.Dimension("CATEGORY")!, r.Rows)!;
        Assert.Equal(3m, Math.Round(cut.Mix!.Value + cut.Rate!.Value, 6));
    }
}
