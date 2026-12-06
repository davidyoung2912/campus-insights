/*
Campus Insights - SQL Server Provisioning & Synthetic Seed
Document CAI-DATA-SQL-001 | Version 1.1 | Database: CampusInsights
Target: SQL Server 2019+; statically reviewed, run against your local instance before use

This is a comprehensive local/demo bootstrap and synthetic-seed script, not a production migration framework.
It creates schemas, tables, constraints, indexes, views, reference rows and a
synthetic 16-property / 11,000-bed data set. It does not connect to or use any
Campus Apartments internal data. Existing non-empty databases are not dropped.

NON-NEGOTIABLE ID CONTRACT
- Every relational PK and FK column is BIGINT.
- API-addressable entities have a separate UNIQUEIDENTIFIER PublicId.
- Do not expose internal BIGINT keys in routes, JSON, exports, browser state,
  telemetry, logs visible to users or AI tool contracts. Resolve PublicId to
  BIGINT only inside the trusted server/API layer.
- GUIDs are not authorization; every request requires server-side scope checks.

Run in SSMS/Azure Data Studio against a LOCAL development instance. The login
must be able to CREATE DATABASE, or create CampusInsights manually first.
A clean database is recommended for the first run. The seed block runs only
when dw.DimProperty is empty. Use versioned migrations for future schema changes.
All entities, users, financials, leases and events seeded here are fictional.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_ID(N'CampusInsights') IS NULL EXEC(N'CREATE DATABASE [CampusInsights]');
GO
USE [CampusInsights];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF SCHEMA_ID(N'ref') IS NULL EXEC(N'CREATE SCHEMA ref AUTHORIZATION dbo');
IF SCHEMA_ID(N'dw') IS NULL EXEC(N'CREATE SCHEMA dw AUTHORIZATION dbo');
IF SCHEMA_ID(N'sem') IS NULL EXEC(N'CREATE SCHEMA sem AUTHORIZATION dbo');
IF SCHEMA_ID(N'app') IS NULL EXEC(N'CREATE SCHEMA app AUTHORIZATION dbo');
IF SCHEMA_ID(N'ops') IS NULL EXEC(N'CREATE SCHEMA ops AUTHORIZATION dbo');
IF SCHEMA_ID(N'audit') IS NULL EXEC(N'CREATE SCHEMA audit AUTHORIZATION dbo');
IF SCHEMA_ID(N'stg') IS NULL EXEC(N'CREATE SCHEMA stg AUTHORIZATION dbo');
GO

/* REFERENCE TABLES */
IF OBJECT_ID(N'ref.Currency',N'U') IS NULL CREATE TABLE ref.Currency(
 CurrencyId BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 CurrencyCode CHAR(3) NOT NULL, CurrencyName NVARCHAR(80) NOT NULL, DecimalPlaces TINYINT NOT NULL DEFAULT(2), IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_ref_Currency_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ref_Currency_Code UNIQUE(CurrencyCode));
GO
IF OBJECT_ID(N'ref.SourceSystem',N'U') IS NULL CREATE TABLE ref.SourceSystem(
 SourceSystemId BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 SourceCode NVARCHAR(40) NOT NULL, SourceName NVARCHAR(120) NOT NULL, DomainCode NVARCHAR(40) NOT NULL,
 IsSynthetic BIT NOT NULL DEFAULT(1), IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_ref_SourceSystem_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ref_SourceSystem_Code UNIQUE(SourceCode));
GO
IF OBJECT_ID(N'ref.DataStatus',N'U') IS NULL CREATE TABLE ref.DataStatus(
 DataStatusId BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 StatusCode NVARCHAR(30) NOT NULL, StatusName NVARCHAR(80) NOT NULL, IsUsableForCertifiedMetrics BIT NOT NULL,
 CONSTRAINT UQ_ref_DataStatus_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ref_DataStatus_Code UNIQUE(StatusCode));
GO

/* RAW / STAGING INGESTION TABLES */
IF OBJECT_ID(N'stg.IngestionBatch',N'U') IS NULL CREATE TABLE stg.IngestionBatch(
 IngestionBatchKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 SourceSystemId BIGINT NOT NULL, DatasetCode NVARCHAR(80) NOT NULL, BatchCode NVARCHAR(80) NOT NULL,
 StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(30) NOT NULL,
 RowsReceived BIGINT NOT NULL DEFAULT(0), RowsAccepted BIGINT NOT NULL DEFAULT(0), RowsRejected BIGINT NOT NULL DEFAULT(0),
 WatermarkFromUtc DATETIME2(3) NULL, WatermarkToUtc DATETIME2(3) NULL, GeneratorVersion NVARCHAR(30) NULL,
 CONSTRAINT UQ_StgBatch_PublicId UNIQUE(PublicId), CONSTRAINT UQ_StgBatch_Code UNIQUE(BatchCode),
 CONSTRAINT FK_StgBatch_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId));
GO
IF OBJECT_ID(N'stg.InboundRecord',N'U') IS NULL CREATE TABLE stg.InboundRecord(
 InboundRecordKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 IngestionBatchKey BIGINT NOT NULL, SourceRecordCode NVARCHAR(120) NOT NULL, SourceModifiedAtUtc DATETIME2(3) NULL,
 ReceivedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), PayloadJson NVARCHAR(MAX) NOT NULL,
 PayloadHash VARBINARY(32) NULL, ValidationStatusCode NVARCHAR(30) NOT NULL DEFAULT N'PENDING', ErrorSummary NVARCHAR(1000) NULL,
 CONSTRAINT UQ_StgInbound_PublicId UNIQUE(PublicId), CONSTRAINT UQ_StgInbound_SourceRecord UNIQUE(IngestionBatchKey,SourceRecordCode),
 CONSTRAINT FK_StgInbound_Batch FOREIGN KEY(IngestionBatchKey) REFERENCES stg.IngestionBatch(IngestionBatchKey),
 CONSTRAINT CK_StgInbound_Json CHECK(ISJSON(PayloadJson)=1));
GO
IF OBJECT_ID(N'stg.RejectRecord',N'U') IS NULL CREATE TABLE stg.RejectRecord(
 RejectRecordKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 InboundRecordKey BIGINT NOT NULL, RejectedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 RuleCode NVARCHAR(60) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL, ErrorMessage NVARCHAR(1000) NOT NULL,
 CONSTRAINT UQ_StgReject_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_StgReject_Inbound FOREIGN KEY(InboundRecordKey) REFERENCES stg.InboundRecord(InboundRecordKey));
GO


/* CONFORMED DIMENSIONS - all PK and FK columns are BIGINT */
IF OBJECT_ID(N'dw.DimDate',N'U') IS NULL CREATE TABLE dw.DimDate(
 DateKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), DateValue DATE NOT NULL,
 CalendarYear SMALLINT NOT NULL, CalendarQuarter TINYINT NOT NULL, MonthNumber TINYINT NOT NULL, MonthName NVARCHAR(20) NOT NULL,
 DayOfMonth TINYINT NOT NULL, DayOfWeekNumber TINYINT NOT NULL, DayName NVARCHAR(20) NOT NULL,
 WeekStartDate DATE NOT NULL, MonthStartDate DATE NOT NULL, MonthEndDate DATE NOT NULL, IsWeekend BIT NOT NULL,
 CONSTRAINT UQ_DimDate_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimDate_Date UNIQUE(DateValue));
GO
IF OBJECT_ID(N'dw.DimRegion',N'U') IS NULL CREATE TABLE dw.DimRegion(
 RegionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), RegionCode NVARCHAR(20) NOT NULL,
 RegionName NVARCHAR(80) NOT NULL, SortOrder SMALLINT NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimRegion_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimRegion_Code UNIQUE(RegionCode));
GO
IF OBJECT_ID(N'dw.DimMarket',N'U') IS NULL CREATE TABLE dw.DimMarket(
 MarketKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), MarketCode NVARCHAR(30) NOT NULL,
 MarketName NVARCHAR(120) NOT NULL, RegionKey BIGINT NOT NULL, MarketTypeCode NVARCHAR(30) NOT NULL DEFAULT N'UNIVERSITY',
 CONSTRAINT UQ_DimMarket_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimMarket_Code UNIQUE(MarketCode),
 CONSTRAINT FK_DimMarket_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey));
GO
IF OBJECT_ID(N'dw.DimUniversity',N'U') IS NULL CREATE TABLE dw.DimUniversity(
 UniversityKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 UniversityCode NVARCHAR(30) NOT NULL, UniversityName NVARCHAR(160) NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimUniversity_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimUniversity_Code UNIQUE(UniversityCode));
GO
IF OBJECT_ID(N'dw.DimCampus',N'U') IS NULL CREATE TABLE dw.DimCampus(
 CampusKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), CampusCode NVARCHAR(30) NOT NULL,
 CampusName NVARCHAR(160) NOT NULL, UniversityKey BIGINT NOT NULL, MarketKey BIGINT NOT NULL, CalendarProfileCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_DimCampus_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimCampus_Code UNIQUE(CampusCode),
 CONSTRAINT FK_DimCampus_University FOREIGN KEY(UniversityKey) REFERENCES dw.DimUniversity(UniversityKey),
 CONSTRAINT FK_DimCampus_Market FOREIGN KEY(MarketKey) REFERENCES dw.DimMarket(MarketKey));
GO
IF OBJECT_ID(N'dw.DimOrganization',N'U') IS NULL CREATE TABLE dw.DimOrganization(
 OrganizationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), OrganizationCode NVARCHAR(40) NOT NULL,
 OrganizationName NVARCHAR(160) NOT NULL, OrganizationTypeCode NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DimOrganization_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimOrganization_Code UNIQUE(OrganizationCode));
GO
IF OBJECT_ID(N'dw.DimLegalEntity',N'U') IS NULL CREATE TABLE dw.DimLegalEntity(
 LegalEntityKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), LegalEntityCode NVARCHAR(40) NOT NULL,
 LegalEntityName NVARCHAR(160) NOT NULL, EntityTypeCode NVARCHAR(40) NOT NULL, CurrencyId BIGINT NOT NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimLegalEntity_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimLegalEntity_Code UNIQUE(LegalEntityCode),
 CONSTRAINT FK_DimLegalEntity_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.DimOwnershipVehicle',N'U') IS NULL CREATE TABLE dw.DimOwnershipVehicle(
 OwnershipVehicleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), VehicleCode NVARCHAR(40) NOT NULL,
 VehicleName NVARCHAR(160) NOT NULL, VehicleTypeCode NVARCHAR(40) NOT NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimOwnershipVehicle_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimOwnershipVehicle_Code UNIQUE(VehicleCode));
GO
IF OBJECT_ID(N'dw.DimProperty',N'U') IS NULL CREATE TABLE dw.DimProperty(
 PropertyKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyCode NVARCHAR(30) NOT NULL,
 PropertyName NVARCHAR(160) NOT NULL, RegionKey BIGINT NOT NULL, MarketKey BIGINT NOT NULL, PrimaryCampusKey BIGINT NOT NULL, CurrencyId BIGINT NOT NULL,
 PropertyTypeCode NVARCHAR(40) NOT NULL, ArchetypeCode NVARCHAR(40) NOT NULL, OperatingStageCode NVARCHAR(40) NOT NULL,
 PropertyTimeZone NVARCHAR(80) NOT NULL, TotalBedCapacity INT NOT NULL, TargetRentableBeds INT NOT NULL,
 OpenedDate DATE NULL, StabilizedDate DATE NULL, IsActive BIT NOT NULL DEFAULT(1), IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimProperty_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimProperty_Code UNIQUE(PropertyCode),
 CONSTRAINT FK_DimProperty_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_DimProperty_Market FOREIGN KEY(MarketKey) REFERENCES dw.DimMarket(MarketKey),
 CONSTRAINT FK_DimProperty_Campus FOREIGN KEY(PrimaryCampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT FK_DimProperty_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_DimProperty_Beds CHECK(TotalBedCapacity>0 AND TargetRentableBeds BETWEEN 0 AND TotalBedCapacity));
GO
IF OBJECT_ID(N'dw.BridgePropertyCampus',N'U') IS NULL CREATE TABLE dw.BridgePropertyCampus(
 PropertyCampusKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CampusKey BIGINT NOT NULL, RelationshipCode NVARCHAR(30) NOT NULL,
 IsPrimary BIT NOT NULL, EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL,
 CONSTRAINT FK_BPC_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_BPC_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT UQ_BPC UNIQUE(PropertyKey,CampusKey,EffectiveStartDate));
GO
IF OBJECT_ID(N'dw.BridgePropertyOwnership',N'U') IS NULL CREATE TABLE dw.BridgePropertyOwnership(
 PropertyOwnershipKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL,
 OwnershipVehicleKey BIGINT NULL, OwnershipPercent DECIMAL(9,6) NOT NULL, RelationshipCode NVARCHAR(40) NOT NULL,
 EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL,
 CONSTRAINT FK_BPO_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_BPO_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_BPO_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey),
 CONSTRAINT CK_BPO_Percent CHECK(OwnershipPercent BETWEEN 0 AND 1));
GO
IF OBJECT_ID(N'dw.BridgePropertyManagement',N'U') IS NULL CREATE TABLE dw.BridgePropertyManagement(
 PropertyManagementKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, OrganizationKey BIGINT NOT NULL,
 ManagementTypeCode NVARCHAR(40) NOT NULL, EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL,
 CONSTRAINT FK_BPM_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_BPM_Organization FOREIGN KEY(OrganizationKey) REFERENCES dw.DimOrganization(OrganizationKey));
GO
IF OBJECT_ID(N'dw.DimBuilding',N'U') IS NULL CREATE TABLE dw.DimBuilding(
 BuildingKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 BuildingCode NVARCHAR(40) NOT NULL, BuildingName NVARCHAR(120) NOT NULL,
 CONSTRAINT UQ_DimBuilding_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimBuilding_Code UNIQUE(PropertyKey,BuildingCode),
 CONSTRAINT FK_DimBuilding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.DimFloorPlan',N'U') IS NULL CREATE TABLE dw.DimFloorPlan(
 FloorPlanKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 FloorPlanCode NVARCHAR(30) NOT NULL, FloorPlanName NVARCHAR(80) NOT NULL, BedroomCount TINYINT NOT NULL,
 BathroomCount DECIMAL(3,1) NOT NULL, BedCapacity TINYINT NOT NULL,
 CONSTRAINT UQ_DimFloorPlan_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimFloorPlan_Code UNIQUE(PropertyKey,FloorPlanCode),
 CONSTRAINT FK_DimFloorPlan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.DimUnit',N'U') IS NULL CREATE TABLE dw.DimUnit(
 UnitKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 BuildingKey BIGINT NOT NULL, FloorPlanKey BIGINT NOT NULL, UnitCode NVARCHAR(40) NOT NULL, BedCapacity TINYINT NOT NULL,
 UnitStatusCode NVARCHAR(30) NOT NULL DEFAULT N'ACTIVE', IsRentable BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimUnit_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimUnit_Code UNIQUE(PropertyKey,UnitCode),
 CONSTRAINT FK_DimUnit_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimUnit_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT FK_DimUnit_FloorPlan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey));
GO
IF OBJECT_ID(N'dw.DimRoom',N'U') IS NULL CREATE TABLE dw.DimRoom(
 RoomKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), UnitKey BIGINT NOT NULL,
 RoomCode NVARCHAR(30) NOT NULL, RoomTypeCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_DimRoom_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimRoom_Code UNIQUE(UnitKey,RoomCode),
 CONSTRAINT FK_DimRoom_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey));
GO
IF OBJECT_ID(N'dw.DimBed',N'U') IS NULL CREATE TABLE dw.DimBed(
 BedKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 UnitKey BIGINT NOT NULL, RoomKey BIGINT NOT NULL, BedCode NVARCHAR(40) NOT NULL, IsRentable BIT NOT NULL DEFAULT(1),
 InventoryClassCode NVARCHAR(30) NOT NULL DEFAULT N'RENTABLE',
 CONSTRAINT UQ_DimBed_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimBed_Code UNIQUE(PropertyKey,BedCode),
 CONSTRAINT FK_DimBed_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimBed_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_DimBed_Room FOREIGN KEY(RoomKey) REFERENCES dw.DimRoom(RoomKey));
GO
IF OBJECT_ID(N'dw.DimAcademicYear',N'U') IS NULL CREATE TABLE dw.DimAcademicYear(
 AcademicYearKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AcademicYearCode NVARCHAR(20) NOT NULL,
 AcademicYearName NVARCHAR(60) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL,
 CONSTRAINT UQ_DimAcademicYear_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimAcademicYear_Code UNIQUE(AcademicYearCode),
 CONSTRAINT CK_DimAcademicYear_Dates CHECK(EndDate>StartDate));
GO
IF OBJECT_ID(N'dw.DimAcademicTerm',N'U') IS NULL CREATE TABLE dw.DimAcademicTerm(
 AcademicTermKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AcademicTermCode NVARCHAR(40) NOT NULL,
 AcademicTermName NVARCHAR(80) NOT NULL, AcademicYearKey BIGINT NOT NULL, CampusKey BIGINT NOT NULL, TermTypeCode NVARCHAR(20) NOT NULL,
 StartDate DATE NOT NULL, EndDate DATE NOT NULL, MoveInDate DATE NULL, MoveOutDate DATE NULL, PaceAnchorDate DATE NOT NULL,
 CONSTRAINT UQ_DimAcademicTerm_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimAcademicTerm_Code UNIQUE(AcademicTermCode,CampusKey),
 CONSTRAINT FK_DimAcademicTerm_Year FOREIGN KEY(AcademicYearKey) REFERENCES dw.DimAcademicYear(AcademicYearKey),
 CONSTRAINT FK_DimAcademicTerm_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT CK_DimAcademicTerm_Dates CHECK(EndDate>StartDate));
GO
IF OBJECT_ID(N'dw.DimLeadSource',N'U') IS NULL CREATE TABLE dw.DimLeadSource(
 LeadSourceKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), LeadSourceCode NVARCHAR(30) NOT NULL,
 LeadSourceName NVARCHAR(80) NOT NULL, ChannelGroupCode NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DimLeadSource_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimLeadSource_Code UNIQUE(LeadSourceCode));
GO
IF OBJECT_ID(N'dw.DimLeaseType',N'U') IS NULL CREATE TABLE dw.DimLeaseType(
 LeaseTypeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), LeaseTypeCode NVARCHAR(30) NOT NULL,
 LeaseTypeName NVARCHAR(80) NOT NULL, AllocationGrainCode NVARCHAR(20) NOT NULL,
 CONSTRAINT UQ_DimLeaseType_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimLeaseType_Code UNIQUE(LeaseTypeCode));
GO
IF OBJECT_ID(N'dw.DimLeaseStage',N'U') IS NULL CREATE TABLE dw.DimLeaseStage(
 LeaseStageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), StageCode NVARCHAR(30) NOT NULL,
 StageName NVARCHAR(80) NOT NULL, StageSequence SMALLINT NOT NULL, IsTerminal BIT NOT NULL,
 CONSTRAINT UQ_DimLeaseStage_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimLeaseStage_Code UNIQUE(StageCode));
