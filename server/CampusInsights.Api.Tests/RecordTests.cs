using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Xunit;

namespace CampusInsights.Api.Tests;

public class RecordTests
{
    [Fact]
    public void Every_kind_has_a_query_and_a_thread_subject()
    {
        Assert.Equal(RecordKinds.All.Select(k => k.Code).Order(), RecordQueries.All.Keys.Order());
        Assert.All(RecordKinds.All, k => Assert.Contains(k.ThreadSubject, ThreadSubjects.All));
    }

    [Fact]
    public void Thread_subject_codes_fit_their_column() => Assert.All(ThreadSubjects.All, t => Assert.True(t.Length <= 20, t));

    [Fact]
    public void A_missing_value_stays_missing()
    {
        var value = RecordService.Value("MONEY", null);
        Assert.Null(value.Number);
        Assert.Null(value.Text);
        Assert.Equal(12.5m, RecordService.Value("MONEY", 12.5m).Number);
        Assert.Equal(new DateOnly(2026, 8, 1), RecordService.Value("DATE", new DateTime(2026, 8, 1)).Date);
    }

    [Fact]
    public void Record_routes_carry_the_kind_and_a_public_id()
    {
        var id = Guid.NewGuid();
        Assert.Equal($"/records/unit/{id}", RecordKinds.Route(RecordKinds.Unit, id));
        Assert.Equal($"/records/lease/{id}", AnnotationRules.RouteFor("LEASE", id));
        Assert.Null(RecordKinds.Find("lead"));
    }
}
