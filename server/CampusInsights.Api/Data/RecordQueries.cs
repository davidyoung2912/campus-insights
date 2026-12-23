using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Data;

/// <summary>A column of a section or a fact: the SQL alias, the heading and how the client shows it. A column with a permission is left out for a caller without it.</summary>
public sealed record RecordField(string Alias, string Label, string Format = "TEXT", string? Permission = null);

/// <summary>A related list. The SQL returns the aliased columns, optionally <c>LinkId</c> (with <paramref name="LinkKind"/>) and always <c>Total</c>, the count before the row limit.</summary>
public sealed record RecordSectionQuery(string Code, string Title, string? Permission, RecordField[] Fields, string Sql, string? LinkKind = null);

/// <summary>
/// What one record page reads. <paramref name="Header"/> resolves the public id within the caller's property scope and returns <c>RecordKey</c>, <c>Title</c>, <c>Subtitle</c>,
/// <c>PropertyKey</c>, <c>PropertyId</c>, <c>PropertyName</c>, the fact aliases, and any <c>Link_*</c> ids; no row means the record is not there for this caller.
/// Later queries use <c>@key</c>, <c>@propertyKey</c>, <c>@code</c> (the header's <c>Code</c>), <c>@userKey</c>, <c>@now</c> and <c>@today</c>.
/// </summary>
public sealed record RecordQuery(string Header, RecordField[] Facts, RecordSectionQuery[] Sections, string? Timeline);

public static class RecordQueries
{
    private const string Allowed = "JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey";
    private const string Scoped = "JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey";

    private static readonly RecordField[] WorkOrderFields =
        [new("Code", "Work order"), new("Summary", "Summary"), new("Priority", "Priority"), new("Status", "Status"), new("Opened", "Opened", "DATE")];

    private static string WorkOrders(string where) => $"""
        SELECT TOP (25) w.WorkOrderCode AS Code, w.Summary, w.PriorityCode AS Priority, w.StatusCode AS Status, d.DateValue AS Opened, COUNT(*) OVER () AS Total
        FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey {Scoped} = w.PropertyKey
        WHERE {where} AND d.DateValue <= @today AND w.StatusCode IN (N'OPEN', N'IN_PROGRESS', N'ON_HOLD')
        ORDER BY d.DateValue DESC, w.WorkOrderKey
        """;

    private static readonly RecordField[] EquipmentFields =
        [new("Code", "Equipment"), new("System", "System"), new("Installed", "Installed", "TEXT"), new("Condition", "Condition score", "NUMBER"), new("Warranty", "Warranty ends", "DATE")];

    private static string EquipmentAt(string where) => $"""
        SELECT TOP (25) e.EquipmentCode AS Code, e.SystemCode AS System, CONVERT(nvarchar(4), e.InstallYear) AS Installed, e.ConditionScore AS Condition, e.WarrantyEndDate AS Warranty,
               e.PublicId AS LinkId, COUNT(*) OVER () AS Total
        FROM dw.DimEquipment e {Scoped} = e.PropertyKey WHERE {where} ORDER BY e.ConditionScore, e.EquipmentCode
        """;

    private static readonly RecordField[] UnitFields = [new("Code", "Unit"), new("Floor", "Floor", "NUMBER"), new("Beds", "Beds", "NUMBER"), new("Status", "Status")];