GO
IF OBJECT_ID(N'dw.DimAccount',N'U') IS NULL CREATE TABLE dw.DimAccount(
 AccountKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AccountCode NVARCHAR(30) NOT NULL,
 AccountName NVARCHAR(120) NOT NULL, StatementSectionCode NVARCHAR(30) NOT NULL, AccountCategoryCode NVARCHAR(40) NOT NULL,
 IsOperatingRevenue BIT NOT NULL DEFAULT(0), IsOperatingExpense BIT NOT NULL DEFAULT(0), IsContraRevenue BIT NOT NULL DEFAULT(0),
 IsCapital BIT NOT NULL DEFAULT(0), IsControllable BIT NOT NULL DEFAULT(0), NormalBalanceCode NVARCHAR(10) NOT NULL DEFAULT N'DEBIT', IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimAccount_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimAccount_Code UNIQUE(AccountCode),
 CONSTRAINT CK_DimAccount_Class CHECK(NOT(IsOperatingRevenue=1 AND IsOperatingExpense=1)));
GO
IF OBJECT_ID(N'dw.DimPlanVersion',N'U') IS NULL CREATE TABLE dw.DimPlanVersion(
 PlanVersionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PlanVersionCode NVARCHAR(40) NOT NULL,
 PlanVersionName NVARCHAR(120) NOT NULL, PlanTypeCode NVARCHAR(20) NOT NULL, FiscalYear SMALLINT NOT NULL, VersionNumber SMALLINT NOT NULL,
 ApprovalStatusCode NVARCHAR(30) NOT NULL, CreatedDate DATE NOT NULL, IsCurrent BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_DimPlanVersion_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimPlanVersion_Code UNIQUE(PlanVersionCode));
GO
IF OBJECT_ID(N'dw.DimVendor',N'U') IS NULL CREATE TABLE dw.DimVendor(
 VendorKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), VendorCode NVARCHAR(40) NOT NULL,
 VendorName NVARCHAR(160) NOT NULL, VendorCategoryCode NVARCHAR(40) NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimVendor_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimVendor_Code UNIQUE(VendorCode));
GO
IF OBJECT_ID(N'dw.DimProject',N'U') IS NULL CREATE TABLE dw.DimProject(
 ProjectKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ProjectCode NVARCHAR(40) NOT NULL,
 ProjectName NVARCHAR(160) NOT NULL, PropertyKey BIGINT NULL, ProjectTypeCode NVARCHAR(40) NOT NULL, ProjectStatusCode NVARCHAR(30) NOT NULL,
 BaselineStartDate DATE NULL, BaselineEndDate DATE NULL, ApprovedBudget DECIMAL(19,4) NOT NULL DEFAULT(0), CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_DimProject_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimProject_Code UNIQUE(ProjectCode),
 CONSTRAINT FK_DimProject_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimProject_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.DimScenario',N'U') IS NULL CREATE TABLE dw.DimScenario(
 ScenarioKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ScenarioCode NVARCHAR(40) NOT NULL,
 ScenarioName NVARCHAR(120) NOT NULL, ScenarioTypeCode NVARCHAR(30) NOT NULL, Description NVARCHAR(500) NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimScenario_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimScenario_Code UNIQUE(ScenarioCode));
GO

