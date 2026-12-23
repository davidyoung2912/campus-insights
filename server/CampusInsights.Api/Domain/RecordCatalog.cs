using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>A kind of record that has a page (industry expansion V6a). The lead keeps its own page on the leasing desk.</summary>
public sealed record RecordKind(string Code, string Label, string ThreadSubject, string[] Permissions);

public static class RecordKinds
{
    public const string Property = "property";
    public const string Building = "building";
    public const string Unit = "unit";
    public const string Lease = "lease";
    public const string Vendor = "vendor";
    public const string Equipment = "equipment";
    public const string Project = "project";
    public const string Campus = "campus";
    public const string Deal = "deal";

    public static readonly IReadOnlyList<RecordKind> All =
    [
        new(Property, "Property", ThreadSubjects.Property, [PermissionCodes.PortfolioRead]),
        new(Building, "Building", ThreadSubjects.Building, [PermissionCodes.PortfolioRead]),
        new(Unit, "Unit", ThreadSubjects.Unit, [PermissionCodes.PortfolioRead]),
        new(Lease, "Lease", ThreadSubjects.Lease, [PermissionCodes.LeasingRead]),
        new(Vendor, "Vendor", ThreadSubjects.Vendor, [PermissionCodes.OperationsRead]),
        new(Equipment, "Equipment", ThreadSubjects.Equipment, [PermissionCodes.OperationsRead]),
        new(Project, "Project", ThreadSubjects.Project, [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead]),
        new(Campus, "Campus", ThreadSubjects.Campus, [PermissionCodes.PortfolioRead]),
        new(Deal, "Deal", ThreadSubjects.Deal, [PermissionCodes.DealsRead]),
    ];

    public static RecordKind? Find(string? code) => All.FirstOrDefault(k => k.Code == code);

    /// <summary>The page for a record. The id is a public id.</summary>
    public static string Route(string kind, Guid id) => $"/records/{kind}/{id:D}";
}