    public static readonly IReadOnlyDictionary<string, RecordQuery> All = new Dictionary<string, RecordQuery>
    {
        [RecordKinds.Property] = new(
            $"""
            SELECT p.PropertyKey AS RecordKey, p.PropertyName AS Title, p.PropertyCode + N', ' + r.RegionName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   p.PropertyCode AS Code, c.CampusName AS Campus, c.PublicId AS Link_Campus, p.TotalBedCapacity AS Beds, p.TargetRentableBeds AS Target, p.OperatingStageCode AS Stage, p.OpenedDate AS Opened
            FROM dw.DimProperty p {Allowed} JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey LEFT JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
            WHERE p.PublicId = @id
            """,
            [new("Campus", "Campus"), new("Beds", "Bed capacity", "NUMBER"), new("Target", "Target rentable beds", "NUMBER"), new("Stage", "Operating stage"), new("Opened", "Opened", "DATE")],
            [
                new("buildings", "Buildings", null, [new("Code", "Building"), new("Name", "Name"), new("Units", "Units", "NUMBER")],
                    """
                    SELECT b.BuildingCode AS Code, b.BuildingName AS Name, (SELECT COUNT(*) FROM dw.DimUnit u WHERE u.BuildingKey = b.BuildingKey) AS Units, b.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.DimBuilding b WHERE b.PropertyKey = @key ORDER BY b.BuildingCode
                    """, RecordKinds.Building),
                new("work", "Open work orders", PermissionCodes.OperationsRead, WorkOrderFields, WorkOrders("w.PropertyKey = @key")),
                new("vendors", "Vendors under contract", PermissionCodes.OperationsRead, [new("Name", "Vendor"), new("Category", "Category"), new("Ends", "Contract ends", "DATE")],
                    """
                    SELECT TOP (25) v.VendorName AS Name, c.CategoryCode AS Category, c.EndDate AS Ends, v.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.FactVendorContract c JOIN dw.DimVendor v ON v.VendorKey = c.VendorKey WHERE c.PropertyKey = @key AND c.EndDate >= @today ORDER BY c.EndDate, v.VendorName
                    """, RecordKinds.Vendor),
                new("equipment", "Equipment", PermissionCodes.OperationsRead, EquipmentFields, EquipmentAt("e.PropertyKey = @key"), RecordKinds.Equipment),
                new("projects", "Projects", PermissionCodes.FinanceRead, [new("Name", "Project"), new("Type", "Type"), new("Status", "Status")],
                    """
                    SELECT TOP (25) pr.ProjectName AS Name, pr.ProjectTypeCode AS Type, pr.ProjectStatusCode AS Status, pr.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.DimProject pr JOIN app.fnAllowedProject(@userKey, @now) ap ON ap.ProjectKey = pr.ProjectKey WHERE pr.PropertyKey = @key ORDER BY pr.ProjectName
                    """, RecordKinds.Project),
                new("deals", "Deals anchored here", PermissionCodes.DealsRead, [new("Name", "Deal"), new("Direction", "Direction"), new("Decision", "Decision due", "DATE")],
                    """
                    SELECT TOP (25) d.DealName AS Name, d.DirectionCode AS Direction, d.DecisionDate AS Decision, d.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.FactDeal d WHERE d.AnchorPropertyKey = @key ORDER BY d.DecisionDate, d.DealName
                    """, RecordKinds.Deal),
            ],
            null),

        [RecordKinds.Building] = new(
            $"""
            SELECT b.BuildingKey AS RecordKey, b.BuildingName AS Title, b.BuildingCode + N', ' + p.PropertyName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   b.BuildingCode AS Code, (SELECT COUNT(*) FROM dw.DimUnit u WHERE u.BuildingKey = b.BuildingKey) AS Units,
                   (SELECT SUM(u.BedCapacity) FROM dw.DimUnit u WHERE u.BuildingKey = b.BuildingKey) AS Beds
            FROM dw.DimBuilding b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey {Allowed}
            WHERE b.PublicId = @id
            """,
            [new("Units", "Units", "NUMBER"), new("Beds", "Beds", "NUMBER")],
            [
                new("units", "Units", null, UnitFields,
                    """
                    SELECT TOP (60) u.UnitCode AS Code, u.FloorNumber AS Floor, u.BedCapacity AS Beds, u.UnitStatusCode AS Status, u.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.DimUnit u WHERE u.BuildingKey = @key ORDER BY u.FloorNumber, u.UnitCode
                    """, RecordKinds.Unit),
                new("work", "Open work orders", PermissionCodes.OperationsRead, WorkOrderFields, WorkOrders("w.UnitKey IN (SELECT u.UnitKey FROM dw.DimUnit u WHERE u.BuildingKey = @key)")),
                new("equipment", "Equipment", PermissionCodes.OperationsRead, EquipmentFields, EquipmentAt("e.BuildingKey = @key"), RecordKinds.Equipment),
            ],
            null),

        [RecordKinds.Unit] = new(
            $"""
            SELECT u.UnitKey AS RecordKey, N'Unit ' + u.UnitCode AS Title, b.BuildingName + N', ' + p.PropertyName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   u.UnitCode AS Code, b.BuildingName AS Building, b.PublicId AS Link_Building, f.FloorPlanName AS FloorPlan, u.BedCapacity AS Beds, u.FloorNumber AS Floor, u.UnitStatusCode AS Status
            FROM dw.DimUnit u JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey JOIN dw.DimFloorPlan f ON f.FloorPlanKey = u.FloorPlanKey JOIN dw.DimProperty p ON p.PropertyKey = u.PropertyKey {Allowed}
            WHERE u.PublicId = @id
            """,
            [new("Building", "Building"), new("FloorPlan", "Floor plan"), new("Floor", "Floor", "NUMBER"), new("Beds", "Beds", "NUMBER"), new("Status", "Status")],
            [
                new("leases", "Leases", PermissionCodes.LeasingRead, [new("Code", "Lease"), new("Bed", "Bed"), new("Status", "Status"), new("Starts", "Starts", "DATE"), new("Ends", "Ends", "DATE")],
                    """
                    SELECT TOP (25) l.LeaseBusinessCode AS Code, bd.BedCode AS Bed, l.LeaseStatusCode AS Status, s.DateValue AS Starts, e.DateValue AS Ends, l.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.BridgeLeaseSpaceAllocation a JOIN dw.FactLeaseAgreement l ON l.LeaseKey = a.LeaseKey LEFT JOIN dw.DimBed bd ON bd.BedKey = a.BedKey
                    JOIN dw.DimDate s ON s.DateKey = l.LeaseStartDateKey JOIN dw.DimDate e ON e.DateKey = l.LeaseEndDateKey
                    WHERE a.UnitKey = @key AND e.DateValue >= @today ORDER BY s.DateValue, bd.BedCode, l.LeaseBusinessCode
                    """, RecordKinds.Lease),
                new("work", "Open work orders", PermissionCodes.OperationsRead, WorkOrderFields, WorkOrders("w.UnitKey = @key")),
                new("turns", "Turns", PermissionCodes.OperationsRead, [new("Code", "Turn"), new("Status", "Status"), new("MoveOut", "Moved out", "DATE"), new("Required", "Ready by", "DATE"), new("Ready", "Ready", "DATE")],
                    """
                    SELECT TOP (12) t.TurnCode AS Code, t.TurnStatusCode AS Status, mo.DateValue AS MoveOut, t.RequiredReadyDate AS Required, rd.DateValue AS Ready, COUNT(*) OVER () AS Total
                    FROM dw.FactUnitTurn t JOIN dw.DimDate mo ON mo.DateKey = t.MoveOutDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey = t.ReadyDateKey AND rd.DateValue <= @today
                    WHERE t.UnitKey = @key AND mo.DateValue <= @today ORDER BY mo.DateValue DESC
                    """),
                new("checks", "Field checks", PermissionCodes.OperationsRead, [new("Kind", "Check"), new("Date", "Date", "DATE"), new("Flagged", "Items flagged", "NUMBER")],
                    """
                    SELECT TOP (12) c.KindCode AS Kind, c.BusinessDate AS Date, (SELECT COUNT(*) FROM app.FieldCheckItem i WHERE i.FieldCheckKey = c.FieldCheckKey AND i.ConditionCode IN (N'WORN', N'DAMAGED', N'MISSING')) AS Flagged,
                           COUNT(*) OVER () AS Total
                    FROM app.FieldCheck c WHERE c.UnitKey = @key AND c.BusinessDate <= @today ORDER BY c.BusinessDate DESC, c.FieldCheckKey DESC
                    """),
            ],
            """
            SELECT d.DateValue AS Date, N'Work order ' + w.WorkOrderCode + N' opened: ' + w.Summary AS Text FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey WHERE w.UnitKey = @key AND d.DateValue <= @today
            UNION ALL
            SELECT d.DateValue, N'Work order ' + w.WorkOrderCode + N' completed' FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.CompletedDateKey WHERE w.UnitKey = @key AND d.DateValue <= @today
            """),

        [RecordKinds.Lease] = new(
            $"""
            SELECT l.LeaseKey AS RecordKey, N'Lease ' + l.LeaseBusinessCode AS Title, p.PropertyName + N', ' + t.AcademicTermName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   l.LeaseBusinessCode AS Code, t.AcademicTermName AS Term, lt.LeaseTypeName AS LeaseType, l.LeaseStatusCode AS Status, l.ContractualMonthlyRent AS Rent, l.TotalConcessionAmount AS Concession,
                   s.DateValue AS Starts, e.DateValue AS Ends, x.DateValue AS Signed, CASE l.IsRenewal WHEN 1 THEN N'Renewal' ELSE N'New lease' END AS Origin
            FROM dw.FactLeaseAgreement l JOIN dw.DimProperty p ON p.PropertyKey = l.PropertyKey {Allowed}
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey JOIN dw.DimLeaseType lt ON lt.LeaseTypeKey = l.LeaseTypeKey
            JOIN dw.DimDate s ON s.DateKey = l.LeaseStartDateKey JOIN dw.DimDate e ON e.DateKey = l.LeaseEndDateKey LEFT JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey AND x.DateValue <= @today
            WHERE l.PublicId = @id
            """,
            [new("Term", "Term"), new("LeaseType", "Lease type"), new("Status", "Status"), new("Origin", "Origin"), new("Rent", "Monthly rent", "MONEY"), new("Concession", "Concessions", "MONEY"),
             new("Signed", "Signed", "DATE"), new("Starts", "Starts", "DATE"), new("Ends", "Ends", "DATE")],
            [
                new("space", "Space", null, [new("Unit", "Unit"), new("Bed", "Bed"), new("From", "From", "DATE"), new("To", "To", "DATE")],
                    """
                    SELECT TOP (12) u.UnitCode AS Unit, bd.BedCode AS Bed, a.EffectiveStartDate AS [From], a.EffectiveEndDate AS [To], u.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.BridgeLeaseSpaceAllocation a LEFT JOIN dw.DimUnit u ON u.UnitKey = a.UnitKey LEFT JOIN dw.DimBed bd ON bd.BedKey = a.BedKey
                    WHERE a.LeaseKey = @key ORDER BY a.EffectiveStartDate
                    """, RecordKinds.Unit),
                new("deposit", "Deposit", null, [new("Held", "Held", "MONEY"), new("MoveOut", "Moved out", "DATE"), new("Deadline", "Return by", "DATE"), new("Returned", "Returned", "DATE")],
                    """
                    SELECT TOP (5) d.HeldAmount AS Held, d.MoveOutDate AS MoveOut, d.DeadlineDate AS Deadline, CASE WHEN d.ReturnedDate <= @today THEN d.ReturnedDate END AS Returned, COUNT(*) OVER () AS Total
                    FROM dw.FactDeposit d WHERE d.LeaseKey = @key ORDER BY d.MoveOutDate DESC
                    """),
            ],
            """
            SELECT d.DateValue AS Date, REPLACE(e.EventTypeCode, N'_', N' ') AS Text FROM dw.FactLeaseEvent e JOIN dw.DimDate d ON d.DateKey = e.EventDateKey WHERE e.LeaseKey = @key AND d.DateValue <= @today
            """),

        [RecordKinds.Vendor] = new(
            """
            SELECT v.VendorKey AS RecordKey, v.VendorName AS Title, v.VendorCode AS Subtitle, CAST(NULL AS BIGINT) AS PropertyKey, CAST(NULL AS UNIQUEIDENTIFIER) AS PropertyId, CAST(NULL AS NVARCHAR(160)) AS PropertyName,
                   v.VendorCode AS Code, v.VendorCategoryCode AS Category, CASE v.IsActive WHEN 1 THEN N'Active' ELSE N'Inactive' END AS State
            FROM dw.DimVendor v WHERE v.PublicId = @id
            """,
            [new("Category", "Category"), new("State", "State")],
            [
                new("contracts", "Contracts", null,
                    [new("Property", "Property"), new("Category", "Category"), new("Annual", "Annual value", "MONEY", PermissionCodes.FinanceRead), new("Ends", "Ends", "DATE"), new("Insurance", "Insurance expires", "DATE")],
                    $"""
                    SELECT TOP (25) p.PropertyName AS Property, c.CategoryCode AS Category, c.AnnualValue AS Annual, c.EndDate AS Ends, c.InsuranceExpiryDate AS Insurance, p.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.FactVendorContract c JOIN dw.DimProperty p ON p.PropertyKey = c.PropertyKey {Allowed} WHERE c.VendorKey = @key ORDER BY c.EndDate DESC, p.PropertyName
                    """, RecordKinds.Property),
                new("work", "Open work orders", null, WorkOrderFields, WorkOrders("w.VendorKey = @key")),
                new("orders", "Purchase orders", PermissionCodes.FinanceRead, [new("Code", "Order"), new("Property", "Property"), new("Date", "Ordered", "DATE"), new("Amount", "Amount", "MONEY")],
                    $"""
                    SELECT TOP (25) o.PurchaseOrderCode AS Code, p.PropertyName AS Property, o.OrderDate AS Date, o.Amount, COUNT(*) OVER () AS Total
                    FROM dw.FactPurchaseOrder o JOIN dw.DimProperty p ON p.PropertyKey = o.PropertyKey {Allowed} WHERE o.VendorKey = @key AND o.OrderDate <= @today ORDER BY o.OrderDate DESC, o.PurchaseOrderCode
                    """),
            ],
            null),

        [RecordKinds.Equipment] = new(
            $"""
            SELECT e.EquipmentKey AS RecordKey, e.EquipmentCode AS Title, e.SystemCode + N', ' + p.PropertyName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   e.EquipmentCode AS Code, e.SystemCode AS System, b.BuildingName AS Building, b.PublicId AS Link_Building, CONVERT(nvarchar(4), e.InstallYear) AS Installed,
                   e.ExpectedLifeYears AS Life, e.ConditionScore AS Condition, e.WarrantyEndDate AS Warranty, e.ReplacementCost AS Replacement
            FROM dw.DimEquipment e JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey {Allowed} LEFT JOIN dw.DimBuilding b ON b.BuildingKey = e.BuildingKey
            WHERE e.PublicId = @id
            """,
            [new("System", "System"), new("Building", "Building"), new("Installed", "Installed"), new("Life", "Expected life, years", "NUMBER"), new("Condition", "Condition score", "NUMBER"),
             new("Warranty", "Warranty ends", "DATE"), new("Replacement", "Replacement cost", "MONEY")],
            [
                new("repairs", "Repairs", null, [new("Date", "Repaired", "DATE"), new("Cost", "Cost", "MONEY"), new("Resolution", "Outcome")],
                    """
                    SELECT TOP (25) r.RepairDate AS Date, r.Cost, r.ResolutionCode AS Resolution, COUNT(*) OVER () AS Total FROM dw.FactEquipmentRepair r
                    WHERE r.EquipmentKey = @key AND r.RepairDate <= @today ORDER BY r.RepairDate DESC
                    """),
                new("preventive", "Preventive work", null, [new("Due", "Due", "DATE"), new("Completed", "Completed", "DATE")],
                    "SELECT TOP (12) t.DueDate AS Due, t.CompletedDate AS Completed, COUNT(*) OVER () AS Total FROM app.PreventiveTask t WHERE t.EquipmentKey = @key ORDER BY t.DueDate DESC"),
            ],
            """
            SELECT r.RepairDate AS Date, N'Repaired: ' + REPLACE(r.ResolutionCode, N'_', N' ') AS Text FROM dw.FactEquipmentRepair r WHERE r.EquipmentKey = @key AND r.RepairDate <= @today
            UNION ALL
            SELECT t.CompletedDate, N'Preventive work completed' FROM app.PreventiveTask t WHERE t.EquipmentKey = @key AND t.CompletedDate <= @today
            """),

        [RecordKinds.Project] = new(
            """
            SELECT pr.ProjectKey AS RecordKey, pr.ProjectName AS Title, pr.ProjectCode AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   pr.ProjectCode AS Code, pr.ProjectTypeCode AS Type, pr.ProjectStatusCode AS Status, pr.BaselineStartDate AS Starts, pr.BaselineEndDate AS Ends, pr.ApprovedBudget AS Budget
            FROM dw.DimProject pr JOIN app.fnAllowedProject(@userKey, @now) ap ON ap.ProjectKey = pr.ProjectKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
            WHERE pr.PublicId = @id
            """,
            [new("Type", "Type"), new("Status", "Status"), new("Starts", "Baseline start", "DATE"), new("Ends", "Baseline end", "DATE"), new("Budget", "Approved budget", "MONEY")],
            [
                new("milestones", "Milestones", null, [new("Name", "Milestone"), new("Baseline", "Baseline", "DATE"), new("Forecast", "Forecast", "DATE"), new("Actual", "Actual", "DATE"), new("Status", "Status")],
                    """
                    SELECT TOP (25) m.MilestoneName AS Name, m.BaselineDate AS Baseline, m.ForecastDate AS Forecast, CASE WHEN m.ActualDate <= @today THEN m.ActualDate END AS Actual, m.MilestoneStatusCode AS Status,
                           COUNT(*) OVER () AS Total
                    FROM dw.FactProjectMilestone m WHERE m.ProjectKey = @key ORDER BY m.BaselineDate
                    """),
            ],
            "SELECT m.ActualDate AS Date, m.MilestoneName AS Text FROM dw.FactProjectMilestone m WHERE m.ProjectKey = @key AND m.ActualDate <= @today"),

        [RecordKinds.Campus] = new(
            """
            SELECT c.CampusKey AS RecordKey, c.CampusName AS Title, u.UniversityName AS Subtitle, CAST(NULL AS BIGINT) AS PropertyKey, CAST(NULL AS UNIQUEIDENTIFIER) AS PropertyId, CAST(NULL AS NVARCHAR(160)) AS PropertyName,
                   c.CampusCode AS Code, u.UniversityName AS University, m.MarketName AS Market
            FROM dw.DimCampus c JOIN dw.DimUniversity u ON u.UniversityKey = c.UniversityKey JOIN dw.DimMarket m ON m.MarketKey = c.MarketKey
            WHERE c.PublicId = @id AND EXISTS (SELECT 1 FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PrimaryCampusKey = c.CampusKey)
            """,
            [new("University", "University"), new("Market", "Market")],
            [
                new("properties", "Properties", null, [new("Name", "Property"), new("Beds", "Bed capacity", "NUMBER"), new("Stage", "Stage")],
                    $"""
                    SELECT p.PropertyName AS Name, p.TotalBedCapacity AS Beds, p.OperatingStageCode AS Stage, p.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.DimProperty p {Allowed} WHERE p.PrimaryCampusKey = @key ORDER BY p.PropertyName
                    """, RecordKinds.Property),
                new("terms", "Terms", null, [new("Name", "Term"), new("MoveIn", "Move-in", "DATE"), new("Starts", "Starts", "DATE"), new("Ends", "Ends", "DATE")],
                    """
                    SELECT TOP (8) t.AcademicTermName AS Name, t.MoveInDate AS MoveIn, t.StartDate AS Starts, t.EndDate AS Ends, COUNT(*) OVER () AS Total
                    FROM dw.DimAcademicTerm t WHERE t.CampusKey = @key AND t.EndDate >= @today ORDER BY t.StartDate
                    """),
                new("deals", "Deals", PermissionCodes.DealsRead, [new("Name", "Deal"), new("Direction", "Direction"), new("Decision", "Decision due", "DATE")],
                    $"""
                    SELECT TOP (25) d.DealName AS Name, d.DirectionCode AS Direction, d.DecisionDate AS Decision, d.PublicId AS LinkId, COUNT(*) OVER () AS Total
                    FROM dw.FactDeal d {Scoped} = d.AnchorPropertyKey WHERE d.CampusKey = @key ORDER BY d.DecisionDate, d.DealName
                    """, RecordKinds.Deal),
            ],
            null),

        [RecordKinds.Deal] = new(
            $"""
            SELECT d.DealKey AS RecordKey, d.DealName AS Title, d.DealCode + N', ' + c.CampusName AS Subtitle, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName,
                   d.DealCode AS Code, c.CampusName AS Campus, c.PublicId AS Link_Campus, d.DirectionCode AS Direction, d.Beds, d.Price, d.CapRate, d.DecisionDate AS Decision
            FROM dw.FactDeal d JOIN dw.DimProperty p ON p.PropertyKey = d.AnchorPropertyKey {Allowed} JOIN dw.DimCampus c ON c.CampusKey = d.CampusKey
            WHERE d.PublicId = @id
            """,
            [new("Campus", "Campus"), new("Direction", "Direction"), new("Beds", "Beds", "NUMBER"), new("Price", "Price", "MONEY"), new("CapRate", "Cap rate", "PERCENT"), new("Decision", "Decision due", "DATE")],
            [
                new("diligence", "Diligence", null, [new("Title", "Item"), new("Due", "Due", "DATE"), new("Completed", "Completed", "DATE")],
                    """
                    SELECT TOP (40) i.Title, i.DueDate AS Due, CASE WHEN i.CompletedDate <= @today THEN i.CompletedDate END AS Completed, COUNT(*) OVER () AS Total
                    FROM dw.FactDealDiligence i WHERE i.DealKey = @key AND i.OpenedDate <= @today ORDER BY i.DueDate, i.ItemCode
                    """),
                new("sales", "Comparable sales on this campus", null, [new("Code", "Sale"), new("Date", "Sold", "DATE"), new("Beds", "Beds", "NUMBER"), new("Price", "Price", "MONEY"), new("CapRate", "Cap rate", "PERCENT")],
                    """
                    SELECT TOP (10) s.SaleCode AS Code, s.SaleDate AS Date, s.Beds, s.Price, s.CapRate, COUNT(*) OVER () AS Total
                    FROM dw.FactComparableSale s JOIN dw.FactDeal d ON d.CampusKey = s.CampusKey WHERE d.DealKey = @key AND s.SaleDate <= @today ORDER BY s.SaleDate DESC
                    """),
            ],
            "SELECT s.EnteredDate AS Date, N'Stage: ' + s.StageCode AS Text FROM dw.FactDealStage s WHERE s.DealKey = @key AND s.EnteredDate <= @today"),
    };
}
