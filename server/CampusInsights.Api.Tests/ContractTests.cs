using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusInsights.Api.Tests;

/// <summary>Guards over the whole route table, so a new endpoint cannot ship without a permission or with an internal key in its URL.</summary>
public class ContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private IReadOnlyList<RouteEndpoint> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api/v1", StringComparison.Ordinal) == true).ToList();

    [Fact]
    public void Every_protected_endpoint_declares_its_permissions()
    {
        var missing = Endpoints()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null && e.Metadata.GetMetadata<PermissionMetadata>() is null)
            .Select(e => e.RoutePattern.RawText).ToList();
        Assert.True(missing.Count == 0, "Endpoints without RequirePermission: " + string.Join(", ", missing));
    }

    [Fact]
    public void Operation_ids_are_unique_and_present()
    {
        var names = Endpoints().Select(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName).ToList();
        Assert.DoesNotContain(null, names);
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Id_route_parameters_are_guids_never_numbers()
    {
        var bad = Endpoints().SelectMany(e => Regex.Matches(e.RoutePattern.RawText!, @"\{(\w*[iI]d)(?::(\w+))?\}")
                .Where(m => m.Groups[2].Value != "guid").Select(m => $"{e.RoutePattern.RawText} -> {m.Value}")).ToList();
        Assert.True(bad.Count == 0, "Non-guid id parameters: " + string.Join(", ", bad));
    }

    [Fact]
    public void Contracts_declare_no_surrogate_key_properties()
    {
        var banned = new Regex(@"(Key|Id)$");
        var offenders = typeof(Program).Assembly.GetTypes()
            .Where(t => t.Namespace == "CampusInsights.Api.Contracts")
            .SelectMany(t => t.GetProperties().Where(p => (p.PropertyType == typeof(long) || p.PropertyType == typeof(long?) || p.PropertyType == typeof(int)) && banned.IsMatch(p.Name)).Select(p => $"{t.Name}.{p.Name}"))
            .ToList();
        Assert.True(offenders.Count == 0, "Numeric key-like properties on contracts: " + string.Join(", ", offenders));
    }
}
