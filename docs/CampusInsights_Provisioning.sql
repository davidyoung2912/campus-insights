/*
Campus Insights - SQL Server Schema Provisioning (DDL Only)
Document CAI-DATA-DDL-001 | Version 1.1 | Database: CampusInsights
Target: SQL Server 2019+; statically reviewed, run against your local instance before use

This script provisions the local/demo schemas, tables, constraints, indexes and semantic views only.
It does not load the synthetic portfolio; run CampusInsights_Synthetic_Seed.sql after this script. It does not connect to or use any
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
A clean database is recommended for the first run. Use versioned migrations for future schema changes.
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


PRINT 'Campus Insights schema provisioning complete. Run CampusInsights_Synthetic_Seed.sql next.';
GO