/* FACTS: leasing, occupancy, financials, operations, projects and partnerships */
IF OBJECT_ID(N'dw.FactProspect',N'U') IS NULL CREATE TABLE dw.FactProspect(
 ProspectKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ProspectCode NVARCHAR(40) NOT NULL,
 PropertyKey BIGINT NOT NULL, LeadSourceKey BIGINT NOT NULL, FirstInquiryDateKey BIGINT NOT NULL, ProspectStatusCode NVARCHAR(30) NOT NULL,
 SyntheticCohortCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_FactProspect_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FactProspect_Code UNIQUE(ProspectCode),
 CONSTRAINT FK_Prospect_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Prospect_Source FOREIGN KEY(LeadSourceKey) REFERENCES dw.DimLeadSource(LeadSourceKey),
 CONSTRAINT FK_Prospect_Date FOREIGN KEY(FirstInquiryDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactLeadEvent',N'U') IS NULL CREATE TABLE dw.FactLeadEvent(
 LeadEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ProspectKey BIGINT NOT NULL,
 PropertyKey BIGINT NOT NULL, EventDateKey BIGINT NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, ResponseMinutes INT NULL,
 CampaignCode NVARCHAR(40) NULL,
 CONSTRAINT UQ_FactLeadEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeadEvent_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_LeadEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeadEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactApplication',N'U') IS NULL CREATE TABLE dw.FactApplication(
 ApplicationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 ApplicationCode NVARCHAR(50) NOT NULL, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CreatedDateKey BIGINT NOT NULL, CurrentStageCode NVARCHAR(30) NOT NULL, ApplicationStatusCode NVARCHAR(30) NOT NULL,
 DecisionDateKey BIGINT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_FactApplication_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FactApplication_Code UNIQUE(ApplicationCode),
 CONSTRAINT FK_Application_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_Application_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Application_Created FOREIGN KEY(CreatedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Application_Decision FOREIGN KEY(DecisionDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactApplicationStageEvent',N'U') IS NULL CREATE TABLE dw.FactApplicationStageEvent(
 ApplicationStageEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 ApplicationKey BIGINT NOT NULL, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, LeaseStageKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, OutcomeCode NVARCHAR(30) NULL,
 CONSTRAINT UQ_FactApplicationStageEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AppStage_Application FOREIGN KEY(ApplicationKey) REFERENCES dw.FactApplication(ApplicationKey),
 CONSTRAINT FK_AppStage_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_AppStage_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AppStage_Stage FOREIGN KEY(LeaseStageKey) REFERENCES dw.DimLeaseStage(LeaseStageKey),
 CONSTRAINT FK_AppStage_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactLeaseAgreement',N'U') IS NULL CREATE TABLE dw.FactLeaseAgreement(
 LeaseKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), LeaseBusinessCode NVARCHAR(60) NOT NULL,
 PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, LeaseTypeKey BIGINT NOT NULL, ProspectKey BIGINT NULL,
 ExecutedDateKey BIGINT NULL, LeaseStartDateKey BIGINT NOT NULL, LeaseEndDateKey BIGINT NOT NULL, LeaseStatusCode NVARCHAR(30) NOT NULL,
 ContractualMonthlyRent DECIMAL(19,4) NOT NULL, TotalConcessionAmount DECIMAL(19,4) NOT NULL DEFAULT(0), LeaseMonths SMALLINT NOT NULL,
 IsRenewal BIT NOT NULL DEFAULT(0), AllocatedBedCount SMALLINT NOT NULL, SourceSystemId BIGINT NOT NULL,
 CONSTRAINT UQ_FactLease_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FactLease_BusinessCode UNIQUE(LeaseBusinessCode),
 CONSTRAINT FK_Lease_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Lease_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Lease_Type FOREIGN KEY(LeaseTypeKey) REFERENCES dw.DimLeaseType(LeaseTypeKey),
 CONSTRAINT FK_Lease_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_Lease_ExecutedDate FOREIGN KEY(ExecutedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_StartDate FOREIGN KEY(LeaseStartDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_EndDate FOREIGN KEY(LeaseEndDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId),
 CONSTRAINT CK_Lease_Amounts CHECK(ContractualMonthlyRent>=0 AND TotalConcessionAmount>=0 AND AllocatedBedCount>0));
GO
IF OBJECT_ID(N'dw.BridgeLeaseSpaceAllocation',N'U') IS NULL CREATE TABLE dw.BridgeLeaseSpaceAllocation(
 LeaseSpaceAllocationKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, UnitKey BIGINT NULL, BedKey BIGINT NULL,
 AllocationQuantity SMALLINT NOT NULL, EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NOT NULL, AllocationGrainCode NVARCHAR(20) NOT NULL,
 CONSTRAINT FK_LeaseAlloc_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseAlloc_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeaseAlloc_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_LeaseAlloc_Bed FOREIGN KEY(BedKey) REFERENCES dw.DimBed(BedKey),
 CONSTRAINT CK_LeaseAlloc_Reference CHECK(BedKey IS NOT NULL OR UnitKey IS NOT NULL),
 CONSTRAINT CK_LeaseAlloc_Quantity CHECK(AllocationQuantity>0),
 CONSTRAINT CK_LeaseAlloc_Dates CHECK(EffectiveEndDate>=EffectiveStartDate));
GO
IF OBJECT_ID(N'dw.FactLeaseEvent',N'U') IS NULL CREATE TABLE dw.FactLeaseEvent(
 LeaseEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), LeaseKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, EventReasonCode NVARCHAR(40) NULL,
 CONSTRAINT UQ_FactLeaseEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeaseEvent_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactLeaseChargeSchedule',N'U') IS NULL CREATE TABLE dw.FactLeaseChargeSchedule(
 LeaseChargeScheduleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 LeaseKey BIGINT NOT NULL, ChargeDateKey BIGINT NOT NULL, ChargeTypeCode NVARCHAR(30) NOT NULL,
 ChargeAmount DECIMAL(19,4) NOT NULL, IsConcession BIT NOT NULL DEFAULT(0), CurrencyId BIGINT NOT NULL,
 ChargeDescription NVARCHAR(200) NULL,
 CONSTRAINT UQ_LeaseCharge_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeaseCharge_Grain UNIQUE(LeaseKey,ChargeDateKey,ChargeTypeCode),
 CONSTRAINT FK_LeaseCharge_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseCharge_Date FOREIGN KEY(ChargeDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_LeaseCharge_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_LeaseCharge_Amount CHECK(ChargeAmount>=0));
GO
IF OBJECT_ID(N'dw.FactRenewalEvent',N'U') IS NULL CREATE TABLE dw.FactRenewalEvent(
 RenewalEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 AcademicTermKey BIGINT NOT NULL, EventDateKey BIGINT NOT NULL, RenewalCohortCode NVARCHAR(50) NOT NULL, EligibleBeds INT NOT NULL,
 OffersSentBeds INT NOT NULL, AcceptedBeds INT NOT NULL, ExecutedRenewalBeds INT NOT NULL, DeclinedBeds INT NOT NULL, PendingBeds INT NOT NULL,
 CONSTRAINT UQ_FactRenewalEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Renewal_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Renewal_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Renewal_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_Renewal_Counts CHECK(EligibleBeds>=0 AND OffersSentBeds<=EligibleBeds AND AcceptedBeds<=OffersSentBeds AND ExecutedRenewalBeds<=AcceptedBeds));
GO
IF OBJECT_ID(N'dw.FactLeasingPaceSnapshot',N'U') IS NULL CREATE TABLE dw.FactLeasingPaceSnapshot(
 LeasingPaceSnapshotKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL, DaysBeforeTermStart SMALLINT NOT NULL,
 TargetBeds INT NOT NULL, GrossLeasedBeds INT NOT NULL, CancelledBeds INT NOT NULL, NetLeasedBeds INT NOT NULL,
 LeadCount INT NOT NULL, ApplicationCount INT NOT NULL, ExecutedLeaseCount INT NOT NULL,
 CONSTRAINT UQ_FactPace_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FactPace_Grain UNIQUE(PropertyKey,AcademicTermKey,SnapshotDateKey),
 CONSTRAINT FK_Pace_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Pace_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Pace_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_Pace_Counts CHECK(TargetBeds>=0 AND GrossLeasedBeds>=0 AND CancelledBeds>=0 AND NetLeasedBeds>=0 AND NetLeasedBeds<=GrossLeasedBeds));
GO
IF OBJECT_ID(N'dw.FactPropertyOperatingSnapshot',N'U') IS NULL CREATE TABLE dw.FactPropertyOperatingSnapshot(
 PropertyOperatingSnapshotKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PropertyKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL, AcademicTermKey BIGINT NULL, TotalBedCapacity INT NOT NULL,
 RentableBeds INT NOT NULL, OfflineBeds INT NOT NULL, PhysicalOccupiedBeds INT NOT NULL, LeasedBeds INT NOT NULL,
 AvailableBeds INT NOT NULL, ReadyVacantBeds INT NOT NULL,
 CONSTRAINT UQ_FactOperating_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FactOperating_Grain UNIQUE(PropertyKey,SnapshotDateKey,AcademicTermKey),
 CONSTRAINT FK_Operating_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Operating_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Operating_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT CK_Operating_Counts CHECK(RentableBeds>=0 AND OfflineBeds>=0 AND PhysicalOccupiedBeds<=RentableBeds AND LeasedBeds<=RentableBeds AND AvailableBeds<=RentableBeds));
GO
IF OBJECT_ID(N'dw.FactFinancialTransaction',N'U') IS NULL CREATE TABLE dw.FactFinancialTransaction(
 FinancialTransactionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), TransactionCode NVARCHAR(70) NOT NULL,
 PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PostingDateKey BIGINT NOT NULL,
 AccountingDateKey BIGINT NOT NULL, CurrencyId BIGINT NOT NULL, Amount DECIMAL(19,4) NOT NULL, Description NVARCHAR(240) NOT NULL,
 VendorKey BIGINT NULL, ProjectKey BIGINT NULL, SourceSystemId BIGINT NOT NULL, SourceRecordCode NVARCHAR(80) NOT NULL,
 IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_FinTx_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FinTx_Code UNIQUE(TransactionCode),
 CONSTRAINT FK_FinTx_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_FinTx_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_FinTx_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT FK_FinTx_PostDate FOREIGN KEY(PostingDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_FinTx_AccountingDate FOREIGN KEY(AccountingDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_FinTx_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT FK_FinTx_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_FinTx_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_FinTx_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId));
GO
IF OBJECT_ID(N'dw.FactReceivableSnapshot',N'U') IS NULL CREATE TABLE dw.FactReceivableSnapshot(
 ReceivableSnapshotKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL,
 AgingBucketCode NVARCHAR(20) NOT NULL, OpenBalance DECIMAL(19,4) NOT NULL, PastDueBalance DECIMAL(19,4) NOT NULL,
 CurrencyId BIGINT NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_Receivable_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Receivable_Grain UNIQUE(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode),
 CONSTRAINT FK_Receivable_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Receivable_Entity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Receivable_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Receivable_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_Receivable_Balance CHECK(OpenBalance>=0 AND PastDueBalance>=0 AND PastDueBalance<=OpenBalance));
GO
IF OBJECT_ID(N'dw.FactCashApplication',N'U') IS NULL CREATE TABLE dw.FactCashApplication(
 CashApplicationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, ApplicationDateKey BIGINT NOT NULL,
 CashReferenceCode NVARCHAR(70) NOT NULL, AppliedAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 ApplicationTypeCode NVARCHAR(30) NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_CashApplication_PublicId UNIQUE(PublicId), CONSTRAINT UQ_CashApplication_Reference UNIQUE(CashReferenceCode),
 CONSTRAINT FK_CashApplication_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CashApplication_Entity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_CashApplication_Date FOREIGN KEY(ApplicationDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_CashApplication_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_CashApplication_Amount CHECK(AppliedAmount>=0));
GO
IF OBJECT_ID(N'dw.FactBudgetLine',N'U') IS NULL CREATE TABLE dw.FactBudgetLine(
 BudgetLineKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PeriodDateKey BIGINT NOT NULL, PlanVersionKey BIGINT NOT NULL,
 CurrencyId BIGINT NOT NULL, BudgetAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Budget_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Budget_Grain UNIQUE(PropertyKey,AccountKey,PeriodDateKey,PlanVersionKey),
 CONSTRAINT FK_Budget_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Budget_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Budget_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT FK_Budget_Date FOREIGN KEY(PeriodDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Budget_Version FOREIGN KEY(PlanVersionKey) REFERENCES dw.DimPlanVersion(PlanVersionKey),
 CONSTRAINT FK_Budget_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactForecastLine',N'U') IS NULL CREATE TABLE dw.FactForecastLine(
 ForecastLineKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PeriodDateKey BIGINT NOT NULL, PlanVersionKey BIGINT NOT NULL,
 ScenarioKey BIGINT NULL, CurrencyId BIGINT NOT NULL, ForecastAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Forecast_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Forecast_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Forecast_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Forecast_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT FK_Forecast_Date FOREIGN KEY(PeriodDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Forecast_Version FOREIGN KEY(PlanVersionKey) REFERENCES dw.DimPlanVersion(PlanVersionKey),
 CONSTRAINT FK_Forecast_Scenario FOREIGN KEY(ScenarioKey) REFERENCES dw.DimScenario(ScenarioKey),
 CONSTRAINT FK_Forecast_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactWorkOrder',N'U') IS NULL CREATE TABLE dw.FactWorkOrder(
 WorkOrderKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), WorkOrderCode NVARCHAR(50) NOT NULL,
 PropertyKey BIGINT NOT NULL, UnitKey BIGINT NULL, BedKey BIGINT NULL, VendorKey BIGINT NULL, OpenedDateKey BIGINT NOT NULL,
 CompletedDateKey BIGINT NULL, CategoryCode NVARCHAR(40) NOT NULL, PriorityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 EstimatedCost DECIMAL(19,4) NOT NULL, ActualCost DECIMAL(19,4) NULL, Summary NVARCHAR(240) NOT NULL,
 CONSTRAINT UQ_WorkOrder_PublicId UNIQUE(PublicId), CONSTRAINT UQ_WorkOrder_Code UNIQUE(WorkOrderCode),
 CONSTRAINT FK_WorkOrder_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_WorkOrder_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_WorkOrder_Bed FOREIGN KEY(BedKey) REFERENCES dw.DimBed(BedKey),
 CONSTRAINT FK_WorkOrder_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_WorkOrder_OpenedDate FOREIGN KEY(OpenedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_WorkOrder_CompletedDate FOREIGN KEY(CompletedDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactWorkOrderEvent',N'U') IS NULL CREATE TABLE dw.FactWorkOrderEvent(
 WorkOrderEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), WorkOrderKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, Notes NVARCHAR(300) NULL,
 CONSTRAINT UQ_WorkOrderEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_WorkOrderEvent_WorkOrder FOREIGN KEY(WorkOrderKey) REFERENCES dw.FactWorkOrder(WorkOrderKey),
 CONSTRAINT FK_WorkOrderEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactUnitTurn',N'U') IS NULL CREATE TABLE dw.FactUnitTurn(
 UnitTurnKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), TurnCode NVARCHAR(50) NOT NULL,
 PropertyKey BIGINT NOT NULL, UnitKey BIGINT NOT NULL, MoveOutDateKey BIGINT NOT NULL, TurnStartDateKey BIGINT NOT NULL,
 ReadyDateKey BIGINT NULL, TurnStatusCode NVARCHAR(30) NOT NULL, TurnCost DECIMAL(19,4) NOT NULL, RequiredReadyDate DATE NOT NULL,
 CONSTRAINT UQ_UnitTurn_PublicId UNIQUE(PublicId), CONSTRAINT UQ_UnitTurn_Code UNIQUE(TurnCode),
 CONSTRAINT FK_UnitTurn_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UnitTurn_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_UnitTurn_MoveOut FOREIGN KEY(MoveOutDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_UnitTurn_Start FOREIGN KEY(TurnStartDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_UnitTurn_Ready FOREIGN KEY(ReadyDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactMarketingSpend',N'U') IS NULL CREATE TABLE dw.FactMarketingSpend(
 MarketingSpendKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PropertyKey BIGINT NOT NULL,
 LeadSourceKey BIGINT NOT NULL, SpendDateKey BIGINT NOT NULL, CampaignCode NVARCHAR(50) NOT NULL, SpendAmount DECIMAL(19,4) NOT NULL,
 CurrencyId BIGINT NOT NULL, CONSTRAINT UQ_MarketingSpend_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_MktSpend_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_MktSpend_Source FOREIGN KEY(LeadSourceKey) REFERENCES dw.DimLeadSource(LeadSourceKey),
 CONSTRAINT FK_MktSpend_Date FOREIGN KEY(SpendDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_MktSpend_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactProjectMilestone',N'U') IS NULL CREATE TABLE dw.FactProjectMilestone(
 ProjectMilestoneKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ProjectKey BIGINT NOT NULL,
 MilestoneCode NVARCHAR(50) NOT NULL, MilestoneName NVARCHAR(160) NOT NULL, BaselineDate DATE NOT NULL, ForecastDate DATE NOT NULL,
 ActualDate DATE NULL, MilestoneStatusCode NVARCHAR(30) NOT NULL, IsCritical BIT NOT NULL,
 CONSTRAINT UQ_ProjectMilestone_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ProjectMilestone_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
GO
IF OBJECT_ID(N'dw.FactCapitalProjectCost',N'U') IS NULL CREATE TABLE dw.FactCapitalProjectCost(
 CapitalProjectCostKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ProjectKey BIGINT NOT NULL,
 PropertyKey BIGINT NOT NULL, CostDateKey BIGINT NOT NULL, CostTypeCode NVARCHAR(30) NOT NULL, CostStatusCode NVARCHAR(30) NOT NULL,
 CostAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_CapitalCost_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CapitalCost_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_CapitalCost_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CapitalCost_Date FOREIGN KEY(CostDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_CapitalCost_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactPartnershipAgreement',N'U') IS NULL CREATE TABLE dw.FactPartnershipAgreement(
 PartnershipAgreementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AgreementCode NVARCHAR(50) NOT NULL,
 UniversityKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, AgreementTypeCode NVARCHAR(40) NOT NULL, AgreementStatusCode NVARCHAR(30) NOT NULL,
 EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_Partnership_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Partnership_Code UNIQUE(AgreementCode),
 CONSTRAINT FK_Partnership_University FOREIGN KEY(UniversityKey) REFERENCES dw.DimUniversity(UniversityKey),
 CONSTRAINT FK_Partnership_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.FactPartnershipObligation',N'U') IS NULL CREATE TABLE dw.FactPartnershipObligation(
 PartnershipObligationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PartnershipAgreementKey BIGINT NOT NULL, ObligationCode NVARCHAR(50) NOT NULL, ObligationName NVARCHAR(180) NOT NULL,
 DueDate DATE NOT NULL, ObligationStatusCode NVARCHAR(30) NOT NULL, EvidenceStatusCode NVARCHAR(30) NOT NULL,
 InternalOwnerRoleCode NVARCHAR(40) NOT NULL, CONSTRAINT UQ_PartnershipObligation_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PartnershipObligation_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey));
GO

/* APPLICATION / UX / AUTHORIZATION TABLES */
IF OBJECT_ID(N'app.AppUser',N'U') IS NULL CREATE TABLE app.AppUser(
 AppUserKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 ExternalSubject NVARCHAR(200) NOT NULL, DisplayName NVARCHAR(120) NOT NULL, EmailAddress NVARCHAR(200) NOT NULL,
 UserStatusCode NVARCHAR(30) NOT NULL DEFAULT N'ACTIVE', IsSynthetic BIT NOT NULL DEFAULT(1), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_AppUser_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppUser_Subject UNIQUE(ExternalSubject), CONSTRAINT UQ_AppUser_Email UNIQUE(EmailAddress));
GO
IF OBJECT_ID(N'app.Role',N'U') IS NULL CREATE TABLE app.Role(
 RoleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), RoleCode NVARCHAR(50) NOT NULL,
 RoleName NVARCHAR(120) NOT NULL, PersonaCode NVARCHAR(20) NULL, IsSystemRole BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_AppRole_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppRole_Code UNIQUE(RoleCode));
GO
IF OBJECT_ID(N'app.Permission',N'U') IS NULL CREATE TABLE app.Permission(
 PermissionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 PermissionCode NVARCHAR(80) NOT NULL, PermissionName NVARCHAR(140) NOT NULL, Description NVARCHAR(300) NULL,
 CONSTRAINT UQ_AppPermission_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppPermission_Code UNIQUE(PermissionCode));
GO
IF OBJECT_ID(N'app.UserRole',N'U') IS NULL CREATE TABLE app.UserRole(
 UserRoleKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, RoleKey BIGINT NOT NULL,
 EffectiveStartUtc DATETIME2(3) NOT NULL, EffectiveEndUtc DATETIME2(3) NULL,
 CONSTRAINT FK_UserRole_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_UserRole_Role FOREIGN KEY(RoleKey) REFERENCES app.Role(RoleKey),
 CONSTRAINT UQ_UserRole UNIQUE(AppUserKey,RoleKey,EffectiveStartUtc));
GO
IF OBJECT_ID(N'app.RolePermission',N'U') IS NULL CREATE TABLE app.RolePermission(
 RolePermissionKey BIGINT IDENTITY PRIMARY KEY, RoleKey BIGINT NOT NULL, PermissionKey BIGINT NOT NULL,
 CONSTRAINT FK_RolePermission_Role FOREIGN KEY(RoleKey) REFERENCES app.Role(RoleKey),
 CONSTRAINT FK_RolePermission_Permission FOREIGN KEY(PermissionKey) REFERENCES app.Permission(PermissionKey),
 CONSTRAINT UQ_RolePermission UNIQUE(RoleKey,PermissionKey));
GO
IF OBJECT_ID(N'app.UserScopeGrant',N'U') IS NULL CREATE TABLE app.UserScopeGrant(
 UserScopeGrantKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AppUserKey BIGINT NOT NULL,
 ScopeTypeCode NVARCHAR(30) NOT NULL, TargetPublicId UNIQUEIDENTIFIER NOT NULL, GrantTypeCode NVARCHAR(20) NOT NULL DEFAULT N'ALLOW',
 EffectiveStartUtc DATETIME2(3) NOT NULL, EffectiveEndUtc DATETIME2(3) NULL, GrantedBySubject NVARCHAR(200) NOT NULL,
 CONSTRAINT UQ_UserScopeGrant_PublicId UNIQUE(PublicId), CONSTRAINT FK_UserScopeGrant_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT UQ_UserScopeGrant UNIQUE(AppUserKey,ScopeTypeCode,TargetPublicId,EffectiveStartUtc));
GO
IF OBJECT_ID(N'app.UserPreference',N'U') IS NULL CREATE TABLE app.UserPreference(
 UserPreferenceKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 AppUserKey BIGINT NOT NULL, PreferenceCode NVARCHAR(60) NOT NULL, PreferenceJson NVARCHAR(MAX) NOT NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_UserPreference_PublicId UNIQUE(PublicId), CONSTRAINT UQ_UserPreference_Code UNIQUE(AppUserKey,PreferenceCode),
 CONSTRAINT FK_UserPreference_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_UserPreference_Json CHECK(ISJSON(PreferenceJson)=1));
GO
IF OBJECT_ID(N'app.DashboardLayout',N'U') IS NULL CREATE TABLE app.DashboardLayout(
 DashboardLayoutKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 AppUserKey BIGINT NOT NULL, PersonaCode NVARCHAR(40) NOT NULL, LayoutCode NVARCHAR(60) NOT NULL,
 LayoutJson NVARCHAR(MAX) NOT NULL, IsDefault BIT NOT NULL DEFAULT(0), UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_DashboardLayout_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DashboardLayout_UserPersona UNIQUE(AppUserKey,PersonaCode,LayoutCode),
 CONSTRAINT FK_DashboardLayout_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DashboardLayout_Json CHECK(ISJSON(LayoutJson)=1));
GO
IF OBJECT_ID(N'app.AppNotification',N'U') IS NULL CREATE TABLE app.AppNotification(
 AppNotificationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 AppUserKey BIGINT NOT NULL, NotificationTypeCode NVARCHAR(40) NOT NULL, Title NVARCHAR(160) NOT NULL,
 Summary NVARCHAR(500) NOT NULL, TargetRoute NVARCHAR(300) NULL, RelatedEntityPublicId UNIQUEIDENTIFIER NULL,
 IsRead BIT NOT NULL DEFAULT(0), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), ReadAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_AppNotification_PublicId UNIQUE(PublicId), CONSTRAINT FK_AppNotification_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.Exception',N'U') IS NULL CREATE TABLE app.Exception(
 ExceptionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ExceptionCode NVARCHAR(50) NOT NULL,
 ExceptionTypeCode NVARCHAR(40) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 PropertyKey BIGINT NULL, ProjectKey BIGINT NULL, MetricCode NVARCHAR(40) NULL, Title NVARCHAR(180) NOT NULL,
 Description NVARCHAR(1000) NULL, EstimatedExposure DECIMAL(19,4) NULL, CurrencyId BIGINT NULL,
 DetectedAtUtc DATETIME2(3) NOT NULL, ResolvedAtUtc DATETIME2(3) NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_AppException_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppException_Code UNIQUE(ExceptionCode),
 CONSTRAINT FK_AppException_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AppException_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_AppException_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'app.ActionItem',N'U') IS NULL CREATE TABLE app.ActionItem(
 ActionItemKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ActionCode NVARCHAR(50) NOT NULL,
 ExceptionKey BIGINT NULL, PropertyKey BIGINT NULL, ProjectKey BIGINT NULL, AssignedToUserKey BIGINT NULL, CreatedByUserKey BIGINT NOT NULL,
 Title NVARCHAR(180) NOT NULL, Description NVARCHAR(1000) NULL, PriorityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 DueDate DATE NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CompletedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ActionItem_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ActionItem_Code UNIQUE(ActionCode),
 CONSTRAINT FK_ActionItem_Exception FOREIGN KEY(ExceptionKey) REFERENCES app.Exception(ExceptionKey),
 CONSTRAINT FK_ActionItem_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ActionItem_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_ActionItem_Assignee FOREIGN KEY(AssignedToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ActionItem_Creator FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.ActionComment',N'U') IS NULL CREATE TABLE app.ActionComment(
 ActionCommentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ActionItemKey BIGINT NOT NULL,
 AppUserKey BIGINT NOT NULL, CommentText NVARCHAR(2000) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ActionComment_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ActionComment_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionComment_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.SavedView',N'U') IS NULL CREATE TABLE app.SavedView(
 SavedViewKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AppUserKey BIGINT NOT NULL,
 ViewCode NVARCHAR(60) NOT NULL, ViewName NVARCHAR(120) NOT NULL, ModuleCode NVARCHAR(40) NOT NULL,
 FilterJson NVARCHAR(MAX) NOT NULL, IsShared BIT NOT NULL DEFAULT(0), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_SavedView_PublicId UNIQUE(PublicId), CONSTRAINT FK_SavedView_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SavedView_Json CHECK(ISJSON(FilterJson)=1));
GO
IF OBJECT_ID(N'app.ReportDefinition',N'U') IS NULL CREATE TABLE app.ReportDefinition(
 ReportDefinitionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AppUserKey BIGINT NOT NULL,
 ReportCode NVARCHAR(60) NOT NULL, ReportName NVARCHAR(160) NOT NULL, ModuleCode NVARCHAR(40) NOT NULL,
 DefinitionJson NVARCHAR(MAX) NOT NULL, AudienceCode NVARCHAR(30) NOT NULL DEFAULT N'INTERNAL',
 ApprovalStatusCode NVARCHAR(30) NOT NULL DEFAULT N'DRAFT', CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ReportDefinition_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ReportDefinition_Code UNIQUE(ReportCode),
 CONSTRAINT FK_ReportDefinition_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ReportDefinition_Json CHECK(ISJSON(DefinitionJson)=1));
GO
IF OBJECT_ID(N'app.ReportSchedule',N'U') IS NULL CREATE TABLE app.ReportSchedule(
 ReportScheduleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 ReportDefinitionKey BIGINT NOT NULL, CreatedByUserKey BIGINT NOT NULL, ScheduleCode NVARCHAR(60) NOT NULL,
 FrequencyCode NVARCHAR(20) NOT NULL, TimeZoneCode NVARCHAR(80) NOT NULL, NextRunAtUtc DATETIME2(3) NULL,
 IsEnabled BIT NOT NULL DEFAULT(0), DeliveryModeCode NVARCHAR(30) NOT NULL DEFAULT N'IN_APP',
 LastRunAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ReportSchedule_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ReportSchedule_Code UNIQUE(ScheduleCode),
 CONSTRAINT FK_ReportSchedule_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT FK_ReportSchedule_User FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.ExportJob',N'U') IS NULL CREATE TABLE app.ExportJob(
 ExportJobKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), AppUserKey BIGINT NOT NULL,
 ReportDefinitionKey BIGINT NULL, ExportTypeCode NVARCHAR(20) NOT NULL, ExportStatusCode NVARCHAR(30) NOT NULL,
 RequestJson NVARCHAR(MAX) NOT NULL, ResultFileName NVARCHAR(240) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CompletedAtUtc DATETIME2(3) NULL, ExpiresAtUtc DATETIME2(3) NULL, FailureCode NVARCHAR(50) NULL,
 CONSTRAINT UQ_ExportJob_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ExportJob_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ExportJob_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT CK_ExportJob_Json CHECK(ISJSON(RequestJson)=1));
GO

/* OPERATIONS / METRIC CATALOGUE / AUDIT */
IF OBJECT_ID(N'ops.PipelineRun',N'U') IS NULL CREATE TABLE ops.PipelineRun(
 PipelineRunKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), PipelineCode NVARCHAR(80) NOT NULL,
 StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(30) NOT NULL,
 RowsRead BIGINT NOT NULL DEFAULT(0), RowsWritten BIGINT NOT NULL DEFAULT(0), RowsRejected BIGINT NOT NULL DEFAULT(0), ErrorSummary NVARCHAR(1000) NULL,
 CONSTRAINT UQ_PipelineRun_PublicId UNIQUE(PublicId));
GO
IF OBJECT_ID(N'ops.DatasetRefresh',N'U') IS NULL CREATE TABLE ops.DatasetRefresh(
 DatasetRefreshKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), DatasetCode NVARCHAR(80) NOT NULL,
 SourceSystemId BIGINT NOT NULL, PipelineRunKey BIGINT NULL, LastRefreshAtUtc DATETIME2(3) NOT NULL,
 NextExpectedAtUtc DATETIME2(3) NULL, DataStatusCode NVARCHAR(30) NOT NULL, RowsLoaded BIGINT NOT NULL, DataVersion NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DatasetRefresh_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DatasetRefresh_Dataset UNIQUE(DatasetCode),
 CONSTRAINT FK_DatasetRefresh_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId),
 CONSTRAINT FK_DatasetRefresh_Run FOREIGN KEY(PipelineRunKey) REFERENCES ops.PipelineRun(PipelineRunKey));
GO
IF OBJECT_ID(N'ops.DataQualityRule',N'U') IS NULL CREATE TABLE ops.DataQualityRule(
 DataQualityRuleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), RuleCode NVARCHAR(60) NOT NULL,
 DatasetCode NVARCHAR(80) NOT NULL, RuleName NVARCHAR(160) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL,
 RuleDescription NVARCHAR(500) NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DQRule_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DQRule_Code UNIQUE(RuleCode));
GO
IF OBJECT_ID(N'ops.DataQualityResult',N'U') IS NULL CREATE TABLE ops.DataQualityResult(
 DataQualityResultKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(),
 DataQualityRuleKey BIGINT NOT NULL, PipelineRunKey BIGINT NULL, EvaluatedAtUtc DATETIME2(3) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL, FailedRecordCount BIGINT NOT NULL, ResultSummary NVARCHAR(1000) NULL,
 CONSTRAINT UQ_DQResult_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DQResult_Rule FOREIGN KEY(DataQualityRuleKey) REFERENCES ops.DataQualityRule(DataQualityRuleKey),
 CONSTRAINT FK_DQResult_Run FOREIGN KEY(PipelineRunKey) REFERENCES ops.PipelineRun(PipelineRunKey));
GO
IF OBJECT_ID(N'ops.MetricDefinition',N'U') IS NULL CREATE TABLE ops.MetricDefinition(
 MetricDefinitionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), MetricCode NVARCHAR(60) NOT NULL,
 MetricName NVARCHAR(140) NOT NULL, DomainCode NVARCHAR(40) NOT NULL, DefinitionText NVARCHAR(1000) NOT NULL,
 FormulaText NVARCHAR(1000) NOT NULL, UnitCode NVARCHAR(30) NOT NULL, AggregationRule NVARCHAR(60) NOT NULL,
 OwnerRoleCode NVARCHAR(50) NOT NULL, CertificationStatusCode NVARCHAR(30) NOT NULL, DefinitionVersion NVARCHAR(20) NOT NULL,
 IsActive BIT NOT NULL DEFAULT(1), CONSTRAINT UQ_MetricDefinition_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_MetricDefinition_CodeVersion UNIQUE(MetricCode,DefinitionVersion));
GO
IF OBJECT_ID(N'audit.AuditEvent',N'U') IS NULL CREATE TABLE audit.AuditEvent(
 AuditEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID(), ActorSubject NVARCHAR(200) NOT NULL,
 EventTypeCode NVARCHAR(60) NOT NULL, ResourceTypeCode NVARCHAR(60) NOT NULL, ResourcePublicId UNIQUEIDENTIFIER NULL,
 OutcomeCode NVARCHAR(30) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CorrelationId UNIQUEIDENTIFIER NOT NULL, MetadataJson NVARCHAR(MAX) NULL,
 CONSTRAINT UQ_AuditEvent_PublicId UNIQUE(PublicId), CONSTRAINT CK_AuditEvent_Json CHECK(MetadataJson IS NULL OR ISJSON(MetadataJson)=1));
GO

/* INDEXES SUPPORTING THE FIRST UX AND API QUERIES */
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimProperty_RegionMarket' AND object_id=OBJECT_ID(N'dw.DimProperty')) CREATE INDEX IX_DimProperty_RegionMarket ON dw.DimProperty(RegionKey,MarketKey) INCLUDE(PropertyCode,PropertyName,TotalBedCapacity,TargetRentableBeds,OperatingStageCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimUnit_Property' AND object_id=OBJECT_ID(N'dw.DimUnit')) CREATE INDEX IX_DimUnit_Property ON dw.DimUnit(PropertyKey) INCLUDE(BuildingKey,FloorPlanKey,BedCapacity,IsRentable);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimBed_PropertyUnit' AND object_id=OBJECT_ID(N'dw.DimBed')) CREATE INDEX IX_DimBed_PropertyUnit ON dw.DimBed(PropertyKey,UnitKey) INCLUDE(RoomKey,IsRentable,InventoryClassCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimTerm_CampusStart' AND object_id=OBJECT_ID(N'dw.DimAcademicTerm')) CREATE INDEX IX_DimTerm_CampusStart ON dw.DimAcademicTerm(CampusKey,StartDate) INCLUDE(AcademicTermCode,TermTypeCode,AcademicYearKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Pace_PropertyTermDate' AND object_id=OBJECT_ID(N'dw.FactLeasingPaceSnapshot')) CREATE INDEX IX_Pace_PropertyTermDate ON dw.FactLeasingPaceSnapshot(PropertyKey,AcademicTermKey,SnapshotDateKey) INCLUDE(DaysBeforeTermStart,NetLeasedBeds,TargetBeds,LeadCount,ApplicationCount,ExecutedLeaseCount);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Operating_PropertyDate' AND object_id=OBJECT_ID(N'dw.FactPropertyOperatingSnapshot')) CREATE INDEX IX_Operating_PropertyDate ON dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey DESC) INCLUDE(RentableBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,OfflineBeds);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Lease_PropertyTermStatus' AND object_id=OBJECT_ID(N'dw.FactLeaseAgreement')) CREATE INDEX IX_Lease_PropertyTermStatus ON dw.FactLeaseAgreement(PropertyKey,AcademicTermKey,LeaseStatusCode) INCLUDE(LeaseTypeKey,ContractualMonthlyRent,AllocatedBedCount,ExecutedDateKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FinTx_PropertyDateAccount' AND object_id=OBJECT_ID(N'dw.FactFinancialTransaction')) CREATE INDEX IX_FinTx_PropertyDateAccount ON dw.FactFinancialTransaction(PropertyKey,AccountingDateKey,AccountKey) INCLUDE(Amount,LegalEntityKey,CurrencyId);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FinTx_AccountDate' AND object_id=OBJECT_ID(N'dw.FactFinancialTransaction')) CREATE INDEX IX_FinTx_AccountDate ON dw.FactFinancialTransaction(AccountKey,AccountingDateKey) INCLUDE(PropertyKey,Amount,LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_WorkOrder_PropertyStatus' AND object_id=OBJECT_ID(N'dw.FactWorkOrder')) CREATE INDEX IX_WorkOrder_PropertyStatus ON dw.FactWorkOrder(PropertyKey,StatusCode,PriorityCode) INCLUDE(OpenedDateKey,CompletedDateKey,EstimatedCost,ActualCost);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionItem_AssigneeStatusDue' AND object_id=OBJECT_ID(N'app.ActionItem')) CREATE INDEX IX_ActionItem_AssigneeStatusDue ON app.ActionItem(AssignedToUserKey,StatusCode,DueDate) INCLUDE(PriorityCode,PropertyKey,ProjectKey,CreatedAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplication_PropertyDate' AND object_id=OBJECT_ID(N'dw.FactApplication')) CREATE INDEX IX_FactApplication_PropertyDate ON dw.FactApplication(PropertyKey,CreatedDateKey) INCLUDE(CurrentStageCode,ApplicationStatusCode,ProspectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplicationStage_ApplicationDate' AND object_id=OBJECT_ID(N'dw.FactApplicationStageEvent')) CREATE INDEX IX_FactApplicationStage_ApplicationDate ON dw.FactApplicationStageEvent(ApplicationKey,EventDateKey) INCLUDE(LeaseStageKey,EventAtUtc,OutcomeCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeaseCharge_LeaseDate' AND object_id=OBJECT_ID(N'dw.FactLeaseChargeSchedule')) CREATE INDEX IX_LeaseCharge_LeaseDate ON dw.FactLeaseChargeSchedule(LeaseKey,ChargeDateKey) INCLUDE(ChargeAmount,ChargeTypeCode,IsConcession);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Receivable_PropertySnapshot' AND object_id=OBJECT_ID(N'dw.FactReceivableSnapshot')) CREATE INDEX IX_Receivable_PropertySnapshot ON dw.FactReceivableSnapshot(PropertyKey,SnapshotDateKey) INCLUDE(AgingBucketCode,OpenBalance,PastDueBalance);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CashApplication_PropertyDate' AND object_id=OBJECT_ID(N'dw.FactCashApplication')) CREATE INDEX IX_CashApplication_PropertyDate ON dw.FactCashApplication(PropertyKey,ApplicationDateKey) INCLUDE(AppliedAmount,ApplicationTypeCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AppNotification_UserReadDate' AND object_id=OBJECT_ID(N'app.AppNotification')) CREATE INDEX IX_AppNotification_UserReadDate ON app.AppNotification(AppUserKey,IsRead,CreatedAtUtc DESC);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_StgInbound_BatchStatus' AND object_id=OBJECT_ID(N'stg.InboundRecord')) CREATE INDEX IX_StgInbound_BatchStatus ON stg.InboundRecord(IngestionBatchKey,ValidationStatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_UserScope' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_UserScope ON app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId) INCLUDE(GrantTypeCode,EffectiveStartUtc,EffectiveEndUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DatasetRefresh_Status' AND object_id=OBJECT_ID(N'ops.DatasetRefresh')) CREATE INDEX IX_DatasetRefresh_Status ON ops.DatasetRefresh(DataStatusCode,LastRefreshAtUtc DESC);
GO

