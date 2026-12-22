using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class ThreadAudienceTests
{
    [Fact]
    public void Each_record_belongs_to_one_staff_audience_and_never_to_an_outside_one()
    {
        string[] staff = [AccessRules.Employee, AccessRules.LivingStaff, AccessRules.LeasingStaff];
        Assert.All(ThreadSubjects.All, s => Assert.Contains(ThreadSubjects.DomainOf(s), staff));
        Assert.Equal(AccessRules.LivingStaff, ThreadSubjects.DomainOf(ThreadSubjects.ResidentRequest));
        Assert.Equal(AccessRules.LeasingStaff, ThreadSubjects.DomainOf(ThreadSubjects.LeasingTour));
        Assert.Equal(AccessRules.Employee, ThreadSubjects.DomainOf(ThreadSubjects.CrewJob));
    }

    [Fact]
    public void Only_a_chart_thread_names_a_point()
    {
        Assert.Null(ThreadSubjects.MarkProblem(ThreadSubjects.Chart, "Occupancy|actual|Nov"));
        Assert.NotNull(ThreadSubjects.MarkProblem(ThreadSubjects.Chart, ""));
        Assert.NotNull(ThreadSubjects.MarkProblem(ThreadSubjects.Chart, "Nov"));
        Assert.NotNull(ThreadSubjects.MarkProblem(ThreadSubjects.Chart, "a|b|" + new string('c', ThreadSubjects.MaxMark)));
        Assert.Null(ThreadSubjects.MarkProblem(ThreadSubjects.Exception, ""));
        Assert.NotNull(ThreadSubjects.MarkProblem(ThreadSubjects.Exception, "a|b|c"));
    }

    [Fact]
    public void Only_records_with_another_side_name_one()
    {
        Assert.Null(ThreadSubjects.OtherSideOf(ThreadSubjects.Exception));
        Assert.All([ThreadSubjects.ResidentRequest, ThreadSubjects.CrewJob, ThreadSubjects.ConnectPackage, ThreadSubjects.LeasingLead, ThreadSubjects.LeasingTour], s => Assert.NotNull(ThreadSubjects.OtherSideOf(s)));
    }
}