/* UX-FRIENDLY SEMANTIC VIEWS. These are internal query surfaces; do not expose
   internal keys in their projection. The API maps public GUIDs to internal keys. */
CREATE OR ALTER VIEW sem.vwPropertyDirectory AS
SELECT p.PublicId PropertyId,p.PropertyCode,p.PropertyName,r.PublicId RegionId,r.RegionCode,r.RegionName,
       m.PublicId MarketId,m.MarketCode,m.MarketName,c.PublicId CampusId,c.CampusCode,c.CampusName,
       p.PropertyTypeCode,p.ArchetypeCode,p.OperatingStageCode,p.PropertyTimeZone,p.TotalBedCapacity,p.TargetRentableBeds
FROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey;
GO
CREATE OR ALTER VIEW sem.vwLatestPropertyOccupancy AS
WITH R AS(SELECT s.*,d.DateValue SnapshotDate,ROW_NUMBER() OVER(PARTITION BY s.PropertyKey ORDER BY d.DateValue DESC) rn
          FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey)
SELECT p.PublicId PropertyId,p.PropertyCode,p.PropertyName,r.PublicId RegionId,r.RegionName,x.SnapshotDate,
       x.TotalBedCapacity,x.RentableBeds,x.OfflineBeds,x.PhysicalOccupiedBeds,x.LeasedBeds,x.AvailableBeds,x.ReadyVacantBeds,
       CAST(100.0*x.PhysicalOccupiedBeds/NULLIF(x.RentableBeds,0) AS DECIMAL(9,2)) PhysicalOccupancyPct,
       CAST(100.0*x.LeasedBeds/NULLIF(x.RentableBeds,0) AS DECIMAL(9,2)) LeasedOccupancyPct
FROM R x JOIN dw.DimProperty p ON p.PropertyKey=x.PropertyKey JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey WHERE x.rn=1;
GO
CREATE OR ALTER VIEW sem.vwLeasingPace AS
SELECT p.PublicId PropertyId,p.PropertyCode,p.PropertyName,t.PublicId AcademicTermId,t.AcademicTermCode,t.AcademicTermName,
       d.DateValue SnapshotDate,s.DaysBeforeTermStart,s.TargetBeds,s.GrossLeasedBeds,s.CancelledBeds,s.NetLeasedBeds,
       s.LeadCount,s.ApplicationCount,s.ExecutedLeaseCount,
       CAST(100.0*s.NetLeasedBeds/NULLIF(s.TargetBeds,0) AS DECIMAL(9,2)) TargetAttainmentPct,
       CAST(100.0*s.NetLeasedBeds/NULLIF(p.TargetRentableBeds,0) AS DECIMAL(9,2)) PreleasingPct
FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey
JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=s.AcademicTermKey JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey;
GO
CREATE OR ALTER VIEW sem.vwFinancialMonthly AS
SELECT p.PublicId PropertyId,p.PropertyCode,p.PropertyName,a.AccountCode,a.AccountName,a.StatementSectionCode,a.AccountCategoryCode,
       a.IsOperatingRevenue,a.IsOperatingExpense,a.IsCapital,d.MonthStartDate,d.CalendarYear,d.MonthNumber,ft.CurrencyId,SUM(ft.Amount) ActualAmount
FROM dw.FactFinancialTransaction ft JOIN dw.DimProperty p ON p.PropertyKey=ft.PropertyKey
JOIN dw.DimAccount a ON a.AccountKey=ft.AccountKey JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey
GROUP BY p.PublicId,p.PropertyCode,p.PropertyName,a.AccountCode,a.AccountName,a.StatementSectionCode,a.AccountCategoryCode,
         a.IsOperatingRevenue,a.IsOperatingExpense,a.IsCapital,d.MonthStartDate,d.CalendarYear,d.MonthNumber,ft.CurrencyId;
GO
CREATE OR ALTER VIEW sem.vwPortfolioPnlMonthly AS
SELECT d.MonthStartDate,ft.CurrencyId,
       SUM(CASE WHEN a.IsOperatingRevenue=1 THEN ft.Amount ELSE 0 END) GrossOperatingRevenue,
       SUM(CASE WHEN a.IsContraRevenue=1 THEN ft.Amount ELSE 0 END) ContraRevenue,
       SUM(CASE WHEN a.IsOperatingRevenue=1 THEN ft.Amount WHEN a.IsContraRevenue=1 THEN -ft.Amount ELSE 0 END) NetOperatingRevenue,
       SUM(CASE WHEN a.IsOperatingExpense=1 THEN ft.Amount ELSE 0 END) OperatingExpenses,
       SUM(CASE WHEN a.IsOperatingRevenue=1 THEN ft.Amount WHEN a.IsContraRevenue=1 THEN -ft.Amount ELSE 0 END)
        -SUM(CASE WHEN a.IsOperatingExpense=1 THEN ft.Amount ELSE 0 END) IllustrativeNOI
FROM dw.FactFinancialTransaction ft JOIN dw.DimAccount a ON a.AccountKey=ft.AccountKey
JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey GROUP BY d.MonthStartDate,ft.CurrencyId;
GO
CREATE OR ALTER VIEW sem.vwOpenWorkOrders AS
SELECT w.PublicId WorkOrderId,w.WorkOrderCode,p.PublicId PropertyId,p.PropertyCode,p.PropertyName,
       w.CategoryCode,w.PriorityCode,w.StatusCode,opened.DateValue OpenedDate,
       DATEDIFF(DAY,opened.DateValue,CAST(SYSUTCDATETIME() AS DATE)) AgeDays,w.EstimatedCost,w.ActualCost,w.Summary
FROM dw.FactWorkOrder w JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey JOIN dw.DimDate opened ON opened.DateKey=w.OpenedDateKey
WHERE w.StatusCode NOT IN(N'COMPLETED',N'CANCELLED');
GO

/* ATOMIC SYNTHETIC SEED. Uses fixed property/academic/business codes and
   deterministic modulo formulas. Re-run skips seed when properties exist. */
BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty)
 BEGIN
  PRINT 'Seeding Campus Insights synthetic demonstration data...';
  INSERT INTO ref.Currency(CurrencyCode,CurrencyName,DecimalPlaces) VALUES('USD',N'US Dollar',2);
  INSERT INTO ref.DataStatus(StatusCode,StatusName,IsUsableForCertifiedMetrics)
  VALUES(N'CURRENT',N'Current',1),(N'STALE',N'Stale',0),(N'PARTIAL',N'Partial',0),(N'UNCERTIFIED',N'Uncertified',0),(N'UNAVAILABLE',N'Unavailable',0);
  INSERT INTO ref.SourceSystem(SourceCode,SourceName,DomainCode,IsSynthetic) VALUES
   (N'SYN-PMS',N'Synthetic Property Management Feed',N'PROPERTY',1),(N'SYN-CRM',N'Synthetic Leasing CRM Feed',N'LEASING',1),
   (N'SYN-LEASE',N'Synthetic Lease Administration Feed',N'LEASING',1),(N'SYN-GL',N'Synthetic General Ledger Feed',N'FINANCE',1),
   (N'SYN-PLAN',N'Synthetic Planning Feed',N'FINANCE',1),(N'SYN-MAINT',N'Synthetic Facilities Feed',N'OPERATIONS',1),
   (N'SYN-MKT',N'Synthetic Marketing Feed',N'MARKETING',1),(N'SYN-PROJECT',N'Synthetic Development Feed',N'DEVELOPMENT',1),
   (N'SYN-PARTNER',N'Synthetic Partnership Feed',N'PARTNERSHIPS',1);
  INSERT INTO stg.IngestionBatch(SourceSystemId,DatasetCode,BatchCode,StartedAtUtc,CompletedAtUtc,StatusCode,RowsReceived,RowsAccepted,RowsRejected,GeneratorVersion)
  SELECT SourceSystemId,DomainCode,N'SYN-SEED-'+SourceCode,'2026-12-01T08:00:00','2026-12-01T08:05:00',N'SUCCEEDED',100,100,0,N'1.1'
  FROM ref.SourceSystem;
  INSERT INTO stg.InboundRecord(IngestionBatchKey,SourceRecordCode,SourceModifiedAtUtc,PayloadJson,ValidationStatusCode)
  SELECT b.IngestionBatchKey,N'SAMPLE-'+b.DatasetCode,'2026-12-01T07:55:00',
         N'{"synthetic":true,"dataset":"'+STRING_ESCAPE(b.DatasetCode,'json')+N'","note":"Campus Insights sample staging payload"}',N'VALIDATED'
  FROM stg.IngestionBatch b;

  /* 2022-01-01 through 2031-12-31 supports pace milestones for 2023 terms. */
  ;WITH N AS(SELECT TOP(3652) ROW_NUMBER() OVER(ORDER BY(SELECT NULL))-1 n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  D AS(SELECT DATEADD(DAY,n,CONVERT(date,'20220101')) DateValue FROM N)
  INSERT INTO dw.DimDate(DateValue,CalendarYear,CalendarQuarter,MonthNumber,MonthName,DayOfMonth,DayOfWeekNumber,DayName,WeekStartDate,MonthStartDate,MonthEndDate,IsWeekend)
  SELECT DateValue,YEAR(DateValue),DATEPART(QUARTER,DateValue),MONTH(DateValue),DATENAME(MONTH,DateValue),DAY(DateValue),
    ((DATEPART(WEEKDAY,DateValue)+@@DATEFIRST-2)%7)+1,DATENAME(WEEKDAY,DateValue),
    DATEADD(DAY,-(((DATEPART(WEEKDAY,DateValue)+@@DATEFIRST-2)%7)),DateValue),
    DATEFROMPARTS(YEAR(DateValue),MONTH(DateValue),1),EOMONTH(DateValue),
    CASE WHEN ((DATEPART(WEEKDAY,DateValue)+@@DATEFIRST-2)%7)+1 IN(6,7) THEN 1 ELSE 0 END FROM D;

  INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder)
  VALUES(N'EAST',N'East',1),(N'CENTRAL',N'Central',2),(N'SOUTH',N'South',3),(N'WEST',N'West',4);
  INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey)
  SELECT v.MarketCode,v.MarketName,r.RegionKey FROM(VALUES
   (N'EASTBRIDGE',N'Eastbridge',N'EAST'),(N'RIVERCITY',N'River City',N'EAST'),
   (N'NORTHVALLEY',N'North Valley',N'CENTRAL'),(N'CEDARRIDGE',N'Cedar Ridge',N'CENTRAL'),
   (N'LAKEVIEW',N'Lakeview',N'CENTRAL'),(N'METROSTATE',N'Metro State / Central City',N'SOUTH'),
   (N'BAYPORT',N'Bayport',N'SOUTH'),(N'GRANDMESA',N'Grand Mesa',N'WEST'),(N'WESTBRIDGE',N'Westbridge',N'WEST')
  )v(MarketCode,MarketName,RegionCode) JOIN dw.DimRegion r ON r.RegionCode=v.RegionCode;
  INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES
   (N'UNI-E01',N'Eastbridge University'),(N'UNI-E02',N'River City Institute'),(N'UNI-C01',N'North Valley University'),
   (N'UNI-C02',N'Redwood College'),(N'UNI-C03',N'Lakeview Polytechnic'),(N'UNI-S01',N'Metro State University'),
   (N'UNI-S02',N'Coastal Polytechnic'),(N'UNI-W01',N'Western Plains University'),(N'UNI-W02',N'Grand Mesa University');
  INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode)
  SELECT v.CampusCode,v.CampusName,u.UniversityKey,m.MarketKey,v.ProfileCode FROM(VALUES
   (N'CAM-E01',N'Eastbridge Main',N'UNI-E01',N'EASTBRIDGE',N'SEMESTER'),(N'CAM-E02',N'River City Institute Main',N'UNI-E02',N'RIVERCITY',N'SEMESTER'),
   (N'CAM-C01',N'North Valley Main',N'UNI-C01',N'NORTHVALLEY',N'SEMESTER'),(N'CAM-C02',N'Redwood College Main',N'UNI-C02',N'CEDARRIDGE',N'SEMESTER'),
   (N'CAM-C03',N'Lakeview Polytechnic Main',N'UNI-C03',N'LAKEVIEW',N'EARLY_MOVE_IN'),(N'CAM-S01',N'Metro State Main',N'UNI-S01',N'METROSTATE',N'SEMESTER'),
   (N'CAM-S02',N'Bayport Campus',N'UNI-S02',N'BAYPORT',N'SEMESTER'),(N'CAM-W01',N'Grand Mesa Main',N'UNI-W01',N'GRANDMESA',N'EARLY_MOVE_IN'),
   (N'CAM-W02',N'Westbridge Campus',N'UNI-W02',N'WESTBRIDGE',N'QUARTER_ROLLING')
  )v(CampusCode,CampusName,UniversityCode,MarketCode,ProfileCode)
  JOIN dw.DimUniversity u ON u.UniversityCode=v.UniversityCode JOIN dw.DimMarket m ON m.MarketCode=v.MarketCode;

  INSERT INTO dw.DimOrganization(OrganizationCode,OrganizationName,OrganizationTypeCode)
  VALUES(N'CI-MGMT',N'Campus Insights Demonstration Management Co.',N'MANAGEMENT'),(N'CI-OPS',N'Campus Insights Demonstration Operations',N'OPERATING');
  INSERT INTO dw.DimLegalEntity(LegalEntityCode,LegalEntityName,EntityTypeCode,CurrencyId)
  SELECT v.Code,v.Name,v.Type,c.CurrencyId FROM(VALUES
   (N'LE-OWNER-A',N'Synthetic Owner A LLC',N'PROPERTY_OWNER'),(N'LE-OWNER-B',N'Synthetic Owner B LLC',N'PROPERTY_OWNER'),
   (N'LE-JV-A',N'Synthetic University JV LLC',N'JOINT_VENTURE'),(N'LE-FUND-A',N'Synthetic Student Housing Fund I LLC',N'FUND_ENTITY'),
   (N'LE-DEV-A',N'Synthetic Development Affiliate LLC',N'DEVELOPMENT'),(N'LE-P3-A',N'Synthetic Campus Partnership LLC',N'P3_ENTITY')
  )v(Code,Name,Type) CROSS JOIN ref.Currency c WHERE c.CurrencyCode='USD';
  INSERT INTO dw.DimOwnershipVehicle(VehicleCode,VehicleName,VehicleTypeCode)
  VALUES(N'OV-SINGLE',N'Single Asset Ownership Vehicles',N'SINGLE_ASSET'),(N'OV-JV',N'Synthetic University JV Portfolio',N'JOINT_VENTURE'),
        (N'OV-FUND',N'Synthetic Fund I',N'FUND'),(N'OV-P3',N'Synthetic P3 Vehicle',N'P3');

  /* The 16 fictional properties total exactly 11,000 beds. */
  INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds,OpenedDate,StabilizedDate)
  SELECT v.Code,v.Name,r.RegionKey,m.MarketKey,c.CampusKey,cur.CurrencyId,v.TypeCode,v.Archetype,v.StageCode,v.TimeZone,v.Beds,v.Beds,v.Opened,v.Stabilized
  FROM(VALUES
   (N'E-001',N'Harborstone Flats',N'EASTBRIDGE',N'CAM-E01',N'MID_RISE',N'MIXED_USE',N'STABILISED',N'Eastern Standard Time',720,CONVERT(date,'20180801'),CONVERT(date,'20200101')),
   (N'E-002',N'Maple Row',N'EASTBRIDGE',N'CAM-E01',N'GARDEN',N'BED_LEASE',N'STABILISED',N'Eastern Standard Time',640,CONVERT(date,'20160801'),CONVERT(date,'20190101')),
   (N'E-003',N'Cedar Commons',N'RIVERCITY',N'CAM-E02',N'UNIVERSITY_ADJACENT',N'MIXED_LEASE',N'STABILISED',N'Eastern Standard Time',580,CONVERT(date,'20190801'),CONVERT(date,'20210101')),
   (N'E-004',N'Foundry Lofts',N'RIVERCITY',N'CAM-E02',N'HIGH_RISE',N'URBAN',N'LEASE_UP',N'Eastern Standard Time',820,CONVERT(date,'20250701'),NULL),
   (N'C-001',N'Juniper Hall',N'NORTHVALLEY',N'CAM-C01',N'ON_CAMPUS',N'P3',N'STABILISED',N'Central Standard Time',510,CONVERT(date,'20170801'),CONVERT(date,'20200101')),
   (N'C-002',N'Northgate Residences',N'NORTHVALLEY',N'CAM-C01',N'GARDEN_MID_RISE',N'MIXED_USE',N'STABILISED',N'Central Standard Time',760,CONVERT(date,'20150801'),CONVERT(date,'20190101')),
   (N'C-003',N'Riverbend Student Village',N'CEDARRIDGE',N'CAM-C02',N'MULTI_BUILDING',N'MAINTENANCE_INTENSIVE',N'STABILISED',N'Central Standard Time',900,CONVERT(date,'20140801'),CONVERT(date,'20180101')),
   (N'C-004',N'Summit Commons',N'LAKEVIEW',N'CAM-C03',N'MID_RISE',N'PHASED_EXPANSION',N'LEASE_UP',N'Central Standard Time',650,CONVERT(date,'20250101'),NULL),
   (N'S-001',N'Parkline at Central',N'METROSTATE',N'CAM-S01',N'URBAN_MID_RISE',N'URBAN',N'STABILISED',N'Eastern Standard Time',480,CONVERT(date,'20170801'),CONVERT(date,'20200101')),
   (N'S-002',N'Pioneer Court',N'METROSTATE',N'CAM-S01',N'GARDEN',N'BED_LEASE',N'STABILISED',N'Eastern Standard Time',690,CONVERT(date,'20160801'),CONVERT(date,'20190101')),
   (N'S-003',N'Lakeside Exchange',N'BAYPORT',N'CAM-S02',N'MIXED_USE',N'SEASONAL_UTILITIES',N'STABILISED',N'Eastern Standard Time',730,CONVERT(date,'20190801'),CONVERT(date,'20210101')),
   (N'S-004',N'Copperfield House',N'BAYPORT',N'CAM-S02',N'MID_RISE',N'RENOVATION',N'RENOVATION',N'Eastern Standard Time',560,CONVERT(date,'20160801'),CONVERT(date,'20190101')),
   (N'W-001',N'Oak Terrace',N'GRANDMESA',N'CAM-W01',N'GARDEN',N'SINGLE_ASSET',N'STABILISED',N'Mountain Standard Time',610,CONVERT(date,'20180801'),CONVERT(date,'20200101')),
   (N'W-002',N'Union Yard',N'WESTBRIDGE',N'CAM-W02',N'MIXED_USE',N'FUND_OWNED',N'STABILISED',N'Mountain Standard Time',850,CONVERT(date,'20190801'),CONVERT(date,'20210101')),
   (N'W-003',N'Southbank Landing',N'GRANDMESA',N'CAM-W01',N'NEW_DEVELOPMENT',N'UNIVERSITY_COORDINATION',N'LEASE_UP',N'Mountain Standard Time',740,CONVERT(date,'20260101'),NULL),
   (N'W-004',N'Westfield Commons',N'GRANDMESA',N'CAM-W01',N'GARDEN_MID_RISE',N'MIXED_USE',N'STABILISED',N'Mountain Standard Time',760,CONVERT(date,'20160801'),CONVERT(date,'20190101'))
  )v(Code,Name,MarketCode,CampusCode,TypeCode,Archetype,StageCode,TimeZone,Beds,Opened,Stabilized)
  JOIN dw.DimMarket m ON m.MarketCode=v.MarketCode JOIN dw.DimRegion r ON r.RegionKey=m.RegionKey
  JOIN dw.DimCampus c ON c.CampusCode=v.CampusCode CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD';

  INSERT INTO dw.BridgePropertyCampus(PropertyKey,CampusKey,RelationshipCode,IsPrimary,EffectiveStartDate)
  SELECT PropertyKey,PrimaryCampusKey,N'SERVES_PRIMARY',1,'2010-01-01' FROM dw.DimProperty;
  INSERT INTO dw.BridgePropertyOwnership(PropertyKey,LegalEntityKey,OwnershipVehicleKey,OwnershipPercent,RelationshipCode,EffectiveStartDate)
  SELECT p.PropertyKey,le.LegalEntityKey,ov.OwnershipVehicleKey,1.0,
    CASE WHEN p.PropertyCode='C-001' THEN N'P3_PARTNERSHIP' WHEN p.PropertyCode IN('C-003','S-003','W-003') THEN N'JOINT_VENTURE'
         WHEN p.PropertyCode='W-002' THEN N'FUND_OWNED' WHEN p.PropertyCode IN('E-002','C-002','S-002','W-004') THEN N'THIRD_PARTY_OWNER' ELSE N'SINGLE_ASSET' END,'2010-01-01'
  FROM dw.DimProperty p JOIN dw.DimLegalEntity le ON le.LegalEntityCode=CASE
    WHEN p.PropertyCode='C-001' THEN N'LE-P3-A' WHEN p.PropertyCode IN('C-003','S-003','W-003') THEN N'LE-JV-A'
    WHEN p.PropertyCode='W-002' THEN N'LE-FUND-A' WHEN p.PropertyCode IN('E-004','C-004','S-004') THEN N'LE-DEV-A'
    WHEN p.PropertyCode IN('E-002','C-002','S-002','W-004') THEN N'LE-OWNER-B' ELSE N'LE-OWNER-A' END
  LEFT JOIN dw.DimOwnershipVehicle ov ON ov.VehicleCode=CASE WHEN p.PropertyCode='C-001' THEN N'OV-P3'
    WHEN p.PropertyCode IN('C-003','S-003','W-003') THEN N'OV-JV' WHEN p.PropertyCode='W-002' THEN N'OV-FUND' ELSE N'OV-SINGLE' END;
  INSERT INTO dw.BridgePropertyManagement(PropertyKey,OrganizationKey,ManagementTypeCode,EffectiveStartDate)
  SELECT p.PropertyKey,o.OrganizationKey,N'MANAGED_BY','2010-01-01' FROM dw.DimProperty p CROSS JOIN dw.DimOrganization o WHERE o.OrganizationCode=N'CI-MGMT';

  /* Academic calendars vary by campus profile; 5 years x 2 terms x 9 campuses. */
  INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate)
  VALUES(N'2023-24',N'Academic Year 2023-24','2023-08-01','2024-07-31'),(N'2024-25',N'Academic Year 2024-25','2024-08-01','2025-07-31'),
        (N'2025-26',N'Academic Year 2025-26','2025-08-01','2026-07-31'),(N'2026-27',N'Academic Year 2026-27','2026-08-01','2027-07-31'),
        (N'2027-28',N'Academic Year 2027-28','2027-08-01','2028-07-31');
  DECLARE @CampusKey BIGINT,@CampusCode NVARCHAR(30),@Profile NVARCHAR(30),@YearStart SMALLINT,@YearCode NVARCHAR(20),
          @Offset INT,@FallStart DATE,@SpringStart DATE,@AYKey BIGINT;
  DECLARE cy CURSOR LOCAL FAST_FORWARD FOR SELECT c.CampusKey,c.CampusCode,c.CalendarProfileCode,y.AcademicYearCode,YEAR(y.StartDate),y.AcademicYearKey
    FROM dw.DimCampus c CROSS JOIN dw.DimAcademicYear y;
  OPEN cy; FETCH NEXT FROM cy INTO @CampusKey,@CampusCode,@Profile,@YearCode,@YearStart,@AYKey;
  WHILE @@FETCH_STATUS=0
  BEGIN
    SET @Offset=ABS(CHECKSUM(@CampusCode))%7;
    SET @FallStart=DATEADD(DAY,@Offset,DATEFROMPARTS(@YearStart,8,CASE WHEN @Profile=N'EARLY_MOVE_IN' THEN 12 ELSE 20 END));
    SET @SpringStart=DATEFROMPARTS(@YearStart+1,CASE WHEN @Profile=N'QUARTER_ROLLING' THEN 1 ELSE 1 END,
      CASE WHEN @Profile=N'QUARTER_ROLLING' THEN 5+(@Offset%4) ELSE 10+(@Offset%5) END);
    INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,MoveInDate,MoveOutDate,PaceAnchorDate)
    VALUES(@YearCode+N'-FALL',N'Fall '+@YearCode,@AYKey,@CampusKey,N'FALL',@FallStart,DATEADD(MONTH,4,@FallStart),DATEADD(DAY,-5,@FallStart),DATEADD(DAY,7,DATEADD(MONTH,4,@FallStart)),@FallStart),
          (@YearCode+N'-SPRING',N'Spring '+@YearCode,@AYKey,@CampusKey,N'SPRING',@SpringStart,DATEADD(MONTH,4,@SpringStart),DATEADD(DAY,-4,@SpringStart),DATEADD(DAY,7,DATEADD(MONTH,4,@SpringStart)),@SpringStart);
    FETCH NEXT FROM cy INTO @CampusKey,@CampusCode,@Profile,@YearCode,@YearStart,@AYKey;
  END; CLOSE cy; DEALLOCATE cy;

  INSERT INTO dw.DimLeadSource(LeadSourceCode,LeadSourceName,ChannelGroupCode)
  VALUES(N'ORGANIC',N'Organic Search',N'DIGITAL'),(N'PAID_SEARCH',N'Paid Search',N'DIGITAL'),(N'UNIVERSITY',N'University Referral',N'PARTNER'),
        (N'REFERRAL',N'Referral',N'REFERRAL'),(N'WALK_IN',N'Walk-in / Event',N'FIELD'),(N'LISTING',N'Listing Marketplace',N'PARTNER');
  INSERT INTO dw.DimLeaseType(LeaseTypeCode,LeaseTypeName,AllocationGrainCode)
  VALUES(N'BED',N'Individual Bed Lease',N'BED'),(N'UNIT',N'Whole Unit Lease',N'UNIT'),(N'FLEX',N'Mixed / Flex Lease',N'BED_EQUIVALENT');
  INSERT INTO dw.DimLeaseStage(StageCode,StageName,StageSequence,IsTerminal)
  VALUES(N'LEAD',N'Lead / Inquiry',1,0),(N'QUALIFIED',N'Qualified Prospect',2,0),(N'TOUR',N'Tour / Engagement',3,0),
        (N'APPLICATION_STARTED',N'Application Started',4,0),(N'APPLICATION_SUBMITTED',N'Application Submitted',5,0),
        (N'APPROVED',N'Application Approved',6,0),(N'LEASE_OFFERED',N'Lease Offered',7,0),(N'EXECUTED',N'Lease Executed',8,1),(N'WITHDRAWN',N'Withdrawn / Lost',9,1);
  INSERT INTO dw.DimAccount(AccountCode,AccountName,StatementSectionCode,AccountCategoryCode,IsOperatingRevenue,IsOperatingExpense,IsContraRevenue,IsCapital,IsControllable,NormalBalanceCode)
  VALUES(N'4000',N'Rental Revenue',N'REVENUE',N'RENT',1,0,0,0,0,N'CREDIT'),(N'4010',N'Other Property Revenue',N'REVENUE',N'OTHER_REVENUE',1,0,0,0,0,N'CREDIT'),
        (N'4090',N'Concessions and Rent Credits',N'REVENUE',N'CONCESSION',0,0,1,0,1,N'DEBIT'),(N'4100',N'Bad Debt Expense',N'EXPENSE',N'BAD_DEBT',0,1,0,0,1,N'DEBIT'),
        (N'5000',N'Payroll and Benefits',N'EXPENSE',N'PAYROLL',0,1,0,0,1,N'DEBIT'),(N'5100',N'Utilities',N'EXPENSE',N'UTILITIES',0,1,0,0,1,N'DEBIT'),
        (N'5200',N'Repairs and Maintenance',N'EXPENSE',N'REPAIRS',0,1,0,0,1,N'DEBIT'),(N'5300',N'Contract Services',N'EXPENSE',N'CONTRACTS',0,1,0,0,1,N'DEBIT'),
        (N'5400',N'Insurance',N'EXPENSE',N'INSURANCE',0,1,0,0,0,N'DEBIT'),(N'5500',N'Property Taxes',N'EXPENSE',N'TAXES',0,1,0,0,0,N'DEBIT'),
        (N'5600',N'Marketing Expense',N'EXPENSE',N'MARKETING',0,1,0,0,1,N'DEBIT'),(N'5700',N'Supplies and Office',N'EXPENSE',N'SUPPLIES',0,1,0,0,1,N'DEBIT'),
        (N'5800',N'Management Fees',N'EXPENSE',N'MANAGEMENT_FEE',0,1,0,0,0,N'DEBIT'),(N'5900',N'Professional Services',N'EXPENSE',N'PROFESSIONAL',0,1,0,0,1,N'DEBIT'),
        (N'6000',N'Grounds and Housekeeping',N'EXPENSE',N'GROUNDS',0,1,0,0,1,N'DEBIT'),(N'7000',N'Capital Improvements',N'CAPITAL',N'CAPEX',0,0,0,1,0,N'DEBIT');
  INSERT INTO dw.DimPlanVersion(PlanVersionCode,PlanVersionName,PlanTypeCode,FiscalYear,VersionNumber,ApprovalStatusCode,CreatedDate,IsCurrent)
  VALUES(N'FY2026-BUDGET-V1',N'FY2026 Approved Budget v1',N'BUDGET',2026,1,N'APPROVED','2025-11-15',0),
        (N'FY2027-BUDGET-V1',N'FY2027 Approved Budget v1',N'BUDGET',2027,1,N'APPROVED','2026-11-15',1),
        (N'FY2026-FORECAST-V1',N'FY2026 Forecast v1',N'FORECAST',2026,1,N'SUPERSEDED','2026-02-15',0),
        (N'FY2026-FORECAST-V2',N'FY2026 Forecast v2',N'FORECAST',2026,2,N'CURRENT','2026-08-15',1),
        (N'FY2027-FORECAST-V1',N'FY2027 Forecast v1',N'FORECAST',2027,1,N'WORKING','2026-12-01',1);
  INSERT INTO dw.DimVendor(VendorCode,VendorName,VendorCategoryCode)
  VALUES(N'VEN-001',N'Atlas Facilities Services',N'MAINTENANCE'),(N'VEN-002',N'BlueSky Mechanical',N'HVAC'),
        (N'VEN-003',N'Pioneer Utilities Group',N'UTILITIES'),(N'VEN-004',N'Campus Clean & Care',N'HOUSEKEEPING'),(N'VEN-005',N'Keystone General Contracting',N'CONSTRUCTION');
  INSERT INTO dw.DimProject(ProjectCode,ProjectName,PropertyKey,ProjectTypeCode,ProjectStatusCode,BaselineStartDate,BaselineEndDate,ApprovedBudget,CurrencyId)
  SELECT v.Code,v.Name,p.PropertyKey,v.TypeCode,v.StatusCode,v.StartDate,v.EndDate,v.Budget,c.CurrencyId FROM(VALUES
   (N'PRJ-C001',N'Juniper Hall P3 Capital Renewal',N'C-001',N'P3_CAPITAL',N'IN_PROGRESS',CONVERT(date,'20260101'),CONVERT(date,'20270831'),2500000),
   (N'PRJ-C004',N'Summit Commons Phase 2',N'C-004',N'DEVELOPMENT',N'AT_RISK',CONVERT(date,'20250101'),CONVERT(date,'20270930'),12500000),
   (N'PRJ-S004',N'Copperfield House Renovation',N'S-004',N'RENOVATION',N'IN_PROGRESS',CONVERT(date,'20260601'),CONVERT(date,'20271231'),4200000),
   (N'PRJ-W003',N'Southbank Landing Lease-up',N'W-003',N'STABILIZATION',N'IN_PROGRESS',CONVERT(date,'20260101'),CONVERT(date,'20280831'),18000000),
   (N'PRJ-E004',N'Foundry Lofts Stabilization',N'E-004',N'STABILIZATION',N'IN_PROGRESS',CONVERT(date,'20250701'),CONVERT(date,'20270831'),1600000)
  )v(Code,Name,PropertyCode,TypeCode,StatusCode,StartDate,EndDate,Budget) JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode
  CROSS JOIN ref.Currency c WHERE c.CurrencyCode='USD';
  INSERT INTO dw.DimScenario(ScenarioCode,ScenarioName,ScenarioTypeCode,Description)
  VALUES(N'BASE',N'Base Case',N'FORECAST',N'Illustrative base assumptions.'),(N'DOWNSIDE',N'Downside Case',N'SENSITIVITY',N'Slower leasing and higher expenses.'),
        (N'UPSIDE',N'Upside Case',N'SENSITIVITY',N'Improved conversion and controlled costs.');

  /* Generate variable building/unit/room/bed inventory. Unit capacities cycle 1-4;
     room and bed counts sum exactly to each property's declared capacity. */
  DECLARE @PKey BIGINT,@PCode NVARCHAR(30),@PName NVARCHAR(160),@PBeds INT,@BCount INT,@BNo INT,@BKey BIGINT,
          @UnitNo INT,@UnitCap INT,@Remaining INT,@UnitKey BIGINT,@RoomNo INT,@RoomKey BIGINT,@BedCode NVARCHAR(40),@FPKey BIGINT;
  DECLARE pc CURSOR LOCAL FAST_FORWARD FOR SELECT PropertyKey,PropertyCode,PropertyName,TotalBedCapacity FROM dw.DimProperty ORDER BY PropertyCode;
  OPEN pc; FETCH NEXT FROM pc INTO @PKey,@PCode,@PName,@PBeds;
  WHILE @@FETCH_STATUS=0
  BEGIN
   SET @BCount=CASE WHEN @PBeds>=800 THEN 3 WHEN @PBeds>=600 THEN 2 ELSE 1 END; SET @BNo=1;
   WHILE @BNo<=@BCount BEGIN
    INSERT INTO dw.DimBuilding(PropertyKey,BuildingCode,BuildingName) VALUES(@PKey,@PCode+N'-B'+CONVERT(nvarchar(3),@BNo),@PName+N' Building '+CONVERT(nvarchar(3),@BNo));
    SET @BNo+=1;
   END;
   INSERT INTO dw.DimFloorPlan(PropertyKey,FloorPlanCode,FloorPlanName,BedroomCount,BathroomCount,BedCapacity)
   VALUES(@PKey,N'FP-1',N'One Bedroom',1,1.0,1),(@PKey,N'FP-2',N'Two Bedroom',2,2.0,2),(@PKey,N'FP-3',N'Three Bedroom',3,2.0,3),(@PKey,N'FP-4',N'Four Bedroom',4,3.0,4);
   SET @UnitNo=0; SET @Remaining=@PBeds;
   WHILE @Remaining>0
   BEGIN
    SET @UnitNo+=1; SET @UnitCap=CASE @UnitNo%4 WHEN 0 THEN 4 WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END;
    IF @UnitCap>@Remaining SET @UnitCap=@Remaining;
    SELECT @BKey=BuildingKey FROM dw.DimBuilding WHERE PropertyKey=@PKey AND BuildingCode=@PCode+N'-B'+CONVERT(nvarchar(3),((@UnitNo-1)%@BCount)+1);
    SELECT @FPKey=FloorPlanKey FROM dw.DimFloorPlan WHERE PropertyKey=@PKey AND BedCapacity=@UnitCap;
    INSERT INTO dw.DimUnit(PropertyKey,BuildingKey,FloorPlanKey,UnitCode,BedCapacity,UnitStatusCode,IsRentable)
    VALUES(@PKey,@BKey,@FPKey,@PCode+N'-U'+RIGHT(N'0000'+CONVERT(nvarchar(4),@UnitNo),4),@UnitCap,N'ACTIVE',1);
    SET @UnitKey=CONVERT(bigint,SCOPE_IDENTITY()); SET @RoomNo=1;
    WHILE @RoomNo<=@UnitCap
    BEGIN
     INSERT INTO dw.DimRoom(UnitKey,RoomCode,RoomTypeCode) VALUES(@UnitKey,N'R'+CONVERT(nvarchar(2),@RoomNo),N'BEDROOM');
     SET @RoomKey=CONVERT(bigint,SCOPE_IDENTITY()); SET @BedCode=@PCode+N'-U'+RIGHT(N'0000'+CONVERT(nvarchar(4),@UnitNo),4)+N'-B'+CONVERT(nvarchar(2),@RoomNo);
     INSERT INTO dw.DimBed(PropertyKey,UnitKey,RoomKey,BedCode,IsRentable,InventoryClassCode) VALUES(@PKey,@UnitKey,@RoomKey,@BedCode,1,N'RENTABLE');
     SET @RoomNo+=1;
    END;
    SET @Remaining-=@UnitCap;
   END;
   FETCH NEXT FROM pc INTO @PKey,@PCode,@PName,@PBeds;
  END; CLOSE pc; DEALLOCATE pc;

  /* 12,000 pseudonymous prospects and 24,000 lead events. No PII is stored. */
  ;WITH N AS(SELECT TOP(12000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) rn FROM dw.DimProperty),
  L AS(SELECT LeadSourceKey,ROW_NUMBER() OVER(ORDER BY LeadSourceKey) rn FROM dw.DimLeadSource)
  INSERT INTO dw.FactProspect(ProspectCode,PropertyKey,LeadSourceKey,FirstInquiryDateKey,ProspectStatusCode,SyntheticCohortCode)
  SELECT N'PR-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),p.PropertyKey,l.LeadSourceKey,d.DateKey,
         CASE WHEN n.n%11=0 THEN N'LOST' WHEN n.n%7=0 THEN N'APPLICATION' WHEN n.n%5=0 THEN N'QUALIFIED' ELSE N'ACTIVE' END,
         N'AY'+CONVERT(nvarchar(4),2024+(n.n%3))
  FROM N n JOIN P p ON p.rn=((n.n-1)%16)+1 JOIN L l ON l.rn=((n.n-1)%6)+1
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,-(n.n%1050),CONVERT(date,'20261201'));

  ;WITH N AS(SELECT TOP(24000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  P AS(SELECT ProspectKey,PropertyKey,FirstInquiryDateKey,ROW_NUMBER() OVER(ORDER BY ProspectKey) rn FROM dw.FactProspect)
  INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode,ResponseMinutes,CampaignCode)
  SELECT p.ProspectKey,p.PropertyKey,p.FirstInquiryDateKey,
    CASE WHEN n.n%4=0 THEN N'WEB_INQUIRY' WHEN n.n%4=1 THEN N'PHONE_INQUIRY' WHEN n.n%4=2 THEN N'FOLLOW_UP' ELSE N'TOUR_BOOKED' END,
    20+(n.n%480),N'CAMP-'+RIGHT(N'00'+CONVERT(nvarchar(2),n.n%12+1),2)
  FROM N n JOIN P p ON p.rn=((n.n-1)%12000)+1;

  /* First-class application header plus five staged events per application. */
  ;WITH P AS(SELECT TOP(6000) ProspectKey,PropertyKey,FirstInquiryDateKey,ROW_NUMBER() OVER(ORDER BY ProspectKey) rn FROM dw.FactProspect WHERE ProspectKey%2=0)
  INSERT INTO dw.FactApplication(ApplicationCode,ProspectKey,PropertyKey,CreatedDateKey,CurrentStageCode,ApplicationStatusCode,DecisionDateKey,IsSynthetic)
  SELECT N'APP-'+RIGHT(N'000000'+CONVERT(nvarchar(6),p.rn),6),p.ProspectKey,p.PropertyKey,p.FirstInquiryDateKey,
         CASE WHEN p.rn%5=0 THEN N'EXECUTED' WHEN p.rn%7=0 THEN N'LEASE_OFFERED' ELSE N'APPLICATION_SUBMITTED' END,
         CASE WHEN p.rn%5=0 THEN N'APPROVED' WHEN p.rn%11=0 THEN N'WITHDRAWN' ELSE N'IN_PROGRESS' END,
         CASE WHEN p.rn%5=0 THEN dd.DateKey ELSE NULL END,1
  FROM P p JOIN dw.DimDate d ON d.DateKey=p.FirstInquiryDateKey
  LEFT JOIN dw.DimDate dd ON dd.DateValue=DATEADD(DAY,14,d.DateValue);

  ;WITH S AS(SELECT LeaseStageKey,StageCode,StageSequence FROM dw.DimLeaseStage WHERE StageCode IN(N'APPLICATION_STARTED',N'APPLICATION_SUBMITTED',N'APPROVED',N'LEASE_OFFERED',N'EXECUTED'))
  INSERT INTO dw.FactApplicationStageEvent(ApplicationKey,ProspectKey,PropertyKey,LeaseStageKey,EventDateKey,EventAtUtc,OutcomeCode)
  SELECT a.ApplicationKey,a.ProspectKey,a.PropertyKey,s.LeaseStageKey,d.DateKey,
         DATEADD(HOUR,s.StageSequence*3,DATEADD(DAY,s.StageSequence*2,base.DateValue)),
         CASE WHEN s.StageCode=N'EXECUTED' AND a.ApplicationKey%5=0 THEN N'EXECUTED' ELSE NULL END
  FROM dw.FactApplication a JOIN dw.DimDate base ON base.DateKey=a.CreatedDateKey CROSS JOIN S s
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,s.StageSequence*2,base.DateValue);

  /* Lease inventory: fourth unit is whole-unit leased (one agreement, multiple bed equivalents);
     other units are bed-leased. Fall 2026-27 plus future Fall 2027-28. */
  CREATE TABLE #LeaseSeed(LeaseBusinessCode NVARCHAR(60),PropertyKey BIGINT,AcademicTermKey BIGINT,LeaseTypeKey BIGINT,
    BedKey BIGINT NULL,UnitKey BIGINT,BedCount SMALLINT,ExecutionDate DATE,StartDate DATE,EndDate DATE,Rent DECIMAL(19,4),
    Concession DECIMAL(19,4),LeaseStatusCode NVARCHAR(30));
  INSERT INTO #LeaseSeed
  SELECT N'L-'+p.PropertyCode+N'-'+t.AcademicTermCode+N'-U'+CONVERT(nvarchar(20),u.UnitKey),p.PropertyKey,t.AcademicTermKey,lt.LeaseTypeKey,
         NULL,u.UnitKey,u.BedCapacity,DATEADD(DAY,-(90+(u.UnitKey%180)),t.StartDate),t.StartDate,t.EndDate,
         CAST((880+(p.PropertyKey%190))*u.BedCapacity AS DECIMAL(19,4)),CAST(CASE WHEN u.UnitKey%6=0 THEN 150*u.BedCapacity ELSE 0 END AS DECIMAL(19,4)),
         CASE WHEN u.UnitKey%37=0 THEN N'CANCELLED' ELSE N'EXECUTED' END
  FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey
  JOIN dw.DimLeaseType lt ON lt.LeaseTypeCode=N'UNIT'
  WHERE t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL') AND u.UnitKey%4=0
    AND ((t.AcademicTermCode=N'2026-27-FALL' AND u.UnitKey%100<91) OR (t.AcademicTermCode=N'2027-28-FALL' AND u.UnitKey%100<35));
  INSERT INTO #LeaseSeed
  SELECT N'L-'+p.PropertyCode+N'-'+t.AcademicTermCode+N'-B'+CONVERT(nvarchar(20),b.BedKey),p.PropertyKey,t.AcademicTermKey,lt.LeaseTypeKey,
         b.BedKey,b.UnitKey,1,DATEADD(DAY,-(90+(b.BedKey%180)),t.StartDate),t.StartDate,t.EndDate,
         CAST(880+(p.PropertyKey%190) AS DECIMAL(19,4)),CAST(CASE WHEN b.BedKey%23=0 THEN 175 ELSE 0 END AS DECIMAL(19,4)),
         CASE WHEN b.BedKey%41=0 THEN N'CANCELLED' ELSE N'EXECUTED' END
  FROM dw.DimBed b JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey
  JOIN dw.DimLeaseType lt ON lt.LeaseTypeCode=N'BED'
  WHERE t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL') AND b.UnitKey%4<>0
    AND ((t.AcademicTermCode=N'2026-27-FALL' AND b.BedKey%100<91) OR (t.AcademicTermCode=N'2027-28-FALL' AND b.BedKey%100<35));
  INSERT INTO dw.FactLeaseAgreement(LeaseBusinessCode,PropertyKey,AcademicTermKey,LeaseTypeKey,ExecutedDateKey,LeaseStartDateKey,LeaseEndDateKey,
    LeaseStatusCode,ContractualMonthlyRent,TotalConcessionAmount,LeaseMonths,IsRenewal,AllocatedBedCount,SourceSystemId)
  SELECT s.LeaseBusinessCode,s.PropertyKey,s.AcademicTermKey,s.LeaseTypeKey,ed.DateKey,sd.DateKey,xd.DateKey,s.LeaseStatusCode,
         s.Rent,s.Concession,10,CASE WHEN ABS(CHECKSUM(s.LeaseBusinessCode))%5=0 THEN 1 ELSE 0 END,s.BedCount,src.SourceSystemId
  FROM #LeaseSeed s JOIN dw.DimDate ed ON ed.DateValue=s.ExecutionDate JOIN dw.DimDate sd ON sd.DateValue=s.StartDate
  JOIN dw.DimDate xd ON xd.DateValue=s.EndDate CROSS JOIN ref.SourceSystem src WHERE src.SourceCode=N'SYN-LEASE';
  INSERT INTO dw.BridgeLeaseSpaceAllocation(LeaseKey,PropertyKey,UnitKey,BedKey,AllocationQuantity,EffectiveStartDate,EffectiveEndDate,AllocationGrainCode)
  SELECT l.LeaseKey,s.PropertyKey,s.UnitKey,s.BedKey,s.BedCount,s.StartDate,s.EndDate,CASE WHEN s.BedKey IS NULL THEN N'UNIT' ELSE N'BED' END
  FROM #LeaseSeed s JOIN dw.FactLeaseAgreement l ON l.LeaseBusinessCode=s.LeaseBusinessCode;
  INSERT INTO dw.FactLeaseEvent(LeaseKey,EventDateKey,EventTypeCode,EventAtUtc,EventReasonCode)
  SELECT l.LeaseKey,l.ExecutedDateKey,N'LEASE_EXECUTED',DATEADD(HOUR,12,d.DateValue),NULL
  FROM dw.FactLeaseAgreement l JOIN dw.DimDate d ON d.DateKey=l.ExecutedDateKey;
  INSERT INTO dw.FactLeaseEvent(LeaseKey,EventDateKey,EventTypeCode,EventAtUtc,EventReasonCode)
  SELECT l.LeaseKey,d2.DateKey,N'LEASE_CANCELLED',DATEADD(HOUR,12,d2.DateValue),N'SYNTHETIC_COHORT_CANCELLATION'
  FROM dw.FactLeaseAgreement l JOIN dw.DimDate d1 ON d1.DateKey=l.ExecutedDateKey
  JOIN dw.DimDate d2 ON d2.DateValue=DATEADD(DAY,20,d1.DateValue) WHERE l.LeaseStatusCode=N'CANCELLED';

  /* Monthly contractual charge schedules stay separate from recognized GL revenue. */
  ;WITH N AS(SELECT TOP(10) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects),
  L AS(SELECT l.LeaseKey,l.ContractualMonthlyRent,l.LeaseMonths,p.CurrencyId,d.DateValue LeaseStartDate
       FROM dw.FactLeaseAgreement l JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
       JOIN dw.DimDate d ON d.DateKey=l.LeaseStartDateKey WHERE l.LeaseStatusCode<>N'CANCELLED')
  INSERT INTO dw.FactLeaseChargeSchedule(LeaseKey,ChargeDateKey,ChargeTypeCode,ChargeAmount,IsConcession,CurrencyId,ChargeDescription)
  SELECT l.LeaseKey,d.DateKey,N'BASE_RENT',l.ContractualMonthlyRent,0,l.CurrencyId,N'Synthetic scheduled contractual rent'
  FROM L l JOIN N n ON n.n<=CASE WHEN l.LeaseMonths<10 THEN l.LeaseMonths ELSE 10 END
  JOIN dw.DimDate d ON d.DateValue=DATEADD(MONTH,n.n-1,l.LeaseStartDate);
  INSERT INTO dw.FactLeaseChargeSchedule(LeaseKey,ChargeDateKey,ChargeTypeCode,ChargeAmount,IsConcession,CurrencyId,ChargeDescription)
  SELECT l.LeaseKey,l.LeaseStartDateKey,N'CONCESSION',l.TotalConcessionAmount,1,p.CurrencyId,N'Synthetic one-time concession for UX/analysis'
  FROM dw.FactLeaseAgreement l JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  WHERE l.LeaseStatusCode<>N'CANCELLED' AND l.TotalConcessionAmount>0;
  DROP TABLE #LeaseSeed;

  /* Matched academic milestone pace curves, all Fall academic years. */
  ;WITH M AS(SELECT v.DaysBeforeTermStart FROM(VALUES(365),(270),(180),(120),(90),(60),(30),(14),(0))v(DaysBeforeTermStart)),
  P AS(SELECT p.PropertyKey,p.TargetRentableBeds,p.PropertyCode,t.AcademicTermKey,t.StartDate FROM dw.DimProperty p
       JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey WHERE t.TermTypeCode=N'FALL'),
  X AS(SELECT p.*,m.DaysBeforeTermStart,CASE WHEN m.DaysBeforeTermStart>=365 THEN 0.05 WHEN m.DaysBeforeTermStart>=270 THEN 0.12
       WHEN m.DaysBeforeTermStart>=180 THEN 0.28 WHEN m.DaysBeforeTermStart>=120 THEN 0.45 WHEN m.DaysBeforeTermStart>=90 THEN 0.58
       WHEN m.DaysBeforeTermStart>=60 THEN 0.72 WHEN m.DaysBeforeTermStart>=30 THEN 0.86 WHEN m.DaysBeforeTermStart>=14 THEN 0.93 ELSE 0.96 END PaceRate,
       DATEADD(DAY,-m.DaysBeforeTermStart,p.StartDate) SnapshotDate FROM P p CROSS JOIN M m)
  INSERT INTO dw.FactLeasingPaceSnapshot(PropertyKey,AcademicTermKey,SnapshotDateKey,DaysBeforeTermStart,TargetBeds,GrossLeasedBeds,CancelledBeds,NetLeasedBeds,LeadCount,ApplicationCount,ExecutedLeaseCount)
  SELECT x.PropertyKey,x.AcademicTermKey,d.DateKey,x.DaysBeforeTermStart,CONVERT(int,ROUND(x.TargetRentableBeds*0.95,0)),
    CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*(0.94+((x.PropertyKey%7)*0.02)),0))+CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*0.02,0)),
    CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*0.02,0)),CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*(0.94+((x.PropertyKey%7)*0.02)),0)),
    CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*2.15,0)),CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*1.25,0)),
    CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*0.90,0))
  FROM X x JOIN dw.DimDate d ON d.DateValue=x.SnapshotDate;

  /* 36 monthly operating snapshots per property, 2024-01 through 2026-12. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2026-12-01')
  INSERT INTO dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey,AcademicTermKey,TotalBedCapacity,RentableBeds,OfflineBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,ReadyVacantBeds)
  SELECT p.PropertyKey,d.DateKey,NULL,p.TotalBedCapacity,p.TargetRentableBeds,
         CASE WHEN p.PropertyKey%9=0 THEN CONVERT(int,p.TotalBedCapacity*0.025) ELSE 0 END,
         CONVERT(int,ROUND(p.TargetRentableBeds*(CASE WHEN MONTH(m.MonthStart) IN(8,9,10) THEN 0.965 ELSE 0.915 END+((p.PropertyKey%5)-2)*0.004),0)),
         CONVERT(int,ROUND(p.TargetRentableBeds*(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN 0.96 ELSE 0.93 END),0)),
         CONVERT(int,ROUND(p.TargetRentableBeds*(1-(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN 0.96 ELSE 0.93 END)),0)),
         CONVERT(int,ROUND(p.TargetRentableBeds*(1-(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN 0.96 ELSE 0.93 END))*0.78,0))
  FROM dw.DimProperty p CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart) OPTION(MAXRECURSION 100);

  INSERT INTO dw.FactRenewalEvent(PropertyKey,AcademicTermKey,EventDateKey,RenewalCohortCode,EligibleBeds,OffersSentBeds,AcceptedBeds,ExecutedRenewalBeds,DeclinedBeds,PendingBeds)
  SELECT p.PropertyKey,t.AcademicTermKey,d.DateKey,N'RENEWAL-2026-FALL',CONVERT(int,p.TargetRentableBeds*0.55),
         CONVERT(int,p.TargetRentableBeds*0.55*0.94),CONVERT(int,p.TargetRentableBeds*0.55*(0.55+((p.PropertyKey%5)*0.025))),
         CONVERT(int,p.TargetRentableBeds*0.55*(0.52+((p.PropertyKey%5)*0.02))),CONVERT(int,p.TargetRentableBeds*0.55*0.18),CONVERT(int,p.TargetRentableBeds*0.55*0.12)
  FROM dw.DimProperty p JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicTermCode=N'2026-27-FALL'
  JOIN dw.DimDate d ON d.DateValue='2026-06-01';

  /* Monthly actual transaction facts, 2024-01 through 2026-11. Amount is positive
     magnitude; account classification drives revenue/expense sign in semantic layer. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2026-11-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,p.PropertyCode,le.LegalEntityKey FROM dw.DimProperty p
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey), A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactFinancialTransaction(TransactionCode,PropertyKey,LegalEntityKey,AccountKey,PostingDateKey,AccountingDateKey,CurrencyId,Amount,Description,SourceSystemId,SourceRecordCode)
  SELECT N'TX-'+p.PropertyCode+N'-'+a.AccountCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart)),
         p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,d.DateKey,cur.CurrencyId,
         CAST(CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 84.0 ELSE 4.2 END
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*CASE WHEN MONTH(m.MonthStart) IN(7,8) THEN 3.0 ELSE 1.4 END
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.5 WHEN N'5000' THEN 22.0 WHEN N'5100' THEN 11.0
               WHEN N'5200' THEN 6.0 WHEN N'5300' THEN 5.5 WHEN N'5400' THEN 4.2 WHEN N'5500' THEN 6.5 WHEN N'5600' THEN 2.2
               WHEN N'5700' THEN 1.1 WHEN N'5800' THEN 3.0 WHEN N'5900' THEN 1.6 WHEN N'6000' THEN 1.8 ELSE 0 END END
              *(1.0+((p.PropertyKey%7)-3)*0.012)*(1.0+((MONTH(m.MonthStart)%4)-1)*0.007) AS DECIMAL(19,4)),
         N'Synthetic monthly '+a.AccountName+N' - '+p.PropertyName,src.SourceSystemId,
         N'SYNGL-'+p.PropertyCode+N'-'+a.AccountCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS JOIN ref.Currency cur CROSS JOIN ref.SourceSystem src WHERE cur.CurrencyCode='USD' AND src.SourceCode=N'SYN-GL' OPTION(MAXRECURSION 100);

  /* Budgets: FY2026 and FY2027 monthly lines. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2026,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-12-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,le.LegalEntityKey FROM dw.DimProperty p
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey),A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactBudgetLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,CurrencyId,BudgetAmount)
  SELECT p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,pv.PlanVersionKey,cur.CurrencyId,
         CAST(CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 85.5 ELSE 4.4 END
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*1.6
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.4 WHEN N'5000' THEN 21.5 WHEN N'5100' THEN 10.0
               WHEN N'5200' THEN 5.4 WHEN N'5300' THEN 5.2 WHEN N'5400' THEN 4.1 WHEN N'5500' THEN 6.3 WHEN N'5600' THEN 2.0
               WHEN N'5700' THEN 1.0 WHEN N'5800' THEN 2.9 WHEN N'5900' THEN 1.5 WHEN N'6000' THEN 1.7 ELSE 0 END END AS DECIMAL(19,4))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  JOIN dw.DimPlanVersion pv ON pv.PlanVersionCode=CASE WHEN YEAR(m.MonthStart)=2026 THEN N'FY2026-BUDGET-V1' ELSE N'FY2027-BUDGET-V1' END
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' OPTION(MAXRECURSION 100);

  /* Forecasts: 2026-12 to 2027-12, Base/Downside/Upside versions. */
  /* Receivable aging and cash application are not recognized revenue. */
  ;WITH P AS(SELECT p.PropertyKey,ROW_NUMBER() OVER(ORDER BY p.PropertyKey) rn FROM dw.DimProperty p),
  B AS(SELECT v.BucketCode,v.Multiplier FROM(VALUES(N'CURRENT',1.00),(N'1_30',0.34),(N'31_60',0.17),(N'61_90',0.08),(N'90_PLUS',0.04))v(BucketCode,Multiplier)),
  D AS(SELECT DateKey FROM dw.DimDate WHERE DateValue='2026-12-01')
  INSERT INTO dw.FactReceivableSnapshot(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode,OpenBalance,PastDueBalance,CurrencyId,IsSynthetic)
  SELECT p.PropertyKey,le.LegalEntityKey,d.DateKey,b.BucketCode,
         CAST((12000+(p.rn%9)*1800)*b.Multiplier AS DECIMAL(19,4)),
         CAST(CASE WHEN b.BucketCode=N'CURRENT' THEN 0 ELSE (12000+(p.rn%9)*1800)*b.Multiplier END AS DECIMAL(19,4)),cur.CurrencyId,1
  FROM P p CROSS JOIN B b CROSS JOIN D d CROSS JOIN ref.Currency cur
  JOIN dw.DimLegalEntity le ON le.LegalEntityCode=CASE WHEN p.rn%4=0 THEN N'LE-OWNER-B' ELSE N'LE-OWNER-A' END
  WHERE cur.CurrencyCode=N'USD';

  ;WITH N AS(SELECT TOP(1200) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) rn FROM dw.DimProperty)
  INSERT INTO dw.FactCashApplication(PropertyKey,LegalEntityKey,ApplicationDateKey,CashReferenceCode,AppliedAmount,CurrencyId,ApplicationTypeCode,IsSynthetic)
  SELECT p.PropertyKey,le.LegalEntityKey,d.DateKey,N'CASH-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),
         CAST(250+(n.n%18)*75 AS DECIMAL(19,4)),cur.CurrencyId,CASE WHEN n.n%6=0 THEN N'REVERSAL' ELSE N'RENT_RECEIPT' END,1
  FROM N n JOIN P p ON p.rn=((n.n-1)%16)+1
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,-(n.n%550),CONVERT(date,'20261201'))
  JOIN dw.DimLegalEntity le ON le.LegalEntityCode=CASE WHEN p.rn%4=0 THEN N'LE-OWNER-B' ELSE N'LE-OWNER-A' END
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode=N'USD';

  ;WITH Months AS(SELECT DATEFROMPARTS(2026,12,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-12-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,le.LegalEntityKey FROM dw.DimProperty p
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey),A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactForecastLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,ScenarioKey,CurrencyId,ForecastAmount)
  SELECT p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,pv.PlanVersionKey,s.ScenarioKey,cur.CurrencyId,
         CAST((CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 84.5 ELSE 4.3 END
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*1.8
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.5 WHEN N'5000' THEN 22.0 WHEN N'5100' THEN 10.7 WHEN N'5200' THEN 5.8
               WHEN N'5300' THEN 5.3 WHEN N'5400' THEN 4.2 WHEN N'5500' THEN 6.4 WHEN N'5600' THEN 2.1 WHEN N'5700' THEN 1.0
               WHEN N'5800' THEN 3.0 WHEN N'5900' THEN 1.6 WHEN N'6000' THEN 1.8 ELSE 0 END END)
             *CASE s.ScenarioCode WHEN N'DOWNSIDE' THEN 1.04 WHEN N'UPSIDE' THEN 0.98 ELSE 1.0 END AS DECIMAL(19,4))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  JOIN dw.DimPlanVersion pv ON pv.PlanVersionCode=N'FY2027-FORECAST-V1' CROSS JOIN dw.DimScenario s CROSS JOIN ref.Currency cur
  WHERE cur.CurrencyCode='USD' OPTION(MAXRECURSION 100);

  /* 2,400 work orders and their lifecycle events */
  ;WITH N AS(SELECT TOP(2400) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) rn FROM dw.DimProperty),V AS(SELECT VendorKey,ROW_NUMBER() OVER(ORDER BY VendorKey) rn FROM dw.DimVendor)
  INSERT INTO dw.FactWorkOrder(WorkOrderCode,PropertyKey,UnitKey,BedKey,VendorKey,OpenedDateKey,CompletedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,ActualCost,Summary)
  SELECT N'WO-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),p.PropertyKey,u.UnitKey,NULL,v.VendorKey,od.DateKey,
    CASE WHEN n.n%5 IN(0,1,2) THEN cd.DateKey ELSE NULL END,
    CASE n.n%6 WHEN 0 THEN N'PLUMBING' WHEN 1 THEN N'HVAC' WHEN 2 THEN N'ELECTRICAL' WHEN 3 THEN N'APPLIANCE' WHEN 4 THEN N'GENERAL' ELSE N'PAINTING' END,
    CASE n.n%4 WHEN 0 THEN N'HIGH' WHEN 1 THEN N'MEDIUM' ELSE N'LOW' END,
    CASE WHEN n.n%5 IN(0,1,2) THEN N'COMPLETED' WHEN n.n%7=0 THEN N'ON_HOLD' ELSE N'OPEN' END,
    CAST(75+(n.n%17)*42 AS DECIMAL(19,4)),CASE WHEN n.n%5 IN(0,1,2) THEN CAST(70+(n.n%19)*39 AS DECIMAL(19,4)) ELSE NULL END,
    CASE n.n%6 WHEN 0 THEN N'Plumbing service request' WHEN 1 THEN N'HVAC inspection / repair' WHEN 2 THEN N'Electrical service request'
     WHEN 3 THEN N'Appliance repair' WHEN 4 THEN N'General maintenance' ELSE N'Interior touch-up' END
  FROM N n JOIN P p ON p.rn=((n.n-1)%16)+1
  CROSS APPLY(SELECT UnitKey FROM (SELECT UnitKey,ROW_NUMBER() OVER(ORDER BY UnitKey) rn FROM dw.DimUnit WHERE PropertyKey=p.PropertyKey) z WHERE z.rn=((n.n*7)%60)+1)u
  JOIN V v ON v.rn=((n.n-1)%5)+1
  JOIN dw.DimDate od ON od.DateValue=DATEADD(DAY,-(n.n%900),CONVERT(date,'20261201'))
  LEFT JOIN dw.DimDate cd ON cd.DateValue=DATEADD(DAY,-(n.n%900)+(n.n%21)+1,CONVERT(date,'20261201'));
  INSERT INTO dw.FactWorkOrderEvent(WorkOrderKey,EventDateKey,EventAtUtc,EventTypeCode,Notes)
  SELECT w.WorkOrderKey,w.OpenedDateKey,DATEADD(HOUR,9,d.DateValue),N'OPENED',N'Synthetic work order created.'
  FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.OpenedDateKey;
  INSERT INTO dw.FactWorkOrderEvent(WorkOrderKey,EventDateKey,EventAtUtc,EventTypeCode,Notes)
  SELECT w.WorkOrderKey,w.CompletedDateKey,DATEADD(HOUR,16,d.DateValue),N'COMPLETED',N'Synthetic work order completed.'
  FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.CompletedDateKey WHERE w.CompletedDateKey IS NOT NULL;

  /* 900 unit turns */
  ;WITH U AS(SELECT TOP(900) UnitKey,PropertyKey,ROW_NUMBER() OVER(ORDER BY UnitKey) rn FROM dw.DimUnit ORDER BY UnitKey)
  INSERT INTO dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,ReadyDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
  SELECT N'TURN-'+RIGHT(N'000000'+CONVERT(nvarchar(6),u.rn),6),u.PropertyKey,u.UnitKey,mo.DateKey,ts.DateKey,
         CASE WHEN u.rn%6 IN(0,1,2,3) THEN rd.DateKey ELSE NULL END,
         CASE WHEN u.rn%6 IN(0,1,2,3) THEN N'READY' ELSE N'IN_PROGRESS' END,
         CAST(300+(u.rn%13)*125 AS DECIMAL(19,4)),DATEADD(DAY,12,mo.DateValue)
  FROM U u JOIN dw.DimDate mo ON mo.DateValue=DATEADD(DAY,-(u.rn%720),CONVERT(date,'20261201'))
  JOIN dw.DimDate ts ON ts.DateValue=DATEADD(DAY,1,mo.DateValue)
  LEFT JOIN dw.DimDate rd ON rd.DateValue=DATEADD(DAY,2+(u.rn%20),mo.DateValue);

  /* Marketing spend, 2025-01 through 2026-11 by property and source. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2025,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2026-11-01'),
  P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) rn FROM dw.DimProperty),L AS(SELECT LeadSourceKey,LeadSourceCode FROM dw.DimLeadSource)
  INSERT INTO dw.FactMarketingSpend(PropertyKey,LeadSourceKey,SpendDateKey,CampaignCode,SpendAmount,CurrencyId)
  SELECT p.PropertyKey,l.LeadSourceKey,d.DateKey,N'CAM-'+l.LeadSourceCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart)),
         CAST(300+(p.PropertyKey%11)*110+(l.LeadSourceKey%5)*75 AS DECIMAL(19,4)),cur.CurrencyId
  FROM P p CROSS JOIN L CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' OPTION(MAXRECURSION 100);

  /* Project milestones, capital spend, and synthetic university partnership obligations. */
  INSERT INTO dw.FactProjectMilestone(ProjectKey,MilestoneCode,MilestoneName,BaselineDate,ForecastDate,ActualDate,MilestoneStatusCode,IsCritical)
  SELECT p.ProjectKey,v.MilestoneCode,v.MilestoneName,v.BaselineDate,DATEADD(DAY,v.DelayDays,v.BaselineDate),
    CASE WHEN v.DelayDays=0 THEN v.BaselineDate ELSE NULL END,
    CASE WHEN v.DelayDays>15 THEN N'AT_RISK' WHEN v.DelayDays=0 THEN N'COMPLETE' ELSE N'IN_PROGRESS' END,v.IsCritical
  FROM dw.DimProject p CROSS APPLY(VALUES
    (N'DESIGN',N'Design complete',DATEADD(DAY,45,ISNULL(p.BaselineStartDate,CONVERT(date,'20260101'))),0,1),
    (N'PERMIT',N'Permits approved',DATEADD(DAY,120,ISNULL(p.BaselineStartDate,CONVERT(date,'20260101'))),12,1),
    (N'SUBSTANTIAL',N'Substantial completion',ISNULL(p.BaselineEndDate,CONVERT(date,'20271231')),25,1),
    (N'LEASEUP',N'Stabilization milestone',DATEADD(DAY,120,ISNULL(p.BaselineEndDate,CONVERT(date,'20271231'))),0,0)
  )v(MilestoneCode,MilestoneName,BaselineDate,DelayDays,IsCritical);
  INSERT INTO dw.FactCapitalProjectCost(ProjectKey,PropertyKey,CostDateKey,CostTypeCode,CostStatusCode,CostAmount,CurrencyId)
  SELECT p.ProjectKey,p.PropertyKey,d.DateKey,CASE WHEN n.n%3=0 THEN N'COMMITMENT' WHEN n.n%3=1 THEN N'ACTUAL' ELSE N'PENDING_CHANGE' END,
         CASE WHEN n.n%3=2 THEN N'PENDING' ELSE N'APPROVED' END,CAST(15000+(n.n%13)*7500 AS DECIMAL(19,4)),cur.CurrencyId
  FROM(SELECT pr.ProjectKey,pr.PropertyKey,ROW_NUMBER() OVER(ORDER BY pr.ProjectKey) n FROM dw.DimProject pr CROSS JOIN(VALUES(1),(2),(3),(4))x(v))p
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,-(p.n*17),CONVERT(date,'20261201')) CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD';
  INSERT INTO dw.FactPartnershipAgreement(AgreementCode,UniversityKey,PropertyKey,AgreementTypeCode,AgreementStatusCode,EffectiveStartDate,IsConfidential)
  SELECT v.Code,u.UniversityKey,p.PropertyKey,v.TypeCode,N'ACTIVE','2020-01-01',1 FROM(VALUES
   (N'P3-JUNIPER',N'UNI-C01',N'C-001',N'P3'),(N'P3-CEDAR',N'UNI-E02',N'E-003',N'JV'),
   (N'P3-SUMMIT',N'UNI-C03',N'C-004',N'DEVELOPMENT_PARTNERSHIP'),(N'P3-SOUTHBANK',N'UNI-W01',N'W-003',N'DEVELOPMENT_PARTNERSHIP')
  )v(Code,UniversityCode,PropertyCode,TypeCode) JOIN dw.DimUniversity u ON u.UniversityCode=v.UniversityCode JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;
  INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
  SELECT PartnershipAgreementKey,AgreementCode+N'-RPT',N'Quarterly operating and financial report','2027-01-31',N'IN_PROGRESS',N'INCOMPLETE',N'UNIVERSITY_PARTNERSHIP' FROM dw.FactPartnershipAgreement;
  INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
  SELECT PartnershipAgreementKey,AgreementCode+N'-CAP',N'Capital milestone evidence package','2027-03-31',N'OPEN',N'NOT_STARTED',N'DEVELOPMENT' FROM dw.FactPartnershipAgreement;

  /* Sixteen fictional employee identities / persona role assignments. The IdP
     issues JWTs; these ExternalSubject values are mapping placeholders only. */
  INSERT INTO app.Role(RoleCode,RoleName,PersonaCode) VALUES
   (N'EXECUTIVE',N'Executive Leadership',N'P01'),(N'COO',N'Portfolio Operations Leader',N'P02'),(N'FINANCE',N'CFO / Controller / FP&A',N'P03'),
   (N'ASSET_MANAGER',N'Asset Manager',N'P04'),(N'REGIONAL_MANAGER',N'Regional Manager',N'P05'),(N'PROPERTY_MANAGER',N'Property Manager',N'P06'),
   (N'LEASING_MANAGER',N'Leasing Operations Manager',N'P07'),(N'ANALYST',N'Leasing / Business Data Analyst',N'P08'),(N'MARKETING',N'Marketing Analyst',N'P09'),
   (N'UNIVERSITY_PARTNERSHIP',N'University Partnership Manager',N'P10'),(N'FACILITIES',N'Facilities / Maintenance Leader',N'P11'),
   (N'PROCUREMENT',N'Procurement / Vendor Management',N'P12'),(N'DEVELOPMENT',N'Development / Capital Projects Leader',N'P13'),
   (N'INVESTOR_REPORTING',N'Investor / Ownership Reporting',N'P14'),(N'DATA_ADMIN',N'IT / Data Administrator',N'P15'),(N'LEGAL_RISK',N'Legal / Risk / Compliance',N'P16');
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'PORTFOLIO.READ',N'Read portfolio analytics',N'View authorized portfolio and property analytics.'),
   (N'FINANCE.READ',N'Read financial analytics',N'View authorized financial measures and detail.'),
   (N'LEASING.READ',N'Read leasing analytics',N'View leasing funnel and pace metrics.'),
   (N'OPERATIONS.READ',N'Read operational analytics',N'View property operations and facilities measures.'),
   (N'ACTIONS.WRITE',N'Manage actions',N'Create and update action records.'),(N'REPORTS.EXPORT',N'Export reports',N'Generate authorized exports.'),
   (N'ADMIN.DATA',N'Administer data operations',N'View data health and quality metadata.'),(N'ADMIN.ACCESS',N'Administer access',N'Manage app access grants.'),
   (N'PARTNER.READ',N'Read partnership reports',N'View permitted partner data.'),(N'INVESTOR.READ',N'Read investor reporting',N'View permitted ownership report packages.');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'EXECUTIVE',N'COO') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'FINANCE' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'REPORTS.EXPORT',N'ACTIONS.WRITE'))
   OR (r.RoleCode IN(N'ASSET_MANAGER',N'REGIONAL_MANAGER') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ANALYST') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'MARKETING' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'UNIVERSITY_PARTNERSHIP' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'PARTNER.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'FACILITIES' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE'))
   OR (r.RoleCode=N'PROCUREMENT' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'OPERATIONS.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'DEVELOPMENT' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'INVESTOR_REPORTING' AND p.PermissionCode IN(N'INVESTOR.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'DATA_ADMIN' AND p.PermissionCode IN(N'ADMIN.DATA',N'ADMIN.ACCESS'))
   OR (r.RoleCode=N'LEGAL_RISK' AND p.PermissionCode IN(N'PARTNER.READ',N'INVESTOR.READ',N'ADMIN.DATA'));
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES
   (N'demo.ceo',N'Demo Executive',N'demo.ceo@campusinsights.local',1),(N'demo.coo',N'Demo COO',N'demo.coo@campusinsights.local',1),
   (N'demo.cfo',N'Demo Finance',N'demo.cfo@campusinsights.local',1),(N'demo.asset.east',N'Demo East Asset Manager',N'demo.asset.east@campusinsights.local',1),
   (N'demo.regional.east',N'Demo East Regional Manager',N'demo.regional.east@campusinsights.local',1),(N'demo.pm.e001',N'Demo Harborstone Property Manager',N'demo.pm.e001@campusinsights.local',1),
   (N'demo.leasing',N'Demo Leasing Manager',N'demo.leasing@campusinsights.local',1),(N'demo.analyst',N'Demo Business Analyst',N'demo.analyst@campusinsights.local',1),
   (N'demo.marketing',N'Demo Marketing Analyst',N'demo.marketing@campusinsights.local',1),(N'demo.partner',N'Demo University Partnership Manager',N'demo.partner@campusinsights.local',1),
   (N'demo.facilities',N'Demo Facilities Leader',N'demo.facilities@campusinsights.local',1),(N'demo.procurement',N'Demo Procurement Manager',N'demo.procurement@campusinsights.local',1),
   (N'demo.development',N'Demo Development Lead',N'demo.development@campusinsights.local',1),(N'demo.investor',N'Demo Investor Reporting User',N'demo.investor@campusinsights.local',1),
   (N'demo.dataadmin',N'Demo Data Administrator',N'demo.dataadmin@campusinsights.local',1),(N'demo.legal',N'Demo Legal and Risk User',N'demo.legal@campusinsights.local',1);
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM(VALUES
   (N'demo.ceo',N'EXECUTIVE'),(N'demo.coo',N'COO'),(N'demo.cfo',N'FINANCE'),(N'demo.asset.east',N'ASSET_MANAGER'),
   (N'demo.regional.east',N'REGIONAL_MANAGER'),(N'demo.pm.e001',N'PROPERTY_MANAGER'),(N'demo.leasing',N'LEASING_MANAGER'),
   (N'demo.analyst',N'ANALYST'),(N'demo.marketing',N'MARKETING'),(N'demo.partner',N'UNIVERSITY_PARTNERSHIP'),
   (N'demo.facilities',N'FACILITIES'),(N'demo.procurement',N'PROCUREMENT'),(N'demo.development',N'DEVELOPMENT'),
   (N'demo.investor',N'INVESTOR_REPORTING'),(N'demo.dataadmin',N'DATA_ADMIN'),(N'demo.legal',N'LEGAL_RISK')
  )x(SubjectCode,RoleCode) JOIN app.AppUser u ON u.ExternalSubject=x.SubjectCode JOIN app.Role r ON r.RoleCode=x.RoleCode;
  /* Generic scope target is a GUID public reference; the API validates its type and existence. */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'ORGANIZATION',o.PublicId,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimOrganization o WHERE u.ExternalSubject IN(N'demo.ceo',N'demo.coo',N'demo.cfo',N'demo.analyst',N'demo.dataadmin') AND o.OrganizationCode=N'CI-MGMT';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROPERTY',p.PublicId,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimProperty p
  WHERE u.ExternalSubject=N'demo.pm.e001' AND p.PropertyCode=N'E-001';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'REGION',r.PublicId,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimRegion r
  WHERE u.ExternalSubject IN(N'demo.regional.east',N'demo.asset.east') AND r.RegionCode=N'EAST';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PARTNERSHIP',a.PublicId,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.FactPartnershipAgreement a WHERE u.ExternalSubject=N'demo.partner';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROJECT',p.PublicId,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimProject p WHERE u.ExternalSubject=N'demo.development';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'ORGANIZATION',o.PublicId,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimOrganization o
  WHERE u.ExternalSubject IN(N'demo.leasing',N'demo.marketing',N'demo.procurement') AND o.OrganizationCode=N'CI-MGMT';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROPERTY',p.PublicId,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimProperty p
  WHERE u.ExternalSubject=N'demo.facilities' AND p.PropertyCode IN(N'E-003',N'C-003',N'S-003',N'S-004');
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'OWNERSHIP_VEHICLE',v.PublicId,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimOwnershipVehicle v
  WHERE u.ExternalSubject=N'demo.investor' AND v.VehicleCode=N'OV-FUND';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,TargetPublicId,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PARTNERSHIP',a.PublicId,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.FactPartnershipAgreement a WHERE u.ExternalSubject=N'demo.legal';

  /* User preferences and layouts make the PWA shell useful on first login. */
  INSERT INTO app.UserPreference(AppUserKey,PreferenceCode,PreferenceJson)
  SELECT AppUserKey,N'HOME_CONTEXT',N'{"defaultAcademicYearCode":"2026-27","defaultTermType":"FALL","density":"comfortable"}'
  FROM app.AppUser WHERE ExternalSubject IN(N'demo.analyst',N'demo.regional.east',N'demo.pm.e001',N'demo.cfo');
  INSERT INTO app.DashboardLayout(AppUserKey,PersonaCode,LayoutCode,LayoutJson,IsDefault)
  SELECT AppUserKey,N'ANALYST',N'DEFAULT',N'{"columns":12,"widgets":["leasingPace","funnel","propertyRanking","exceptions"]}',1
  FROM app.AppUser WHERE ExternalSubject=N'demo.analyst';
  INSERT INTO app.DashboardLayout(AppUserKey,PersonaCode,LayoutCode,LayoutJson,IsDefault)
  SELECT AppUserKey,N'PROPERTY_MANAGER',N'DEFAULT',N'{"columns":4,"widgets":["occupancy","availableBeds","turnReadiness","actions"]}',1
  FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001';

  /* Six exception cards to make the UX useful at first load. */
  INSERT INTO app.Exception(ExceptionCode,ExceptionTypeCode,SeverityCode,StatusCode,PropertyKey,MetricCode,Title,Description,EstimatedExposure,CurrencyId,DetectedAtUtc,IsSynthetic)
  SELECT v.Code,v.TypeCode,v.Severity,N'OPEN',p.PropertyKey,v.MetricCode,v.Title,v.Description,v.Exposure,c.CurrencyId,'2026-12-01',1
  FROM(VALUES
   (N'EXC-001',N'LEASING_PACE',N'HIGH',N'LEA-010',N'Leasing pace below target',N'Leasing conversion and pace are below the fictional target.',85000.0,N'W-004'),
   (N'EXC-002',N'FINANCIAL_VARIANCE',N'HIGH',N'FIN-003',N'NOI under pressure despite occupancy',N'Utilities and repair expenses are above the synthetic budget.',125000.0,N'W-002'),
   (N'EXC-003',N'RENEWAL',N'MEDIUM',N'REN-005',N'Renewal conversion deterioration',N'Renewal cohort conversion is below the synthetic peer range.',45000.0,N'S-002'),
   (N'EXC-004',N'UNIT_TURN',N'HIGH',N'MNT-006',N'Turn readiness risk',N'Open work orders may delay upcoming inventory readiness.',32000.0,N'C-003'),
   (N'EXC-005',N'UTILITY_ANOMALY',N'MEDIUM',N'EXP-006',N'Utility cost anomaly',N'Utility costs are above the synthetic seasonal profile.',28000.0,N'S-003'),
   (N'EXC-006',N'DATA_QUALITY',N'HIGH',N'DAT-002',N'Partial source feed',N'Synthetic scenario for partial inventory feed refresh.',NULL,N'E-003')
  )v(Code,TypeCode,Severity,MetricCode,Title,Description,Exposure,PropertyCode)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode CROSS JOIN ref.Currency c WHERE c.CurrencyCode='USD';
  INSERT INTO app.AppNotification(AppUserKey,NotificationTypeCode,Title,Summary,TargetRoute,RelatedEntityPublicId)
  SELECT u.AppUserKey,N'EXCEPTION',N'New property performance exception',e.Title,N'/exceptions/'+CONVERT(nvarchar(36),e.PublicId),e.PublicId
  FROM app.AppUser u CROSS JOIN app.Exception e WHERE u.ExternalSubject=N'demo.analyst' AND e.ExceptionCode IN(N'EXC-001',N'EXC-002');

  INSERT INTO app.AppNotification(AppUserKey,NotificationTypeCode,Title,Summary,TargetRoute,RelatedEntityPublicId)
  SELECT u.AppUserKey,N'EXCEPTION',N'New property performance exception',e.Title,N'/exceptions/'+CONVERT(nvarchar(36),e.PublicId),e.PublicId
  FROM app.AppUser u CROSS JOIN app.Exception e WHERE u.ExternalSubject=N'demo.analyst' AND e.ExceptionCode IN(N'EXC-001',N'EXC-002');

  INSERT INTO app.ActionItem(ActionCode,ExceptionKey,PropertyKey,CreatedByUserKey,Title,Description,PriorityCode,StatusCode,DueDate)
  SELECT N'ACT-'+e.ExceptionCode,e.ExceptionKey,e.PropertyKey,u.AppUserKey,N'Investigate: '+e.Title,
    N'Review synthetic evidence, identify underlying drivers and record the outcome.',CASE WHEN e.SeverityCode=N'HIGH' THEN N'HIGH' ELSE N'MEDIUM' END,
    N'OPEN',DATEADD(DAY,7,CONVERT(date,'20261201')) FROM app.Exception e CROSS JOIN app.AppUser u
  WHERE u.ExternalSubject=N'demo.analyst' AND e.ExceptionCode IN(N'EXC-001',N'EXC-002',N'EXC-003',N'EXC-004');
  INSERT INTO app.ActionComment(ActionItemKey,AppUserKey,CommentText)
  SELECT TOP(2) a.ActionItemKey,u.AppUserKey,N'Synthetic seed comment: confirm owner, review evidence and update status after investigation.'
  FROM app.ActionItem a CROSS JOIN app.AppUser u WHERE u.ExternalSubject=N'demo.analyst' ORDER BY a.ActionItemKey;

  /* Data refresh and quality metadata. */
  INSERT INTO ops.PipelineRun(PipelineCode,StartedAtUtc,CompletedAtUtc,StatusCode,RowsRead,RowsWritten,RowsRejected)
  VALUES(N'SYNTHETIC-INITIAL-SEED','2026-12-01T08:00:00','2026-12-01T08:05:00',N'SUCCEEDED',50000,50000,0);
  INSERT INTO ops.DatasetRefresh(DatasetCode,SourceSystemId,PipelineRunKey,LastRefreshAtUtc,NextExpectedAtUtc,DataStatusCode,RowsLoaded,DataVersion)
  SELECT v.DatasetCode,s.SourceSystemId,r.PipelineRunKey,'2026-12-01T08:05:00','2026-12-02T08:00:00',N'CURRENT',v.RowsLoaded,N'SYN-1.0'
  FROM(VALUES(N'PROPERTY_MASTER',N'SYN-PMS',16),(N'INVENTORY',N'SYN-PMS',11000),(N'LEASING',N'SYN-LEASE',8000),
              (N'LEASING_FUNNEL',N'SYN-CRM',44000),(N'FINANCIAL_ACTUALS',N'SYN-GL',10000),(N'BUDGET_FORECAST',N'SYN-PLAN',15000),
              (N'FACILITIES',N'SYN-MAINT',2400),(N'PARTNERSHIPS',N'SYN-PARTNER',4))v(DatasetCode,SourceCode,RowsLoaded)
  JOIN ref.SourceSystem s ON s.SourceCode=v.SourceCode CROSS JOIN(SELECT TOP(1) PipelineRunKey FROM ops.PipelineRun ORDER BY PipelineRunKey DESC)r;
  INSERT INTO ops.DataQualityRule(RuleCode,DatasetCode,RuleName,SeverityCode,RuleDescription) VALUES
   (N'DQ-PROP-001',N'PROPERTY_MASTER',N'Property bed total equals 11,000',N'CRITICAL',N'Synthetic capacity must reconcile to 11,000.'),
   (N'DQ-INV-001',N'INVENTORY',N'Bed rows match declared property capacity',N'CRITICAL',N'Generated bed rows reconcile to property capacity.'),
   (N'DQ-LEASE-001',N'LEASING',N'Lease allocations valid',N'CRITICAL',N'Allocation quantities are positive and have a bed or unit reference.'),
   (N'DQ-FIN-001',N'FINANCIAL_ACTUALS',N'All transactions have account mapping',N'HIGH',N'Every transaction references a known account.'),
   (N'DQ-KPI-001',N'ANALYTICS',N'No divide-by-zero metrics',N'HIGH',N'Zero denominators produce null / not applicable.');
  INSERT INTO ops.DataQualityResult(DataQualityRuleKey,PipelineRunKey,EvaluatedAtUtc,StatusCode,FailedRecordCount,ResultSummary)
  SELECT r.DataQualityRuleKey,pr.PipelineRunKey,'2026-12-01T08:06:00',N'PASS',0,N'Synthetic baseline validation passed.'
  FROM ops.DataQualityRule r CROSS JOIN (SELECT TOP(1) PipelineRunKey FROM ops.PipelineRun ORDER BY PipelineRunKey DESC) pr;
  INSERT INTO ops.MetricDefinition(MetricCode,MetricName,DomainCode,DefinitionText,FormulaText,UnitCode,AggregationRule,OwnerRoleCode,CertificationStatusCode,DefinitionVersion)
  VALUES(N'OCC-001',N'Rentable Beds',N'OCCUPANCY',N'Count rentable beds on selected effective date.',N'COUNT(DISTINCT rentable bed)',N'BEDS',N'SUM_COUNTS',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-002',N'Physical Occupancy',N'OCCUPANCY',N'Occupied rentable beds divided by rentable beds.',N'PhysicalOccupiedBeds / RentableBeds',N'PERCENT',N'RATIO_OF_SUMS',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-003',N'Leased Occupancy',N'OCCUPANCY',N'Leased beds for a term divided by rentable beds.',N'LeasedBeds / RentableBeds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-010',N'Leasing Pace',N'LEASING',N'Net leased beds against target at matched term-start offset.',N'NetLeasedBeds / TargetBeds',N'PERCENT',N'RECOMPUTE_RATIO',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-005',N'Renewal Conversion',N'RENEWALS',N'Executed renewal beds over eligible cohort beds.',N'ExecutedRenewalBeds / EligibleBeds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-001',N'Operating Revenue',N'FINANCE',N'Mapped operating revenue less contra-revenue.',N'SUM(revenue)-SUM(concessions)',N'USD',N'SUM_NET_OF_CONTRA',N'FINANCE',N'ILLUSTRATIVE',N'1.0'),
        (N'FIN-002',N'Operating Expenses',N'FINANCE',N'Sum mapped operating expense actuals.',N'SUM(Amount WHERE IsOperatingExpense=1)',N'USD',N'SUM',N'FINANCE',N'ILLUSTRATIVE',N'1.0'),
        (N'FIN-003',N'Net Operating Income',N'FINANCE',N'Illustrative revenue less mapped operating expenses.',N'OperatingRevenue-OperatingExpenses',N'USD',N'RECOMPUTE',N'FINANCE',N'ILLUSTRATIVE',N'1.0'),
        (N'MNT-006',N'Turn Cycle Time',N'FACILITIES',N'Days between turn start and ready date.',N'DATEDIFF(DAY,TurnStart,ReadyDate)',N'DAYS',N'MEDIAN_AND_PERCENTILES',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'DEV-001',N'Project Cost Variance',N'DEVELOPMENT',N'Forecast cost at completion less approved baseline.',N'ForecastAtCompletion-ApprovedBudget',N'USD',N'SUM_BY_PROJECT',N'DEVELOPMENT',N'ILLUSTRATIVE',N'1.0');
  INSERT INTO app.SavedView(AppUserKey,ViewCode,ViewName,ModuleCode,FilterJson,IsShared)
  SELECT AppUserKey,N'LEASING-EAST-PACE',N'East Region Leasing Pace',N'LEASING',N'{"regionCode":"EAST","academicYearCode":"2026-27","termType":"FALL"}',1
  FROM app.AppUser WHERE ExternalSubject=N'demo.analyst';
  INSERT INTO app.SavedView(AppUserKey,ViewCode,ViewName,ModuleCode,FilterJson,IsShared)
  SELECT AppUserKey,N'FINANCE-NOI-WATCH',N'NOI Watchlist',N'FINANCE',N'{"metric":"FIN-003","severity":["HIGH","MEDIUM"]}',0
  FROM app.AppUser WHERE ExternalSubject=N'demo.cfo';
  PRINT 'Campus Insights synthetic data seed completed.';
 END
 ELSE PRINT 'Seed skipped: dw.DimProperty already contains rows. Use a fresh database for a clean seed.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights provisioning / seed failed: %s',16,1,@Err);
END CATCH;
GO

/* POST-PROVISIONING SMOKE TESTS AND UX SAMPLE QUERIES */
SELECT N'PropertyCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,16) ExpectedValue,CASE WHEN COUNT_BIG(*)=16 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimProperty;
SELECT N'BedCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,11000) ExpectedValue,CASE WHEN COUNT_BIG(*)=11000 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimBed;
SELECT N'CampusCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,9) ExpectedValue,CASE WHEN COUNT_BIG(*)=9 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimCampus;
SELECT r.RegionCode,r.RegionName,SUM(p.TotalBedCapacity) BedCapacity FROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey GROUP BY r.RegionCode,r.RegionName ORDER BY r.RegionCode;
SELECT p.PropertyCode,p.PropertyName,p.TotalBedCapacity,COUNT_BIG(b.BedKey) GeneratedBedRows,
 CASE WHEN p.TotalBedCapacity=COUNT_BIG(b.BedKey) THEN N'PASS' ELSE N'FAIL' END Reconciliation
FROM dw.DimProperty p LEFT JOIN dw.DimBed b ON b.PropertyKey=p.PropertyKey GROUP BY p.PropertyCode,p.PropertyName,p.TotalBedCapacity ORDER BY p.PropertyCode;
SELECT N'AcademicTerms' CheckName,COUNT_BIG(*) ActualValue FROM dw.DimAcademicTerm;
SELECT N'Prospects' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactProspect;
SELECT N'Applications' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactApplication;
SELECT N'ApplicationStageEvents' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactApplicationStageEvent;
SELECT N'LeaseChargeSchedule' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeaseChargeSchedule;
SELECT N'ReceivableSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactReceivableSnapshot;
SELECT N'CashApplications' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactCashApplication;
SELECT N'DashboardLayouts' CheckName,COUNT_BIG(*) ActualValue FROM app.DashboardLayout;
SELECT N'Notifications' CheckName,COUNT_BIG(*) ActualValue FROM app.AppNotification;
SELECT N'LeaseAgreements' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeaseAgreement;
SELECT N'LeasingPaceSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeasingPaceSnapshot;
SELECT N'OperatingSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactPropertyOperatingSnapshot;
SELECT N'FinancialTransactions' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactFinancialTransaction;
SELECT N'WorkOrders' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactWorkOrder;
SELECT N'DemoUsers' CheckName,COUNT_BIG(*) ActualValue FROM app.AppUser;

/* Any row returned by either query is a PK/FK convention violation. */
SELECT sch.name SchemaName,t.name TableName,c.name ForeignKeyColumn,ty.name SqlType
FROM sys.foreign_key_columns fkc JOIN sys.tables t ON t.object_id=fkc.parent_object_id
JOIN sys.schemas sch ON sch.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=fkc.parent_column_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE ty.name<>N'bigint';
SELECT sch.name SchemaName,t.name TableName,c.name PrimaryKeyColumn,ty.name SqlType
FROM sys.key_constraints kc JOIN sys.tables t ON t.object_id=kc.parent_object_id AND kc.type='PK'
JOIN sys.schemas sch ON sch.schema_id=t.schema_id JOIN sys.index_columns ic ON ic.object_id=t.object_id AND ic.index_id=kc.unique_index_id AND ic.key_ordinal>0
JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id
WHERE ty.name<>N'bigint';

/* User-visible property, occupancy and leasing views project GUIDs, never BIGINT keys. */
SELECT TOP(16) * FROM sem.vwPropertyDirectory ORDER BY PropertyCode;
SELECT TOP(16) * FROM sem.vwLatestPropertyOccupancy ORDER BY PropertyCode;
SELECT TOP(60) * FROM sem.vwLeasingPace WHERE AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL') ORDER BY PropertyCode,DaysBeforeTermStart DESC;
SELECT TOP(12) * FROM sem.vwPortfolioPnlMonthly ORDER BY MonthStartDate DESC;
SELECT TOP(50) * FROM sem.vwOpenWorkOrders ORDER BY AgeDays DESC;
PRINT 'Campus Insights provisioning script finished. All rows are synthetic. Review validation results above.';
GO
