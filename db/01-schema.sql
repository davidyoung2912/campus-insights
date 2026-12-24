/*
Campus Insights - schema (db/01-schema.sql)
Database: CampusInsights on SQL Server 2022 (compatibility level 160). The database must already exist and be empty or have been reset with
db/00-drop-all.sql; this script never creates or drops the database. It is re-runnable: a table, index or view that exists is left alone.
A schema change after this baseline is a new numbered script, not an edit here (see docs/adr/010-database-changes.md).

Creates the schemas ref, stg, dw, sem, app, ops, audit and mycroft (Mycroft, docs/mycroft-plan.md; the simulated capture schema cdcsim is created by db/mycroft-capture-sim.sql), their tables, constraints, indexes and the sem views. It loads no data: run
db/seed/01-synthetic-seed.sql next, then db/02-verify.sql. All data in this product is fictional.

NON-NEGOTIABLE ID CONTRACT (docs/adr/002-bigint-internal-guid-public.md)
- Every relational PK and FK column is BIGINT.
- API-addressable entities have a separate UNIQUEIDENTIFIER PublicId (NEWID(), not sequential, because clients see it).
- Internal BIGINT keys never appear in routes, JSON, exports, browser state, logs visible to users or AI tools. The API resolves PublicId
  to BIGINT only inside the trusted data-access layer, after authorization. A GUID is never authorization.
`npm run db:check` verifies these rules against this file.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
/* Safety guard: run this script inside the CampusInsights database. In the wrong database it prints an error and skips everything after it
   (SET NOEXEC ON stays on until the last line of the script turns it off). */
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS; a hosted database is marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF SCHEMA_ID(N'ref') IS NULL EXEC(N'CREATE SCHEMA ref AUTHORIZATION dbo');
IF SCHEMA_ID(N'dw') IS NULL EXEC(N'CREATE SCHEMA dw AUTHORIZATION dbo');
IF SCHEMA_ID(N'sem') IS NULL EXEC(N'CREATE SCHEMA sem AUTHORIZATION dbo');
IF SCHEMA_ID(N'app') IS NULL EXEC(N'CREATE SCHEMA app AUTHORIZATION dbo');
IF SCHEMA_ID(N'ops') IS NULL EXEC(N'CREATE SCHEMA ops AUTHORIZATION dbo');
IF SCHEMA_ID(N'audit') IS NULL EXEC(N'CREATE SCHEMA audit AUTHORIZATION dbo');
IF SCHEMA_ID(N'stg') IS NULL EXEC(N'CREATE SCHEMA stg AUTHORIZATION dbo');
IF SCHEMA_ID(N'mycroft') IS NULL EXEC(N'CREATE SCHEMA mycroft AUTHORIZATION dbo');
IF SCHEMA_ID(N'comm') IS NULL EXEC(N'CREATE SCHEMA comm AUTHORIZATION dbo');
GO

/* REFERENCE TABLES */
IF OBJECT_ID(N'ref.Currency',N'U') IS NULL CREATE TABLE ref.Currency(
 CurrencyId BIGINT IDENTITY PRIMARY KEY, CurrencyCode CHAR(3) NOT NULL, CurrencyName NVARCHAR(80) NOT NULL, DecimalPlaces TINYINT NOT NULL DEFAULT(2), IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_ref_Currency_Code UNIQUE(CurrencyCode));
GO
IF OBJECT_ID(N'ref.SourceSystem',N'U') IS NULL CREATE TABLE ref.SourceSystem(
 SourceSystemId BIGINT IDENTITY PRIMARY KEY, SourceCode NVARCHAR(40) NOT NULL, SourceName NVARCHAR(120) NOT NULL, DomainCode NVARCHAR(40) NOT NULL,
 IsSynthetic BIT NOT NULL DEFAULT(1), IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_ref_SourceSystem_Code UNIQUE(SourceCode));
GO
IF OBJECT_ID(N'ref.DataStatus',N'U') IS NULL CREATE TABLE ref.DataStatus(
 DataStatusId BIGINT IDENTITY PRIMARY KEY, StatusCode NVARCHAR(30) NOT NULL, StatusName NVARCHAR(80) NOT NULL, IsUsableForCertifiedMetrics BIT NOT NULL,
 CONSTRAINT UQ_ref_DataStatus_Code UNIQUE(StatusCode));
GO

/* RAW / STAGING INGESTION TABLES */
IF OBJECT_ID(N'stg.IngestionBatch',N'U') IS NULL CREATE TABLE stg.IngestionBatch(
 IngestionBatchKey BIGINT IDENTITY PRIMARY KEY, SourceSystemId BIGINT NOT NULL, DatasetCode NVARCHAR(80) NOT NULL, BatchCode NVARCHAR(80) NOT NULL,
 StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(30) NOT NULL,
 RowsReceived BIGINT NOT NULL DEFAULT(0), RowsAccepted BIGINT NOT NULL DEFAULT(0), RowsRejected BIGINT NOT NULL DEFAULT(0),
 WatermarkFromUtc DATETIME2(3) NULL, WatermarkToUtc DATETIME2(3) NULL, GeneratorVersion NVARCHAR(30) NULL,
 CONSTRAINT UQ_StgBatch_Code UNIQUE(BatchCode),
 CONSTRAINT FK_StgBatch_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId));
GO
IF OBJECT_ID(N'stg.InboundRecord',N'U') IS NULL CREATE TABLE stg.InboundRecord(
 InboundRecordKey BIGINT IDENTITY PRIMARY KEY, IngestionBatchKey BIGINT NOT NULL, SourceRecordCode NVARCHAR(120) NOT NULL, SourceModifiedAtUtc DATETIME2(3) NULL,
 ReceivedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), PayloadJson NVARCHAR(MAX) NOT NULL,
 PayloadHash VARBINARY(32) NULL, ValidationStatusCode NVARCHAR(30) NOT NULL DEFAULT N'PENDING', ErrorSummary NVARCHAR(1000) NULL,
 CONSTRAINT UQ_StgInbound_SourceRecord UNIQUE(IngestionBatchKey,SourceRecordCode),
 CONSTRAINT FK_StgInbound_Batch FOREIGN KEY(IngestionBatchKey) REFERENCES stg.IngestionBatch(IngestionBatchKey),
 CONSTRAINT CK_StgInbound_Json CHECK(ISJSON(PayloadJson)=1));
GO
IF OBJECT_ID(N'stg.RejectRecord',N'U') IS NULL CREATE TABLE stg.RejectRecord(
 RejectRecordKey BIGINT IDENTITY PRIMARY KEY, InboundRecordKey BIGINT NOT NULL, RejectedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 RuleCode NVARCHAR(60) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL, ErrorMessage NVARCHAR(1000) NOT NULL,
 CONSTRAINT FK_StgReject_Inbound FOREIGN KEY(InboundRecordKey) REFERENCES stg.InboundRecord(InboundRecordKey));
GO


/* CONFORMED DIMENSIONS - all PK and FK columns are BIGINT */
/* DateKey is a smart key: the date as YYYYMMDD (for example 20261201), still BIGINT, so a fact can be range-filtered by date without joining DimDate. */
IF OBJECT_ID(N'dw.DimDate',N'U') IS NULL CREATE TABLE dw.DimDate(
 DateKey BIGINT NOT NULL PRIMARY KEY, DateValue DATE NOT NULL,
 CalendarYear SMALLINT NOT NULL, CalendarQuarter TINYINT NOT NULL, MonthNumber TINYINT NOT NULL, MonthName NVARCHAR(20) NOT NULL,
 DayOfMonth TINYINT NOT NULL, DayOfWeekNumber TINYINT NOT NULL, DayName NVARCHAR(20) NOT NULL,
 WeekStartDate DATE NOT NULL, MonthStartDate DATE NOT NULL, MonthEndDate DATE NOT NULL, IsWeekend BIT NOT NULL,
 CONSTRAINT UQ_DimDate_Date UNIQUE(DateValue),
 CONSTRAINT CK_DimDate_Key CHECK(DateKey=YEAR(DateValue)*10000+MONTH(DateValue)*100+DAY(DateValue)));
GO
IF OBJECT_ID(N'dw.DimRegion',N'U') IS NULL CREATE TABLE dw.DimRegion(
 RegionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RegionCode NVARCHAR(20) NOT NULL,
 RegionName NVARCHAR(80) NOT NULL, SortOrder SMALLINT NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimRegion_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimRegion_Code UNIQUE(RegionCode));
GO
IF OBJECT_ID(N'dw.DimMarket',N'U') IS NULL CREATE TABLE dw.DimMarket(
 MarketKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), MarketCode NVARCHAR(30) NOT NULL,
 MarketName NVARCHAR(120) NOT NULL, RegionKey BIGINT NOT NULL, MarketTypeCode NVARCHAR(30) NOT NULL DEFAULT N'UNIVERSITY',
 CONSTRAINT UQ_DimMarket_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimMarket_Code UNIQUE(MarketCode),
 CONSTRAINT FK_DimMarket_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey));
GO
IF OBJECT_ID(N'dw.DimUniversity',N'U') IS NULL CREATE TABLE dw.DimUniversity(
 UniversityKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), UniversityCode NVARCHAR(30) NOT NULL, UniversityName NVARCHAR(160) NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimUniversity_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_DimUniversity_Code UNIQUE(UniversityCode));
GO
IF OBJECT_ID(N'dw.DimCampus',N'U') IS NULL CREATE TABLE dw.DimCampus(
 CampusKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CampusCode NVARCHAR(30) NOT NULL,
 CampusName NVARCHAR(160) NOT NULL, UniversityKey BIGINT NOT NULL, MarketKey BIGINT NOT NULL, CalendarProfileCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_DimCampus_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimCampus_Code UNIQUE(CampusCode),
 CONSTRAINT FK_DimCampus_University FOREIGN KEY(UniversityKey) REFERENCES dw.DimUniversity(UniversityKey),
 CONSTRAINT FK_DimCampus_Market FOREIGN KEY(MarketKey) REFERENCES dw.DimMarket(MarketKey));
GO
IF OBJECT_ID(N'dw.DimOrganization',N'U') IS NULL CREATE TABLE dw.DimOrganization(
 OrganizationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationCode NVARCHAR(40) NOT NULL,
 OrganizationName NVARCHAR(160) NOT NULL, OrganizationTypeCode NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DimOrganization_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_DimOrganization_Code UNIQUE(OrganizationCode));
GO
IF OBJECT_ID(N'dw.DimLegalEntity',N'U') IS NULL CREATE TABLE dw.DimLegalEntity(
 LegalEntityKey BIGINT IDENTITY PRIMARY KEY, LegalEntityCode NVARCHAR(40) NOT NULL,
 LegalEntityName NVARCHAR(160) NOT NULL, EntityTypeCode NVARCHAR(40) NOT NULL, CurrencyId BIGINT NOT NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimLegalEntity_Code UNIQUE(LegalEntityCode),
 CONSTRAINT FK_DimLegalEntity_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.DimOwnershipVehicle',N'U') IS NULL CREATE TABLE dw.DimOwnershipVehicle(
 OwnershipVehicleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), VehicleCode NVARCHAR(40) NOT NULL,
 VehicleName NVARCHAR(160) NOT NULL, VehicleTypeCode NVARCHAR(40) NOT NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimOwnershipVehicle_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_DimOwnershipVehicle_Code UNIQUE(VehicleCode));
GO
IF OBJECT_ID(N'dw.DimProperty',N'U') IS NULL CREATE TABLE dw.DimProperty(
 PropertyKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyCode NVARCHAR(30) NOT NULL,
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
 BuildingKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 BuildingCode NVARCHAR(40) NOT NULL, BuildingName NVARCHAR(120) NOT NULL,
 CONSTRAINT UQ_DimBuilding_Code UNIQUE(PropertyKey,BuildingCode),
 CONSTRAINT FK_DimBuilding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* V6a: a public id, so the record can have a page. The default fills existing rows and the seeds' inserts. */
IF COL_LENGTH(N'dw.DimBuilding',N'PublicId') IS NULL ALTER TABLE dw.DimBuilding ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DimBuilding_PublicId DEFAULT NEWID() CONSTRAINT UQ_DimBuilding_PublicId UNIQUE;
GO
IF OBJECT_ID(N'dw.DimFloorPlan',N'U') IS NULL CREATE TABLE dw.DimFloorPlan(
 FloorPlanKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 FloorPlanCode NVARCHAR(30) NOT NULL, FloorPlanName NVARCHAR(80) NOT NULL, BedroomCount TINYINT NOT NULL,
 BathroomCount DECIMAL(3,1) NOT NULL, BedCapacity TINYINT NOT NULL,
 CONSTRAINT UQ_DimFloorPlan_Code UNIQUE(PropertyKey,FloorPlanCode),
 CONSTRAINT FK_DimFloorPlan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.DimUnit',N'U') IS NULL CREATE TABLE dw.DimUnit(
 UnitKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 BuildingKey BIGINT NOT NULL, FloorPlanKey BIGINT NOT NULL, UnitCode NVARCHAR(40) NOT NULL, BedCapacity TINYINT NOT NULL,
 UnitStatusCode NVARCHAR(30) NOT NULL DEFAULT N'ACTIVE', IsRentable BIT NOT NULL DEFAULT(1), FloorNumber TINYINT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimUnit_Code UNIQUE(PropertyKey,UnitCode),
 CONSTRAINT FK_DimUnit_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimUnit_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT FK_DimUnit_FloorPlan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey),
 CONSTRAINT CK_DimUnit_Status CHECK(UnitStatusCode IN(N'ACTIVE',N'OFFLINE',N'RETIRED')));
GO
/* V6a: a public id, so the record can have a page. The default fills existing rows and the seeds' inserts. */
IF COL_LENGTH(N'dw.DimUnit',N'PublicId') IS NULL ALTER TABLE dw.DimUnit ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DimUnit_PublicId DEFAULT NEWID() CONSTRAINT UQ_DimUnit_PublicId UNIQUE;
GO
IF OBJECT_ID(N'dw.DimRoom',N'U') IS NULL CREATE TABLE dw.DimRoom(
 RoomKey BIGINT IDENTITY PRIMARY KEY, UnitKey BIGINT NOT NULL,
 RoomCode NVARCHAR(30) NOT NULL, RoomTypeCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_DimRoom_Code UNIQUE(UnitKey,RoomCode),
 CONSTRAINT FK_DimRoom_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey));
GO
IF OBJECT_ID(N'dw.DimBed',N'U') IS NULL CREATE TABLE dw.DimBed(
 BedKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 UnitKey BIGINT NOT NULL, RoomKey BIGINT NOT NULL, BedCode NVARCHAR(40) NOT NULL, IsRentable BIT NOT NULL DEFAULT(1),
 InventoryClassCode NVARCHAR(30) NOT NULL DEFAULT N'RENTABLE',
 CONSTRAINT UQ_DimBed_Code UNIQUE(PropertyKey,BedCode),
 CONSTRAINT FK_DimBed_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimBed_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_DimBed_Room FOREIGN KEY(RoomKey) REFERENCES dw.DimRoom(RoomKey),
 CONSTRAINT CK_DimBed_Class CHECK(InventoryClassCode IN(N'RENTABLE',N'OFFLINE',N'MODEL',N'STAFF',N'EXCLUDED')));
GO
IF OBJECT_ID(N'dw.DimAcademicYear',N'U') IS NULL CREATE TABLE dw.DimAcademicYear(
 AcademicYearKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AcademicYearCode NVARCHAR(20) NOT NULL,
 AcademicYearName NVARCHAR(60) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL,
 CONSTRAINT UQ_DimAcademicYear_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_DimAcademicYear_Code UNIQUE(AcademicYearCode),
 CONSTRAINT CK_DimAcademicYear_Dates CHECK(EndDate>StartDate));
GO
IF OBJECT_ID(N'dw.DimAcademicTerm',N'U') IS NULL CREATE TABLE dw.DimAcademicTerm(
 AcademicTermKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AcademicTermCode NVARCHAR(40) NOT NULL,
 AcademicTermName NVARCHAR(80) NOT NULL, AcademicYearKey BIGINT NOT NULL, CampusKey BIGINT NOT NULL, TermTypeCode NVARCHAR(20) NOT NULL,
 StartDate DATE NOT NULL, EndDate DATE NOT NULL, MoveInDate DATE NULL, MoveOutDate DATE NULL, PaceAnchorDate DATE NOT NULL,
 CONSTRAINT UQ_DimAcademicTerm_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimAcademicTerm_Code UNIQUE(AcademicTermCode,CampusKey),
 CONSTRAINT FK_DimAcademicTerm_Year FOREIGN KEY(AcademicYearKey) REFERENCES dw.DimAcademicYear(AcademicYearKey),
 CONSTRAINT FK_DimAcademicTerm_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT CK_DimAcademicTerm_Dates CHECK(EndDate>StartDate));
GO
IF OBJECT_ID(N'dw.DimLeadSource',N'U') IS NULL CREATE TABLE dw.DimLeadSource(
 LeadSourceKey BIGINT IDENTITY PRIMARY KEY, LeadSourceCode NVARCHAR(30) NOT NULL,
 LeadSourceName NVARCHAR(80) NOT NULL, ChannelGroupCode NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DimLeadSource_Code UNIQUE(LeadSourceCode));
GO
IF OBJECT_ID(N'dw.DimLeaseType',N'U') IS NULL CREATE TABLE dw.DimLeaseType(
 LeaseTypeKey BIGINT IDENTITY PRIMARY KEY, LeaseTypeCode NVARCHAR(30) NOT NULL,
 LeaseTypeName NVARCHAR(80) NOT NULL, AllocationGrainCode NVARCHAR(20) NOT NULL,
 CONSTRAINT UQ_DimLeaseType_Code UNIQUE(LeaseTypeCode),
 CONSTRAINT CK_DimLeaseType_Grain CHECK(AllocationGrainCode IN(N'BED',N'UNIT',N'BED_EQUIVALENT')));
GO
IF OBJECT_ID(N'dw.DimLeaseStage',N'U') IS NULL CREATE TABLE dw.DimLeaseStage(
 LeaseStageKey BIGINT IDENTITY PRIMARY KEY, StageCode NVARCHAR(30) NOT NULL,
 StageName NVARCHAR(80) NOT NULL, StageSequence SMALLINT NOT NULL, IsTerminal BIT NOT NULL,
 CONSTRAINT UQ_DimLeaseStage_Code UNIQUE(StageCode));
GO
IF OBJECT_ID(N'dw.DimAccount',N'U') IS NULL CREATE TABLE dw.DimAccount(
 AccountKey BIGINT IDENTITY PRIMARY KEY, AccountCode NVARCHAR(30) NOT NULL,
 AccountName NVARCHAR(120) NOT NULL, StatementSectionCode NVARCHAR(30) NOT NULL, AccountCategoryCode NVARCHAR(40) NOT NULL,
 IsOperatingRevenue BIT NOT NULL DEFAULT(0), IsOperatingExpense BIT NOT NULL DEFAULT(0), IsContraRevenue BIT NOT NULL DEFAULT(0),
 IsCapital BIT NOT NULL DEFAULT(0), IsControllable BIT NOT NULL DEFAULT(0), NormalBalanceCode NVARCHAR(10) NOT NULL DEFAULT N'DEBIT', IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimAccount_Code UNIQUE(AccountCode),
 CONSTRAINT CK_DimAccount_Class CHECK(NOT(IsOperatingRevenue=1 AND IsOperatingExpense=1)),
 CONSTRAINT CK_DimAccount_Section CHECK(StatementSectionCode IN(N'REVENUE',N'EXPENSE',N'CAPITAL')),
 CONSTRAINT CK_DimAccount_Balance CHECK(NormalBalanceCode IN(N'DEBIT',N'CREDIT')));
GO
IF OBJECT_ID(N'dw.DimPlanVersion',N'U') IS NULL CREATE TABLE dw.DimPlanVersion(
 PlanVersionKey BIGINT IDENTITY PRIMARY KEY, PlanVersionCode NVARCHAR(40) NOT NULL,
 PlanVersionName NVARCHAR(120) NOT NULL, PlanTypeCode NVARCHAR(20) NOT NULL, FiscalYear SMALLINT NOT NULL, VersionNumber SMALLINT NOT NULL,
 ApprovalStatusCode NVARCHAR(30) NOT NULL, CreatedDate DATE NOT NULL, IsCurrent BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_DimPlanVersion_Code UNIQUE(PlanVersionCode));
GO
IF OBJECT_ID(N'dw.DimVendor',N'U') IS NULL CREATE TABLE dw.DimVendor(
 VendorKey BIGINT IDENTITY PRIMARY KEY, VendorCode NVARCHAR(40) NOT NULL,
 VendorName NVARCHAR(160) NOT NULL, VendorCategoryCode NVARCHAR(40) NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimVendor_Code UNIQUE(VendorCode));
GO
/* V6a: a public id, so the record can have a page. The default fills existing rows and the seeds' inserts. */
IF COL_LENGTH(N'dw.DimVendor',N'PublicId') IS NULL ALTER TABLE dw.DimVendor ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DimVendor_PublicId DEFAULT NEWID() CONSTRAINT UQ_DimVendor_PublicId UNIQUE;
GO
IF OBJECT_ID(N'dw.DimProject',N'U') IS NULL CREATE TABLE dw.DimProject(
 ProjectKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ProjectCode NVARCHAR(40) NOT NULL,
 ProjectName NVARCHAR(160) NOT NULL, PropertyKey BIGINT NULL, ProjectTypeCode NVARCHAR(40) NOT NULL, ProjectStatusCode NVARCHAR(30) NOT NULL,
 BaselineStartDate DATE NULL, BaselineEndDate DATE NULL, ApprovedBudget DECIMAL(19,4) NOT NULL DEFAULT(0), CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_DimProject_PublicId UNIQUE(PublicId), CONSTRAINT UQ_DimProject_Code UNIQUE(ProjectCode),
 CONSTRAINT FK_DimProject_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DimProject_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.DimScenario',N'U') IS NULL CREATE TABLE dw.DimScenario(
 ScenarioKey BIGINT IDENTITY PRIMARY KEY, ScenarioCode NVARCHAR(40) NOT NULL,
 ScenarioName NVARCHAR(120) NOT NULL, ScenarioTypeCode NVARCHAR(30) NOT NULL, Description NVARCHAR(500) NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DimScenario_Code UNIQUE(ScenarioCode));
GO

/* FACTS: leasing, occupancy, financials, operations, projects and partnerships */
IF OBJECT_ID(N'dw.FactProspect',N'U') IS NULL CREATE TABLE dw.FactProspect(
 ProspectKey BIGINT IDENTITY PRIMARY KEY, ProspectCode NVARCHAR(40) NOT NULL,
 PropertyKey BIGINT NOT NULL, LeadSourceKey BIGINT NOT NULL, FirstInquiryDateKey BIGINT NOT NULL, ProspectStatusCode NVARCHAR(30) NOT NULL,
 SyntheticCohortCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_FactProspect_Code UNIQUE(ProspectCode),
 CONSTRAINT FK_Prospect_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Prospect_Source FOREIGN KEY(LeadSourceKey) REFERENCES dw.DimLeadSource(LeadSourceKey),
 CONSTRAINT FK_Prospect_Date FOREIGN KEY(FirstInquiryDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactLeadEvent',N'U') IS NULL CREATE TABLE dw.FactLeadEvent(
 LeadEventKey BIGINT IDENTITY PRIMARY KEY, ProspectKey BIGINT NOT NULL,
 PropertyKey BIGINT NOT NULL, EventDateKey BIGINT NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, ResponseMinutes INT NULL,
 CampaignCode NVARCHAR(40) NULL,
 CONSTRAINT FK_LeadEvent_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_LeadEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeadEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
/* DS4c: how a completed tour was given and where it left the prospect. */
IF COL_LENGTH(N'dw.FactLeadEvent',N'TourFormatCode') IS NULL ALTER TABLE dw.FactLeadEvent ADD TourFormatCode NVARCHAR(20) NULL;
IF COL_LENGTH(N'dw.FactLeadEvent',N'TourOutcomeCode') IS NULL ALTER TABLE dw.FactLeadEvent ADD TourOutcomeCode NVARCHAR(30) NULL;
GO
IF OBJECT_ID(N'dw.FactApplication',N'U') IS NULL CREATE TABLE dw.FactApplication(
 ApplicationKey BIGINT IDENTITY PRIMARY KEY, ApplicationCode NVARCHAR(50) NOT NULL, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CreatedDateKey BIGINT NOT NULL, CurrentStageCode NVARCHAR(30) NOT NULL, ApplicationStatusCode NVARCHAR(30) NOT NULL,
 DecisionDateKey BIGINT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_FactApplication_Code UNIQUE(ApplicationCode),
 CONSTRAINT FK_Application_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_Application_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Application_Created FOREIGN KEY(CreatedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Application_Decision FOREIGN KEY(DecisionDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactApplicationStageEvent',N'U') IS NULL CREATE TABLE dw.FactApplicationStageEvent(
 ApplicationStageEventKey BIGINT IDENTITY PRIMARY KEY, ApplicationKey BIGINT NOT NULL, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, LeaseStageKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, OutcomeCode NVARCHAR(30) NULL,
 CONSTRAINT FK_AppStage_Application FOREIGN KEY(ApplicationKey) REFERENCES dw.FactApplication(ApplicationKey),
 CONSTRAINT FK_AppStage_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_AppStage_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AppStage_Stage FOREIGN KEY(LeaseStageKey) REFERENCES dw.DimLeaseStage(LeaseStageKey),
 CONSTRAINT FK_AppStage_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactLeaseAgreement',N'U') IS NULL CREATE TABLE dw.FactLeaseAgreement(
 LeaseKey BIGINT IDENTITY PRIMARY KEY, LeaseBusinessCode NVARCHAR(60) NOT NULL,
 PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, LeaseTypeKey BIGINT NOT NULL, ProspectKey BIGINT NULL,
 ExecutedDateKey BIGINT NULL, LeaseStartDateKey BIGINT NOT NULL, LeaseEndDateKey BIGINT NOT NULL, LeaseStatusCode NVARCHAR(30) NOT NULL,
 ContractualMonthlyRent DECIMAL(19,4) NOT NULL, TotalConcessionAmount DECIMAL(19,4) NOT NULL DEFAULT(0), LeaseMonths SMALLINT NOT NULL,
 IsRenewal BIT NOT NULL DEFAULT(0), AllocatedBedCount SMALLINT NOT NULL, SourceSystemId BIGINT NOT NULL,
 CONSTRAINT UQ_FactLease_BusinessCode UNIQUE(LeaseBusinessCode),
 CONSTRAINT FK_Lease_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Lease_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Lease_Type FOREIGN KEY(LeaseTypeKey) REFERENCES dw.DimLeaseType(LeaseTypeKey),
 CONSTRAINT FK_Lease_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_Lease_ExecutedDate FOREIGN KEY(ExecutedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_StartDate FOREIGN KEY(LeaseStartDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_EndDate FOREIGN KEY(LeaseEndDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Lease_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId),
 CONSTRAINT CK_Lease_Amounts CHECK(ContractualMonthlyRent>=0 AND TotalConcessionAmount>=0 AND AllocatedBedCount>0),
 CONSTRAINT CK_FactLease_Status CHECK(LeaseStatusCode IN(N'OFFERED',N'EXECUTED',N'CANCELLED',N'TERMINATED',N'EXPIRED')));
GO
/* V6a: a public id, so the record can have a page. The default fills existing rows and the seeds' inserts. */
IF COL_LENGTH(N'dw.FactLeaseAgreement',N'PublicId') IS NULL ALTER TABLE dw.FactLeaseAgreement ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FactLease_PublicId DEFAULT NEWID() CONSTRAINT UQ_FactLease_PublicId UNIQUE;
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
 CONSTRAINT CK_LeaseAlloc_Dates CHECK(EffectiveEndDate>=EffectiveStartDate),
 CONSTRAINT CK_LeaseAlloc_Grain CHECK(AllocationGrainCode IN(N'BED',N'UNIT',N'BED_EQUIVALENT')));
GO
IF OBJECT_ID(N'dw.FactLeaseEvent',N'U') IS NULL CREATE TABLE dw.FactLeaseEvent(
 LeaseEventKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, EventReasonCode NVARCHAR(40) NULL,
 CONSTRAINT FK_LeaseEvent_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_LeaseEvent_Type CHECK(EventTypeCode IN(N'LEASE_OFFERED',N'LEASE_EXECUTED',N'LEASE_CANCELLED',N'LEASE_RENEWED',N'LEASE_TRANSFERRED',N'LEASE_TERMINATED')));
GO
IF OBJECT_ID(N'dw.FactLeaseChargeSchedule',N'U') IS NULL CREATE TABLE dw.FactLeaseChargeSchedule(
 LeaseChargeScheduleKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, ChargeDateKey BIGINT NOT NULL, ChargeTypeCode NVARCHAR(30) NOT NULL,
 ChargeAmount DECIMAL(19,4) NOT NULL, IsConcession BIT NOT NULL DEFAULT(0), CurrencyId BIGINT NOT NULL,
 ChargeDescription NVARCHAR(200) NULL,
 CONSTRAINT UQ_LeaseCharge_Grain UNIQUE(LeaseKey,ChargeDateKey,ChargeTypeCode),
 CONSTRAINT FK_LeaseCharge_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseCharge_Date FOREIGN KEY(ChargeDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_LeaseCharge_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_LeaseCharge_Amount CHECK(ChargeAmount>=0),
 CONSTRAINT CK_LeaseCharge_Type CHECK(ChargeTypeCode IN(N'BASE_RENT',N'CONCESSION',N'FEE',N'UTILITY',N'OTHER')));
GO
IF OBJECT_ID(N'dw.FactRenewalEvent',N'U') IS NULL CREATE TABLE dw.FactRenewalEvent(
 RenewalEventKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 AcademicTermKey BIGINT NOT NULL, EventDateKey BIGINT NOT NULL, RenewalCohortCode NVARCHAR(50) NOT NULL, EligibleBeds INT NOT NULL,
 OffersSentBeds INT NOT NULL, AcceptedBeds INT NOT NULL, ExecutedRenewalBeds INT NOT NULL, DeclinedBeds INT NOT NULL, PendingBeds INT NOT NULL,
 CONSTRAINT FK_Renewal_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Renewal_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Renewal_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_Renewal_Counts CHECK(EligibleBeds>=0 AND OffersSentBeds<=EligibleBeds AND AcceptedBeds<=OffersSentBeds AND ExecutedRenewalBeds<=AcceptedBeds));
GO
IF OBJECT_ID(N'dw.FactLeasingPaceSnapshot',N'U') IS NULL CREATE TABLE dw.FactLeasingPaceSnapshot(
 LeasingPaceSnapshotKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL, DaysBeforeTermStart SMALLINT NOT NULL,
 TargetBeds INT NOT NULL, GrossLeasedBeds INT NOT NULL, CancelledBeds INT NOT NULL, NetLeasedBeds INT NOT NULL,
 LeadCount INT NOT NULL, ApplicationCount INT NOT NULL, ExecutedLeaseCount INT NOT NULL,
 CONSTRAINT UQ_FactPace_Grain UNIQUE(PropertyKey,AcademicTermKey,SnapshotDateKey),
 CONSTRAINT FK_Pace_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Pace_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT FK_Pace_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_Pace_Counts CHECK(TargetBeds>=0 AND GrossLeasedBeds>=0 AND CancelledBeds>=0 AND NetLeasedBeds>=0 AND NetLeasedBeds<=GrossLeasedBeds));
GO
IF OBJECT_ID(N'dw.FactPropertyOperatingSnapshot',N'U') IS NULL CREATE TABLE dw.FactPropertyOperatingSnapshot(
 PropertyOperatingSnapshotKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL, AcademicTermKey BIGINT NULL, TotalBedCapacity INT NOT NULL,
 RentableBeds INT NOT NULL, OfflineBeds INT NOT NULL, PhysicalOccupiedBeds INT NOT NULL, LeasedBeds INT NOT NULL,
 AvailableBeds INT NOT NULL, ReadyVacantBeds INT NOT NULL,
 CONSTRAINT UQ_FactOperating_Grain UNIQUE(PropertyKey,SnapshotDateKey,AcademicTermKey),
 CONSTRAINT FK_Operating_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Operating_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Operating_Term FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),
 CONSTRAINT CK_Operating_Counts CHECK(RentableBeds>=0 AND OfflineBeds>=0 AND PhysicalOccupiedBeds<=RentableBeds AND LeasedBeds<=RentableBeds AND AvailableBeds<=RentableBeds));
GO
IF OBJECT_ID(N'dw.FactFinancialTransaction',N'U') IS NULL CREATE TABLE dw.FactFinancialTransaction(
 FinancialTransactionKey BIGINT IDENTITY PRIMARY KEY, TransactionCode NVARCHAR(70) NOT NULL,
 PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PostingDateKey BIGINT NOT NULL,
 AccountingDateKey BIGINT NOT NULL, CurrencyId BIGINT NOT NULL, Amount DECIMAL(19,4) NOT NULL, Description NVARCHAR(240) NOT NULL,
 VendorKey BIGINT NULL, ProjectKey BIGINT NULL, SourceSystemId BIGINT NOT NULL, SourceRecordCode NVARCHAR(80) NOT NULL,
 IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_FinTx_Code UNIQUE(TransactionCode),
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
 ReceivableSnapshotKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL,
 AgingBucketCode NVARCHAR(20) NOT NULL, OpenBalance DECIMAL(19,4) NOT NULL, PastDueBalance DECIMAL(19,4) NOT NULL,
 CurrencyId BIGINT NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_Receivable_Grain UNIQUE(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode),
 CONSTRAINT FK_Receivable_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Receivable_Entity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Receivable_Date FOREIGN KEY(SnapshotDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Receivable_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_Receivable_Balance CHECK(OpenBalance>=0 AND PastDueBalance>=0 AND PastDueBalance<=OpenBalance),
 CONSTRAINT CK_Receivable_Bucket CHECK(AgingBucketCode IN(N'CURRENT',N'1_30',N'31_60',N'61_90',N'90_PLUS')));
GO
IF OBJECT_ID(N'dw.FactCashApplication',N'U') IS NULL CREATE TABLE dw.FactCashApplication(
 CashApplicationKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, ApplicationDateKey BIGINT NOT NULL,
 CashReferenceCode NVARCHAR(70) NOT NULL, AppliedAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 ApplicationTypeCode NVARCHAR(30) NOT NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_CashApplication_Reference UNIQUE(CashReferenceCode),
 CONSTRAINT FK_CashApplication_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CashApplication_Entity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_CashApplication_Date FOREIGN KEY(ApplicationDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_CashApplication_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_CashApplication_Amount CHECK(AppliedAmount>=0),
 CONSTRAINT CK_CashApplication_Type CHECK(ApplicationTypeCode IN(N'RENT_RECEIPT',N'REVERSAL',N'ADJUSTMENT',N'OTHER')));
GO
IF OBJECT_ID(N'dw.FactBudgetLine',N'U') IS NULL CREATE TABLE dw.FactBudgetLine(
 BudgetLineKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PeriodDateKey BIGINT NOT NULL, PlanVersionKey BIGINT NOT NULL,
 CurrencyId BIGINT NOT NULL, BudgetAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Budget_Grain UNIQUE(PropertyKey,AccountKey,PeriodDateKey,PlanVersionKey),
 CONSTRAINT FK_Budget_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Budget_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Budget_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT FK_Budget_Date FOREIGN KEY(PeriodDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Budget_Version FOREIGN KEY(PlanVersionKey) REFERENCES dw.DimPlanVersion(PlanVersionKey),
 CONSTRAINT FK_Budget_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactForecastLine',N'U') IS NULL CREATE TABLE dw.FactForecastLine(
 ForecastLineKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 LegalEntityKey BIGINT NOT NULL, AccountKey BIGINT NOT NULL, PeriodDateKey BIGINT NOT NULL, PlanVersionKey BIGINT NOT NULL,
 ScenarioKey BIGINT NULL, CurrencyId BIGINT NOT NULL, ForecastAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT FK_Forecast_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Forecast_LegalEntity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey),
 CONSTRAINT FK_Forecast_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT FK_Forecast_Date FOREIGN KEY(PeriodDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_Forecast_Version FOREIGN KEY(PlanVersionKey) REFERENCES dw.DimPlanVersion(PlanVersionKey),
 CONSTRAINT FK_Forecast_Scenario FOREIGN KEY(ScenarioKey) REFERENCES dw.DimScenario(ScenarioKey),
 CONSTRAINT FK_Forecast_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactWorkOrder',N'U') IS NULL CREATE TABLE dw.FactWorkOrder(
 WorkOrderKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), WorkOrderCode NVARCHAR(50) NOT NULL,
 PropertyKey BIGINT NOT NULL, UnitKey BIGINT NULL, BedKey BIGINT NULL, VendorKey BIGINT NULL, OpenedDateKey BIGINT NOT NULL,
 CompletedDateKey BIGINT NULL, CategoryCode NVARCHAR(40) NOT NULL, PriorityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 EstimatedCost DECIMAL(19,4) NOT NULL, ActualCost DECIMAL(19,4) NULL, Summary NVARCHAR(240) NOT NULL,
 CONSTRAINT UQ_WorkOrder_PublicId UNIQUE(PublicId), CONSTRAINT UQ_WorkOrder_Code UNIQUE(WorkOrderCode),
 CONSTRAINT FK_WorkOrder_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_WorkOrder_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_WorkOrder_Bed FOREIGN KEY(BedKey) REFERENCES dw.DimBed(BedKey),
 CONSTRAINT FK_WorkOrder_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_WorkOrder_OpenedDate FOREIGN KEY(OpenedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_WorkOrder_CompletedDate FOREIGN KEY(CompletedDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_WorkOrder_Priority CHECK(PriorityCode IN(N'LOW',N'MEDIUM',N'HIGH',N'CRITICAL')),
 CONSTRAINT CK_WorkOrder_Status CHECK(StatusCode IN(N'OPEN',N'IN_PROGRESS',N'ON_HOLD',N'COMPLETED',N'CANCELLED')));
GO
/* DS4c: a repeat visit points at the earlier order it returns to. */
IF COL_LENGTH(N'dw.FactWorkOrder',N'RepeatOfWorkOrderKey') IS NULL ALTER TABLE dw.FactWorkOrder ADD RepeatOfWorkOrderKey BIGINT NULL CONSTRAINT FK_WorkOrder_RepeatOf FOREIGN KEY REFERENCES dw.FactWorkOrder(WorkOrderKey);
GO
IF OBJECT_ID(N'dw.FactWorkOrderEvent',N'U') IS NULL CREATE TABLE dw.FactWorkOrderEvent(
 WorkOrderEventKey BIGINT IDENTITY PRIMARY KEY, WorkOrderKey BIGINT NOT NULL,
 EventDateKey BIGINT NOT NULL, EventAtUtc DATETIME2(3) NOT NULL, EventTypeCode NVARCHAR(40) NOT NULL, Notes NVARCHAR(300) NULL,
 CONSTRAINT FK_WorkOrderEvent_WorkOrder FOREIGN KEY(WorkOrderKey) REFERENCES dw.FactWorkOrder(WorkOrderKey),
 CONSTRAINT FK_WorkOrderEvent_Date FOREIGN KEY(EventDateKey) REFERENCES dw.DimDate(DateKey));
GO
IF OBJECT_ID(N'dw.FactUnitTurn',N'U') IS NULL CREATE TABLE dw.FactUnitTurn(
 UnitTurnKey BIGINT IDENTITY PRIMARY KEY, TurnCode NVARCHAR(50) NOT NULL,
 PropertyKey BIGINT NOT NULL, UnitKey BIGINT NOT NULL, MoveOutDateKey BIGINT NOT NULL, TurnStartDateKey BIGINT NOT NULL,
 ReadyDateKey BIGINT NULL, TurnStatusCode NVARCHAR(30) NOT NULL, TurnCost DECIMAL(19,4) NOT NULL, RequiredReadyDate DATE NOT NULL,
 CONSTRAINT UQ_UnitTurn_Code UNIQUE(TurnCode),
 CONSTRAINT FK_UnitTurn_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UnitTurn_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_UnitTurn_MoveOut FOREIGN KEY(MoveOutDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_UnitTurn_Start FOREIGN KEY(TurnStartDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_UnitTurn_Ready FOREIGN KEY(ReadyDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT CK_UnitTurn_Status CHECK(TurnStatusCode IN(N'NOT_STARTED',N'IN_PROGRESS',N'ON_HOLD',N'READY')));
GO
/* DS4c: why a turn ran late, and the dates it passed inspection and finished repairs. */
IF COL_LENGTH(N'dw.FactUnitTurn',N'DelayReasonCode') IS NULL ALTER TABLE dw.FactUnitTurn ADD DelayReasonCode NVARCHAR(30) NULL;
IF COL_LENGTH(N'dw.FactUnitTurn',N'InspectedDate') IS NULL ALTER TABLE dw.FactUnitTurn ADD InspectedDate DATE NULL;
IF COL_LENGTH(N'dw.FactUnitTurn',N'RepairedDate') IS NULL ALTER TABLE dw.FactUnitTurn ADD RepairedDate DATE NULL;
GO
IF OBJECT_ID(N'dw.FactMarketingSpend',N'U') IS NULL CREATE TABLE dw.FactMarketingSpend(
 MarketingSpendKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL,
 LeadSourceKey BIGINT NOT NULL, SpendDateKey BIGINT NOT NULL, CampaignCode NVARCHAR(50) NOT NULL, SpendAmount DECIMAL(19,4) NOT NULL,
 CurrencyId BIGINT NOT NULL, CONSTRAINT FK_MktSpend_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_MktSpend_Source FOREIGN KEY(LeadSourceKey) REFERENCES dw.DimLeadSource(LeadSourceKey),
 CONSTRAINT FK_MktSpend_Date FOREIGN KEY(SpendDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_MktSpend_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactProjectMilestone',N'U') IS NULL CREATE TABLE dw.FactProjectMilestone(
 ProjectMilestoneKey BIGINT IDENTITY PRIMARY KEY, ProjectKey BIGINT NOT NULL,
 MilestoneCode NVARCHAR(50) NOT NULL, MilestoneName NVARCHAR(160) NOT NULL, BaselineDate DATE NOT NULL, ForecastDate DATE NOT NULL,
 ActualDate DATE NULL, MilestoneStatusCode NVARCHAR(30) NOT NULL, IsCritical BIT NOT NULL,
 CONSTRAINT FK_ProjectMilestone_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
GO
IF OBJECT_ID(N'dw.FactCapitalProjectCost',N'U') IS NULL CREATE TABLE dw.FactCapitalProjectCost(
 CapitalProjectCostKey BIGINT IDENTITY PRIMARY KEY, ProjectKey BIGINT NOT NULL,
 PropertyKey BIGINT NOT NULL, CostDateKey BIGINT NOT NULL, CostTypeCode NVARCHAR(30) NOT NULL, CostStatusCode NVARCHAR(30) NOT NULL,
 CostAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT FK_CapitalCost_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_CapitalCost_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CapitalCost_Date FOREIGN KEY(CostDateKey) REFERENCES dw.DimDate(DateKey),
 CONSTRAINT FK_CapitalCost_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactPartnershipAgreement',N'U') IS NULL CREATE TABLE dw.FactPartnershipAgreement(
 PartnershipAgreementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AgreementCode NVARCHAR(50) NOT NULL,
 UniversityKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, AgreementTypeCode NVARCHAR(40) NOT NULL, AgreementStatusCode NVARCHAR(30) NOT NULL,
 EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL, IsConfidential BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_Partnership_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Partnership_Code UNIQUE(AgreementCode),
 CONSTRAINT FK_Partnership_University FOREIGN KEY(UniversityKey) REFERENCES dw.DimUniversity(UniversityKey),
 CONSTRAINT FK_Partnership_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.FactPartnershipObligation',N'U') IS NULL CREATE TABLE dw.FactPartnershipObligation(
 PartnershipObligationKey BIGINT IDENTITY PRIMARY KEY, PartnershipAgreementKey BIGINT NOT NULL, ObligationCode NVARCHAR(50) NOT NULL, ObligationName NVARCHAR(180) NOT NULL,
 DueDate DATE NOT NULL, ObligationStatusCode NVARCHAR(30) NOT NULL, EvidenceStatusCode NVARCHAR(30) NOT NULL,
 InternalOwnerRoleCode NVARCHAR(40) NOT NULL, CONSTRAINT FK_PartnershipObligation_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey));
GO

IF OBJECT_ID(N'dw.FactOwnershipCommitment',N'U') IS NULL CREATE TABLE dw.FactOwnershipCommitment(
 OwnershipCommitmentKey BIGINT IDENTITY PRIMARY KEY, OwnershipVehicleKey BIGINT NOT NULL, AsOfDate DATE NOT NULL,
 CommittedAmount DECIMAL(19,4) NOT NULL, ContributedAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_OwnershipCommitment_Vehicle_AsOf UNIQUE(OwnershipVehicleKey,AsOfDate),
 CONSTRAINT FK_OwnershipCommitment_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey),
 CONSTRAINT FK_OwnershipCommitment_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_OwnershipCommitment_Amounts CHECK(CommittedAmount>=0 AND ContributedAmount>=0 AND ContributedAmount<=CommittedAmount));
GO
IF OBJECT_ID(N'dw.FactOwnershipDistribution',N'U') IS NULL CREATE TABLE dw.FactOwnershipDistribution(
 OwnershipDistributionKey BIGINT IDENTITY PRIMARY KEY, OwnershipVehicleKey BIGINT NOT NULL, DistributionDate DATE NOT NULL,
 DistributionTypeCode NVARCHAR(20) NOT NULL, DistributionAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT FK_OwnershipDistribution_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey),
 CONSTRAINT FK_OwnershipDistribution_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_OwnershipDistribution_Type CHECK(DistributionTypeCode IN(N'INCOME',N'CAPITAL')), CONSTRAINT CK_OwnershipDistribution_Amount CHECK(DistributionAmount>=0));
GO
/* A legal obligation is metadata only (code, name, category, owner role, due date, status, evidence status): no document content, no contract terms, no legal interpretation. */
IF OBJECT_ID(N'dw.FactLegalObligation',N'U') IS NULL CREATE TABLE dw.FactLegalObligation(
 LegalObligationKey BIGINT IDENTITY PRIMARY KEY, OwnershipVehicleKey BIGINT NOT NULL, ObligationCode NVARCHAR(50) NOT NULL,
 ObligationName NVARCHAR(180) NOT NULL, CategoryCode NVARCHAR(40) NOT NULL, DueDate DATE NOT NULL, ObligationStatusCode NVARCHAR(30) NOT NULL, EvidenceStatusCode NVARCHAR(30) NOT NULL,
 OwnerRoleCode NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_LegalObligation_Code UNIQUE(ObligationCode),
 CONSTRAINT FK_LegalObligation_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey));
GO

/* APPLICATION / UX / AUTHORIZATION TABLES */
IF OBJECT_ID(N'app.AppUser',N'U') IS NULL CREATE TABLE app.AppUser(
 AppUserKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
 ExternalSubject NVARCHAR(200) NOT NULL, DisplayName NVARCHAR(120) NOT NULL, EmailAddress NVARCHAR(200) NOT NULL,
 UserStatusCode NVARCHAR(30) NOT NULL DEFAULT N'ACTIVE', IsSynthetic BIT NOT NULL DEFAULT(1), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 PasswordHash NVARCHAR(300) NULL, FailedLoginCount INT NOT NULL DEFAULT(0), LockedUntilUtc DATETIME2(3) NULL, LastLoginAtUtc DATETIME2(3) NULL,
 SessionsValidFromUtc DATETIME2(3) NULL, AccessDomainCode NVARCHAR(30) NOT NULL DEFAULT N'EMPLOYEE',
 CONSTRAINT UQ_AppUser_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppUser_Subject UNIQUE(ExternalSubject), CONSTRAINT UQ_AppUser_Email UNIQUE(EmailAddress),
 CONSTRAINT CK_AppUser_Status CHECK(UserStatusCode IN(N'ACTIVE',N'DISABLED',N'LOCKED')),
 CONSTRAINT CK_AppUser_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF')));
GO
/* Sign-in sessions (ADR-003). One row per issued refresh token; only a SHA-256 hash is stored. A token is used once: refreshing marks it used and issues the next
   in the same family. A used or revoked token coming back ends the whole family. */
IF OBJECT_ID(N'app.RefreshToken',N'U') IS NULL CREATE TABLE app.RefreshToken(
 RefreshTokenKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, FamilyPublicId UNIQUEIDENTIFIER NOT NULL,
 TokenHash VARBINARY(32) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL,
 UsedAtUtc DATETIME2(3) NULL, RevokedAtUtc DATETIME2(3) NULL, DeviceLabel NVARCHAR(120) NULL,
 CONSTRAINT UQ_RefreshToken_Hash UNIQUE(TokenHash),
 CONSTRAINT FK_RefreshToken_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO

IF OBJECT_ID(N'app.Role',N'U') IS NULL CREATE TABLE app.Role(
 RoleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RoleCode NVARCHAR(50) NOT NULL,
 RoleName NVARCHAR(120) NOT NULL, PersonaCode NVARCHAR(20) NULL, IsSystemRole BIT NOT NULL DEFAULT(1), AccessDomainCode NVARCHAR(30) NOT NULL DEFAULT N'EMPLOYEE',
 CONSTRAINT UQ_AppRole_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_AppRole_Code UNIQUE(RoleCode),
 CONSTRAINT CK_AppRole_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF')));
GO
IF OBJECT_ID(N'app.Permission',N'U') IS NULL CREATE TABLE app.Permission(
 PermissionKey BIGINT IDENTITY PRIMARY KEY, PermissionCode NVARCHAR(80) NOT NULL, PermissionName NVARCHAR(140) NOT NULL, Description NVARCHAR(300) NULL,
 CONSTRAINT UQ_AppPermission_Code UNIQUE(PermissionCode));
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
/* A scope grant names what the user may see. One typed foreign key per scope type, so the database enforces that the target exists and the
   authorization join is an indexed BIGINT lookup. Exactly one target column is set and it must match ScopeTypeCode. */
IF OBJECT_ID(N'app.UserScopeGrant',N'U') IS NULL CREATE TABLE app.UserScopeGrant(
 UserScopeGrantKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, ScopeTypeCode NVARCHAR(30) NOT NULL,
 OrganizationKey BIGINT NULL, RegionKey BIGINT NULL, PropertyKey BIGINT NULL, OwnershipVehicleKey BIGINT NULL, ProjectKey BIGINT NULL,
 PartnershipAgreementKey BIGINT NULL, GrantTypeCode NVARCHAR(20) NOT NULL DEFAULT N'ALLOW',
 EffectiveStartUtc DATETIME2(3) NOT NULL, EffectiveEndUtc DATETIME2(3) NULL, GrantedBySubject NVARCHAR(200) NOT NULL,
 CONSTRAINT UQ_UserScopeGrant_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_UserScopeGrant_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_UserScopeGrant_Organization FOREIGN KEY(OrganizationKey) REFERENCES dw.DimOrganization(OrganizationKey),
 CONSTRAINT FK_UserScopeGrant_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_UserScopeGrant_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UserScopeGrant_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey),
 CONSTRAINT FK_UserScopeGrant_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_UserScopeGrant_Partnership FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey),
 CONSTRAINT CK_UserScopeGrant_Type CHECK(ScopeTypeCode IN(N'ORGANIZATION',N'REGION',N'PROPERTY',N'OWNERSHIP_VEHICLE',N'PROJECT',N'PARTNERSHIP')),
 CONSTRAINT CK_UserScopeGrant_Grant CHECK(GrantTypeCode IN(N'ALLOW',N'DENY')),
 CONSTRAINT CK_UserScopeGrant_OneTarget CHECK(
   (CASE WHEN OrganizationKey IS NULL THEN 0 ELSE 1 END)+(CASE WHEN RegionKey IS NULL THEN 0 ELSE 1 END)+(CASE WHEN PropertyKey IS NULL THEN 0 ELSE 1 END)
  +(CASE WHEN OwnershipVehicleKey IS NULL THEN 0 ELSE 1 END)+(CASE WHEN ProjectKey IS NULL THEN 0 ELSE 1 END)+(CASE WHEN PartnershipAgreementKey IS NULL THEN 0 ELSE 1 END)=1
   AND ((ScopeTypeCode=N'ORGANIZATION' AND OrganizationKey IS NOT NULL) OR (ScopeTypeCode=N'REGION' AND RegionKey IS NOT NULL)
     OR (ScopeTypeCode=N'PROPERTY' AND PropertyKey IS NOT NULL) OR (ScopeTypeCode=N'OWNERSHIP_VEHICLE' AND OwnershipVehicleKey IS NOT NULL)
     OR (ScopeTypeCode=N'PROJECT' AND ProjectKey IS NOT NULL) OR (ScopeTypeCode=N'PARTNERSHIP' AND PartnershipAgreementKey IS NOT NULL))),
 CONSTRAINT CK_UserScopeGrant_Period CHECK(EffectiveEndUtc IS NULL OR EffectiveEndUtc>EffectiveStartUtc));
GO

/* ACCESS (Phase 16 part D). Access domains keep employee, investor, university-partner and platform-administrator access apart (IAM-005): a user has one domain, a role
   belongs to one domain, the trigger refuses a role from another domain, and a user's permissions are the role permissions the domain allows. A delegation is temporary
   access approved by someone else, with a reason, one region or property the requester can already see, and an expiry (IAM-004): approving it writes an ordinary scope
   grant that ends on its own. An access review certifies or revokes a grant (IAM-006). */
IF OBJECT_ID(N'app.AccessDomainPermission',N'U') IS NULL CREATE TABLE app.AccessDomainPermission(
 AccessDomainPermissionKey BIGINT IDENTITY PRIMARY KEY, AccessDomainCode NVARCHAR(30) NOT NULL, PermissionKey BIGINT NOT NULL,
 CONSTRAINT UQ_AccessDomainPermission UNIQUE(AccessDomainCode,PermissionKey),
 CONSTRAINT FK_AccessDomainPermission_Permission FOREIGN KEY(PermissionKey) REFERENCES app.Permission(PermissionKey),
 CONSTRAINT CK_AccessDomainPermission_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF')));
GO
CREATE OR ALTER TRIGGER app.trgUserRoleDomain ON app.UserRole AFTER INSERT, UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN app.AppUser u ON u.AppUserKey=i.AppUserKey JOIN app.Role r ON r.RoleKey=i.RoleKey WHERE u.AccessDomainCode<>r.AccessDomainCode)
 BEGIN
  THROW 51001,N'A user can hold only roles from their own access domain.',1;
 END
END;
GO
/* A database made before the Campus apps (CE4) has the three domain checks without the newer domains (RESIDENT for Campus Living, FAMILY, VENDOR, PROSPECT and CONNECT for the Campus apps, LEASING_STAFF for Campus Leasing's staff, HOUSEHOLD for a roommate and LIVING_STAFF for Campus Living's staff): widen them in place, so the schema script can be run again without a reset. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_AppUser_Domain' AND parent_object_id=OBJECT_ID(N'app.AppUser') AND definition NOT LIKE N'%LIVING_STAFF%')
BEGIN
 ALTER TABLE app.AppUser DROP CONSTRAINT CK_AppUser_Domain;
 ALTER TABLE app.AppUser ADD CONSTRAINT CK_AppUser_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF'));
END
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_AppRole_Domain' AND parent_object_id=OBJECT_ID(N'app.Role') AND definition NOT LIKE N'%LIVING_STAFF%')
BEGIN
 ALTER TABLE app.Role DROP CONSTRAINT CK_AppRole_Domain;
 ALTER TABLE app.Role ADD CONSTRAINT CK_AppRole_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF'));
END
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_AccessDomainPermission_Domain' AND parent_object_id=OBJECT_ID(N'app.AccessDomainPermission') AND definition NOT LIKE N'%LIVING_STAFF%')
BEGIN
 ALTER TABLE app.AccessDomainPermission DROP CONSTRAINT CK_AccessDomainPermission_Domain;
 ALTER TABLE app.AccessDomainPermission ADD CONSTRAINT CK_AccessDomainPermission_Domain CHECK(AccessDomainCode IN(N'EMPLOYEE',N'INVESTOR',N'UNIVERSITY_PARTNER',N'PLATFORM_ADMIN',N'RESIDENT',N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT',N'LEASING_STAFF',N'HOUSEHOLD',N'LIVING_STAFF'));
END
GO
IF OBJECT_ID(N'app.AccessDelegation',N'U') IS NULL CREATE TABLE app.AccessDelegation(
 AccessDelegationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RequestedByUserKey BIGINT NOT NULL, DelegateUserKey BIGINT NOT NULL,
 ScopeTypeCode NVARCHAR(20) NOT NULL, RegionKey BIGINT NULL, PropertyKey BIGINT NULL, ReasonText NVARCHAR(500) NOT NULL,
 RequestedAtUtc DATETIME2(3) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'REQUESTED',
 DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, DecisionNote NVARCHAR(500) NULL, UserScopeGrantKey BIGINT NULL,
 CONSTRAINT UQ_AccessDelegation_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AccessDelegation_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_AccessDelegation_Delegate FOREIGN KEY(DelegateUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_AccessDelegation_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_AccessDelegation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AccessDelegation_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_AccessDelegation_Grant FOREIGN KEY(UserScopeGrantKey) REFERENCES app.UserScopeGrant(UserScopeGrantKey),
 CONSTRAINT CK_AccessDelegation_Scope CHECK((ScopeTypeCode=N'REGION' AND RegionKey IS NOT NULL AND PropertyKey IS NULL) OR (ScopeTypeCode=N'PROPERTY' AND PropertyKey IS NOT NULL AND RegionKey IS NULL)),
 CONSTRAINT CK_AccessDelegation_Status CHECK(StatusCode IN(N'REQUESTED',N'APPROVED',N'REJECTED',N'REVOKED',N'CANCELLED')),
 CONSTRAINT CK_AccessDelegation_Period CHECK(ExpiresAtUtc>RequestedAtUtc));
GO
IF OBJECT_ID(N'app.AccessReview',N'U') IS NULL CREATE TABLE app.AccessReview(
 AccessReviewKey BIGINT IDENTITY PRIMARY KEY, UserScopeGrantKey BIGINT NOT NULL, ReviewedByUserKey BIGINT NOT NULL, ReviewedAtUtc DATETIME2(3) NOT NULL,
 DecisionCode NVARCHAR(20) NOT NULL, NoteText NVARCHAR(500) NULL,
 CONSTRAINT FK_AccessReview_Grant FOREIGN KEY(UserScopeGrantKey) REFERENCES app.UserScopeGrant(UserScopeGrantKey),
 CONSTRAINT FK_AccessReview_Reviewer FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_AccessReview_Decision CHECK(DecisionCode IN(N'CERTIFIED',N'REVOKED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AccessReview_Grant' AND object_id=OBJECT_ID(N'app.AccessReview')) CREATE INDEX IX_AccessReview_Grant ON app.AccessReview(UserScopeGrantKey,ReviewedAtUtc DESC);
GO

/* PROPERTY STRUCTURE (Phase 16 part E). Lifecycle state is effective-dated history (POR-008, DAT-004): one open row per property, a change closes it the day before the new one starts.
   A site is one place a property's beds sit; more than one site makes the property scattered-site (POR-006). An annual target is proposed by one person and decided by another (POR-007).
   Contacts and documents are metadata only: a contact is a role and a synthetic name, a document is a title and a reference, never its content (POR-009). Managers, legal entities and
   universities already come from dw.BridgePropertyManagement, dw.BridgePropertyOwnership and the campus (POR-003). */
IF OBJECT_ID(N'dw.PropertyLifecycleState',N'U') IS NULL CREATE TABLE dw.PropertyLifecycleState(
 PropertyLifecycleStateKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, StateCode NVARCHAR(30) NOT NULL, EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL,
 NoteText NVARCHAR(300) NULL, RecordedBySubject NVARCHAR(200) NOT NULL, RecordedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_PropertyLifecycleState_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_PropertyLifecycleState_State CHECK(StateCode IN(N'ACQUISITION',N'DEVELOPMENT',N'LEASE_UP',N'STABILIZED',N'REPOSITIONING',N'DISPOSITION',N'OTHER')),
 CONSTRAINT CK_PropertyLifecycleState_Period CHECK(EffectiveEndDate IS NULL OR EffectiveEndDate>=EffectiveStartDate));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_PropertyLifecycleState_Open' AND object_id=OBJECT_ID(N'dw.PropertyLifecycleState')) CREATE UNIQUE INDEX UX_PropertyLifecycleState_Open ON dw.PropertyLifecycleState(PropertyKey) WHERE EffectiveEndDate IS NULL;
GO
IF OBJECT_ID(N'dw.PropertySite',N'U') IS NULL CREATE TABLE dw.PropertySite(
 PropertySiteKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, SiteName NVARCHAR(160) NOT NULL, SiteTypeCode NVARCHAR(20) NOT NULL, BedCount INT NOT NULL,
 DistanceToCampusKm DECIMAL(5,2) NULL,
 CONSTRAINT FK_PropertySite_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT UQ_PropertySite_Name UNIQUE(PropertyKey,SiteName),
 CONSTRAINT CK_PropertySite_Type CHECK(SiteTypeCode IN(N'ON_CAMPUS',N'OFF_CAMPUS',N'MIXED_USE')),
 CONSTRAINT CK_PropertySite_Beds CHECK(BedCount>0));
GO
IF OBJECT_ID(N'dw.PropertyAnnualTarget',N'U') IS NULL CREATE TABLE dw.PropertyAnnualTarget(
 PropertyAnnualTargetKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AcademicYearKey BIGINT NOT NULL,
 MetricCode NVARCHAR(30) NOT NULL, TargetValue DECIMAL(18,4) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'PROPOSED',
 ProposedByUserKey BIGINT NOT NULL, ProposedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, DecisionNote NVARCHAR(300) NULL,
 CONSTRAINT UQ_PropertyAnnualTarget_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PropertyAnnualTarget_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_PropertyAnnualTarget_Year FOREIGN KEY(AcademicYearKey) REFERENCES dw.DimAcademicYear(AcademicYearKey),
 CONSTRAINT FK_PropertyAnnualTarget_Proposer FOREIGN KEY(ProposedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_PropertyAnnualTarget_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_PropertyAnnualTarget_Status CHECK(StatusCode IN(N'PROPOSED',N'APPROVED',N'REJECTED',N'SUPERSEDED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_PropertyAnnualTarget_Proposed' AND object_id=OBJECT_ID(N'dw.PropertyAnnualTarget')) CREATE UNIQUE INDEX UX_PropertyAnnualTarget_Proposed ON dw.PropertyAnnualTarget(PropertyKey,AcademicYearKey,MetricCode) WHERE StatusCode=N'PROPOSED';
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_PropertyAnnualTarget_Approved' AND object_id=OBJECT_ID(N'dw.PropertyAnnualTarget')) CREATE UNIQUE INDEX UX_PropertyAnnualTarget_Approved ON dw.PropertyAnnualTarget(PropertyKey,AcademicYearKey,MetricCode) WHERE StatusCode=N'APPROVED';
GO
IF OBJECT_ID(N'dw.PropertyContact',N'U') IS NULL CREATE TABLE dw.PropertyContact(
 PropertyContactKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, ContactRoleCode NVARCHAR(40) NOT NULL, ContactName NVARCHAR(120) NOT NULL, EmailAddress NVARCHAR(200) NOT NULL,
 CONSTRAINT FK_PropertyContact_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT UQ_PropertyContact UNIQUE(PropertyKey,ContactRoleCode));
GO
IF OBJECT_ID(N'dw.PropertyDocument',N'U') IS NULL CREATE TABLE dw.PropertyDocument(
 PropertyDocumentKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, DocumentTypeCode NVARCHAR(40) NOT NULL, Title NVARCHAR(200) NOT NULL, ReferenceCode NVARCHAR(60) NOT NULL,
 DocumentDate DATE NOT NULL, ValidToDate DATE NULL,
 CONSTRAINT FK_PropertyDocument_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT UQ_PropertyDocument_Ref UNIQUE(PropertyKey,ReferenceCode));
GO
IF OBJECT_ID(N'app.UserPreference',N'U') IS NULL CREATE TABLE app.UserPreference(
 UserPreferenceKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, PreferenceCode NVARCHAR(60) NOT NULL, PreferenceJson NVARCHAR(MAX) NOT NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_UserPreference_Code UNIQUE(AppUserKey,PreferenceCode),
 CONSTRAINT FK_UserPreference_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_UserPreference_Json CHECK(ISJSON(PreferenceJson)=1));
GO
IF OBJECT_ID(N'app.DashboardLayout',N'U') IS NULL CREATE TABLE app.DashboardLayout(
 DashboardLayoutKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, PersonaCode NVARCHAR(40) NOT NULL, LayoutCode NVARCHAR(60) NOT NULL,
 LayoutJson NVARCHAR(MAX) NOT NULL, IsDefault BIT NOT NULL DEFAULT(0), UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_DashboardLayout_UserPersona UNIQUE(AppUserKey,PersonaCode,LayoutCode),
 CONSTRAINT FK_DashboardLayout_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DashboardLayout_Json CHECK(ISJSON(LayoutJson)=1));
GO
IF OBJECT_ID(N'app.AppNotification',N'U') IS NULL CREATE TABLE app.AppNotification(
 AppNotificationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
 AppUserKey BIGINT NOT NULL, NotificationTypeCode NVARCHAR(40) NOT NULL, Title NVARCHAR(160) NOT NULL,
 Summary NVARCHAR(500) NOT NULL, TargetRoute NVARCHAR(300) NULL, RelatedEntityPublicId UNIQUEIDENTIFIER NULL,
 IsRead BIT NOT NULL DEFAULT(0), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), ReadAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_AppNotification_PublicId UNIQUE(PublicId), CONSTRAINT FK_AppNotification_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* EXCEPTION RULES (Phase 16 part B, ACT-001). A rule names a kind of check, a threshold and the severity of the exception it raises. Starting values are untuned.
   An exception raised by a rule carries the rule, the month it is about and the observed and threshold values; one exception per rule, property and month (the unique
   index below), so a rerun never duplicates, and a dismissed exception stays dismissed for that month. */
IF OBJECT_ID(N'ops.ExceptionRule',N'U') IS NULL CREATE TABLE ops.ExceptionRule(
 ExceptionRuleKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(40) NOT NULL, RuleName NVARCHAR(160) NOT NULL, RuleKindCode NVARCHAR(40) NOT NULL,
 ExceptionTypeCode NVARCHAR(40) NOT NULL, MetricCode NVARCHAR(40) NULL, DatasetCode NVARCHAR(80) NULL, SeverityCode NVARCHAR(20) NOT NULL,
 ThresholdValue DECIMAL(19,4) NOT NULL, IsEnabled BIT NOT NULL DEFAULT(1), UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ExceptionRule_Code UNIQUE(RuleCode),
 CONSTRAINT CK_ExceptionRule_Kind CHECK(RuleKindCode IN(N'OCCUPANCY_BELOW',N'PAST_DUE_ABOVE',N'OVERDUE_WORK_ORDERS_ABOVE',N'DATASET_STATUS_AT_LEAST',N'TURNS_AT_RISK_ABOVE',N'PREVENTIVE_OVERDUE_ABOVE',N'BROKEN_PROMISES_ABOVE',N'VENDOR_UNINSURED_ABOVE',N'COVENANT_HEADROOM_BELOW',N'INSPECTIONS_OVERDUE_ABOVE',N'VACANT_POSITIONS_ABOVE',N'BUDGET_COMMITTED_ABOVE',N'CONTRACTS_UNREVIEWED_ABOVE',N'DUPLICATE_INVOICES_ABOVE',N'NEW_SUPPLY_ABOVE',N'ENROLMENT_CHANGE_BELOW',N'NO_TOUR_SPEND_ABOVE',N'SCORE_DROP_ABOVE',N'DEBT_MATURING_ABOVE',N'PLANS_NOT_SELLING_ABOVE',N'PLANS_SOLD_EARLY_ABOVE',N'CONCESSION_OVER_CAP_ABOVE',N'COLLECTION_RATE_BELOW',N'ROLL_TO_60_ABOVE',N'TURNS_STUCK_ABOVE',N'TURN_FAILURES_ABOVE',N'REPEAT_FAILURES_ABOVE',N'URGENT_ELECTRICAL_ABOVE',N'RESIDENT_REQUESTS_OVERDUE_ABOVE',N'RESIDENT_DISPUTES_ABOVE',N'RESIDENT_LOW_PULSES_ABOVE',N'RESIDENT_URGENT_UNANSWERED_ABOVE',N'LEADS_UNANSWERED_ABOVE',N'RENEWALS_LAPSED_ABOVE',N'RENT_UNBILLED_ABOVE',N'CHECKS_STALE_ABOVE',N'ARRIVALS_UNCONFIRMED_ABOVE',N'DEPOSITS_OVERDUE_ABOVE',N'PAYMENTS_RETURNED_ABOVE',N'ADDONS_UNBILLED_ABOVE',N'STAY_CONFLICTS_ABOVE',N'ARRIVAL_SLOTS_OVER_ABOVE',N'TAX_APPEALS_CLOSING_ABOVE',N'RESERVES_SHORT_ABOVE',N'DILIGENCE_OVERDUE_ABOVE',N'SERVICE_MEASURES_MISSED_ABOVE',N'CONTINUITY_LAPSED_ABOVE',N'ENERGY_FILINGS_OVERDUE_ABOVE',N'LICENCES_EXPIRED_ABOVE',N'UNIT_ISSUES_LATE_ABOVE',N'OPENING_ITEMS_LATE_ABOVE',N'LISTINGS_MISSING_FEES_ABOVE',N'REQUESTS_UNREPLIED_ABOVE',N'PROGRAMME_THIN_ABOVE',N'LOW_REVIEWS_UNANSWERED_ABOVE',N'NETWORK_BREACH_DAYS_ABOVE',N'LIVE_FOBS_ABOVE',N'SERVICE_WORK_LATE_ABOVE',N'URGENT_PART_WAITS_ABOVE',N'LARGE_EVENTS_AHEAD_ABOVE')),
 CONSTRAINT CK_ExceptionRule_Severity CHECK(SeverityCode IN(N'LOW',N'MEDIUM',N'HIGH',N'CRITICAL')));
GO
IF OBJECT_ID(N'app.Exception',N'U') IS NULL CREATE TABLE app.Exception(
 ExceptionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ExceptionCode NVARCHAR(50) NOT NULL,
 ExceptionTypeCode NVARCHAR(40) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 PropertyKey BIGINT NULL, ProjectKey BIGINT NULL, MetricCode NVARCHAR(40) NULL, Title NVARCHAR(180) NOT NULL,
 Description NVARCHAR(1000) NULL, EstimatedExposure DECIMAL(19,4) NULL, CurrencyId BIGINT NULL,
 DetectedAtUtc DATETIME2(3) NOT NULL, ResolvedAtUtc DATETIME2(3) NULL, IsSynthetic BIT NOT NULL DEFAULT(1),
 ExceptionRuleKey BIGINT NULL, PeriodMonthStartDate DATE NULL, ObservedValue DECIMAL(19,4) NULL, ThresholdValue DECIMAL(19,4) NULL,
 CONSTRAINT UQ_AppException_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AppException_Code UNIQUE(ExceptionCode),
 CONSTRAINT FK_AppException_Rule FOREIGN KEY(ExceptionRuleKey) REFERENCES ops.ExceptionRule(ExceptionRuleKey),
 CONSTRAINT FK_AppException_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AppException_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_AppException_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_AppException_Severity CHECK(SeverityCode IN(N'LOW',N'MEDIUM',N'HIGH',N'CRITICAL')),
 CONSTRAINT CK_AppException_Status CHECK(StatusCode IN(N'OPEN',N'IN_PROGRESS',N'RESOLVED',N'DISMISSED')));
GO
IF OBJECT_ID(N'app.ActionItem',N'U') IS NULL CREATE TABLE app.ActionItem(
 ActionItemKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ActionCode NVARCHAR(50) NOT NULL,
 ExceptionKey BIGINT NULL, PropertyKey BIGINT NULL, ProjectKey BIGINT NULL, AssignedToUserKey BIGINT NULL, CreatedByUserKey BIGINT NOT NULL,
 Title NVARCHAR(180) NOT NULL, Description NVARCHAR(1000) NULL, PriorityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL,
 DueDate DATE NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CompletedAtUtc DATETIME2(3) NULL,
 InitiativeCode NVARCHAR(60) NULL, PlanGoal NVARCHAR(200) NULL, ExpectedOutcomeAmount DECIMAL(19,4) NULL, ActualOutcomeAmount DECIMAL(19,4) NULL, OutcomeNote NVARCHAR(500) NULL,
 CONSTRAINT UQ_ActionItem_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ActionItem_Code UNIQUE(ActionCode),
 CONSTRAINT FK_ActionItem_Exception FOREIGN KEY(ExceptionKey) REFERENCES app.Exception(ExceptionKey),
 CONSTRAINT FK_ActionItem_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ActionItem_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_ActionItem_Assignee FOREIGN KEY(AssignedToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ActionItem_Creator FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ActionItem_Priority CHECK(PriorityCode IN(N'LOW',N'MEDIUM',N'HIGH',N'CRITICAL')),
 CONSTRAINT CK_ActionItem_Status CHECK(StatusCode IN(N'OPEN',N'IN_PROGRESS',N'BLOCKED',N'COMPLETED',N'CANCELLED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_AppException_RulePeriod' AND object_id=OBJECT_ID(N'app.Exception')) CREATE UNIQUE INDEX UX_AppException_RulePeriod ON app.Exception(ExceptionRuleKey,PropertyKey,PeriodMonthStartDate) WHERE ExceptionRuleKey IS NOT NULL;
GO
IF OBJECT_ID(N'app.ActionComment',N'U') IS NULL CREATE TABLE app.ActionComment(
 ActionCommentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ActionItemKey BIGINT NOT NULL,
 AppUserKey BIGINT NOT NULL, CommentText NVARCHAR(2000) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ActionComment_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ActionComment_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionComment_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.SavedView',N'U') IS NULL CREATE TABLE app.SavedView(
 SavedViewKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL,
 ViewCode NVARCHAR(60) NOT NULL, ViewName NVARCHAR(120) NOT NULL, ModuleCode NVARCHAR(40) NOT NULL,
 FilterJson NVARCHAR(MAX) NOT NULL, IsShared BIT NOT NULL DEFAULT(0), CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_SavedView_PublicId UNIQUE(PublicId), CONSTRAINT FK_SavedView_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SavedView_Json CHECK(ISJSON(FilterJson)=1));
GO
IF OBJECT_ID(N'app.ReportDefinition',N'U') IS NULL CREATE TABLE app.ReportDefinition(
 ReportDefinitionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL,
 ReportCode NVARCHAR(60) NOT NULL, ReportName NVARCHAR(160) NOT NULL, ModuleCode NVARCHAR(40) NOT NULL,
 DefinitionJson NVARCHAR(MAX) NOT NULL, AudienceCode NVARCHAR(30) NOT NULL DEFAULT N'INTERNAL',
 ApprovalStatusCode NVARCHAR(30) NOT NULL DEFAULT N'DRAFT', CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ReportDefinition_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ReportDefinition_Code UNIQUE(ReportCode),
 CONSTRAINT FK_ReportDefinition_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ReportDefinition_Json CHECK(ISJSON(DefinitionJson)=1));
GO
IF OBJECT_ID(N'app.ReportSchedule',N'U') IS NULL CREATE TABLE app.ReportSchedule(
 ReportScheduleKey BIGINT IDENTITY PRIMARY KEY, ReportDefinitionKey BIGINT NOT NULL, CreatedByUserKey BIGINT NOT NULL, ScheduleCode NVARCHAR(60) NOT NULL,
 FrequencyCode NVARCHAR(20) NOT NULL, TimeZoneCode NVARCHAR(80) NOT NULL, NextRunAtUtc DATETIME2(3) NULL,
 IsEnabled BIT NOT NULL DEFAULT(0), DeliveryModeCode NVARCHAR(30) NOT NULL DEFAULT N'IN_APP',
 LastRunAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ReportSchedule_Code UNIQUE(ScheduleCode),
 CONSTRAINT FK_ReportSchedule_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT FK_ReportSchedule_User FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF COL_LENGTH(N'app.ReportSchedule',N'ExportTypeCode') IS NULL ALTER TABLE app.ReportSchedule ADD ExportTypeCode NVARCHAR(20) NOT NULL CONSTRAINT DF_ReportSchedule_ExportType DEFAULT N'CSV';
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ReportSchedule_Report' AND object_id=OBJECT_ID(N'app.ReportSchedule')) CREATE UNIQUE INDEX UX_ReportSchedule_Report ON app.ReportSchedule(ReportDefinitionKey);
GO
IF OBJECT_ID(N'app.ExportJob',N'U') IS NULL CREATE TABLE app.ExportJob(
 ExportJobKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL,
 ReportDefinitionKey BIGINT NULL, ExportTypeCode NVARCHAR(20) NOT NULL, ExportStatusCode NVARCHAR(30) NOT NULL,
 RequestJson NVARCHAR(MAX) NOT NULL, ResultFileName NVARCHAR(240) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CompletedAtUtc DATETIME2(3) NULL, ExpiresAtUtc DATETIME2(3) NULL, FailureCode NVARCHAR(50) NULL,
 CONSTRAINT UQ_ExportJob_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ExportJob_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ExportJob_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT CK_ExportJob_Json CHECK(ISJSON(RequestJson)=1));
GO

/* COMMENTARY, REPORT DELIVERY AND MEETING PACKS (Phase 16 part E). An annotation is a note by one person anchored to a property, a metric, a month or a report. A property note is seen
   by everyone who can see the property; a note on a metric or month only is portfolio-wide; a note on a report is seen by its owner and its approved recipients (ENT-009, REP-006).
   A report recipient is named by the report's owner and approved by someone else; each scheduled run then queues a job for the recipient, under the recipient's own access, and records a
   delivery (REP-004). A meeting pack is a recurring agenda of in-app views with the meetings held; an action can be linked to the report it follows up (REP-007, REP-008). */
IF OBJECT_ID(N'app.Annotation',N'U') IS NULL CREATE TABLE app.Annotation(
 AnnotationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AuthorUserKey BIGINT NOT NULL, PropertyKey BIGINT NULL, MetricCode NVARCHAR(30) NULL,
 PeriodMonthStartDate DATE NULL, ReportDefinitionKey BIGINT NULL, BodyText NVARCHAR(1000) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, RemovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Annotation_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Annotation_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Annotation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Annotation_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT CK_Annotation_Anchor CHECK(PropertyKey IS NOT NULL OR MetricCode IS NOT NULL OR PeriodMonthStartDate IS NOT NULL OR ReportDefinitionKey IS NOT NULL),
 CONSTRAINT CK_Annotation_Month CHECK(PeriodMonthStartDate IS NULL OR DAY(PeriodMonthStartDate)=1));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Annotation_Property' AND object_id=OBJECT_ID(N'app.Annotation')) CREATE INDEX IX_Annotation_Property ON app.Annotation(PropertyKey,CreatedAtUtc DESC) WHERE RemovedAtUtc IS NULL;
GO
IF OBJECT_ID(N'app.ReportRecipient',N'U') IS NULL CREATE TABLE app.ReportRecipient(
 ReportRecipientKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ReportDefinitionKey BIGINT NOT NULL, RecipientUserKey BIGINT NOT NULL,
 RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'REQUESTED', ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ReportRecipient_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ReportRecipient UNIQUE(ReportDefinitionKey,RecipientUserKey),
 CONSTRAINT FK_ReportRecipient_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT FK_ReportRecipient_Recipient FOREIGN KEY(RecipientUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReportRecipient_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReportRecipient_Approver FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ReportRecipient_Status CHECK(StatusCode IN(N'REQUESTED',N'APPROVED',N'REMOVED')));
GO
IF OBJECT_ID(N'app.ReportDelivery',N'U') IS NULL CREATE TABLE app.ReportDelivery(
 ReportDeliveryKey BIGINT IDENTITY PRIMARY KEY, ReportDefinitionKey BIGINT NOT NULL, RecipientUserKey BIGINT NOT NULL, ExportJobKey BIGINT NOT NULL, ChannelCode NVARCHAR(20) NOT NULL DEFAULT N'IN_APP',
 QueuedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_ReportDelivery_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey),
 CONSTRAINT FK_ReportDelivery_Recipient FOREIGN KEY(RecipientUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReportDelivery_Job FOREIGN KEY(ExportJobKey) REFERENCES app.ExportJob(ExportJobKey),
 CONSTRAINT CK_ReportDelivery_Channel CHECK(ChannelCode IN(N'IN_APP')));
GO
IF OBJECT_ID(N'app.MeetingPack',N'U') IS NULL CREATE TABLE app.MeetingPack(
 MeetingPackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OwnerUserKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, CadenceCode NVARCHAR(20) NOT NULL,
 NextMeetingDate DATE NOT NULL, IsActive BIT NOT NULL DEFAULT(1), CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_MeetingPack_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_MeetingPack_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MeetingPack_Cadence CHECK(CadenceCode IN(N'WEEKLY',N'MONTHLY',N'QUARTERLY')));
GO
IF OBJECT_ID(N'app.MeetingAgendaItem',N'U') IS NULL CREATE TABLE app.MeetingAgendaItem(
 MeetingAgendaItemKey BIGINT IDENTITY PRIMARY KEY, MeetingPackKey BIGINT NOT NULL, Position INT NOT NULL, Title NVARCHAR(160) NOT NULL, ViewRoute NVARCHAR(120) NULL, ReportDefinitionKey BIGINT NULL,
 CONSTRAINT UQ_MeetingAgendaItem UNIQUE(MeetingPackKey,Position),
 CONSTRAINT FK_MeetingAgendaItem_Pack FOREIGN KEY(MeetingPackKey) REFERENCES app.MeetingPack(MeetingPackKey),
 CONSTRAINT FK_MeetingAgendaItem_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey));
GO
IF COL_LENGTH(N'app.MeetingAgendaItem',N'CoveredOn') IS NULL ALTER TABLE app.MeetingAgendaItem ADD CoveredOn DATE NULL;
IF OBJECT_ID(N'app.MeetingHeld',N'U') IS NULL CREATE TABLE app.MeetingHeld(
 MeetingHeldKey BIGINT IDENTITY PRIMARY KEY, MeetingPackKey BIGINT NOT NULL, HeldOn DATE NOT NULL, HeldByUserKey BIGINT NOT NULL, NotesText NVARCHAR(1000) NULL, RecordedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_MeetingHeld_Pack FOREIGN KEY(MeetingPackKey) REFERENCES app.MeetingPack(MeetingPackKey),
 CONSTRAINT FK_MeetingHeld_User FOREIGN KEY(HeldByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.ActionReportLink',N'U') IS NULL CREATE TABLE app.ActionReportLink(
 ActionReportLinkKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, ReportDefinitionKey BIGINT NOT NULL, LinkedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ActionReportLink UNIQUE(ActionItemKey),
 CONSTRAINT FK_ActionReportLink_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionReportLink_Report FOREIGN KEY(ReportDefinitionKey) REFERENCES app.ReportDefinition(ReportDefinitionKey));
GO

/* PARTNERSHIP PACKS, ISSUE LOG AND COMMITMENTS (Phase 16 part E5) */
IF OBJECT_ID(N'app.PartnerPack',N'U') IS NULL CREATE TABLE app.PartnerPack(
 PartnerPackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PartnershipAgreementKey BIGINT NOT NULL, PeriodFromDate DATE NOT NULL, PeriodToDate DATE NOT NULL,
 AgreementVersion NVARCHAR(160) NOT NULL, DueInPeriod INT NOT NULL, CompletedInPeriod INT NOT NULL, OpenCount INT NOT NULL, OverdueCount INT NOT NULL, EvidenceIncompleteCount INT NOT NULL, OpenIssueCount INT NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'DRAFT', GeneratedByUserKey BIGINT NOT NULL, GeneratedAtUtc DATETIME2(3) NOT NULL, ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_PartnerPack_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PartnerPack_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey),
 CONSTRAINT FK_PartnerPack_Generator FOREIGN KEY(GeneratedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_PartnerPack_Approver FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_PartnerPack_Status CHECK(StatusCode IN(N'DRAFT',N'APPROVED')), CONSTRAINT CK_PartnerPack_Period CHECK(PeriodFromDate<=PeriodToDate));
GO
IF OBJECT_ID(N'app.PartnerIssue',N'U') IS NULL CREATE TABLE app.PartnerIssue(
 PartnerIssueKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PartnershipAgreementKey BIGINT NOT NULL, Title NVARCHAR(180) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', RaisedByUserKey BIGINT NOT NULL, RaisedAtUtc DATETIME2(3) NOT NULL, DueDate DATE NULL, ResolvedAtUtc DATETIME2(3) NULL, ResolutionNote NVARCHAR(500) NULL,
 CONSTRAINT UQ_PartnerIssue_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PartnerIssue_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey),
 CONSTRAINT FK_PartnerIssue_RaisedBy FOREIGN KEY(RaisedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_PartnerIssue_Severity CHECK(SeverityCode IN(N'LOW',N'MEDIUM',N'HIGH')), CONSTRAINT CK_PartnerIssue_Status CHECK(StatusCode IN(N'OPEN',N'RESOLVED')),
 CONSTRAINT CK_PartnerIssue_Resolved CHECK((StatusCode=N'OPEN' AND ResolvedAtUtc IS NULL) OR (StatusCode=N'RESOLVED' AND ResolvedAtUtc IS NOT NULL)));
GO
IF OBJECT_ID(N'dw.FactPartnershipCommitment',N'U') IS NULL CREATE TABLE dw.FactPartnershipCommitment(
 PartnershipCommitmentKey BIGINT IDENTITY PRIMARY KEY, PartnershipAgreementKey BIGINT NOT NULL, CommitmentCode NVARCHAR(50) NOT NULL, Description NVARCHAR(180) NOT NULL,
 CommittedAmount DECIMAL(19,4) NOT NULL, DeliveredAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL, DueDate DATE NOT NULL,
 CONSTRAINT UQ_PartnershipCommitment_Code UNIQUE(CommitmentCode),
 CONSTRAINT FK_PartnershipCommitment_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey),
 CONSTRAINT FK_PartnershipCommitment_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId),
 CONSTRAINT CK_PartnershipCommitment_Amounts CHECK(CommittedAmount>0 AND DeliveredAmount>=0 AND DeliveredAmount<=CommittedAmount));
GO

/* PROJECT STAGE GATES AND EVIDENCE (Phase 16 part E6) */
IF OBJECT_ID(N'app.ProjectStageGate',N'U') IS NULL CREATE TABLE app.ProjectStageGate(
 ProjectStageGateKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ProjectKey BIGINT NOT NULL, GateCode NVARCHAR(30) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'PENDING',
 RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, DecisionNote NVARCHAR(500) NULL,
 CONSTRAINT UQ_ProjectStageGate_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ProjectStageGate UNIQUE(ProjectKey,GateCode),
 CONSTRAINT FK_ProjectStageGate_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_ProjectStageGate_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ProjectStageGate_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ProjectStageGate_Code CHECK(GateCode IN(N'FEASIBILITY',N'DESIGN_APPROVAL',N'CONSTRUCTION_START',N'COMPLETION')),
 CONSTRAINT CK_ProjectStageGate_Status CHECK(StatusCode IN(N'PENDING',N'APPROVED',N'REJECTED')));
GO
IF OBJECT_ID(N'app.ProjectGateEvidence',N'U') IS NULL CREATE TABLE app.ProjectGateEvidence(
 ProjectGateEvidenceKey BIGINT IDENTITY PRIMARY KEY, ProjectStageGateKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, ReferenceCode NVARCHAR(80) NOT NULL, AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_ProjectGateEvidence_Gate FOREIGN KEY(ProjectStageGateKey) REFERENCES app.ProjectStageGate(ProjectStageGateKey),
 CONSTRAINT FK_ProjectGateEvidence_User FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO

/* OPERATIONS / METRIC CATALOGUE / AUDIT */
IF OBJECT_ID(N'ops.PipelineRun',N'U') IS NULL CREATE TABLE ops.PipelineRun(
 PipelineRunKey BIGINT IDENTITY PRIMARY KEY, PipelineCode NVARCHAR(80) NOT NULL,
 StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(30) NOT NULL,
 RowsRead BIGINT NOT NULL DEFAULT(0), RowsWritten BIGINT NOT NULL DEFAULT(0), RowsRejected BIGINT NOT NULL DEFAULT(0), ErrorSummary NVARCHAR(1000) NULL,
 CONSTRAINT CK_PipelineRun_Status CHECK(StatusCode IN(N'RUNNING',N'SUCCEEDED',N'PARTIAL',N'FAILED')));
GO
IF OBJECT_ID(N'ops.DatasetRefresh',N'U') IS NULL CREATE TABLE ops.DatasetRefresh(
 DatasetRefreshKey BIGINT IDENTITY PRIMARY KEY, DatasetCode NVARCHAR(80) NOT NULL,
 SourceSystemId BIGINT NOT NULL, PipelineRunKey BIGINT NULL, LastRefreshAtUtc DATETIME2(3) NOT NULL,
 NextExpectedAtUtc DATETIME2(3) NULL, DataStatusCode NVARCHAR(30) NOT NULL, RowsLoaded BIGINT NOT NULL, DataVersion NVARCHAR(40) NOT NULL,
 CONSTRAINT UQ_DatasetRefresh_Dataset UNIQUE(DatasetCode),
 CONSTRAINT FK_DatasetRefresh_Source FOREIGN KEY(SourceSystemId) REFERENCES ref.SourceSystem(SourceSystemId),
 CONSTRAINT FK_DatasetRefresh_Run FOREIGN KEY(PipelineRunKey) REFERENCES ops.PipelineRun(PipelineRunKey),
 CONSTRAINT CK_DatasetRefresh_Status CHECK(DataStatusCode IN(N'CURRENT',N'STALE',N'PARTIAL',N'UNCERTIFIED',N'UNAVAILABLE')));
GO
IF OBJECT_ID(N'ops.DataQualityRule',N'U') IS NULL CREATE TABLE ops.DataQualityRule(
 DataQualityRuleKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(60) NOT NULL,
 DatasetCode NVARCHAR(80) NOT NULL, RuleName NVARCHAR(160) NOT NULL, SeverityCode NVARCHAR(20) NOT NULL,
 RuleDescription NVARCHAR(500) NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_DQRule_Code UNIQUE(RuleCode));
GO
IF OBJECT_ID(N'ops.DataQualityResult',N'U') IS NULL CREATE TABLE ops.DataQualityResult(
 DataQualityResultKey BIGINT IDENTITY PRIMARY KEY, DataQualityRuleKey BIGINT NOT NULL, PipelineRunKey BIGINT NULL, EvaluatedAtUtc DATETIME2(3) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL, FailedRecordCount BIGINT NOT NULL, ResultSummary NVARCHAR(1000) NULL,
 CONSTRAINT FK_DQResult_Rule FOREIGN KEY(DataQualityRuleKey) REFERENCES ops.DataQualityRule(DataQualityRuleKey),
 CONSTRAINT FK_DQResult_Run FOREIGN KEY(PipelineRunKey) REFERENCES ops.PipelineRun(PipelineRunKey));
GO
IF OBJECT_ID(N'ops.MetricDefinition',N'U') IS NULL CREATE TABLE ops.MetricDefinition(
 MetricDefinitionKey BIGINT IDENTITY PRIMARY KEY, MetricCode NVARCHAR(60) NOT NULL,
 MetricName NVARCHAR(140) NOT NULL, DomainCode NVARCHAR(40) NOT NULL, DefinitionText NVARCHAR(1000) NOT NULL,
 FormulaText NVARCHAR(1000) NOT NULL, UnitCode NVARCHAR(30) NOT NULL, AggregationRule NVARCHAR(60) NOT NULL,
 OwnerRoleCode NVARCHAR(50) NOT NULL, CertificationStatusCode NVARCHAR(30) NOT NULL, DefinitionVersion NVARCHAR(20) NOT NULL,
 IsActive BIT NOT NULL DEFAULT(1),
 StewardRoleCode NVARCHAR(50) NOT NULL DEFAULT N'DATA_STEWARD', CustodianRoleCode NVARCHAR(50) NOT NULL DEFAULT N'DATA_ENGINEERING',
 LastReviewedOn DATE NULL, ReviewCycleDays INT NOT NULL DEFAULT(180),
 CONSTRAINT UQ_MetricDefinition_CodeVersion UNIQUE(MetricCode,DefinitionVersion), CONSTRAINT CK_MetricDefinition_Cycle CHECK(ReviewCycleDays BETWEEN 7 AND 730));
GO
IF OBJECT_ID(N'audit.AuditEvent',N'U') IS NULL CREATE TABLE audit.AuditEvent(
 AuditEventKey BIGINT IDENTITY PRIMARY KEY, ActorSubject NVARCHAR(200) NOT NULL,
 EventTypeCode NVARCHAR(60) NOT NULL, ResourceTypeCode NVARCHAR(60) NOT NULL, ResourcePublicId UNIQUEIDENTIFIER NULL,
 OutcomeCode NVARCHAR(30) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CorrelationId UNIQUEIDENTIFIER NOT NULL, MetadataJson NVARCHAR(MAX) NULL,
 CONSTRAINT CK_AuditEvent_Json CHECK(MetadataJson IS NULL OR ISJSON(MetadataJson)=1));
GO

/* FORECAST VERSIONS (Phase 13a). A version is a stored snapshot of a baseline forecast over the author's property scope. DRAFT, REVIEWED, PUBLISHED, SUPERSEDED, DISCARDED;
   a published version is immutable (the trigger below refuses to change its content or to move it anywhere except SUPERSEDED). ScopeSignature is a hash of the
   covered properties' public ids; app.ForecastVersionProperty lists them so a reader can be checked against their own scope. */
IF OBJECT_ID(N'app.ForecastVersion',N'U') IS NULL CREATE TABLE app.ForecastVersion(
 ForecastVersionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ModelCode NVARCHAR(30) NOT NULL, SubjectCode NVARCHAR(40) NOT NULL,
 VersionNumber INT NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'DRAFT', ScopeSignature CHAR(64) NOT NULL, AsOfDate DATE NOT NULL,
 HorizonMonths INT NULL, ResultJson NVARCHAR(MAX) NOT NULL, NoteText NVARCHAR(500) NULL,
 AuthorUserKey BIGINT NOT NULL, ReviewedByUserKey BIGINT NULL, PublishedByUserKey BIGINT NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), ReviewedAtUtc DATETIME2(3) NULL, PublishedAtUtc DATETIME2(3) NULL, SupersededAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ForecastVersion_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_ForecastVersion_Number UNIQUE(ModelCode,SubjectCode,ScopeSignature,VersionNumber),
 CONSTRAINT FK_ForecastVersion_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ForecastVersion_Reviewer FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ForecastVersion_Publisher FOREIGN KEY(PublishedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ForecastVersion_Model CHECK(ModelCode IN(N'LEASING_PACE',N'OCCUPANCY')),
 CONSTRAINT CK_ForecastVersion_Status CHECK(StatusCode IN(N'DRAFT',N'REVIEWED',N'PUBLISHED',N'SUPERSEDED',N'DISCARDED')),
 CONSTRAINT CK_ForecastVersion_Json CHECK(ISJSON(ResultJson)=1));
GO
IF OBJECT_ID(N'app.ForecastVersionProperty',N'U') IS NULL CREATE TABLE app.ForecastVersionProperty(
 ForecastVersionKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT PK_ForecastVersionProperty PRIMARY KEY(ForecastVersionKey,PropertyKey),
 CONSTRAINT FK_ForecastVersionProperty_Version FOREIGN KEY(ForecastVersionKey) REFERENCES app.ForecastVersion(ForecastVersionKey),
 CONSTRAINT FK_ForecastVersionProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
CREATE OR ALTER TRIGGER app.trgForecastVersionImmutable ON app.ForecastVersion AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted d JOIN inserted i ON i.ForecastVersionKey=d.ForecastVersionKey
           WHERE d.StatusCode IN(N'PUBLISHED',N'SUPERSEDED',N'DISCARDED')
             AND (i.ResultJson<>d.ResultJson OR i.ModelCode<>d.ModelCode OR i.SubjectCode<>d.SubjectCode OR i.AsOfDate<>d.AsOfDate OR i.ScopeSignature<>d.ScopeSignature
                  OR i.AuthorUserKey<>d.AuthorUserKey OR i.VersionNumber<>d.VersionNumber
                  OR (i.StatusCode<>d.StatusCode AND NOT(d.StatusCode=N'PUBLISHED' AND i.StatusCode=N'SUPERSEDED'))))
 BEGIN
  THROW 51000,N'A published forecast version is immutable.',1;
 END
END;
GO

/* FORECAST SCENARIOS (Phase 13b). A saved what-if keeps its inputs only, private to its owner; the figures are worked out again from the live baseline whenever it is opened. */
IF OBJECT_ID(N'app.ForecastScenario',N'U') IS NULL CREATE TABLE app.ForecastScenario(
 ForecastScenarioKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, ScenarioName NVARCHAR(120) NOT NULL,
 ParametersJson NVARCHAR(MAX) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ForecastScenario_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ForecastScenario_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ForecastScenario_Json CHECK(ISJSON(ParametersJson)=1));
GO

/* AI USAGE (Phase 14a). One row per assistant request: who, how many tokens, which tools, how it ended. No question text and no answer text is stored. Feeds the per-user and system budgets. */
IF OBJECT_ID(N'ops.AiUsage',N'U') IS NULL CREATE TABLE ops.AiUsage(
 AiUsageKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, UseCaseCode VARCHAR(20) NOT NULL, ModeCode VARCHAR(12) NOT NULL, InputTokens INT NOT NULL DEFAULT 0, OutputTokens INT NOT NULL DEFAULT 0,
 ToolCalls INT NOT NULL DEFAULT 0, OutcomeCode VARCHAR(20) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_AiUsage_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_AiUsage_Mode CHECK(ModeCode IN ('MODEL','OFFLINE')));
GO

/* WINSTON PROPOSAL COUNTS (Winston everywhere, X7). What happened to each kind of proposal on each page each day: offered, confirmed or dismissed. Counts only: no content, no person, no question text. */
IF OBJECT_ID(N'ops.WinstonProposalCount',N'U') IS NULL CREATE TABLE ops.WinstonProposalCount(
 WinstonProposalCountKey BIGINT IDENTITY PRIMARY KEY, CountDate DATE NOT NULL, KindCode VARCHAR(30) NOT NULL, OutcomeCode VARCHAR(12) NOT NULL, PageCode VARCHAR(40) NOT NULL, Total INT NOT NULL,
 CONSTRAINT UQ_WinstonProposalCount UNIQUE(CountDate,KindCode,OutcomeCode,PageCode),
 CONSTRAINT CK_WinstonProposalCount_Outcome CHECK(OutcomeCode IN ('OFFERED','CONFIRMED','DISMISSED')), CONSTRAINT CK_WinstonProposalCount_Total CHECK(Total>=0));
GO

/* WINSTON OUTCOMES (W5). What one person confirmed or dismissed, by proposal kind and day, so a declined or finished kind is not pressed again. No content; rows older than 30 days are deleted on write. */
IF OBJECT_ID(N'app.WinstonOutcome',N'U') IS NULL CREATE TABLE app.WinstonOutcome(
 WinstonOutcomeKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, KindCode VARCHAR(30) NOT NULL, OutcomeCode VARCHAR(12) NOT NULL, OutcomeDate DATE NOT NULL,
 CONSTRAINT FK_WinstonOutcome_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_WinstonOutcome_Outcome CHECK(OutcomeCode IN ('CONFIRMED','DISMISSED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_WinstonOutcome_User' AND object_id=OBJECT_ID(N'app.WinstonOutcome')) CREATE INDEX IX_WinstonOutcome_User ON app.WinstonOutcome(AppUserKey, WinstonOutcomeKey DESC);
GO

/* GOVERNANCE (Phase 16 part C). Freshness classes and dataset ownership (OPS-002, GOV-001), service notices (OPS-003), the assumption register (GOV-003), the business
   glossary (GOV-005) and effective-dated mappings (DAT-008). Every class limit, review cycle and mapping is a starting value an administrator can change. */
IF OBJECT_ID(N'ops.FreshnessClass',N'U') IS NULL CREATE TABLE ops.FreshnessClass(
 FreshnessClassKey BIGINT IDENTITY PRIMARY KEY, ClassCode NVARCHAR(30) NOT NULL, ClassName NVARCHAR(80) NOT NULL, MaxAgeHours INT NOT NULL,
 CONSTRAINT UQ_FreshnessClass_Code UNIQUE(ClassCode), CONSTRAINT CK_FreshnessClass_Hours CHECK(MaxAgeHours BETWEEN 1 AND 87600));
GO
IF OBJECT_ID(N'ops.DatasetGovernance',N'U') IS NULL CREATE TABLE ops.DatasetGovernance(
 DatasetGovernanceKey BIGINT IDENTITY PRIMARY KEY, DatasetCode NVARCHAR(80) NOT NULL, BusinessOwnerRoleCode NVARCHAR(50) NOT NULL, DataStewardRoleCode NVARCHAR(50) NOT NULL,
 TechnicalCustodianRoleCode NVARCHAR(50) NOT NULL, FreshnessClassKey BIGINT NOT NULL, CriticalStaleHours INT NULL,
 CONSTRAINT UQ_DatasetGovernance_Dataset UNIQUE(DatasetCode),
 CONSTRAINT FK_DatasetGovernance_Class FOREIGN KEY(FreshnessClassKey) REFERENCES ops.FreshnessClass(FreshnessClassKey),
 CONSTRAINT CK_DatasetGovernance_Critical CHECK(CriticalStaleHours IS NULL OR CriticalStaleHours BETWEEN 1 AND 87600));
GO
IF OBJECT_ID(N'ops.ServiceNotice',N'U') IS NULL CREATE TABLE ops.ServiceNotice(
 ServiceNoticeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SeverityCode NVARCHAR(20) NOT NULL, Title NVARCHAR(160) NOT NULL,
 Body NVARCHAR(1000) NOT NULL, RunbookCode NVARCHAR(80) NULL, StartsAtUtc DATETIME2(3) NOT NULL, EndsAtUtc DATETIME2(3) NULL, ResolvedAtUtc DATETIME2(3) NULL,
 CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ServiceNotice_PublicId UNIQUE(PublicId), CONSTRAINT FK_ServiceNotice_User FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ServiceNotice_Severity CHECK(SeverityCode IN(N'INFO',N'WARNING',N'INCIDENT')),
 CONSTRAINT CK_ServiceNotice_Dates CHECK(EndsAtUtc IS NULL OR EndsAtUtc>StartsAtUtc));
GO
IF OBJECT_ID(N'ops.Assumption',N'U') IS NULL CREATE TABLE ops.Assumption(
 AssumptionKey BIGINT IDENTITY PRIMARY KEY, AssumptionCode NVARCHAR(30) NOT NULL, AreaCode NVARCHAR(40) NOT NULL, Statement NVARCHAR(600) NOT NULL,
 SourceDocument NVARCHAR(160) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'ASSUMED', OwnerRoleCode NVARCHAR(50) NOT NULL, ReviewedOn DATE NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_Assumption_Code UNIQUE(AssumptionCode), CONSTRAINT CK_Assumption_Status CHECK(StatusCode IN(N'ASSUMED',N'VERIFIED',N'RETIRED')));
GO
IF OBJECT_ID(N'ops.GlossaryTerm',N'U') IS NULL CREATE TABLE ops.GlossaryTerm(
 GlossaryTermKey BIGINT IDENTITY PRIMARY KEY, Term NVARCHAR(80) NOT NULL, Definition NVARCHAR(600) NOT NULL, MetricCode NVARCHAR(60) NULL, Synonyms NVARCHAR(300) NULL,
 CONSTRAINT UQ_GlossaryTerm_Term UNIQUE(Term));
GO
IF OBJECT_ID(N'dw.MappingEntry',N'U') IS NULL CREATE TABLE dw.MappingEntry(
 MappingEntryKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), MappingTypeCode NVARCHAR(20) NOT NULL, SourceCode NVARCHAR(40) NOT NULL,
 SourceValue NVARCHAR(120) NOT NULL, TargetCode NVARCHAR(120) NOT NULL, EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL,
 ApprovalStatusCode NVARCHAR(20) NOT NULL DEFAULT N'APPROVED', CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MappingEntry_PublicId UNIQUE(PublicId),
 CONSTRAINT CK_MappingEntry_Type CHECK(MappingTypeCode IN(N'PROPERTY',N'VENDOR',N'CAMPAIGN',N'STATUS')),
 CONSTRAINT CK_MappingEntry_Approval CHECK(ApprovalStatusCode IN(N'APPROVED',N'PENDING',N'RETIRED')),
 CONSTRAINT CK_MappingEntry_Dates CHECK(EffectiveEndDate IS NULL OR EffectiveEndDate>=EffectiveStartDate));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MappingEntry_Lookup' AND object_id=OBJECT_ID(N'dw.MappingEntry')) CREATE INDEX IX_MappingEntry_Lookup ON dw.MappingEntry(MappingTypeCode,SourceCode,SourceValue) INCLUDE(TargetCode,EffectiveStartDate,EffectiveEndDate,ApprovalStatusCode);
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
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_RefreshToken_UserFamily' AND object_id=OBJECT_ID(N'app.RefreshToken')) CREATE INDEX IX_RefreshToken_UserFamily ON app.RefreshToken(AppUserKey,FamilyPublicId) INCLUDE(UsedAtUtc,RevokedAtUtc,ExpiresAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_User' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_User ON app.UserScopeGrant(AppUserKey,GrantTypeCode,ScopeTypeCode) INCLUDE(OrganizationKey,RegionKey,PropertyKey,OwnershipVehicleKey,ProjectKey,PartnershipAgreementKey,EffectiveStartUtc,EffectiveEndUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AiUsage_UserDate' AND object_id=OBJECT_ID(N'ops.AiUsage')) CREATE INDEX IX_AiUsage_UserDate ON ops.AiUsage(AppUserKey,CreatedAtUtc DESC) INCLUDE(InputTokens,OutputTokens);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DatasetRefresh_Status' AND object_id=OBJECT_ID(N'ops.DatasetRefresh')) CREATE INDEX IX_DatasetRefresh_Status ON ops.DatasetRefresh(DataStatusCode,LastRefreshAtUtc DESC);
GO

/* THE scope definition (ADR-005). Every scoped query joins this function with the signed-in user's internal key, so scope is applied in the WHERE of the
   query itself, never by fetching broadly and filtering in C#. A property is allowed when an ALLOW grant in effect at @AsOfUtc reaches it: directly, through
   its region, through the organization that manages it, through an ownership vehicle that owns it, or through a project or partnership agreement attached to
   it; and no DENY grant (region or property) in effect reaches it. */
CREATE OR ALTER FUNCTION app.fnAllowedProperty(@AppUserKey BIGINT, @AsOfUtc DATETIME2(3))
RETURNS TABLE AS RETURN
WITH ag AS(
  SELECT g.RegionKey,g.PropertyKey,g.OrganizationKey,g.OwnershipVehicleKey,g.ProjectKey,g.PartnershipAgreementKey
  FROM app.UserScopeGrant g
  WHERE g.AppUserKey=@AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.EffectiveStartUtc<=@AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>@AsOfUtc))
SELECT p.PropertyKey
FROM dw.DimProperty p
WHERE p.PropertyKey IN(
   SELECT p2.PropertyKey FROM ag JOIN dw.DimProperty p2 ON p2.RegionKey=ag.RegionKey
   UNION SELECT ag.PropertyKey FROM ag WHERE ag.PropertyKey IS NOT NULL
   UNION SELECT m.PropertyKey FROM ag JOIN dw.BridgePropertyManagement m ON m.OrganizationKey=ag.OrganizationKey
         AND m.EffectiveStartDate<=CAST(@AsOfUtc AS DATE) AND (m.EffectiveEndDate IS NULL OR m.EffectiveEndDate>CAST(@AsOfUtc AS DATE))
   UNION SELECT o.PropertyKey FROM ag JOIN dw.BridgePropertyOwnership o ON o.OwnershipVehicleKey=ag.OwnershipVehicleKey
         AND o.EffectiveStartDate<=CAST(@AsOfUtc AS DATE) AND (o.EffectiveEndDate IS NULL OR o.EffectiveEndDate>CAST(@AsOfUtc AS DATE))
   UNION SELECT pr.PropertyKey FROM ag JOIN dw.DimProject pr ON pr.ProjectKey=ag.ProjectKey
   UNION SELECT a.PropertyKey FROM ag JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ag.PartnershipAgreementKey)
  AND NOT EXISTS(
   SELECT 1 FROM app.UserScopeGrant d
   WHERE d.AppUserKey=@AppUserKey AND d.GrantTypeCode=N'DENY' AND d.EffectiveStartUtc<=@AsOfUtc AND (d.EffectiveEndUtc IS NULL OR d.EffectiveEndUtc>@AsOfUtc)
     AND (d.RegionKey=p.RegionKey OR d.PropertyKey=p.PropertyKey));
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
IF OBJECT_ID(N'dw.AccountMapping',N'U') IS NULL CREATE TABLE dw.AccountMapping(
 AccountMappingKey BIGINT IDENTITY PRIMARY KEY, AccountKey BIGINT NOT NULL, NoiClassCode NVARCHAR(20) NOT NULL,
 ReportingCategoryCode NVARCHAR(40) NOT NULL, IsControllable BIT NOT NULL DEFAULT(0),
 EffectiveStartDate DATE NOT NULL, EffectiveEndDate DATE NULL, ApprovalStatusCode NVARCHAR(20) NOT NULL, ApprovedDate DATE NULL,
 CONSTRAINT FK_AccountMapping_Account FOREIGN KEY(AccountKey) REFERENCES dw.DimAccount(AccountKey),
 CONSTRAINT CK_AccountMapping_Class CHECK(NoiClassCode IN(N'REVENUE',N'CONTRA_REVENUE',N'OPERATING_EXPENSE',N'EXCLUDED')),
 CONSTRAINT CK_AccountMapping_Status CHECK(ApprovalStatusCode IN(N'APPROVED',N'PENDING',N'RETIRED')),
 CONSTRAINT CK_AccountMapping_Dates CHECK(EffectiveEndDate IS NULL OR EffectiveEndDate>=EffectiveStartDate));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_AccountMapping_Open' AND object_id=OBJECT_ID(N'dw.AccountMapping')) CREATE UNIQUE INDEX UX_AccountMapping_Open ON dw.AccountMapping(AccountKey) WHERE EffectiveEndDate IS NULL AND ApprovalStatusCode=N'APPROVED';
GO
IF OBJECT_ID(N'dw.FinancialPeriodStatus',N'U') IS NULL CREATE TABLE dw.FinancialPeriodStatus(
 FinancialPeriodStatusKey BIGINT IDENTITY PRIMARY KEY, PeriodMonthStartDate DATE NOT NULL, PeriodStatusCode NVARCHAR(20) NOT NULL,
 StatusChangedDate DATE NOT NULL, Note NVARCHAR(240) NULL,
 CONSTRAINT UQ_FinancialPeriodStatus_Month UNIQUE(PeriodMonthStartDate),
 CONSTRAINT CK_FinancialPeriodStatus_Status CHECK(PeriodStatusCode IN(N'OPEN',N'PROVISIONAL',N'CLOSED',N'RESTATED')),
 CONSTRAINT CK_FinancialPeriodStatus_Month CHECK(DAY(PeriodMonthStartDate)=1));
GO
CREATE OR ALTER VIEW sem.vwLatestPropertyOccupancy AS
WITH R AS(SELECT s.*,d.DateValue SnapshotDate,ROW_NUMBER() OVER(PARTITION BY s.PropertyKey ORDER BY d.DateValue DESC) rn
          FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey WHERE d.DateValue<=CONVERT(date,SYSUTCDATETIME()))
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
       w.EstimatedCost,w.ActualCost,w.Summary
FROM dw.FactWorkOrder w JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey JOIN dw.DimDate opened ON opened.DateKey=w.OpenedDateKey
WHERE w.StatusCode NOT IN(N'COMPLETED',N'CANCELLED');
GO

/* OCCUPANCY SEMANTIC FUNCTIONS (Phase 3a, OCC-001..007). Internal query surfaces for the API's occupancy store: they return the property's internal key
   (never serialized) so the store can join app.fnAllowedProperty, and they return COUNTS only. Ratios are computed once, in C# (OccupancyCalculator), as a ratio of
   sums at every aggregation level; nothing here averages a percentage. A property with no snapshot on or before the as-of date has no row (unknown, not zero). */
CREATE OR ALTER FUNCTION sem.fnOccupancyInventoryAsOf(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.SnapshotDate,x.TotalBedCapacity,x.RentableBeds,x.OfflineBeds,x.PhysicalOccupiedBeds,x.LeasedBeds,x.AvailableBeds
FROM dw.DimProperty p
CROSS APPLY(SELECT TOP(1) d.DateValue SnapshotDate,s.TotalBedCapacity,s.RentableBeds,s.OfflineBeds,s.PhysicalOccupiedBeds,s.LeasedBeds,s.AvailableBeds
            FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
            WHERE s.PropertyKey=p.PropertyKey AND s.AcademicTermKey IS NULL AND d.DateValue<=@AsOfDate
            ORDER BY d.DateValue DESC)x
WHERE p.IsActive=1;
GO
/* One row per active property whose campus has a term of the given type in the given academic year (one such term per campus, year and type). The pace columns are
   NULL when the property has no pace snapshot on or before the as-of date. */
CREATE OR ALTER FUNCTION sem.fnPreleasingAsOf(@AsOfDate DATE,@AcademicYearKey BIGINT,@TermTypeCode NVARCHAR(20))
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,t.StartDate TermStartDate,x.SnapshotDate PaceSnapshotDate,x.NetLeasedBeds,x.GrossLeasedBeds,x.CancelledBeds
FROM dw.DimProperty p
JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicYearKey=@AcademicYearKey AND t.TermTypeCode=@TermTypeCode
OUTER APPLY(SELECT TOP(1) d.DateValue SnapshotDate,s.NetLeasedBeds,s.GrossLeasedBeds,s.CancelledBeds
            FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
            WHERE s.PropertyKey=p.PropertyKey AND s.AcademicTermKey=t.AcademicTermKey AND d.DateValue<=@AsOfDate
            ORDER BY d.DateValue DESC)x
WHERE p.IsActive=1;
GO
/* LEASING SEMANTIC FUNCTIONS (Phase 3b, LEA-006..012). Same rules as the occupancy functions: internal query surfaces that return the property's internal key
   (never serialized) so the store can join app.fnAllowedProperty, COUNTS only, ratios computed once in C# as ratios of sums. A property with no pace snapshot on
   or before the as-of date still returns its term row with NULL pace columns (unknown, not zero).
   Matched pace-day (docs/03 section 3.3): the prior-year columns come from the same property's term of the same type in the previous academic year, at the SAME
   DaysBeforeTermStart as the current row's latest snapshot; no row at that exact milestone means NULL (no comparison), never the nearest one. */
CREATE OR ALTER FUNCTION sem.fnLeasingPaceAsOf(@AsOfDate DATE,@AcademicYearKey BIGINT,@TermTypeCode NVARCHAR(20))
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,t.StartDate TermStartDate,x.SnapshotDate PaceSnapshotDate,x.DaysBeforeTermStart,x.TargetBeds,p.TargetRentableBeds BasisBeds,
       x.GrossLeasedBeds,x.CancelledBeds,x.NetLeasedBeds,x.ExecutedLeaseCount,
       y.SnapshotDate PriorSnapshotDate,y.NetLeasedBeds PriorNetLeasedBeds,y.TargetBeds PriorTargetBeds
FROM dw.DimProperty p
JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicYearKey=@AcademicYearKey AND t.TermTypeCode=@TermTypeCode
JOIN dw.DimAcademicYear cy ON cy.AcademicYearKey=t.AcademicYearKey
OUTER APPLY(SELECT TOP(1) d.DateValue SnapshotDate,s.DaysBeforeTermStart,s.TargetBeds,s.GrossLeasedBeds,s.CancelledBeds,s.NetLeasedBeds,s.ExecutedLeaseCount
            FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
            WHERE s.PropertyKey=p.PropertyKey AND s.AcademicTermKey=t.AcademicTermKey AND d.DateValue<=@AsOfDate
            ORDER BY d.DateValue DESC)x
OUTER APPLY(SELECT TOP(1) pt.AcademicTermKey FROM dw.DimAcademicTerm pt JOIN dw.DimAcademicYear py ON py.AcademicYearKey=pt.AcademicYearKey
            WHERE pt.CampusKey=t.CampusKey AND pt.TermTypeCode=t.TermTypeCode AND py.StartDate<cy.StartDate
            ORDER BY py.StartDate DESC)prt
OUTER APPLY(SELECT TOP(1) d.DateValue SnapshotDate,s.TargetBeds,s.NetLeasedBeds
            FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
            WHERE s.PropertyKey=p.PropertyKey AND s.AcademicTermKey=prt.AcademicTermKey AND s.DaysBeforeTermStart=x.DaysBeforeTermStart)y
WHERE p.IsActive=1;
GO
/* Every pace snapshot of the term for the year and type, one row per property and milestone. The store keeps the current year's rows up to the as-of date and all of
   the prior year's rows, then matches them by DaysBeforeTermStart. */
CREATE OR ALTER FUNCTION sem.fnLeasingPaceCurve(@AcademicYearKey BIGINT,@TermTypeCode NVARCHAR(20))
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,d.DateValue SnapshotDate,s.DaysBeforeTermStart,s.TargetBeds,p.TargetRentableBeds BasisBeds,s.GrossLeasedBeds,s.CancelledBeds,s.NetLeasedBeds
FROM dw.DimProperty p
JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicYearKey=@AcademicYearKey AND t.TermTypeCode=@TermTypeCode
JOIN dw.FactLeasingPaceSnapshot s ON s.PropertyKey=p.PropertyKey AND s.AcademicTermKey=t.AcademicTermKey
JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
WHERE p.IsActive=1;
GO
/* Mycroft LEAS-004 and its simulator (M6): for each property, the term with the latest pace snapshot on or before the as-of date and that term's latest snapshots, newest first (SnapshotRank 1 is the
   newest), each with the previous year's snapshot of the same term type at the same days before term start. The expected net leased beds are worked out in C# and in the simulator procedure from
   these two figures, so a missing previous-year snapshot gives no expectation (never 0). Internal keys stay inside the server. */
CREATE OR ALTER FUNCTION sem.fnPaceRecent(@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH L AS(SELECT s.PropertyKey,s.AcademicTermKey,MAX(d.DateValue) LastDate
          FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey WHERE d.DateValue<=@AsOfDate GROUP BY s.PropertyKey,s.AcademicTermKey),
T AS(SELECT l.PropertyKey,l.AcademicTermKey,ROW_NUMBER() OVER(PARTITION BY l.PropertyKey ORDER BY l.LastDate DESC) rn FROM L l)
SELECT s.PropertyKey,s.LeasingPaceSnapshotKey,tm.AcademicTermCode TermCode,d.DateValue SnapshotDate,s.DaysBeforeTermStart,s.TargetBeds,s.GrossLeasedBeds,s.CancelledBeds,s.NetLeasedBeds,
       pr.NetLeasedBeds PriorNetLeasedBeds,pr.TargetBeds PriorTargetBeds,
       ROW_NUMBER() OVER(PARTITION BY s.PropertyKey ORDER BY d.DateValue DESC) SnapshotRank
FROM T JOIN dw.FactLeasingPaceSnapshot s ON s.PropertyKey=T.PropertyKey AND s.AcademicTermKey=T.AcademicTermKey
JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey AND d.DateValue<=@AsOfDate
JOIN dw.DimAcademicTerm tm ON tm.AcademicTermKey=s.AcademicTermKey
JOIN dw.DimAcademicYear cy ON cy.AcademicYearKey=tm.AcademicYearKey
OUTER APPLY(SELECT TOP(1) ps.NetLeasedBeds,ps.TargetBeds
            FROM dw.FactLeasingPaceSnapshot ps JOIN dw.DimAcademicTerm pt ON pt.AcademicTermKey=ps.AcademicTermKey JOIN dw.DimAcademicYear py ON py.AcademicYearKey=pt.AcademicYearKey
            WHERE ps.PropertyKey=s.PropertyKey AND pt.CampusKey=tm.CampusKey AND pt.TermTypeCode=tm.TermTypeCode AND py.StartDate<cy.StartDate AND ps.DaysBeforeTermStart=s.DaysBeforeTermStart
            ORDER BY py.StartDate DESC)pr
WHERE T.rn=1;
GO
/* Every operating snapshot (not the term-specific ones) in a date range, one row per property and snapshot date, for the occupancy trend. */
CREATE OR ALTER FUNCTION sem.fnOccupancyTrend(@FromDate DATE,@ToDate DATE)
RETURNS TABLE AS RETURN
SELECT s.PropertyKey,d.DateValue SnapshotDate,s.TotalBedCapacity,s.RentableBeds,s.OfflineBeds,s.PhysicalOccupiedBeds,s.LeasedBeds,s.AvailableBeds
FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
WHERE s.AcademicTermKey IS NULL AND d.DateValue BETWEEN @FromDate AND @ToDate;
GO
/* Funnel counts per property for prospects first inquiring, and applications created, between the two dates (LEA-001, 002, 004, 005). The conversion windows are
   parameters (LeasingParameters in the API: 30 and 60 days, untuned). A cohort member is ELIGIBLE only once its whole window has elapsed at the as-of date;
   converted counts only look inside the window. Applications, not beds; the EXECUTED outcome is the stage event with outcome EXECUTED. */
CREATE OR ALTER FUNCTION sem.fnLeasingFunnel(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@LeadWindowDays INT,@AppWindowDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.UniqueProspects,x.InquiryEvents,x.EligibleProspects,x.ProspectsWithApplication,x.EligibleApplications,x.ApplicationsWithLease,x.ToursCompleted
FROM dw.DimProperty p
CROSS APPLY(SELECT
  (SELECT COUNT(*) FROM dw.FactProspect pr JOIN dw.DimDate d ON d.DateKey=pr.FirstInquiryDateKey
    WHERE pr.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate) UniqueProspects,
  (SELECT COUNT(*) FROM dw.FactLeadEvent e JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
    WHERE e.PropertyKey=p.PropertyKey AND e.EventTypeCode IN(N'WEB_INQUIRY',N'PHONE_INQUIRY') AND d.DateValue BETWEEN @FromDate AND @ToDate) InquiryEvents,
  (SELECT COUNT(*) FROM dw.FactProspect pr JOIN dw.DimDate d ON d.DateKey=pr.FirstInquiryDateKey
    WHERE pr.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=DATEADD(DAY,-@LeadWindowDays,@AsOfDate)) EligibleProspects,
  (SELECT COUNT(*) FROM dw.FactProspect pr JOIN dw.DimDate d ON d.DateKey=pr.FirstInquiryDateKey
    WHERE pr.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=DATEADD(DAY,-@LeadWindowDays,@AsOfDate)
      AND EXISTS(SELECT 1 FROM dw.FactApplication ap JOIN dw.DimDate ad ON ad.DateKey=ap.CreatedDateKey
                 WHERE ap.ProspectKey=pr.ProspectKey AND ad.DateValue<=DATEADD(DAY,@LeadWindowDays,d.DateValue))) ProspectsWithApplication,
  (SELECT COUNT(*) FROM dw.FactApplication ap JOIN dw.DimDate d ON d.DateKey=ap.CreatedDateKey
    WHERE ap.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=DATEADD(DAY,-@AppWindowDays,@AsOfDate)) EligibleApplications,
  (SELECT COUNT(*) FROM dw.FactApplication ap JOIN dw.DimDate d ON d.DateKey=ap.CreatedDateKey
    WHERE ap.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=DATEADD(DAY,-@AppWindowDays,@AsOfDate)
      AND EXISTS(SELECT 1 FROM dw.FactApplicationStageEvent se JOIN dw.DimLeaseStage ls ON ls.LeaseStageKey=se.LeaseStageKey JOIN dw.DimDate sd ON sd.DateKey=se.EventDateKey
                 WHERE se.ApplicationKey=ap.ApplicationKey AND ls.StageCode=N'EXECUTED' AND se.OutcomeCode=N'EXECUTED'
                   AND sd.DateValue<=DATEADD(DAY,@AppWindowDays,d.DateValue))) ApplicationsWithLease,
  (SELECT COUNT(*) FROM dw.FactLeadEvent e JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
    WHERE e.PropertyKey=p.PropertyKey AND e.EventTypeCode=N'TOUR_COMPLETED' AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate) ToursCompleted)x
WHERE p.IsActive=1;
GO
/* One row per COMPLETED stage transition (LEA-013), for applications created between the two dates and completed on or before the as-of date. LEAD runs over every
   stage event of an application before any filter, so a transition is never cut off by the period; the terminal stage has no next event and drops out. Days is
   elapsed seconds / 86400. The API sums Days and counts rows per stage (a ratio of sums) and reads the median and 90th percentile over the same rows. */
CREATE OR ALTER FUNCTION sem.fnApplicationStageTransitions(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH Ev AS(
  SELECT e.ApplicationKey,e.PropertyKey,s.StageCode,s.StageName,CAST(s.StageSequence AS INT) StageSequence,e.EventAtUtc,
         LEAD(e.EventAtUtc) OVER(PARTITION BY e.ApplicationKey ORDER BY s.StageSequence) NextAtUtc
  FROM dw.FactApplicationStageEvent e JOIN dw.DimLeaseStage s ON s.LeaseStageKey=e.LeaseStageKey
  JOIN dw.FactApplication ap ON ap.ApplicationKey=e.ApplicationKey JOIN dw.DimDate cd ON cd.DateKey=ap.CreatedDateKey
  WHERE cd.DateValue BETWEEN @FromDate AND @ToDate)
SELECT ev.PropertyKey,ev.StageCode,ev.StageName,ev.StageSequence,CAST(DATEDIFF(SECOND,ev.EventAtUtc,ev.NextAtUtc)/86400.0 AS DECIMAL(19,6)) Days
FROM Ev ev WHERE ev.NextAtUtc IS NOT NULL AND ev.NextAtUtc<DATEADD(DAY,1,CAST(@AsOfDate AS DATETIME2(3)));
GO
/* The executed lease cohort per property for the term (LEA-015): agreements with an execution date on or before the as-of date (and inside the optional execution
   range), split into MATURE (executed at least @WindowDays before the as-of date, so the whole cancellation window has elapsed) and not yet mature. A mature
   agreement is CANCELLED when a LEASE_CANCELLED event falls inside the window after execution and is already on record at the as-of date. Agreements, not beds;
   the bed counts are reported separately and are never used for the rate. */
CREATE OR ALTER FUNCTION sem.fnLeaseCancellationCohort(@AsOfDate DATE,@AcademicYearKey BIGINT,@TermTypeCode NVARCHAR(20),@ExecutedFrom DATE,@ExecutedTo DATE,@WindowDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.MatureExecuted,x.MatureCancelled,x.ImmatureExecuted,x.MatureExecutedBeds,x.MatureCancelledBeds
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(CASE WHEN f.IsMature=1 THEN 1 END) MatureExecuted,
                   COUNT(CASE WHEN f.IsMature=1 AND f.IsCancelled=1 THEN 1 END) MatureCancelled,
                   COUNT(CASE WHEN f.IsMature=0 THEN 1 END) ImmatureExecuted,
                   CAST(COALESCE(SUM(CASE WHEN f.IsMature=1 THEN f.Beds END),0) AS INT) MatureExecutedBeds,
                   CAST(COALESCE(SUM(CASE WHEN f.IsMature=1 AND f.IsCancelled=1 THEN f.Beds END),0) AS INT) MatureCancelledBeds
            FROM(SELECT CAST(l.AllocatedBedCount AS INT) Beds,
                        CASE WHEN ex.DateValue<=DATEADD(DAY,-@WindowDays,@AsOfDate) THEN 1 ELSE 0 END IsMature,
                        CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseEvent ev JOIN dw.DimDate ed ON ed.DateKey=ev.EventDateKey
                                         WHERE ev.LeaseKey=l.LeaseKey AND ev.EventTypeCode=N'LEASE_CANCELLED'
                                           AND ed.DateValue BETWEEN ex.DateValue AND DATEADD(DAY,@WindowDays,ex.DateValue) AND ed.DateValue<=@AsOfDate)
                             THEN 1 ELSE 0 END IsCancelled
                 FROM dw.FactLeaseAgreement l JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
                 JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey
                 WHERE l.PropertyKey=p.PropertyKey AND t.AcademicYearKey=@AcademicYearKey AND t.TermTypeCode=@TermTypeCode
                   AND ex.DateValue<=@AsOfDate AND ex.DateValue BETWEEN @ExecutedFrom AND @ExecutedTo)f)x
WHERE p.IsActive=1;
GO
/* FINANCE SEMANTIC FUNCTIONS (Phase 9, FIN-001..013 and REV-007, 008, 010). Internal query surfaces for the API's finance store: they return the property's internal
   key (never serialized) so the store can join app.fnAllowedProperty, and they return AMOUNTS only (sums). Every ratio and variance is computed once, in C#
   (FinanceCalculator). Amounts are positive magnitudes; the account's mapped NOI class says whether a row adds to revenue, reduces it (contra) or is an expense.
   The mapping is the APPROVED dw.AccountMapping row in effect on the first day of the month (effective dating); an account without one is NoiClassCode UNMAPPED, which
   the API treats as blocking certification, never as 0 and never silently dropped. */
CREATE OR ALTER FUNCTION sem.fnFinanceActuals(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
SELECT t.PropertyKey,t.MonthStartDate,a.AccountCode,a.AccountName,
       COALESCE(m.NoiClassCode,N'UNMAPPED') NoiClassCode,COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode) CategoryCode,
       COALESCE(m.IsControllable,a.IsControllable) IsControllable,cur.CurrencyCode,SUM(t.Amount) Amount
FROM(SELECT ft.PropertyKey,d.MonthStartDate,ft.AccountKey,ft.CurrencyId,SUM(ft.Amount) Amount
     FROM dw.FactFinancialTransaction ft
     JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey
     WHERE ft.AccountingDateKey BETWEEN (YEAR(@FromMonth)*10000+MONTH(@FromMonth)*100+1) AND (YEAR(EOMONTH(@ToMonth))*10000+MONTH(EOMONTH(@ToMonth))*100+DAY(EOMONTH(@ToMonth)))
       AND d.MonthStartDate BETWEEN @FromMonth AND @ToMonth
     GROUP BY ft.PropertyKey,d.MonthStartDate,ft.AccountKey,ft.CurrencyId)t
JOIN dw.DimAccount a ON a.AccountKey=t.AccountKey
JOIN ref.Currency cur ON cur.CurrencyId=t.CurrencyId
OUTER APPLY(SELECT TOP(1) am.NoiClassCode,am.ReportingCategoryCode,am.IsControllable FROM dw.AccountMapping am
            WHERE am.AccountKey=t.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=t.MonthStartDate
              AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=t.MonthStartDate) ORDER BY am.EffectiveStartDate DESC)m
GROUP BY t.PropertyKey,t.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),
         COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode;
GO
/* The approved budget: for each fiscal year the APPROVED budget version with the highest version number. A month with no budget line has no row (unknown, not 0). */
CREATE OR ALTER FUNCTION sem.fnFinanceBudget(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
SELECT b.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,
       COALESCE(m.NoiClassCode,N'UNMAPPED') NoiClassCode,COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode) CategoryCode,
       COALESCE(m.IsControllable,a.IsControllable) IsControllable,cur.CurrencyCode,pv.PlanVersionCode VersionCode,SUM(b.BudgetAmount) Amount
FROM dw.FactBudgetLine b
JOIN dw.DimDate d ON d.DateKey=b.PeriodDateKey
JOIN dw.DimAccount a ON a.AccountKey=b.AccountKey
JOIN ref.Currency cur ON cur.CurrencyId=b.CurrencyId
JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=b.PlanVersionKey AND pv.PlanTypeCode=N'BUDGET' AND pv.ApprovalStatusCode=N'APPROVED'
 AND pv.VersionNumber=(SELECT MAX(x.VersionNumber) FROM dw.DimPlanVersion x WHERE x.PlanTypeCode=N'BUDGET' AND x.ApprovalStatusCode=N'APPROVED' AND x.FiscalYear=pv.FiscalYear)
OUTER APPLY(SELECT TOP(1) am.NoiClassCode,am.ReportingCategoryCode,am.IsControllable FROM dw.AccountMapping am
            WHERE am.AccountKey=b.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=d.MonthStartDate
              AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=d.MonthStartDate) ORDER BY am.EffectiveStartDate DESC)m
WHERE b.PeriodDateKey BETWEEN (YEAR(@FromMonth)*10000+MONTH(@FromMonth)*100+1) AND (YEAR(EOMONTH(@ToMonth))*10000+MONTH(EOMONTH(@ToMonth))*100+DAY(EOMONTH(@ToMonth))) AND d.MonthStartDate BETWEEN @FromMonth AND @ToMonth
GROUP BY b.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),
         COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode,pv.PlanVersionCode;
GO
/* Mycroft FIN-001 and its simulator (M6): operating expense posted so far in one month (accounting dates up to the as-of date) against that month's approved budget, by property and currency.
   Both sides use the approved account mapping in effect on the first of the month (the same rule as sem.fnFinanceActuals and sem.fnFinanceBudget); a ledger line whose account has no approved
   mapping is counted in UnmappedLines and left out of the actual, never dropped silently. A property with no operating-expense budget for the month has no row (unknown, not 0). */
CREATE OR ALTER FUNCTION sem.fnExpenseMonthToDate(@MonthStart DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT b.PropertyKey,b.CurrencyCode,b.Amount BudgetAmount,COALESCE(x.Amount,0) ActualToDate,COALESCE(x.UnmappedLines,0) UnmappedLines
FROM(SELECT PropertyKey,CurrencyCode,SUM(Amount) Amount FROM sem.fnFinanceBudget(@MonthStart,@MonthStart) WHERE NoiClassCode=N'OPERATING_EXPENSE' GROUP BY PropertyKey,CurrencyCode)b
OUTER APPLY(SELECT SUM(CASE WHEN m.NoiClassCode=N'OPERATING_EXPENSE' THEN ft.Amount END) Amount,SUM(CASE WHEN m.NoiClassCode IS NULL THEN 1 ELSE 0 END) UnmappedLines
            FROM dw.FactFinancialTransaction ft
            JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey AND d.MonthStartDate=@MonthStart AND d.DateValue<=@AsOfDate
            JOIN ref.Currency cur ON cur.CurrencyId=ft.CurrencyId AND cur.CurrencyCode=b.CurrencyCode
            OUTER APPLY(SELECT TOP(1) am.NoiClassCode FROM dw.AccountMapping am
                        WHERE am.AccountKey=ft.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=@MonthStart
                          AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=@MonthStart) ORDER BY am.EffectiveStartDate DESC)m
            WHERE ft.PropertyKey=b.PropertyKey
              AND ft.AccountingDateKey BETWEEN (YEAR(@MonthStart)*10000+MONTH(@MonthStart)*100+DAY(@MonthStart)) AND (YEAR(@AsOfDate)*10000+MONTH(@AsOfDate)*100+DAY(@AsOfDate)))x;
GO
/* The latest forecast: for each fiscal year the forecast version with status CURRENT, else WORKING (highest version number), base case only (no scenario, or BASE). */
CREATE OR ALTER FUNCTION sem.fnFinanceForecast(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
SELECT f.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,
       COALESCE(m.NoiClassCode,N'UNMAPPED') NoiClassCode,COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode) CategoryCode,
       COALESCE(m.IsControllable,a.IsControllable) IsControllable,cur.CurrencyCode,pv.PlanVersionCode VersionCode,SUM(f.ForecastAmount) Amount
FROM dw.FactForecastLine f
JOIN dw.DimDate d ON d.DateKey=f.PeriodDateKey
JOIN dw.DimAccount a ON a.AccountKey=f.AccountKey
JOIN ref.Currency cur ON cur.CurrencyId=f.CurrencyId
JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=f.PlanVersionKey AND pv.PlanTypeCode=N'FORECAST' AND pv.ApprovalStatusCode IN(N'CURRENT',N'WORKING')
 AND pv.PlanVersionKey=(SELECT TOP(1) x.PlanVersionKey FROM dw.DimPlanVersion x WHERE x.PlanTypeCode=N'FORECAST' AND x.ApprovalStatusCode IN(N'CURRENT',N'WORKING') AND x.FiscalYear=pv.FiscalYear
                        ORDER BY CASE x.ApprovalStatusCode WHEN N'CURRENT' THEN 0 ELSE 1 END,x.VersionNumber DESC)
LEFT JOIN dw.DimScenario s ON s.ScenarioKey=f.ScenarioKey
OUTER APPLY(SELECT TOP(1) am.NoiClassCode,am.ReportingCategoryCode,am.IsControllable FROM dw.AccountMapping am
            WHERE am.AccountKey=f.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=d.MonthStartDate
              AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=d.MonthStartDate) ORDER BY am.EffectiveStartDate DESC)m
WHERE f.PeriodDateKey BETWEEN (YEAR(@FromMonth)*10000+MONTH(@FromMonth)*100+1) AND (YEAR(EOMONTH(@ToMonth))*10000+MONTH(EOMONTH(@ToMonth))*100+DAY(EOMONTH(@ToMonth))) AND d.MonthStartDate BETWEEN @FromMonth AND @ToMonth AND (f.ScenarioKey IS NULL OR s.ScenarioCode=N'BASE')
GROUP BY f.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),
         COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode,pv.PlanVersionCode;
GO
/* Receivable balances (REV-007, 008, 010): for each property the latest snapshot on or before the as-of date, one row per aging bucket. Balances are semi-additive:
   one snapshot date per property, never summed across dates. Aggregates only; no resident or lease is named. */
CREATE OR ALTER FUNCTION sem.fnReceivablesAsOf(@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH L AS(SELECT r.PropertyKey,MAX(d.DateValue) SnapshotDate FROM dw.FactReceivableSnapshot r JOIN dw.DimDate d ON d.DateKey=r.SnapshotDateKey WHERE d.DateValue<=@AsOfDate GROUP BY r.PropertyKey)
SELECT r.PropertyKey,l.SnapshotDate,r.AgingBucketCode,cur.CurrencyCode,SUM(r.OpenBalance) OpenBalance,SUM(r.PastDueBalance) PastDueBalance
FROM L l JOIN dw.DimDate d ON d.DateValue=l.SnapshotDate
JOIN dw.FactReceivableSnapshot r ON r.PropertyKey=l.PropertyKey AND r.SnapshotDateKey=d.DateKey
JOIN ref.Currency cur ON cur.CurrencyId=r.CurrencyId
GROUP BY r.PropertyKey,l.SnapshotDate,r.AgingBucketCode,cur.CurrencyCode;
GO
/* FACILITIES SEMANTIC FUNCTIONS (Phase 10a, MNT-001..004, 006..008, OCC-012). Internal query surfaces for the API's facilities store: they return the property's
   internal key (never serialized) so the store can join app.fnAllowedProperty, and they return COUNTS and DAY SUMS only. Every average and rate is computed once,
   in C# (FacilitiesCalculator), as a ratio of sums. A work order is one row of dw.FactWorkOrder, never an event row. The SLA targets (days by priority) are
   parameters (FacilitiesParameters in the API, untuned). A work order is OPEN at the as-of date when it was opened on or before it, is not cancelled, and has no
   completion on or before it. */
CREATE OR ALTER FUNCTION sem.fnWorkOrderBacklog(@AsOfDate DATE,@CriticalDays INT,@HighDays INT,@MediumDays INT,@LowDays INT)
RETURNS TABLE AS RETURN
SELECT w.PropertyKey,w.PriorityCode,
       COUNT(*) OpenCount,
       SUM(a.AgeDays) TotalAgeDays,
       SUM(CASE WHEN a.AgeDays>CASE w.PriorityCode WHEN N'CRITICAL' THEN @CriticalDays WHEN N'HIGH' THEN @HighDays WHEN N'MEDIUM' THEN @MediumDays ELSE @LowDays END THEN 1 ELSE 0 END) OverdueCount,
       SUM(CASE WHEN a.AgeDays<=7 THEN 1 ELSE 0 END) Age0To7,
       SUM(CASE WHEN a.AgeDays BETWEEN 8 AND 14 THEN 1 ELSE 0 END) Age8To14,
       SUM(CASE WHEN a.AgeDays BETWEEN 15 AND 30 THEN 1 ELSE 0 END) Age15To30,
       SUM(CASE WHEN a.AgeDays>30 THEN 1 ELSE 0 END) Age31Plus,
       SUM(CASE WHEN w.StatusCode=N'ON_HOLD' THEN 1 ELSE 0 END) OnHoldCount
FROM dw.FactWorkOrder w
JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey
CROSS APPLY(SELECT DATEDIFF(DAY,od.DateValue,@AsOfDate) AgeDays,(YEAR(@AsOfDate)*10000+MONTH(@AsOfDate)*100+DAY(@AsOfDate)) AsOfKey)a
WHERE w.OpenedDateKey<=a.AsOfKey AND w.StatusCode<>N'CANCELLED' AND (w.CompletedDateKey IS NULL OR w.CompletedDateKey>a.AsOfKey)
GROUP BY w.PropertyKey,w.PriorityCode;
GO
/* Completed work orders (status COMPLETED, completion date between the two dates and on or before the as-of date), per property and priority: how many, how many
   within the SLA target, and the sum of resolution days (completion date less opened date). */
CREATE OR ALTER FUNCTION sem.fnWorkOrderCompletions(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@CriticalDays INT,@HighDays INT,@MediumDays INT,@LowDays INT)
RETURNS TABLE AS RETURN
SELECT w.PropertyKey,w.PriorityCode,
       COUNT(*) CompletedCount,
       SUM(CASE WHEN r.Days<=CASE w.PriorityCode WHEN N'CRITICAL' THEN @CriticalDays WHEN N'HIGH' THEN @HighDays WHEN N'MEDIUM' THEN @MediumDays ELSE @LowDays END THEN 1 ELSE 0 END) OnTimeCount,
       SUM(r.Days) TotalResolutionDays
FROM dw.FactWorkOrder w
JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey
JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
CROSS APPLY(SELECT DATEDIFF(DAY,od.DateValue,cd.DateValue) Days)r
WHERE w.StatusCode=N'COMPLETED' AND cd.DateValue BETWEEN @FromDate AND @ToDate AND cd.DateValue<=@AsOfDate
GROUP BY w.PropertyKey,w.PriorityCode;
GO
/* Unit turns per property (MNT-006..008, OCC-012). READY turns are those with a ready date between the two dates and on or before the as-of date. OPEN turns are
   those started on or before the as-of date and not ready by it; an open turn is OVERDUE when its required-ready date is before the as-of date, and DUE SOON when
   it falls within the horizon after it. Beds come from the unit's bed capacity. Units, not beds, are the turn grain; beds are shown for exposure only. */
CREATE OR ALTER FUNCTION sem.fnUnitTurns(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@HorizonDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.ReadyTurns,x.TotalCycleDays,x.ReadyOnTime,x.TotalTurnCost,x.OpenTurns,x.OpenTurnBeds,x.OverdueOpenTurns,x.OverdueOpenBeds,x.DueSoonTurns,x.DueSoonBeds
FROM dw.DimProperty p
CROSS APPLY(SELECT
  (SELECT COUNT(*) FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate) ReadyTurns,
  (SELECT COALESCE(SUM(DATEDIFF(DAY,sd.DateValue,rd.DateValue)),0) FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey
    WHERE t.PropertyKey=p.PropertyKey AND rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate) TotalCycleDays,
  (SELECT COUNT(*) FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate AND rd.DateValue<=t.RequiredReadyDate) ReadyOnTime,
  (SELECT COALESCE(SUM(t.TurnCost),0) FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate) TotalTurnCost,
  (SELECT COUNT(*) FROM dw.FactUnitTurn t JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate)) OpenTurns,
  (SELECT COALESCE(SUM(u.BedCapacity),0) FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate)) OpenTurnBeds,
  (SELECT COUNT(*) FROM dw.FactUnitTurn t JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate) AND t.RequiredReadyDate<@AsOfDate) OverdueOpenTurns,
  (SELECT COALESCE(SUM(u.BedCapacity),0) FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate) AND t.RequiredReadyDate<@AsOfDate) OverdueOpenBeds,
  (SELECT COUNT(*) FROM dw.FactUnitTurn t JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate)
      AND t.RequiredReadyDate BETWEEN @AsOfDate AND DATEADD(DAY,@HorizonDays,@AsOfDate)) DueSoonTurns,
  (SELECT COALESCE(SUM(u.BedCapacity),0) FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
    WHERE t.PropertyKey=p.PropertyKey AND sd.DateValue<=@AsOfDate AND (rd.DateValue IS NULL OR rd.DateValue>@AsOfDate)
      AND t.RequiredReadyDate BETWEEN @AsOfDate AND DATEADD(DAY,@HorizonDays,@AsOfDate)) DueSoonBeds)x
WHERE p.IsActive=1;
GO
/* One row per ready turn (same selection as fnUnitTurns) with its cycle days, so the API can take the median and 90th percentile (MNT-006). */
CREATE OR ALTER FUNCTION sem.fnTurnCycleDays(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT t.PropertyKey,DATEDIFF(DAY,sd.DateValue,rd.DateValue) Days
FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey
WHERE rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate;
GO
/* MARKETING SEMANTIC FUNCTION (Phase 10b, MKT-001..005). One row per property and lead source (channel) with spend in the period and the outcomes ATTRIBUTED to that
   source by FIRST-SOURCE attribution: a prospect belongs to the lead source it was recorded with, and its applications and executed leases follow it. Spend is
   dated by spend date; prospects by first inquiry date; applications by created date; executed leases are those applications with an EXECUTED outcome on or before the
   as-of date. The cohorts are NOT lagged against spend and recent applications have had little time to convert, so cost per lease is understated in volume and
   overstated in cost for the latest weeks. Counts and amounts only; the ratios are computed in C# (MarketingCalculator). */
CREATE OR ALTER FUNCTION sem.fnMarketingChannels(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,ls.LeadSourceCode,ls.LeadSourceName,ls.ChannelGroupCode,cur.CurrencyCode,
       COALESCE(sp.Spend,0) Spend,COALESCE(pr.Prospects,0) Prospects,COALESCE(ev.InquiryEvents,0) InquiryEvents,COALESCE(ap.Applications,0) Applications,COALESCE(ap.Leases,0) Leases
FROM dw.DimProperty p CROSS JOIN dw.DimLeadSource ls
CROSS JOIN(SELECT TOP(1) CurrencyCode FROM ref.Currency WHERE CurrencyCode=N'USD')cur
OUTER APPLY(SELECT SUM(m.SpendAmount) Spend FROM dw.FactMarketingSpend m JOIN dw.DimDate d ON d.DateKey=m.SpendDateKey JOIN ref.Currency c ON c.CurrencyId=m.CurrencyId
            WHERE m.PropertyKey=p.PropertyKey AND m.LeadSourceKey=ls.LeadSourceKey AND c.CurrencyCode=cur.CurrencyCode AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate)sp
OUTER APPLY(SELECT COUNT(*) Prospects FROM dw.FactProspect x JOIN dw.DimDate d ON d.DateKey=x.FirstInquiryDateKey
            WHERE x.PropertyKey=p.PropertyKey AND x.LeadSourceKey=ls.LeadSourceKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate)pr
OUTER APPLY(SELECT COUNT(*) InquiryEvents FROM dw.FactLeadEvent e JOIN dw.FactProspect x ON x.ProspectKey=e.ProspectKey JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
            WHERE e.PropertyKey=p.PropertyKey AND x.LeadSourceKey=ls.LeadSourceKey AND e.EventTypeCode IN(N'WEB_INQUIRY',N'PHONE_INQUIRY') AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate)ev
OUTER APPLY(SELECT COUNT(*) Applications,SUM(f.IsLease) Leases
            FROM(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactApplicationStageEvent se JOIN dw.DimLeaseStage st ON st.LeaseStageKey=se.LeaseStageKey JOIN dw.DimDate sd ON sd.DateKey=se.EventDateKey
                                         WHERE se.ApplicationKey=a.ApplicationKey AND st.StageCode=N'EXECUTED' AND se.OutcomeCode=N'EXECUTED' AND sd.DateValue<=@AsOfDate) THEN 1 ELSE 0 END IsLease
                 FROM dw.FactApplication a JOIN dw.FactProspect x ON x.ProspectKey=a.ProspectKey JOIN dw.DimDate d ON d.DateKey=a.CreatedDateKey
                 WHERE a.PropertyKey=p.PropertyKey AND x.LeadSourceKey=ls.LeadSourceKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate)f)ap
WHERE p.IsActive=1;
GO
/* RESTRICTED SCOPES (Phase 12). Capital projects, partnership agreements and ownership vehicles are confidential: they are reached only through a grant of their OWN
   scope type (PROJECT, PARTNERSHIP, OWNERSHIP_VEHICLE), never through a region, property or organization grant and never through portfolio access. app.fnAllowedProperty
   lets such a grant reach the property for ordinary analytics (ADR-005); these functions are the other direction: ordinary access never reaches the restricted record.
   A DENY on the record's property or region still wins. Joined by the stores with the signed-in user's internal key; the keys are never serialized. */
CREATE OR ALTER FUNCTION app.fnAllowedProject(@AppUserKey BIGINT, @AsOfUtc DATETIME2(3))
RETURNS TABLE AS RETURN
SELECT pr.ProjectKey
FROM dw.DimProject pr
LEFT JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey
WHERE EXISTS(SELECT 1 FROM app.UserScopeGrant g
             WHERE g.AppUserKey=@AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.ScopeTypeCode=N'PROJECT' AND g.ProjectKey=pr.ProjectKey
               AND g.EffectiveStartUtc<=@AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>@AsOfUtc))
  AND NOT EXISTS(SELECT 1 FROM app.UserScopeGrant d
             WHERE d.AppUserKey=@AppUserKey AND d.GrantTypeCode=N'DENY' AND d.EffectiveStartUtc<=@AsOfUtc AND (d.EffectiveEndUtc IS NULL OR d.EffectiveEndUtc>@AsOfUtc)
               AND (d.ProjectKey=pr.ProjectKey OR d.PropertyKey=pr.PropertyKey OR d.RegionKey=p.RegionKey));
GO
CREATE OR ALTER FUNCTION app.fnAllowedAgreement(@AppUserKey BIGINT, @AsOfUtc DATETIME2(3))
RETURNS TABLE AS RETURN
SELECT a.PartnershipAgreementKey
FROM dw.FactPartnershipAgreement a
JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey
WHERE EXISTS(SELECT 1 FROM app.UserScopeGrant g
             WHERE g.AppUserKey=@AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.ScopeTypeCode=N'PARTNERSHIP' AND g.PartnershipAgreementKey=a.PartnershipAgreementKey
               AND g.EffectiveStartUtc<=@AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>@AsOfUtc))
  AND NOT EXISTS(SELECT 1 FROM app.UserScopeGrant d
             WHERE d.AppUserKey=@AppUserKey AND d.GrantTypeCode=N'DENY' AND d.EffectiveStartUtc<=@AsOfUtc AND (d.EffectiveEndUtc IS NULL OR d.EffectiveEndUtc>@AsOfUtc)
               AND (d.PropertyKey=p.PropertyKey OR d.RegionKey=p.RegionKey));
GO
CREATE OR ALTER FUNCTION app.fnAllowedVehicle(@AppUserKey BIGINT, @AsOfUtc DATETIME2(3))
RETURNS TABLE AS RETURN
SELECT v.OwnershipVehicleKey
FROM dw.DimOwnershipVehicle v
WHERE EXISTS(SELECT 1 FROM app.UserScopeGrant g
             WHERE g.AppUserKey=@AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.ScopeTypeCode=N'OWNERSHIP_VEHICLE' AND g.OwnershipVehicleKey=v.OwnershipVehicleKey
               AND g.EffectiveStartUtc<=@AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>@AsOfUtc));
GO
/* Capital project money at the as-of date, per project: the approved budget, and the cost lines dated on or before it: spent (ACTUAL, APPROVED), committed
   (COMMITMENT, APPROVED) and pending change requests (PENDING_CHANGE, PENDING; never counted as approved). Amounts only; the variances are computed in C#. */
CREATE OR ALTER FUNCTION sem.fnCapitalProjects(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT pr.ProjectKey,pr.PropertyKey,pr.ProjectTypeCode,pr.ProjectStatusCode,pr.BaselineStartDate,pr.BaselineEndDate,pr.ApprovedBudget,cur.CurrencyCode,
       ISNULL(c.SpentCost,0) SpentCost,ISNULL(c.CommittedCost,0) CommittedCost,ISNULL(c.PendingChange,0) PendingChange
FROM dw.DimProject pr
JOIN ref.Currency cur ON cur.CurrencyId=pr.CurrencyId
OUTER APPLY(SELECT SUM(CASE WHEN f.CostTypeCode=N'ACTUAL' AND f.CostStatusCode=N'APPROVED' THEN f.CostAmount END) SpentCost,
                   SUM(CASE WHEN f.CostTypeCode=N'COMMITMENT' AND f.CostStatusCode=N'APPROVED' THEN f.CostAmount END) CommittedCost,
                   SUM(CASE WHEN f.CostTypeCode=N'PENDING_CHANGE' AND f.CostStatusCode=N'PENDING' THEN f.CostAmount END) PendingChange
            FROM dw.FactCapitalProjectCost f JOIN dw.DimDate d ON d.DateKey=f.CostDateKey
            WHERE f.ProjectKey=pr.ProjectKey AND d.DateValue<=@AsOfDate)c;
GO
/* Milestones per project at the as-of date. A milestone is complete when its actual date is on or before the as-of date; an actual date after it is hidden (the milestone
   was still open then). */
CREATE OR ALTER FUNCTION sem.fnProjectMilestones(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT m.ProjectKey,m.MilestoneCode,m.MilestoneName,m.BaselineDate,m.ForecastDate,
       CASE WHEN m.ActualDate<=@AsOfDate THEN m.ActualDate END ActualDate,m.MilestoneStatusCode,m.IsCritical
FROM dw.FactProjectMilestone m;
GO
/* Asset management reference data (Phase 12 close-out). ALL of it is synthetic and illustrative: underwriting NOI, asset-plan milestones, internal value estimates, debt service
   and measured project benefit are made up for the demonstration and stand for nothing real. Property-grain tables are scoped through app.fnAllowedProperty like every other
   property fact; the project benefit is reached only through app.fnAllowedProject. */
IF OBJECT_ID(N'dw.FactUnderwritingNoi',N'U') IS NULL CREATE TABLE dw.FactUnderwritingNoi(
 UnderwritingNoiKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, VersionCode NVARCHAR(40) NOT NULL,
 VersionTypeCode NVARCHAR(20) NOT NULL CONSTRAINT CK_UnderwritingNoi_Type CHECK(VersionTypeCode IN(N'ORIGINAL',N'REFORECAST')),
 MonthStartDate DATE NOT NULL, NoiAmount DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_UnderwritingNoi UNIQUE(PropertyKey,VersionCode,MonthStartDate),
 CONSTRAINT FK_UnderwritingNoi_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UnderwritingNoi_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactAssetPlanMilestone',N'U') IS NULL CREATE TABLE dw.FactAssetPlanMilestone(
 AssetPlanMilestoneKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MilestoneCode NVARCHAR(50) NOT NULL, MilestoneName NVARCHAR(160) NOT NULL,
 DueDate DATE NOT NULL, CompletedDate DATE NULL,
 CONSTRAINT UQ_AssetPlanMilestone UNIQUE(PropertyKey,MilestoneCode),
 CONSTRAINT FK_AssetPlanMilestone_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'dw.FactPropertyValuation',N'U') IS NULL CREATE TABLE dw.FactPropertyValuation(
 PropertyValuationKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, ValuationDate DATE NOT NULL, ValueAmount DECIMAL(19,4) NOT NULL,
 ValuationSourceCode NVARCHAR(30) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_PropertyValuation UNIQUE(PropertyKey,ValuationDate),
 CONSTRAINT FK_PropertyValuation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_PropertyValuation_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactDebtService',N'U') IS NULL CREATE TABLE dw.FactDebtService(
 DebtServiceKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LoanCode NVARCHAR(40) NOT NULL, MonthStartDate DATE NOT NULL,
 InterestAmount DECIMAL(19,4) NOT NULL, PrincipalAmount DECIMAL(19,4) NOT NULL, ReplacementReserve DECIMAL(19,4) NOT NULL, CurrencyId BIGINT NOT NULL,
 CONSTRAINT UQ_DebtService UNIQUE(PropertyKey,LoanCode,MonthStartDate),
 CONSTRAINT FK_DebtService_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DebtService_Currency FOREIGN KEY(CurrencyId) REFERENCES ref.Currency(CurrencyId));
GO
IF OBJECT_ID(N'dw.FactProjectBenefit',N'U') IS NULL CREATE TABLE dw.FactProjectBenefit(
 ProjectBenefitKey BIGINT IDENTITY PRIMARY KEY, ProjectKey BIGINT NOT NULL, BaselineAnnualNoi DECIMAL(19,4) NOT NULL, MeasuredAnnualNoi DECIMAL(19,4) NOT NULL,
 MeasuredThroughDate DATE NOT NULL, CONSTRAINT UQ_ProjectBenefit UNIQUE(ProjectKey,MeasuredThroughDate),
 CONSTRAINT FK_ProjectBenefit_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
GO
/* The ORIGINAL underwriting NOI by property and month. A REFORECAST version is kept separate and never replaces the original (AST-002). */
CREATE OR ALTER FUNCTION sem.fnUnderwritingNoi(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
SELECT u.PropertyKey,u.MonthStartDate,u.VersionCode,cur.CurrencyCode,u.NoiAmount
FROM dw.FactUnderwritingNoi u JOIN ref.Currency cur ON cur.CurrencyId=u.CurrencyId
WHERE u.VersionTypeCode=N'ORIGINAL' AND u.MonthStartDate BETWEEN @FromMonth AND @ToMonth;
GO
/* Asset-plan milestones per property: due in the period (and on or before the as-of date) and how many of those were completed on or before the as-of date (AST-003). A completion
   after the as-of date is hidden: the milestone was still open then. Counts only. */
CREATE OR ALTER FUNCTION sem.fnAssetPlanMilestones(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT m.PropertyKey,
       SUM(CASE WHEN m.DueDate BETWEEN @FromDate AND @ToDate AND m.DueDate<=@AsOfDate THEN 1 ELSE 0 END) DueInPeriod,
       SUM(CASE WHEN m.DueDate BETWEEN @FromDate AND @ToDate AND m.DueDate<=@AsOfDate AND m.CompletedDate<=@AsOfDate THEN 1 ELSE 0 END) CompletedInPeriod
FROM dw.FactAssetPlanMilestone m GROUP BY m.PropertyKey;
GO
/* Each property's latest value estimate on or before the as-of date (AST-005). */
CREATE OR ALTER FUNCTION sem.fnPropertyValuationAsOf(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT v.PropertyKey,v.ValuationDate,v.ValuationSourceCode,cur.CurrencyCode,v.ValueAmount
FROM dw.FactPropertyValuation v JOIN ref.Currency cur ON cur.CurrencyId=v.CurrencyId
WHERE v.ValuationDate=(SELECT MAX(x.ValuationDate) FROM dw.FactPropertyValuation x WHERE x.PropertyKey=v.PropertyKey AND x.ValuationDate<=@AsOfDate);
GO
/* Debt service and the replacement reserve by property and month, summed over a property's loans (AST-006). */
CREATE OR ALTER FUNCTION sem.fnDebtService(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
SELECT d.PropertyKey,d.MonthStartDate,cur.CurrencyCode,SUM(d.InterestAmount+d.PrincipalAmount) DebtService,SUM(d.ReplacementReserve) ReplacementReserve
FROM dw.FactDebtService d JOIN ref.Currency cur ON cur.CurrencyId=d.CurrencyId
WHERE d.MonthStartDate BETWEEN @FromMonth AND @ToMonth
GROUP BY d.PropertyKey,d.MonthStartDate,cur.CurrencyCode;
GO
/* Measured benefit and invested capital of COMPLETE capital projects whose benefit was measured on or before the as-of date (AST-004). Invested capital is the approved actual cost
   to the as-of date, as in sem.fnCapitalProjects. */
CREATE OR ALTER FUNCTION sem.fnProjectReturns(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT pr.ProjectKey,pr.PropertyKey,b.BaselineAnnualNoi,b.MeasuredAnnualNoi,b.MeasuredThroughDate,cur.CurrencyCode,ISNULL(c.SpentCost,0) InvestedCapital
FROM dw.DimProject pr
JOIN dw.FactProjectBenefit b ON b.ProjectKey=pr.ProjectKey AND b.MeasuredThroughDate<=@AsOfDate
JOIN ref.Currency cur ON cur.CurrencyId=pr.CurrencyId
OUTER APPLY(SELECT SUM(f.CostAmount) SpentCost FROM dw.FactCapitalProjectCost f JOIN dw.DimDate d ON d.DateKey=f.CostDateKey
            WHERE f.ProjectKey=pr.ProjectKey AND f.CostTypeCode=N'ACTUAL' AND f.CostStatusCode=N'APPROVED' AND d.DateValue<=@AsOfDate)c
WHERE pr.ProjectStatusCode=N'COMPLETE' AND b.MeasuredThroughDate=(SELECT MAX(x.MeasuredThroughDate) FROM dw.FactProjectBenefit x WHERE x.ProjectKey=pr.ProjectKey AND x.MeasuredThroughDate<=@AsOfDate);
GO
/* Partnership obligations per agreement (Phase 12). An obligation is COMPLETE only when its status is COMPLETE or ACCEPTED AND its evidence status is COMPLETE or ACCEPTED: finished
   work without its evidence does not count (P3-001). Due-in-period counts obligations due between the two dates and on or before the as-of date. OPEN is every obligation not complete;
   OVERDUE is open and due before the as-of date; DUE SOON is open and due from the as-of date through the horizon (starting value, untuned). Counts only. */
CREATE OR ALTER FUNCTION sem.fnPartnershipObligations(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@HorizonDays INT)
RETURNS TABLE AS RETURN
SELECT o.PartnershipAgreementKey,
       SUM(CASE WHEN o.DueDate BETWEEN @FromDate AND @ToDate AND o.DueDate<=@AsOfDate THEN 1 ELSE 0 END) DueInPeriod,
       SUM(CASE WHEN o.DueDate BETWEEN @FromDate AND @ToDate AND o.DueDate<=@AsOfDate AND k.IsComplete=1 THEN 1 ELSE 0 END) CompletedInPeriod,
       SUM(CASE WHEN k.IsComplete=0 THEN 1 ELSE 0 END) OpenCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.DueDate<@AsOfDate THEN 1 ELSE 0 END) OverdueCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.DueDate>=@AsOfDate AND o.DueDate<=DATEADD(DAY,@HorizonDays,@AsOfDate) THEN 1 ELSE 0 END) DueSoonCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.EvidenceStatusCode NOT IN(N'COMPLETE',N'ACCEPTED') THEN 1 ELSE 0 END) EvidenceIncompleteCount
FROM dw.FactPartnershipObligation o
CROSS APPLY(SELECT CASE WHEN o.ObligationStatusCode IN(N'COMPLETE',N'ACCEPTED') AND o.EvidenceStatusCode IN(N'COMPLETE',N'ACCEPTED') THEN 1 ELSE 0 END IsComplete)k
GROUP BY o.PartnershipAgreementKey;
GO
/* Ownership position per vehicle at the as-of date (Phase 12 part 4): the latest commitment snapshot dated on or before it (committed and contributed), the distributions dated on or
   before it, and the date of that snapshot. A vehicle with no snapshot yet is still returned, with NULL committed and contributed (no value, never 0). Amounts only; the ratios are computed in C#. */
CREATE OR ALTER FUNCTION sem.fnOwnershipPosition(@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT v.OwnershipVehicleKey,c.AsOfDate ReportedAsOf,c.CommittedAmount,c.ContributedAmount,cur.CurrencyCode,
       ISNULL(d.IncomeDistributed,0) IncomeDistributed,ISNULL(d.CapitalDistributed,0) CapitalDistributed
FROM dw.DimOwnershipVehicle v
OUTER APPLY(SELECT TOP(1) x.AsOfDate,x.CommittedAmount,x.ContributedAmount,x.CurrencyId FROM dw.FactOwnershipCommitment x
            WHERE x.OwnershipVehicleKey=v.OwnershipVehicleKey AND x.AsOfDate<=@AsOfDate ORDER BY x.AsOfDate DESC)c
LEFT JOIN ref.Currency cur ON cur.CurrencyId=c.CurrencyId
OUTER APPLY(SELECT SUM(CASE WHEN y.DistributionTypeCode=N'INCOME' THEN y.DistributionAmount ELSE 0 END) IncomeDistributed,
                   SUM(CASE WHEN y.DistributionTypeCode=N'CAPITAL' THEN y.DistributionAmount ELSE 0 END) CapitalDistributed
            FROM dw.FactOwnershipDistribution y WHERE y.OwnershipVehicleKey=v.OwnershipVehicleKey AND y.DistributionDate<=@AsOfDate)d;
GO
/* Legal obligations per vehicle (Phase 12 part 4). Complete only when status AND evidence are each COMPLETE or ACCEPTED (same rule as partnership obligations). Due-to-date counts the
   obligations due on or before the as-of date; OPEN is every obligation not complete; OVERDUE is open and due before the as-of date; DUE SOON is open and due from the as-of date through
   the horizon (starting value, untuned). Counts only. */
CREATE OR ALTER FUNCTION sem.fnLegalObligations(@AsOfDate DATE,@HorizonDays INT)
RETURNS TABLE AS RETURN
SELECT o.OwnershipVehicleKey,
       SUM(CASE WHEN o.DueDate<=@AsOfDate THEN 1 ELSE 0 END) DueToDate,
       SUM(CASE WHEN o.DueDate<=@AsOfDate AND k.IsComplete=1 THEN 1 ELSE 0 END) CompletedToDate,
       SUM(CASE WHEN k.IsComplete=0 THEN 1 ELSE 0 END) OpenCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.DueDate<@AsOfDate THEN 1 ELSE 0 END) OverdueCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.DueDate>=@AsOfDate AND o.DueDate<=DATEADD(DAY,@HorizonDays,@AsOfDate) THEN 1 ELSE 0 END) DueSoonCount,
       SUM(CASE WHEN k.IsComplete=0 AND o.EvidenceStatusCode NOT IN(N'COMPLETE',N'ACCEPTED') THEN 1 ELSE 0 END) EvidenceIncompleteCount
FROM dw.FactLegalObligation o
CROSS APPLY(SELECT CASE WHEN o.ObligationStatusCode IN(N'COMPLETE',N'ACCEPTED') AND o.EvidenceStatusCode IN(N'COMPLETE',N'ACCEPTED') THEN 1 ELSE 0 END IsComplete)k
GROUP BY o.OwnershipVehicleKey;
GO
/* Phase 12.5 part A: renewals and rent. A renewal cohort row is a cumulative snapshot of one cohort, so the latest row on or before the as-of date is the
   cohort as it stood; the property's latest cohort is the one reported. A cohort is MATURE when its snapshot is at least @MaturityDays old (REN-009). */
CREATE OR ALTER FUNCTION sem.fnRenewalCohorts(@AsOfDate DATE,@MaturityDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,
  CASE WHEN e.RenewalEventKey IS NULL THEN 0 ELSE 1 END HasCohort,
  CASE WHEN e.RenewalEventKey IS NOT NULL AND DATEADD(DAY,@MaturityDays,e.EventDate)<=@AsOfDate THEN 1 ELSE 0 END IsMature,
  COALESCE(e.EligibleBeds,0) EligibleBeds, COALESCE(e.OffersSentBeds,0) OffersSentBeds, COALESCE(e.AcceptedBeds,0) AcceptedBeds,
  COALESCE(e.ExecutedRenewalBeds,0) ExecutedRenewalBeds, COALESCE(e.DeclinedBeds,0) DeclinedBeds, COALESCE(e.PendingBeds,0) PendingBeds
FROM dw.DimProperty p
OUTER APPLY(SELECT TOP(1) r.RenewalEventKey,r.EligibleBeds,r.OffersSentBeds,r.AcceptedBeds,r.ExecutedRenewalBeds,r.DeclinedBeds,r.PendingBeds,d.DateValue EventDate
            FROM dw.FactRenewalEvent r JOIN dw.DimDate d ON d.DateKey=r.EventDateKey
            WHERE r.PropertyKey=p.PropertyKey AND d.DateValue<=@AsOfDate
            ORDER BY d.DateValue DESC,r.RenewalEventKey DESC) e;
GO
/* Contractual rent. In-force leases: executed on or before the as-of date, not cancelled, and running on it; the monthly rent is the lease's (a unit lease carries
   the unit's rent and its allocated beds). Period charges: scheduled base rent and concession rows dated in the period (and on or before the as-of date) for leases
   executed by the as-of date and not cancelled; bed-months are the allocated beds of each base-rent row. Contractual only: recognised revenue is the finance domain. */
CREATE OR ALTER FUNCTION sem.fnLeaseRent(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,cu.CurrencyCode,x.InForceLeases,x.InForceBeds,x.InForceMonthlyRent,y.ScheduledRent,y.Concessions,y.BedMonths
FROM dw.DimProperty p
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
CROSS APPLY(SELECT COUNT(*) InForceLeases,COALESCE(SUM(CAST(l.AllocatedBedCount AS INT)),0) InForceBeds,COALESCE(SUM(l.ContractualMonthlyRent),0) InForceMonthlyRent
            FROM dw.FactLeaseAgreement l
            JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey JOIN dw.DimDate sd ON sd.DateKey=l.LeaseStartDateKey JOIN dw.DimDate ed ON ed.DateKey=l.LeaseEndDateKey
            WHERE l.PropertyKey=p.PropertyKey AND l.LeaseStatusCode<>N'CANCELLED' AND ex.DateValue<=@AsOfDate AND sd.DateValue<=@AsOfDate AND ed.DateValue>=@AsOfDate) x
CROSS APPLY(SELECT
    COALESCE(SUM(CASE WHEN c.ChargeTypeCode=N'BASE_RENT' THEN c.ChargeAmount ELSE 0 END),0) ScheduledRent,
    COALESCE(SUM(CASE WHEN c.IsConcession=1 THEN c.ChargeAmount ELSE 0 END),0) Concessions,
    COALESCE(SUM(CASE WHEN c.ChargeTypeCode=N'BASE_RENT' THEN CAST(l.AllocatedBedCount AS INT) ELSE 0 END),0) BedMonths
            FROM dw.FactLeaseChargeSchedule c
            JOIN dw.FactLeaseAgreement l ON l.LeaseKey=c.LeaseKey
            JOIN dw.DimDate cd ON cd.DateKey=c.ChargeDateKey JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
            WHERE l.PropertyKey=p.PropertyKey AND l.LeaseStatusCode<>N'CANCELLED' AND ex.DateValue<=@AsOfDate
              AND cd.DateValue BETWEEN @FromDate AND @ToDate AND cd.DateValue<=@AsOfDate) y;
GO
/* Phase 12.5 part B: occupancy and leasing leftovers. Counts and sums only; the ratios are computed in C#. */
/* OCC-008: beds on non-cancelled leases that END within the horizon after the as-of date. This is PROJECTED lease expiration only: the data holds no move-out notices, so a confirmed
   notice is not separated from it. */
CREATE OR ALTER FUNCTION sem.fnExpectedVacancy(@AsOfDate DATE,@HorizonDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.ExpiringLeases,x.ExpiringBeds
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) ExpiringLeases,COALESCE(SUM(CAST(l.AllocatedBedCount AS INT)),0) ExpiringBeds
            FROM dw.FactLeaseAgreement l
            JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey JOIN dw.DimDate ed ON ed.DateKey=l.LeaseEndDateKey
            WHERE l.PropertyKey=p.PropertyKey AND l.LeaseStatusCode NOT IN(N'CANCELLED',N'OFFERED') AND ex.DateValue<=@AsOfDate
              AND ed.DateValue>@AsOfDate AND ed.DateValue<=DATEADD(DAY,@HorizonDays,@AsOfDate)) x;
GO
/* OCC-010 and OCC-011: unit turns whose required-ready date fell in the period and on or before the as-of date (the due population), the beds they hold (unit bed capacity),
   how many were ready on time, and the cycle days of the turns that became ready in the period. */
CREATE OR ALTER FUNCTION sem.fnTurnReadiness(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.DueTurns,x.DueBeds,x.ReadyOnTimeTurns,x.ReadyOnTimeBeds,y.ReadyTurns,y.TotalCycleDays
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) DueTurns,COALESCE(SUM(CAST(u.BedCapacity AS INT)),0) DueBeds,
    COALESCE(SUM(CASE WHEN rd.DateValue IS NOT NULL AND rd.DateValue<=@AsOfDate AND rd.DateValue<=t.RequiredReadyDate THEN 1 ELSE 0 END),0) ReadyOnTimeTurns,
    COALESCE(SUM(CASE WHEN rd.DateValue IS NOT NULL AND rd.DateValue<=@AsOfDate AND rd.DateValue<=t.RequiredReadyDate THEN CAST(u.BedCapacity AS INT) ELSE 0 END),0) ReadyOnTimeBeds
            FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
            WHERE t.PropertyKey=p.PropertyKey AND t.RequiredReadyDate BETWEEN @FromDate AND @ToDate AND t.RequiredReadyDate<=@AsOfDate) x
CROSS APPLY(SELECT COUNT(*) ReadyTurns,COALESCE(SUM(DATEDIFF(DAY,sd.DateValue,rd.DateValue)),0) TotalCycleDays
            FROM dw.FactUnitTurn t JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey
            WHERE t.PropertyKey=p.PropertyKey AND rd.DateValue BETWEEN @FromDate AND @ToDate AND rd.DateValue<=@AsOfDate) y;
GO
/* OCC-013: occupied and rentable beds summed over the monthly operating snapshots dated in the period (on or before the as-of date). Monthly snapshots stand in for bed-days:
   the ratio is occupied bed-months over rentable bed-months, not a daily count. */
CREATE OR ALTER FUNCTION sem.fnInventoryUtilization(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.Snapshots,x.OccupiedBeds,x.RentableBeds
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) Snapshots,COALESCE(SUM(CAST(s.PhysicalOccupiedBeds AS BIGINT)),0) OccupiedBeds,COALESCE(SUM(CAST(s.RentableBeds AS BIGINT)),0) RentableBeds
            FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
            WHERE s.PropertyKey=p.PropertyKey AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate) x;
GO
/* LEA-014: applications still open at the as-of date (created on or before it, not decided or ended on or before it) with the days since their latest stage event on or before it
   (the creation date when none), and how many are older than @AgingDays. */
CREATE OR ALTER FUNCTION sem.fnOpenApplications(@AsOfDate DATE,@AgingDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.OpenApplications,x.TotalAgeDays,x.OverAgingCount
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) OpenApplications,COALESCE(SUM(k.AgeDays),0) TotalAgeDays,COALESCE(SUM(CASE WHEN k.AgeDays>@AgingDays THEN 1 ELSE 0 END),0) OverAgingCount
            FROM dw.FactApplication a JOIN dw.DimDate cd ON cd.DateKey=a.CreatedDateKey
            LEFT JOIN dw.DimDate dd ON dd.DateKey=a.DecisionDateKey
            CROSS APPLY(SELECT DATEDIFF(DAY,COALESCE((SELECT MAX(sd.DateValue) FROM dw.FactApplicationStageEvent e JOIN dw.DimDate sd ON sd.DateKey=e.EventDateKey
                                                      WHERE e.ApplicationKey=a.ApplicationKey AND sd.DateValue<=@AsOfDate),cd.DateValue),@AsOfDate) AgeDays) k
            WHERE a.PropertyKey=p.PropertyKey AND cd.DateValue<=@AsOfDate AND (dd.DateValue IS NULL OR dd.DateValue>@AsOfDate)
              AND a.ApplicationStatusCode NOT IN(N'APPROVED',N'WITHDRAWN',N'DECLINED',N'DENIED',N'CANCELLED',N'EXECUTED')) x;
GO
/* LEA-019: first responses on inquiry events dated in the period (on or before the as-of date): the count and the sum of minutes; calendar minutes only, business hours are not recorded. */
CREATE OR ALTER FUNCTION sem.fnLeadResponse(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.Responses,x.TotalMinutes
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) Responses,COALESCE(SUM(CAST(e.ResponseMinutes AS BIGINT)),0) TotalMinutes
            FROM dw.FactLeadEvent e JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
            WHERE e.PropertyKey=p.PropertyKey AND e.ResponseMinutes IS NOT NULL AND e.EventTypeCode IN(N'WEB_INQUIRY',N'PHONE_INQUIRY')
              AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate) x;
GO
CREATE OR ALTER FUNCTION sem.fnLeadResponseMinutes(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT e.PropertyKey,e.ResponseMinutes Minutes
FROM dw.FactLeadEvent e JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
WHERE e.ResponseMinutes IS NOT NULL AND e.EventTypeCode IN(N'WEB_INQUIRY',N'PHONE_INQUIRY') AND d.DateValue BETWEEN @FromDate AND @ToDate AND d.DateValue<=@AsOfDate;
GO
/* LEA-020: the cohort is the prospects whose lead window (@WindowDays from the first inquiry) ENDED in the period (on or before the as-of date), so every prospect in it is mature.
   Converted = a distinct such prospect with a non-cancelled lease executed within the window. Prospects whose window is still open at the as-of date are counted apart (ImmatureProspects). */
CREATE OR ALTER FUNCTION sem.fnLeadToLease(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@WindowDays INT)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,x.MatureProspects,x.ConvertedProspects,y.ImmatureProspects
FROM dw.DimProperty p
CROSS APPLY(SELECT COUNT(*) MatureProspects,COALESCE(SUM(m.Converted),0) ConvertedProspects
            FROM(SELECT CASE WHEN EXISTS(
                    SELECT 1 FROM dw.FactLeaseAgreement l JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
                    WHERE l.ProspectKey=pr.ProspectKey AND l.LeaseStatusCode<>N'CANCELLED' AND ex.DateValue>=fd.DateValue AND ex.DateValue<=DATEADD(DAY,@WindowDays,fd.DateValue)) THEN 1 ELSE 0 END Converted
                 FROM dw.FactProspect pr JOIN dw.DimDate fd ON fd.DateKey=pr.FirstInquiryDateKey
                 WHERE pr.PropertyKey=p.PropertyKey AND DATEADD(DAY,@WindowDays,fd.DateValue) BETWEEN @FromDate AND @ToDate AND DATEADD(DAY,@WindowDays,fd.DateValue)<=@AsOfDate) m) x
CROSS APPLY(SELECT COUNT(*) ImmatureProspects
            FROM dw.FactProspect pr JOIN dw.DimDate fd ON fd.DateKey=pr.FirstInquiryDateKey
            WHERE pr.PropertyKey=p.PropertyKey AND fd.DateValue<=@AsOfDate AND DATEADD(DAY,@WindowDays,fd.DateValue)>@AsOfDate) y;
GO
/* Phase 12.5 part C: exception and action measures. Status is the latest recorded one (there is no status history table); the first response to an exception is its first status-change audit event. */
CREATE OR ALTER FUNCTION sem.fnExceptionActivity(@FromDate DATE,@ToDate DATE,@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PropertyKey,cu.CurrencyCode,x.OpenExceptions,x.OpenWithExposure,x.OpenExposure,y.AcknowledgedCount,y.AcknowledgeMinutes,z.ResolvedCount,z.ResolveMinutes,w.OpenActionsWithDue,w.OverdueActions
FROM dw.DimProperty p
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
CROSS APPLY(SELECT COUNT(*) OpenExceptions,
    COALESCE(SUM(CASE WHEN q.EstimatedExposure IS NOT NULL AND q.SameCurrency=1 THEN 1 ELSE 0 END),0) OpenWithExposure,
    COALESCE(SUM(CASE WHEN q.SameCurrency=1 THEN q.EstimatedExposure ELSE 0 END),0) OpenExposure
            FROM(SELECT e.EstimatedExposure,CASE WHEN e.CurrencyId IS NULL OR e.CurrencyId=p.CurrencyId THEN 1 ELSE 0 END SameCurrency
                 FROM app.Exception e
                 WHERE e.PropertyKey=p.PropertyKey AND e.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND CAST(e.DetectedAtUtc AS DATE)<=@AsOfDate) q) x
CROSS APPLY(SELECT COUNT(*) AcknowledgedCount,COALESCE(SUM(CAST(DATEDIFF(MINUTE,e.DetectedAtUtc,a.FirstAt) AS BIGINT)),0) AcknowledgeMinutes
            FROM app.Exception e
            CROSS APPLY(SELECT MIN(v.OccurredAtUtc) FirstAt FROM audit.AuditEvent v
                        WHERE v.ResourceTypeCode=N'EXCEPTION' AND v.ResourcePublicId=e.PublicId AND v.EventTypeCode=N'EXCEPTION_STATUS_CHANGED' AND v.OccurredAtUtc>=e.DetectedAtUtc) a
            WHERE e.PropertyKey=p.PropertyKey AND a.FirstAt IS NOT NULL AND CAST(e.DetectedAtUtc AS DATE) BETWEEN @FromDate AND @ToDate AND CAST(a.FirstAt AS DATE)<=@AsOfDate) y
CROSS APPLY(SELECT COUNT(*) ResolvedCount,COALESCE(SUM(CAST(DATEDIFF(MINUTE,e.DetectedAtUtc,e.ResolvedAtUtc) AS BIGINT)),0) ResolveMinutes
            FROM app.Exception e
            WHERE e.PropertyKey=p.PropertyKey AND e.StatusCode=N'RESOLVED' AND e.ResolvedAtUtc IS NOT NULL AND e.ResolvedAtUtc>=e.DetectedAtUtc
              AND CAST(e.ResolvedAtUtc AS DATE) BETWEEN @FromDate AND @ToDate AND CAST(e.ResolvedAtUtc AS DATE)<=@AsOfDate) z
CROSS APPLY(SELECT COUNT(*) OpenActionsWithDue,COALESCE(SUM(CASE WHEN a.DueDate<@AsOfDate THEN 1 ELSE 0 END),0) OverdueActions
            FROM app.ActionItem a
            WHERE a.PropertyKey=p.PropertyKey AND a.StatusCode IN(N'OPEN',N'IN_PROGRESS',N'BLOCKED') AND a.DueDate IS NOT NULL AND CAST(a.CreatedAtUtc AS DATE)<=@AsOfDate) w;
GO
/* Phase 12.5 part D: expenses and vendors. Vendor spend is the actual cost of work orders completed in the period (the only place a vendor is recorded against cost); counts and sums only. */
CREATE OR ALTER FUNCTION sem.fnVendorSpend(@FromDate DATE,@ToDate DATE,@AsOfDate DATE,@CriticalDays INT,@HighDays INT,@MediumDays INT,@LowDays INT)
RETURNS TABLE AS RETURN
SELECT w.PropertyKey,v.VendorCode,v.VendorName,v.VendorCategoryCode,cu.CurrencyCode,
       COUNT(*) CompletedCount,
       SUM(CASE WHEN r.Days<=CASE w.PriorityCode WHEN N'CRITICAL' THEN @CriticalDays WHEN N'HIGH' THEN @HighDays WHEN N'MEDIUM' THEN @MediumDays ELSE @LowDays END THEN 1 ELSE 0 END) OnTimeCount,
       SUM(COALESCE(w.ActualCost,0)) SpendAmount
FROM dw.FactWorkOrder w
JOIN dw.DimVendor v ON v.VendorKey=w.VendorKey
JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey
JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
CROSS APPLY(SELECT DATEDIFF(DAY,od.DateValue,cd.DateValue) Days)r
WHERE w.StatusCode=N'COMPLETED' AND cd.DateValue BETWEEN @FromDate AND @ToDate AND cd.DateValue<=@AsOfDate
GROUP BY w.PropertyKey,v.VendorCode,v.VendorName,v.VendorCategoryCode,cu.CurrencyCode;
GO
/* EXP-006 and EXP-008: controllable operating expense against budget, utilities per rentable bed-month, for the CLOSED (or restated) months between the two month starts only. Months not
   closed are left out and counted by the caller. Amounts are in the property's currency; rentable bed-months are the monthly snapshot rentable beds of those months. */
CREATE OR ALTER FUNCTION sem.fnExpenseControl(@FromMonth DATE,@ToMonth DATE)
RETURNS TABLE AS RETURN
WITH M AS(SELECT s.PeriodMonthStartDate MonthStart FROM dw.FinancialPeriodStatus s
          WHERE s.PeriodMonthStartDate BETWEEN @FromMonth AND @ToMonth AND s.PeriodStatusCode IN(N'CLOSED',N'RESTATED')),
Act AS(SELECT x.PropertyKey,SUM(CASE WHEN x.IsControllable=1 THEN x.Amount ELSE 0 END) ControllableActual,SUM(CASE WHEN x.CategoryCode=N'UTILITIES' THEN x.Amount ELSE 0 END) UtilityActual
       FROM sem.fnFinanceActuals(@FromMonth,@ToMonth) x JOIN M ON M.MonthStart=x.MonthStartDate
       WHERE x.NoiClassCode=N'OPERATING_EXPENSE' GROUP BY x.PropertyKey),
Bud AS(SELECT x.PropertyKey,SUM(x.Amount) ControllableBudget
       FROM sem.fnFinanceBudget(@FromMonth,@ToMonth) x JOIN M ON M.MonthStart=x.MonthStartDate
       WHERE x.NoiClassCode=N'OPERATING_EXPENSE' AND x.IsControllable=1 GROUP BY x.PropertyKey),
Beds AS(SELECT s.PropertyKey,SUM(CAST(s.RentableBeds AS BIGINT)) RentableBedMonths
        FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey JOIN M ON M.MonthStart=d.MonthStartDate GROUP BY s.PropertyKey)
SELECT p.PropertyKey,cu.CurrencyCode,COALESCE(a.ControllableActual,0) ControllableActual,COALESCE(b.ControllableBudget,0) ControllableBudget,COALESCE(a.UtilityActual,0) UtilityActual,
       COALESCE(s.RentableBedMonths,0) RentableBedMonths,(SELECT COUNT(*) FROM M) ClosedMonths
FROM dw.DimProperty p JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
LEFT JOIN Act a ON a.PropertyKey=p.PropertyKey LEFT JOIN Bud b ON b.PropertyKey=p.PropertyKey LEFT JOIN Beds s ON s.PropertyKey=p.PropertyKey;
GO
/* =====================================================================================================================================
   EXPANSION BATCH 1 (docs/data-and-review-expansion-plan.md, R1 to R3). New tables only, so an existing database takes them by running this script
   again and then the new seed files (db/seed/02 to 04). dw holds seeded records; app holds what people manage.
   ===================================================================================================================================== */
/* R1: actions that more than one person works. The accountable owner stays app.ActionItem.AssignedToUserKey. */
IF OBJECT_ID(N'app.ActionDetail',N'U') IS NULL CREATE TABLE app.ActionDetail(
 ActionItemKey BIGINT NOT NULL, ActionKindCode NVARCHAR(30) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT PK_ActionDetail PRIMARY KEY(ActionItemKey),
 CONSTRAINT FK_ActionDetail_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT CK_ActionDetail_Kind CHECK(ActionKindCode IN(N'GENERAL',N'COLLECTIONS',N'TURN',N'PRICING',N'MAINTENANCE',N'VENDOR',N'DATA')));
GO
IF OBJECT_ID(N'app.ActionParticipant',N'U') IS NULL CREATE TABLE app.ActionParticipant(
 ActionParticipantKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, ParticipantRoleCode NVARCHAR(20) NOT NULL,
 AddedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ActionParticipant_Person UNIQUE(ActionItemKey,AppUserKey),
 CONSTRAINT FK_ActionParticipant_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionParticipant_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ActionParticipant_Role CHECK(ParticipantRoleCode IN(N'HELPER',N'WATCHER')));
GO
IF OBJECT_ID(N'app.ActionChecklistItem',N'U') IS NULL CREATE TABLE app.ActionChecklistItem(
 ActionChecklistItemKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ActionItemKey BIGINT NOT NULL,
 ItemText NVARCHAR(200) NOT NULL, IsDone BIT NOT NULL DEFAULT(0), DoneByUserKey BIGINT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ActionChecklistItem_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ActionChecklistItem_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionChecklistItem_Done FOREIGN KEY(DoneByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.ActionActivity',N'U') IS NULL CREATE TABLE app.ActionActivity(
 ActionActivityKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, ActivityCode NVARCHAR(30) NOT NULL,
 Detail NVARCHAR(300) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_ActionActivity_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionActivity_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* R2: pricing. A floor plan is named by property and FloorPlanCode, so it needs no public id of its own. */
IF OBJECT_ID(N'dw.FactRateCard',N'U') IS NULL CREATE TABLE dw.FactRateCard(
 RateCardKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, FloorPlanKey BIGINT NOT NULL, AcademicYearKey BIGINT NOT NULL,
 MonthlyRatePerBed DECIMAL(19,4) NOT NULL, EffectiveFromDate DATE NOT NULL,
 CONSTRAINT UQ_RateCard UNIQUE(FloorPlanKey,AcademicYearKey,EffectiveFromDate),
 CONSTRAINT FK_RateCard_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_RateCard_Plan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey),
 CONSTRAINT FK_RateCard_Year FOREIGN KEY(AcademicYearKey) REFERENCES dw.DimAcademicYear(AcademicYearKey));
GO
IF OBJECT_ID(N'dw.FactMarketComp',N'U') IS NULL CREATE TABLE dw.FactMarketComp(
 MarketCompKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CompCode NVARCHAR(30) NOT NULL, CompName NVARCHAR(120) NOT NULL,
 BedroomCount TINYINT NOT NULL, MonthlyRatePerBed DECIMAL(19,4) NOT NULL, SurveyedDate DATE NOT NULL, DistanceMiles DECIMAL(5,2) NOT NULL,
 CONSTRAINT UQ_MarketComp UNIQUE(PropertyKey,CompCode,BedroomCount,SurveyedDate),
 CONSTRAINT FK_MarketComp_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.RateChange',N'U') IS NULL CREATE TABLE app.RateChange(
 RateChangeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, FloorPlanKey BIGINT NOT NULL,
 AcademicYearKey BIGINT NOT NULL, CurrentRate DECIMAL(19,4) NOT NULL, ProposedRate DECIMAL(19,4) NOT NULL, ReasonCode NVARCHAR(30) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL, RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_RateChange_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_RateChange_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_RateChange_Plan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey),
 CONSTRAINT FK_RateChange_Year FOREIGN KEY(AcademicYearKey) REFERENCES dw.DimAcademicYear(AcademicYearKey),
 CONSTRAINT FK_RateChange_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_RateChange_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_RateChange_Status CHECK(StatusCode IN(N'PENDING',N'APPROVED',N'REJECTED',N'WITHDRAWN')),
 CONSTRAINT CK_RateChange_Rates CHECK(CurrentRate>0 AND ProposedRate>0),
 CONSTRAINT CK_RateChange_SecondPerson CHECK(StatusCode=N'WITHDRAWN' OR DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_RateChange_Pending' AND object_id=OBJECT_ID(N'app.RateChange')) CREATE UNIQUE INDEX UX_RateChange_Pending ON app.RateChange(FloorPlanKey,AcademicYearKey) WHERE StatusCode=N'PENDING';
GO
IF OBJECT_ID(N'app.ConcessionProgram',N'U') IS NULL CREATE TABLE app.ConcessionProgram(
 ConcessionProgramKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, FloorPlanKey BIGINT NULL,
 ProgramName NVARCHAR(120) NOT NULL, AmountPerBed DECIMAL(19,4) NOT NULL, BedCap INT NOT NULL, BedsUsed INT NOT NULL DEFAULT(0),
 StartDate DATE NOT NULL, EndDate DATE NULL, StatusCode NVARCHAR(20) NOT NULL, CreatedByUserKey BIGINT NOT NULL,
 CONSTRAINT UQ_Concession_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Concession_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Concession_Plan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey),
 CONSTRAINT FK_Concession_User FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Concession_Status CHECK(StatusCode IN(N'ACTIVE',N'ENDED')),
 CONSTRAINT CK_Concession_Amounts CHECK(AmountPerBed>0 AND BedCap>0 AND BedsUsed>=0));
GO
/* R2: resident accounts and collections. An account is a code and a unit, never a person's name. */
IF OBJECT_ID(N'dw.DimResidentAccount',N'U') IS NULL CREATE TABLE dw.DimResidentAccount(
 ResidentAccountKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AccountCode NVARCHAR(40) NOT NULL,
 PropertyKey BIGINT NOT NULL, UnitKey BIGINT NOT NULL, LeaseKey BIGINT NOT NULL, HasGuarantor BIT NOT NULL,
 CONSTRAINT UQ_ResidentAccount_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ResidentAccount_Code UNIQUE(AccountCode),
 CONSTRAINT FK_ResidentAccount_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ResidentAccount_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_ResidentAccount_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey));
GO

/* CAMPUS LIVING (CL2). A resident is an app user in the RESIDENT access domain (one permission family, LIVING.*) linked to one resident account, so the account's property,
   unit and lease are the resident's own. A demonstration resident stores their lease dates and milestones as day offsets from today (IsDemo = 1), so the story stays in its
   lease phase however long the database sits; a real resident stores dates. The lease phase is never stored: the API resolves it from these (Domain/LivingStageRules.cs).
   LastSeenStageCode is the phase the resident last saw, so the API can flag a phase change. No living endpoint takes a resident id: app.fnResidentSelf is the only way in. */
IF OBJECT_ID(N'app.ResidentProfile',N'U') IS NULL CREATE TABLE app.ResidentProfile(
 ResidentProfileKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, ResidentAccountKey BIGINT NOT NULL,
 IsDemo BIT NOT NULL DEFAULT(0), LeaseStartDate DATE NULL, LeaseEndDate DATE NULL, MoveInDate DATE NULL,
 LeaseStartOffsetDays INT NULL, LeaseEndOffsetDays INT NULL, MoveInOffsetDays INT NULL, LastSeenStageCode NVARCHAR(20) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentProfile_User UNIQUE(AppUserKey), CONSTRAINT UQ_ResidentProfile_Account UNIQUE(ResidentAccountKey),
 CONSTRAINT FK_ResidentProfile_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ResidentProfile_Account FOREIGN KEY(ResidentAccountKey) REFERENCES dw.DimResidentAccount(ResidentAccountKey),
 CONSTRAINT CK_ResidentProfile_Timeline CHECK(
   (IsDemo=1 AND LeaseStartOffsetDays IS NOT NULL AND LeaseEndOffsetDays IS NOT NULL AND MoveInOffsetDays IS NOT NULL AND LeaseStartDate IS NULL AND LeaseEndDate IS NULL AND MoveInDate IS NULL)
   OR (IsDemo=0 AND LeaseStartDate IS NOT NULL AND LeaseEndDate IS NOT NULL AND MoveInDate IS NOT NULL AND LeaseStartOffsetDays IS NULL AND LeaseEndOffsetDays IS NULL AND MoveInOffsetDays IS NULL)),
 CONSTRAINT CK_ResidentProfile_Stage CHECK(LastSeenStageCode IS NULL OR LastSeenStageCode IN(N'PRE_ARRIVAL',N'MOVE_IN',N'DAILY',N'COMMUNITY',N'RENEWAL',N'MOVE_OUT')));
GO

/* THE CAMPUS APPS (CE4, docs/campus-ecosystem-plan.md). A person's base identity (app.AppUser) grants nothing by itself: what they may see in Campus Family, Crew, Leasing or Connect
   comes from an explicit, time-bound relationship (app.Relationship), each with its source and who granted it. An organization is a vendor company or a university partner.
   An invitation is how a relationship is offered before the person has an account, and a consent grant is a resident's own choice to share a topic with one person; both are
   used by the Campus Family steps (FAM1, FAM4), and nothing is sent anywhere. No internal key leaves the API; the public ids are the PublicId columns. */
IF OBJECT_ID(N'app.Organization',N'U') IS NULL CREATE TABLE app.Organization(
 OrganizationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationTypeCode NVARCHAR(20) NOT NULL,
 OrganizationName NVARCHAR(160) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'ACTIVE', CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_Organization_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Organization_Name UNIQUE(OrganizationName),
 CONSTRAINT CK_Organization_Type CHECK(OrganizationTypeCode IN(N'VENDOR',N'UNIVERSITY')),
 CONSTRAINT CK_Organization_Status CHECK(StatusCode IN(N'ACTIVE',N'SUSPENDED',N'EXPIRED')));
GO
IF OBJECT_ID(N'app.Relationship',N'U') IS NULL CREATE TABLE app.Relationship(
 RelationshipKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, ProductCode NVARCHAR(20) NOT NULL,
 RelationshipCode NVARCHAR(40) NOT NULL, OrganizationKey BIGINT NULL, ResidentProfileKey BIGINT NULL,
 StartUtc DATETIME2(3) NOT NULL, EndUtc DATETIME2(3) NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'ACTIVE', SourceCode NVARCHAR(40) NOT NULL,
 GrantedByUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 PurposeText NVARCHAR(200) NULL, EndsAtMoveIn BIT NOT NULL CONSTRAINT DF_Relationship_EndsAtMoveIn DEFAULT(0),
 CONSTRAINT UQ_Relationship_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Relationship_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Relationship_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_Relationship_Resident FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_Relationship_GrantedBy FOREIGN KEY(GrantedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Relationship_Product CHECK(ProductCode IN(N'family',N'crew',N'leasing',N'connect',N'living')),
 CONSTRAINT CK_Relationship_Status CHECK(StatusCode IN(N'ACTIVE',N'REVOKED',N'EXPIRED')),
 CONSTRAINT CK_Relationship_Dates CHECK(EndUtc IS NULL OR EndUtc>StartUtc),
 /* A family relationship is about one resident, a crew or connect relationship about one organization, and a prospect's about neither. */
 CONSTRAINT CK_Relationship_Scope CHECK((ProductCode=N'family' AND ResidentProfileKey IS NOT NULL AND OrganizationKey IS NULL)
   OR (ProductCode IN(N'crew',N'connect') AND OrganizationKey IS NOT NULL AND ResidentProfileKey IS NULL)
   OR (ProductCode IN(N'leasing',N'living') AND OrganizationKey IS NULL AND ResidentProfileKey IS NULL)));
GO
/* A database made before the Campus Living personas (LVP1) has the two relationship checks without 'living'. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Relationship_Product' AND parent_object_id=OBJECT_ID(N'app.Relationship') AND definition NOT LIKE N'%living%')
BEGIN
 ALTER TABLE app.Relationship DROP CONSTRAINT CK_Relationship_Product, CK_Relationship_Scope;
 ALTER TABLE app.Relationship ADD CONSTRAINT CK_Relationship_Product CHECK(ProductCode IN(N'family',N'crew',N'leasing',N'connect',N'living'));
 ALTER TABLE app.Relationship ADD CONSTRAINT CK_Relationship_Scope CHECK((ProductCode=N'family' AND ResidentProfileKey IS NOT NULL AND OrganizationKey IS NULL)
   OR (ProductCode IN(N'crew',N'connect') AND OrganizationKey IS NOT NULL AND ResidentProfileKey IS NULL)
   OR (ProductCode IN(N'leasing',N'living') AND OrganizationKey IS NULL AND ResidentProfileKey IS NULL));
END
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Relationship_User' AND object_id=OBJECT_ID(N'app.Relationship'))
 CREATE INDEX IX_Relationship_User ON app.Relationship(AppUserKey,ProductCode,StatusCode);
GO
IF OBJECT_ID(N'app.Invitation',N'U') IS NULL CREATE TABLE app.Invitation(
 InvitationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ProductCode NVARCHAR(20) NOT NULL, RelationshipCode NVARCHAR(40) NOT NULL,
 InviteeEmail NVARCHAR(200) NOT NULL, OrganizationKey BIGINT NULL, ResidentProfileKey BIGINT NULL, TokenHash VARBINARY(32) NOT NULL,
 ExpiresAtUtc DATETIME2(3) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'PENDING', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 AcceptedAtUtc DATETIME2(3) NULL, AcceptedByUserKey BIGINT NULL,
 PurposeText NVARCHAR(200) NULL, TopicCodes NVARCHAR(200) NULL, AccessEndUtc DATETIME2(3) NULL, EndsAtMoveIn BIT NOT NULL CONSTRAINT DF_Invitation_EndsAtMoveIn DEFAULT(0),
 CONSTRAINT UQ_Invitation_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Invitation_TokenHash UNIQUE(TokenHash),
 CONSTRAINT FK_Invitation_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_Invitation_Resident FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_Invitation_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Invitation_AcceptedBy FOREIGN KEY(AcceptedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Invitation_Product CHECK(ProductCode IN(N'family',N'crew',N'leasing',N'connect')),
 CONSTRAINT CK_Invitation_Status CHECK(StatusCode IN(N'PENDING',N'ACCEPTED',N'EXPIRED',N'REVOKED')));
GO
IF OBJECT_ID(N'app.ConsentGrant',N'U') IS NULL CREATE TABLE app.ConsentGrant(
 ConsentGrantKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), GrantorUserKey BIGINT NOT NULL, GranteeUserKey BIGINT NOT NULL,
 TopicCode NVARCHAR(40) NOT NULL, StartUtc DATETIME2(3) NOT NULL, EndUtc DATETIME2(3) NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'ACTIVE',
 RelationshipKey BIGINT NULL CONSTRAINT FK_ConsentGrant_Relationship REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT UQ_ConsentGrant_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConsentGrant_Grantor FOREIGN KEY(GrantorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ConsentGrant_Grantee FOREIGN KEY(GranteeUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConsentGrant_Topic CHECK(TopicCode IN(N'MOVE_IN_STATUS',N'MOVE_IN_LOGISTICS')),
 CONSTRAINT CK_ConsentGrant_Status CHECK(StatusCode IN(N'ACTIVE',N'REVOKED')),
 CONSTRAINT CK_ConsentGrant_NotSelf CHECK(GrantorUserKey<>GranteeUserKey));
GO
/* Resident-controlled sharing (FAM6). A resident's invitation carries what it will share and when the access ends; accepting it turns the topics into grants tied to the relationship.
   EndsAtMoveIn ends a delegate's access once move-in day is over, read against the resident's move-in date on the day of the read. */
IF COL_LENGTH(N'app.Relationship',N'PurposeText') IS NULL ALTER TABLE app.Relationship ADD PurposeText NVARCHAR(200) NULL;
IF COL_LENGTH(N'app.Relationship',N'EndsAtMoveIn') IS NULL ALTER TABLE app.Relationship ADD EndsAtMoveIn BIT NOT NULL CONSTRAINT DF_Relationship_EndsAtMoveIn DEFAULT(0);
IF COL_LENGTH(N'app.Invitation',N'PurposeText') IS NULL ALTER TABLE app.Invitation ADD PurposeText NVARCHAR(200) NULL;
IF COL_LENGTH(N'app.Invitation',N'TopicCodes') IS NULL ALTER TABLE app.Invitation ADD TopicCodes NVARCHAR(200) NULL;
IF COL_LENGTH(N'app.Invitation',N'AccessEndUtc') IS NULL ALTER TABLE app.Invitation ADD AccessEndUtc DATETIME2(3) NULL;
IF COL_LENGTH(N'app.Invitation',N'EndsAtMoveIn') IS NULL ALTER TABLE app.Invitation ADD EndsAtMoveIn BIT NOT NULL CONSTRAINT DF_Invitation_EndsAtMoveIn DEFAULT(0);
IF COL_LENGTH(N'app.ConsentGrant',N'RelationshipKey') IS NULL ALTER TABLE app.ConsentGrant ADD RelationshipKey BIGINT NULL CONSTRAINT FK_ConsentGrant_Relationship REFERENCES app.Relationship(RelationshipKey);
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ConsentGrant_Topic' AND parent_object_id=OBJECT_ID(N'app.ConsentGrant') AND definition NOT LIKE N'%MOVE_IN_PICKUP%')
BEGIN
 ALTER TABLE app.ConsentGrant DROP CONSTRAINT CK_ConsentGrant_Topic;
 ALTER TABLE app.ConsentGrant ADD CONSTRAINT CK_ConsentGrant_Topic CHECK(TopicCode IN(N'MOVE_IN_STATUS',N'MOVE_IN_LOGISTICS',N'MOVE_IN_TASKS',N'MOVE_IN_PICKUP'));
END
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConsentGrant_Relationship' AND object_id=OBJECT_ID(N'app.ConsentGrant'))
 CREATE INDEX IX_ConsentGrant_Relationship ON app.ConsentGrant(RelationshipKey,StatusCode) INCLUDE(TopicCode);
GO
/* Who opened what a resident shared, so the resident can see it. */
IF OBJECT_ID(N'app.FamilyAccessLog',N'U') IS NULL CREATE TABLE app.FamilyAccessLog(
 FamilyAccessLogKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, WhatCode NVARCHAR(40) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_FamilyAccessLog_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyAccessLog_What CHECK(WhatCode IN(N'SCOPE',N'MOVE_IN_STATUS',N'MOVE_IN_LOGISTICS',N'MOVE_IN_TASKS',N'MOVE_IN_PICKUP')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilyAccessLog_Relationship' AND object_id=OBJECT_ID(N'app.FamilyAccessLog'))
 CREATE INDEX IX_FamilyAccessLog_Relationship ON app.FamilyAccessLog(RelationshipKey,OccurredAtUtc);
GO
/* The family supporter (FAM7). A task is one of a fixed list the resident assigns to one relationship (no free text); a support case is a short question with a reference, answered by staff
   (FAM11); a supporter's notification choices reuse app.FamilyNotificationPref with a channel. Nothing is sent. */
IF OBJECT_ID(N'app.FamilyShareTask',N'U') IS NULL CREATE TABLE app.FamilyShareTask(
 FamilyShareTaskKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RelationshipKey BIGINT NOT NULL, TaskCode NVARCHAR(30) NOT NULL, DueDate DATE NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', AcknowledgedAtUtc DATETIME2(3) NULL, CompletedAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_FamilyShareTask_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_FamilyShareTask_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyShareTask_Code CHECK(TaskCode IN(N'PLAN_TRAVEL',N'CONFIRM_ARRIVAL',N'GATHER_SUPPLIES',N'HELP_UNLOAD')),
 CONSTRAINT CK_FamilyShareTask_Status CHECK(StatusCode IN(N'OPEN',N'DONE',N'WITHDRAWN')),
 CONSTRAINT CK_FamilyShareTask_Done CHECK((StatusCode=N'DONE' AND CompletedAtUtc IS NOT NULL) OR (StatusCode<>N'DONE' AND CompletedAtUtc IS NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_FamilyShareTask_Live' AND object_id=OBJECT_ID(N'app.FamilyShareTask'))
 CREATE UNIQUE INDEX UX_FamilyShareTask_Live ON app.FamilyShareTask(RelationshipKey,TaskCode) WHERE StatusCode<>N'WITHDRAWN';
GO
IF OBJECT_ID(N'app.FamilySupportCase',N'U') IS NULL CREATE TABLE app.FamilySupportCase(
 FamilySupportCaseKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, ReferenceCode NVARCHAR(16) NOT NULL,
 TopicCode NVARCHAR(20) NOT NULL, MessageText NVARCHAR(300) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', AnswerText NVARCHAR(500) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), AnsweredAtUtc DATETIME2(3) NULL, TransactionReference NVARCHAR(16) NULL,
 CONSTRAINT UQ_FamilySupportCase_Reference UNIQUE(ReferenceCode),
 CONSTRAINT FK_FamilySupportCase_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilySupportCase_Topic CHECK(TopicCode IN(N'MOVE_IN',N'PROPERTY',N'ACCESS',N'OTHER')),
 CONSTRAINT CK_FamilySupportCase_Status CHECK(StatusCode IN(N'OPEN',N'ANSWERED')),
 CONSTRAINT CK_FamilySupportCase_Answer CHECK((StatusCode=N'ANSWERED' AND AnswerText IS NOT NULL AND AnsweredAtUtc IS NOT NULL) OR (StatusCode=N'OPEN' AND AnswerText IS NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilySupportCase_Relationship' AND object_id=OBJECT_ID(N'app.FamilySupportCase'))
 CREATE INDEX IX_FamilySupportCase_Relationship ON app.FamilySupportCase(RelationshipKey,CreatedAtUtc);
GO
/* Move-in delegate and emergency contact (FAM8). A pickup code is a task code a named staff member checks, not a key. A delay report changes no booking. The contact number is the person's
   own; its verification code is shown on the page because nothing is sent. */
IF OBJECT_ID(N'app.FamilyPickup',N'U') IS NULL CREATE TABLE app.FamilyPickup(
 FamilyPickupKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RelationshipKey BIGINT NOT NULL, ItemCode NVARCHAR(20) NOT NULL, TaskCode NVARCHAR(12) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', ExpiresAtUtc DATETIME2(3) NOT NULL, ReleasedAtUtc DATETIME2(3) NULL, ReleasedByUserKey BIGINT NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_FamilyPickup_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_FamilyPickup_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT FK_FamilyPickup_ReleasedBy FOREIGN KEY(ReleasedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FamilyPickup_Item CHECK(ItemCode IN(N'ROOM_KEY',N'PARCEL',N'WELCOME_PACK')),
 CONSTRAINT CK_FamilyPickup_Status CHECK(StatusCode IN(N'OPEN',N'RELEASED',N'WITHDRAWN')),
 CONSTRAINT CK_FamilyPickup_Released CHECK((StatusCode=N'RELEASED' AND ReleasedAtUtc IS NOT NULL AND ReleasedByUserKey IS NOT NULL) OR (StatusCode<>N'RELEASED' AND ReleasedAtUtc IS NULL AND ReleasedByUserKey IS NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_FamilyPickup_Open' AND object_id=OBJECT_ID(N'app.FamilyPickup'))
 CREATE UNIQUE INDEX UX_FamilyPickup_Open ON app.FamilyPickup(RelationshipKey,ItemCode) WHERE StatusCode=N'OPEN';
GO
IF OBJECT_ID(N'app.FamilyArrivalDelay',N'U') IS NULL CREATE TABLE app.FamilyArrivalDelay(
 FamilyArrivalDelayKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, ReasonCode NVARCHAR(20) NOT NULL, ExpectedDate DATE NOT NULL, ExpectedMinute INT NOT NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), WithdrawnAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_FamilyArrivalDelay_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyArrivalDelay_Reason CHECK(ReasonCode IN(N'TRAFFIC',N'TRANSPORT',N'WEATHER',N'OTHER')),
 CONSTRAINT CK_FamilyArrivalDelay_Minute CHECK(ExpectedMinute BETWEEN 0 AND 1439));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_FamilyArrivalDelay_Live' AND object_id=OBJECT_ID(N'app.FamilyArrivalDelay'))
 CREATE UNIQUE INDEX UX_FamilyArrivalDelay_Live ON app.FamilyArrivalDelay(RelationshipKey) WHERE WithdrawnAtUtc IS NULL;
GO
IF OBJECT_ID(N'app.FamilyContactVerification',N'U') IS NULL CREATE TABLE app.FamilyContactVerification(
 FamilyContactVerificationKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, ContactPhone NVARCHAR(20) NULL, VerifiedAtUtc DATETIME2(3) NULL,
 PendingPhone NVARCHAR(20) NULL, PendingCode NVARCHAR(6) NULL, PendingExpiresAtUtc DATETIME2(3) NULL, Attempts INT NOT NULL DEFAULT 0,
 CONSTRAINT UQ_FamilyContactVerification UNIQUE(RelationshipKey),
 CONSTRAINT FK_FamilyContactVerification_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey));
GO
/* Campus Family tasks and documents (FAM2). A task is something a family relationship is asked to do for one resident; a document is a reference code and a status, never the document.
   The designated signer is a relationship, so nobody else can sign for them. Both are reached only through the signed-in person's own active relationship to the resident. */
IF OBJECT_ID(N'app.FamilyDocument',N'U') IS NULL CREATE TABLE app.FamilyDocument(
 FamilyDocumentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL, DocumentCode NVARCHAR(30) NOT NULL,
 StatusCode NVARCHAR(30) NOT NULL, SignerRelationshipKey BIGINT NULL, ReferenceCode NVARCHAR(40) NULL, ExpiryDate DATE NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), UpdatedByUserKey BIGINT NULL,
 CONSTRAINT UQ_FamilyDocument_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FamilyDocument UNIQUE(ResidentProfileKey,DocumentCode),
 CONSTRAINT FK_FamilyDocument_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_FamilyDocument_Signer FOREIGN KEY(SignerRelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT FK_FamilyDocument_UpdatedBy FOREIGN KEY(UpdatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FamilyDocument_Code CHECK(DocumentCode IN(N'GUARANTY',N'INSURANCE_PROOF')),
 CONSTRAINT CK_FamilyDocument_Status CHECK(StatusCode IN(N'NOT_STARTED',N'SENT_FOR_SIGNATURE',N'SIGNED',N'SUBMITTED',N'ACCEPTED',N'REJECTED')));
GO
IF OBJECT_ID(N'app.FamilyTask',N'U') IS NULL CREATE TABLE app.FamilyTask(
 FamilyTaskKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL, TaskCode NVARCHAR(30) NOT NULL,
 RelationshipCode NVARCHAR(40) NOT NULL, DocumentCode NVARCHAR(30) NULL, DueDate DATE NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', CompletedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_FamilyTask_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FamilyTask UNIQUE(ResidentProfileKey,TaskCode,RelationshipCode),
 CONSTRAINT FK_FamilyTask_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_FamilyTask_Code CHECK(TaskCode IN(N'GUARANTY_SIGN',N'INSURANCE_PROOF',N'CONTACT_CONFIRM')),
 CONSTRAINT CK_FamilyTask_Document CHECK(DocumentCode IS NULL OR DocumentCode IN(N'GUARANTY',N'INSURANCE_PROOF')),
 CONSTRAINT CK_FamilyTask_Status CHECK(StatusCode IN(N'OPEN',N'DONE')));
GO
/* The guarantor's matched obligation (FAM9): dated records from a simulated source, one row per version so earlier ones are kept. Who signed or gave a document, and when, is kept apart from
   the last change, so a later review does not erase the guarantor's own receipt. */
IF OBJECT_ID(N'app.FamilyGuaranty',N'U') IS NULL CREATE TABLE app.FamilyGuaranty(
 FamilyGuarantyKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, VersionNo INT NOT NULL, KindCode NVARCHAR(20) NOT NULL, MatchCode NVARCHAR(20) NOT NULL,
 SourceReference NVARCHAR(40) NOT NULL, CoveredCode NVARCHAR(20) NOT NULL, LimitAmount DECIMAL(12,2) NULL, EffectiveDate DATE NOT NULL, EndDate DATE NOT NULL, RecordedUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_FamilyGuaranty_Version UNIQUE(RelationshipKey,VersionNo),
 CONSTRAINT FK_FamilyGuaranty_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyGuaranty_Kind CHECK(KindCode IN(N'ORIGINAL',N'CHANGE',N'RENEWAL')),
 CONSTRAINT CK_FamilyGuaranty_Match CHECK(MatchCode IN(N'MATCHED',N'REVIEW')),
 CONSTRAINT CK_FamilyGuaranty_Covered CHECK(CoveredCode IN(N'RENT_AND_FEES',N'RENT_ONLY')),
 CONSTRAINT CK_FamilyGuaranty_Limit CHECK(LimitAmount IS NULL OR LimitAmount>0),
 CONSTRAINT CK_FamilyGuaranty_Dates CHECK(EndDate>EffectiveDate));
GO
IF COL_LENGTH(N'app.FamilyDocument',N'SubmittedAtUtc') IS NULL ALTER TABLE app.FamilyDocument ADD SubmittedAtUtc DATETIME2(3) NULL, SubmittedByUserKey BIGINT NULL;
GO
UPDATE app.FamilyDocument SET SubmittedAtUtc=UpdatedAtUtc, SubmittedByUserKey=UpdatedByUserKey
WHERE SubmittedAtUtc IS NULL AND UpdatedByUserKey IS NOT NULL AND StatusCode IN(N'SIGNED',N'SUBMITTED');
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_FamilyAccessLog_What' AND parent_object_id=OBJECT_ID(N'app.FamilyAccessLog') AND definition NOT LIKE N'%OBLIGATION%')
BEGIN
 ALTER TABLE app.FamilyAccessLog DROP CONSTRAINT CK_FamilyAccessLog_What;
 ALTER TABLE app.FamilyAccessLog ADD CONSTRAINT CK_FamilyAccessLog_What CHECK(WhatCode IN(N'SCOPE',N'MOVE_IN_STATUS',N'MOVE_IN_LOGISTICS',N'MOVE_IN_TASKS',N'MOVE_IN_PICKUP',N'OBLIGATION'));
END
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_FamilySupportCase_Topic' AND parent_object_id=OBJECT_ID(N'app.FamilySupportCase') AND definition NOT LIKE N'%GUARANTY%')
BEGIN
 ALTER TABLE app.FamilySupportCase DROP CONSTRAINT CK_FamilySupportCase_Topic;
 ALTER TABLE app.FamilySupportCase ADD CONSTRAINT CK_FamilySupportCase_Topic CHECK(TopicCode IN(N'MOVE_IN',N'PROPERTY',N'ACCESS',N'OTHER',N'GUARANTY',N'DOCUMENTS'));
END
GO
/* Campus Family charges (FAM3). A charge is raised by a simulated authority for one kind of relationship (the guarantor or an authorized payer) and read here; this table is not a ledger.
   Paying records the authority's confirmation reference and who paid. No card or bank detail has a column. */
IF OBJECT_ID(N'app.FamilyCharge',N'U') IS NULL CREATE TABLE app.FamilyCharge(
 FamilyChargeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL, ChargeCode NVARCHAR(30) NOT NULL,
 RelationshipCode NVARCHAR(40) NOT NULL, Amount DECIMAL(12,2) NOT NULL, DueDate DATE NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'DUE',
 PaidAtUtc DATETIME2(3) NULL, PaidByUserKey BIGINT NULL, ConfirmationReference NVARCHAR(40) NULL, StatementReference NVARCHAR(40) NULL,
 CONSTRAINT UQ_FamilyCharge_PublicId UNIQUE(PublicId), CONSTRAINT UQ_FamilyCharge UNIQUE(ResidentProfileKey,ChargeCode,RelationshipCode),
 CONSTRAINT FK_FamilyCharge_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_FamilyCharge_PaidBy FOREIGN KEY(PaidByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FamilyCharge_Code CHECK(ChargeCode IN(N'SECURITY_DEPOSIT',N'FIRST_MONTH_RENT',N'PARKING_PERMIT',N'UTILITY_SETUP')),
 CONSTRAINT CK_FamilyCharge_Relationship CHECK(RelationshipCode IN(N'GUARANTOR',N'PAYER')),
 CONSTRAINT CK_FamilyCharge_Amount CHECK(Amount>0),
 CONSTRAINT CK_FamilyCharge_Status CHECK(StatusCode IN(N'DUE',N'PAID')),
 CONSTRAINT CK_FamilyCharge_Paid CHECK((StatusCode=N'PAID' AND PaidAtUtc IS NOT NULL AND ConfirmationReference IS NOT NULL) OR (StatusCode=N'DUE' AND PaidAtUtc IS NULL)));
GO
/* Campus Family move-in support (FAM4). A property notice (arrival, parking, loading, service or emergency) is the property team's own text, read here; a checklist item is a guarantor's own;
   a notification preference is one person's choice for one relationship and category. No contact detail, appointment or message body of a resident has a column. */
IF OBJECT_ID(N'app.FamilyPropertyNotice',N'U') IS NULL CREATE TABLE app.FamilyPropertyNotice(
 FamilyPropertyNoticeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(20) NOT NULL,
 Title NVARCHAR(120) NOT NULL, Body NVARCHAR(1000) NOT NULL, PostedUtc DATETIME2(3) NOT NULL, EndsUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_FamilyPropertyNotice_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_FamilyPropertyNotice_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_FamilyPropertyNotice_Kind CHECK(KindCode IN(N'ARRIVAL',N'PARKING',N'LOADING',N'SERVICE',N'EMERGENCY')),
 CONSTRAINT CK_FamilyPropertyNotice_Ends CHECK(EndsUtc IS NULL OR EndsUtc>PostedUtc));
GO
IF OBJECT_ID(N'app.FamilyChecklistItem',N'U') IS NULL CREATE TABLE app.FamilyChecklistItem(
 FamilyChecklistItemKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, ItemCode NVARCHAR(30) NOT NULL, RelationshipCode NVARCHAR(40) NOT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OPEN', DoneAtUtc DATETIME2(3) NULL, DoneByUserKey BIGINT NULL,
 CONSTRAINT UQ_FamilyChecklistItem UNIQUE(ResidentProfileKey,ItemCode,RelationshipCode),
 CONSTRAINT FK_FamilyChecklistItem_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_FamilyChecklistItem_DoneBy FOREIGN KEY(DoneByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FamilyChecklistItem_Code CHECK(ItemCode IN(N'READ_ARRIVAL',N'PLAN_PARKING',N'SAVE_CONTACT',N'READ_NOTICES')),
 CONSTRAINT CK_FamilyChecklistItem_Status CHECK(StatusCode IN(N'OPEN',N'DONE')),
 CONSTRAINT CK_FamilyChecklistItem_Done CHECK((StatusCode=N'DONE' AND DoneAtUtc IS NOT NULL) OR (StatusCode=N'OPEN' AND DoneAtUtc IS NULL)));
GO
IF OBJECT_ID(N'app.FamilyNotificationPref',N'U') IS NULL CREATE TABLE app.FamilyNotificationPref(
 FamilyNotificationPrefKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, CategoryCode NVARCHAR(20) NOT NULL, IsEnabled BIT NOT NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_FamilyNotificationPref UNIQUE(RelationshipKey,CategoryCode),
 CONSTRAINT FK_FamilyNotificationPref_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyNotificationPref_Category CHECK(CategoryCode IN(N'FINANCIAL',N'DOCUMENT',N'MOVE_IN',N'EMERGENCY')),
 CONSTRAINT CK_FamilyNotificationPref_Emergency CHECK(CategoryCode<>N'EMERGENCY' OR IsEnabled=1));
GO
IF COL_LENGTH(N'app.FamilyNotificationPref',N'ChannelCode') IS NULL ALTER TABLE app.FamilyNotificationPref ADD ChannelCode NVARCHAR(10) NULL;
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_FamilyNotificationPref_Category' AND parent_object_id=OBJECT_ID(N'app.FamilyNotificationPref') AND definition NOT LIKE N'%SUPPORT_TASKS%')
BEGIN
 ALTER TABLE app.FamilyNotificationPref DROP CONSTRAINT CK_FamilyNotificationPref_Category;
 ALTER TABLE app.FamilyNotificationPref ADD CONSTRAINT CK_FamilyNotificationPref_Category CHECK(CategoryCode IN(N'FINANCIAL',N'DOCUMENT',N'MOVE_IN',N'EMERGENCY',N'SUPPORT_EMERGENCY',N'SUPPORT_SERVICE',N'SUPPORT_TASKS'));
END
GO
/* Authorized payer (FAM10). The authority is a dated record from a simulated source. A payment record holds a reference and the state the source reports, never a card or bank detail; an
   autopay mandate records a choice and nothing runs from it. */
IF OBJECT_ID(N'app.FamilyPayerMandate',N'U') IS NULL CREATE TABLE app.FamilyPayerMandate(
 FamilyPayerMandateKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, SourceReference NVARCHAR(40) NOT NULL, BasisCode NVARCHAR(40) NOT NULL,
 EffectiveDate DATE NOT NULL, ExpiryDate DATE NOT NULL, RecordedUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_FamilyPayerMandate UNIQUE(RelationshipKey),
 CONSTRAINT FK_FamilyPayerMandate_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyPayerMandate_Basis CHECK(BasisCode IN(N'LEASE_PAYER_AUTHORIZATION')),
 CONSTRAINT CK_FamilyPayerMandate_Dates CHECK(ExpiryDate>EffectiveDate));
GO
IF COL_LENGTH(N'app.FamilyCharge',N'StatementReference') IS NULL ALTER TABLE app.FamilyCharge ADD StatementReference NVARCHAR(40) NULL;
GO
IF OBJECT_ID(N'app.FamilyPaymentAttempt',N'U') IS NULL CREATE TABLE app.FamilyPaymentAttempt(
 FamilyPaymentAttemptKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, FamilyChargeKey BIGINT NOT NULL, ReferenceCode NVARCHAR(16) NOT NULL,
 ConfirmationReference NVARCHAR(40) NULL, Amount DECIMAL(12,2) NOT NULL, StatusCode NVARCHAR(20) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_FamilyPaymentAttempt_Reference UNIQUE(ReferenceCode),
 CONSTRAINT FK_FamilyPaymentAttempt_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT FK_FamilyPaymentAttempt_Charge FOREIGN KEY(FamilyChargeKey) REFERENCES app.FamilyCharge(FamilyChargeKey),
 CONSTRAINT CK_FamilyPaymentAttempt_Amount CHECK(Amount>0),
 CONSTRAINT CK_FamilyPaymentAttempt_Status CHECK(StatusCode IN(N'PENDING',N'SUCCEEDED',N'DECLINED',N'REVERSED',N'APPLIED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilyPaymentAttempt_Relationship' AND object_id=OBJECT_ID(N'app.FamilyPaymentAttempt'))
 CREATE INDEX IX_FamilyPaymentAttempt_Relationship ON app.FamilyPaymentAttempt(RelationshipKey,CreatedAtUtc);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilyPaymentAttempt_Charge' AND object_id=OBJECT_ID(N'app.FamilyPaymentAttempt'))
 CREATE INDEX IX_FamilyPaymentAttempt_Charge ON app.FamilyPaymentAttempt(FamilyChargeKey,CreatedAtUtc);
GO
IF OBJECT_ID(N'app.FamilyAutopay',N'U') IS NULL CREATE TABLE app.FamilyAutopay(
 FamilyAutopayKey BIGINT IDENTITY PRIMARY KEY, RelationshipKey BIGINT NOT NULL, LimitAmount DECIMAL(12,2) NOT NULL, EndDate DATE NOT NULL, StartedAtUtc DATETIME2(3) NOT NULL, EndedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_FamilyAutopay_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_FamilyAutopay_Limit CHECK(LimitAmount>0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_FamilyAutopay_Live' AND object_id=OBJECT_ID(N'app.FamilyAutopay'))
 CREATE UNIQUE INDEX UX_FamilyAutopay_Live ON app.FamilyAutopay(RelationshipKey) WHERE EndedAtUtc IS NULL;
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_FamilyNotificationPref_Category' AND parent_object_id=OBJECT_ID(N'app.FamilyNotificationPref') AND definition NOT LIKE N'%PAY_DUE%')
BEGIN
 ALTER TABLE app.FamilyNotificationPref DROP CONSTRAINT CK_FamilyNotificationPref_Category;
 ALTER TABLE app.FamilyNotificationPref ADD CONSTRAINT CK_FamilyNotificationPref_Category CHECK(CategoryCode IN(N'FINANCIAL',N'DOCUMENT',N'MOVE_IN',N'EMERGENCY',N'SUPPORT_EMERGENCY',N'SUPPORT_SERVICE',N'SUPPORT_TASKS',N'PAY_DUE',N'PAY_FAILED',N'PAY_CONFIRMED'));
END
GO
IF COL_LENGTH(N'app.FamilySupportCase',N'TransactionReference') IS NULL ALTER TABLE app.FamilySupportCase ADD TransactionReference NVARCHAR(16) NULL;
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_FamilySupportCase_Topic' AND parent_object_id=OBJECT_ID(N'app.FamilySupportCase') AND definition NOT LIKE N'%DISPUTE%')
BEGIN
 ALTER TABLE app.FamilySupportCase DROP CONSTRAINT CK_FamilySupportCase_Topic;
 ALTER TABLE app.FamilySupportCase ADD CONSTRAINT CK_FamilySupportCase_Topic CHECK(TopicCode IN(N'MOVE_IN',N'PROPERTY',N'ACCESS',N'OTHER',N'GUARANTY',N'DOCUMENTS',N'PAYMENT',N'DISPUTE',N'REFUND'));
END
GO
/* Campus Crew vendor directory (CRW1). A vendor company is an app.Organization of type VENDOR; this is what is known about it: its trade categories, the properties it is approved for,
   its roster (a given name and a role, linked to a sign-in only where the person has one) and its compliance documents (a reference code and an end date, never the document).
   A company or worker that is suspended or expired is never offered new work; the state is worked out from these dates, and only a hand-set suspension is stored. */
IF OBJECT_ID(N'app.VendorCategory',N'U') IS NULL CREATE TABLE app.VendorCategory(
 VendorCategoryKey BIGINT IDENTITY PRIMARY KEY, OrganizationKey BIGINT NOT NULL, CategoryCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_VendorCategory UNIQUE(OrganizationKey,CategoryCode),
 CONSTRAINT FK_VendorCategory_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT CK_VendorCategory_Code CHECK(CategoryCode IN(N'PLUMBING',N'ELECTRICAL',N'HVAC',N'TURN_CLEANING',N'PAINTING',N'FLOORING',N'GENERAL_REPAIR',N'LANDSCAPING')));
GO
IF OBJECT_ID(N'app.VendorCoverage',N'U') IS NULL CREATE TABLE app.VendorCoverage(
 VendorCoverageKey BIGINT IDENTITY PRIMARY KEY, OrganizationKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ApprovedUntil DATE NULL,
 CONSTRAINT UQ_VendorCoverage UNIQUE(OrganizationKey,PropertyKey),
 CONSTRAINT FK_VendorCoverage_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_VendorCoverage_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.VendorWorker',N'U') IS NULL CREATE TABLE app.VendorWorker(
 VendorWorkerKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationKey BIGINT NOT NULL, RelationshipKey BIGINT NULL,
 GivenName NVARCHAR(60) NOT NULL, RoleCode NVARCHAR(30) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'ACTIVE', ClearedUntil DATE NULL,
 CONSTRAINT UQ_VendorWorker_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_VendorWorker_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_VendorWorker_Relationship FOREIGN KEY(RelationshipKey) REFERENCES app.Relationship(RelationshipKey),
 CONSTRAINT CK_VendorWorker_Role CHECK(RoleCode IN(N'ADMIN',N'DISPATCHER',N'SUPERVISOR',N'TECHNICIAN',N'INVOICE_SUBMITTER')),
 CONSTRAINT CK_VendorWorker_Status CHECK(StatusCode IN(N'ACTIVE',N'SUSPENDED')));
GO
IF OBJECT_ID(N'app.VendorDocument',N'U') IS NULL CREATE TABLE app.VendorDocument(
 VendorDocumentKey BIGINT IDENTITY PRIMARY KEY, OrganizationKey BIGINT NOT NULL, DocumentCode NVARCHAR(30) NOT NULL, ReferenceCode NVARCHAR(40) NULL, ExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_VendorDocument UNIQUE(OrganizationKey,DocumentCode),
 CONSTRAINT FK_VendorDocument_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT CK_VendorDocument_Code CHECK(DocumentCode IN(N'INSURANCE',N'LICENSE',N'SAFETY_TRAINING')));
GO
/* Campus Crew work queue (CRW2). A job is the offer of one work order to a vendor company (an overlay: the work order fact in dw is never changed). It may be assigned to a worker of that company, accepted or
   declined with a reason; an offer past its date is worked out as expired on read. A message is a clarification between the vendor and the property team: a fixed question and an optional short note, never a resident's name or contact. */
IF OBJECT_ID(N'app.CrewJob',N'U') IS NULL CREATE TABLE app.CrewJob(
 CrewJobKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationKey BIGINT NOT NULL, WorkOrderKey BIGINT NOT NULL, AssignedWorkerKey BIGINT NULL,
 StatusCode NVARCHAR(20) NOT NULL DEFAULT N'OFFERED', WindowDate DATE NOT NULL, WindowCode NVARCHAR(20) NOT NULL, OfferedUntil DATE NOT NULL, DeclineReasonCode NVARCHAR(30) NULL,
 DecidedByWorkerKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, OfferedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_CrewJob_PublicId UNIQUE(PublicId), CONSTRAINT UQ_CrewJob_Offer UNIQUE(OrganizationKey,WorkOrderKey),
 CONSTRAINT FK_CrewJob_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_CrewJob_WorkOrder FOREIGN KEY(WorkOrderKey) REFERENCES dw.FactWorkOrder(WorkOrderKey),
 CONSTRAINT FK_CrewJob_Assigned FOREIGN KEY(AssignedWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT FK_CrewJob_Decided FOREIGN KEY(DecidedByWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT CK_CrewJob_Status CHECK(StatusCode IN(N'OFFERED',N'ACCEPTED',N'DECLINED')),
 CONSTRAINT CK_CrewJob_Window CHECK(WindowCode IN(N'MORNING',N'AFTERNOON',N'ANYTIME')),
 CONSTRAINT CK_CrewJob_Decline CHECK((StatusCode=N'DECLINED' AND DeclineReasonCode IN(N'NO_CAPACITY',N'OUTSIDE_TRADE',N'TIMING',N'SCOPE_UNCLEAR',N'OTHER')) OR (StatusCode<>N'DECLINED' AND DeclineReasonCode IS NULL)));
GO
IF OBJECT_ID(N'app.CrewJobMessage',N'U') IS NULL CREATE TABLE app.CrewJobMessage(
 CrewJobMessageKey BIGINT IDENTITY PRIMARY KEY, CrewJobKey BIGINT NOT NULL, SideCode NVARCHAR(10) NOT NULL, SenderGivenName NVARCHAR(60) NOT NULL, QuestionCode NVARCHAR(20) NOT NULL,
 Note NVARCHAR(200) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_CrewJobMessage_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT CK_CrewJobMessage_Side CHECK(SideCode IN(N'VENDOR',N'PROPERTY')),
 CONSTRAINT CK_CrewJobMessage_Question CHECK(QuestionCode IN(N'ACCESS',N'SCOPE',N'TIMING',N'PARTS',N'OTHER',N'REPLY')));
GO
/* Campus Crew field execution (CRW3). One visit per accepted job: on site, blocked by a fixed exception reason, or done and waiting for the property to review (CRW4). A checklist tick, a material or labour
   line and a sample picture (a code, never a file) belong to the job. The work order fact in dw is never changed. */
IF OBJECT_ID(N'app.CrewJobVisit',N'U') IS NULL CREATE TABLE app.CrewJobVisit(
 CrewJobVisitKey BIGINT IDENTITY PRIMARY KEY, CrewJobKey BIGINT NOT NULL, StatusCode NVARCHAR(20) NOT NULL, ArrivedAtUtc DATETIME2(3) NOT NULL, ArrivedByWorkerKey BIGINT NULL,
 ExceptionCode NVARCHAR(20) NULL, ExceptionAtUtc DATETIME2(3) NULL, CompletedAtUtc DATETIME2(3) NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CrewJobVisit_Job UNIQUE(CrewJobKey),
 CONSTRAINT FK_CrewJobVisit_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT FK_CrewJobVisit_Worker FOREIGN KEY(ArrivedByWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT CK_CrewJobVisit_Status CHECK(StatusCode IN(N'ARRIVED',N'BLOCKED',N'COMPLETED')),
 CONSTRAINT CK_CrewJobVisit_Exception CHECK((StatusCode=N'BLOCKED' AND ExceptionCode IN(N'NO_ACCESS',N'WRONG_SCOPE',N'PARTS_DELAY',N'UNSAFE') AND ExceptionAtUtc IS NOT NULL) OR (StatusCode<>N'BLOCKED' AND ExceptionCode IS NULL)),
 CONSTRAINT CK_CrewJobVisit_Done CHECK((StatusCode=N'COMPLETED' AND CompletedAtUtc IS NOT NULL) OR (StatusCode<>N'COMPLETED' AND CompletedAtUtc IS NULL)));
GO
IF OBJECT_ID(N'app.CrewJobCheck',N'U') IS NULL CREATE TABLE app.CrewJobCheck(
 CrewJobCheckKey BIGINT IDENTITY PRIMARY KEY, CrewJobKey BIGINT NOT NULL, ItemCode NVARCHAR(20) NOT NULL, DoneAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CrewJobCheck UNIQUE(CrewJobKey,ItemCode),
 CONSTRAINT FK_CrewJobCheck_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT CK_CrewJobCheck_Item CHECK(ItemCode IN(N'SAFE',N'SCOPE',N'DONE',N'TESTED',N'CLEAN')));
GO
IF OBJECT_ID(N'app.CrewJobLine',N'U') IS NULL CREATE TABLE app.CrewJobLine(
 CrewJobLineKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CrewJobKey BIGINT NOT NULL, KindCode NVARCHAR(10) NOT NULL, ItemCode NVARCHAR(20) NULL,
 Quantity DECIMAL(6,2) NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CrewJobLine_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CrewJobLine_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT CK_CrewJobLine_Kind CHECK((KindCode=N'MATERIAL' AND ItemCode IN(N'FILTER',N'FIXTURE',N'FASTENERS',N'SEALANT',N'PAINT',N'SMALL_PART',N'LARGE_PART',N'OTHER') AND Quantity>=1 AND Quantity<=99)
                                   OR (KindCode=N'LABOUR' AND ItemCode IS NULL AND Quantity>=0.25 AND Quantity<=12)));
GO
IF OBJECT_ID(N'app.CrewJobEvidence',N'U') IS NULL CREATE TABLE app.CrewJobEvidence(
 CrewJobEvidenceKey BIGINT IDENTITY PRIMARY KEY, CrewJobKey BIGINT NOT NULL, SampleCode NVARCHAR(20) NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CrewJobEvidence UNIQUE(CrewJobKey,SampleCode),
 CONSTRAINT FK_CrewJobEvidence_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT CK_CrewJobEvidence_Sample CHECK(SampleCode IN(N'BEFORE_WIDE',N'BEFORE_CLOSE',N'AFTER_WIDE',N'AFTER_CLOSE',N'PART_LABEL')));
GO
/* Campus Crew completion review (CRW4). The property team's decision on a finished visit: accepted, sent back for rework or rejected, with a fixed reason code. A decision is a new row, never an edit,
   so the history of a job's reviews is kept. A rework puts the visit back on site; the work order fact in dw is never changed. */
IF OBJECT_ID(N'app.CrewJobReview',N'U') IS NULL CREATE TABLE app.CrewJobReview(
 CrewJobReviewKey BIGINT IDENTITY PRIMARY KEY, CrewJobKey BIGINT NOT NULL, DecisionCode NVARCHAR(10) NOT NULL, ReasonCode NVARCHAR(20) NULL, ReviewedByUserKey BIGINT NOT NULL, ReviewedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_CrewJobReview_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT FK_CrewJobReview_User FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CrewJobReview_Decision CHECK(DecisionCode IN(N'ACCEPTED',N'REWORK',N'REJECTED')),
 CONSTRAINT CK_CrewJobReview_Reason CHECK((DecisionCode=N'ACCEPTED' AND ReasonCode IS NULL) OR (DecisionCode<>N'ACCEPTED' AND ReasonCode IN(N'INCOMPLETE',N'QUALITY',N'EVIDENCE',N'CLEANUP',N'WRONG_WORK'))));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewJobReview_Job' AND object_id=OBJECT_ID(N'app.CrewJobReview')) CREATE INDEX IX_CrewJobReview_Job ON app.CrewJobReview(CrewJobKey,ReviewedAtUtc);
GO
IF OBJECT_ID(N'app.ResidentMilestone',N'U') IS NULL CREATE TABLE app.ResidentMilestone(
 ResidentMilestoneKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, MilestoneCode NVARCHAR(30) NOT NULL, MilestoneDate DATE NULL, OffsetDays INT NULL,
 CONSTRAINT UQ_ResidentMilestone UNIQUE(ResidentProfileKey,MilestoneCode),
 CONSTRAINT FK_ResidentMilestone_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentMilestone_Code CHECK(MilestoneCode IN(N'SIGNED',N'READINESS_COMPLETE',N'KEYS_ISSUED',N'INSPECTION_SUBMITTED',N'RENEWAL_OFFERED',N'RENEWAL_DECIDED',N'MOVE_OUT_NOTICE',N'KEYS_RETURNED',N'DEPOSIT_SETTLED')),
 CONSTRAINT CK_ResidentMilestone_When CHECK((MilestoneDate IS NOT NULL AND OffsetDays IS NULL) OR (MilestoneDate IS NULL AND OffsetDays IS NOT NULL)));
GO
/* The one way to a resident's own record (the way app.fnAllowedProperty scopes staff): the active RESIDENT user's profile, resident account, property, unit and lease. */
CREATE OR ALTER FUNCTION app.fnResidentSelf(@AppUserKey BIGINT)
RETURNS TABLE AS RETURN
SELECT rp.ResidentProfileKey,rp.ResidentAccountKey,a.PropertyKey,a.UnitKey,a.LeaseKey
FROM app.ResidentProfile rp
JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey AND u.AccessDomainCode=N'RESIDENT' AND u.UserStatusCode=N'ACTIVE'
JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey
WHERE rp.AppUserKey=@AppUserKey;
GO

/* CAMPUS LIVING (CL4): touchpoints, the one model for everything the product says to a resident or asks of them (docs/campus-living-plan.md section 4.6). A touchpoint belongs to one
   resident profile and is reached only through app.fnResidentSelf. KindCode is NOTICE, STATUS_UPDATE, REQUEST, ACKNOWLEDGEMENT or PULSE; StatusCode follows Domain/TouchpointLifecycle.cs.
   TitleText and BodyText are what was sent, kept as sent. An acknowledgement stores the code and version of its wording (Domain/AckCatalog.cs) so what was confirmed can be shown later
   exactly. A demonstration resident's issue and due dates are day offsets from today (like their lease), so the story stays current; a real resident's are dates. ResponseText is the
   resident's own reason when they dispute or decline; ResponseRating is a pulse answer (1 to 5). Every change is an event row with its time, channel and actor. */
IF OBJECT_ID(N'app.ResidentTouchpoint',N'U') IS NULL CREATE TABLE app.ResidentTouchpoint(
 ResidentTouchpointKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL,
 TemplateCode NVARCHAR(40) NOT NULL, KindCode NVARCHAR(20) NOT NULL, CategoryCode NVARCHAR(12) NOT NULL, StageCode NVARCHAR(20) NOT NULL,
 TitleText NVARCHAR(200) NOT NULL, BodyText NVARCHAR(1000) NOT NULL, AckCode NVARCHAR(40) NULL, AckVersion NVARCHAR(10) NULL, StatusCode NVARCHAR(16) NOT NULL,
 IssuedDate DATE NULL, IssuedOffsetDays INT NULL, DueDate DATE NULL, DueOffsetDays INT NULL, ExtensionCount INT NOT NULL DEFAULT(0),
 ResponseText NVARCHAR(500) NULL, ResponseRating TINYINT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 IssuerText NVARCHAR(60) NULL, RelevantUntilDate DATE NULL, RelevantUntilOffsetDays INT NULL, ReplacedByTouchpointKey BIGINT NULL,
 CONSTRAINT FK_ResidentTouchpoint_ReplacedBy FOREIGN KEY(ReplacedByTouchpointKey) REFERENCES app.ResidentTouchpoint(ResidentTouchpointKey),
 CONSTRAINT UQ_ResidentTouchpoint_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentTouchpoint_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentTouchpoint_Kind CHECK(KindCode IN(N'NOTICE',N'STATUS_UPDATE',N'REQUEST',N'ACKNOWLEDGEMENT',N'PULSE')),
 CONSTRAINT CK_ResidentTouchpoint_Category CHECK(CategoryCode IN(N'URGENT',N'SERVICE',N'ACTION',N'COMMUNITY',N'PROMOTION')),
 CONSTRAINT CK_ResidentTouchpoint_Stage CHECK(StageCode IN(N'PRE_ARRIVAL',N'MOVE_IN',N'DAILY',N'COMMUNITY',N'RENEWAL',N'MOVE_OUT')),
 CONSTRAINT CK_ResidentTouchpoint_Status CHECK(StatusCode IN(N'CREATED',N'DELIVERED',N'SEEN',N'ACTIONED',N'ACKNOWLEDGED',N'DISPUTED',N'DECLINED',N'ANSWERED',N'SKIPPED',N'CLOSED',N'EXPIRED',N'WITHDRAWN')),
 CONSTRAINT CK_ResidentTouchpoint_Issued CHECK((IssuedDate IS NOT NULL AND IssuedOffsetDays IS NULL) OR (IssuedDate IS NULL AND IssuedOffsetDays IS NOT NULL)),
 CONSTRAINT CK_ResidentTouchpoint_Due CHECK(DueDate IS NULL OR DueOffsetDays IS NULL),
 CONSTRAINT CK_ResidentTouchpoint_Ack CHECK((KindCode=N'ACKNOWLEDGEMENT' AND AckCode IS NOT NULL AND AckVersion IS NOT NULL) OR (KindCode<>N'ACKNOWLEDGEMENT' AND AckCode IS NULL AND AckVersion IS NULL)),
 CONSTRAINT CK_ResidentTouchpoint_Kind_Status CHECK(
   (StatusCode IN(N'ACKNOWLEDGED',N'DISPUTED') AND KindCode=N'ACKNOWLEDGEMENT') OR (StatusCode IN(N'ACTIONED',N'DECLINED') AND KindCode=N'REQUEST')
   OR (StatusCode IN(N'ANSWERED',N'SKIPPED') AND KindCode=N'PULSE') OR (StatusCode=N'CLOSED' AND KindCode IN(N'NOTICE',N'STATUS_UPDATE'))
   OR StatusCode IN(N'CREATED',N'DELIVERED',N'SEEN',N'EXPIRED',N'WITHDRAWN')),
 CONSTRAINT CK_ResidentTouchpoint_Rating CHECK(ResponseRating IS NULL OR (KindCode=N'PULSE' AND ResponseRating BETWEEN 1 AND 5)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentTouchpoint_Profile' AND object_id=OBJECT_ID(N'app.ResidentTouchpoint')) CREATE INDEX IX_ResidentTouchpoint_Profile ON app.ResidentTouchpoint(ResidentProfileKey,StatusCode);
GO
IF OBJECT_ID(N'app.ResidentTouchpointEvent',N'U') IS NULL CREATE TABLE app.ResidentTouchpointEvent(
 ResidentTouchpointEventKey BIGINT IDENTITY PRIMARY KEY, ResidentTouchpointKey BIGINT NOT NULL, EventCode NVARCHAR(24) NOT NULL, ChannelCode NVARCHAR(10) NOT NULL,
 ActorKindCode NVARCHAR(10) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_ResidentTouchpointEvent_Touchpoint FOREIGN KEY(ResidentTouchpointKey) REFERENCES app.ResidentTouchpoint(ResidentTouchpointKey),
 CONSTRAINT CK_ResidentTouchpointEvent_Code CHECK(EventCode IN(N'CREATED',N'DELIVERED',N'SEEN',N'ACTIONED',N'ACKNOWLEDGED',N'DISPUTED',N'DECLINED',N'EXTENSION_REQUESTED',N'ANSWERED',N'SKIPPED',N'DISMISSED',N'EXPIRED',N'WITHDRAWN')),
 CONSTRAINT CK_ResidentTouchpointEvent_Channel CHECK(ChannelCode IN(N'IN_APP',N'PUSH',N'SMS',N'EMAIL')),
 CONSTRAINT CK_ResidentTouchpointEvent_Actor CHECK(ActorKindCode IN(N'RESIDENT',N'STAFF',N'SYSTEM')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentTouchpointEvent_Touchpoint' AND object_id=OBJECT_ID(N'app.ResidentTouchpointEvent')) CREATE INDEX IX_ResidentTouchpointEvent_Touchpoint ON app.ResidentTouchpointEvent(ResidentTouchpointKey,OccurredAtUtc);
GO
/* How a resident wants to be told (Domain/NotificationRules.cs): one row for each category and channel they have chosen (a missing row takes the default), and one row of quiet hours
   as minutes after midnight. The locked settings (urgent, and in-app for all but promotion) are forced on by the API whatever is stored. */
IF OBJECT_ID(N'app.ResidentNotificationPref',N'U') IS NULL CREATE TABLE app.ResidentNotificationPref(
 ResidentNotificationPrefKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, CategoryCode NVARCHAR(12) NOT NULL, ChannelCode NVARCHAR(10) NOT NULL, IsOn BIT NOT NULL,
 CONSTRAINT UQ_ResidentNotificationPref UNIQUE(ResidentProfileKey,CategoryCode,ChannelCode),
 CONSTRAINT FK_ResidentNotificationPref_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentNotificationPref_Category CHECK(CategoryCode IN(N'URGENT',N'SERVICE',N'ACTION',N'COMMUNITY',N'PROMOTION')),
 CONSTRAINT CK_ResidentNotificationPref_Channel CHECK(ChannelCode IN(N'IN_APP',N'PUSH',N'SMS',N'EMAIL')));
GO
IF OBJECT_ID(N'app.ResidentNotificationSetting',N'U') IS NULL CREATE TABLE app.ResidentNotificationSetting(
 ResidentProfileKey BIGINT NOT NULL PRIMARY KEY, QuietStartMinute SMALLINT NOT NULL, QuietEndMinute SMALLINT NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_ResidentNotificationSetting_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentNotificationSetting_Minutes CHECK(QuietStartMinute BETWEEN 0 AND 1439 AND QuietEndMinute BETWEEN 0 AND 1439));
GO
IF OBJECT_ID(N'app.ResidentCharge',N'U') IS NULL CREATE TABLE app.ResidentCharge(
 ResidentChargeKey BIGINT IDENTITY PRIMARY KEY, ResidentAccountKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ChargeTypeCode NVARCHAR(20) NOT NULL,
 DueDate DATE NOT NULL, Amount DECIMAL(19,4) NOT NULL, PaidAmount DECIMAL(19,4) NOT NULL DEFAULT(0), PaidDate DATE NULL, WrittenOffAmount DECIMAL(19,4) NOT NULL DEFAULT(0),
 CONSTRAINT FK_ResidentCharge_Account FOREIGN KEY(ResidentAccountKey) REFERENCES dw.DimResidentAccount(ResidentAccountKey),
 CONSTRAINT FK_ResidentCharge_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ResidentCharge_Type CHECK(ChargeTypeCode IN(N'RENT',N'UTILITY',N'FEE',N'DAMAGE')),
 CONSTRAINT CK_ResidentCharge_Amounts CHECK(Amount>0 AND PaidAmount>=0 AND WrittenOffAmount>=0 AND PaidAmount+WrittenOffAmount<=Amount));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentCharge_Account' AND object_id=OBJECT_ID(N'app.ResidentCharge')) CREATE INDEX IX_ResidentCharge_Account ON app.ResidentCharge(ResidentAccountKey,DueDate) INCLUDE(Amount,PaidAmount,PaidDate,WrittenOffAmount);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentCharge_Property' AND object_id=OBJECT_ID(N'app.ResidentCharge')) CREATE INDEX IX_ResidentCharge_Property ON app.ResidentCharge(PropertyKey,DueDate) INCLUDE(ResidentAccountKey,ChargeTypeCode,Amount,PaidAmount,PaidDate,WrittenOffAmount);
GO
IF OBJECT_ID(N'app.CollectionCase',N'U') IS NULL CREATE TABLE app.CollectionCase(
 CollectionCaseKey BIGINT IDENTITY PRIMARY KEY, ResidentAccountKey BIGINT NOT NULL, StageCode NVARCHAR(20) NOT NULL, PromiseDate DATE NULL, PromiseAmount DECIMAL(19,4) NULL,
 UpdatedByUserKey BIGINT NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CollectionCase_Account UNIQUE(ResidentAccountKey),
 CONSTRAINT FK_CollectionCase_Account FOREIGN KEY(ResidentAccountKey) REFERENCES dw.DimResidentAccount(ResidentAccountKey),
 CONSTRAINT FK_CollectionCase_User FOREIGN KEY(UpdatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CollectionCase_Stage CHECK(StageCode IN(N'REMINDER',N'GUARANTOR',N'PLAN',N'ESCALATED',N'CLOSED')));
GO
IF OBJECT_ID(N'app.WriteOffRequest',N'U') IS NULL CREATE TABLE app.WriteOffRequest(
 WriteOffRequestKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentAccountKey BIGINT NOT NULL, Amount DECIMAL(19,4) NOT NULL,
 ReasonCode NVARCHAR(30) NOT NULL, StatusCode NVARCHAR(20) NOT NULL, RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL,
 DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_WriteOff_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_WriteOff_Account FOREIGN KEY(ResidentAccountKey) REFERENCES dw.DimResidentAccount(ResidentAccountKey),
 CONSTRAINT FK_WriteOff_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_WriteOff_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_WriteOff_Status CHECK(StatusCode IN(N'PENDING',N'APPROVED',N'REJECTED')),
 CONSTRAINT CK_WriteOff_Amount CHECK(Amount>0),
 CONSTRAINT CK_WriteOff_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_WriteOff_Pending' AND object_id=OBJECT_ID(N'app.WriteOffRequest')) CREATE UNIQUE INDEX UX_WriteOff_Pending ON app.WriteOffRequest(ResidentAccountKey) WHERE StatusCode=N'PENDING';
GO
/* DATASCOPE DATASETS (ADR-020, docs/datascope-plan.md). One inline function per dataset: fixed columns, already limited to the properties the caller may see
   (app.fnAllowedProperty) and clipped to the as-of date. The API's compiler groups these columns and nothing else. Internal query surfaces: no internal key is
   projected. Maintenance work is one row per work order opened on or before the as-of date, read from the facts (not the triage overlay), so it agrees with the
   facilities figures. A completion after the as-of date has not happened yet. */
CREATE OR ALTER FUNCTION sem.fnDsWork(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       w.WorkOrderCode,w.Summary,v.PublicId VendorId,v.VendorName,w.CategoryCode,w.PriorityCode,
       CASE WHEN w.StatusCode=N'COMPLETED' AND x.DoneDate IS NULL THEN N'OPEN' ELSE w.StatusCode END StatusCode,
       od.DateValue OpenedDate,x.DoneDate CompletedDate,cu.CurrencyCode,
       CASE WHEN w.StatusCode=N'COMPLETED' AND x.DoneDate IS NOT NULL THEN 1 ELSE 0 END IsCompleted,
       CASE WHEN w.StatusCode<>N'CANCELLED' AND x.DoneDate IS NULL THEN 1 ELSE 0 END IsOpen,
       CASE WHEN w.RepeatOfWorkOrderKey IS NULL THEN 0 ELSE 1 END IsRepeat,earlier.WorkOrderCode RepeatOfCode,
       DATEDIFF(DAY,od.DateValue,x.DoneDate) CompletionDays,
       DATEDIFF(DAY,od.DateValue,@AsOfDate) AgeDays,
       CASE WHEN w.StatusCode=N'COMPLETED' AND x.DoneDate IS NOT NULL THEN COALESCE(w.ActualCost,0) ELSE 0 END CompletedCost
FROM dw.FactWorkOrder w
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=w.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey
LEFT JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
LEFT JOIN dw.DimVendor v ON v.VendorKey=w.VendorKey
LEFT JOIN dw.FactWorkOrder earlier ON earlier.WorkOrderKey=w.RepeatOfWorkOrderKey
CROSS APPLY(SELECT CASE WHEN cd.DateValue<=@AsOfDate THEN cd.DateValue END DoneDate) x
WHERE od.DateValue<=@AsOfDate;
GO
/* Operating results (DS2): one row per property, month and account on the approved NOI basis, with what was posted, budgeted and forecast. Only complete months before the
   month of the as-of date, as the finance figures are; an amount is NULL where that basis has no line, so a missing budget is unknown, never 0. Built on
   sem.fnFinanceActuals, fnFinanceBudget and fnFinanceForecast, so the mapping and version rules are theirs. */
CREATE OR ALTER FUNCTION sem.fnDsResults(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH n AS(
 SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,CurrencyCode,SUM(Actual) ActualAmount,SUM(Budget) BudgetAmount,SUM(Forecast) ForecastAmount
 FROM(SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,CurrencyCode,Amount Actual,CAST(NULL AS DECIMAL(19,4)) Budget,CAST(NULL AS DECIMAL(19,4)) Forecast
      FROM sem.fnFinanceActuals('2000-01-01',DATEADD(MONTH,-1,DATEFROMPARTS(YEAR(@AsOfDate),MONTH(@AsOfDate),1)))
      UNION ALL SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,CurrencyCode,NULL,Amount,NULL
      FROM sem.fnFinanceBudget('2000-01-01',DATEADD(MONTH,-1,DATEFROMPARTS(YEAR(@AsOfDate),MONTH(@AsOfDate),1)))
      UNION ALL SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,CurrencyCode,NULL,NULL,Amount
      FROM sem.fnFinanceForecast('2000-01-01',DATEADD(MONTH,-1,DATEFROMPARTS(YEAR(@AsOfDate),MONTH(@AsOfDate),1)))) u
 WHERE NoiClassCode IN(N'REVENUE',N'CONTRA_REVENUE',N'OPERATING_EXPENSE')
 GROUP BY PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,CurrencyCode)
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       n.MonthStartDate MonthDate,n.NoiClassCode,n.CategoryCode,n.AccountCode,n.AccountName,n.CurrencyCode,n.ActualAmount,n.BudgetAmount,n.ForecastAmount
FROM n
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=n.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=n.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey;
GO
/* Bed basis for figures per bed (DS2): the latest operating snapshot in each complete month is that month's basis, as on the finance pages. */
CREATE OR ALTER FUNCTION sem.fnDsBeds(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH t AS(
 SELECT tr.PropertyKey,DATEFROMPARTS(YEAR(tr.SnapshotDate),MONTH(tr.SnapshotDate),1) MonthDate,tr.RentableBeds,tr.PhysicalOccupiedBeds,
        ROW_NUMBER() OVER(PARTITION BY tr.PropertyKey,YEAR(tr.SnapshotDate),MONTH(tr.SnapshotDate) ORDER BY tr.SnapshotDate DESC) rn
 FROM sem.fnOccupancyTrend('2000-01-01',EOMONTH(@AsOfDate,-1)) tr)
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       t.MonthDate,t.RentableBeds,t.PhysicalOccupiedBeds OccupiedBeds
FROM t
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=t.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=t.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE t.rn=1;
GO
/* Leasing funnel (DS2): one row per prospect whose first inquiry is on or before the as-of date, with what had happened to them by then. No conversion window: a recent
   prospect has had less time to move on. No name or other detail of a person is projected. */
CREATE OR ALTER FUNCTION sem.fnDsFunnel(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       pr.ProspectCode,s.LeadSourceCode,s.LeadSourceName,s.ChannelGroupCode,d.DateValue InquiryDate,
       CASE WHEN tour.LeadEventKey IS NULL THEN N'NO_TOUR' ELSE ISNULL(tour.TourFormatCode,N'NOT_RECORDED') END TourFormatCode,
       CASE WHEN tour.LeadEventKey IS NULL THEN N'NO_TOUR' ELSE ISNULL(tour.TourOutcomeCode,N'NOT_RECORDED') END TourOutcomeCode,
       CASE WHEN tour.LeadEventKey IS NULL THEN 0 ELSE 1 END IsToured,
       CASE WHEN applied.FirstDate IS NULL THEN 0 ELSE 1 END IsApplied,
       CASE WHEN leased.FirstDate IS NULL THEN 0 ELSE 1 END IsLeased,
       /* Days from the first inquiry to each stage, for cohorts (DS6b); NULL where it has not been reached. */
       CASE WHEN tour.TourDate<d.DateValue THEN 0 ELSE DATEDIFF(DAY,d.DateValue,tour.TourDate) END TourDays,
       CASE WHEN applied.FirstDate<d.DateValue THEN 0 ELSE DATEDIFF(DAY,d.DateValue,applied.FirstDate) END ApplyDays,
       CASE WHEN leased.FirstDate<d.DateValue THEN 0 ELSE DATEDIFF(DAY,d.DateValue,leased.FirstDate) END LeaseDays
FROM dw.FactProspect pr
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=pr.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN dw.DimLeadSource s ON s.LeadSourceKey=pr.LeadSourceKey
JOIN dw.DimDate d ON d.DateKey=pr.FirstInquiryDateKey
OUTER APPLY(SELECT MIN(ad.DateValue) FirstDate FROM dw.FactApplication ap JOIN dw.DimDate ad ON ad.DateKey=ap.CreatedDateKey
            WHERE ap.ProspectKey=pr.ProspectKey AND ad.DateValue<=@AsOfDate) applied
OUTER APPLY(SELECT MIN(sd.DateValue) FirstDate FROM dw.FactApplication ap JOIN dw.FactApplicationStageEvent se ON se.ApplicationKey=ap.ApplicationKey
            JOIN dw.DimLeaseStage ls ON ls.LeaseStageKey=se.LeaseStageKey JOIN dw.DimDate sd ON sd.DateKey=se.EventDateKey
            WHERE ap.ProspectKey=pr.ProspectKey AND ls.StageCode=N'EXECUTED' AND se.OutcomeCode=N'EXECUTED' AND sd.DateValue<=@AsOfDate) leased
OUTER APPLY(SELECT TOP(1) e.LeadEventKey,e.TourFormatCode,e.TourOutcomeCode,ed.DateValue TourDate FROM dw.FactLeadEvent e JOIN dw.DimDate ed ON ed.DateKey=e.EventDateKey
            WHERE e.ProspectKey=pr.ProspectKey AND e.EventTypeCode=N'TOUR_COMPLETED' AND ed.DateValue<=@AsOfDate ORDER BY ed.DateValue,e.LeadEventKey) tour
WHERE d.DateValue<=@AsOfDate;
GO
/* DataScope DS4a. Same rules as the datasets above: scope is inside, nothing is past the as-of date, no internal key or person is projected. */
CREATE OR ALTER FUNCTION sem.fnDsTurns(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       u.PublicId UnitId,u.UnitCode,fp.FloorPlanName,CASE WHEN x.ReadyDate IS NOT NULL THEN N'READY' WHEN t.TurnStatusCode=N'READY' THEN N'IN_PROGRESS' ELSE t.TurnStatusCode END StatusCode,
       CASE WHEN ISNULL(x.ReadyDate,@AsOfDate)>t.RequiredReadyDate THEN ISNULL(t.DelayReasonCode,N'NOT_RECORDED') ELSE N'NOT_LATE' END DelayReasonCode,
       CASE WHEN x.ReadyDate IS NOT NULL AND t.RepairedDate IS NOT NULL THEN 1 ELSE 0 END IsStaged,
       CASE WHEN x.ReadyDate IS NOT NULL AND t.RepairedDate IS NOT NULL THEN DATEDIFF(DAY,sd.DateValue,t.InspectedDate) END InspectDays,
       CASE WHEN x.ReadyDate IS NOT NULL AND t.RepairedDate IS NOT NULL THEN DATEDIFF(DAY,t.InspectedDate,t.RepairedDate) END RepairDays,
       CASE WHEN x.ReadyDate IS NOT NULL AND t.RepairedDate IS NOT NULL THEN DATEDIFF(DAY,t.RepairedDate,x.ReadyDate) END CleanDays,
       sd.DateValue StartedDate,x.ReadyDate,md.DateValue MoveOutDate,cu.CurrencyCode,
       CASE WHEN x.ReadyDate IS NOT NULL THEN 1 ELSE 0 END IsReady,
       CASE WHEN x.ReadyDate IS NULL THEN 1 ELSE 0 END IsOpen,
       DATEDIFF(DAY,sd.DateValue,x.ReadyDate) CycleDays,
       CASE WHEN x.ReadyDate<=t.RequiredReadyDate THEN 1 ELSE 0 END IsOnTime,
       CASE WHEN x.ReadyDate IS NOT NULL THEN t.TurnCost ELSE 0 END ReadyCost
FROM dw.FactUnitTurn t
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=t.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=t.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey
JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey=u.FloorPlanKey
JOIN dw.DimDate sd ON sd.DateKey=t.TurnStartDateKey
JOIN dw.DimDate md ON md.DateKey=t.MoveOutDateKey
LEFT JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey
CROSS APPLY(SELECT CASE WHEN rd.DateValue<=@AsOfDate THEN rd.DateValue END ReadyDate) x
WHERE sd.DateValue<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsOccupancy(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       d.DateValue SnapshotDate,s.TotalBedCapacity,s.RentableBeds,s.OfflineBeds,s.PhysicalOccupiedBeds OccupiedBeds,s.LeasedBeds,s.RentableBeds-s.LeasedBeds AvailableBeds,
       cu.CurrencyCode,CAST(ROUND(s.RentableBeds*g.RatePerBed,2) AS DECIMAL(19,4)) GrossPotentialRent
FROM dw.FactPropertyOperatingSnapshot s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
/* REV-013: the rate card for the month's academic year, weighted by rentable beds per floor plan. No value unless every floor plan has a rate. */
OUTER APPLY(SELECT CASE WHEN COUNT(*)=COUNT(rc.MonthlyRatePerBed) THEN SUM(fp.Beds*rc.MonthlyRatePerBed)/NULLIF(SUM(fp.Beds),0) END RatePerBed
            FROM(SELECT u.FloorPlanKey,SUM(CAST(u.BedCapacity AS INT)) Beds FROM dw.DimUnit u WHERE u.PropertyKey=s.PropertyKey AND u.IsRentable=1 GROUP BY u.FloorPlanKey) fp
            OUTER APPLY(SELECT TOP(1) c2.MonthlyRatePerBed FROM dw.FactRateCard c2 JOIN dw.DimAcademicYear y ON y.AcademicYearKey=c2.AcademicYearKey
                        WHERE c2.FloorPlanKey=fp.FloorPlanKey AND d.DateValue BETWEEN y.StartDate AND y.EndDate AND c2.EffectiveFromDate<=d.DateValue
                        ORDER BY c2.EffectiveFromDate DESC) rc) g
WHERE s.AcademicTermKey IS NULL AND d.DateValue<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsLeases(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       l.PublicId LeaseId,l.LeaseBusinessCode LeaseCode,lt.LeaseTypeCode,lt.LeaseTypeName,term.TermTypeCode,CASE WHEN l.IsRenewal=1 THEN N'RENEWAL' ELSE N'NEW' END RenewalCode,
       ex.DateValue ExecutedDate,sd.DateValue StartDate,cu.CurrencyCode,CAST(l.AllocatedBedCount AS INT) Beds,CAST(l.IsRenewal AS INT) IsRenewal,
       l.ContractualMonthlyRent MonthlyRent,l.TotalConcessionAmount ConcessionAmount
FROM dw.FactLeaseAgreement l
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=l.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN ref.Currency cu ON cu.CurrencyId=p.CurrencyId
JOIN dw.DimLeaseType lt ON lt.LeaseTypeKey=l.LeaseTypeKey
JOIN dw.DimAcademicTerm term ON term.AcademicTermKey=l.AcademicTermKey
JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
JOIN dw.DimDate sd ON sd.DateKey=l.LeaseStartDateKey
WHERE l.LeaseStatusCode NOT IN(N'CANCELLED',N'OFFERED') AND ex.DateValue<=@AsOfDate;
GO
/* LEA-015 and LEA-008 for DataScope: every executed agreement, with the days it has had and the days to its first cancellation on record. The window is applied by the registry. */
CREATE OR ALTER FUNCTION sem.fnDsCancellations(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       l.PublicId LeaseId,l.LeaseBusinessCode LeaseCode,lt.LeaseTypeCode,lt.LeaseTypeName,term.TermTypeCode,CASE WHEN l.IsRenewal=1 THEN N'RENEWAL' ELSE N'NEW' END RenewalCode,
       ex.DateValue ExecutedDate,CAST(l.AllocatedBedCount AS INT) Beds,DATEDIFF(DAY,ex.DateValue,@AsOfDate) DaysSinceExecution,
       (SELECT TOP(1) DATEDIFF(DAY,ex.DateValue,ed.DateValue) FROM dw.FactLeaseEvent ev JOIN dw.DimDate ed ON ed.DateKey=ev.EventDateKey
         WHERE ev.LeaseKey=l.LeaseKey AND ev.EventTypeCode=N'LEASE_CANCELLED' AND ed.DateValue BETWEEN ex.DateValue AND @AsOfDate
         ORDER BY ed.DateValue) CancelledAfterDays
FROM dw.FactLeaseAgreement l
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=l.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN dw.DimLeaseType lt ON lt.LeaseTypeKey=l.LeaseTypeKey
JOIN dw.DimAcademicTerm term ON term.AcademicTermKey=l.AcademicTermKey
JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
WHERE ex.DateValue<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsReceivables(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       d.DateValue SnapshotDate,s.AgingBucketCode,cu.CurrencyCode,s.OpenBalance,s.PastDueBalance,
       CASE WHEN s.AgingBucketCode IN(N'31_60',N'61_90',N'90_PLUS') THEN s.OpenBalance ELSE 0 END DelinquentBalance
FROM dw.FactReceivableSnapshot s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN ref.Currency cu ON cu.CurrencyId=s.CurrencyId
JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey
WHERE d.DateValue<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsMarketing(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
WITH f AS(
 SELECT s.PropertyKey,s.LeadSourceKey,d.DateValue ActivityDate,s.SpendAmount Spend,0 Prospects,0 Applications,0 Leases
 FROM dw.FactMarketingSpend s JOIN dw.DimDate d ON d.DateKey=s.SpendDateKey JOIN ref.Currency sc ON sc.CurrencyId=s.CurrencyId AND sc.CurrencyCode=N'USD'
 UNION ALL
 SELECT x.PropertyKey,x.LeadSourceKey,d.DateValue,0,1,0,0
 FROM dw.FactProspect x JOIN dw.DimDate d ON d.DateKey=x.FirstInquiryDateKey
 UNION ALL
 SELECT ap.PropertyKey,x.LeadSourceKey,d.DateValue,0,0,1,
        CASE WHEN EXISTS(SELECT 1 FROM dw.FactApplicationStageEvent se JOIN dw.DimLeaseStage st ON st.LeaseStageKey=se.LeaseStageKey JOIN dw.DimDate sd ON sd.DateKey=se.EventDateKey
                         WHERE se.ApplicationKey=ap.ApplicationKey AND st.StageCode=N'EXECUTED' AND se.OutcomeCode=N'EXECUTED' AND sd.DateValue<=@AsOfDate) THEN 1 ELSE 0 END
 FROM dw.FactApplication ap JOIN dw.FactProspect x ON x.ProspectKey=ap.ProspectKey JOIN dw.DimDate d ON d.DateKey=ap.CreatedDateKey)
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       ls.LeadSourceCode,ls.LeadSourceName,ls.ChannelGroupCode,f.ActivityDate,N'USD' CurrencyCode,f.Spend,f.Prospects,f.Applications,f.Leases
FROM f
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=f.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=f.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=f.LeadSourceKey
WHERE f.ActivityDate<=@AsOfDate;
GO
/* DataScope DS6b: each property's latest position in each renewal campaign as of the date. */
CREATE OR ALTER FUNCTION sem.fnDsRenewals(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       e.DateValue EventDate,e.RenewalCohortCode CohortCode,REPLACE(REPLACE(e.RenewalCohortCode,N'RENEWAL-',N''),N'-',N' ') CohortName,
       e.EligibleBeds,e.OffersSentBeds,e.AcceptedBeds,e.ExecutedRenewalBeds,e.DeclinedBeds,e.PendingBeds
FROM(SELECT n.PropertyKey,n.RenewalCohortCode,n.EligibleBeds,n.OffersSentBeds,n.AcceptedBeds,n.ExecutedRenewalBeds,n.DeclinedBeds,n.PendingBeds,d.DateValue,
            ROW_NUMBER() OVER(PARTITION BY n.PropertyKey,n.RenewalCohortCode ORDER BY d.DateValue DESC,n.RenewalEventKey DESC) Position
     FROM dw.FactRenewalEvent n JOIN dw.DimDate d ON d.DateKey=n.EventDateKey WHERE d.DateValue<=@AsOfDate) e
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=e.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=e.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE e.Position=1;
GO
/* R3: the turn board, work order triage and equipment. Triage is an overlay: the work order fact is never changed by the API. */
IF OBJECT_ID(N'app.WorkOrderTriage',N'U') IS NULL CREATE TABLE app.WorkOrderTriage(
 WorkOrderKey BIGINT NOT NULL, PriorityCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(30) NOT NULL, VendorKey BIGINT NULL,
 UpdatedByUserKey BIGINT NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT PK_WorkOrderTriage PRIMARY KEY(WorkOrderKey),
 CONSTRAINT FK_Triage_WorkOrder FOREIGN KEY(WorkOrderKey) REFERENCES dw.FactWorkOrder(WorkOrderKey),
 CONSTRAINT FK_Triage_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_Triage_User FOREIGN KEY(UpdatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Triage_Priority CHECK(PriorityCode IN(N'LOW',N'MEDIUM',N'HIGH',N'CRITICAL')),
 CONSTRAINT CK_Triage_Status CHECK(StatusCode IN(N'OPEN',N'IN_PROGRESS',N'ON_HOLD',N'COMPLETED',N'CANCELLED')));
GO
IF OBJECT_ID(N'app.TurnBoardItem',N'U') IS NULL CREATE TABLE app.TurnBoardItem(
 TurnBoardItemKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, UnitKey BIGINT NOT NULL,
 SeasonCode NVARCHAR(30) NOT NULL, MoveOutDate DATE NOT NULL, MoveInDate DATE NOT NULL, StageCode NVARCHAR(20) NOT NULL, StageEnteredDate DATE NOT NULL,
 VendorKey BIGINT NULL, FailedInspections INT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_TurnBoard_PublicId UNIQUE(PublicId), CONSTRAINT UQ_TurnBoard_Unit UNIQUE(SeasonCode,UnitKey),
 CONSTRAINT FK_TurnBoard_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_TurnBoard_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_TurnBoard_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT CK_TurnBoard_Stage CHECK(StageCode IN(N'INSPECT',N'REPAIR',N'PAINT',N'CLEAN',N'FURNISH',N'SIGN_OFF',N'READY')));
GO
IF OBJECT_ID(N'app.TurnStageEvent',N'U') IS NULL CREATE TABLE app.TurnStageEvent(
 TurnStageEventKey BIGINT IDENTITY PRIMARY KEY, TurnBoardItemKey BIGINT NOT NULL, StageCode NVARCHAR(20) NOT NULL, EventCode NVARCHAR(30) NOT NULL, EventDate DATE NOT NULL, AppUserKey BIGINT NULL,
 CONSTRAINT FK_TurnEvent_Item FOREIGN KEY(TurnBoardItemKey) REFERENCES app.TurnBoardItem(TurnBoardItemKey),
 CONSTRAINT FK_TurnEvent_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* Campus Crew turn crews (CRW5). A batch is the day's work of one crew lead on the units of one building floor at one property in one phase of the turn (repair, paint, clean or furnish). A unit in a batch is
   pending, done or sent back for rework with a fixed reason. The batch only reads the turn board: it never moves a turn's stage or changes the work order or any fact in dw. */
IF OBJECT_ID(N'app.CrewBatch',N'U') IS NULL CREATE TABLE app.CrewBatch(
 CrewBatchKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL, FloorNumber INT NOT NULL,
 PhaseCode NVARCHAR(20) NOT NULL, WorkDate DATE NOT NULL, LeadWorkerKey BIGINT NOT NULL, PlannedByWorkerKey BIGINT NULL, PlannedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CrewBatch_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CrewBatch_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_CrewBatch_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CrewBatch_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT FK_CrewBatch_Lead FOREIGN KEY(LeadWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT FK_CrewBatch_PlannedBy FOREIGN KEY(PlannedByWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT CK_CrewBatch_Phase CHECK(PhaseCode IN(N'REPAIR',N'PAINT',N'CLEAN',N'FURNISH')));
GO
IF OBJECT_ID(N'app.CrewBatchUnit',N'U') IS NULL CREATE TABLE app.CrewBatchUnit(
 CrewBatchUnitKey BIGINT IDENTITY PRIMARY KEY, CrewBatchKey BIGINT NOT NULL, TurnBoardItemKey BIGINT NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'PENDING', ReasonCode NVARCHAR(20) NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL, UpdatedByWorkerKey BIGINT NULL,
 CONSTRAINT UQ_CrewBatchUnit UNIQUE(CrewBatchKey,TurnBoardItemKey),
 CONSTRAINT FK_CrewBatchUnit_Batch FOREIGN KEY(CrewBatchKey) REFERENCES app.CrewBatch(CrewBatchKey),
 CONSTRAINT FK_CrewBatchUnit_Turn FOREIGN KEY(TurnBoardItemKey) REFERENCES app.TurnBoardItem(TurnBoardItemKey),
 CONSTRAINT FK_CrewBatchUnit_Worker FOREIGN KEY(UpdatedByWorkerKey) REFERENCES app.VendorWorker(VendorWorkerKey),
 CONSTRAINT CK_CrewBatchUnit_Status CHECK(StatusCode IN(N'PENDING',N'DONE',N'REWORK')),
 CONSTRAINT CK_CrewBatchUnit_Reason CHECK((StatusCode=N'REWORK' AND ReasonCode IN(N'INCOMPLETE',N'QUALITY',N'PARTS_DELAY',N'NOT_READY',N'FAILED_INSPECTION')) OR (StatusCode<>N'REWORK' AND ReasonCode IS NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewBatch_OrgDate' AND object_id=OBJECT_ID(N'app.CrewBatch')) CREATE INDEX IX_CrewBatch_OrgDate ON app.CrewBatch(OrganizationKey,WorkDate);
GO
IF OBJECT_ID(N'dw.DimEquipment',N'U') IS NULL CREATE TABLE dw.DimEquipment(
 EquipmentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), EquipmentCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL,
 SystemCode NVARCHAR(20) NOT NULL, InstallYear SMALLINT NOT NULL, ExpectedLifeYears SMALLINT NOT NULL, WarrantyEndDate DATE NULL, ConditionScore TINYINT NOT NULL, ReplacementCost DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Equipment_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Equipment_Code UNIQUE(EquipmentCode),
 CONSTRAINT FK_Equipment_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Equipment_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT CK_Equipment_Condition CHECK(ConditionScore BETWEEN 1 AND 5));
GO
IF OBJECT_ID(N'dw.FactEquipmentRepair',N'U') IS NULL CREATE TABLE dw.FactEquipmentRepair(
 EquipmentRepairKey BIGINT IDENTITY PRIMARY KEY, EquipmentKey BIGINT NOT NULL, RepairDate DATE NOT NULL, Cost DECIMAL(19,4) NOT NULL, ResolutionCode NVARCHAR(30) NOT NULL,
 CONSTRAINT FK_EquipmentRepair_Equipment FOREIGN KEY(EquipmentKey) REFERENCES dw.DimEquipment(EquipmentKey));
GO
IF OBJECT_ID(N'app.PreventiveTask',N'U') IS NULL CREATE TABLE app.PreventiveTask(
 PreventiveTaskKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), EquipmentKey BIGINT NOT NULL, DueDate DATE NOT NULL,
 CompletedDate DATE NULL, CompletedByUserKey BIGINT NULL,
 CONSTRAINT UQ_Preventive_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Preventive_Equipment FOREIGN KEY(EquipmentKey) REFERENCES dw.DimEquipment(EquipmentKey),
 CONSTRAINT FK_Preventive_User FOREIGN KEY(CompletedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* The exception rule kinds grew with this batch (and again with Campus Living CL7). An existing database has the older CHECK: replace it once. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ExceptionRule_Kind' AND definition NOT LIKE N'%LARGE_EVENTS_AHEAD_ABOVE%')
 ALTER TABLE ops.ExceptionRule DROP CONSTRAINT CK_ExceptionRule_Kind;
GO
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ExceptionRule_Kind')
 ALTER TABLE ops.ExceptionRule ADD CONSTRAINT CK_ExceptionRule_Kind CHECK(RuleKindCode IN(N'OCCUPANCY_BELOW',N'PAST_DUE_ABOVE',N'OVERDUE_WORK_ORDERS_ABOVE',N'DATASET_STATUS_AT_LEAST',N'TURNS_AT_RISK_ABOVE',N'PREVENTIVE_OVERDUE_ABOVE',N'BROKEN_PROMISES_ABOVE',N'VENDOR_UNINSURED_ABOVE',N'COVENANT_HEADROOM_BELOW',N'INSPECTIONS_OVERDUE_ABOVE',N'VACANT_POSITIONS_ABOVE',N'BUDGET_COMMITTED_ABOVE',N'CONTRACTS_UNREVIEWED_ABOVE',N'DUPLICATE_INVOICES_ABOVE',N'NEW_SUPPLY_ABOVE',N'ENROLMENT_CHANGE_BELOW',N'NO_TOUR_SPEND_ABOVE',N'SCORE_DROP_ABOVE',N'DEBT_MATURING_ABOVE',N'PLANS_NOT_SELLING_ABOVE',N'PLANS_SOLD_EARLY_ABOVE',N'CONCESSION_OVER_CAP_ABOVE',N'COLLECTION_RATE_BELOW',N'ROLL_TO_60_ABOVE',N'TURNS_STUCK_ABOVE',N'TURN_FAILURES_ABOVE',N'REPEAT_FAILURES_ABOVE',N'URGENT_ELECTRICAL_ABOVE',N'RESIDENT_REQUESTS_OVERDUE_ABOVE',N'RESIDENT_DISPUTES_ABOVE',N'RESIDENT_LOW_PULSES_ABOVE',N'RESIDENT_URGENT_UNANSWERED_ABOVE',N'LEADS_UNANSWERED_ABOVE',N'RENEWALS_LAPSED_ABOVE',N'RENT_UNBILLED_ABOVE',N'CHECKS_STALE_ABOVE',N'ARRIVALS_UNCONFIRMED_ABOVE',N'DEPOSITS_OVERDUE_ABOVE',N'PAYMENTS_RETURNED_ABOVE',N'ADDONS_UNBILLED_ABOVE',N'STAY_CONFLICTS_ABOVE',N'ARRIVAL_SLOTS_OVER_ABOVE',N'TAX_APPEALS_CLOSING_ABOVE',N'RESERVES_SHORT_ABOVE',N'DILIGENCE_OVERDUE_ABOVE',N'SERVICE_MEASURES_MISSED_ABOVE',N'CONTINUITY_LAPSED_ABOVE',N'ENERGY_FILINGS_OVERDUE_ABOVE',N'LICENCES_EXPIRED_ABOVE',N'UNIT_ISSUES_LATE_ABOVE',N'OPENING_ITEMS_LATE_ABOVE',N'LISTINGS_MISSING_FEES_ABOVE',N'REQUESTS_UNREPLIED_ABOVE',N'PROGRAMME_THIN_ABOVE',N'LOW_REVIEWS_UNANSWERED_ABOVE',N'NETWORK_BREACH_DAYS_ABOVE',N'LIVE_FOBS_ABOVE',N'SERVICE_WORK_LATE_ABOVE',N'URGENT_PART_WAITS_ABOVE',N'LARGE_EVENTS_AHEAD_ABOVE'));
GO
/* ACTION FOLLOW-THROUGH (expansion batch 2, B3). A measure on an action, team queues, hand-offs the receiver accepts, requests for information and frozen table snapshots. */
IF OBJECT_ID(N'app.ActionMeasure',N'U') IS NULL CREATE TABLE app.ActionMeasure(
 ActionMeasureKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, MeasureCode NVARCHAR(40) NOT NULL, BaselineDate DATE NOT NULL, BaselineValue DECIMAL(19,4) NULL,
 CONSTRAINT UQ_ActionMeasure_Action UNIQUE(ActionItemKey),
 CONSTRAINT FK_ActionMeasure_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT CK_ActionMeasure_Code CHECK(MeasureCode IN(N'LEASED_OCCUPANCY',N'PHYSICAL_OCCUPANCY',N'RESIDENT_PAST_DUE',N'OPEN_WORK_ORDERS')));
IF OBJECT_ID(N'app.ActionTeam',N'U') IS NULL CREATE TABLE app.ActionTeam(
 ActionTeamKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, RoleCode NVARCHAR(50) NOT NULL, ClaimedByUserKey BIGINT NULL, ClaimedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ActionTeam_Action UNIQUE(ActionItemKey),
 CONSTRAINT FK_ActionTeam_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionTeam_Claimer FOREIGN KEY(ClaimedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.ActionHandoff',N'U') IS NULL CREATE TABLE app.ActionHandoff(
 ActionHandoffKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ActionItemKey BIGINT NOT NULL, FromUserKey BIGINT NOT NULL, ToUserKey BIGINT NOT NULL,
 Note NVARCHAR(300) NULL, StatusCode NVARCHAR(20) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ActionHandoff_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ActionHandoff_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionHandoff_From FOREIGN KEY(FromUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ActionHandoff_To FOREIGN KEY(ToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ActionHandoff_Status CHECK(StatusCode IN(N'PENDING',N'ACCEPTED',N'RETURNED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ActionHandoff_Pending' AND object_id=OBJECT_ID(N'app.ActionHandoff'))
 CREATE UNIQUE INDEX UX_ActionHandoff_Pending ON app.ActionHandoff(ActionItemKey) WHERE StatusCode=N'PENDING';
IF OBJECT_ID(N'app.ActionRequest',N'U') IS NULL CREATE TABLE app.ActionRequest(
 ActionRequestKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ActionItemKey BIGINT NOT NULL, AskedByUserKey BIGINT NOT NULL, AskedOfUserKey BIGINT NOT NULL,
 Question NVARCHAR(500) NOT NULL, Answer NVARCHAR(1000) NULL, CreatedAtUtc DATETIME2(3) NOT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ActionRequest_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ActionRequest_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionRequest_By FOREIGN KEY(AskedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ActionRequest_Of FOREIGN KEY(AskedOfUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.PageSnapshot',N'U') IS NULL CREATE TABLE app.PageSnapshot(
 PageSnapshotKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), Title NVARCHAR(120) NOT NULL, DashboardCode NVARCHAR(30) NOT NULL, WidgetCode NVARCHAR(60) NOT NULL,
 AsOfDate DATE NOT NULL, ContentJson NVARCHAR(MAX) NOT NULL, StatusCode NVARCHAR(20) NOT NULL, CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_PageSnapshot_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PageSnapshot_Creator FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_PageSnapshot_Approver FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_PageSnapshot_Status CHECK(StatusCode IN(N'DRAFT',N'APPROVED',N'DISCARDED')),
 CONSTRAINT CK_PageSnapshot_SecondPerson CHECK(ApprovedByUserKey IS NULL OR ApprovedByUserKey<>CreatedByUserKey));
IF OBJECT_ID(N'app.PageSnapshotProperty',N'U') IS NULL CREATE TABLE app.PageSnapshotProperty(
 PageSnapshotPropertyKey BIGINT IDENTITY PRIMARY KEY, PageSnapshotKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT UQ_PageSnapshotProperty UNIQUE(PageSnapshotKey,PropertyKey),
 CONSTRAINT FK_PageSnapshotProperty_Snapshot FOREIGN KEY(PageSnapshotKey) REFERENCES app.PageSnapshot(PageSnapshotKey),
 CONSTRAINT FK_PageSnapshotProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
CREATE OR ALTER TRIGGER app.trgPageSnapshotImmutable ON app.PageSnapshot AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted d JOIN inserted i ON i.PageSnapshotKey=d.PageSnapshotKey
           WHERE i.ContentJson<>d.ContentJson OR i.AsOfDate<>d.AsOfDate OR i.CreatedByUserKey<>d.CreatedByUserKey OR i.DashboardCode<>d.DashboardCode OR i.WidgetCode<>d.WidgetCode
              OR d.StatusCode<>N'DRAFT')
 BEGIN
  THROW 51000,N'A snapshot''s figures never change.',1;
 END
END;
GO
/* REVIEWS (expansion batch 3: R4 to R7). Facts are read-only; what people manage is app.ReviewRecord. Everything is synthetic. */
IF OBJECT_ID(N'dw.FactVendorContract',N'U') IS NULL CREATE TABLE dw.FactVendorContract(
 VendorContractKey BIGINT IDENTITY PRIMARY KEY, ContractCode NVARCHAR(40) NOT NULL, VendorKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, CategoryCode NVARCHAR(40) NOT NULL,
 AnnualValue DECIMAL(19,4) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL, NoticeDays INT NOT NULL, InsuranceExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_VendorContract_Code UNIQUE(ContractCode),
 CONSTRAINT FK_VendorContract_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_VendorContract_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactCategoryBudget',N'U') IS NULL CREATE TABLE dw.FactCategoryBudget(
 CategoryBudgetKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CategoryCode NVARCHAR(40) NOT NULL, FiscalYear INT NOT NULL, BudgetAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_CategoryBudget UNIQUE(PropertyKey,CategoryCode,FiscalYear),
 CONSTRAINT FK_CategoryBudget_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactPurchaseOrder',N'U') IS NULL CREATE TABLE dw.FactPurchaseOrder(
 PurchaseOrderKey BIGINT IDENTITY PRIMARY KEY, PurchaseOrderCode NVARCHAR(40) NOT NULL, VendorKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, CategoryCode NVARCHAR(40) NOT NULL,
 OrderDate DATE NOT NULL, Amount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_PurchaseOrder_Code UNIQUE(PurchaseOrderCode),
 CONSTRAINT FK_PurchaseOrder_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_PurchaseOrder_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactVendorInvoice',N'U') IS NULL CREATE TABLE dw.FactVendorInvoice(
 VendorInvoiceKey BIGINT IDENTITY PRIMARY KEY, InvoiceCode NVARCHAR(40) NOT NULL, PurchaseOrderKey BIGINT NULL, VendorKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 VendorReference NVARCHAR(40) NOT NULL, InvoiceDate DATE NOT NULL, ReceivedDate DATE NOT NULL, PaidDate DATE NULL, Amount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_VendorInvoice_Code UNIQUE(InvoiceCode),
 CONSTRAINT FK_VendorInvoice_PurchaseOrder FOREIGN KEY(PurchaseOrderKey) REFERENCES dw.FactPurchaseOrder(PurchaseOrderKey),
 CONSTRAINT FK_VendorInvoice_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT FK_VendorInvoice_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactUtilityReading',N'U') IS NULL CREATE TABLE dw.FactUtilityReading(
 UtilityReadingKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL, UtilityCode NVARCHAR(20) NOT NULL, MonthStartDate DATE NOT NULL,
 Consumption DECIMAL(19,4) NOT NULL, Cost DECIMAL(19,4) NOT NULL, DegreeDays INT NOT NULL, IsEstimated BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_UtilityReading UNIQUE(BuildingKey,UtilityCode,MonthStartDate),
 CONSTRAINT FK_UtilityReading_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UtilityReading_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey));
IF OBJECT_ID(N'dw.FactCampusEnrolment',N'U') IS NULL CREATE TABLE dw.FactCampusEnrolment(
 CampusEnrolmentKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, FallYear INT NOT NULL, Enrolment INT NOT NULL, Applications INT NOT NULL, Admits INT NOT NULL,
 MarketBeds INT NOT NULL, SourceDate DATE NOT NULL, ConfidenceCode NVARCHAR(10) NOT NULL,
 CONSTRAINT UQ_CampusEnrolment UNIQUE(CampusKey,FallYear),
 CONSTRAINT FK_CampusEnrolment_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactSupplyPipeline',N'U') IS NULL CREATE TABLE dw.FactSupplyPipeline(
 SupplyPipelineKey BIGINT IDENTITY PRIMARY KEY, PipelineCode NVARCHAR(40) NOT NULL, CampusKey BIGINT NOT NULL, SupplyName NVARCHAR(160) NOT NULL, Beds INT NOT NULL, DeliveryYear INT NOT NULL,
 StageCode NVARCHAR(30) NOT NULL, DistanceKm DECIMAL(6,2) NOT NULL, SourceDate DATE NOT NULL, ConfidenceCode NVARCHAR(10) NOT NULL,
 CONSTRAINT UQ_SupplyPipeline_Code UNIQUE(PipelineCode),
 CONSTRAINT FK_SupplyPipeline_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactCampaign',N'U') IS NULL CREATE TABLE dw.FactCampaign(
 CampaignKey BIGINT IDENTITY PRIMARY KEY, CampaignCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, ChannelCode NVARCHAR(40) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL,
 Budget DECIMAL(19,4) NOT NULL, Spend DECIMAL(19,4) NOT NULL, Impressions INT NOT NULL, Clicks INT NOT NULL, Leads INT NOT NULL, Tours INT NOT NULL, Applications INT NOT NULL, Leases INT NOT NULL,
 CONSTRAINT UQ_Campaign_Code UNIQUE(CampaignCode),
 CONSTRAINT FK_Campaign_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactResidentSurvey',N'U') IS NULL CREATE TABLE dw.FactResidentSurvey(
 ResidentSurveyKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, ResponseCount INT NOT NULL, ScoreSum INT NOT NULL, ServiceRatingCount INT NOT NULL, ServiceRatingSum INT NOT NULL,
 CONSTRAINT UQ_ResidentSurvey UNIQUE(PropertyKey,MonthStartDate),
 CONSTRAINT FK_ResidentSurvey_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactMoveOutReason',N'U') IS NULL CREATE TABLE dw.FactMoveOutReason(
 MoveOutReasonKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, ReasonCode NVARCHAR(30) NOT NULL, MoveOuts INT NOT NULL,
 CONSTRAINT UQ_MoveOutReason UNIQUE(PropertyKey,MonthStartDate,ReasonCode),
 CONSTRAINT FK_MoveOutReason_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactLoan',N'U') IS NULL CREATE TABLE dw.FactLoan(
 LoanKey BIGINT IDENTITY PRIMARY KEY, LoanCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, LenderName NVARCHAR(120) NOT NULL, Balance DECIMAL(19,4) NOT NULL, RatePercent DECIMAL(7,4) NOT NULL,
 IsFixedRate BIT NOT NULL, MaturityDate DATE NOT NULL, MinimumDscr DECIMAL(6,3) NOT NULL,
 CONSTRAINT UQ_Loan_Code UNIQUE(LoanCode),
 CONSTRAINT FK_Loan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactCovenantTest',N'U') IS NULL CREATE TABLE dw.FactCovenantTest(
 CovenantTestKey BIGINT IDENTITY PRIMARY KEY, LoanKey BIGINT NOT NULL, TestDate DATE NOT NULL, TrailingNoi DECIMAL(19,4) NOT NULL, TrailingDebtService DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_CovenantTest UNIQUE(LoanKey,TestDate),
 CONSTRAINT FK_CovenantTest_Loan FOREIGN KEY(LoanKey) REFERENCES dw.FactLoan(LoanKey));
IF OBJECT_ID(N'dw.FactProjectContingency',N'U') IS NULL CREATE TABLE dw.FactProjectContingency(
 ProjectContingencyKey BIGINT IDENTITY PRIMARY KEY, ProjectKey BIGINT NOT NULL, ContingencyBudget DECIMAL(19,4) NOT NULL, PercentComplete DECIMAL(5,2) NOT NULL,
 CONSTRAINT UQ_ProjectContingency UNIQUE(ProjectKey),
 CONSTRAINT FK_ProjectContingency_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
IF OBJECT_ID(N'dw.FactCloseTask',N'U') IS NULL CREATE TABLE dw.FactCloseTask(
 CloseTaskKey BIGINT IDENTITY PRIMARY KEY, TaskCode NVARCHAR(60) NOT NULL, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, TaskName NVARCHAR(120) NOT NULL, DueDate DATE NOT NULL, CompletedDate DATE NULL,
 CONSTRAINT UQ_CloseTask_Code UNIQUE(TaskCode),
 CONSTRAINT FK_CloseTask_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactStaffPosition',N'U') IS NULL CREATE TABLE dw.FactStaffPosition(
 StaffPositionKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, RoleCode NVARCHAR(40) NOT NULL, BudgetedFte DECIMAL(6,2) NOT NULL, FilledFte DECIMAL(6,2) NOT NULL,
 CONSTRAINT UQ_StaffPosition UNIQUE(PropertyKey,RoleCode),
 CONSTRAINT FK_StaffPosition_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactStaffWeek',N'U') IS NULL CREATE TABLE dw.FactStaffWeek(
 StaffWeekKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, RoleCode NVARCHAR(40) NOT NULL, WeekStartDate DATE NOT NULL, ScheduledHours DECIMAL(9,2) NOT NULL, OvertimeHours DECIMAL(9,2) NOT NULL, WorkItems INT NOT NULL,
 CONSTRAINT UQ_StaffWeek UNIQUE(PropertyKey,RoleCode,WeekStartDate),
 CONSTRAINT FK_StaffWeek_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactSafetyIncident',N'U') IS NULL CREATE TABLE dw.FactSafetyIncident(
 SafetyIncidentKey BIGINT IDENTITY PRIMARY KEY, IncidentCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, IncidentDate DATE NOT NULL, CategoryCode NVARCHAR(30) NOT NULL, SeverityCode NVARCHAR(10) NOT NULL,
 CONSTRAINT UQ_SafetyIncident_Code UNIQUE(IncidentCode),
 CONSTRAINT FK_SafetyIncident_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactSafetyInspection',N'U') IS NULL CREATE TABLE dw.FactSafetyInspection(
 SafetyInspectionKey BIGINT IDENTITY PRIMARY KEY, InspectionCode NVARCHAR(60) NOT NULL, PropertyKey BIGINT NOT NULL, InspectionTypeCode NVARCHAR(30) NOT NULL, DueDate DATE NOT NULL, CompletedDate DATE NULL, ResultCode NVARCHAR(10) NULL,
 CONSTRAINT UQ_SafetyInspection_Code UNIQUE(InspectionCode),
 CONSTRAINT FK_SafetyInspection_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactInsurancePolicy',N'U') IS NULL CREATE TABLE dw.FactInsurancePolicy(
 InsurancePolicyKey BIGINT IDENTITY PRIMARY KEY, PolicyCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, CoverCode NVARCHAR(30) NOT NULL, AnnualPremium DECIMAL(19,4) NOT NULL, LimitAmount DECIMAL(19,4) NOT NULL, ExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_InsurancePolicy_Code UNIQUE(PolicyCode),
 CONSTRAINT FK_InsurancePolicy_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactInsuranceClaim',N'U') IS NULL CREATE TABLE dw.FactInsuranceClaim(
 InsuranceClaimKey BIGINT IDENTITY PRIMARY KEY, ClaimCode NVARCHAR(40) NOT NULL, InsurancePolicyKey BIGINT NOT NULL, ClaimDate DATE NOT NULL, Amount DECIMAL(19,4) NOT NULL, ClaimStatusCode NVARCHAR(10) NOT NULL,
 CONSTRAINT UQ_InsuranceClaim_Code UNIQUE(ClaimCode),
 CONSTRAINT FK_InsuranceClaim_InsurancePolicy FOREIGN KEY(InsurancePolicyKey) REFERENCES dw.FactInsurancePolicy(InsurancePolicyKey));
IF OBJECT_ID(N'dw.FactRiskItem',N'U') IS NULL CREATE TABLE dw.FactRiskItem(
 RiskItemKey BIGINT IDENTITY PRIMARY KEY, RiskCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, Likelihood TINYINT NOT NULL, Impact TINYINT NOT NULL, OwnerRoleCode NVARCHAR(50) NOT NULL, NextReviewDate DATE NOT NULL,
 CONSTRAINT UQ_RiskItem_Code UNIQUE(RiskCode),
 CONSTRAINT FK_RiskItem_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_RiskItem_Scores CHECK(Likelihood BETWEEN 1 AND 5 AND Impact BETWEEN 1 AND 5));
IF OBJECT_ID(N'app.ReviewRecord',N'U') IS NULL CREATE TABLE app.ReviewRecord(
 ReviewRecordKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ReviewCode NVARCHAR(30) NOT NULL, KindCode NVARCHAR(40) NOT NULL,
 PropertyKey BIGINT NULL, ProjectKey BIGINT NULL, SubjectCode NVARCHAR(60) NULL, Title NVARCHAR(160) NOT NULL, Amount DECIMAL(19,4) NULL, SecondAmount DECIMAL(19,4) NULL, ThirdAmount DECIMAL(19,4) NULL, FourthAmount DECIMAL(19,4) NULL, FifthAmount DECIMAL(19,4) NULL,
 TargetDate DATE NULL, ChoiceCode NVARCHAR(40) NULL, Note NVARCHAR(500) NULL, StatusCode NVARCHAR(20) NOT NULL, RequestedByUserKey BIGINT NOT NULL, RequestedDate DATE NOT NULL,
 ReviewedByUserKey BIGINT NULL, DecidedByUserKey BIGINT NULL, DecidedDate DATE NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ReviewRecord_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ReviewRecord_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ReviewRecord_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_ReviewRecord_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReviewRecord_Reviewer FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReviewRecord_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ReviewRecord_Anchor CHECK(PropertyKey IS NOT NULL OR ProjectKey IS NOT NULL),
 CONSTRAINT CK_ReviewRecord_Status CHECK(StatusCode IN(N'PENDING',N'REVIEWED',N'APPROVED',N'REJECTED',N'OPEN',N'DONE')),
 CONSTRAINT CK_ReviewRecord_SecondPerson CHECK(StatusCode NOT IN(N'APPROVED',N'REJECTED') OR DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ReviewRecord_OpenSubject' AND object_id=OBJECT_ID(N'app.ReviewRecord'))
 CREATE UNIQUE INDEX UX_ReviewRecord_OpenSubject ON app.ReviewRecord(ReviewCode,KindCode,SubjectCode) WHERE SubjectCode IS NOT NULL AND StatusCode IN(N'PENDING',N'REVIEWED',N'OPEN');
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReviewRecord_Review' AND object_id=OBJECT_ID(N'app.ReviewRecord'))
 CREATE INDEX IX_ReviewRecord_Review ON app.ReviewRecord(ReviewCode,PropertyKey);
/* Workflow records (industry expansion V0): what makes up a record's total, what happened to it and the reference codes of documents held elsewhere. Never a file or a link. */
IF OBJECT_ID(N'app.ReviewRecordLine',N'U') IS NULL CREATE TABLE app.ReviewRecordLine(
 ReviewRecordLineKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ReviewRecordKey BIGINT NOT NULL, Description NVARCHAR(160) NOT NULL, Amount DECIMAL(19,4) NOT NULL,
 AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL, RemovedByUserKey BIGINT NULL, RemovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ReviewRecordLine_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ReviewRecordLine_Record FOREIGN KEY(ReviewRecordKey) REFERENCES app.ReviewRecord(ReviewRecordKey),
 CONSTRAINT FK_ReviewRecordLine_Adder FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ReviewRecordLine_Remover FOREIGN KEY(RemovedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReviewRecordLine_Record' AND object_id=OBJECT_ID(N'app.ReviewRecordLine')) CREATE INDEX IX_ReviewRecordLine_Record ON app.ReviewRecordLine(ReviewRecordKey);
IF OBJECT_ID(N'app.ReviewRecordEvent',N'U') IS NULL CREATE TABLE app.ReviewRecordEvent(
 ReviewRecordEventKey BIGINT IDENTITY PRIMARY KEY, ReviewRecordKey BIGINT NOT NULL, FromStatusCode NVARCHAR(20) NULL, ToStatusCode NVARCHAR(20) NOT NULL, ByUserKey BIGINT NOT NULL,
 AtUtc DATETIME2(3) NOT NULL, BusinessDate DATE NOT NULL, Note NVARCHAR(500) NULL,
 CONSTRAINT FK_ReviewRecordEvent_Record FOREIGN KEY(ReviewRecordKey) REFERENCES app.ReviewRecord(ReviewRecordKey),
 CONSTRAINT FK_ReviewRecordEvent_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReviewRecordEvent_Record' AND object_id=OBJECT_ID(N'app.ReviewRecordEvent')) CREATE INDEX IX_ReviewRecordEvent_Record ON app.ReviewRecordEvent(ReviewRecordKey);
IF OBJECT_ID(N'app.ReviewRecordEvidence',N'U') IS NULL CREATE TABLE app.ReviewRecordEvidence(
 ReviewRecordEvidenceKey BIGINT IDENTITY PRIMARY KEY, ReviewRecordKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, ReferenceCode NVARCHAR(60) NOT NULL, AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ReviewRecordEvidence_Code UNIQUE(ReviewRecordKey,ReferenceCode),
 CONSTRAINT FK_ReviewRecordEvidence_Record FOREIGN KEY(ReviewRecordKey) REFERENCES app.ReviewRecord(ReviewRecordKey),
 CONSTRAINT FK_ReviewRecordEvidence_Adder FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* Batch 3 completion: tariffs and resident utility overage, monthly campaign results and events, and the floor a unit is on. */
IF COL_LENGTH(N'dw.DimUnit',N'FloorNumber') IS NULL ALTER TABLE dw.DimUnit ADD FloorNumber TINYINT NOT NULL CONSTRAINT DF_DimUnit_Floor DEFAULT(1);
GO
IF OBJECT_ID(N'dw.FactUtilityTariff',N'U') IS NULL CREATE TABLE dw.FactUtilityTariff(
 UtilityTariffKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, UtilityCode NVARCHAR(20) NOT NULL, EffectiveFromDate DATE NOT NULL, UnitRate DECIMAL(9,4) NOT NULL,
 CONSTRAINT UQ_UtilityTariff UNIQUE(PropertyKey,UtilityCode,EffectiveFromDate),
 CONSTRAINT FK_UtilityTariff_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactUtilityOverage',N'U') IS NULL CREATE TABLE dw.FactUtilityOverage(
 UtilityOverageKey BIGINT IDENTITY PRIMARY KEY, OverageCode NVARCHAR(60) NOT NULL, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL, UtilityCode NVARCHAR(20) NOT NULL,
 MonthStartDate DATE NOT NULL, CapQuantity DECIMAL(19,4) NOT NULL, ActualQuantity DECIMAL(19,4) NOT NULL, OverageAmount DECIMAL(19,4) NOT NULL, AccountCount INT NOT NULL,
 CONSTRAINT UQ_UtilityOverage_Code UNIQUE(OverageCode),
 CONSTRAINT FK_UtilityOverage_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_UtilityOverage_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey));
IF OBJECT_ID(N'dw.FactCampaignMonth',N'U') IS NULL CREATE TABLE dw.FactCampaignMonth(
 CampaignMonthKey BIGINT IDENTITY PRIMARY KEY, CampaignKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, Spend DECIMAL(19,4) NOT NULL, Leads INT NOT NULL, Tours INT NOT NULL, Leases INT NOT NULL,
 CONSTRAINT UQ_CampaignMonth UNIQUE(CampaignKey,MonthStartDate),
 CONSTRAINT FK_CampaignMonth_Campaign FOREIGN KEY(CampaignKey) REFERENCES dw.FactCampaign(CampaignKey));
IF OBJECT_ID(N'dw.FactCampaignEvent',N'U') IS NULL CREATE TABLE dw.FactCampaignEvent(
 CampaignEventKey BIGINT IDENTITY PRIMARY KEY, EventCode NVARCHAR(40) NOT NULL, PropertyKey BIGINT NOT NULL, EventDate DATE NOT NULL, EventTypeCode NVARCHAR(30) NOT NULL, Attendees INT NOT NULL, Leads INT NOT NULL,
 CONSTRAINT UQ_CampaignEvent_Code UNIQUE(EventCode),
 CONSTRAINT FK_CampaignEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* R8: working together. Replies and resolution sit beside a note and are visible exactly where the note is. Collections hold links to pages, never data. */
IF OBJECT_ID(N'app.AnnotationReply',N'U') IS NULL CREATE TABLE app.AnnotationReply(
 AnnotationReplyKey BIGINT IDENTITY PRIMARY KEY, AnnotationKey BIGINT NOT NULL, AuthorUserKey BIGINT NOT NULL, BodyText NVARCHAR(1000) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_AnnotationReply_Note FOREIGN KEY(AnnotationKey) REFERENCES app.Annotation(AnnotationKey),
 CONSTRAINT FK_AnnotationReply_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.AnnotationResolution',N'U') IS NULL CREATE TABLE app.AnnotationResolution(
 AnnotationResolutionKey BIGINT IDENTITY PRIMARY KEY, AnnotationKey BIGINT NOT NULL, ResolvedByUserKey BIGINT NOT NULL, ResolvedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_AnnotationResolution UNIQUE(AnnotationKey),
 CONSTRAINT FK_AnnotationResolution_Note FOREIGN KEY(AnnotationKey) REFERENCES app.Annotation(AnnotationKey),
 CONSTRAINT FK_AnnotationResolution_User FOREIGN KEY(ResolvedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.SavedViewShare',N'U') IS NULL CREATE TABLE app.SavedViewShare(
 SavedViewShareKey BIGINT IDENTITY PRIMARY KEY, SavedViewKey BIGINT NOT NULL, AppUserKey BIGINT NULL, RoleCode NVARCHAR(50) NULL,
 CONSTRAINT FK_SavedViewShare_View FOREIGN KEY(SavedViewKey) REFERENCES app.SavedView(SavedViewKey) ON DELETE CASCADE,
 CONSTRAINT FK_SavedViewShare_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SavedViewShare_Who CHECK(AppUserKey IS NOT NULL OR RoleCode IS NOT NULL));
/* DataScope DS6d: a person's own saved sets of properties. A set holds properties only, never people, and gives no access: it is read through the reader's own scope. */
IF OBJECT_ID(N'app.Analysis',N'U') IS NULL CREATE TABLE app.Analysis(
 AnalysisKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OwnerUserKey BIGINT NOT NULL, AnalysisName NVARCHAR(120) NOT NULL,
 KindCode NVARCHAR(8) NOT NULL, VisibilityCode NVARCHAR(8) NOT NULL, DatasetCode NVARCHAR(20) NULL, AddressText NVARCHAR(2000) NULL, StepsJson NVARCHAR(MAX) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_Analysis_PublicId UNIQUE(PublicId), CONSTRAINT FK_Analysis_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Analysis_Kind CHECK(KindCode IN(N'ANALYSIS',N'STORY')),
 CONSTRAINT CK_Analysis_Content CHECK((KindCode=N'ANALYSIS' AND AddressText IS NOT NULL AND StepsJson IS NULL) OR (KindCode=N'STORY' AND StepsJson IS NOT NULL AND AddressText IS NULL)),
 CONSTRAINT CK_Analysis_Json CHECK(StepsJson IS NULL OR ISJSON(StepsJson)=1));
/* DataScope DS8: a saved analysis or story. It keeps the screen's address (codes and member keys), never a figure, and gives no access. */
IF COL_LENGTH(N'app.Analysis',N'DescriptionText') IS NULL ALTER TABLE app.Analysis ADD DescriptionText NVARCHAR(500) NULL;
IF COL_LENGTH(N'app.Analysis',N'IntendedUseText') IS NULL ALTER TABLE app.Analysis ADD IntendedUseText NVARCHAR(300) NULL;
IF COL_LENGTH(N'app.Analysis',N'NotesText') IS NULL ALTER TABLE app.Analysis ADD NotesText NVARCHAR(2000) NULL;
IF COL_LENGTH(N'app.Analysis',N'TeamRoleCode') IS NULL ALTER TABLE app.Analysis ADD TeamRoleCode NVARCHAR(50) NULL;
GO
/* DataScope P3: sharing with a role, and the arrangements a change replaced. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Analysis_Visibility' AND definition NOT LIKE N'%TEAM%') ALTER TABLE app.Analysis DROP CONSTRAINT CK_Analysis_Visibility;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Analysis_Visibility') ALTER TABLE app.Analysis ADD CONSTRAINT CK_Analysis_Visibility CHECK(VisibilityCode IN(N'PERSONAL',N'TEAM',N'SHARED',N'STARTER'));
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Analysis_Team') ALTER TABLE app.Analysis ADD CONSTRAINT CK_Analysis_Team CHECK((VisibilityCode=N'TEAM' AND TeamRoleCode IS NOT NULL) OR (VisibilityCode<>N'TEAM' AND TeamRoleCode IS NULL));
IF OBJECT_ID(N'app.AnalysisVersion',N'U') IS NULL CREATE TABLE app.AnalysisVersion(
 AnalysisVersionKey BIGINT IDENTITY PRIMARY KEY, AnalysisKey BIGINT NOT NULL, VersionNumber INT NOT NULL, AddressText NVARCHAR(2000) NULL, StepsJson NVARCHAR(MAX) NULL, ReplacedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_AnalysisVersion_Number UNIQUE(AnalysisKey,VersionNumber), CONSTRAINT FK_AnalysisVersion_Analysis FOREIGN KEY(AnalysisKey) REFERENCES app.Analysis(AnalysisKey) ON DELETE CASCADE,
 CONSTRAINT CK_AnalysisVersion_Json CHECK(StepsJson IS NULL OR ISJSON(StepsJson)=1));
IF OBJECT_ID(N'app.AnalysisSet',N'U') IS NULL CREATE TABLE app.AnalysisSet(
 AnalysisSetKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OwnerUserKey BIGINT NOT NULL, SetName NVARCHAR(80) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_AnalysisSet_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AnalysisSet_Name UNIQUE(OwnerUserKey,SetName), CONSTRAINT FK_AnalysisSet_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.AnalysisSetProperty',N'U') IS NULL CREATE TABLE app.AnalysisSetProperty(
 AnalysisSetPropertyKey BIGINT IDENTITY PRIMARY KEY, AnalysisSetKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT UQ_AnalysisSetProperty UNIQUE(AnalysisSetKey,PropertyKey), CONSTRAINT FK_AnalysisSetProperty_Set FOREIGN KEY(AnalysisSetKey) REFERENCES app.AnalysisSet(AnalysisSetKey) ON DELETE CASCADE,
 CONSTRAINT FK_AnalysisSetProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'app.ViewCollection',N'U') IS NULL CREATE TABLE app.ViewCollection(
 CollectionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OwnerUserKey BIGINT NOT NULL, Title NVARCHAR(120) NOT NULL, TeamRoleCode NVARCHAR(50) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ViewCollection_PublicId UNIQUE(PublicId), CONSTRAINT FK_ViewCollection_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.ViewCollectionItem',N'U') IS NULL CREATE TABLE app.ViewCollectionItem(
 CollectionItemKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CollectionKey BIGINT NOT NULL, Title NVARCHAR(120) NOT NULL, Route NVARCHAR(300) NOT NULL,
 CONSTRAINT UQ_ViewCollectionItem_PublicId UNIQUE(PublicId), CONSTRAINT FK_ViewCollectionItem_Collection FOREIGN KEY(CollectionKey) REFERENCES app.ViewCollection(CollectionKey) ON DELETE CASCADE);
IF OBJECT_ID(N'app.Decision',N'U') IS NULL CREATE TABLE app.Decision(
 DecisionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), DecidedByUserKey BIGINT NOT NULL, PropertyKey BIGINT NULL, MeetingPackKey BIGINT NULL, ActionItemKey BIGINT NULL, Title NVARCHAR(160) NOT NULL, Detail NVARCHAR(1000) NULL, DecidedDate DATE NOT NULL,
 CONSTRAINT FK_Decision_User FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Decision_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Decision_Pack FOREIGN KEY(MeetingPackKey) REFERENCES app.MeetingPack(MeetingPackKey),
 CONSTRAINT FK_Decision_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT UQ_Decision_PublicId UNIQUE(PublicId));
IF COL_LENGTH(N'app.Decision',N'PublicId') IS NULL ALTER TABLE app.Decision ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Decision_PublicId DEFAULT NEWID() CONSTRAINT UQ_Decision_PublicId UNIQUE;
IF OBJECT_ID(N'app.Follow',N'U') IS NULL CREATE TABLE app.Follow(
 FollowKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(20) NOT NULL, PropertyKey BIGINT NOT NULL, ActionItemKey BIGINT NULL, MeasureCode NVARCHAR(40) NULL,
 LastValue DECIMAL(19,4) NULL, LastCount INT NULL, LastText NVARCHAR(40) NULL, LastCheckedAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_Follow_PublicId UNIQUE(PublicId), CONSTRAINT CK_Follow_Kind CHECK(KindCode IN(N'PROPERTY',N'MEASURE',N'ACTION')),
 CONSTRAINT FK_Follow_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Follow_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Follow_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey));
/* CAMPUS LIVING (CL7): a staff send of a templated notice, request or acknowledgement to residents (docs/campus-living-plan.md section 4.6). Staff pick a template and an audience (one
   account, a unit, a building, a lease phase or the whole property, always inside one property); they never write what a resident reads. A send to more residents than the threshold
   (Domain/ResidentCommsRules.cs) waits as PENDING for a second person, who must not be the requester; APPROVED and REJECTED record that decision, SENT is a send that needed none.
   AudienceCode is an account, unit or building code, or a lease phase code; the residents themselves are never stored here, only how many. */
IF OBJECT_ID(N'app.ResidentBroadcast',N'U') IS NULL CREATE TABLE app.ResidentBroadcast(
 ResidentBroadcastKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL,
 TemplateCode NVARCHAR(40) NOT NULL, AudienceKind NVARCHAR(10) NOT NULL, AudienceCode NVARCHAR(40) NULL, OnDate DATE NULL, AudienceSize INT NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL, SentCount INT NULL, RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL,
 DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ResidentBroadcast_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentBroadcast_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ResidentBroadcast_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ResidentBroadcast_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ResidentBroadcast_Audience CHECK(AudienceKind IN(N'ACCOUNT',N'UNIT',N'BUILDING',N'PHASE',N'PROPERTY')),
 CONSTRAINT CK_ResidentBroadcast_Code CHECK((AudienceKind=N'PROPERTY' AND AudienceCode IS NULL) OR (AudienceKind<>N'PROPERTY' AND AudienceCode IS NOT NULL)),
 CONSTRAINT CK_ResidentBroadcast_Status CHECK(StatusCode IN(N'PENDING',N'SENT',N'APPROVED',N'REJECTED')),
 CONSTRAINT CK_ResidentBroadcast_Size CHECK(AudienceSize>0 AND (SentCount IS NULL OR SentCount>=0)),
 CONSTRAINT CK_ResidentBroadcast_Decided CHECK((StatusCode IN(N'APPROVED',N'REJECTED') AND DecidedByUserKey IS NOT NULL AND DecidedAtUtc IS NOT NULL) OR (StatusCode IN(N'PENDING',N'SENT') AND DecidedByUserKey IS NULL AND DecidedAtUtc IS NULL)),
 CONSTRAINT CK_ResidentBroadcast_Separation CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentBroadcast_Property' AND object_id=OBJECT_ID(N'app.ResidentBroadcast')) CREATE INDEX IX_ResidentBroadcast_Property ON app.ResidentBroadcast(PropertyKey,StatusCode,RequestedAtUtc);
GO
/* CAMPUS LIVING (CL8): pre-arrival and move-in (docs/campus-living-plan.md section 5, CL8). The readiness checklist keeps one row per item a resident has started (an item with no row is not started;
   the catalogue is Domain/MoveInRules.cs). ReferenceCode is a business code the resident typed or a simulated-portal receipt, never a document number or a document. Move-in slots belong to a property;
   a slot is a date, or for a demonstration database a number of days from today (the same device the residents use), a start minute and a capacity. A resident holds at most one booking, with a
   fast-pass code that is a business code. The inspection keeps one answer per area; the plan's sample-photo picker stores a sample code, never an image. No row carries anything a route could address
   except a slot's public id. */
IF OBJECT_ID(N'app.ResidentChecklist',N'U') IS NULL CREATE TABLE app.ResidentChecklist(
 ResidentChecklistKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, ItemCode NVARCHAR(30) NOT NULL, StatusCode NVARCHAR(12) NOT NULL,
 ReferenceCode NVARCHAR(24) NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentChecklist UNIQUE(ResidentProfileKey,ItemCode),
 CONSTRAINT FK_ResidentChecklist_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentChecklist_Status CHECK(StatusCode IN(N'STARTED',N'SUBMITTED',N'VERIFIED')));
GO
IF OBJECT_ID(N'app.MoveInSlot',N'U') IS NULL CREATE TABLE app.MoveInSlot(
 MoveInSlotKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL,
 SlotDate DATE NULL, OffsetDays INT NULL, StartMinute INT NOT NULL, Capacity INT NOT NULL,
 CONSTRAINT UQ_MoveInSlot_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_MoveInSlot_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_MoveInSlot_When CHECK((SlotDate IS NOT NULL AND OffsetDays IS NULL) OR (SlotDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_MoveInSlot_Size CHECK(StartMinute BETWEEN 0 AND 1439 AND Capacity>0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MoveInSlot_Property' AND object_id=OBJECT_ID(N'app.MoveInSlot')) CREATE INDEX IX_MoveInSlot_Property ON app.MoveInSlot(PropertyKey);
GO
IF OBJECT_ID(N'app.MoveInBooking',N'U') IS NULL CREATE TABLE app.MoveInBooking(
 MoveInBookingKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, MoveInSlotKey BIGINT NOT NULL, PassCode NVARCHAR(12) NOT NULL,
 BookedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MoveInBooking_Profile UNIQUE(ResidentProfileKey),
 CONSTRAINT FK_MoveInBooking_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_MoveInBooking_Slot FOREIGN KEY(MoveInSlotKey) REFERENCES app.MoveInSlot(MoveInSlotKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MoveInBooking_Slot' AND object_id=OBJECT_ID(N'app.MoveInBooking')) CREATE INDEX IX_MoveInBooking_Slot ON app.MoveInBooking(MoveInSlotKey);
GO
IF OBJECT_ID(N'app.ResidentInspection',N'U') IS NULL CREATE TABLE app.ResidentInspection(
 ResidentInspectionKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, AreaCode NVARCHAR(30) NOT NULL, ConditionCode NVARCHAR(8) NOT NULL,
 NoteText NVARCHAR(200) NULL, PhotoCode NVARCHAR(30) NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentInspection UNIQUE(ResidentProfileKey,AreaCode),
 CONSTRAINT FK_ResidentInspection_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentInspection_Condition CHECK(ConditionCode IN(N'OK',N'DEFECT')),
 CONSTRAINT CK_ResidentInspection_Defect CHECK(ConditionCode=N'OK' OR (NoteText IS NOT NULL AND LEN(NoteText)>=3)));
GO
/* CAMPUS LIVING (CL9): the daily routine. A request is a resident's own report of a problem (kept apart from the property's work-order counts, decision D9); a package, guest pass and amenity booking
   belong to one resident profile and are reached only through app.fnResidentSelf. Seeded rows carry day offsets from today, like the residents' own dates; a row a resident makes carries a real date.
   Guest names are first names only; photo codes are samples, never files; a pickup or pass code is a business code that means nothing outside the demonstration. */
IF OBJECT_ID(N'app.ResidentRequest',N'U') IS NULL CREATE TABLE app.ResidentRequest(
 ResidentRequestKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL,
 CategoryCode NVARCHAR(20) NOT NULL, DescriptionText NVARCHAR(300) NOT NULL, PermissionToEnter BIT NOT NULL, HasPets BIT NOT NULL, PhotoCode NVARCHAR(30) NULL,
 StatusCode NVARCHAR(12) NOT NULL, CreatedDate DATE NULL, OffsetDays INT NULL, Rating TINYINT NULL, RatingNote NVARCHAR(200) NULL, FollowUpWanted BIT NOT NULL DEFAULT(0),
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 UrgencyCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ResidentRequest_Urgency DEFAULT(N'ROUTINE'), LocationCode NVARCHAR(12) NULL, ContactCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ResidentRequest_Contact DEFAULT(N'APP'),
 CONSTRAINT CK_ResidentRequest_Urgency CHECK(UrgencyCode IN(N'ROUTINE',N'SOON',N'URGENT')), CONSTRAINT CK_ResidentRequest_Contact CHECK(ContactCode IN(N'APP',N'EMAIL',N'PHONE')),
 CONSTRAINT UQ_ResidentRequest_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentRequest_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentRequest_Status CHECK(StatusCode IN(N'RECEIVED',N'SCHEDULED',N'IN_PROGRESS',N'DONE')),
 CONSTRAINT CK_ResidentRequest_When CHECK((CreatedDate IS NOT NULL AND OffsetDays IS NULL) OR (CreatedDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_ResidentRequest_Rating CHECK(Rating IS NULL OR (Rating BETWEEN 1 AND 5 AND StatusCode=N'DONE')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentRequest_Profile' AND object_id=OBJECT_ID(N'app.ResidentRequest')) CREATE INDEX IX_ResidentRequest_Profile ON app.ResidentRequest(ResidentProfileKey);
GO
IF OBJECT_ID(N'app.ResidentPackage',N'U') IS NULL CREATE TABLE app.ResidentPackage(
 ResidentPackageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL,
 CarrierLabel NVARCHAR(30) NOT NULL, ReceivedDate DATE NULL, OffsetDays INT NULL, PickedUpDate DATE NULL, PickedUpOffsetDays INT NULL,
 PickupCode NVARCHAR(12) NOT NULL, ShelfCode NVARCHAR(10) NULL,
 CONSTRAINT UQ_ResidentPackage_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentPackage_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentPackage_When CHECK((ReceivedDate IS NOT NULL AND OffsetDays IS NULL) OR (ReceivedDate IS NULL AND OffsetDays IS NOT NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentPackage_Profile' AND object_id=OBJECT_ID(N'app.ResidentPackage')) CREATE INDEX IX_ResidentPackage_Profile ON app.ResidentPackage(ResidentProfileKey);
GO
IF OBJECT_ID(N'app.GuestPass',N'U') IS NULL CREATE TABLE app.GuestPass(
 GuestPassKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL,
 GuestName NVARCHAR(30) NOT NULL, VisitDate DATE NULL, OffsetDays INT NULL, Nights TINYINT NOT NULL, PassCode NVARCHAR(12) NOT NULL, CancelledAtUtc DATETIME2(3) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_GuestPass_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_GuestPass_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_GuestPass_When CHECK((VisitDate IS NOT NULL AND OffsetDays IS NULL) OR (VisitDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_GuestPass_Nights CHECK(Nights BETWEEN 1 AND 7));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_GuestPass_Profile' AND object_id=OBJECT_ID(N'app.GuestPass')) CREATE INDEX IX_GuestPass_Profile ON app.GuestPass(ResidentProfileKey);
GO
IF OBJECT_ID(N'app.Amenity',N'U') IS NULL CREATE TABLE app.Amenity(
 AmenityKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AmenityCode NVARCHAR(20) NOT NULL, Label NVARCHAR(40) NOT NULL,
 Capacity INT NOT NULL, SlotMinutes INT NOT NULL, OpenMinute INT NOT NULL, CloseMinute INT NOT NULL, RulesText NVARCHAR(200) NULL, AccessText NVARCHAR(200) NULL,
 CONSTRAINT UQ_Amenity_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Amenity_Code UNIQUE(PropertyKey,AmenityCode),
 CONSTRAINT FK_Amenity_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Amenity_Size CHECK(Capacity>0 AND SlotMinutes>0 AND OpenMinute BETWEEN 0 AND 1439 AND CloseMinute BETWEEN 1 AND 1440 AND CloseMinute>OpenMinute));
GO
IF OBJECT_ID(N'app.AmenityBooking',N'U') IS NULL CREATE TABLE app.AmenityBooking(
 AmenityBookingKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL, AmenityKey BIGINT NOT NULL,
 BookDate DATE NULL, OffsetDays INT NULL, StartMinute INT NOT NULL, CheckedIn BIT NOT NULL DEFAULT(0), CancelledAtUtc DATETIME2(3) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_AmenityBooking_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AmenityBooking_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_AmenityBooking_Amenity FOREIGN KEY(AmenityKey) REFERENCES app.Amenity(AmenityKey),
 CONSTRAINT CK_AmenityBooking_When CHECK((BookDate IS NOT NULL AND OffsetDays IS NULL) OR (BookDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_AmenityBooking_Start CHECK(StartMinute BETWEEN 0 AND 1439));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AmenityBooking_Amenity' AND object_id=OBJECT_ID(N'app.AmenityBooking')) CREATE INDEX IX_AmenityBooking_Amenity ON app.AmenityBooking(AmenityKey,StartMinute);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AmenityBooking_Profile' AND object_id=OBJECT_ID(N'app.AmenityBooking')) CREATE INDEX IX_AmenityBooking_Profile ON app.AmenityBooking(ResidentProfileKey);
GO
/* CAMPUS LIVING (CL10): roommates. A household is the people who share one home. A member is either a signed-in demonstration resident (ResidentProfileKey) or a fictional roommate with no
   account. Shared is the member's own choice to be shown to the others (first name, a short intro and interest codes only); Shared = 0 means the others see "Roommate N" and nothing else.
   An agreement version is the household's own understanding (fixed topics and options, stored as codes), never a lease term; a new version asks everyone to confirm again. A chore rota is not
   stored: it is worked out from the week and the member order, and only a done mark is a row. No row carries a public id: a resident reaches their household only through app.fnResidentSelf. */
IF OBJECT_ID(N'app.ResidentHousehold',N'U') IS NULL CREATE TABLE app.ResidentHousehold(
 ResidentHouseholdKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, HouseholdLabel NVARCHAR(40) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_ResidentHousehold_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.HouseholdMember',N'U') IS NULL CREATE TABLE app.HouseholdMember(
 HouseholdMemberKey BIGINT IDENTITY PRIMARY KEY, ResidentHouseholdKey BIGINT NOT NULL, ResidentProfileKey BIGINT NULL, FirstName NVARCHAR(30) NOT NULL,
 Shared BIT NOT NULL DEFAULT(0), IntroText NVARCHAR(200) NULL, InterestCodes NVARCHAR(100) NULL,
 CONSTRAINT FK_HouseholdMember_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdMember_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UQ_HouseholdMember_Profile' AND object_id=OBJECT_ID(N'app.HouseholdMember')) CREATE UNIQUE INDEX UQ_HouseholdMember_Profile ON app.HouseholdMember(ResidentProfileKey) WHERE ResidentProfileKey IS NOT NULL;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdMember_Household' AND object_id=OBJECT_ID(N'app.HouseholdMember')) CREATE INDEX IX_HouseholdMember_Household ON app.HouseholdMember(ResidentHouseholdKey);
GO
/* LVP1: a roommate who signs in but holds no lease. Their member row carries their account instead of a resident profile. */
IF COL_LENGTH(N'app.HouseholdMember',N'AppUserKey') IS NULL
 ALTER TABLE app.HouseholdMember ADD AppUserKey BIGINT NULL CONSTRAINT FK_HouseholdMember_User REFERENCES app.AppUser(AppUserKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UQ_HouseholdMember_User' AND object_id=OBJECT_ID(N'app.HouseholdMember')) CREATE UNIQUE INDEX UQ_HouseholdMember_User ON app.HouseholdMember(AppUserKey) WHERE AppUserKey IS NOT NULL;
GO
IF OBJECT_ID(N'app.HouseholdAgreementVersion',N'U') IS NULL CREATE TABLE app.HouseholdAgreementVersion(
 HouseholdAgreementVersionKey BIGINT IDENTITY PRIMARY KEY, ResidentHouseholdKey BIGINT NOT NULL, VersionNo INT NOT NULL, ChoicesText NVARCHAR(200) NOT NULL,
 ProposedByMemberKey BIGINT NOT NULL, ProposedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdAgreementVersion UNIQUE(ResidentHouseholdKey,VersionNo),
 CONSTRAINT FK_HouseholdAgreementVersion_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdAgreementVersion_Member FOREIGN KEY(ProposedByMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdAgreementVersion_No CHECK(VersionNo>=1));
GO
IF OBJECT_ID(N'app.HouseholdAgreementConfirm',N'U') IS NULL CREATE TABLE app.HouseholdAgreementConfirm(
 HouseholdAgreementConfirmKey BIGINT IDENTITY PRIMARY KEY, HouseholdAgreementVersionKey BIGINT NOT NULL, HouseholdMemberKey BIGINT NOT NULL, ConfirmedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdAgreementConfirm UNIQUE(HouseholdAgreementVersionKey,HouseholdMemberKey),
 CONSTRAINT FK_HouseholdAgreementConfirm_Version FOREIGN KEY(HouseholdAgreementVersionKey) REFERENCES app.HouseholdAgreementVersion(HouseholdAgreementVersionKey),
 CONSTRAINT FK_HouseholdAgreementConfirm_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey));
GO
IF OBJECT_ID(N'app.HouseholdChoreDone',N'U') IS NULL CREATE TABLE app.HouseholdChoreDone(
 HouseholdChoreDoneKey BIGINT IDENTITY PRIMARY KEY, ResidentHouseholdKey BIGINT NOT NULL, ChoreCode NVARCHAR(12) NOT NULL, WeekStart DATE NOT NULL, HouseholdMemberKey BIGINT NOT NULL,
 DoneAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdChoreDone UNIQUE(ResidentHouseholdKey,ChoreCode,WeekStart),
 CONSTRAINT FK_HouseholdChoreDone_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdChoreDone_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdChoreDone_Chore CHECK(ChoreCode IN(N'KITCHEN',N'BATHROOM',N'RUBBISH',N'FLOORS')));
GO
/* CAMPUS LIVING (CL10b): community life. Events, announcements, board posts and clubs belong to a property and are reached through the resident's own property (app.fnResidentSelf);
   the packing list and the bills belong to a household and are reached through the resident's own member row. A demonstration resident's dates are day offsets from the as-of date (like their
   lease) so the story stays current; a real row has a date. SeedGoing and SeedMembers stand for neighbours who have no account here. A resident's dietary needs on an RSVP are kept for the host
   as a code list and are never returned to other residents. A board post names its author by key only so the author can close it; the author is never sent to anyone. A post is PENDING until the
   property team approves it (not built here; a demonstration control stands in), HELD after two reports, RESOLVED when its author closes it. A bill is a figure the household keeps for itself:
   nothing is collected, and the split is worked out on read in cents. */
IF OBJECT_ID(N'app.CommunityEvent',N'U') IS NULL CREATE TABLE app.CommunityEvent(
 CommunityEventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, Title NVARCHAR(60) NOT NULL,
 DetailText NVARCHAR(200) NOT NULL, PlaceText NVARCHAR(40) NOT NULL, EventDate DATE NULL, OffsetDays INT NULL, StartMinute INT NOT NULL, DurationMinutes INT NOT NULL, Capacity INT NULL,
 SeedGoing INT NOT NULL DEFAULT(0), DietOffered NVARCHAR(100) NULL, CancelledAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_CommunityEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CommunityEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_CommunityEvent_When CHECK((EventDate IS NOT NULL AND OffsetDays IS NULL) OR (EventDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_CommunityEvent_Kind CHECK(KindCode IN(N'SOCIAL',N'STUDY',N'WELLNESS',N'CULTURE',N'FOOD')),
 CONSTRAINT CK_CommunityEvent_Size CHECK(StartMinute BETWEEN 0 AND 1439 AND DurationMinutes BETWEEN 15 AND 720 AND (Capacity IS NULL OR Capacity>0) AND SeedGoing>=0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommunityEvent_Property' AND object_id=OBJECT_ID(N'app.CommunityEvent')) CREATE INDEX IX_CommunityEvent_Property ON app.CommunityEvent(PropertyKey);
GO
IF OBJECT_ID(N'app.CommunityRsvp',N'U') IS NULL CREATE TABLE app.CommunityRsvp(
 CommunityRsvpKey BIGINT IDENTITY PRIMARY KEY, CommunityEventKey BIGINT NOT NULL, ResidentProfileKey BIGINT NOT NULL, DietCodes NVARCHAR(100) NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_CommunityRsvp UNIQUE(CommunityEventKey,ResidentProfileKey),
 CONSTRAINT FK_CommunityRsvp_Event FOREIGN KEY(CommunityEventKey) REFERENCES app.CommunityEvent(CommunityEventKey),
 CONSTRAINT FK_CommunityRsvp_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommunityRsvp_Profile' AND object_id=OBJECT_ID(N'app.CommunityRsvp')) CREATE INDEX IX_CommunityRsvp_Profile ON app.CommunityRsvp(ResidentProfileKey);
GO
IF OBJECT_ID(N'app.PropertyAnnouncement',N'U') IS NULL CREATE TABLE app.PropertyAnnouncement(
 PropertyAnnouncementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, CategoryCode NVARCHAR(12) NOT NULL, Title NVARCHAR(80) NOT NULL,
 BodyText NVARCHAR(400) NOT NULL, PostedDate DATE NULL, OffsetDays INT NULL, Pinned BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_PropertyAnnouncement_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_PropertyAnnouncement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_PropertyAnnouncement_When CHECK((PostedDate IS NOT NULL AND OffsetDays IS NULL) OR (PostedDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_PropertyAnnouncement_Category CHECK(CategoryCode IN(N'NOTICE',N'MAINTENANCE',N'SAFETY',N'EVENT',N'COMMUNITY')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PropertyAnnouncement_Property' AND object_id=OBJECT_ID(N'app.PropertyAnnouncement')) CREATE INDEX IX_PropertyAnnouncement_Property ON app.PropertyAnnouncement(PropertyKey);
GO
IF OBJECT_ID(N'app.BoardPost',N'U') IS NULL CREATE TABLE app.BoardPost(
 BoardPostKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AuthorProfileKey BIGINT NULL, CategoryCode NVARCHAR(8) NOT NULL,
 Title NVARCHAR(60) NOT NULL, BodyText NVARCHAR(200) NOT NULL, StateCode NVARCHAR(10) NOT NULL, PostedDate DATE NULL, OffsetDays INT NULL, ResolvedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_BoardPost_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_BoardPost_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_BoardPost_Author FOREIGN KEY(AuthorProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_BoardPost_When CHECK((PostedDate IS NOT NULL AND OffsetDays IS NULL) OR (PostedDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_BoardPost_Category CHECK(CategoryCode IN(N'LOST',N'FOUND',N'SWAP',N'ASK',N'FREE')),
 CONSTRAINT CK_BoardPost_State CHECK(StateCode IN(N'PENDING',N'PUBLISHED',N'HELD',N'RESOLVED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BoardPost_Property' AND object_id=OBJECT_ID(N'app.BoardPost')) CREATE INDEX IX_BoardPost_Property ON app.BoardPost(PropertyKey,StateCode);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BoardPost_Author' AND object_id=OBJECT_ID(N'app.BoardPost')) CREATE INDEX IX_BoardPost_Author ON app.BoardPost(AuthorProfileKey);
GO
IF OBJECT_ID(N'app.BoardReport',N'U') IS NULL CREATE TABLE app.BoardReport(
 BoardReportKey BIGINT IDENTITY PRIMARY KEY, BoardPostKey BIGINT NOT NULL, ResidentProfileKey BIGINT NOT NULL, ReasonCode NVARCHAR(10) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_BoardReport UNIQUE(BoardPostKey,ResidentProfileKey),
 CONSTRAINT FK_BoardReport_Post FOREIGN KEY(BoardPostKey) REFERENCES app.BoardPost(BoardPostKey),
 CONSTRAINT FK_BoardReport_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_BoardReport_Reason CHECK(ReasonCode IN(N'OFFENSIVE',N'SPAM',N'PERSONAL',N'OTHER')));
GO
IF OBJECT_ID(N'app.Club',N'U') IS NULL CREATE TABLE app.Club(
 ClubKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, ClubCode NVARCHAR(16) NOT NULL, Name NVARCHAR(40) NOT NULL, Blurb NVARCHAR(160) NOT NULL,
 MeetsText NVARCHAR(60) NOT NULL, SeedMembers INT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_Club_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Club_Code UNIQUE(PropertyKey,ClubCode),
 CONSTRAINT FK_Club_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Club_Seed CHECK(SeedMembers>=0));
GO
IF OBJECT_ID(N'app.ClubMember',N'U') IS NULL CREATE TABLE app.ClubMember(
 ClubMemberKey BIGINT IDENTITY PRIMARY KEY, ClubKey BIGINT NOT NULL, ResidentProfileKey BIGINT NOT NULL, JoinedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ClubMember UNIQUE(ClubKey,ResidentProfileKey),
 CONSTRAINT FK_ClubMember_Club FOREIGN KEY(ClubKey) REFERENCES app.Club(ClubKey),
 CONSTRAINT FK_ClubMember_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ClubMember_Profile' AND object_id=OBJECT_ID(N'app.ClubMember')) CREATE INDEX IX_ClubMember_Profile ON app.ClubMember(ResidentProfileKey);
GO
IF OBJECT_ID(N'app.HouseholdPackingClaim',N'U') IS NULL CREATE TABLE app.HouseholdPackingClaim(
 HouseholdPackingClaimKey BIGINT IDENTITY PRIMARY KEY, ResidentHouseholdKey BIGINT NOT NULL, ItemCode NVARCHAR(16) NOT NULL, HouseholdMemberKey BIGINT NOT NULL, ClaimedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdPackingClaim UNIQUE(ResidentHouseholdKey,ItemCode),
 CONSTRAINT FK_HouseholdPackingClaim_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdPackingClaim_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdPackingClaim_Item CHECK(ItemCode IN(N'KETTLE',N'TOASTER',N'MICROWAVE',N'DISH_RACK',N'VACUUM',N'MOP',N'BIN_BAGS',N'TV',N'LAMP',N'POWER_STRIP',N'FAN',N'TOILET_PAPER')));
GO
IF OBJECT_ID(N'app.HouseholdBill',N'U') IS NULL CREATE TABLE app.HouseholdBill(
 HouseholdBillKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentHouseholdKey BIGINT NOT NULL, KindCode NVARCHAR(10) NOT NULL, Amount DECIMAL(9,2) NOT NULL,
 PaidByMemberKey BIGINT NOT NULL, BillDate DATE NULL, OffsetDays INT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdBill_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_HouseholdBill_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdBill_Member FOREIGN KEY(PaidByMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdBill_When CHECK((BillDate IS NOT NULL AND OffsetDays IS NULL) OR (BillDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_HouseholdBill_Kind CHECK(KindCode IN(N'INTERNET',N'ELECTRIC',N'WATER',N'GROCERIES',N'CLEANING',N'OTHER')),
 CONSTRAINT CK_HouseholdBill_Amount CHECK(Amount>0 AND Amount<=2000));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdBill_Household' AND object_id=OBJECT_ID(N'app.HouseholdBill')) CREATE INDEX IX_HouseholdBill_Household ON app.HouseholdBill(ResidentHouseholdKey);
GO
/* CAMPUS LIVING (CL11): renewal. An offer is what one resident is being offered, monthly, counted in days from the day it was made (the RENEWAL_OFFERED milestone). A decision is what the
   resident says they intend; it never signs or ends a lease, and the reason for leaving is optional. A mark says a roommate without an account has answered, never what. No row carries a
   public id: a resident reaches their own rows only through app.fnResidentSelf. */
IF OBJECT_ID(N'app.ResidentRenewalOffer',N'U') IS NULL CREATE TABLE app.ResidentRenewalOffer(
 ResidentRenewalOfferKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, CurrentRent DECIMAL(9,2) NOT NULL, EarlyRent DECIMAL(9,2) NOT NULL, StandardRent DECIMAL(9,2) NOT NULL,
 TransferRent DECIMAL(9,2) NOT NULL, UpgradeRent DECIMAL(9,2) NOT NULL, EarlyDays INT NOT NULL, OpenDays INT NOT NULL, TermMonths SMALLINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentRenewalOffer_Profile UNIQUE(ResidentProfileKey),
 CONSTRAINT FK_ResidentRenewalOffer_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentRenewalOffer_Rent CHECK(CurrentRent>0 AND EarlyRent>0 AND StandardRent>0 AND TransferRent>0 AND UpgradeRent>0),
 CONSTRAINT CK_ResidentRenewalOffer_Days CHECK(EarlyDays>=0 AND OpenDays>=EarlyDays AND TermMonths>0));
GO
IF OBJECT_ID(N'app.ResidentRenewalDecision',N'U') IS NULL CREATE TABLE app.ResidentRenewalDecision(
 ResidentRenewalDecisionKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, AnswerCode NVARCHAR(10) NOT NULL, MonthlyRent DECIMAL(9,2) NULL, ReasonCode NVARCHAR(20) NULL,
 WordingVersion NVARCHAR(10) NOT NULL, DecidedDaysAfterOffer INT NOT NULL, DecidedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentRenewalDecision_Profile UNIQUE(ResidentProfileKey),
 CONSTRAINT FK_ResidentRenewalDecision_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentRenewalDecision_Answer CHECK(AnswerCode IN(N'STAY',N'TRANSFER',N'UPGRADE',N'LEAVE')),
 CONSTRAINT CK_ResidentRenewalDecision_Reason CHECK(ReasonCode IS NULL OR (AnswerCode=N'LEAVE' AND ReasonCode IN(N'GRADUATING',N'PRICE',N'MAINTENANCE',N'LOCATION',N'ROOMMATES',N'OTHER'))));
GO
IF OBJECT_ID(N'app.HouseholdRenewalMark',N'U') IS NULL CREATE TABLE app.HouseholdRenewalMark(
 HouseholdRenewalMarkText BIGINT IDENTITY PRIMARY KEY, HouseholdMemberKey BIGINT NOT NULL,
 CONSTRAINT UQ_HouseholdRenewalMark_Member UNIQUE(HouseholdMemberKey),
 CONSTRAINT FK_HouseholdRenewalMark_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey));
GO
/* CAMPUS LIVING (CL12): move-out. Bookings are stored as days before the lease end, so a demonstration resident's stay the same however long the database sits. A deduction's
   status is its acknowledgement touchpoint's, so there is one place to confirm or dispute. The forwarding address is the resident's own and is never read by a staff query. */
IF OBJECT_ID(N'app.ResidentMoveOutCheck',N'U') IS NULL CREATE TABLE app.ResidentMoveOutCheck(
 ResidentMoveOutCheckKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, ItemCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_ResidentMoveOutCheck UNIQUE(ResidentProfileKey,ItemCode),
 CONSTRAINT FK_ResidentMoveOutCheck_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey));
GO
IF OBJECT_ID(N'app.ResidentMoveOutBooking',N'U') IS NULL CREATE TABLE app.ResidentMoveOutBooking(
 ResidentMoveOutBookingKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, DaysBeforeEnd INT NOT NULL, StartMinute INT NOT NULL,
 BookedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentMoveOutBooking UNIQUE(ResidentProfileKey,KindCode),
 CONSTRAINT FK_ResidentMoveOutBooking_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentMoveOutBooking_Kind CHECK(KindCode IN(N'INSPECTION',N'KEYS')),
 CONSTRAINT CK_ResidentMoveOutBooking_When CHECK(DaysBeforeEnd>=0 AND StartMinute BETWEEN 0 AND 1439));
GO
IF OBJECT_ID(N'app.ResidentDeposit',N'U') IS NULL CREATE TABLE app.ResidentDeposit(
 ResidentDepositKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, HeldAmount DECIMAL(9,2) NOT NULL,
 ForwardLine NVARCHAR(120) NULL, ForwardCity NVARCHAR(60) NULL, ForwardState NCHAR(2) NULL, ForwardZip NCHAR(5) NULL, PulseScore TINYINT NULL, AlumniUpdates BIT NULL,
 CONSTRAINT UQ_ResidentDeposit_Profile UNIQUE(ResidentProfileKey),
 CONSTRAINT FK_ResidentDeposit_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentDeposit_Held CHECK(HeldAmount>=0),
 CONSTRAINT CK_ResidentDeposit_Pulse CHECK(PulseScore IS NULL OR PulseScore BETWEEN 1 AND 5));
GO
IF OBJECT_ID(N'app.ResidentDepositLine',N'U') IS NULL CREATE TABLE app.ResidentDepositLine(
 ResidentDepositLineKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, ResidentTouchpointKey BIGINT NOT NULL, AreaCode NVARCHAR(30) NULL,
 LabelText NVARCHAR(100) NOT NULL, Amount DECIMAL(9,2) NOT NULL, ExplanationText NVARCHAR(300) NOT NULL, EvidenceCode NVARCHAR(20) NOT NULL,
 CONSTRAINT UQ_ResidentDepositLine_Touchpoint UNIQUE(ResidentTouchpointKey),
 CONSTRAINT FK_ResidentDepositLine_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_ResidentDepositLine_Touchpoint FOREIGN KEY(ResidentTouchpointKey) REFERENCES app.ResidentTouchpoint(ResidentTouchpointKey),
 CONSTRAINT CK_ResidentDepositLine_Amount CHECK(Amount>0));
GO
/* MYCROFT (Phase M1, docs/mycroft-plan.md section 6.7). The always-on intelligence behind Winston: registered sources and their captured columns, a durable capture checkpoint, an immutable event
   inbox, rules and their immutable versions, a deduplicated evaluation queue, findings with evidence and history, who may see a finding and what they did with it, delivery, a change feed
   per person, runtime settings, administrator audit, simulator runs, model-use records (counts and hashes only, never prompt or answer text) and demonstration resets.
   Nothing here is a source for itself: the capture allow-list never names a mycroft or cdcsim table (src/gates/mycroftCapture.test.ts). Resident and applicant personal data are never captured.
   Rules are MonitorRule (RULE is a reserved word in T-SQL, so the plan's name Rule would need brackets everywhere). Severity, state and audience are decided by code, never by a model.
   Every PK and FK is BIGINT; a row an API route can name has a PublicId (EventInbox, EventQuarantine, Finding, SimRun). Starting values in ParametersJson are untuned. */
IF OBJECT_ID(N'mycroft.Source',N'U') IS NULL CREATE TABLE mycroft.Source(
 SourceKey BIGINT IDENTITY PRIMARY KEY, SourceCode NVARCHAR(60) NOT NULL, SchemaName NVARCHAR(30) NOT NULL, TableName NVARCHAR(80) NOT NULL, CaptureInstance NVARCHAR(100) NOT NULL,
 ProviderCode NVARCHAR(12) NOT NULL DEFAULT N'SIMULATED', EntityType NVARCHAR(40) NOT NULL, EntityCodeColumn NVARCHAR(80) NULL, PropertyColumn NVARCHAR(80) NULL,
 SchemaVersion INT NOT NULL DEFAULT(1), StateCode NVARCHAR(24) NOT NULL DEFAULT N'ACTIVE', Purpose NVARCHAR(300) NOT NULL, RegisteredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MySource_Code UNIQUE(SourceCode), CONSTRAINT UQ_MySource_Instance UNIQUE(CaptureInstance), CONSTRAINT UQ_MySource_Table UNIQUE(SchemaName,TableName),
 CONSTRAINT CK_MySource_Provider CHECK(ProviderCode IN(N'SIMULATED',N'SQL_CDC')),
 CONSTRAINT CK_MySource_State CHECK(StateCode IN(N'ACTIVE',N'PAUSED',N'HISTORY_INCOMPLETE',N'SCHEMA_DRIFT',N'RETIRED')),
 CONSTRAINT CK_MySource_NotOwn CHECK(SchemaName NOT IN(N'mycroft',N'cdcsim')));
GO
IF OBJECT_ID(N'mycroft.SourceColumn',N'U') IS NULL CREATE TABLE mycroft.SourceColumn(
 SourceColumnKey BIGINT IDENTITY PRIMARY KEY, SourceKey BIGINT NOT NULL, ColumnName NVARCHAR(80) NOT NULL, OrdinalPosition SMALLINT NOT NULL, SensitivityCode NVARCHAR(20) NOT NULL,
 PurposeText NVARCHAR(300) NOT NULL, DependentRules NVARCHAR(200) NULL,
 CONSTRAINT UQ_MySourceColumn UNIQUE(SourceKey,ColumnName), CONSTRAINT UQ_MySourceColumn_Position UNIQUE(SourceKey,OrdinalPosition),
 CONSTRAINT FK_MySourceColumn_Source FOREIGN KEY(SourceKey) REFERENCES mycroft.Source(SourceKey),
 CONSTRAINT CK_MySourceColumn_Sensitivity CHECK(SensitivityCode IN(N'OPERATIONAL',N'FINANCIAL',N'IDENTIFIER',N'TIMING')));
GO
IF OBJECT_ID(N'mycroft.CaptureCheckpoint',N'U') IS NULL CREATE TABLE mycroft.CaptureCheckpoint(
 CaptureCheckpointKey BIGINT IDENTITY PRIMARY KEY, SourceKey BIGINT NOT NULL, LastLsn BINARY(10) NOT NULL, LastLsnTimeUtc DATETIME2(3) NULL, EventsCaptured BIGINT NOT NULL DEFAULT(0),
 StatusCode NVARCHAR(12) NOT NULL DEFAULT N'OK', GapDetectedAtUtc DATETIME2(3) NULL, CommittedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MyCheckpoint_Source UNIQUE(SourceKey), CONSTRAINT FK_MyCheckpoint_Source FOREIGN KEY(SourceKey) REFERENCES mycroft.Source(SourceKey),
 CONSTRAINT CK_MyCheckpoint_Status CHECK(StatusCode IN(N'OK',N'GAP')));
GO
IF OBJECT_ID(N'mycroft.WorkerLease',N'U') IS NULL CREATE TABLE mycroft.WorkerLease(
 WorkerLeaseKey BIGINT IDENTITY PRIMARY KEY, LeaseCode NVARCHAR(100) NOT NULL, HolderCode NVARCHAR(100) NOT NULL, AcquiredAtUtc DATETIME2(3) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_MyWorkerLease_Code UNIQUE(LeaseCode));
GO
IF OBJECT_ID(N'mycroft.WorkerHeartbeat',N'U') IS NULL CREATE TABLE mycroft.WorkerHeartbeat(
 WorkerHeartbeatKey BIGINT IDENTITY PRIMARY KEY, WorkerCode NVARCHAR(100) NOT NULL, StageCode NVARCHAR(30) NOT NULL, HostCode NVARCHAR(100) NOT NULL, BuildCode NVARCHAR(40) NULL,
 StartedAtUtc DATETIME2(3) NOT NULL, LastTickAtUtc DATETIME2(3) NOT NULL, TickCount BIGINT NOT NULL DEFAULT(0), LastErrorAtUtc DATETIME2(3) NULL, LastErrorText NVARCHAR(300) NULL,
 CONSTRAINT UQ_MyWorkerHeartbeat_Code UNIQUE(WorkerCode));
GO
/* The inbox is immutable once an event is accepted; what happens to it afterwards is in EventProcessing. IdempotencyHash is a SHA-256 of instance, LSN, sequence, operation and row, so a re-read never
   makes a second event. SourceRowKey is the internal row key and never leaves the server; the entity is addressed by EntityCode (a business code) or EntityPublicId. */
IF OBJECT_ID(N'mycroft.EventInbox',N'U') IS NULL CREATE TABLE mycroft.EventInbox(
 EventInboxKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), IdempotencyHash BINARY(32) NOT NULL, EventContractVersion NVARCHAR(10) NOT NULL DEFAULT N'1.0',
 EventCategoryCode NVARCHAR(40) NOT NULL, EventTypeCode NVARCHAR(80) NOT NULL, SourceKey BIGINT NULL, StartLsn BINARY(10) NULL, SequenceValue BINARY(10) NULL, OperationCode NVARCHAR(10) NULL,
 ChangedColumns NVARCHAR(400) NULL, EntityType NVARCHAR(40) NULL, EntityCode NVARCHAR(80) NULL, EntityPublicId UNIQUEIDENTIFIER NULL, PropertyKey BIGINT NULL, SourceRowKey BIGINT NULL,
 OccurredAtUtc DATETIME2(3) NOT NULL, CapturedAtUtc DATETIME2(3) NULL, IngestedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CorrelationId UNIQUEIDENTIFIER NULL,
 SensitivityCode NVARCHAR(24) NOT NULL DEFAULT N'BUSINESS_OPERATIONAL',
 CONSTRAINT UQ_MyEventInbox_PublicId UNIQUE(PublicId), CONSTRAINT UQ_MyEventInbox_Idempotency UNIQUE(IdempotencyHash),
 CONSTRAINT FK_MyEventInbox_Source FOREIGN KEY(SourceKey) REFERENCES mycroft.Source(SourceKey), CONSTRAINT FK_MyEventInbox_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_MyEventInbox_Category CHECK(EventCategoryCode IN(N'SourceRowChanged',N'DomainOperationCompleted',N'SourceBatchCompleted',N'DataQualityEvaluated',N'MetricDefinitionChanged',N'AuthorizationChanged',N'ScheduledEvaluationDue',N'MycroftOperationalStateChanged')),
 CONSTRAINT CK_MyEventInbox_Operation CHECK(OperationCode IS NULL OR OperationCode IN(N'INSERT',N'UPDATE',N'DELETE')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyEventInbox_Time' AND object_id=OBJECT_ID(N'mycroft.EventInbox')) CREATE INDEX IX_MyEventInbox_Time ON mycroft.EventInbox(IngestedAtUtc DESC) INCLUDE(EventCategoryCode,EventTypeCode,PropertyKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyEventInbox_Entity' AND object_id=OBJECT_ID(N'mycroft.EventInbox')) CREATE INDEX IX_MyEventInbox_Entity ON mycroft.EventInbox(EntityType,EntityCode) WHERE EntityCode IS NOT NULL;
GO
IF OBJECT_ID(N'mycroft.EventProcessing',N'U') IS NULL CREATE TABLE mycroft.EventProcessing(
 EventProcessingKey BIGINT IDENTITY PRIMARY KEY, EventInboxKey BIGINT NOT NULL, StatusCode NVARCHAR(12) NOT NULL DEFAULT N'PENDING', AttemptCount INT NOT NULL DEFAULT(0),
 ClaimedBy NVARCHAR(100) NULL, ClaimedAtUtc DATETIME2(3) NULL, ProcessedAtUtc DATETIME2(3) NULL, LastErrorText NVARCHAR(300) NULL,
 CONSTRAINT UQ_MyEventProcessing_Event UNIQUE(EventInboxKey), CONSTRAINT FK_MyEventProcessing_Event FOREIGN KEY(EventInboxKey) REFERENCES mycroft.EventInbox(EventInboxKey),
 CONSTRAINT CK_MyEventProcessing_Status CHECK(StatusCode IN(N'PENDING',N'CLAIMED',N'PLANNED',N'SKIPPED',N'FAILED',N'POISON')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyEventProcessing_Pending' AND object_id=OBJECT_ID(N'mycroft.EventProcessing')) CREATE INDEX IX_MyEventProcessing_Pending ON mycroft.EventProcessing(StatusCode,EventInboxKey) WHERE StatusCode IN(N'PENDING',N'CLAIMED');
GO
IF OBJECT_ID(N'mycroft.EventQuarantine',N'U') IS NULL CREATE TABLE mycroft.EventQuarantine(
 EventQuarantineKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SourceKey BIGINT NULL, CaptureInstance NVARCHAR(100) NULL, StartLsn BINARY(10) NULL,
 ReasonCode NVARCHAR(40) NOT NULL, ReasonText NVARCHAR(300) NOT NULL, QuarantinedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 ReviewedByUserKey BIGINT NULL, ReviewedAtUtc DATETIME2(3) NULL, DispositionCode NVARCHAR(20) NULL,
 CONSTRAINT UQ_MyEventQuarantine_PublicId UNIQUE(PublicId), CONSTRAINT FK_MyEventQuarantine_Source FOREIGN KEY(SourceKey) REFERENCES mycroft.Source(SourceKey),
 CONSTRAINT FK_MyEventQuarantine_Reviewer FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MyEventQuarantine_Disposition CHECK(DispositionCode IS NULL OR DispositionCode IN(N'DISCARDED',N'REPLAYED',N'FIXED')));
GO
IF OBJECT_ID(N'mycroft.Metric',N'U') IS NULL CREATE TABLE mycroft.Metric(
 MetricKey BIGINT IDENTITY PRIMARY KEY, MetricCode NVARCHAR(60) NOT NULL, MetricName NVARCHAR(160) NOT NULL, DomainCode NVARCHAR(30) NOT NULL, UnitCode NVARCHAR(20) NOT NULL,
 OwnerRoleCode NVARCHAR(40) NULL, DefinitionText NVARCHAR(400) NOT NULL, GuardrailText NVARCHAR(300) NULL, VersionNumber INT NOT NULL DEFAULT(1), StateCode NVARCHAR(12) NOT NULL DEFAULT N'ACTIVE',
 CONSTRAINT UQ_MyMetric_Code UNIQUE(MetricCode), CONSTRAINT CK_MyMetric_State CHECK(StateCode IN(N'ACTIVE',N'DRAFT',N'DEPRECATED')));
GO
IF OBJECT_ID(N'mycroft.MetricDataset',N'U') IS NULL CREATE TABLE mycroft.MetricDataset(
 MetricDatasetKey BIGINT IDENTITY PRIMARY KEY, MetricKey BIGINT NOT NULL, DatasetCode NVARCHAR(80) NOT NULL,
 CONSTRAINT UQ_MyMetricDataset UNIQUE(MetricKey,DatasetCode), CONSTRAINT FK_MyMetricDataset_Metric FOREIGN KEY(MetricKey) REFERENCES mycroft.Metric(MetricKey));
GO
IF OBJECT_ID(N'mycroft.MonitorRule',N'U') IS NULL CREATE TABLE mycroft.MonitorRule(
 MonitorRuleKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(20) NOT NULL, RuleName NVARCHAR(160) NOT NULL, FamilyCode NVARCHAR(20) NOT NULL, MonitorStatusCode NVARCHAR(16) NOT NULL,
 StateCode NVARCHAR(12) NOT NULL DEFAULT N'DRAFT', OwnerRoleCode NVARCHAR(40) NULL, BuildPart NVARCHAR(8) NOT NULL, Limitation NVARCHAR(300) NULL, CurrentVersionNumber INT NULL,
 CONSTRAINT UQ_MyMonitorRule_Code UNIQUE(RuleCode),
 CONSTRAINT CK_MyMonitorRule_Support CHECK(MonitorStatusCode IN(N'SUPPORTED',N'PARTIAL',N'BLOCKED_BY_DATA',N'NOT_SUPPORTED',N'SHADOW_ONLY')),
 CONSTRAINT CK_MyMonitorRule_State CHECK(StateCode IN(N'DRAFT',N'TESTING',N'SHADOW',N'APPROVED',N'ACTIVE',N'PAUSED',N'DEPRECATED')));
GO
/* A version is immutable once it is APPROVED or later (enforced by the rule lifecycle in M10); until then it is a draft. ParametersJson holds thresholds, windows, persistence counts, recovery
   thresholds and the severity ladder; AudiencePolicyJson names roles, audience class, minimum severity and view template. Both are untuned starting values. */
IF OBJECT_ID(N'mycroft.MonitorRuleVersion',N'U') IS NULL CREATE TABLE mycroft.MonitorRuleVersion(
 MonitorRuleVersionKey BIGINT IDENTITY PRIMARY KEY, MonitorRuleKey BIGINT NOT NULL, VersionNumber INT NOT NULL, StateCode NVARCHAR(12) NOT NULL DEFAULT N'DRAFT', EvaluatorCode NVARCHAR(60) NOT NULL,
 EvaluationModeCode NVARCHAR(16) NOT NULL, TrustPolicyCode NVARCHAR(8) NOT NULL DEFAULT N'QUALIFY', ParametersJson NVARCHAR(MAX) NOT NULL, AudiencePolicyJson NVARCHAR(MAX) NOT NULL,
 CreatedByUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_MyRuleVersion UNIQUE(MonitorRuleKey,VersionNumber), CONSTRAINT FK_MyRuleVersion_Rule FOREIGN KEY(MonitorRuleKey) REFERENCES mycroft.MonitorRule(MonitorRuleKey),
 CONSTRAINT FK_MyRuleVersion_Creator FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_MyRuleVersion_Approver FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MyRuleVersion_State CHECK(StateCode IN(N'DRAFT',N'TESTING',N'SHADOW',N'APPROVED',N'ACTIVE',N'PAUSED',N'DEPRECATED')),
 CONSTRAINT CK_MyRuleVersion_Mode CHECK(EvaluationModeCode IN(N'IMMEDIATE',N'MICRO_BATCH',N'BATCH_COMPLETE',N'SCHEDULED',N'EXPECTED_EVENT')),
 CONSTRAINT CK_MyRuleVersion_Trust CHECK(TrustPolicyCode IN(N'SUPPRESS',N'QUALIFY')),
 CONSTRAINT CK_MyRuleVersion_Json CHECK(ISJSON(ParametersJson)=1 AND ISJSON(AudiencePolicyJson)=1),
 CONSTRAINT CK_MyRuleVersion_Separation CHECK(ApprovedByUserKey IS NULL OR CreatedByUserKey IS NULL OR ApprovedByUserKey<>CreatedByUserKey));
GO
/* Which captured source (and which of its columns) can make a rule's answer change: the planner reads this, so an application-stage change queues the stage monitors and not the finance ones.
   ColumnName NULL means any captured column of the source. */
IF OBJECT_ID(N'mycroft.MonitorRuleDependency',N'U') IS NULL CREATE TABLE mycroft.MonitorRuleDependency(
 MonitorRuleDependencyKey BIGINT IDENTITY PRIMARY KEY, MonitorRuleKey BIGINT NOT NULL, SourceKey BIGINT NOT NULL, ColumnName NVARCHAR(80) NULL, ModeCode NVARCHAR(16) NOT NULL,
 CONSTRAINT UQ_MyRuleDependency UNIQUE(MonitorRuleKey,SourceKey,ColumnName),
 CONSTRAINT FK_MyRuleDependency_Rule FOREIGN KEY(MonitorRuleKey) REFERENCES mycroft.MonitorRule(MonitorRuleKey), CONSTRAINT FK_MyRuleDependency_Source FOREIGN KEY(SourceKey) REFERENCES mycroft.Source(SourceKey),
 CONSTRAINT CK_MyRuleDependency_Mode CHECK(ModeCode IN(N'IMMEDIATE',N'MICRO_BATCH',N'BATCH_COMPLETE',N'SCHEDULED',N'EXPECTED_EVENT')));
GO
IF OBJECT_ID(N'mycroft.EvaluationQueue',N'U') IS NULL CREATE TABLE mycroft.EvaluationQueue(
 EvaluationQueueKey BIGINT IDENTITY PRIMARY KEY, MonitorRuleVersionKey BIGINT NOT NULL, EntityType NVARCHAR(40) NOT NULL, EntityCode NVARCHAR(80) NULL, PropertyKey BIGINT NULL,
 GrainCode NVARCHAR(20) NOT NULL, WindowCode NVARCHAR(40) NULL, DedupeSignature NVARCHAR(300) NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'QUEUED',
 NotBeforeUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), EnqueuedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), SourceEventCount INT NOT NULL DEFAULT(1), AttemptCount INT NOT NULL DEFAULT(0),
 ClaimedBy NVARCHAR(100) NULL, ClaimedAtUtc DATETIME2(3) NULL, CompletedAtUtc DATETIME2(3) NULL, LastErrorText NVARCHAR(300) NULL,
 CONSTRAINT FK_MyEvalQueue_Version FOREIGN KEY(MonitorRuleVersionKey) REFERENCES mycroft.MonitorRuleVersion(MonitorRuleVersionKey), CONSTRAINT FK_MyEvalQueue_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_MyEvalQueue_Status CHECK(StatusCode IN(N'QUEUED',N'CLAIMED',N'DONE',N'POISON')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_MyEvalQueue_Open' AND object_id=OBJECT_ID(N'mycroft.EvaluationQueue')) CREATE UNIQUE INDEX UX_MyEvalQueue_Open ON mycroft.EvaluationQueue(DedupeSignature) WHERE StatusCode=N'QUEUED';
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyEvalQueue_Due' AND object_id=OBJECT_ID(N'mycroft.EvaluationQueue')) CREATE INDEX IX_MyEvalQueue_Due ON mycroft.EvaluationQueue(NotBeforeUtc,EvaluationQueueKey) WHERE StatusCode=N'QUEUED';
GO
/* A finding is the durable business issue; a notification is one delivery about it. DedupeSignature is rule family, entity, scope, period and condition (never a time) so a worse reading updates the
   same finding. At most one finding in a live state per signature (the filtered unique index). ParentFindingKey links a recurrence to the finding it follows. */
IF OBJECT_ID(N'mycroft.Finding',N'U') IS NULL CREATE TABLE mycroft.Finding(
 FindingKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), MonitorRuleVersionKey BIGINT NOT NULL, DedupeSignature NVARCHAR(300) NOT NULL,
 StateCode NVARCHAR(24) NOT NULL, SeverityCode NVARCHAR(14) NOT NULL, PropertyKey BIGINT NULL, EntityType NVARCHAR(40) NULL, EntityCode NVARCHAR(80) NULL, EntityPublicId UNIQUEIDENTIFIER NULL,
 TitleText NVARCHAR(200) NOT NULL, SummaryText NVARCHAR(600) NOT NULL, QualifiedReason NVARCHAR(200) NULL, OpenedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 LastEvaluatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), LastWorsenedAtUtc DATETIME2(3) NULL, RecoveredAtUtc DATETIME2(3) NULL, ResolvedAtUtc DATETIME2(3) NULL,
 ClearObservations INT NOT NULL DEFAULT(0), OccurrenceCount INT NOT NULL DEFAULT(1), ParentFindingKey BIGINT NULL,
 CONSTRAINT UQ_MyFinding_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_MyFinding_Version FOREIGN KEY(MonitorRuleVersionKey) REFERENCES mycroft.MonitorRuleVersion(MonitorRuleVersionKey), CONSTRAINT FK_MyFinding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_MyFinding_Parent FOREIGN KEY(ParentFindingKey) REFERENCES mycroft.Finding(FindingKey),
 CONSTRAINT CK_MyFinding_State CHECK(StateCode IN(N'CANDIDATE',N'ACTIVE',N'ACKNOWLEDGED',N'IN_PROGRESS',N'MONITORING_RECOVERY',N'RECOVERED',N'RESOLVED',N'QUALIFIED',N'BASELINED',N'SUPPRESSED',N'INSUFFICIENT_DATA',N'HISTORY_INCOMPLETE',N'ESCALATED',N'DISMISSED_WITH_REASON',N'REOPENED')),
 CONSTRAINT CK_MyFinding_Severity CHECK(SeverityCode IN(N'INFORMATIONAL',N'LOW',N'MODERATE',N'HIGH',N'CRITICAL')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_MyFinding_Live' AND object_id=OBJECT_ID(N'mycroft.Finding')) CREATE UNIQUE INDEX UX_MyFinding_Live ON mycroft.Finding(DedupeSignature) WHERE StateCode IN(N'CANDIDATE',N'ACTIVE',N'ACKNOWLEDGED',N'IN_PROGRESS',N'MONITORING_RECOVERY',N'QUALIFIED',N'BASELINED',N'ESCALATED',N'REOPENED');
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyFinding_Property' AND object_id=OBJECT_ID(N'mycroft.Finding')) CREATE INDEX IX_MyFinding_Property ON mycroft.Finding(PropertyKey,StateCode,SeverityCode) INCLUDE(OpenedAtUtc);
GO
IF OBJECT_ID(N'mycroft.FindingEvidence',N'U') IS NULL CREATE TABLE mycroft.FindingEvidence(
 FindingEvidenceKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, EvidenceSequence INT NOT NULL, MetricCode NVARCHAR(60) NULL, MetricVersionNumber INT NULL, LabelText NVARCHAR(160) NOT NULL,
 ActualValue DECIMAL(19,4) NULL, ThresholdValue DECIMAL(19,4) NULL, BaselineValue DECIMAL(19,4) NULL, NumeratorValue DECIMAL(19,4) NULL, DenominatorValue DECIMAL(19,4) NULL, UnitCode NVARCHAR(20) NOT NULL,
 PeriodText NVARCHAR(40) NULL, AsOfUtc DATETIME2(3) NOT NULL, FreshnessStatusCode NVARCHAR(30) NULL, CompletenessCode NVARCHAR(20) NULL, LimitationText NVARCHAR(300) NULL, SourceEventPublicId UNIQUEIDENTIFIER NULL,
 RecordedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MyEvidence UNIQUE(FindingKey,EvidenceSequence), CONSTRAINT FK_MyEvidence_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey));
GO
IF OBJECT_ID(N'mycroft.EvaluationRun',N'U') IS NULL CREATE TABLE mycroft.EvaluationRun(
 EvaluationRunKey BIGINT IDENTITY PRIMARY KEY, EvaluationQueueKey BIGINT NULL, MonitorRuleVersionKey BIGINT NOT NULL, FindingKey BIGINT NULL, StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL,
 OutcomeCode NVARCHAR(20) NOT NULL, DataStatusCode NVARCHAR(30) NULL, IsBaselineRun BIT NOT NULL DEFAULT(0), DurationMs INT NULL, ErrorText NVARCHAR(300) NULL,
 CONSTRAINT FK_MyEvalRun_Queue FOREIGN KEY(EvaluationQueueKey) REFERENCES mycroft.EvaluationQueue(EvaluationQueueKey), CONSTRAINT FK_MyEvalRun_Version FOREIGN KEY(MonitorRuleVersionKey) REFERENCES mycroft.MonitorRuleVersion(MonitorRuleVersionKey),
 CONSTRAINT FK_MyEvalRun_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey),
 CONSTRAINT CK_MyEvalRun_Outcome CHECK(OutcomeCode IN(N'NO_CHANGE',N'OPENED',N'WORSENED',N'RECOVERING',N'RECOVERED',N'SUPPRESSED',N'QUALIFIED',N'INSUFFICIENT_DATA',N'BASELINED',N'ERROR')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyEvalRun_Time' AND object_id=OBJECT_ID(N'mycroft.EvaluationRun')) CREATE INDEX IX_MyEvalRun_Time ON mycroft.EvaluationRun(StartedAtUtc DESC);
GO
IF OBJECT_ID(N'mycroft.FindingHistory',N'U') IS NULL CREATE TABLE mycroft.FindingHistory(
 FindingHistoryKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, FromStateCode NVARCHAR(24) NULL, ToStateCode NVARCHAR(24) NOT NULL, SeverityCode NVARCHAR(14) NOT NULL, ReasonCode NVARCHAR(40) NOT NULL,
 ActorUserKey BIGINT NULL, EvaluationRunKey BIGINT NULL, OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyHistory_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyHistory_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_MyHistory_Run FOREIGN KEY(EvaluationRunKey) REFERENCES mycroft.EvaluationRun(EvaluationRunKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyHistory_Finding' AND object_id=OBJECT_ID(N'mycroft.FindingHistory')) CREATE INDEX IX_MyHistory_Finding ON mycroft.FindingHistory(FindingKey,OccurredAtUtc);
GO
/* Who may see a finding. Resolved at delivery (role, scope through app.fnAllowedProperty, the permission the evidence needs, not muted) and checked again on every read. */
IF OBJECT_ID(N'mycroft.FindingAudience',N'U') IS NULL CREATE TABLE mycroft.FindingAudience(
 FindingAudienceKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, AudienceClassCode NVARCHAR(10) NOT NULL, RoleCode NVARCHAR(40) NOT NULL, ViewTemplateCode NVARCHAR(40) NULL,
 ResolvedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), FirstSeenAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_MyAudience UNIQUE(FindingKey,AppUserKey), CONSTRAINT FK_MyAudience_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyAudience_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MyAudience_Class CHECK(AudienceClassCode IN(N'OWNER',N'ACTION',N'INFORM',N'ESCALATE')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyAudience_User' AND object_id=OBJECT_ID(N'mycroft.FindingAudience')) CREATE INDEX IX_MyAudience_User ON mycroft.FindingAudience(AppUserKey,FindingKey);
GO
/* What a person did about a finding. Dismissing or snoozing is theirs alone and never changes the finding. */
IF OBJECT_ID(N'mycroft.FindingInteraction',N'U') IS NULL CREATE TABLE mycroft.FindingInteraction(
 FindingInteractionKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, InteractionCode NVARCHAR(24) NOT NULL, ReasonText NVARCHAR(300) NULL, SnoozeUntilUtc DATETIME2(3) NULL,
 OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyInteraction_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyInteraction_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MyInteraction_Code CHECK(InteractionCode IN(N'SEEN',N'ACKNOWLEDGED',N'DISMISSED',N'SNOOZED',N'USEFUL',N'NOT_USEFUL')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyInteraction_FindingUser' AND object_id=OBJECT_ID(N'mycroft.FindingInteraction')) CREATE INDEX IX_MyInteraction_FindingUser ON mycroft.FindingInteraction(FindingKey,AppUserKey,OccurredAtUtc);
GO
/* Phase 27 C4: which monitor's findings a chart may show. A registry metric code to a monitor rule; configuration, so a demonstration reset keeps it. Nothing here is an identifier a client sends. */
IF OBJECT_ID(N'mycroft.ChartFindingLink',N'U') IS NULL CREATE TABLE mycroft.ChartFindingLink(
 ChartFindingLinkKey BIGINT IDENTITY PRIMARY KEY, MetricCode NVARCHAR(30) NOT NULL, MonitorRuleKey BIGINT NOT NULL,
 CONSTRAINT UQ_MyChartLink UNIQUE(MetricCode,MonitorRuleKey), CONSTRAINT FK_MyChartLink_Rule FOREIGN KEY(MonitorRuleKey) REFERENCES mycroft.MonitorRule(MonitorRuleKey));
GO
/* What people said and did on a finding screen (M5): a comment, or an assignment to another person already in the finding's audience. Written by people, so it is free text and is never copied to a model
   or to the change capture. Not addressed by public id: a note is only ever read as part of its finding. */
IF OBJECT_ID(N'mycroft.FindingNote',N'U') IS NULL CREATE TABLE mycroft.FindingNote(
 FindingNoteKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, AuthorUserKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, AssigneeUserKey BIGINT NULL, BodyText NVARCHAR(500) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyNote_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyNote_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_MyNote_Assignee FOREIGN KEY(AssigneeUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT CK_MyNote_Kind CHECK(KindCode IN(N'COMMENT',N'ASSIGNMENT')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyNote_Finding' AND object_id=OBJECT_ID(N'mycroft.FindingNote')) CREATE INDEX IX_MyNote_Finding ON mycroft.FindingNote(FindingKey,CreatedAtUtc);
GO
/* A model-use record: capability, model, prompt version, input hash, token counts, latency and the validation outcome. Never the prompt and never the answer text. */
IF OBJECT_ID(N'mycroft.AiRun',N'U') IS NULL CREATE TABLE mycroft.AiRun(
 AiRunKey BIGINT IDENTITY PRIMARY KEY, CapabilityCode NVARCHAR(20) NOT NULL, ModelCode NVARCHAR(60) NOT NULL, PromptVersion NVARCHAR(20) NOT NULL, InputHash BINARY(32) NOT NULL, InputTokens INT NOT NULL DEFAULT(0),
 OutputTokens INT NOT NULL DEFAULT(0), LatencyMs INT NULL, ValidationCode NVARCHAR(30) NOT NULL, OutcomeCode NVARCHAR(20) NOT NULL, FindingKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyAiRun_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey),
 CONSTRAINT CK_MyAiRun_Capability CHECK(CapabilityCode IN(N'NARRATE',N'DIGEST',N'TRIAGE',N'ANALYST',N'RULE_DRAFT')));
GO
IF OBJECT_ID(N'mycroft.FindingNarrative',N'U') IS NULL CREATE TABLE mycroft.FindingNarrative(
 FindingNarrativeKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, AudienceRoleCode NVARCHAR(40) NULL, SourceCode NVARCHAR(10) NOT NULL, HeadlineText NVARCHAR(200) NOT NULL, SummaryText NVARCHAR(1200) NOT NULL,
 WhyNowText NVARCHAR(600) NULL, NextStepsJson NVARCHAR(MAX) NULL, AiRunKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyNarrative_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyNarrative_AiRun FOREIGN KEY(AiRunKey) REFERENCES mycroft.AiRun(AiRunKey),
 CONSTRAINT CK_MyNarrative_Source CHECK(SourceCode IN(N'TEMPLATE',N'WINSTON')), CONSTRAINT CK_MyNarrative_Json CHECK(NextStepsJson IS NULL OR ISJSON(NextStepsJson)=1));
GO
IF OBJECT_ID(N'mycroft.NotificationDelivery',N'U') IS NULL CREATE TABLE mycroft.NotificationDelivery(
 NotificationDeliveryKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, ChannelCode NVARCHAR(10) NOT NULL DEFAULT N'BELL', AppNotificationKey BIGINT NULL,
 StatusCode NVARCHAR(12) NOT NULL DEFAULT N'PENDING', CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), DeliveredAtUtc DATETIME2(3) NULL, ReadAtUtc DATETIME2(3) NULL, FailureText NVARCHAR(300) NULL,
 CONSTRAINT FK_MyDelivery_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey), CONSTRAINT FK_MyDelivery_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_MyDelivery_Notification FOREIGN KEY(AppNotificationKey) REFERENCES app.AppNotification(AppNotificationKey),
 CONSTRAINT CK_MyDelivery_Channel CHECK(ChannelCode IN(N'BELL',N'BRIEFING')), CONSTRAINT CK_MyDelivery_Status CHECK(StatusCode IN(N'PENDING',N'DELIVERED',N'FAILED',N'SUPPRESSED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyDelivery_User' AND object_id=OBJECT_ID(N'mycroft.NotificationDelivery')) CREATE INDEX IX_MyDelivery_User ON mycroft.NotificationDelivery(AppUserKey,CreatedAtUtc DESC);
GO
/* The per-person change cursor (nothing is lost when a real-time hint is missed): GET /mycroft/changes?after=<ChangeFeedKey>. The key only ever grows; a row names the kind of change and the public id of the
   entity, never a figure or a text. */
IF OBJECT_ID(N'mycroft.ChangeFeed',N'U') IS NULL CREATE TABLE mycroft.ChangeFeed(
 ChangeFeedKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(40) NOT NULL, EntityPublicId UNIQUEIDENTIFIER NULL, VersionNumber INT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_MyChangeFeed_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyChangeFeed_User' AND object_id=OBJECT_ID(N'mycroft.ChangeFeed')) CREATE INDEX IX_MyChangeFeed_User ON mycroft.ChangeFeed(AppUserKey,ChangeFeedKey);
GO
IF OBJECT_ID(N'mycroft.Setting',N'U') IS NULL CREATE TABLE mycroft.Setting(
 SettingKey BIGINT IDENTITY PRIMARY KEY, SettingCode NVARCHAR(80) NOT NULL, ValueText NVARCHAR(400) NOT NULL, ValueTypeCode NVARCHAR(8) NOT NULL, DescriptionText NVARCHAR(300) NOT NULL,
 UpdatedByUserKey BIGINT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_MySetting_Code UNIQUE(SettingCode), CONSTRAINT FK_MySetting_User FOREIGN KEY(UpdatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MySetting_Type CHECK(ValueTypeCode IN(N'INT',N'BOOL',N'TEXT',N'MS',N'MINUTES')));
GO
IF OBJECT_ID(N'mycroft.AdminAudit',N'U') IS NULL CREATE TABLE mycroft.AdminAudit(
 AdminAuditKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NULL, ActionCode NVARCHAR(60) NOT NULL, TargetType NVARCHAR(40) NOT NULL, TargetCode NVARCHAR(100) NULL, DetailText NVARCHAR(500) NULL,
 OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CorrelationId UNIQUEIDENTIFIER NULL,
 CONSTRAINT FK_MyAdminAudit_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MyAdminAudit_Time' AND object_id=OBJECT_ID(N'mycroft.AdminAudit')) CREATE INDEX IX_MyAdminAudit_Time ON mycroft.AdminAudit(OccurredAtUtc DESC);
GO
IF OBJECT_ID(N'mycroft.SimRun',N'U') IS NULL CREATE TABLE mycroft.SimRun(
 SimRunKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ScenarioCode NVARCHAR(40) NOT NULL, StatusCode NVARCHAR(12) NOT NULL, StartedByUserKey BIGINT NOT NULL,
 StartedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CompletedAtUtc DATETIME2(3) NULL, ParametersJson NVARCHAR(MAX) NULL, EffectText NVARCHAR(500) NULL,
 CONSTRAINT UQ_MySimRun_PublicId UNIQUE(PublicId), CONSTRAINT FK_MySimRun_User FOREIGN KEY(StartedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MySimRun_Status CHECK(StatusCode IN(N'RUNNING',N'APPLIED',N'REVERTED',N'FAILED')), CONSTRAINT CK_MySimRun_Json CHECK(ParametersJson IS NULL OR ISJSON(ParametersJson)=1));
GO
/* What a simulator run changed, so it can be recovered or reverted: one row per application, work order, pace snapshot, ledger line, dataset or capture agent, with what it was before (stage and status, or the two numbers) and the stage event the run added. Codes only. */
IF OBJECT_ID(N'mycroft.SimRunItem',N'U') IS NULL CREATE TABLE mycroft.SimRunItem(
 SimRunItemKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, EntityType NVARCHAR(20) NOT NULL, EntityKey BIGINT NOT NULL, EntityCode NVARCHAR(80) NOT NULL, AddedEventKey BIGINT NULL,
 BeforeStageCode NVARCHAR(30) NULL, BeforeStatusCode NVARCHAR(30) NULL, BeforeNumberA DECIMAL(19,4) NULL, BeforeNumberB DECIMAL(19,4) NULL, RecoveredAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_MySimItem_Run FOREIGN KEY(SimRunKey) REFERENCES mycroft.SimRun(SimRunKey), CONSTRAINT CK_MySimItem_Type CHECK(EntityType IN(N'APPLICATION',N'WORK_ORDER',N'PACE_SNAPSHOT',N'LEDGER_LINE',N'DATASET',N'CAPTURE')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MySimItem_Run' AND object_id=OBJECT_ID(N'mycroft.SimRunItem')) CREATE INDEX IX_MySimItem_Run ON mycroft.SimRunItem(SimRunKey,EntityType);
GO
IF OBJECT_ID(N'mycroft.DemoReset',N'U') IS NULL CREATE TABLE mycroft.DemoReset(
 DemoResetKey BIGINT IDENTITY PRIMARY KEY, StartedByUserKey BIGINT NULL, StartedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(), CompletedAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(12) NOT NULL,
 StepCode NVARCHAR(60) NULL, StepsDone INT NOT NULL DEFAULT(0), StepsTotal INT NOT NULL DEFAULT(0), FailureText NVARCHAR(500) NULL,
 CONSTRAINT FK_MyDemoReset_User FOREIGN KEY(StartedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MyDemoReset_Status CHECK(StatusCode IN(N'RUNNING',N'DONE',N'FAILED')));
GO
/* Phase 27 C5: playbooks. A playbook is data: the condition it answers, when it applies, the step in words, the role that owns it and the measure to re-measure. Code selects playbooks
   (Domain/Recommendations.cs); Winston may word and rank them but never invents a step. Addressed by code only, never by a client-sent id; configuration, so it carries no personal data. */
IF OBJECT_ID(N'app.Playbook',N'U') IS NULL CREATE TABLE app.Playbook(
 PlaybookKey BIGINT IDENTITY PRIMARY KEY, PlaybookCode NVARCHAR(40) NOT NULL, ConditionKind NVARCHAR(30) NOT NULL, TriggerCode NVARCHAR(30) NOT NULL, Title NVARCHAR(200) NOT NULL,
 StepText NVARCHAR(600) NOT NULL, OwnerRoleCode NVARCHAR(30) NOT NULL, ExpectedMetricCode NVARCHAR(30) NOT NULL, ReviewDays INT NOT NULL, HypothesisText NVARCHAR(300) NULL,
 SortOrder INT NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_Playbook_Code UNIQUE(PlaybookCode), CONSTRAINT CK_Playbook_Review CHECK(ReviewDays BETWEEN 1 AND 90),
 CONSTRAINT CK_Playbook_Trigger CHECK(TriggerCode IN(N'ALWAYS',N'NOT_LIKE_FOR_LIKE',N'HAS_EXCLUDED')));
GO
/* Phase 27 C6: outcome verification. An action drafted from a recommendation can be watched: the baseline of the measure is stored (by the server, at creation), the observation date is the playbook's
   review days later, and the verdict is recorded apart from the action's own status. Counts, codes and measure values only; no free text, no names. */
IF OBJECT_ID(N'app.ActionTarget',N'U') IS NULL CREATE TABLE app.ActionTarget(
 ActionTargetKey BIGINT IDENTITY PRIMARY KEY, ActionItemKey BIGINT NOT NULL, MetricCode NVARCHAR(20) NOT NULL, PlaybookCode NVARCHAR(40) NULL,
 BaselineValue DECIMAL(19,6) NOT NULL, BaselineUnit NVARCHAR(20) NOT NULL, BaselineDate DATE NOT NULL, WindowDays INT NOT NULL, ObserveOnDate DATE NOT NULL,
 VerdictCode NVARCHAR(20) NULL, VerdictValue DECIMAL(19,6) NULL, VerdictDate DATE NULL, VerdictAtUtc DATETIME2(3) NULL,
 FeedbackReasonCode NVARCHAR(30) NULL, FeedbackAtUtc DATETIME2(3) NULL, FeedbackUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ActionTarget_Action UNIQUE(ActionItemKey),
 CONSTRAINT FK_ActionTarget_Action FOREIGN KEY(ActionItemKey) REFERENCES app.ActionItem(ActionItemKey),
 CONSTRAINT FK_ActionTarget_Feedback FOREIGN KEY(FeedbackUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ActionTarget_Window CHECK(WindowDays BETWEEN 1 AND 90),
 CONSTRAINT CK_ActionTarget_Verdict CHECK(VerdictCode IS NULL OR VerdictCode IN(N'RECOVERED',N'IMPROVING',N'NO_CHANGE',N'WORSE',N'UNKNOWN')),
 CONSTRAINT CK_ActionTarget_Reason CHECK(FeedbackReasonCode IS NULL OR FeedbackReasonCode IN(N'HELPFUL',N'ALREADY_KNEW',N'NOT_RELEVANT',N'WRONG_STEP',N'TOO_VAGUE',N'OTHER')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionTarget_Due' AND object_id=OBJECT_ID(N'app.ActionTarget')) CREATE INDEX IX_ActionTarget_Due ON app.ActionTarget(ObserveOnDate) WHERE VerdictCode IS NULL;
GO
/* Phase 27 C7: counts for the chart-to-action loop (design section 15). One row per day, event and reason code. Counts only: no content, no person, no action or finding id. */
IF OBJECT_ID(N'ops.ChartLoopCount',N'U') IS NULL CREATE TABLE ops.ChartLoopCount(
 ChartLoopCountKey BIGINT IDENTITY PRIMARY KEY, CountDate DATE NOT NULL, EventCode VARCHAR(30) NOT NULL, ReasonCode VARCHAR(30) NOT NULL DEFAULT '', Total INT NOT NULL,
 CONSTRAINT UQ_ChartLoopCount UNIQUE(CountDate,EventCode,ReasonCode),
 CONSTRAINT CK_ChartLoopCount_Event CHECK(EventCode IN ('RECOMMENDATION_SHOWN','WATCH_STARTED','VERDICT','FEEDBACK')), CONSTRAINT CK_ChartLoopCount_Total CHECK(Total>=0));
GO
/* LSG1: Campus Leasing public content and lead capture. A listing is the public words about a property (no rent, no availability: those are LSG2); amenities are codes from a fixed list in LeasingContent.cs.
   A lead is one person's interest in one property, kept with the consent they gave. A prospect is not a resident: nothing here is a lease, an applicant or a resident record. */
IF OBJECT_ID(N'app.LeasingListing',N'U') IS NULL CREATE TABLE app.LeasingListing(
 PropertyKey BIGINT NOT NULL PRIMARY KEY, Headline NVARCHAR(120) NOT NULL, Summary NVARCHAR(600) NOT NULL, WalkNote NVARCHAR(200) NULL, IsPublished BIT NOT NULL DEFAULT(1),
 CONSTRAINT FK_LeasingListing_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingAmenity',N'U') IS NULL CREATE TABLE app.LeasingAmenity(
 LeasingAmenityKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, AmenityCode NVARCHAR(30) NOT NULL,
 CONSTRAINT UQ_LeasingAmenity UNIQUE(PropertyKey,AmenityCode),
 CONSTRAINT FK_LeasingAmenity_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingLead',N'U') IS NULL CREATE TABLE app.LeasingLead(
 LeasingLeadKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, GivenName NVARCHAR(80) NOT NULL, Email NVARCHAR(254) NOT NULL,
 PhoneText NVARCHAR(30) NULL, FollowUpCode NVARCHAR(10) NOT NULL, MoveInTermCode NVARCHAR(20) NULL, ConsentVersion NVARCHAR(20) NOT NULL, ConsentAtUtc DATETIME2(3) NOT NULL,
 SourceCode NVARCHAR(20) NOT NULL DEFAULT N'PUBLIC_SITE', StatusCode NVARCHAR(10) NOT NULL DEFAULT N'NEW', CreatedAtUtc DATETIME2(3) NOT NULL, LastSeenAtUtc DATETIME2(3) NOT NULL, RepeatCount INT NOT NULL DEFAULT 0, ContactedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingLead_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingLead_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingLead_FollowUp CHECK(FollowUpCode IN(N'EMAIL',N'PHONE',N'NONE')),
 CONSTRAINT CK_LeasingLead_Status CHECK(StatusCode IN(N'NEW',N'CONTACTED',N'CLOSED')),
 CONSTRAINT CK_LeasingLead_Phone CHECK(FollowUpCode<>N'PHONE' OR PhoneText IS NOT NULL),
 CONSTRAINT CK_LeasingLead_Repeat CHECK(RepeatCount>=0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLead_Email' AND object_id=OBJECT_ID(N'app.LeasingLead')) CREATE INDEX IX_LeasingLead_Email ON app.LeasingLead(Email,PropertyKey) INCLUDE(CreatedAtUtc);
GO
/* LSG6: when a person marked the lead contacted (set with StatusCode CONTACTED by the funnel screen; null while NEW). The funnel's lead response measure reads it. The CREATE above has it for a new
   database; this adds it to one made before LSG6. */
IF COL_LENGTH(N'app.LeasingLead',N'ContactedAtUtc') IS NULL ALTER TABLE app.LeasingLead ADD ContactedAtUtc DATETIME2(3) NULL;
GO

/* LSG3: a question a prospect sent to a person from Campus Leasing. The topic is a code from the fixed list in LeasingAnswerRules.cs; the note is short plain words (no contact details; checked in the API). Same consent
   and follow-up choice as a lead. A question is not a lead, an application or a resident record. */
IF OBJECT_ID(N'app.LeasingQuestion',N'U') IS NULL CREATE TABLE app.LeasingQuestion(
 LeasingQuestionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NULL, TopicCode NVARCHAR(20) NOT NULL, NoteText NVARCHAR(300) NULL,
 GivenName NVARCHAR(80) NOT NULL, Email NVARCHAR(254) NOT NULL, PhoneText NVARCHAR(30) NULL, FollowUpCode NVARCHAR(10) NOT NULL, ConsentVersion NVARCHAR(20) NOT NULL, ConsentAtUtc DATETIME2(3) NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL DEFAULT N'NEW', CreatedAtUtc DATETIME2(3) NOT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingQuestion_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingQuestion_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingQuestion_Topic CHECK(TopicCode IN(N'FLOOR_PLANS',N'AMENITIES',N'RENT',N'AVAILABILITY',N'TOURS',N'APPLYING',N'LEASE',N'ACCESSIBILITY',N'OTHER')),
 CONSTRAINT CK_LeasingQuestion_FollowUp CHECK(FollowUpCode IN(N'EMAIL',N'PHONE',N'NONE')),
 CONSTRAINT CK_LeasingQuestion_Status CHECK(StatusCode IN(N'NEW',N'ANSWERED',N'CLOSED')),
 CONSTRAINT CK_LeasingQuestion_Phone CHECK(FollowUpCode<>N'PHONE' OR PhoneText IS NOT NULL));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingQuestion_Email' AND object_id=OBJECT_ID(N'app.LeasingQuestion')) CREATE INDEX IX_LeasingQuestion_Email ON app.LeasingQuestion(Email,CreatedAtUtc);
GO
/* LSG7: when a person on the property team answered the question (NULL until then). */
IF COL_LENGTH(N'app.LeasingQuestion',N'AnsweredAtUtc') IS NULL ALTER TABLE app.LeasingQuestion ADD AnsweredAtUtc DATETIME2(3) NULL;
GO

/* LSG4: staffed tours. A window is a weekly time a property can start a tour (weekday 1 Monday to 7 Sunday, a property-local start time, how many may start then); the times a prospect can book are worked out from
   the windows and the clock's date, so they follow the demonstration date. A booking is one prospect's place at a date and time, changed by its reference together with the email it was made with. A tour is not an
   application or a lease. Outcome (ATTENDED, NO_SHOW) is recorded by a person; no screen sets it yet. */
IF OBJECT_ID(N'app.LeasingTourWindow',N'U') IS NULL CREATE TABLE app.LeasingTourWindow(
 LeasingTourWindowKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, WeekdayNumber TINYINT NOT NULL, StartTime TIME(0) NOT NULL, Capacity TINYINT NOT NULL,
 CONSTRAINT UQ_LeasingTourWindow UNIQUE(PropertyKey,WeekdayNumber,StartTime),
 CONSTRAINT FK_LeasingTourWindow_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingTourWindow_Weekday CHECK(WeekdayNumber BETWEEN 1 AND 7),
 CONSTRAINT CK_LeasingTourWindow_Capacity CHECK(Capacity BETWEEN 1 AND 10));
GO
IF OBJECT_ID(N'app.LeasingTourBooking',N'U') IS NULL CREATE TABLE app.LeasingTourBooking(
 LeasingTourBookingKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, SlotDate DATE NOT NULL, SlotTime TIME(0) NOT NULL,
 GivenName NVARCHAR(80) NOT NULL, Email NVARCHAR(254) NOT NULL, PhoneText NVARCHAR(30) NULL, FollowUpCode NVARCHAR(10) NOT NULL, ConsentVersion NVARCHAR(20) NOT NULL, ConsentAtUtc DATETIME2(3) NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL DEFAULT N'BOOKED', RescheduleCount INT NOT NULL DEFAULT 0, CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingTourBooking_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingTourBooking_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingTourBooking_FollowUp CHECK(FollowUpCode IN(N'EMAIL',N'PHONE',N'NONE')),
 CONSTRAINT CK_LeasingTourBooking_Status CHECK(StatusCode IN(N'BOOKED',N'CANCELLED',N'ATTENDED',N'NO_SHOW')),
 CONSTRAINT CK_LeasingTourBooking_Phone CHECK(FollowUpCode<>N'PHONE' OR PhoneText IS NOT NULL),
 CONSTRAINT CK_LeasingTourBooking_Reschedules CHECK(RescheduleCount>=0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingTourBooking_Slot' AND object_id=OBJECT_ID(N'app.LeasingTourBooking')) CREATE INDEX IX_LeasingTourBooking_Slot ON app.LeasingTourBooking(PropertyKey,SlotDate,SlotTime) INCLUDE(StatusCode);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingTourBooking_Email' AND object_id=OBJECT_ID(N'app.LeasingTourBooking')) CREATE INDEX IX_LeasingTourBooking_Email ON app.LeasingTourBooking(Email,CreatedAtUtc);
GO

/* LSG5: the signed-in prospect's own rows (a prospect is a person with a LEASING.USE account, never a resident). The profile holds what was verified (simulated: the code is shown on screen and only a hash of
   it is kept in LeasingVerification) and the contact choice with the consent wording version it was made under. Saved places, the application hand-off (the application system is simulated; its status moves only
   when it reports) and the Campus Living invitation a lease report issues all belong to one AppUserKey. An earlier lead is linked by the verified email address and is not changed. */
IF OBJECT_ID(N'app.LeasingProspectProfile',N'U') IS NULL CREATE TABLE app.LeasingProspectProfile(
 LeasingProspectProfileKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, EmailVerifiedAtUtc DATETIME2(3) NULL, PhoneText NVARCHAR(30) NULL, PhoneVerifiedAtUtc DATETIME2(3) NULL,
 FollowUpCode NVARCHAR(10) NULL, ConsentVersion NVARCHAR(20) NULL, ConsentAtUtc DATETIME2(3) NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingProspectProfile_User UNIQUE(AppUserKey),
 CONSTRAINT FK_LeasingProspectProfile_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingProspectProfile_FollowUp CHECK(FollowUpCode IS NULL OR FollowUpCode IN(N'EMAIL',N'PHONE',N'NONE')),
 CONSTRAINT CK_LeasingProspectProfile_Consent CHECK((FollowUpCode IS NULL AND ConsentVersion IS NULL AND ConsentAtUtc IS NULL) OR (FollowUpCode IS NOT NULL AND ConsentVersion IS NOT NULL AND ConsentAtUtc IS NOT NULL)));
GO
IF OBJECT_ID(N'app.LeasingVerification',N'U') IS NULL CREATE TABLE app.LeasingVerification(
 LeasingVerificationKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, ChannelCode NVARCHAR(10) NOT NULL, TargetText NVARCHAR(254) NOT NULL, CodeHash VARBINARY(32) NOT NULL,
 ExpiresAtUtc DATETIME2(3) NOT NULL, Attempts INT NOT NULL DEFAULT 0, UsedAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingVerification_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingVerification_Channel CHECK(ChannelCode IN(N'EMAIL',N'PHONE')),
 CONSTRAINT CK_LeasingVerification_Attempts CHECK(Attempts>=0));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingVerification_User' AND object_id=OBJECT_ID(N'app.LeasingVerification')) CREATE INDEX IX_LeasingVerification_User ON app.LeasingVerification(AppUserKey,ChannelCode,CreatedAtUtc);
GO
IF OBJECT_ID(N'app.LeasingSavedPlace',N'U') IS NULL CREATE TABLE app.LeasingSavedPlace(
 LeasingSavedPlaceKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, SavedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingSavedPlace UNIQUE(AppUserKey,PropertyKey),
 CONSTRAINT FK_LeasingSavedPlace_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingSavedPlace_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingHandoff',N'U') IS NULL CREATE TABLE app.LeasingHandoff(
 LeasingHandoffKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, SourceCode NVARCHAR(20) NOT NULL,
 ReferenceCode NVARCHAR(20) NOT NULL, ConsentVersion NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(12) NOT NULL DEFAULT N'HANDED_OFF', CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingHandoff_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingHandoff_Reference UNIQUE(ReferenceCode),
 CONSTRAINT FK_LeasingHandoff_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingHandoff_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingHandoff_Status CHECK(StatusCode IN(N'HANDED_OFF',N'IN_REVIEW',N'LEASE_SIGNED',N'WITHDRAWN')));
GO
/* One open application per person. */
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_LeasingHandoff_Open' AND object_id=OBJECT_ID(N'app.LeasingHandoff')) CREATE UNIQUE INDEX UX_LeasingHandoff_Open ON app.LeasingHandoff(AppUserKey) WHERE StatusCode IN(N'HANDED_OFF',N'IN_REVIEW');
GO
/* LSG9: the public facts a prospect compares (fees, deposits, utilities, parking, transit, pets, accessibility, policies, how to reach the team), each with the date it was last reviewed; the room type and lease
   lengths of each floor plan; and nearby places with estimated times. All fictional and words only: a fee is a published figure with its period, never added into a total, and there is no safety score. */
IF COL_LENGTH(N'app.LeasingListing',N'ReviewedOn') IS NULL ALTER TABLE app.LeasingListing ADD ReviewedOn DATE NULL;
GO
IF OBJECT_ID(N'app.LeasingPropertyFact',N'U') IS NULL CREATE TABLE app.LeasingPropertyFact(
 LeasingPropertyFactKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, TopicCode NVARCHAR(20) NOT NULL, FactCode NVARCHAR(30) NOT NULL, LabelText NVARCHAR(80) NOT NULL, DetailText NVARCHAR(300) NOT NULL,
 Amount DECIMAL(10,2) NULL, PeriodCode NVARCHAR(10) NULL, ReviewedOn DATE NOT NULL,
 CONSTRAINT UQ_LeasingPropertyFact UNIQUE(PropertyKey,FactCode),
 CONSTRAINT FK_LeasingPropertyFact_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingPropertyFact_Topic CHECK(TopicCode IN(N'FEE',N'DEPOSIT',N'UTILITY',N'PARKING',N'TRANSIT',N'PETS',N'ACCESSIBILITY',N'POLICY',N'CONTACT')),
 CONSTRAINT CK_LeasingPropertyFact_Period CHECK(PeriodCode IS NULL OR PeriodCode IN(N'ONCE',N'MONTHLY')),
 CONSTRAINT CK_LeasingPropertyFact_Amount CHECK(Amount IS NULL OR (Amount>=0 AND PeriodCode IS NOT NULL)));
GO
IF OBJECT_ID(N'app.LeasingPlanOffer',N'U') IS NULL CREATE TABLE app.LeasingPlanOffer(
 FloorPlanKey BIGINT NOT NULL PRIMARY KEY, RoomTypeCode NVARCHAR(10) NOT NULL, Lease5 BIT NOT NULL, Lease10 BIT NOT NULL, Lease12 BIT NOT NULL,
 CONSTRAINT FK_LeasingPlanOffer_FloorPlan FOREIGN KEY(FloorPlanKey) REFERENCES dw.DimFloorPlan(FloorPlanKey),
 CONSTRAINT CK_LeasingPlanOffer_Room CHECK(RoomTypeCode IN(N'PRIVATE',N'SHARED')));
GO
IF OBJECT_ID(N'app.LeasingNearbyPlace',N'U') IS NULL CREATE TABLE app.LeasingNearbyPlace(
 LeasingNearbyPlaceKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(10) NOT NULL, PlaceName NVARCHAR(100) NOT NULL, WalkMinutes SMALLINT NULL, TransitMinutes SMALLINT NULL,
 SourceText NVARCHAR(120) NOT NULL, ReviewedOn DATE NOT NULL,
 CONSTRAINT UQ_LeasingNearbyPlace UNIQUE(PropertyKey,PlaceName),
 CONSTRAINT FK_LeasingNearbyPlace_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingNearbyPlace_Kind CHECK(KindCode IN(N'CAMPUS',N'TRANSIT',N'GROCERY',N'HEALTH',N'FOOD',N'STUDY')),
 CONSTRAINT CK_LeasingNearbyPlace_Time CHECK(WalkMinutes IS NOT NULL OR TransitMinutes IS NOT NULL));
GO
/* LSG9: a prospect's own label and note on a saved place; who hosts a tour window and what a booking asks for (party size, one access need); and the optional marketing consent, kept apart from tour and
   application messages, with the preferred move-in term. */
IF COL_LENGTH(N'app.LeasingSavedPlace',N'LabelText') IS NULL ALTER TABLE app.LeasingSavedPlace ADD LabelText NVARCHAR(40) NULL, NoteText NVARCHAR(300) NULL;
GO
IF COL_LENGTH(N'app.LeasingTourWindow',N'HostName') IS NULL ALTER TABLE app.LeasingTourWindow ADD HostName NVARCHAR(80) NULL;
GO
IF COL_LENGTH(N'app.LeasingTourBooking',N'PartySize') IS NULL ALTER TABLE app.LeasingTourBooking ADD PartySize TINYINT NOT NULL CONSTRAINT DF_LeasingTourBooking_Party DEFAULT(1), AccessNeedCode NVARCHAR(12) NULL, HostName NVARCHAR(80) NULL;
GO
IF COL_LENGTH(N'app.LeasingProspectProfile',N'MarketingOptIn') IS NULL ALTER TABLE app.LeasingProspectProfile ADD MarketingOptIn BIT NOT NULL CONSTRAINT DF_LeasingProspectProfile_Marketing DEFAULT(0), MarketingAtUtc DATETIME2(3) NULL, PreferredTermCode NVARCHAR(20) NULL;
GO

IF OBJECT_ID(N'app.LeasingLivingInvitation',N'U') IS NULL CREATE TABLE app.LeasingLivingInvitation(
 LeasingLivingInvitationKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, LeasingHandoffKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, CodeText NVARCHAR(20) NOT NULL, IssuedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingLivingInvitation_Handoff UNIQUE(LeasingHandoffKey), CONSTRAINT UQ_LeasingLivingInvitation_Code UNIQUE(CodeText),
 CONSTRAINT FK_LeasingLivingInvitation_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingLivingInvitation_Handoff FOREIGN KEY(LeasingHandoffKey) REFERENCES app.LeasingHandoff(LeasingHandoffKey),
 CONSTRAINT FK_LeasingLivingInvitation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO

/* Campus Leasing applicant workspace (LSG10, docs/campus-leasing-personas-plan.md). An application hangs off one hand-off. The requirement list is data (NULL property or applicant type means every one).
   A document is a sample code and a reference, never a file. Events are the status the source reported; messages are what was said to or by the applicant. */
IF OBJECT_ID(N'app.LeasingRequirement',N'U') IS NULL CREATE TABLE app.LeasingRequirement(
 LeasingRequirementKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NULL, ApplicantTypeCode NVARCHAR(15) NULL, RequirementCode NVARCHAR(30) NOT NULL, KindCode NVARCHAR(10) NOT NULL,
 TitleText NVARCHAR(100) NOT NULL, ExplainText NVARCHAR(300) NOT NULL, SourceText NVARCHAR(100) NOT NULL, OwnerCode NVARCHAR(10) NOT NULL, DueDays INT NULL, SortOrder INT NOT NULL,
 CONSTRAINT UQ_LeasingRequirement UNIQUE(PropertyKey,ApplicantTypeCode,RequirementCode),
 CONSTRAINT FK_LeasingRequirement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingRequirement_Type CHECK(ApplicantTypeCode IS NULL OR ApplicantTypeCode IN(N'STUDENT',N'INTERNATIONAL',N'WORKING')),
 CONSTRAINT CK_LeasingRequirement_Kind CHECK(KindCode IN(N'DETAILS',N'IDENTITY',N'DOCUMENT',N'SUBMIT',N'GUARANTOR',N'SCREENING',N'FEE',N'SIGNATURE')),
 CONSTRAINT CK_LeasingRequirement_Owner CHECK(OwnerCode IN(N'APPLICANT',N'GUARANTOR',N'PROPERTY',N'PROVIDER')),
 CONSTRAINT CK_LeasingRequirement_Due CHECK(DueDays IS NULL OR DueDays>=0));
GO
IF OBJECT_ID(N'app.LeasingApplication',N'U') IS NULL CREATE TABLE app.LeasingApplication(
 LeasingApplicationKey BIGINT IDENTITY PRIMARY KEY, LeasingHandoffKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 ApplicantTypeCode NVARCHAR(15) NULL, TermCode NVARCHAR(20) NULL, RoomPreferenceCode NVARCHAR(10) NULL, LeaseMonths TINYINT NULL, FirstTimeRenter BIT NOT NULL DEFAULT(0),
 IdentityStateCode NVARCHAR(15) NOT NULL DEFAULT N'NOT_STARTED', IdentityAtUtc DATETIME2(3) NULL, SubmittedAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingApplication_Handoff UNIQUE(LeasingHandoffKey),
 CONSTRAINT FK_LeasingApplication_Handoff FOREIGN KEY(LeasingHandoffKey) REFERENCES app.LeasingHandoff(LeasingHandoffKey),
 CONSTRAINT FK_LeasingApplication_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingApplication_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingApplication_Identity CHECK(IdentityStateCode IN(N'NOT_STARTED',N'PENDING',N'VERIFIED',N'NEEDS_REVIEW',N'FAILED')),
 CONSTRAINT CK_LeasingApplication_Type CHECK(ApplicantTypeCode IS NULL OR ApplicantTypeCode IN(N'STUDENT',N'INTERNATIONAL',N'WORKING')),
 CONSTRAINT CK_LeasingApplication_Months CHECK(LeaseMonths IS NULL OR LeaseMonths IN(5,10,12)));
GO
IF OBJECT_ID(N'app.LeasingDocument',N'U') IS NULL CREATE TABLE app.LeasingDocument(
 LeasingDocumentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingApplicationKey BIGINT NOT NULL, RequirementCode NVARCHAR(30) NOT NULL, VersionNumber INT NOT NULL,
 SampleCode NVARCHAR(20) NOT NULL, ReferenceCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'SUBMITTED', ReasonCode NVARCHAR(20) NULL, SubmittedAtUtc DATETIME2(3) NOT NULL, ReviewedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingDocument_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingDocument_Version UNIQUE(LeasingApplicationKey,RequirementCode,VersionNumber),
 CONSTRAINT FK_LeasingDocument_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT CK_LeasingDocument_Status CHECK(StatusCode IN(N'SUBMITTED',N'ACCEPTED',N'REPLACE_REQUESTED')),
 CONSTRAINT CK_LeasingDocument_Version CHECK(VersionNumber>=1));
GO
IF OBJECT_ID(N'app.LeasingApplicationEvent',N'U') IS NULL CREATE TABLE app.LeasingApplicationEvent(
 LeasingApplicationEventKey BIGINT IDENTITY PRIMARY KEY, LeasingApplicationKey BIGINT NOT NULL, StatusCode NVARCHAR(20) NOT NULL, SourceStatusText NVARCHAR(100) NOT NULL, SourceText NVARCHAR(80) NOT NULL, ObservedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingApplicationEvent_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT CK_LeasingApplicationEvent_Status CHECK(StatusCode IN(N'STARTED',N'SUBMITTED',N'AWAITING_THIRD_PARTY',N'ACTION_REQUIRED',N'APPROVED',N'DECLINED',N'LEASE_PREPARATION',N'LEASE_EXECUTED',N'WITHDRAWN')));
GO
IF OBJECT_ID(N'app.LeasingApplicationMessage',N'U') IS NULL CREATE TABLE app.LeasingApplicationMessage(
 LeasingApplicationMessageKey BIGINT IDENTITY PRIMARY KEY, LeasingApplicationKey BIGINT NOT NULL, KindCode NVARCHAR(10) NOT NULL, FromText NVARCHAR(80) NOT NULL, TitleText NVARCHAR(150) NOT NULL, BodyText NVARCHAR(600) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingApplicationMessage_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT CK_LeasingApplicationMessage_Kind CHECK(KindCode IN(N'DECISION',N'REQUEST',N'REMINDER',N'QUESTION')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingApplication_User' AND object_id=OBJECT_ID(N'app.LeasingApplication')) CREATE INDEX IX_LeasingApplication_User ON app.LeasingApplication(AppUserKey,CreatedAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingApplication_Property' AND object_id=OBJECT_ID(N'app.LeasingApplication')) CREATE INDEX IX_LeasingApplication_Property ON app.LeasingApplication(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingApplicationEvent_Application' AND object_id=OBJECT_ID(N'app.LeasingApplicationEvent')) CREATE INDEX IX_LeasingApplicationEvent_Application ON app.LeasingApplicationEvent(LeasingApplicationKey,ObservedAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingApplicationMessage_Application' AND object_id=OBJECT_ID(N'app.LeasingApplicationMessage')) CREATE INDEX IX_LeasingApplicationMessage_Application ON app.LeasingApplicationMessage(LeasingApplicationKey,CreatedAtUtc);
GO

/* Campus Leasing co-applicants and guarantors (LSG11, docs/campus-leasing-personas-plan.md). An invitation is a hashed, expiring token; accepting it makes the invitee's own account. A party's
   identity state and documents are their own and are never shown to the applicant. A document is a sample code and a reference; a payment and a signature are what the simulated services report:
   no card, bank or signature data exists. */
IF OBJECT_ID(N'app.LeasingParty',N'U') IS NULL CREATE TABLE app.LeasingParty(
 LeasingPartyKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingApplicationKey BIGINT NOT NULL, KindCode NVARCHAR(15) NOT NULL, InviteeEmail NVARCHAR(254) NOT NULL,
 TokenHash VARBINARY(32) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'PENDING', AppUserKey BIGINT NULL, ApplicantTypeCode NVARCHAR(15) NULL,
 IdentityStateCode NVARCHAR(15) NOT NULL DEFAULT N'NOT_STARTED', CreatedAtUtc DATETIME2(3) NOT NULL, AcceptedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingParty_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingParty_Token UNIQUE(TokenHash),
 CONSTRAINT FK_LeasingParty_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT FK_LeasingParty_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingParty_Kind CHECK(KindCode IN(N'CO_APPLICANT',N'GUARANTOR')),
 CONSTRAINT CK_LeasingParty_Status CHECK(StatusCode IN(N'PENDING',N'ACCEPTED',N'REVOKED')),
 CONSTRAINT CK_LeasingParty_Identity CHECK(IdentityStateCode IN(N'NOT_STARTED',N'PENDING',N'VERIFIED',N'NEEDS_REVIEW',N'FAILED')),
 CONSTRAINT CK_LeasingParty_Type CHECK(ApplicantTypeCode IS NULL OR ApplicantTypeCode IN(N'STUDENT',N'INTERNATIONAL',N'WORKING')));
GO
IF OBJECT_ID(N'app.LeasingPartyDocument',N'U') IS NULL CREATE TABLE app.LeasingPartyDocument(
 LeasingPartyDocumentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingPartyKey BIGINT NOT NULL, RequirementCode NVARCHAR(30) NOT NULL, VersionNumber INT NOT NULL,
 SampleCode NVARCHAR(20) NOT NULL, ReferenceCode NVARCHAR(20) NOT NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'SUBMITTED', ReasonCode NVARCHAR(20) NULL, SubmittedAtUtc DATETIME2(3) NOT NULL, ReviewedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingPartyDocument_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingPartyDocument_Version UNIQUE(LeasingPartyKey,RequirementCode,VersionNumber),
 CONSTRAINT FK_LeasingPartyDocument_Party FOREIGN KEY(LeasingPartyKey) REFERENCES app.LeasingParty(LeasingPartyKey),
 CONSTRAINT CK_LeasingPartyDocument_Status CHECK(StatusCode IN(N'SUBMITTED',N'ACCEPTED',N'REPLACE_REQUESTED')),
 CONSTRAINT CK_LeasingPartyDocument_Version CHECK(VersionNumber>=1));
GO
IF OBJECT_ID(N'app.LeasingPayment',N'U') IS NULL CREATE TABLE app.LeasingPayment(
 LeasingPaymentKey BIGINT IDENTITY PRIMARY KEY, LeasingApplicationKey BIGINT NOT NULL, FeeCode NVARCHAR(30) NOT NULL, Amount DECIMAL(10,2) NOT NULL, ReferenceCode NVARCHAR(20) NOT NULL, PaidAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingPayment UNIQUE(LeasingApplicationKey,FeeCode),
 CONSTRAINT FK_LeasingPayment_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT CK_LeasingPayment_Fee CHECK(FeeCode IN(N'APPLICATION_FEE',N'SECURITY_DEPOSIT')),
 CONSTRAINT CK_LeasingPayment_Amount CHECK(Amount>=0));
GO
IF OBJECT_ID(N'app.LeasingSignature',N'U') IS NULL CREATE TABLE app.LeasingSignature(
 LeasingSignatureKey BIGINT IDENTITY PRIMARY KEY, LeasingApplicationKey BIGINT NOT NULL, LeasingPartyKey BIGINT NULL, StatusCode NVARCHAR(10) NOT NULL, ReferenceCode NVARCHAR(20) NOT NULL, ObservedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingSignature_Signer UNIQUE(LeasingApplicationKey,LeasingPartyKey),
 CONSTRAINT FK_LeasingSignature_Application FOREIGN KEY(LeasingApplicationKey) REFERENCES app.LeasingApplication(LeasingApplicationKey),
 CONSTRAINT FK_LeasingSignature_Party FOREIGN KEY(LeasingPartyKey) REFERENCES app.LeasingParty(LeasingPartyKey),
 CONSTRAINT CK_LeasingSignature_Status CHECK(StatusCode IN(N'SIGNED',N'DECLINED')));
GO
IF OBJECT_ID(N'app.LeasingShare',N'U') IS NULL CREATE TABLE app.LeasingShare(
 LeasingShareKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OwnerUserKey BIGINT NOT NULL, SupporterEmail NVARCHAR(254) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, RevokedAtUtc DATETIME2(3) NULL,
 IncludeNotes BIT NOT NULL DEFAULT(0), IncludePlanLinks BIT NOT NULL DEFAULT(0), AllowCallbackLink BIT NOT NULL DEFAULT(0), LeasingTourBookingKey BIGINT NULL, TourNotes NVARCHAR(500) NULL, FamilyConfirmedAtUtc DATETIME2(3) NULL,
 Attendees INT NULL, ArrivalCode NVARCHAR(10) NULL, AccessNeedCode NVARCHAR(12) NULL,
 CONSTRAINT UQ_LeasingShare_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingShare_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingShare_Tour FOREIGN KEY(LeasingTourBookingKey) REFERENCES app.LeasingTourBooking(LeasingTourBookingKey),
 CONSTRAINT CK_LeasingShare_Dates CHECK(ExpiresAtUtc>CreatedAtUtc),
 CONSTRAINT CK_LeasingShare_Attendees CHECK(Attendees IS NULL OR Attendees BETWEEN 1 AND 4));
GO
IF OBJECT_ID(N'app.LeasingShareProperty',N'U') IS NULL CREATE TABLE app.LeasingShareProperty(
 LeasingSharePropertyKey BIGINT IDENTITY PRIMARY KEY, LeasingShareKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT UQ_LeasingShareProperty UNIQUE(LeasingShareKey,PropertyKey),
 CONSTRAINT FK_LeasingShareProperty_Share FOREIGN KEY(LeasingShareKey) REFERENCES app.LeasingShare(LeasingShareKey),
 CONSTRAINT FK_LeasingShareProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingShareAccess',N'U') IS NULL CREATE TABLE app.LeasingShareAccess(
 LeasingShareAccessKey BIGINT IDENTITY PRIMARY KEY, LeasingShareKey BIGINT NOT NULL, AccessedOn DATE NOT NULL,
 CONSTRAINT UQ_LeasingShareAccess UNIQUE(LeasingShareKey,AccessedOn),
 CONSTRAINT FK_LeasingShareAccess_Share FOREIGN KEY(LeasingShareKey) REFERENCES app.LeasingShare(LeasingShareKey));
GO
IF OBJECT_ID(N'app.LeasingCallback',N'U') IS NULL CREATE TABLE app.LeasingCallback(
 LeasingCallbackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RequesterUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, TopicCode NVARCHAR(12) NOT NULL, NoteText NVARCHAR(300) NULL,
 PreferenceCode NVARCHAR(10) NOT NULL, PhoneText NVARCHAR(30) NULL, LeasingShareKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingCallback_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingCallback_User FOREIGN KEY(RequesterUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingCallback_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingCallback_Share FOREIGN KEY(LeasingShareKey) REFERENCES app.LeasingShare(LeasingShareKey),
 CONSTRAINT CK_LeasingCallback_Preference CHECK(PreferenceCode IN(N'EMAIL',N'PHONE')),
 CONSTRAINT CK_LeasingCallback_Phone CHECK(PreferenceCode<>N'PHONE' OR PhoneText IS NOT NULL));
GO
IF OBJECT_ID(N'app.LeasingSupporterPreference',N'U') IS NULL CREATE TABLE app.LeasingSupporterPreference(
 LeasingSupporterPreferenceKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, CategoriesText NVARCHAR(100) NOT NULL, ChannelCode NVARCHAR(10) NOT NULL, ChangedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingSupporterPreference_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingSupporterPreference_Channel CHECK(ChannelCode IN(N'EMAIL',N'IN_APP')));
GO
IF OBJECT_ID(N'app.LeasingMoveInGuide',N'U') IS NULL CREATE TABLE app.LeasingMoveInGuide(
 PropertyKey BIGINT NOT NULL PRIMARY KEY, ArrivalText NVARCHAR(300) NOT NULL, ParkingText NVARCHAR(300) NOT NULL, LoadingText NVARCHAR(300) NOT NULL, ServicesText NVARCHAR(300) NOT NULL, ReviewedOn DATE NOT NULL,
 CONSTRAINT FK_LeasingMoveInGuide_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingParty_Application' AND object_id=OBJECT_ID(N'app.LeasingParty')) CREATE INDEX IX_LeasingParty_Application ON app.LeasingParty(LeasingApplicationKey,StatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingParty_User' AND object_id=OBJECT_ID(N'app.LeasingParty')) CREATE INDEX IX_LeasingParty_User ON app.LeasingParty(AppUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingSignature_Party' AND object_id=OBJECT_ID(N'app.LeasingSignature')) CREATE INDEX IX_LeasingSignature_Party ON app.LeasingSignature(LeasingPartyKey);
GO

/* Campus Leasing consultant desk (LSG13, docs/campus-leasing-personas-plan.md). A lead is (property, email) over the public records; nothing is copied. These hold only what the team adds: owner and one
   next step, a history line for each change, contacts recorded (never sent; a request id stops a repeat), decisions on possible matches, and what was done with a hand-off. */
IF OBJECT_ID(N'app.LeasingLeadWork',N'U') IS NULL CREATE TABLE app.LeasingLeadWork(
 LeasingLeadWorkKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, OwnerUserKey BIGINT NULL, NextCode NVARCHAR(30) NULL, NextDueOn DATE NULL, Version INT NOT NULL DEFAULT 0, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingLeadWork UNIQUE(PropertyKey,Email),
 CONSTRAINT FK_LeasingLeadWork_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingLeadWork_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingLeadWork_Next CHECK(NextCode IS NULL OR NextCode IN(N'TOUR_FOLLOWUP',N'PRICING_QUESTION',N'GUARANTOR_INVITE',N'APPLICATION_REMINDER',N'CALL_BACK')),
 CONSTRAINT CK_LeasingLeadWork_Due CHECK((NextCode IS NULL AND NextDueOn IS NULL) OR (NextCode IS NOT NULL AND NextDueOn IS NOT NULL)));
GO
IF OBJECT_ID(N'app.LeasingLeadHistory',N'U') IS NULL CREATE TABLE app.LeasingLeadHistory(
 LeasingLeadHistoryKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, KindCode NVARCHAR(15) NOT NULL, DetailText NVARCHAR(200) NOT NULL, ActorUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL, DueOn DATE NULL, DoneOn DATE NULL,
 CONSTRAINT FK_LeasingLeadHistory_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingLeadHistory_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingLeadHistory_Kind CHECK(KindCode IN(N'OWNER',N'NEXT',N'DONE',N'TOUR_BOOKED',N'TOUR_CHANGED')));
GO
IF OBJECT_ID(N'app.LeasingInteraction',N'U') IS NULL CREATE TABLE app.LeasingInteraction(
 LeasingInteractionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, ActorUserKey BIGINT NOT NULL, RequestPublicId UNIQUEIDENTIFIER NOT NULL,
 ChannelCode NVARCHAR(10) NOT NULL, DirectionCode NVARCHAR(3) NOT NULL, CategoryCode NVARCHAR(30) NOT NULL, NoteText NVARCHAR(300) NULL, DeliveryCode NVARCHAR(20) NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingInteraction_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingInteraction_Request UNIQUE(ActorUserKey,RequestPublicId),
 CONSTRAINT FK_LeasingInteraction_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingInteraction_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingInteraction_Channel CHECK(ChannelCode IN(N'CALL',N'EMAIL',N'SMS',N'APP')),
 CONSTRAINT CK_LeasingInteraction_Direction CHECK(DirectionCode IN(N'IN',N'OUT')),
 CONSTRAINT CK_LeasingInteraction_Delivery CHECK((DirectionCode=N'OUT' AND DeliveryCode=N'RECORDED_NOT_SENT') OR (DirectionCode=N'IN' AND DeliveryCode=N'RECEIVED')));
GO
IF OBJECT_ID(N'app.LeasingMatchReview',N'U') IS NULL CREATE TABLE app.LeasingMatchReview(
 LeasingMatchReviewKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, EmailA NVARCHAR(254) NOT NULL, EmailB NVARCHAR(254) NOT NULL, DecisionCode NVARCHAR(10) NOT NULL, ActorUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingMatchReview UNIQUE(PropertyKey,EmailA,EmailB),
 CONSTRAINT FK_LeasingMatchReview_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingMatchReview_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingMatchReview_Decision CHECK(DecisionCode IN(N'SAME',N'DIFFERENT')));
GO
IF OBJECT_ID(N'app.LeasingEscalationNote',N'U') IS NULL CREATE TABLE app.LeasingEscalationNote(
 LeasingEscalationNoteKey BIGINT IDENTITY PRIMARY KEY, SourcePublicId UNIQUEIDENTIFIER NOT NULL, PropertyKey BIGINT NOT NULL, ReplyText NVARCHAR(300) NULL, KnowledgeGap BIT NOT NULL DEFAULT(0), ActorUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingEscalationNote_Source UNIQUE(SourcePublicId),
 CONSTRAINT FK_LeasingEscalationNote_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingEscalationNote_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLeadHistory_Lead' AND object_id=OBJECT_ID(N'app.LeasingLeadHistory')) CREATE INDEX IX_LeasingLeadHistory_Lead ON app.LeasingLeadHistory(PropertyKey,Email,AtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingInteraction_Lead' AND object_id=OBJECT_ID(N'app.LeasingInteraction')) CREATE INDEX IX_LeasingInteraction_Lead ON app.LeasingInteraction(PropertyKey,Email,AtUtc);
GO
/* LSG14: the tour coordinator's day over the LSG4 bookings. A tour site and its route are property-owned words with a version. The self-guided credential and its events stand in for an access provider:
   only four digits are kept and nothing opens. Messages are recorded, never sent. A walk-in is an ordinary booking marked on its visit row. */
IF OBJECT_ID(N'app.LeasingTourSite',N'U') IS NULL CREATE TABLE app.LeasingTourSite(
 LeasingTourSiteKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MeetingPointText NVARCHAR(160) NOT NULL, AccessText NVARCHAR(300) NOT NULL, EmergencyText NVARCHAR(300) NOT NULL, RouteVersion INT NOT NULL, ReviewedOn DATE NOT NULL, SelfGuided BIT NOT NULL DEFAULT 0,
 CONSTRAINT UQ_LeasingTourSite UNIQUE(PropertyKey), CONSTRAINT FK_LeasingTourSite_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingTourStop',N'U') IS NULL CREATE TABLE app.LeasingTourStop(
 LeasingTourStopKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(6) NOT NULL, SortNumber INT NOT NULL, StopName NVARCHAR(100) NOT NULL, PointsText NVARCHAR(400) NOT NULL, NeedsLiveCheck BIT NOT NULL DEFAULT 0, ClosedText NVARCHAR(200) NULL, AlternativeText NVARCHAR(200) NULL,
 CONSTRAINT UQ_LeasingTourStop UNIQUE(PropertyKey,KindCode,SortNumber), CONSTRAINT FK_LeasingTourStop_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT CK_LeasingTourStop_Kind CHECK(KindCode IN(N'STOP',N'TOPIC')));
GO
IF OBJECT_ID(N'app.LeasingTourUnit',N'U') IS NULL CREATE TABLE app.LeasingTourUnit(
 LeasingTourUnitKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, UnitLabel NVARCHAR(60) NOT NULL, CONSTRAINT UQ_LeasingTourUnit UNIQUE(PropertyKey,UnitLabel), CONSTRAINT FK_LeasingTourUnit_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF OBJECT_ID(N'app.LeasingTourVisit',N'U') IS NULL CREATE TABLE app.LeasingTourVisit(
 LeasingTourVisitKey BIGINT IDENTITY PRIMARY KEY, LeasingTourBookingKey BIGINT NOT NULL, WalkIn BIT NOT NULL DEFAULT 0, ArrivedAtUtc DATETIME2(3) NULL, ArrivedParty TINYINT NULL, MatchCode NVARCHAR(10) NULL,
 ShownText NVARCHAR(300) NULL, QuestionsText NVARCHAR(300) NULL, InterestCode NVARCHAR(10) NULL, ReasonCode NVARCHAR(16) NULL, FollowUpRequested BIT NOT NULL DEFAULT 0, ImpressionText NVARCHAR(300) NULL, OutcomeByUserKey BIGINT NULL, OutcomeAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingTourVisit UNIQUE(LeasingTourBookingKey), CONSTRAINT FK_LeasingTourVisit_Booking FOREIGN KEY(LeasingTourBookingKey) REFERENCES app.LeasingTourBooking(LeasingTourBookingKey), CONSTRAINT FK_LeasingTourVisit_By FOREIGN KEY(OutcomeByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingTourVisit_Match CHECK(MatchCode IS NULL OR MatchCode IN(N'CODE',N'CONTACT',N'WALK_IN')),
 CONSTRAINT CK_LeasingTourVisit_Interest CHECK(InterestCode IS NULL OR InterestCode IN(N'HIGH',N'SOME',N'UNSURE',N'NOT_NOW')));
GO
IF OBJECT_ID(N'app.LeasingTourCredential',N'U') IS NULL CREATE TABLE app.LeasingTourCredential(
 LeasingTourCredentialKey BIGINT IDENTITY PRIMARY KEY, LeasingTourBookingKey BIGINT NOT NULL, LastFour CHAR(4) NOT NULL, IssuedAtUtc DATETIME2(3) NOT NULL, IssuedByUserKey BIGINT NULL, RevokedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_LeasingTourCredential_Booking FOREIGN KEY(LeasingTourBookingKey) REFERENCES app.LeasingTourBooking(LeasingTourBookingKey), CONSTRAINT FK_LeasingTourCredential_By FOREIGN KEY(IssuedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_LeasingTourCredential_Live' AND object_id=OBJECT_ID(N'app.LeasingTourCredential')) CREATE UNIQUE INDEX UX_LeasingTourCredential_Live ON app.LeasingTourCredential(LeasingTourBookingKey) WHERE RevokedAtUtc IS NULL;
GO
IF OBJECT_ID(N'app.LeasingTourAccessEvent',N'U') IS NULL CREATE TABLE app.LeasingTourAccessEvent(
 LeasingTourAccessEventKey BIGINT IDENTITY PRIMARY KEY, LeasingTourCredentialKey BIGINT NOT NULL, KindCode NVARCHAR(8) NOT NULL, ResourceText NVARCHAR(80) NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingTourAccessEvent_Credential FOREIGN KEY(LeasingTourCredentialKey) REFERENCES app.LeasingTourCredential(LeasingTourCredentialKey),
 CONSTRAINT CK_LeasingTourAccessEvent_Kind CHECK(KindCode IN(N'ISSUED',N'USED',N'DENIED',N'REVOKED')));
GO
IF OBJECT_ID(N'app.LeasingTourReadiness',N'U') IS NULL CREATE TABLE app.LeasingTourReadiness(
 LeasingTourReadinessKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CheckDate DATE NOT NULL, FailedItems NVARCHAR(100) NOT NULL, SubstituteUnit NVARCHAR(60) NULL, NoteText NVARCHAR(300) NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingTourReadiness UNIQUE(PropertyKey,CheckDate), CONSTRAINT FK_LeasingTourReadiness_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT FK_LeasingTourReadiness_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.LeasingTourException',N'U') IS NULL CREATE TABLE app.LeasingTourException(
 LeasingTourExceptionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingTourBookingKey BIGINT NOT NULL, ReasonCode NVARCHAR(16) NOT NULL, NoteText NVARCHAR(300) NULL, OwnerUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ResolutionText NVARCHAR(300) NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingTourException_PublicId UNIQUE(PublicId), CONSTRAINT FK_LeasingTourException_Booking FOREIGN KEY(LeasingTourBookingKey) REFERENCES app.LeasingTourBooking(LeasingTourBookingKey), CONSTRAINT FK_LeasingTourException_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingTourException_Reason CHECK(ReasonCode IN(N'LATE_HOST',N'LOCKED_SPACE',N'VISITOR_CONCERN',N'PROPERTY_ISSUE',N'ACCESS_DENIED')));
GO
IF OBJECT_ID(N'app.LeasingTourMessage',N'U') IS NULL CREATE TABLE app.LeasingTourMessage(
 LeasingTourMessageKey BIGINT IDENTITY PRIMARY KEY, LeasingTourBookingKey BIGINT NOT NULL, KindCode NVARCHAR(20) NOT NULL, ChannelCode NVARCHAR(10) NOT NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingTourMessage_Booking FOREIGN KEY(LeasingTourBookingKey) REFERENCES app.LeasingTourBooking(LeasingTourBookingKey), CONSTRAINT FK_LeasingTourMessage_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingTourMessage_Kind CHECK(KindCode IN(N'REMINDER',N'MEETING_POINT',N'ROUTE_CHANGE',N'CANCELLED',N'RESCHEDULE_OFFER')),
 CONSTRAINT CK_LeasingTourMessage_Channel CHECK(ChannelCode IN(N'EMAIL',N'PHONE')));
GO
IF OBJECT_ID(N'app.LeasingTourCloseout',N'U') IS NULL CREATE TABLE app.LeasingTourCloseout(
 LeasingTourCloseoutKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CloseDate DATE NOT NULL, NoteText NVARCHAR(300) NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingTourCloseout UNIQUE(PropertyKey,CloseDate), CONSTRAINT FK_LeasingTourCloseout_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT FK_LeasingTourCloseout_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO

/* LSG15: the leasing manager's records. The approved offer policy (fictional; a concession programme is only flagged against it, never changed), an overlay on Mycroft findings (the finding is
   never changed; the latest row wins), recovery plans with milestones and check-ins (Campus Leasing's own record, not an Insights action) and frozen weekly briefs. */
IF OBJECT_ID(N'app.LeasingOfferPolicy',N'U') IS NULL CREATE TABLE app.LeasingOfferPolicy(
 LeasingOfferPolicyKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MaxAmountPerBed DECIMAL(19,4) NOT NULL, MaxBedCap INT NOT NULL, EffectiveDate DATE NOT NULL, ApprovedByText NVARCHAR(80) NOT NULL,
 CONSTRAINT UQ_LeasingOfferPolicy UNIQUE(PropertyKey,EffectiveDate), CONSTRAINT FK_LeasingOfferPolicy_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeasingOfferPolicy_Limits CHECK(MaxAmountPerBed>=0 AND MaxBedCap>=0));
GO
IF OBJECT_ID(N'app.LeasingFindingReview',N'U') IS NULL CREATE TABLE app.LeasingFindingReview(
 LeasingFindingReviewKey BIGINT IDENTITY PRIMARY KEY, FindingKey BIGINT NOT NULL, StateCode NVARCHAR(15) NOT NULL, OwnerUserKey BIGINT NULL, ReasonCode NVARCHAR(30) NULL, DeferUntil DATE NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingFindingReview_Finding FOREIGN KEY(FindingKey) REFERENCES mycroft.Finding(FindingKey),
 CONSTRAINT FK_LeasingFindingReview_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_LeasingFindingReview_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingFindingReview_State CHECK(StateCode IN(N'ACKNOWLEDGED',N'ASSIGNED',N'DEFERRED')),
 CONSTRAINT CK_LeasingFindingReview_Parts CHECK((StateCode<>N'ASSIGNED' OR OwnerUserKey IS NOT NULL) AND (StateCode<>N'DEFERRED' OR (ReasonCode IS NOT NULL AND DeferUntil IS NOT NULL))));
GO
IF OBJECT_ID(N'app.LeasingRecoveryPlan',N'U') IS NULL CREATE TABLE app.LeasingRecoveryPlan(
 LeasingRecoveryPlanKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, MeasureCode NVARCHAR(30) NOT NULL, BaselineValue DECIMAL(19,4) NULL, BaselineDate DATE NOT NULL,
 TargetValue DECIMAL(19,4) NOT NULL, OwnerUserKey BIGINT NOT NULL, ReviewOn DATE NOT NULL, TacticCodes NVARCHAR(200) NOT NULL, StatusCode NVARCHAR(12) NOT NULL DEFAULT N'OPEN', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingRecoveryPlan_PublicId UNIQUE(PublicId), CONSTRAINT FK_LeasingRecoveryPlan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LeasingRecoveryPlan_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_LeasingRecoveryPlan_By FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingRecoveryPlan_Status CHECK(StatusCode IN(N'OPEN',N'COMPLETED',N'CANCELLED')));
GO
IF OBJECT_ID(N'app.LeasingRecoveryMilestone',N'U') IS NULL CREATE TABLE app.LeasingRecoveryMilestone(
 LeasingRecoveryMilestoneKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingRecoveryPlanKey BIGINT NOT NULL, TitleText NVARCHAR(120) NOT NULL, DueDate DATE NOT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingRecoveryMilestone_PublicId UNIQUE(PublicId), CONSTRAINT FK_LeasingRecoveryMilestone_Plan FOREIGN KEY(LeasingRecoveryPlanKey) REFERENCES app.LeasingRecoveryPlan(LeasingRecoveryPlanKey));
GO
IF OBJECT_ID(N'app.LeasingRecoveryCheck',N'U') IS NULL CREATE TABLE app.LeasingRecoveryCheck(
 LeasingRecoveryCheckKey BIGINT IDENTITY PRIMARY KEY, LeasingRecoveryPlanKey BIGINT NOT NULL, CheckedOn DATE NOT NULL, MeasureValue DECIMAL(19,4) NULL, NoteText NVARCHAR(300) NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingRecoveryCheck_Plan FOREIGN KEY(LeasingRecoveryPlanKey) REFERENCES app.LeasingRecoveryPlan(LeasingRecoveryPlanKey), CONSTRAINT FK_LeasingRecoveryCheck_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.LeasingBrief',N'U') IS NULL CREATE TABLE app.LeasingBrief(
 LeasingBriefKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), WeekStart DATE NOT NULL, ContentJson NVARCHAR(MAX) NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT',
 CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingBrief_PublicId UNIQUE(PublicId), CONSTRAINT FK_LeasingBrief_By FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingBrief_Status CHECK(StatusCode IN(N'DRAFT',N'APPROVED')), CONSTRAINT CK_LeasingBrief_Json CHECK(ISJSON(ContentJson)=1));
GO

/* LSG16: the marketing manager's records. Versions of a listing's words (publishing one writes app.LeasingListing), a campaign registry with simulated spend, the campaign code a public lead carried,
   landing pages and one-title experiments, simulated review and survey themes with a person's reply, simulated promotional sends (nothing is sent) and frozen marketing packs. A second person approves. */
IF OBJECT_ID(N'app.LeasingContentVersion',N'U') IS NULL CREATE TABLE app.LeasingContentVersion(
 LeasingContentVersionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, VersionNo INT NOT NULL, Headline NVARCHAR(120) NOT NULL, Summary NVARCHAR(600) NOT NULL,
 WalkNote NVARCHAR(200) NULL, VerifiedOn DATE NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT', OwnerUserKey BIGINT NOT NULL, ReviewerUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingContentVersion_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingContentVersion_No UNIQUE(PropertyKey,VersionNo),
 CONSTRAINT FK_LeasingContentVersion_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT FK_LeasingContentVersion_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_LeasingContentVersion_Reviewer FOREIGN KEY(ReviewerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingContentVersion_Status CHECK(StatusCode IN(N'DRAFT',N'IN_REVIEW',N'PUBLISHED',N'SUPERSEDED',N'RETIRED')),
 CONSTRAINT CK_LeasingContentVersion_Second CHECK(ReviewerUserKey IS NULL OR ReviewerUserKey<>OwnerUserKey));
GO
IF OBJECT_ID(N'app.LeasingCampaign',N'U') IS NULL CREATE TABLE app.LeasingCampaign(
 LeasingCampaignKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CampaignCode NVARCHAR(40) NOT NULL, CampaignName NVARCHAR(100) NOT NULL, PropertyKey BIGINT NOT NULL, ChannelCode NVARCHAR(12) NOT NULL,
 TermCode NVARCHAR(20) NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL, PlannedBudget DECIMAL(19,4) NOT NULL, CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingCampaign_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingCampaign_Code UNIQUE(CampaignCode),
 CONSTRAINT FK_LeasingCampaign_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT FK_LeasingCampaign_By FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingCampaign_Channel CHECK(ChannelCode IN(N'PAID',N'ORGANIC',N'REFERRAL',N'UNIVERSITY',N'EMAIL')),
 CONSTRAINT CK_LeasingCampaign_Dates CHECK(EndDate>=StartDate), CONSTRAINT CK_LeasingCampaign_Budget CHECK(PlannedBudget>=0));
GO
IF OBJECT_ID(N'app.LeasingCampaignSpend',N'U') IS NULL CREATE TABLE app.LeasingCampaignSpend(
 LeasingCampaignSpendKey BIGINT IDENTITY PRIMARY KEY, LeasingCampaignKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, SpendAmount DECIMAL(19,4) NOT NULL, PlatformLeads INT NOT NULL,
 CONSTRAINT UQ_LeasingCampaignSpend UNIQUE(LeasingCampaignKey,MonthStartDate),
 CONSTRAINT FK_LeasingCampaignSpend_Campaign FOREIGN KEY(LeasingCampaignKey) REFERENCES app.LeasingCampaign(LeasingCampaignKey), CONSTRAINT CK_LeasingCampaignSpend_Values CHECK(SpendAmount>=0 AND PlatformLeads>=0));
GO
IF OBJECT_ID(N'app.LeasingCampaignAlias',N'U') IS NULL CREATE TABLE app.LeasingCampaignAlias(
 LeasingCampaignAliasKey BIGINT IDENTITY PRIMARY KEY, RawCode NVARCHAR(40) NOT NULL, LeasingCampaignKey BIGINT NOT NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingCampaignAlias UNIQUE(RawCode),
 CONSTRAINT FK_LeasingCampaignAlias_Campaign FOREIGN KEY(LeasingCampaignKey) REFERENCES app.LeasingCampaign(LeasingCampaignKey), CONSTRAINT FK_LeasingCampaignAlias_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF OBJECT_ID(N'app.LeasingLeadAttribution',N'U') IS NULL CREATE TABLE app.LeasingLeadAttribution(
 LeasingLeadKey BIGINT NOT NULL PRIMARY KEY, CampaignCodeText NVARCHAR(40) NOT NULL, VariantCode NVARCHAR(1) NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingLeadAttribution_Lead FOREIGN KEY(LeasingLeadKey) REFERENCES app.LeasingLead(LeasingLeadKey), CONSTRAINT CK_LeasingLeadAttribution_Variant CHECK(VariantCode IS NULL OR VariantCode IN(N'A',N'B')));
GO
IF OBJECT_ID(N'app.LeasingLandingPage',N'U') IS NULL CREATE TABLE app.LeasingLandingPage(
 LeasingLandingPageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingCampaignKey BIGINT NOT NULL, VersionNo INT NOT NULL, HeroTitle NVARCHAR(100) NOT NULL, BlockCodes NVARCHAR(100) NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT', OwnerUserKey BIGINT NOT NULL, ReviewerUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DecidedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingLandingPage_PublicId UNIQUE(PublicId), CONSTRAINT UQ_LeasingLandingPage_No UNIQUE(LeasingCampaignKey,VersionNo),
 CONSTRAINT FK_LeasingLandingPage_Campaign FOREIGN KEY(LeasingCampaignKey) REFERENCES app.LeasingCampaign(LeasingCampaignKey), CONSTRAINT FK_LeasingLandingPage_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_LeasingLandingPage_Reviewer FOREIGN KEY(ReviewerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingLandingPage_Status CHECK(StatusCode IN(N'DRAFT',N'IN_REVIEW',N'PUBLISHED',N'SUPERSEDED',N'RETIRED')),
 CONSTRAINT CK_LeasingLandingPage_Second CHECK(ReviewerUserKey IS NULL OR ReviewerUserKey<>OwnerUserKey));
GO
IF OBJECT_ID(N'app.LeasingExperiment',N'U') IS NULL CREATE TABLE app.LeasingExperiment(
 LeasingExperimentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LeasingCampaignKey BIGINT NOT NULL, Hypothesis NVARCHAR(200) NOT NULL, VariantTitle NVARCHAR(100) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL,
 MinimumViews INT NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT', ViewsA INT NOT NULL DEFAULT 0, ViewsB INT NOT NULL DEFAULT 0, OwnerUserKey BIGINT NOT NULL, ReviewerUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_LeasingExperiment_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingExperiment_Campaign FOREIGN KEY(LeasingCampaignKey) REFERENCES app.LeasingCampaign(LeasingCampaignKey), CONSTRAINT FK_LeasingExperiment_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_LeasingExperiment_Reviewer FOREIGN KEY(ReviewerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingExperiment_Status CHECK(StatusCode IN(N'DRAFT',N'RUNNING',N'ENDED')), CONSTRAINT CK_LeasingExperiment_Dates CHECK(EndDate>=StartDate),
 CONSTRAINT CK_LeasingExperiment_Second CHECK(ReviewerUserKey IS NULL OR ReviewerUserKey<>OwnerUserKey));
GO
IF OBJECT_ID(N'app.LeasingFeedback',N'U') IS NULL CREATE TABLE app.LeasingFeedback(
 LeasingFeedbackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, SourceCode NVARCHAR(10) NOT NULL, ReceivedOn DATE NOT NULL, Rating TINYINT NOT NULL, ThemeCode NVARCHAR(12) NOT NULL,
 CommentText NVARCHAR(300) NOT NULL, ReplyText NVARCHAR(500) NULL, ReplyByUserKey BIGINT NULL, ReplyAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingFeedback_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingFeedback_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), CONSTRAINT FK_LeasingFeedback_ReplyBy FOREIGN KEY(ReplyByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingFeedback_Source CHECK(SourceCode IN(N'REVIEW',N'SURVEY')), CONSTRAINT CK_LeasingFeedback_Rating CHECK(Rating BETWEEN 1 AND 5),
 CONSTRAINT CK_LeasingFeedback_Theme CHECK(ThemeCode IN(N'TOURS',N'RESPONSE',N'LISTING',N'PRICE',N'APPLICATION',N'PROPERTY')));
GO
IF OBJECT_ID(N'app.LeasingPromoSend',N'U') IS NULL CREATE TABLE app.LeasingPromoSend(
 LeasingPromoSendKey BIGINT IDENTITY PRIMARY KEY, LeasingCampaignKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_LeasingPromoSend_Campaign FOREIGN KEY(LeasingCampaignKey) REFERENCES app.LeasingCampaign(LeasingCampaignKey));
GO
IF OBJECT_ID(N'app.LeasingMarketingPack',N'U') IS NULL CREATE TABLE app.LeasingMarketingPack(
 LeasingMarketingPackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PeriodStart DATE NOT NULL, PeriodEnd DATE NOT NULL, VersionNo INT NOT NULL, PropertyKeys NVARCHAR(400) NOT NULL, ContentJson NVARCHAR(MAX) NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_LeasingMarketingPack_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_LeasingMarketingPack_By FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey), CONSTRAINT FK_LeasingMarketingPack_ApprovedBy FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_LeasingMarketingPack_Status CHECK(StatusCode IN(N'DRAFT',N'SUBMITTED',N'APPROVED')), CONSTRAINT CK_LeasingMarketingPack_Json CHECK(ISJSON(ContentJson)=1),
 CONSTRAINT CK_LeasingMarketingPack_Second CHECK(ApprovedByUserKey IS NULL OR ApprovedByUserKey<>CreatedByUserKey));
GO

/* Campus Connect agreements and entitlements (CON1, docs/campus-ecosystem-plan.md section 9). An agreement the partner organization may see through Campus Connect: it points at a
   partnership agreement already in the warehouse (which is never changed) and adds what Connect needs: a hand-set status, the aggregation level the agreement names, an optional
   end of access, the next access review date and which data products and actions it permits. Projects are attached the same way. Nothing here widens Insights access: the
   Insights Partnerships screens keep reading app.fnAllowedAgreement. */
IF OBJECT_ID(N'app.ConnectAgreement',N'U') IS NULL CREATE TABLE app.ConnectAgreement(
 ConnectAgreementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), OrganizationKey BIGINT NOT NULL, PartnershipAgreementKey BIGINT NOT NULL,
 StatusCode NVARCHAR(12) NOT NULL DEFAULT N'ACTIVE', AggregationLevelCode NVARCHAR(12) NOT NULL DEFAULT N'PROPERTY', EntitlementEndDate DATE NULL, NextReviewDate DATE NOT NULL,
 LastReviewedAtUtc DATETIME2(3) NULL, LastReviewedByUserKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ConnectAgreement_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ConnectAgreement UNIQUE(OrganizationKey,PartnershipAgreementKey),
 CONSTRAINT FK_ConnectAgreement_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_ConnectAgreement_Agreement FOREIGN KEY(PartnershipAgreementKey) REFERENCES dw.FactPartnershipAgreement(PartnershipAgreementKey),
 CONSTRAINT FK_ConnectAgreement_ReviewedBy FOREIGN KEY(LastReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectAgreement_Status CHECK(StatusCode IN(N'ACTIVE',N'SUSPENDED')),
 CONSTRAINT CK_ConnectAgreement_Level CHECK(AggregationLevelCode IN(N'PROPERTY',N'AGREEMENT')));
GO
IF OBJECT_ID(N'app.ConnectEntitlement',N'U') IS NULL CREATE TABLE app.ConnectEntitlement(
 ConnectEntitlementKey BIGINT IDENTITY PRIMARY KEY, ConnectAgreementKey BIGINT NOT NULL, DataProductCode NVARCHAR(30) NOT NULL, ActionCode NVARCHAR(20) NOT NULL,
 CONSTRAINT UQ_ConnectEntitlement UNIQUE(ConnectAgreementKey,DataProductCode,ActionCode),
 CONSTRAINT FK_ConnectEntitlement_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT CK_ConnectEntitlement_Product CHECK(DataProductCode IN(N'PROPERTY_SUMMARY',N'SCORECARD',N'REPORT_PACKAGE',N'OBLIGATIONS',N'MILESTONES',N'EVIDENCE_ROOM',N'RESOURCE_LINKS',N'EMERGENCY_RELAY')),
 CONSTRAINT CK_ConnectEntitlement_Action CHECK(ActionCode IN(N'VIEW',N'COMMENT',N'SUBMIT_EVIDENCE')));
GO
IF OBJECT_ID(N'app.ConnectAgreementProject',N'U') IS NULL CREATE TABLE app.ConnectAgreementProject(
 ConnectAgreementProjectKey BIGINT IDENTITY PRIMARY KEY, ConnectAgreementKey BIGINT NOT NULL, ProjectKey BIGINT NOT NULL,
 CONSTRAINT UQ_ConnectAgreementProject UNIQUE(ConnectAgreementKey,ProjectKey),
 CONSTRAINT FK_ConnectAgreementProject_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectAgreementProject_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
GO

/* Campus Connect reporting packages (CON3). A package is a frozen copy of the agreed scorecard made by Campus staff for one agreement. It follows the report approval statuses
   (DRAFT, PENDING_APPROVAL, APPROVED, REJECTED) and a partner sees an APPROVED one only. Measures are stored already through small-number suppression, so a value that was
   hidden when the package was made stays hidden (HiddenReasonCode SUPPRESSED or NO_DATA, value null). The decision note is for staff and is never shown to a partner. */
IF OBJECT_ID(N'app.ConnectPackage',N'U') IS NULL CREATE TABLE app.ConnectPackage(
 ConnectPackageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectAgreementKey BIGINT NOT NULL, Title NVARCHAR(120) NOT NULL,
 AsOfDate DATE NOT NULL, SnapshotDate DATE NULL, StatusCode NVARCHAR(20) NOT NULL DEFAULT N'DRAFT', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 SubmittedAtUtc DATETIME2(3) NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, DecisionNote NVARCHAR(200) NULL,
 CONSTRAINT UQ_ConnectPackage_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectPackage_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectPackage_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ConnectPackage_DecidedBy FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectPackage_Status CHECK(StatusCode IN(N'DRAFT',N'PENDING_APPROVAL',N'APPROVED',N'REJECTED')));
GO
IF OBJECT_ID(N'app.ConnectPackageMeasure',N'U') IS NULL CREATE TABLE app.ConnectPackageMeasure(
 ConnectPackageMeasureKey BIGINT IDENTITY PRIMARY KEY, ConnectPackageKey BIGINT NOT NULL, MeasureCode NVARCHAR(30) NOT NULL, ValueNumber DECIMAL(18,4) NULL, HiddenReasonCode NVARCHAR(12) NULL,
 CONSTRAINT UQ_ConnectPackageMeasure UNIQUE(ConnectPackageKey,MeasureCode),
 CONSTRAINT FK_ConnectPackageMeasure_Package FOREIGN KEY(ConnectPackageKey) REFERENCES app.ConnectPackage(ConnectPackageKey),
 CONSTRAINT CK_ConnectPackageMeasure_Hidden CHECK((ValueNumber IS NULL AND HiddenReasonCode IN(N'SUPPRESSED',N'NO_DATA')) OR (ValueNumber IS NOT NULL AND HiddenReasonCode IS NULL)));
GO
/* Campus Connect obligations and milestones (CON4). The warehouse obligations (dw.FactPartnershipObligation) are never changed. A partner submits evidence as a title and a reference
   code (never a link or a file); Campus staff accept it or send it back with a fixed reason. A record is minutes, a decision or a remediation step shared with the partner, owned on the
   Campus side or the partner's side. Neither table holds a resident or a contact. */
IF OBJECT_ID(N'app.ConnectEvidence',N'U') IS NULL CREATE TABLE app.ConnectEvidence(
 ConnectEvidenceKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectAgreementKey BIGINT NOT NULL, ObligationCode NVARCHAR(50) NOT NULL,
 Title NVARCHAR(120) NOT NULL, ReferenceCode NVARCHAR(40) NOT NULL, StatusCode NVARCHAR(12) NOT NULL DEFAULT N'SUBMITTED', ReturnReasonCode NVARCHAR(20) NULL,
 SubmittedByUserKey BIGINT NOT NULL, SubmittedAtUtc DATETIME2(3) NOT NULL, ReviewedByUserKey BIGINT NULL, ReviewedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ConnectEvidence_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectEvidence_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectEvidence_SubmittedBy FOREIGN KEY(SubmittedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ConnectEvidence_ReviewedBy FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectEvidence_Status CHECK(StatusCode IN(N'SUBMITTED',N'ACCEPTED',N'RETURNED')),
 CONSTRAINT CK_ConnectEvidence_Reason CHECK((StatusCode=N'RETURNED' AND ReturnReasonCode IN(N'NOT_READABLE',N'WRONG_ITEM',N'INCOMPLETE',N'OUT_OF_DATE')) OR (StatusCode<>N'RETURNED' AND ReturnReasonCode IS NULL)));
GO
IF OBJECT_ID(N'app.ConnectRecord',N'U') IS NULL CREATE TABLE app.ConnectRecord(
 ConnectRecordKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectAgreementKey BIGINT NOT NULL, KindCode NVARCHAR(16) NOT NULL,
 ObligationCode NVARCHAR(50) NULL, Title NVARCHAR(120) NOT NULL, OwnerSideCode NVARCHAR(8) NOT NULL, DueDate DATE NULL, NoteText NVARCHAR(200) NULL,
 StatusCode NVARCHAR(8) NOT NULL DEFAULT N'OPEN', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ConnectRecord_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectRecord_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectRecord_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectRecord_Kind CHECK(KindCode IN(N'MINUTES',N'DECISION',N'REMEDIATION')),
 CONSTRAINT CK_ConnectRecord_Owner CHECK(OwnerSideCode IN(N'CAMPUS',N'PARTNER')),
 CONSTRAINT CK_ConnectRecord_Status CHECK(StatusCode IN(N'OPEN',N'DONE')));
GO
/* Campus Connect resource and calendar links and relayed emergency notices (CON5). A link is an https address added by Campus staff for one agreement; it reaches residents and family only
   once a second person approves it. A relayed emergency notice keeps the source's own category, source system, wording, issue time and end time; Campus Insights only carries it
   and records when it was relayed. Neither table holds a resident or a contact. */
IF OBJECT_ID(N'app.ConnectLink',N'U') IS NULL CREATE TABLE app.ConnectLink(
 ConnectLinkKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectAgreementKey BIGINT NOT NULL, KindCode NVARCHAR(10) NOT NULL,
 Title NVARCHAR(80) NOT NULL, LinkUrl NVARCHAR(300) NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'DRAFT', CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL, WithdrawnAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ConnectLink_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectLink_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectLink_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ConnectLink_ApprovedBy FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectLink_Kind CHECK(KindCode IN(N'RESOURCE',N'CALENDAR')),
 CONSTRAINT CK_ConnectLink_Status CHECK(StatusCode IN(N'DRAFT',N'APPROVED',N'WITHDRAWN')),
 CONSTRAINT CK_ConnectLink_Https CHECK(LinkUrl LIKE N'https://%'),
 CONSTRAINT CK_ConnectLink_SecondPerson CHECK(ApprovedByUserKey IS NULL OR ApprovedByUserKey<>CreatedByUserKey),
 CONSTRAINT CK_ConnectLink_Approved CHECK(StatusCode<>N'APPROVED' OR (ApprovedByUserKey IS NOT NULL AND ApprovedAtUtc IS NOT NULL)));
GO
IF OBJECT_ID(N'app.ConnectEmergencyNotice',N'U') IS NULL CREATE TABLE app.ConnectEmergencyNotice(
 ConnectEmergencyNoticeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectAgreementKey BIGINT NOT NULL, CategoryCode NVARCHAR(10) NOT NULL,
 SourceCode NVARCHAR(20) NOT NULL, NoteText NVARCHAR(200) NOT NULL, IssuedAtUtc DATETIME2(3) NOT NULL, RelayedAtUtc DATETIME2(3) NOT NULL, EndsAtUtc DATETIME2(3) NULL,
 StatusCode NVARCHAR(8) NOT NULL DEFAULT N'ACTIVE', RelayedByUserKey BIGINT NOT NULL, ClearedAtUtc DATETIME2(3) NULL, ClearedByUserKey BIGINT NULL,
 CONSTRAINT UQ_ConnectEmergencyNotice_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectEmergencyNotice_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectEmergencyNotice_RelayedBy FOREIGN KEY(RelayedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ConnectEmergencyNotice_ClearedBy FOREIGN KEY(ClearedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectEmergencyNotice_Category CHECK(CategoryCode IN(N'CLOSURE',N'WEATHER',N'SAFETY',N'OUTAGE')),
 CONSTRAINT CK_ConnectEmergencyNotice_Source CHECK(SourceCode IN(N'UNIVERSITY_ALERT',N'CITY_ALERT',N'PROPERTY_OPS')),
 CONSTRAINT CK_ConnectEmergencyNotice_Status CHECK(StatusCode IN(N'ACTIVE',N'CLEARED')),
 CONSTRAINT CK_ConnectEmergencyNotice_Ends CHECK(EndsAtUtc IS NULL OR EndsAtUtc>IssuedAtUtc));
GO

/* Campus Connect evidence room, comments and audit (CON6). A partner comment is a short note on an approved package; Campus staff answer it with one reply. Notes are at most 200 plain
   characters with no address or link, and no person is named to the other side. An access event records that a partner opened the evidence room or commented: who (by role), what and when,
   never what was read. Neither table holds a resident, a contact or a document. */
IF OBJECT_ID(N'app.ConnectComment',N'U') IS NULL CREATE TABLE app.ConnectComment(
 ConnectCommentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ConnectPackageKey BIGINT NOT NULL, SideCode NVARCHAR(8) NOT NULL,
 ReplyToCommentKey BIGINT NULL, AuthorUserKey BIGINT NOT NULL, NoteText NVARCHAR(200) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ConnectComment_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConnectComment_Package FOREIGN KEY(ConnectPackageKey) REFERENCES app.ConnectPackage(ConnectPackageKey),
 CONSTRAINT FK_ConnectComment_ReplyTo FOREIGN KEY(ReplyToCommentKey) REFERENCES app.ConnectComment(ConnectCommentKey),
 CONSTRAINT FK_ConnectComment_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectComment_Side CHECK((SideCode=N'PARTNER' AND ReplyToCommentKey IS NULL) OR (SideCode=N'CAMPUS' AND ReplyToCommentKey IS NOT NULL)));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UQ_ConnectComment_OneReply' AND object_id=OBJECT_ID(N'app.ConnectComment'))
 CREATE UNIQUE INDEX UQ_ConnectComment_OneReply ON app.ConnectComment(ReplyToCommentKey) WHERE ReplyToCommentKey IS NOT NULL;
GO
IF OBJECT_ID(N'app.ConnectAccessEvent',N'U') IS NULL CREATE TABLE app.ConnectAccessEvent(
 ConnectAccessEventKey BIGINT IDENTITY PRIMARY KEY, ConnectAgreementKey BIGINT NOT NULL, UserKey BIGINT NOT NULL, RoleCode NVARCHAR(20) NOT NULL, KindCode NVARCHAR(16) NOT NULL,
 OccurredAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_ConnectAccessEvent_Agreement FOREIGN KEY(ConnectAgreementKey) REFERENCES app.ConnectAgreement(ConnectAgreementKey),
 CONSTRAINT FK_ConnectAccessEvent_User FOREIGN KEY(UserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ConnectAccessEvent_Kind CHECK(KindCode IN(N'ROOM_OPENED',N'COMMENT_ADDED')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectAccessEvent_Agreement' AND object_id=OBJECT_ID(N'app.ConnectAccessEvent'))
 CREATE INDEX IX_ConnectAccessEvent_Agreement ON app.ConnectAccessEvent(ConnectAgreementKey,OccurredAtUtc DESC);
GO

/* INDEXES FOR FOREIGN KEYS AND THE SCOPE FUNCTION (docs/sql-design-review.md, D1). A foreign key whose column leads no index makes a parent delete scan the child and a join from the parent scan the
   child. These cover the property, parent-to-child and hierarchy keys; keys that point at the user, the date dimension, currency and the ref, ops and stg tables are left out on purpose (small targets,
   rarely navigated downward). The two bridge indexes also carry the dates app.fnAllowedProperty tests, so its management and ownership branches are covered seeks. */
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimMarket_Region' AND object_id=OBJECT_ID(N'dw.DimMarket')) CREATE INDEX IX_DimMarket_Region ON dw.DimMarket(RegionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimCampus_University' AND object_id=OBJECT_ID(N'dw.DimCampus')) CREATE INDEX IX_DimCampus_University ON dw.DimCampus(UniversityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimCampus_Market' AND object_id=OBJECT_ID(N'dw.DimCampus')) CREATE INDEX IX_DimCampus_Market ON dw.DimCampus(MarketKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimProperty_Market' AND object_id=OBJECT_ID(N'dw.DimProperty')) CREATE INDEX IX_DimProperty_Market ON dw.DimProperty(MarketKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimProperty_PrimaryCampus' AND object_id=OBJECT_ID(N'dw.DimProperty')) CREATE INDEX IX_DimProperty_PrimaryCampus ON dw.DimProperty(PrimaryCampusKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyCampus_Campus' AND object_id=OBJECT_ID(N'dw.BridgePropertyCampus')) CREATE INDEX IX_BridgePropertyCampus_Campus ON dw.BridgePropertyCampus(CampusKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyOwnership_Property' AND object_id=OBJECT_ID(N'dw.BridgePropertyOwnership')) CREATE INDEX IX_BridgePropertyOwnership_Property ON dw.BridgePropertyOwnership(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyOwnership_LegalEntity' AND object_id=OBJECT_ID(N'dw.BridgePropertyOwnership')) CREATE INDEX IX_BridgePropertyOwnership_LegalEntity ON dw.BridgePropertyOwnership(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyOwnership_OwnershipVehicle' AND object_id=OBJECT_ID(N'dw.BridgePropertyOwnership')) CREATE INDEX IX_BridgePropertyOwnership_OwnershipVehicle ON dw.BridgePropertyOwnership(OwnershipVehicleKey) INCLUDE(PropertyKey,EffectiveStartDate,EffectiveEndDate);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyManagement_Property' AND object_id=OBJECT_ID(N'dw.BridgePropertyManagement')) CREATE INDEX IX_BridgePropertyManagement_Property ON dw.BridgePropertyManagement(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgePropertyManagement_Organization' AND object_id=OBJECT_ID(N'dw.BridgePropertyManagement')) CREATE INDEX IX_BridgePropertyManagement_Organization ON dw.BridgePropertyManagement(OrganizationKey) INCLUDE(PropertyKey,EffectiveStartDate,EffectiveEndDate);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimUnit_Building' AND object_id=OBJECT_ID(N'dw.DimUnit')) CREATE INDEX IX_DimUnit_Building ON dw.DimUnit(BuildingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimUnit_FloorPlan' AND object_id=OBJECT_ID(N'dw.DimUnit')) CREATE INDEX IX_DimUnit_FloorPlan ON dw.DimUnit(FloorPlanKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimBed_Unit' AND object_id=OBJECT_ID(N'dw.DimBed')) CREATE INDEX IX_DimBed_Unit ON dw.DimBed(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimBed_Room' AND object_id=OBJECT_ID(N'dw.DimBed')) CREATE INDEX IX_DimBed_Room ON dw.DimBed(RoomKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimAcademicTerm_AcademicYear' AND object_id=OBJECT_ID(N'dw.DimAcademicTerm')) CREATE INDEX IX_DimAcademicTerm_AcademicYear ON dw.DimAcademicTerm(AcademicYearKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimProject_Property' AND object_id=OBJECT_ID(N'dw.DimProject')) CREATE INDEX IX_DimProject_Property ON dw.DimProject(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactProspect_Property' AND object_id=OBJECT_ID(N'dw.FactProspect')) CREATE INDEX IX_FactProspect_Property ON dw.FactProspect(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactProspect_LeadSource' AND object_id=OBJECT_ID(N'dw.FactProspect')) CREATE INDEX IX_FactProspect_LeadSource ON dw.FactProspect(LeadSourceKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeadEvent_Prospect' AND object_id=OBJECT_ID(N'dw.FactLeadEvent')) CREATE INDEX IX_FactLeadEvent_Prospect ON dw.FactLeadEvent(ProspectKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeadEvent_Property' AND object_id=OBJECT_ID(N'dw.FactLeadEvent')) CREATE INDEX IX_FactLeadEvent_Property ON dw.FactLeadEvent(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplication_Prospect' AND object_id=OBJECT_ID(N'dw.FactApplication')) CREATE INDEX IX_FactApplication_Prospect ON dw.FactApplication(ProspectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplicationStageEvent_Prospect' AND object_id=OBJECT_ID(N'dw.FactApplicationStageEvent')) CREATE INDEX IX_FactApplicationStageEvent_Prospect ON dw.FactApplicationStageEvent(ProspectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplicationStageEvent_Property' AND object_id=OBJECT_ID(N'dw.FactApplicationStageEvent')) CREATE INDEX IX_FactApplicationStageEvent_Property ON dw.FactApplicationStageEvent(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactApplicationStageEvent_LeaseStage' AND object_id=OBJECT_ID(N'dw.FactApplicationStageEvent')) CREATE INDEX IX_FactApplicationStageEvent_LeaseStage ON dw.FactApplicationStageEvent(LeaseStageKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeaseAgreement_AcademicTerm' AND object_id=OBJECT_ID(N'dw.FactLeaseAgreement')) CREATE INDEX IX_FactLeaseAgreement_AcademicTerm ON dw.FactLeaseAgreement(AcademicTermKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeaseAgreement_LeaseType' AND object_id=OBJECT_ID(N'dw.FactLeaseAgreement')) CREATE INDEX IX_FactLeaseAgreement_LeaseType ON dw.FactLeaseAgreement(LeaseTypeKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeaseAgreement_Prospect' AND object_id=OBJECT_ID(N'dw.FactLeaseAgreement')) CREATE INDEX IX_FactLeaseAgreement_Prospect ON dw.FactLeaseAgreement(ProspectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgeLeaseSpaceAllocation_Lease' AND object_id=OBJECT_ID(N'dw.BridgeLeaseSpaceAllocation')) CREATE INDEX IX_BridgeLeaseSpaceAllocation_Lease ON dw.BridgeLeaseSpaceAllocation(LeaseKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgeLeaseSpaceAllocation_Property' AND object_id=OBJECT_ID(N'dw.BridgeLeaseSpaceAllocation')) CREATE INDEX IX_BridgeLeaseSpaceAllocation_Property ON dw.BridgeLeaseSpaceAllocation(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgeLeaseSpaceAllocation_Unit' AND object_id=OBJECT_ID(N'dw.BridgeLeaseSpaceAllocation')) CREATE INDEX IX_BridgeLeaseSpaceAllocation_Unit ON dw.BridgeLeaseSpaceAllocation(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BridgeLeaseSpaceAllocation_Bed' AND object_id=OBJECT_ID(N'dw.BridgeLeaseSpaceAllocation')) CREATE INDEX IX_BridgeLeaseSpaceAllocation_Bed ON dw.BridgeLeaseSpaceAllocation(BedKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeaseEvent_Lease' AND object_id=OBJECT_ID(N'dw.FactLeaseEvent')) CREATE INDEX IX_FactLeaseEvent_Lease ON dw.FactLeaseEvent(LeaseKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactRenewalEvent_Property' AND object_id=OBJECT_ID(N'dw.FactRenewalEvent')) CREATE INDEX IX_FactRenewalEvent_Property ON dw.FactRenewalEvent(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactRenewalEvent_AcademicTerm' AND object_id=OBJECT_ID(N'dw.FactRenewalEvent')) CREATE INDEX IX_FactRenewalEvent_AcademicTerm ON dw.FactRenewalEvent(AcademicTermKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLeasingPaceSnapshot_AcademicTerm' AND object_id=OBJECT_ID(N'dw.FactLeasingPaceSnapshot')) CREATE INDEX IX_FactLeasingPaceSnapshot_AcademicTerm ON dw.FactLeasingPaceSnapshot(AcademicTermKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPropertyOperatingSnapshot_AcademicTerm' AND object_id=OBJECT_ID(N'dw.FactPropertyOperatingSnapshot')) CREATE INDEX IX_FactPropertyOperatingSnapshot_AcademicTerm ON dw.FactPropertyOperatingSnapshot(AcademicTermKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactFinancialTransaction_LegalEntity' AND object_id=OBJECT_ID(N'dw.FactFinancialTransaction')) CREATE INDEX IX_FactFinancialTransaction_LegalEntity ON dw.FactFinancialTransaction(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactFinancialTransaction_Vendor' AND object_id=OBJECT_ID(N'dw.FactFinancialTransaction')) CREATE INDEX IX_FactFinancialTransaction_Vendor ON dw.FactFinancialTransaction(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactFinancialTransaction_Project' AND object_id=OBJECT_ID(N'dw.FactFinancialTransaction')) CREATE INDEX IX_FactFinancialTransaction_Project ON dw.FactFinancialTransaction(ProjectKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactReceivableSnapshot_LegalEntity' AND object_id=OBJECT_ID(N'dw.FactReceivableSnapshot')) CREATE INDEX IX_FactReceivableSnapshot_LegalEntity ON dw.FactReceivableSnapshot(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCashApplication_LegalEntity' AND object_id=OBJECT_ID(N'dw.FactCashApplication')) CREATE INDEX IX_FactCashApplication_LegalEntity ON dw.FactCashApplication(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactBudgetLine_LegalEntity' AND object_id=OBJECT_ID(N'dw.FactBudgetLine')) CREATE INDEX IX_FactBudgetLine_LegalEntity ON dw.FactBudgetLine(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactBudgetLine_Account' AND object_id=OBJECT_ID(N'dw.FactBudgetLine')) CREATE INDEX IX_FactBudgetLine_Account ON dw.FactBudgetLine(AccountKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactBudgetLine_PlanVersion' AND object_id=OBJECT_ID(N'dw.FactBudgetLine')) CREATE INDEX IX_FactBudgetLine_PlanVersion ON dw.FactBudgetLine(PlanVersionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactForecastLine_Property' AND object_id=OBJECT_ID(N'dw.FactForecastLine')) CREATE INDEX IX_FactForecastLine_Property ON dw.FactForecastLine(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactForecastLine_LegalEntity' AND object_id=OBJECT_ID(N'dw.FactForecastLine')) CREATE INDEX IX_FactForecastLine_LegalEntity ON dw.FactForecastLine(LegalEntityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactForecastLine_Account' AND object_id=OBJECT_ID(N'dw.FactForecastLine')) CREATE INDEX IX_FactForecastLine_Account ON dw.FactForecastLine(AccountKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactForecastLine_PlanVersion' AND object_id=OBJECT_ID(N'dw.FactForecastLine')) CREATE INDEX IX_FactForecastLine_PlanVersion ON dw.FactForecastLine(PlanVersionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactForecastLine_Scenario' AND object_id=OBJECT_ID(N'dw.FactForecastLine')) CREATE INDEX IX_FactForecastLine_Scenario ON dw.FactForecastLine(ScenarioKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactWorkOrder_Unit' AND object_id=OBJECT_ID(N'dw.FactWorkOrder')) CREATE INDEX IX_FactWorkOrder_Unit ON dw.FactWorkOrder(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactWorkOrder_Bed' AND object_id=OBJECT_ID(N'dw.FactWorkOrder')) CREATE INDEX IX_FactWorkOrder_Bed ON dw.FactWorkOrder(BedKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactWorkOrder_Vendor' AND object_id=OBJECT_ID(N'dw.FactWorkOrder')) CREATE INDEX IX_FactWorkOrder_Vendor ON dw.FactWorkOrder(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactWorkOrderEvent_WorkOrder' AND object_id=OBJECT_ID(N'dw.FactWorkOrderEvent')) CREATE INDEX IX_FactWorkOrderEvent_WorkOrder ON dw.FactWorkOrderEvent(WorkOrderKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactUnitTurn_Property' AND object_id=OBJECT_ID(N'dw.FactUnitTurn')) CREATE INDEX IX_FactUnitTurn_Property ON dw.FactUnitTurn(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactUnitTurn_Unit' AND object_id=OBJECT_ID(N'dw.FactUnitTurn')) CREATE INDEX IX_FactUnitTurn_Unit ON dw.FactUnitTurn(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactMarketingSpend_Property' AND object_id=OBJECT_ID(N'dw.FactMarketingSpend')) CREATE INDEX IX_FactMarketingSpend_Property ON dw.FactMarketingSpend(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactMarketingSpend_LeadSource' AND object_id=OBJECT_ID(N'dw.FactMarketingSpend')) CREATE INDEX IX_FactMarketingSpend_LeadSource ON dw.FactMarketingSpend(LeadSourceKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactProjectMilestone_Project' AND object_id=OBJECT_ID(N'dw.FactProjectMilestone')) CREATE INDEX IX_FactProjectMilestone_Project ON dw.FactProjectMilestone(ProjectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCapitalProjectCost_Project' AND object_id=OBJECT_ID(N'dw.FactCapitalProjectCost')) CREATE INDEX IX_FactCapitalProjectCost_Project ON dw.FactCapitalProjectCost(ProjectKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCapitalProjectCost_Property' AND object_id=OBJECT_ID(N'dw.FactCapitalProjectCost')) CREATE INDEX IX_FactCapitalProjectCost_Property ON dw.FactCapitalProjectCost(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPartnershipAgreement_University' AND object_id=OBJECT_ID(N'dw.FactPartnershipAgreement')) CREATE INDEX IX_FactPartnershipAgreement_University ON dw.FactPartnershipAgreement(UniversityKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPartnershipAgreement_Property' AND object_id=OBJECT_ID(N'dw.FactPartnershipAgreement')) CREATE INDEX IX_FactPartnershipAgreement_Property ON dw.FactPartnershipAgreement(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPartnershipObligation_PartnershipAgreement' AND object_id=OBJECT_ID(N'dw.FactPartnershipObligation')) CREATE INDEX IX_FactPartnershipObligation_PartnershipAgreement ON dw.FactPartnershipObligation(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactOwnershipDistribution_OwnershipVehicle' AND object_id=OBJECT_ID(N'dw.FactOwnershipDistribution')) CREATE INDEX IX_FactOwnershipDistribution_OwnershipVehicle ON dw.FactOwnershipDistribution(OwnershipVehicleKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLegalObligation_OwnershipVehicle' AND object_id=OBJECT_ID(N'dw.FactLegalObligation')) CREATE INDEX IX_FactLegalObligation_OwnershipVehicle ON dw.FactLegalObligation(OwnershipVehicleKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserRole_Role' AND object_id=OBJECT_ID(N'app.UserRole')) CREATE INDEX IX_UserRole_Role ON app.UserRole(RoleKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_RolePermission_Permission' AND object_id=OBJECT_ID(N'app.RolePermission')) CREATE INDEX IX_RolePermission_Permission ON app.RolePermission(PermissionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_Organization' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_Organization ON app.UserScopeGrant(OrganizationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_Region' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_Region ON app.UserScopeGrant(RegionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_Property' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_Property ON app.UserScopeGrant(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_OwnershipVehicle' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_OwnershipVehicle ON app.UserScopeGrant(OwnershipVehicleKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_Project' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_Project ON app.UserScopeGrant(ProjectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_UserScopeGrant_PartnershipAgreement' AND object_id=OBJECT_ID(N'app.UserScopeGrant')) CREATE INDEX IX_UserScopeGrant_PartnershipAgreement ON app.UserScopeGrant(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AccessDomainPermission_Permission' AND object_id=OBJECT_ID(N'app.AccessDomainPermission')) CREATE INDEX IX_AccessDomainPermission_Permission ON app.AccessDomainPermission(PermissionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AccessDelegation_Region' AND object_id=OBJECT_ID(N'app.AccessDelegation')) CREATE INDEX IX_AccessDelegation_Region ON app.AccessDelegation(RegionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AccessDelegation_Property' AND object_id=OBJECT_ID(N'app.AccessDelegation')) CREATE INDEX IX_AccessDelegation_Property ON app.AccessDelegation(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PropertyAnnualTarget_AcademicYear' AND object_id=OBJECT_ID(N'dw.PropertyAnnualTarget')) CREATE INDEX IX_PropertyAnnualTarget_AcademicYear ON dw.PropertyAnnualTarget(AcademicYearKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Exception_Property' AND object_id=OBJECT_ID(N'app.Exception')) CREATE INDEX IX_Exception_Property ON app.Exception(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Exception_Project' AND object_id=OBJECT_ID(N'app.Exception')) CREATE INDEX IX_Exception_Project ON app.Exception(ProjectKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionItem_Exception' AND object_id=OBJECT_ID(N'app.ActionItem')) CREATE INDEX IX_ActionItem_Exception ON app.ActionItem(ExceptionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionItem_Property' AND object_id=OBJECT_ID(N'app.ActionItem')) CREATE INDEX IX_ActionItem_Property ON app.ActionItem(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionItem_Project' AND object_id=OBJECT_ID(N'app.ActionItem')) CREATE INDEX IX_ActionItem_Project ON app.ActionItem(ProjectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionComment_ActionItem' AND object_id=OBJECT_ID(N'app.ActionComment')) CREATE INDEX IX_ActionComment_ActionItem ON app.ActionComment(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ExportJob_ReportDefinition' AND object_id=OBJECT_ID(N'app.ExportJob')) CREATE INDEX IX_ExportJob_ReportDefinition ON app.ExportJob(ReportDefinitionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Annotation_ReportDefinition' AND object_id=OBJECT_ID(N'app.Annotation')) CREATE INDEX IX_Annotation_ReportDefinition ON app.Annotation(ReportDefinitionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReportDelivery_ReportDefinition' AND object_id=OBJECT_ID(N'app.ReportDelivery')) CREATE INDEX IX_ReportDelivery_ReportDefinition ON app.ReportDelivery(ReportDefinitionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReportDelivery_ExportJob' AND object_id=OBJECT_ID(N'app.ReportDelivery')) CREATE INDEX IX_ReportDelivery_ExportJob ON app.ReportDelivery(ExportJobKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MeetingAgendaItem_ReportDefinition' AND object_id=OBJECT_ID(N'app.MeetingAgendaItem')) CREATE INDEX IX_MeetingAgendaItem_ReportDefinition ON app.MeetingAgendaItem(ReportDefinitionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MeetingHeld_MeetingPack' AND object_id=OBJECT_ID(N'app.MeetingHeld')) CREATE INDEX IX_MeetingHeld_MeetingPack ON app.MeetingHeld(MeetingPackKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionReportLink_ReportDefinition' AND object_id=OBJECT_ID(N'app.ActionReportLink')) CREATE INDEX IX_ActionReportLink_ReportDefinition ON app.ActionReportLink(ReportDefinitionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PartnerPack_PartnershipAgreement' AND object_id=OBJECT_ID(N'app.PartnerPack')) CREATE INDEX IX_PartnerPack_PartnershipAgreement ON app.PartnerPack(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PartnerIssue_PartnershipAgreement' AND object_id=OBJECT_ID(N'app.PartnerIssue')) CREATE INDEX IX_PartnerIssue_PartnershipAgreement ON app.PartnerIssue(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPartnershipCommitment_PartnershipAgreement' AND object_id=OBJECT_ID(N'dw.FactPartnershipCommitment')) CREATE INDEX IX_FactPartnershipCommitment_PartnershipAgreement ON dw.FactPartnershipCommitment(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ProjectGateEvidence_ProjectStageGate' AND object_id=OBJECT_ID(N'app.ProjectGateEvidence')) CREATE INDEX IX_ProjectGateEvidence_ProjectStageGate ON app.ProjectGateEvidence(ProjectStageGateKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ForecastVersionProperty_Property' AND object_id=OBJECT_ID(N'app.ForecastVersionProperty')) CREATE INDEX IX_ForecastVersionProperty_Property ON app.ForecastVersionProperty(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionChecklistItem_ActionItem' AND object_id=OBJECT_ID(N'app.ActionChecklistItem')) CREATE INDEX IX_ActionChecklistItem_ActionItem ON app.ActionChecklistItem(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionActivity_ActionItem' AND object_id=OBJECT_ID(N'app.ActionActivity')) CREATE INDEX IX_ActionActivity_ActionItem ON app.ActionActivity(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactRateCard_Property' AND object_id=OBJECT_ID(N'dw.FactRateCard')) CREATE INDEX IX_FactRateCard_Property ON dw.FactRateCard(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactRateCard_AcademicYear' AND object_id=OBJECT_ID(N'dw.FactRateCard')) CREATE INDEX IX_FactRateCard_AcademicYear ON dw.FactRateCard(AcademicYearKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_RateChange_Property' AND object_id=OBJECT_ID(N'app.RateChange')) CREATE INDEX IX_RateChange_Property ON app.RateChange(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_RateChange_AcademicYear' AND object_id=OBJECT_ID(N'app.RateChange')) CREATE INDEX IX_RateChange_AcademicYear ON app.RateChange(AcademicYearKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConcessionProgram_Property' AND object_id=OBJECT_ID(N'app.ConcessionProgram')) CREATE INDEX IX_ConcessionProgram_Property ON app.ConcessionProgram(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConcessionProgram_FloorPlan' AND object_id=OBJECT_ID(N'app.ConcessionProgram')) CREATE INDEX IX_ConcessionProgram_FloorPlan ON app.ConcessionProgram(FloorPlanKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimResidentAccount_Property' AND object_id=OBJECT_ID(N'dw.DimResidentAccount')) CREATE INDEX IX_DimResidentAccount_Property ON dw.DimResidentAccount(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimResidentAccount_Unit' AND object_id=OBJECT_ID(N'dw.DimResidentAccount')) CREATE INDEX IX_DimResidentAccount_Unit ON dw.DimResidentAccount(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimResidentAccount_Lease' AND object_id=OBJECT_ID(N'dw.DimResidentAccount')) CREATE INDEX IX_DimResidentAccount_Lease ON dw.DimResidentAccount(LeaseKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Relationship_Organization' AND object_id=OBJECT_ID(N'app.Relationship')) CREATE INDEX IX_Relationship_Organization ON app.Relationship(OrganizationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Relationship_ResidentProfile' AND object_id=OBJECT_ID(N'app.Relationship')) CREATE INDEX IX_Relationship_ResidentProfile ON app.Relationship(ResidentProfileKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Invitation_Organization' AND object_id=OBJECT_ID(N'app.Invitation')) CREATE INDEX IX_Invitation_Organization ON app.Invitation(OrganizationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Invitation_ResidentProfile' AND object_id=OBJECT_ID(N'app.Invitation')) CREATE INDEX IX_Invitation_ResidentProfile ON app.Invitation(ResidentProfileKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilyDocument_SignerRelationship' AND object_id=OBJECT_ID(N'app.FamilyDocument')) CREATE INDEX IX_FamilyDocument_SignerRelationship ON app.FamilyDocument(SignerRelationshipKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FamilyPropertyNotice_Property' AND object_id=OBJECT_ID(N'app.FamilyPropertyNotice')) CREATE INDEX IX_FamilyPropertyNotice_Property ON app.FamilyPropertyNotice(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_VendorCoverage_Property' AND object_id=OBJECT_ID(N'app.VendorCoverage')) CREATE INDEX IX_VendorCoverage_Property ON app.VendorCoverage(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_VendorWorker_Organization' AND object_id=OBJECT_ID(N'app.VendorWorker')) CREATE INDEX IX_VendorWorker_Organization ON app.VendorWorker(OrganizationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_VendorWorker_Relationship' AND object_id=OBJECT_ID(N'app.VendorWorker')) CREATE INDEX IX_VendorWorker_Relationship ON app.VendorWorker(RelationshipKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewJob_WorkOrder' AND object_id=OBJECT_ID(N'app.CrewJob')) CREATE INDEX IX_CrewJob_WorkOrder ON app.CrewJob(WorkOrderKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewJobMessage_CrewJob' AND object_id=OBJECT_ID(N'app.CrewJobMessage')) CREATE INDEX IX_CrewJobMessage_CrewJob ON app.CrewJobMessage(CrewJobKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewJobLine_CrewJob' AND object_id=OBJECT_ID(N'app.CrewJobLine')) CREATE INDEX IX_CrewJobLine_CrewJob ON app.CrewJobLine(CrewJobKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_WorkOrderTriage_Vendor' AND object_id=OBJECT_ID(N'app.WorkOrderTriage')) CREATE INDEX IX_WorkOrderTriage_Vendor ON app.WorkOrderTriage(VendorKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_TurnBoardItem_Property' AND object_id=OBJECT_ID(N'app.TurnBoardItem')) CREATE INDEX IX_TurnBoardItem_Property ON app.TurnBoardItem(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_TurnBoardItem_Unit' AND object_id=OBJECT_ID(N'app.TurnBoardItem')) CREATE INDEX IX_TurnBoardItem_Unit ON app.TurnBoardItem(UnitKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_TurnBoardItem_Vendor' AND object_id=OBJECT_ID(N'app.TurnBoardItem')) CREATE INDEX IX_TurnBoardItem_Vendor ON app.TurnBoardItem(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_TurnStageEvent_TurnBoardItem' AND object_id=OBJECT_ID(N'app.TurnStageEvent')) CREATE INDEX IX_TurnStageEvent_TurnBoardItem ON app.TurnStageEvent(TurnBoardItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewBatch_Property' AND object_id=OBJECT_ID(N'app.CrewBatch')) CREATE INDEX IX_CrewBatch_Property ON app.CrewBatch(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewBatch_Building' AND object_id=OBJECT_ID(N'app.CrewBatch')) CREATE INDEX IX_CrewBatch_Building ON app.CrewBatch(BuildingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CrewBatchUnit_TurnBoardItem' AND object_id=OBJECT_ID(N'app.CrewBatchUnit')) CREATE INDEX IX_CrewBatchUnit_TurnBoardItem ON app.CrewBatchUnit(TurnBoardItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimEquipment_Property' AND object_id=OBJECT_ID(N'dw.DimEquipment')) CREATE INDEX IX_DimEquipment_Property ON dw.DimEquipment(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DimEquipment_Building' AND object_id=OBJECT_ID(N'dw.DimEquipment')) CREATE INDEX IX_DimEquipment_Building ON dw.DimEquipment(BuildingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactEquipmentRepair_Equipment' AND object_id=OBJECT_ID(N'dw.FactEquipmentRepair')) CREATE INDEX IX_FactEquipmentRepair_Equipment ON dw.FactEquipmentRepair(EquipmentKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PreventiveTask_Equipment' AND object_id=OBJECT_ID(N'app.PreventiveTask')) CREATE INDEX IX_PreventiveTask_Equipment ON app.PreventiveTask(EquipmentKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ActionRequest_ActionItem' AND object_id=OBJECT_ID(N'app.ActionRequest')) CREATE INDEX IX_ActionRequest_ActionItem ON app.ActionRequest(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PageSnapshotProperty_Property' AND object_id=OBJECT_ID(N'app.PageSnapshotProperty')) CREATE INDEX IX_PageSnapshotProperty_Property ON app.PageSnapshotProperty(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactVendorContract_Vendor' AND object_id=OBJECT_ID(N'dw.FactVendorContract')) CREATE INDEX IX_FactVendorContract_Vendor ON dw.FactVendorContract(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactVendorContract_Property' AND object_id=OBJECT_ID(N'dw.FactVendorContract')) CREATE INDEX IX_FactVendorContract_Property ON dw.FactVendorContract(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPurchaseOrder_Vendor' AND object_id=OBJECT_ID(N'dw.FactPurchaseOrder')) CREATE INDEX IX_FactPurchaseOrder_Vendor ON dw.FactPurchaseOrder(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactPurchaseOrder_Property' AND object_id=OBJECT_ID(N'dw.FactPurchaseOrder')) CREATE INDEX IX_FactPurchaseOrder_Property ON dw.FactPurchaseOrder(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactVendorInvoice_PurchaseOrder' AND object_id=OBJECT_ID(N'dw.FactVendorInvoice')) CREATE INDEX IX_FactVendorInvoice_PurchaseOrder ON dw.FactVendorInvoice(PurchaseOrderKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactVendorInvoice_Vendor' AND object_id=OBJECT_ID(N'dw.FactVendorInvoice')) CREATE INDEX IX_FactVendorInvoice_Vendor ON dw.FactVendorInvoice(VendorKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactVendorInvoice_Property' AND object_id=OBJECT_ID(N'dw.FactVendorInvoice')) CREATE INDEX IX_FactVendorInvoice_Property ON dw.FactVendorInvoice(PropertyKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactUtilityReading_Property' AND object_id=OBJECT_ID(N'dw.FactUtilityReading')) CREATE INDEX IX_FactUtilityReading_Property ON dw.FactUtilityReading(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactSupplyPipeline_Campus' AND object_id=OBJECT_ID(N'dw.FactSupplyPipeline')) CREATE INDEX IX_FactSupplyPipeline_Campus ON dw.FactSupplyPipeline(CampusKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCampaign_Property' AND object_id=OBJECT_ID(N'dw.FactCampaign')) CREATE INDEX IX_FactCampaign_Property ON dw.FactCampaign(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactLoan_Property' AND object_id=OBJECT_ID(N'dw.FactLoan')) CREATE INDEX IX_FactLoan_Property ON dw.FactLoan(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCloseTask_Property' AND object_id=OBJECT_ID(N'dw.FactCloseTask')) CREATE INDEX IX_FactCloseTask_Property ON dw.FactCloseTask(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactSafetyIncident_Property' AND object_id=OBJECT_ID(N'dw.FactSafetyIncident')) CREATE INDEX IX_FactSafetyIncident_Property ON dw.FactSafetyIncident(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactSafetyInspection_Property' AND object_id=OBJECT_ID(N'dw.FactSafetyInspection')) CREATE INDEX IX_FactSafetyInspection_Property ON dw.FactSafetyInspection(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactInsurancePolicy_Property' AND object_id=OBJECT_ID(N'dw.FactInsurancePolicy')) CREATE INDEX IX_FactInsurancePolicy_Property ON dw.FactInsurancePolicy(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactInsuranceClaim_InsurancePolicy' AND object_id=OBJECT_ID(N'dw.FactInsuranceClaim')) CREATE INDEX IX_FactInsuranceClaim_InsurancePolicy ON dw.FactInsuranceClaim(InsurancePolicyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactRiskItem_Property' AND object_id=OBJECT_ID(N'dw.FactRiskItem')) CREATE INDEX IX_FactRiskItem_Property ON dw.FactRiskItem(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReviewRecord_Property' AND object_id=OBJECT_ID(N'app.ReviewRecord')) CREATE INDEX IX_ReviewRecord_Property ON app.ReviewRecord(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ReviewRecord_Project' AND object_id=OBJECT_ID(N'app.ReviewRecord')) CREATE INDEX IX_ReviewRecord_Project ON app.ReviewRecord(ProjectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactUtilityOverage_Property' AND object_id=OBJECT_ID(N'dw.FactUtilityOverage')) CREATE INDEX IX_FactUtilityOverage_Property ON dw.FactUtilityOverage(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactUtilityOverage_Building' AND object_id=OBJECT_ID(N'dw.FactUtilityOverage')) CREATE INDEX IX_FactUtilityOverage_Building ON dw.FactUtilityOverage(BuildingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FactCampaignEvent_Property' AND object_id=OBJECT_ID(N'dw.FactCampaignEvent')) CREATE INDEX IX_FactCampaignEvent_Property ON dw.FactCampaignEvent(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AnnotationReply_Annotation' AND object_id=OBJECT_ID(N'app.AnnotationReply')) CREATE INDEX IX_AnnotationReply_Annotation ON app.AnnotationReply(AnnotationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SavedViewShare_SavedView' AND object_id=OBJECT_ID(N'app.SavedViewShare')) CREATE INDEX IX_SavedViewShare_SavedView ON app.SavedViewShare(SavedViewKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Analysis_Owner' AND object_id=OBJECT_ID(N'app.Analysis')) CREATE INDEX IX_Analysis_Owner ON app.Analysis(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ViewCollectionItem_Collection' AND object_id=OBJECT_ID(N'app.ViewCollectionItem')) CREATE INDEX IX_ViewCollectionItem_Collection ON app.ViewCollectionItem(CollectionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Decision_Property' AND object_id=OBJECT_ID(N'app.Decision')) CREATE INDEX IX_Decision_Property ON app.Decision(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Decision_MeetingPack' AND object_id=OBJECT_ID(N'app.Decision')) CREATE INDEX IX_Decision_MeetingPack ON app.Decision(MeetingPackKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Decision_ActionItem' AND object_id=OBJECT_ID(N'app.Decision')) CREATE INDEX IX_Decision_ActionItem ON app.Decision(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Follow_Property' AND object_id=OBJECT_ID(N'app.Follow')) CREATE INDEX IX_Follow_Property ON app.Follow(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Follow_ActionItem' AND object_id=OBJECT_ID(N'app.Follow')) CREATE INDEX IX_Follow_ActionItem ON app.Follow(ActionItemKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentHousehold_Property' AND object_id=OBJECT_ID(N'app.ResidentHousehold')) CREATE INDEX IX_ResidentHousehold_Property ON app.ResidentHousehold(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_BoardReport_ResidentProfile' AND object_id=OBJECT_ID(N'app.BoardReport')) CREATE INDEX IX_BoardReport_ResidentProfile ON app.BoardReport(ResidentProfileKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EventInbox_Source' AND object_id=OBJECT_ID(N'mycroft.EventInbox')) CREATE INDEX IX_EventInbox_Source ON mycroft.EventInbox(SourceKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EventInbox_Property' AND object_id=OBJECT_ID(N'mycroft.EventInbox')) CREATE INDEX IX_EventInbox_Property ON mycroft.EventInbox(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EventQuarantine_Source' AND object_id=OBJECT_ID(N'mycroft.EventQuarantine')) CREATE INDEX IX_EventQuarantine_Source ON mycroft.EventQuarantine(SourceKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MonitorRuleDependency_Source' AND object_id=OBJECT_ID(N'mycroft.MonitorRuleDependency')) CREATE INDEX IX_MonitorRuleDependency_Source ON mycroft.MonitorRuleDependency(SourceKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EvaluationQueue_MonitorRuleVersion' AND object_id=OBJECT_ID(N'mycroft.EvaluationQueue')) CREATE INDEX IX_EvaluationQueue_MonitorRuleVersion ON mycroft.EvaluationQueue(MonitorRuleVersionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EvaluationQueue_Property' AND object_id=OBJECT_ID(N'mycroft.EvaluationQueue')) CREATE INDEX IX_EvaluationQueue_Property ON mycroft.EvaluationQueue(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Finding_MonitorRuleVersion' AND object_id=OBJECT_ID(N'mycroft.Finding')) CREATE INDEX IX_Finding_MonitorRuleVersion ON mycroft.Finding(MonitorRuleVersionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Finding_ParentFinding' AND object_id=OBJECT_ID(N'mycroft.Finding')) CREATE INDEX IX_Finding_ParentFinding ON mycroft.Finding(ParentFindingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EvaluationRun_EvaluationQueue' AND object_id=OBJECT_ID(N'mycroft.EvaluationRun')) CREATE INDEX IX_EvaluationRun_EvaluationQueue ON mycroft.EvaluationRun(EvaluationQueueKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EvaluationRun_MonitorRuleVersion' AND object_id=OBJECT_ID(N'mycroft.EvaluationRun')) CREATE INDEX IX_EvaluationRun_MonitorRuleVersion ON mycroft.EvaluationRun(MonitorRuleVersionKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_EvaluationRun_Finding' AND object_id=OBJECT_ID(N'mycroft.EvaluationRun')) CREATE INDEX IX_EvaluationRun_Finding ON mycroft.EvaluationRun(FindingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FindingHistory_EvaluationRun' AND object_id=OBJECT_ID(N'mycroft.FindingHistory')) CREATE INDEX IX_FindingHistory_EvaluationRun ON mycroft.FindingHistory(EvaluationRunKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ChartFindingLink_MonitorRule' AND object_id=OBJECT_ID(N'mycroft.ChartFindingLink')) CREATE INDEX IX_ChartFindingLink_MonitorRule ON mycroft.ChartFindingLink(MonitorRuleKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AiRun_Finding' AND object_id=OBJECT_ID(N'mycroft.AiRun')) CREATE INDEX IX_AiRun_Finding ON mycroft.AiRun(FindingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FindingNarrative_Finding' AND object_id=OBJECT_ID(N'mycroft.FindingNarrative')) CREATE INDEX IX_FindingNarrative_Finding ON mycroft.FindingNarrative(FindingKey);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FindingNarrative_AiRun' AND object_id=OBJECT_ID(N'mycroft.FindingNarrative')) CREATE INDEX IX_FindingNarrative_AiRun ON mycroft.FindingNarrative(AiRunKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_NotificationDelivery_Finding' AND object_id=OBJECT_ID(N'mycroft.NotificationDelivery')) CREATE INDEX IX_NotificationDelivery_Finding ON mycroft.NotificationDelivery(FindingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_NotificationDelivery_AppNotification' AND object_id=OBJECT_ID(N'mycroft.NotificationDelivery')) CREATE INDEX IX_NotificationDelivery_AppNotification ON mycroft.NotificationDelivery(AppNotificationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLead_Property' AND object_id=OBJECT_ID(N'app.LeasingLead')) CREATE INDEX IX_LeasingLead_Property ON app.LeasingLead(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingQuestion_Property' AND object_id=OBJECT_ID(N'app.LeasingQuestion')) CREATE INDEX IX_LeasingQuestion_Property ON app.LeasingQuestion(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingSavedPlace_Property' AND object_id=OBJECT_ID(N'app.LeasingSavedPlace')) CREATE INDEX IX_LeasingSavedPlace_Property ON app.LeasingSavedPlace(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingHandoff_Property' AND object_id=OBJECT_ID(N'app.LeasingHandoff')) CREATE INDEX IX_LeasingHandoff_Property ON app.LeasingHandoff(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingOfferPolicy_Property' AND object_id=OBJECT_ID(N'app.LeasingOfferPolicy')) CREATE INDEX IX_LeasingOfferPolicy_Property ON app.LeasingOfferPolicy(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingFindingReview_Finding' AND object_id=OBJECT_ID(N'app.LeasingFindingReview')) CREATE INDEX IX_LeasingFindingReview_Finding ON app.LeasingFindingReview(FindingKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingFindingReview_OwnerUser' AND object_id=OBJECT_ID(N'app.LeasingFindingReview')) CREATE INDEX IX_LeasingFindingReview_OwnerUser ON app.LeasingFindingReview(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingFindingReview_ByUser' AND object_id=OBJECT_ID(N'app.LeasingFindingReview')) CREATE INDEX IX_LeasingFindingReview_ByUser ON app.LeasingFindingReview(ByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryPlan_Property' AND object_id=OBJECT_ID(N'app.LeasingRecoveryPlan')) CREATE INDEX IX_LeasingRecoveryPlan_Property ON app.LeasingRecoveryPlan(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryPlan_OwnerUser' AND object_id=OBJECT_ID(N'app.LeasingRecoveryPlan')) CREATE INDEX IX_LeasingRecoveryPlan_OwnerUser ON app.LeasingRecoveryPlan(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryPlan_CreatedByUser' AND object_id=OBJECT_ID(N'app.LeasingRecoveryPlan')) CREATE INDEX IX_LeasingRecoveryPlan_CreatedByUser ON app.LeasingRecoveryPlan(CreatedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryMilestone_LeasingRecoveryPlan' AND object_id=OBJECT_ID(N'app.LeasingRecoveryMilestone')) CREATE INDEX IX_LeasingRecoveryMilestone_LeasingRecoveryPlan ON app.LeasingRecoveryMilestone(LeasingRecoveryPlanKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryCheck_LeasingRecoveryPlan' AND object_id=OBJECT_ID(N'app.LeasingRecoveryCheck')) CREATE INDEX IX_LeasingRecoveryCheck_LeasingRecoveryPlan ON app.LeasingRecoveryCheck(LeasingRecoveryPlanKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingRecoveryCheck_ByUser' AND object_id=OBJECT_ID(N'app.LeasingRecoveryCheck')) CREATE INDEX IX_LeasingRecoveryCheck_ByUser ON app.LeasingRecoveryCheck(ByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingBrief_CreatedByUser' AND object_id=OBJECT_ID(N'app.LeasingBrief')) CREATE INDEX IX_LeasingBrief_CreatedByUser ON app.LeasingBrief(CreatedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingContentVersion_OwnerUser' AND object_id=OBJECT_ID(N'app.LeasingContentVersion')) CREATE INDEX IX_LeasingContentVersion_OwnerUser ON app.LeasingContentVersion(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingContentVersion_ReviewerUser' AND object_id=OBJECT_ID(N'app.LeasingContentVersion')) CREATE INDEX IX_LeasingContentVersion_ReviewerUser ON app.LeasingContentVersion(ReviewerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingCampaign_Property' AND object_id=OBJECT_ID(N'app.LeasingCampaign')) CREATE INDEX IX_LeasingCampaign_Property ON app.LeasingCampaign(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingCampaign_CreatedByUser' AND object_id=OBJECT_ID(N'app.LeasingCampaign')) CREATE INDEX IX_LeasingCampaign_CreatedByUser ON app.LeasingCampaign(CreatedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingCampaignAlias_LeasingCampaign' AND object_id=OBJECT_ID(N'app.LeasingCampaignAlias')) CREATE INDEX IX_LeasingCampaignAlias_LeasingCampaign ON app.LeasingCampaignAlias(LeasingCampaignKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingCampaignAlias_ByUser' AND object_id=OBJECT_ID(N'app.LeasingCampaignAlias')) CREATE INDEX IX_LeasingCampaignAlias_ByUser ON app.LeasingCampaignAlias(ByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLandingPage_OwnerUser' AND object_id=OBJECT_ID(N'app.LeasingLandingPage')) CREATE INDEX IX_LeasingLandingPage_OwnerUser ON app.LeasingLandingPage(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLandingPage_ReviewerUser' AND object_id=OBJECT_ID(N'app.LeasingLandingPage')) CREATE INDEX IX_LeasingLandingPage_ReviewerUser ON app.LeasingLandingPage(ReviewerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingExperiment_LeasingCampaign' AND object_id=OBJECT_ID(N'app.LeasingExperiment')) CREATE INDEX IX_LeasingExperiment_LeasingCampaign ON app.LeasingExperiment(LeasingCampaignKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingExperiment_OwnerUser' AND object_id=OBJECT_ID(N'app.LeasingExperiment')) CREATE INDEX IX_LeasingExperiment_OwnerUser ON app.LeasingExperiment(OwnerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingExperiment_ReviewerUser' AND object_id=OBJECT_ID(N'app.LeasingExperiment')) CREATE INDEX IX_LeasingExperiment_ReviewerUser ON app.LeasingExperiment(ReviewerUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingFeedback_Property' AND object_id=OBJECT_ID(N'app.LeasingFeedback')) CREATE INDEX IX_LeasingFeedback_Property ON app.LeasingFeedback(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingFeedback_ReplyByUser' AND object_id=OBJECT_ID(N'app.LeasingFeedback')) CREATE INDEX IX_LeasingFeedback_ReplyByUser ON app.LeasingFeedback(ReplyByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingPromoSend_LeasingCampaign' AND object_id=OBJECT_ID(N'app.LeasingPromoSend')) CREATE INDEX IX_LeasingPromoSend_LeasingCampaign ON app.LeasingPromoSend(LeasingCampaignKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingMarketingPack_CreatedByUser' AND object_id=OBJECT_ID(N'app.LeasingMarketingPack')) CREATE INDEX IX_LeasingMarketingPack_CreatedByUser ON app.LeasingMarketingPack(CreatedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingMarketingPack_ApprovedByUser' AND object_id=OBJECT_ID(N'app.LeasingMarketingPack')) CREATE INDEX IX_LeasingMarketingPack_ApprovedByUser ON app.LeasingMarketingPack(ApprovedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeasingLivingInvitation_Property' AND object_id=OBJECT_ID(N'app.LeasingLivingInvitation')) CREATE INDEX IX_LeasingLivingInvitation_Property ON app.LeasingLivingInvitation(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectAgreement_PartnershipAgreement' AND object_id=OBJECT_ID(N'app.ConnectAgreement')) CREATE INDEX IX_ConnectAgreement_PartnershipAgreement ON app.ConnectAgreement(PartnershipAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectAgreementProject_Project' AND object_id=OBJECT_ID(N'app.ConnectAgreementProject')) CREATE INDEX IX_ConnectAgreementProject_Project ON app.ConnectAgreementProject(ProjectKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectPackage_ConnectAgreement' AND object_id=OBJECT_ID(N'app.ConnectPackage')) CREATE INDEX IX_ConnectPackage_ConnectAgreement ON app.ConnectPackage(ConnectAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectEvidence_ConnectAgreement' AND object_id=OBJECT_ID(N'app.ConnectEvidence')) CREATE INDEX IX_ConnectEvidence_ConnectAgreement ON app.ConnectEvidence(ConnectAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectRecord_ConnectAgreement' AND object_id=OBJECT_ID(N'app.ConnectRecord')) CREATE INDEX IX_ConnectRecord_ConnectAgreement ON app.ConnectRecord(ConnectAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectLink_ConnectAgreement' AND object_id=OBJECT_ID(N'app.ConnectLink')) CREATE INDEX IX_ConnectLink_ConnectAgreement ON app.ConnectLink(ConnectAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectEmergencyNotice_ConnectAgreement' AND object_id=OBJECT_ID(N'app.ConnectEmergencyNotice')) CREATE INDEX IX_ConnectEmergencyNotice_ConnectAgreement ON app.ConnectEmergencyNotice(ConnectAgreementKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ConnectComment_ConnectPackage' AND object_id=OBJECT_ID(N'app.ConnectComment')) CREATE INDEX IX_ConnectComment_ConnectPackage ON app.ConnectComment(ConnectPackageKey);
GO
/* Campus Living resident gaps (LVP2): request detail, two-way updates and recovery cases, parcel problems, amenity rules and waitlist, event interests and notice context. */
IF COL_LENGTH(N'app.ResidentRequest',N'UrgencyCode') IS NULL ALTER TABLE app.ResidentRequest ADD UrgencyCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ResidentRequest_Urgency DEFAULT(N'ROUTINE') CONSTRAINT CK_ResidentRequest_Urgency CHECK(UrgencyCode IN(N'ROUTINE',N'SOON',N'URGENT'));
IF COL_LENGTH(N'app.ResidentRequest',N'LocationCode') IS NULL ALTER TABLE app.ResidentRequest ADD LocationCode NVARCHAR(12) NULL;
IF COL_LENGTH(N'app.ResidentRequest',N'ContactCode') IS NULL ALTER TABLE app.ResidentRequest ADD ContactCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ResidentRequest_Contact DEFAULT(N'APP') CONSTRAINT CK_ResidentRequest_Contact CHECK(ContactCode IN(N'APP',N'EMAIL',N'PHONE'));
IF COL_LENGTH(N'app.Amenity',N'RulesText') IS NULL ALTER TABLE app.Amenity ADD RulesText NVARCHAR(200) NULL;
IF COL_LENGTH(N'app.Amenity',N'AccessText') IS NULL ALTER TABLE app.Amenity ADD AccessText NVARCHAR(200) NULL;
IF COL_LENGTH(N'app.ResidentTouchpoint',N'IssuerText') IS NULL ALTER TABLE app.ResidentTouchpoint ADD IssuerText NVARCHAR(60) NULL;
IF COL_LENGTH(N'app.ResidentTouchpoint',N'RelevantUntilDate') IS NULL ALTER TABLE app.ResidentTouchpoint ADD RelevantUntilDate DATE NULL;
IF COL_LENGTH(N'app.ResidentTouchpoint',N'RelevantUntilOffsetDays') IS NULL ALTER TABLE app.ResidentTouchpoint ADD RelevantUntilOffsetDays INT NULL;
IF COL_LENGTH(N'app.ResidentTouchpoint',N'ReplacedByTouchpointKey') IS NULL ALTER TABLE app.ResidentTouchpoint ADD ReplacedByTouchpointKey BIGINT NULL CONSTRAINT FK_ResidentTouchpoint_ReplacedBy REFERENCES app.ResidentTouchpoint(ResidentTouchpointKey);
GO
IF OBJECT_ID(N'app.ResidentRequestNote',N'U') IS NULL CREATE TABLE app.ResidentRequestNote(
 ResidentRequestNoteKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentRequestKey BIGINT NOT NULL,
 AuthorCode NVARCHAR(10) NOT NULL, KindCode NVARCHAR(10) NOT NULL, NoteText NVARCHAR(300) NOT NULL, CreatedDate DATE NULL, OffsetDays INT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_ResidentRequestNote_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentRequestNote_Request FOREIGN KEY(ResidentRequestKey) REFERENCES app.ResidentRequest(ResidentRequestKey),
 CONSTRAINT CK_ResidentRequestNote_Who CHECK((AuthorCode=N'RESIDENT' AND KindCode IN(N'CLARIFY',N'FOLLOW_UP')) OR (AuthorCode=N'TEAM' AND KindCode=N'REPLY')),
 CONSTRAINT CK_ResidentRequestNote_When CHECK((CreatedDate IS NOT NULL AND OffsetDays IS NULL) OR (CreatedDate IS NULL AND OffsetDays IS NOT NULL)));
IF OBJECT_ID(N'app.ResidentRecoveryCase',N'U') IS NULL CREATE TABLE app.ResidentRecoveryCase(
 ResidentRecoveryCaseKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentRequestKey BIGINT NOT NULL,
 ReasonText NVARCHAR(200) NOT NULL, StatusCode NVARCHAR(10) NOT NULL, ReplyText NVARCHAR(300) NULL, OpenedDate DATE NOT NULL, ClosedDate DATE NULL,
 CONSTRAINT UQ_ResidentRecoveryCase_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ResidentRecoveryCase_Request UNIQUE(ResidentRequestKey),
 CONSTRAINT FK_ResidentRecoveryCase_Request FOREIGN KEY(ResidentRequestKey) REFERENCES app.ResidentRequest(ResidentRequestKey),
 CONSTRAINT CK_ResidentRecoveryCase_Status CHECK(StatusCode IN(N'OPEN',N'CLOSED')));
IF OBJECT_ID(N'app.ResidentPackageIssue',N'U') IS NULL CREATE TABLE app.ResidentPackageIssue(
 ResidentPackageIssueKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentPackageKey BIGINT NOT NULL,
 IssueCode NVARCHAR(12) NOT NULL, NoteText NVARCHAR(200) NULL, StatusCode NVARCHAR(10) NOT NULL, ReplyText NVARCHAR(300) NULL, ReportedDate DATE NOT NULL,
 CONSTRAINT UQ_ResidentPackageIssue_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentPackageIssue_Package FOREIGN KEY(ResidentPackageKey) REFERENCES app.ResidentPackage(ResidentPackageKey),
 CONSTRAINT CK_ResidentPackageIssue_Code CHECK(IssueCode IN(N'MISSING',N'DAMAGED',N'MISDELIVERED')),
 CONSTRAINT CK_ResidentPackageIssue_Status CHECK(StatusCode IN(N'OPEN',N'RESOLVED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ResidentPackageIssue_Open' AND object_id=OBJECT_ID(N'app.ResidentPackageIssue'))
 CREATE UNIQUE INDEX UX_ResidentPackageIssue_Open ON app.ResidentPackageIssue(ResidentPackageKey) WHERE StatusCode=N'OPEN';
IF OBJECT_ID(N'app.AmenityWaitlist',N'U') IS NULL CREATE TABLE app.AmenityWaitlist(
 AmenityWaitlistKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentProfileKey BIGINT NOT NULL, AmenityKey BIGINT NOT NULL,
 BookDate DATE NOT NULL, StartMinute INT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_AmenityWaitlist_PublicId UNIQUE(PublicId), CONSTRAINT UQ_AmenityWaitlist_Slot UNIQUE(ResidentProfileKey,AmenityKey,BookDate,StartMinute),
 CONSTRAINT FK_AmenityWaitlist_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_AmenityWaitlist_Amenity FOREIGN KEY(AmenityKey) REFERENCES app.Amenity(AmenityKey),
 CONSTRAINT CK_AmenityWaitlist_Start CHECK(StartMinute BETWEEN 0 AND 1439));
IF OBJECT_ID(N'app.ResidentEventInterest',N'U') IS NULL CREATE TABLE app.ResidentEventInterest(
 ResidentEventInterestKey BIGINT IDENTITY PRIMARY KEY, ResidentProfileKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL,
 CONSTRAINT UQ_ResidentEventInterest UNIQUE(ResidentProfileKey,KindCode),
 CONSTRAINT FK_ResidentEventInterest_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT CK_ResidentEventInterest_Kind CHECK(KindCode IN(N'SOCIAL',N'STUDY',N'WELLNESS',N'CULTURE',N'FOOD')));
GO
/* LVP3: the roommate's side of a household. A member who has left has ExitedAtUtc set and reaches nothing from then on. A share is what a resident chose to show the household: one
   repair request, their arrival slot, or one amenity booking with a named participant. Tasks, notes, observations and arrival plans belong to members. Nothing here holds a balance,
   lease, message or photo file. Rows are reached only through the signed-in member. */
IF COL_LENGTH(N'app.HouseholdMember',N'ExitedAtUtc') IS NULL ALTER TABLE app.HouseholdMember ADD ExitedAtUtc DATETIME2(3) NULL;
GO
IF OBJECT_ID(N'app.HouseholdShare',N'U') IS NULL CREATE TABLE app.HouseholdShare(
 HouseholdShareKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentHouseholdKey BIGINT NOT NULL, ByMemberKey BIGINT NOT NULL,
 KindCode NVARCHAR(8) NOT NULL, ResidentRequestKey BIGINT NULL, AmenityBookingKey BIGINT NULL, ParticipantMemberKey BIGINT NULL, ReplyCode NVARCHAR(10) NULL, RevokedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_HouseholdShare_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_HouseholdShare_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdShare_Member FOREIGN KEY(ByMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT FK_HouseholdShare_Participant FOREIGN KEY(ParticipantMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT FK_HouseholdShare_Request FOREIGN KEY(ResidentRequestKey) REFERENCES app.ResidentRequest(ResidentRequestKey),
 CONSTRAINT FK_HouseholdShare_Booking FOREIGN KEY(AmenityBookingKey) REFERENCES app.AmenityBooking(AmenityBookingKey),
 CONSTRAINT CK_HouseholdShare_Kind CHECK((KindCode=N'REQUEST' AND ResidentRequestKey IS NOT NULL) OR KindCode=N'ARRIVAL' OR (KindCode=N'BOOKING' AND AmenityBookingKey IS NOT NULL AND ParticipantMemberKey IS NOT NULL)),
 CONSTRAINT CK_HouseholdShare_Reply CHECK(ReplyCode IS NULL OR ReplyCode IN(N'COMING',N'NOT_COMING')));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdShare_Household' AND object_id=OBJECT_ID(N'app.HouseholdShare')) CREATE INDEX IX_HouseholdShare_Household ON app.HouseholdShare(ResidentHouseholdKey);
GO
IF OBJECT_ID(N'app.HouseholdTask',N'U') IS NULL CREATE TABLE app.HouseholdTask(
 HouseholdTaskKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ResidentHouseholdKey BIGINT NOT NULL, CreatorMemberKey BIGINT NOT NULL, AssigneeMemberKey BIGINT NULL,
 TitleText NVARCHAR(80) NOT NULL, IsPrivate BIT NOT NULL DEFAULT(0), DueDate DATE NULL, OffsetDays INT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_HouseholdTask_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_HouseholdTask_Household FOREIGN KEY(ResidentHouseholdKey) REFERENCES app.ResidentHousehold(ResidentHouseholdKey),
 CONSTRAINT FK_HouseholdTask_Creator FOREIGN KEY(CreatorMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT FK_HouseholdTask_Assignee FOREIGN KEY(AssigneeMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdTask_Household' AND object_id=OBJECT_ID(N'app.HouseholdTask')) CREATE INDEX IX_HouseholdTask_Household ON app.HouseholdTask(ResidentHouseholdKey);
GO
IF OBJECT_ID(N'app.HouseholdTaskNote',N'U') IS NULL CREATE TABLE app.HouseholdTaskNote(
 HouseholdTaskNoteKey BIGINT IDENTITY PRIMARY KEY, HouseholdTaskKey BIGINT NOT NULL, HouseholdMemberKey BIGINT NOT NULL, NoteText NVARCHAR(300) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT FK_HouseholdTaskNote_Task FOREIGN KEY(HouseholdTaskKey) REFERENCES app.HouseholdTask(HouseholdTaskKey),
 CONSTRAINT FK_HouseholdTaskNote_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdTaskNote_Task' AND object_id=OBJECT_ID(N'app.HouseholdTaskNote')) CREATE INDEX IX_HouseholdTaskNote_Task ON app.HouseholdTaskNote(HouseholdTaskKey);
GO
IF OBJECT_ID(N'app.HouseholdObservation',N'U') IS NULL CREATE TABLE app.HouseholdObservation(
 HouseholdObservationKey BIGINT IDENTITY PRIMARY KEY, HouseholdMemberKey BIGINT NOT NULL, AreaCode NVARCHAR(30) NOT NULL, ConditionCode NVARCHAR(8) NOT NULL, NoteText NVARCHAR(200) NULL, PhotoCode NVARCHAR(30) NULL,
 UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_HouseholdObservation UNIQUE(HouseholdMemberKey,AreaCode),
 CONSTRAINT FK_HouseholdObservation_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdObservation_Condition CHECK(ConditionCode IN(N'OK',N'DEFECT')));
GO
IF OBJECT_ID(N'app.HouseholdArrival',N'U') IS NULL CREATE TABLE app.HouseholdArrival(
 HouseholdArrivalKey BIGINT IDENTITY PRIMARY KEY, HouseholdMemberKey BIGINT NOT NULL, ArrivalDate DATE NOT NULL, WindowCode NVARCHAR(10) NOT NULL, Shared BIT NOT NULL,
 CONSTRAINT UQ_HouseholdArrival_Member UNIQUE(HouseholdMemberKey),
 CONSTRAINT FK_HouseholdArrival_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey),
 CONSTRAINT CK_HouseholdArrival_Window CHECK(WindowCode IN(N'MORNING',N'AFTERNOON',N'EVENING')));
GO
IF OBJECT_ID(N'app.HouseholdAccessLog',N'U') IS NULL CREATE TABLE app.HouseholdAccessLog(
 HouseholdAccessLogKey BIGINT IDENTITY PRIMARY KEY, HouseholdMemberKey BIGINT NOT NULL, ActionCode NVARCHAR(20) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_HouseholdAccessLog_Member FOREIGN KEY(HouseholdMemberKey) REFERENCES app.HouseholdMember(HouseholdMemberKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HouseholdAccessLog_Member' AND object_id=OBJECT_ID(N'app.HouseholdAccessLog')) CREATE INDEX IX_HouseholdAccessLog_Member ON app.HouseholdAccessLog(HouseholdMemberKey,OccurredAtUtc);
GO
/* CAMPUS LIVING (LVP4): the front desk (docs/campus-living-personas-plan.md). Everything is scoped to a property, reached through the desk account's own assignment (app.fnAllowedProperty). A resident
   is shown as a preferred name and a unit; lookups are logged. PublicId on ResidentProfile is how the desk names the resident it has just looked up. */
IF COL_LENGTH(N'app.ResidentProfile',N'PublicId') IS NULL ALTER TABLE app.ResidentProfile ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ResidentProfile_PublicId DEFAULT NEWID();
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ResidentProfile_PublicId' AND object_id=OBJECT_ID(N'app.ResidentProfile')) CREATE UNIQUE INDEX UX_ResidentProfile_PublicId ON app.ResidentProfile(PublicId);
GO
IF COL_LENGTH(N'app.ResidentPackage',N'LabelReference') IS NULL ALTER TABLE app.ResidentPackage ADD LabelReference NVARCHAR(20) NULL;
IF COL_LENGTH(N'app.AmenityBooking',N'ReleasedAtUtc') IS NULL ALTER TABLE app.AmenityBooking ADD ReleasedAtUtc DATETIME2(3) NULL;
GO
IF OBJECT_ID(N'app.DeskCallback',N'U') IS NULL CREATE TABLE app.DeskCallback(
 DeskCallbackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, ResidentProfileKey BIGINT NOT NULL,
 TopicCode NVARCHAR(12) NOT NULL, MethodCode NVARCHAR(10) NOT NULL, UrgencyCode NVARCHAR(10) NOT NULL, WindowCode NVARCHAR(10) NOT NULL, StateCode NVARCHAR(10) NOT NULL, OwnerUserKey BIGINT NOT NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, FirstAttemptedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_DeskCallback_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DeskCallback_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DeskCallback_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_DeskCallback_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DeskCallback_State CHECK(StateCode IN(N'OPEN',N'ATTEMPTED',N'COMPLETED',N'ESCALATED')));
IF OBJECT_ID(N'app.DeskQuestion',N'U') IS NULL CREATE TABLE app.DeskQuestion(
 DeskQuestionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, CategoryCode NVARCHAR(12) NOT NULL, SummaryText NVARCHAR(100) NULL,
 ResidentProfileKey BIGINT NULL, ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_DeskQuestion_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DeskQuestion_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DeskQuestion_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey),
 CONSTRAINT FK_DeskQuestion_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DeskQuestion_Sensitive CHECK(CategoryCode NOT IN(N'SAFETY',N'BILLING') OR SummaryText IS NULL));
IF OBJECT_ID(N'app.DeskGuestArrival',N'U') IS NULL CREATE TABLE app.DeskGuestArrival(
 DeskGuestArrivalKey BIGINT IDENTITY PRIMARY KEY, GuestPassKey BIGINT NOT NULL, ByUserKey BIGINT NOT NULL, ArrivedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_DeskGuestArrival_Pass UNIQUE(GuestPassKey),
 CONSTRAINT FK_DeskGuestArrival_Pass FOREIGN KEY(GuestPassKey) REFERENCES app.GuestPass(GuestPassKey),
 CONSTRAINT FK_DeskGuestArrival_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.DeskNoticeFlag',N'U') IS NULL CREATE TABLE app.DeskNoticeFlag(
 DeskNoticeFlagKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, PropertyAnnouncementKey BIGINT NULL, KindCode NVARCHAR(13) NOT NULL, NoteText NVARCHAR(200) NOT NULL,
 ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_DeskNoticeFlag_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DeskNoticeFlag_Notice FOREIGN KEY(PropertyAnnouncementKey) REFERENCES app.PropertyAnnouncement(PropertyAnnouncementKey),
 CONSTRAINT FK_DeskNoticeFlag_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DeskNoticeFlag_Kind CHECK(KindCode IN(N'MISSING',N'CONTRADICTORY')));
IF OBJECT_ID(N'app.DeskHandoff',N'U') IS NULL CREATE TABLE app.DeskHandoff(
 DeskHandoffKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, PriorityCode NVARCHAR(8) NOT NULL, BodyText NVARCHAR(300) NOT NULL,
 FromUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, AcknowledgedByUserKey BIGINT NULL, AcknowledgedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_DeskHandoff_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DeskHandoff_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DeskHandoff_From FOREIGN KEY(FromUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DeskHandoff_Ack FOREIGN KEY(AcknowledgedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DeskHandoff_Priority CHECK(PriorityCode IN(N'NORMAL',N'HIGH')),
 CONSTRAINT CK_DeskHandoff_Ack CHECK(AcknowledgedByUserKey IS NULL OR AcknowledgedByUserKey<>FromUserKey));
IF OBJECT_ID(N'app.DeskAccessLog',N'U') IS NULL CREATE TABLE app.DeskAccessLog(
 DeskAccessLogKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ActionCode NVARCHAR(20) NOT NULL, OccurredAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_DeskAccessLog_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DeskAccessLog_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DeskCallback_Property' AND object_id=OBJECT_ID(N'app.DeskCallback')) CREATE INDEX IX_DeskCallback_Property ON app.DeskCallback(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DeskQuestion_Property' AND object_id=OBJECT_ID(N'app.DeskQuestion')) CREATE INDEX IX_DeskQuestion_Property ON app.DeskQuestion(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DeskHandoff_Property' AND object_id=OBJECT_ID(N'app.DeskHandoff')) CREATE INDEX IX_DeskHandoff_Property ON app.DeskHandoff(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DeskAccessLog_User' AND object_id=OBJECT_ID(N'app.DeskAccessLog')) CREATE INDEX IX_DeskAccessLog_User ON app.DeskAccessLog(AppUserKey,OccurredAtUtc);
GO
/* CAMPUS LIVING (LVP5): the community assistant (docs/campus-living-personas-plan.md). Everything is scoped to the property of a current appointment. A concern keeps no free text, an announcement is
   never sent, and attendance is only ever shown as a count. */
IF OBJECT_ID(N'app.StaffAppointment',N'U') IS NULL CREATE TABLE app.StaffAppointment(
 StaffAppointmentKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, StartDate DATE NOT NULL, EndDate DATE NULL, EndOffsetDays INT NULL,
 CONSTRAINT UQ_StaffAppointment_User UNIQUE(AppUserKey),
 CONSTRAINT FK_StaffAppointment_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_StaffAppointment_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_StaffAppointment_End CHECK((EndDate IS NOT NULL AND EndOffsetDays IS NULL) OR (EndDate IS NULL AND EndOffsetDays IS NOT NULL)));
IF OBJECT_ID(N'app.StaffShift',N'U') IS NULL CREATE TABLE app.StaffShift(
 StaffShiftKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AppUserKey BIGINT NULL, StaffName NVARCHAR(60) NOT NULL,
 ShiftDate DATE NULL, OffsetDays INT NULL, StartMinute INT NOT NULL, EndMinute INT NOT NULL, RoleText NVARCHAR(60) NOT NULL, AcknowledgedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_StaffShift_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_StaffShift_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_StaffShift_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_StaffShift_When CHECK((ShiftDate IS NOT NULL AND OffsetDays IS NULL) OR (ShiftDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_StaffShift_Time CHECK(StartMinute BETWEEN 0 AND 1439 AND EndMinute BETWEEN 1 AND 1440 AND EndMinute>StartMinute));
IF OBJECT_ID(N'app.StaffShiftRequest',N'U') IS NULL CREATE TABLE app.StaffShiftRequest(
 StaffShiftRequestKey BIGINT IDENTITY PRIMARY KEY, StaffShiftKey BIGINT NOT NULL, KindCode NVARCHAR(8) NOT NULL, NoteText NVARCHAR(200) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_StaffShiftRequest_Shift UNIQUE(StaffShiftKey),
 CONSTRAINT FK_StaffShiftRequest_Shift FOREIGN KEY(StaffShiftKey) REFERENCES app.StaffShift(StaffShiftKey),
 CONSTRAINT CK_StaffShiftRequest_Kind CHECK(KindCode IN(N'SWAP',N'ABSENCE')));
IF OBJECT_ID(N'app.StaffDuty',N'U') IS NULL CREATE TABLE app.StaffDuty(
 StaffDutyKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AssigneeUserKey BIGINT NOT NULL,
 Title NVARCHAR(80) NOT NULL, PurposeText NVARCHAR(200) NOT NULL, PlaceText NVARCHAR(40) NOT NULL, DueDate DATE NULL, OffsetDays INT NULL, DueMinute INT NOT NULL,
 SafetyText NVARCHAR(200) NOT NULL, EscalationText NVARCHAR(200) NOT NULL, EvidenceRequired BIT NOT NULL DEFAULT(0), CourseCode NVARCHAR(20) NULL, StateCode NVARCHAR(10) NOT NULL,
 EvidenceRef NVARCHAR(20) NULL, EscalationNote NVARCHAR(200) NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_StaffDuty_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_StaffDuty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_StaffDuty_User FOREIGN KEY(AssigneeUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_StaffDuty_When CHECK((DueDate IS NOT NULL AND OffsetDays IS NULL) OR (DueDate IS NULL AND OffsetDays IS NOT NULL)),
 CONSTRAINT CK_StaffDuty_State CHECK(StateCode IN(N'OPEN',N'DONE',N'ESCALATED')));
IF OBJECT_ID(N'app.StaffDutyStep',N'U') IS NULL CREATE TABLE app.StaffDutyStep(
 StaffDutyStepKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), StaffDutyKey BIGINT NOT NULL, StepNo INT NOT NULL, StepText NVARCHAR(120) NOT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_StaffDutyStep_PublicId UNIQUE(PublicId), CONSTRAINT UQ_StaffDutyStep_No UNIQUE(StaffDutyKey,StepNo),
 CONSTRAINT FK_StaffDutyStep_Duty FOREIGN KEY(StaffDutyKey) REFERENCES app.StaffDuty(StaffDutyKey));
IF OBJECT_ID(N'app.StaffTraining',N'U') IS NULL CREATE TABLE app.StaffTraining(
 StaffTrainingKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, CourseCode NVARCHAR(20) NOT NULL, CourseVersion NVARCHAR(10) NOT NULL,
 CompletedDate DATE NULL, CompletedOffsetDays INT NULL, ExpiresDate DATE NULL, ExpiresOffsetDays INT NULL, ValidatedByText NVARCHAR(60) NULL,
 CONSTRAINT UQ_StaffTraining_Course UNIQUE(AppUserKey,CourseCode),
 CONSTRAINT FK_StaffTraining_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.StaffEventStep',N'U') IS NULL CREATE TABLE app.StaffEventStep(
 StaffEventStepKey BIGINT IDENTITY PRIMARY KEY, CommunityEventKey BIGINT NOT NULL, StepCode NVARCHAR(12) NOT NULL, ByUserKey BIGINT NOT NULL, DoneAtUtc DATETIME2(3) NOT NULL, ExceptionText NVARCHAR(200) NULL,
 CONSTRAINT UQ_StaffEventStep UNIQUE(CommunityEventKey,StepCode),
 CONSTRAINT FK_StaffEventStep_Event FOREIGN KEY(CommunityEventKey) REFERENCES app.CommunityEvent(CommunityEventKey),
 CONSTRAINT FK_StaffEventStep_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.EventCheckInCode',N'U') IS NULL CREATE TABLE app.EventCheckInCode(
 EventCheckInCodeKey BIGINT IDENTITY PRIMARY KEY, CommunityEventKey BIGINT NOT NULL, CodeText NVARCHAR(8) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, ByUserKey BIGINT NOT NULL,
 CONSTRAINT UQ_EventCheckInCode_Event UNIQUE(CommunityEventKey),
 CONSTRAINT FK_EventCheckInCode_Event FOREIGN KEY(CommunityEventKey) REFERENCES app.CommunityEvent(CommunityEventKey),
 CONSTRAINT FK_EventCheckInCode_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.EventAttendance',N'U') IS NULL CREATE TABLE app.EventAttendance(
 EventAttendanceKey BIGINT IDENTITY PRIMARY KEY, CommunityEventKey BIGINT NOT NULL, ResidentProfileKey BIGINT NOT NULL, CheckedInAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_EventAttendance UNIQUE(CommunityEventKey,ResidentProfileKey),
 CONSTRAINT FK_EventAttendance_Event FOREIGN KEY(CommunityEventKey) REFERENCES app.CommunityEvent(CommunityEventKey),
 CONSTRAINT FK_EventAttendance_Profile FOREIGN KEY(ResidentProfileKey) REFERENCES app.ResidentProfile(ResidentProfileKey));
IF OBJECT_ID(N'app.CommonAreaInspection',N'U') IS NULL CREATE TABLE app.CommonAreaInspection(
 CommonAreaInspectionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, ByUserKey BIGINT NOT NULL, AreaCode NVARCHAR(12) NOT NULL, ListVersion INT NOT NULL,
 PassedCodes NVARCHAR(200) NOT NULL, FailedCodes NVARCHAR(200) NOT NULL, NoteText NVARCHAR(200) NULL, PhotoCode NVARCHAR(30) NULL, FiledRef NVARCHAR(12) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CommonAreaInspection_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CommonAreaInspection_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CommonAreaInspection_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.StaffAnnouncement',N'U') IS NULL CREATE TABLE app.StaffAnnouncement(
 StaffAnnouncementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, ByUserKey BIGINT NOT NULL, TemplateCode NVARCHAR(20) NOT NULL, AudienceCode NVARCHAR(10) NOT NULL,
 Title NVARCHAR(80) NOT NULL, BodyText NVARCHAR(400) NOT NULL, StateCode NVARCHAR(10) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_StaffAnnouncement_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_StaffAnnouncement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_StaffAnnouncement_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_StaffAnnouncement_State CHECK(StateCode IN(N'PENDING',N'APPROVED',N'RETURNED')));
IF OBJECT_ID(N'app.ConcernRoute',N'U') IS NULL CREATE TABLE app.ConcernRoute(
 ConcernRouteKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, ByUserKey BIGINT NOT NULL, CategoryCode NVARCHAR(12) NOT NULL, PlaceCode NVARCHAR(12) NOT NULL,
 UrgencyCode NVARCHAR(8) NOT NULL, Danger BIT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ConcernRoute_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ConcernRoute_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ConcernRoute_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_StaffShift_Property' AND object_id=OBJECT_ID(N'app.StaffShift')) CREATE INDEX IX_StaffShift_Property ON app.StaffShift(PropertyKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_StaffDuty_Assignee' AND object_id=OBJECT_ID(N'app.StaffDuty')) CREATE INDEX IX_StaffDuty_Assignee ON app.StaffDuty(AssigneeUserKey);
GO
/* CAMPUS LIVING (LVP6): the community manager (docs/campus-living-personas-plan.md). Everything is scoped to one of the manager's own properties. Measures and patterns are counts; small groups are not shown. */
IF OBJECT_ID(N'app.ServiceDirectoryEntry',N'U') IS NULL CREATE TABLE app.ServiceDirectoryEntry(
 ServiceDirectoryEntryKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, Title NVARCHAR(80) NOT NULL, DetailText NVARCHAR(200) NOT NULL,
 OwnerText NVARCHAR(60) NOT NULL, EffectiveDate DATE NOT NULL, ReviewDate DATE NOT NULL, StateCode NVARCHAR(10) NOT NULL, ApprovedByUserKey BIGINT NULL, ApprovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_ServiceDirectoryEntry_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ServiceDirectoryEntry_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ServiceDirectoryEntry_User FOREIGN KEY(ApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ServiceDirectoryEntry_State CHECK(StateCode IN(N'DRAFT',N'APPROVED')),
 CONSTRAINT CK_ServiceDirectoryEntry_Review CHECK(ReviewDate>EffectiveDate));
IF OBJECT_ID(N'app.AmenityClosure',N'U') IS NULL CREATE TABLE app.AmenityClosure(
 AmenityClosureKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AmenityKey BIGINT NOT NULL, FromDate DATE NOT NULL, ToDate DATE NOT NULL, ReasonCode NVARCHAR(10) NOT NULL,
 ByUserKey BIGINT NOT NULL, EndedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_AmenityClosure_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AmenityClosure_Amenity FOREIGN KEY(AmenityKey) REFERENCES app.Amenity(AmenityKey),
 CONSTRAINT FK_AmenityClosure_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_AmenityClosure_Dates CHECK(ToDate>=FromDate));
IF OBJECT_ID(N'app.ManagerPulse',N'U') IS NULL CREATE TABLE app.ManagerPulse(
 ManagerPulseKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, TemplateCode NVARCHAR(40) NOT NULL, QuestionText NVARCHAR(120) NOT NULL,
 ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ManagerPulse_PublicId UNIQUE(PublicId), CONSTRAINT UQ_ManagerPulse_Template UNIQUE(TemplateCode),
 CONSTRAINT FK_ManagerPulse_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ManagerPulse_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.LifecycleRulePause',N'U') IS NULL CREATE TABLE app.LifecycleRulePause(
 LifecycleRulePauseKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, RuleCode NVARCHAR(10) NOT NULL, ByUserKey BIGINT NOT NULL,
 CONSTRAINT UQ_LifecycleRulePause UNIQUE(PropertyKey,RuleCode),
 CONSTRAINT FK_LifecycleRulePause_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_LifecycleRulePause_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.FindingHandoff',N'U') IS NULL CREATE TABLE app.FindingHandoff(
 FindingHandoffKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, FindingCode NVARCHAR(40) NOT NULL, OwnerCode NVARCHAR(12) NOT NULL, ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_FindingHandoff UNIQUE(PropertyKey,FindingCode),
 CONSTRAINT FK_FindingHandoff_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_FindingHandoff_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.YouSaidUpdate',N'U') IS NULL CREATE TABLE app.YouSaidUpdate(
 YouSaidUpdateKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, YouSaidText NVARCHAR(200) NOT NULL, WeDidText NVARCHAR(200) NOT NULL,
 ActionKind NVARCHAR(10) NOT NULL, ActionPublicId UNIQUEIDENTIFIER NOT NULL, StateCode NVARCHAR(10) NOT NULL, ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_YouSaidUpdate_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_YouSaidUpdate_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_YouSaidUpdate_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_YouSaidUpdate_Kind CHECK(ActionKind IN(N'RECOVERY',N'DUTY')),
 CONSTRAINT CK_YouSaidUpdate_State CHECK(StateCode IN(N'DRAFT',N'PUBLISHED')));
IF COL_LENGTH(N'app.StaffShiftRequest',N'DecisionCode') IS NULL ALTER TABLE app.StaffShiftRequest ADD DecisionCode NVARCHAR(10) NULL, DecidedByUserKey BIGINT NULL CONSTRAINT FK_StaffShiftRequest_Decider REFERENCES app.AppUser(AppUserKey), DecidedAtUtc DATETIME2(3) NULL;
GO
/* Audit lookups by time, by what was touched and by who. */
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AuditEvent_Time' AND object_id=OBJECT_ID(N'audit.AuditEvent')) CREATE INDEX IX_AuditEvent_Time ON audit.AuditEvent(OccurredAtUtc DESC);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AuditEvent_Resource' AND object_id=OBJECT_ID(N'audit.AuditEvent')) CREATE INDEX IX_AuditEvent_Resource ON audit.AuditEvent(ResourceTypeCode,ResourcePublicId,EventTypeCode,OccurredAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AuditEvent_Actor' AND object_id=OBJECT_ID(N'audit.AuditEvent')) CREATE INDEX IX_AuditEvent_Actor ON audit.AuditEvent(ActorSubject,OccurredAtUtc);
GO
/* RESPONSIBILITY (collaboration C0, docs/collaboration-c0-plan.md). Who answers for a duty at a place, and who owns each exception. Responsibility never grants access:
   the functions below only choose among people who already see the property. A change ends the current row and adds one, so the history stays. */
IF OBJECT_ID(N'app.Responsibility',N'U') IS NULL CREATE TABLE app.Responsibility(
 ResponsibilityKey BIGINT IDENTITY PRIMARY KEY, DutyCode NVARCHAR(20) NOT NULL, ScopeTypeCode NVARCHAR(12) NOT NULL,
 PropertyKey BIGINT NULL, RegionKey BIGINT NULL, OrganizationKey BIGINT NULL, PrimaryUserKey BIGINT NOT NULL, BackupUserKey BIGINT NULL,
 EffectiveStartUtc DATETIME2(3) NOT NULL, EffectiveEndUtc DATETIME2(3) NULL, ChangedByUserKey BIGINT NULL,
 CONSTRAINT FK_Responsibility_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Responsibility_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_Responsibility_Organization FOREIGN KEY(OrganizationKey) REFERENCES dw.DimOrganization(OrganizationKey),
 CONSTRAINT FK_Responsibility_Primary FOREIGN KEY(PrimaryUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Responsibility_Backup FOREIGN KEY(BackupUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Responsibility_ChangedBy FOREIGN KEY(ChangedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Responsibility_Duty CHECK(DutyCode IN(N'LEASING',N'RENEWALS',N'TURNS',N'MAINTENANCE',N'COLLECTIONS',N'FRONT_DESK',N'COMMUNITY',N'VENDOR',N'UTILITIES',N'CLOSE',N'SAFETY',N'DATA',N'PARTNER',N'PROJECT',N'GENERAL')),
 CONSTRAINT CK_Responsibility_Scope CHECK((ScopeTypeCode=N'PROPERTY' AND PropertyKey IS NOT NULL AND RegionKey IS NULL AND OrganizationKey IS NULL)
   OR (ScopeTypeCode=N'REGION' AND RegionKey IS NOT NULL AND PropertyKey IS NULL AND OrganizationKey IS NULL)
   OR (ScopeTypeCode=N'ORGANIZATION' AND OrganizationKey IS NOT NULL AND PropertyKey IS NULL AND RegionKey IS NULL)),
 CONSTRAINT CK_Responsibility_Backup CHECK(BackupUserKey IS NULL OR BackupUserKey<>PrimaryUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Responsibility_Property' AND object_id=OBJECT_ID(N'app.Responsibility')) CREATE UNIQUE INDEX UX_Responsibility_Property ON app.Responsibility(PropertyKey,DutyCode) WHERE PropertyKey IS NOT NULL AND EffectiveEndUtc IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Responsibility_Region' AND object_id=OBJECT_ID(N'app.Responsibility')) CREATE UNIQUE INDEX UX_Responsibility_Region ON app.Responsibility(RegionKey,DutyCode) WHERE RegionKey IS NOT NULL AND EffectiveEndUtc IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Responsibility_Organization' AND object_id=OBJECT_ID(N'app.Responsibility')) CREATE UNIQUE INDEX UX_Responsibility_Organization ON app.Responsibility(OrganizationKey,DutyCode) WHERE OrganizationKey IS NOT NULL AND EffectiveEndUtc IS NULL;
GO
IF OBJECT_ID(N'app.ExceptionAssignment',N'U') IS NULL CREATE TABLE app.ExceptionAssignment(
 ExceptionAssignmentKey BIGINT IDENTITY PRIMARY KEY, ExceptionKey BIGINT NOT NULL, OwnerUserKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NOT NULL, SourceCode NVARCHAR(12) NOT NULL,
 ReasonText NVARCHAR(300) NULL, AssignedByUserKey BIGINT NULL, AssignedAtUtc DATETIME2(3) NOT NULL, AcknowledgedAtUtc DATETIME2(3) NULL, EndedAtUtc DATETIME2(3) NULL, EndCode NVARCHAR(12) NULL,
 CONSTRAINT FK_ExceptionAssignment_Exception FOREIGN KEY(ExceptionKey) REFERENCES app.Exception(ExceptionKey),
 CONSTRAINT FK_ExceptionAssignment_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ExceptionAssignment_By FOREIGN KEY(AssignedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ExceptionAssignment_Source CHECK(SourceCode IN(N'ROUTED',N'TAKEN',N'REASSIGNED',N'RETURNED',N'ESCALATED')),
 CONSTRAINT CK_ExceptionAssignment_End CHECK((EndedAtUtc IS NULL AND EndCode IS NULL) OR (EndedAtUtc IS NOT NULL AND EndCode IN(N'REASSIGNED',N'NOT_MINE',N'MISSED'))));
/* C1 adds the passing on of a missed response time: an existing table gets the wider checks. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ExceptionAssignment_Source' AND definition NOT LIKE N'%ESCALATED%')
 ALTER TABLE app.ExceptionAssignment DROP CONSTRAINT CK_ExceptionAssignment_Source, CK_ExceptionAssignment_End;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ExceptionAssignment_Source')
 ALTER TABLE app.ExceptionAssignment ADD CONSTRAINT CK_ExceptionAssignment_Source CHECK(SourceCode IN(N'ROUTED',N'TAKEN',N'REASSIGNED',N'RETURNED',N'ESCALATED')),
  CONSTRAINT CK_ExceptionAssignment_End CHECK((EndedAtUtc IS NULL AND EndCode IS NULL) OR (EndedAtUtc IS NOT NULL AND EndCode IN(N'REASSIGNED',N'NOT_MINE',N'MISSED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_ExceptionAssignment_Current' AND object_id=OBJECT_ID(N'app.ExceptionAssignment')) CREATE UNIQUE INDEX UX_ExceptionAssignment_Current ON app.ExceptionAssignment(ExceptionKey) WHERE EndedAtUtc IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ExceptionAssignment_Owner' AND object_id=OBJECT_ID(N'app.ExceptionAssignment')) CREATE INDEX IX_ExceptionAssignment_Owner ON app.ExceptionAssignment(OwnerUserKey,EndedAtUtc);
GO
/* The people in line for a duty at a property, best first: property, then region, then organization; primary before backup. Only active people who can open an exception (PORTFOLIO.READ) and see the property. */
CREATE OR ALTER FUNCTION app.fnDutyCandidates(@PropertyKey BIGINT,@DutyCode NVARCHAR(20),@AsOfUtc DATETIME2(3))
RETURNS TABLE AS RETURN
 SELECT u.AppUserKey, CAST(s.LevelRank*2+v.BackupRank AS INT) AS CandidateRank, r.ScopeTypeCode, CAST(v.BackupRank AS BIT) AS IsBackup
 FROM dw.DimProperty p
 JOIN dw.DimRegion g ON g.RegionKey=p.RegionKey
 JOIN app.Responsibility r ON r.DutyCode=@DutyCode AND r.EffectiveStartUtc<=@AsOfUtc AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc>@AsOfUtc)
   AND (r.PropertyKey=p.PropertyKey OR r.RegionKey=g.RegionKey OR r.OrganizationKey IS NOT NULL)
 CROSS APPLY(VALUES(CASE r.ScopeTypeCode WHEN N'PROPERTY' THEN 0 WHEN N'REGION' THEN 1 ELSE 2 END))s(LevelRank)
 CROSS APPLY(VALUES(r.PrimaryUserKey,0),(r.BackupUserKey,1))v(UserKey,BackupRank)
 JOIN app.AppUser u ON u.AppUserKey=v.UserKey AND u.UserStatusCode=N'ACTIVE'
 WHERE p.PropertyKey=@PropertyKey AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,@AsOfUtc) a WHERE a.PropertyKey=p.PropertyKey)
   AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey=ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey=rp.PermissionKey AND pm.PermissionCode=N'PORTFOLIO.READ' WHERE ur.AppUserKey=u.AppUserKey AND ur.EffectiveStartUtc<=@AsOfUtc AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc>@AsOfUtc));
GO
/* DATABASE-SIDE CHECKS ADDED AFTER THE FIRST BASELINE (docs/sql-design-review.md, 3c and 2f). An approval is decided by someone other than the person who asked for it; the C# rules already say so
   (AccessRules.MayDecide, StageGates.MayDecide, PropertyStructure.MayDecideTarget, ReportApproval), and these make the table refuse it too, like CK_RateChange_SecondPerson. A snapshot's content is JSON. Adding a
   check validates the rows already there: if one breaks it, the script stops with the constraint's name. */
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_AccessDelegation_SecondPerson' AND parent_object_id=OBJECT_ID(N'app.AccessDelegation')) ALTER TABLE app.AccessDelegation ADD CONSTRAINT CK_AccessDelegation_SecondPerson CHECK(DecidedByUserKey IS NULL OR (DecidedByUserKey<>RequestedByUserKey AND DecidedByUserKey<>DelegateUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_PropertyAnnualTarget_SecondPerson' AND parent_object_id=OBJECT_ID(N'dw.PropertyAnnualTarget')) ALTER TABLE dw.PropertyAnnualTarget ADD CONSTRAINT CK_PropertyAnnualTarget_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>ProposedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ProjectStageGate_SecondPerson' AND parent_object_id=OBJECT_ID(N'app.ProjectStageGate')) ALTER TABLE app.ProjectStageGate ADD CONSTRAINT CK_ProjectStageGate_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_ConnectPackage_SecondPerson' AND parent_object_id=OBJECT_ID(N'app.ConnectPackage')) ALTER TABLE app.ConnectPackage ADD CONSTRAINT CK_ConnectPackage_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>CreatedByUserKey);
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_PageSnapshot_Json' AND parent_object_id=OBJECT_ID(N'app.PageSnapshot')) ALTER TABLE app.PageSnapshot ADD CONSTRAINT CK_PageSnapshot_Json CHECK(ISJSON(ContentJson)=1);
GO
/* COMMUNICATION HUB (collaboration C1, docs/collaboration-c1-plan.md). A business event is written once, in the same transaction as the change that caused it; comm.Delivery records who was
   told, on which channel and why. app.AppNotification stays the bell's table. Only the app list is real: every other channel is recorded as simulated and nothing leaves the app. */
IF OBJECT_ID(N'comm.Event',N'U') IS NULL CREATE TABLE comm.Event(
 EventKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), EventCode NVARCHAR(40) NOT NULL, EventVersion INT NOT NULL, SourceAppCode NVARCHAR(16) NOT NULL,
 SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NULL, PropertyKey BIGINT NULL, DutyCode NVARCHAR(20) NULL, SeverityCode NVARCHAR(20) NULL, AttentionCode NVARCHAR(8) NOT NULL,
 ActorUserKey BIGINT NULL, Title NVARCHAR(160) NOT NULL, Summary NVARCHAR(500) NOT NULL, TargetRoute NVARCHAR(300) NULL, DedupText NVARCHAR(160) NULL, OccurredAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CommEvent_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CommEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CommEvent_Actor FOREIGN KEY(ActorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CommEvent_Attention CHECK(AttentionCode IN(N'NOW',N'BY_DATE',N'INFO')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_CommEvent_Dedup' AND object_id=OBJECT_ID(N'comm.Event')) CREATE UNIQUE INDEX UX_CommEvent_Dedup ON comm.Event(DedupText) WHERE DedupText IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommEvent_Subject' AND object_id=OBJECT_ID(N'comm.Event')) CREATE INDEX IX_CommEvent_Subject ON comm.Event(SubjectTypeCode,SubjectPublicId);
IF OBJECT_ID(N'comm.Delivery',N'U') IS NULL CREATE TABLE comm.Delivery(
 DeliveryKey BIGINT IDENTITY PRIMARY KEY, EventKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, ChannelCode NVARCHAR(8) NOT NULL, OutcomeCode NVARCHAR(20) NOT NULL, IsSimulated BIT NOT NULL,
 ReasonCode NVARCHAR(20) NOT NULL, CoveringForUserKey BIGINT NULL, AppNotificationKey BIGINT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_CommDelivery_Event FOREIGN KEY(EventKey) REFERENCES comm.Event(EventKey),
 CONSTRAINT FK_CommDelivery_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CommDelivery_CoveringFor FOREIGN KEY(CoveringForUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CommDelivery_Notification FOREIGN KEY(AppNotificationKey) REFERENCES app.AppNotification(AppNotificationKey),
 CONSTRAINT CK_CommDelivery_Channel CHECK(ChannelCode IN(N'IN_APP',N'PUSH',N'SMS',N'EMAIL',N'SLACK')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommDelivery_Event' AND object_id=OBJECT_ID(N'comm.Delivery')) CREATE INDEX IX_CommDelivery_Event ON comm.Delivery(EventKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommDelivery_User' AND object_id=OBJECT_ID(N'comm.Delivery')) CREATE INDEX IX_CommDelivery_User ON comm.Delivery(AppUserKey,CreatedAtUtc DESC);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommDelivery_Notification' AND object_id=OBJECT_ID(N'comm.Delivery')) CREATE INDEX IX_CommDelivery_Notification ON comm.Delivery(AppNotificationKey) WHERE AppNotificationKey IS NOT NULL;
/* Staff choices for the outward channels, by event code or '*' for all. No row means the default (off). The app list cannot be turned off here. */
IF OBJECT_ID(N'comm.Preference',N'U') IS NULL CREATE TABLE comm.Preference(
 PreferenceKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(40) NOT NULL, ChannelCode NVARCHAR(8) NOT NULL, ModeCode NVARCHAR(8) NOT NULL,
 CONSTRAINT UQ_CommPreference UNIQUE(AppUserKey,KindCode,ChannelCode),
 CONSTRAINT FK_CommPreference_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CommPreference_Mode CHECK(ModeCode IN(N'NOW',N'DAILY',N'OFF')));
IF OBJECT_ID(N'comm.StaffSetting',N'U') IS NULL CREATE TABLE comm.StaffSetting(
 StaffSettingKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, QuietStartMinute SMALLINT NOT NULL, QuietEndMinute SMALLINT NOT NULL,
 CONSTRAINT UQ_CommStaffSetting UNIQUE(AppUserKey),
 CONSTRAINT FK_CommStaffSetting_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CommStaffSetting_Quiet CHECK(QuietStartMinute BETWEEN 0 AND 1439 AND QuietEndMinute BETWEEN 0 AND 1439));
/* The per-person cursor (LIV-03): a live hint may be missed, a row here is not. */
IF OBJECT_ID(N'comm.ChangeFeed',N'U') IS NULL CREATE TABLE comm.ChangeFeed(
 ChangeFeedKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_CommChangeFeed_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CommChangeFeed_User' AND object_id=OBJECT_ID(N'comm.ChangeFeed')) CREATE INDEX IX_CommChangeFeed_User ON comm.ChangeFeed(AppUserKey,ChangeFeedKey);
/* Kill switches (HUB-08). A row means off. */
IF OBJECT_ID(N'comm.Switch',N'U') IS NULL CREATE TABLE comm.Switch(
 SwitchKey BIGINT IDENTITY PRIMARY KEY, ScopeCode NVARCHAR(8) NOT NULL, TargetCode NVARCHAR(40) NOT NULL, ChangedByUserKey BIGINT NULL, ChangedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CommSwitch UNIQUE(ScopeCode,TargetCode),
 CONSTRAINT FK_CommSwitch_User FOREIGN KEY(ChangedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CommSwitch_Scope CHECK(ScopeCode IN(N'EVENT',N'CHANNEL',N'APP')));
/* Cover while away (MYW-05). Dates are business dates. */
IF OBJECT_ID(N'app.Absence',N'U') IS NULL CREATE TABLE app.Absence(
 AbsenceKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AppUserKey BIGINT NOT NULL, CoverUserKey BIGINT NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, CancelledAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Absence_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Absence_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Absence_Cover FOREIGN KEY(CoverUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Absence_Dates CHECK(EndDate>=StartDate),
 CONSTRAINT CK_Absence_Cover CHECK(CoverUserKey<>AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Absence_User' AND object_id=OBJECT_ID(N'app.Absence')) CREATE INDEX IX_Absence_User ON app.Absence(AppUserKey,EndDate);
/* Muting a record or place (ATT-03), and snoozing a row (MYW-03). */
IF OBJECT_ID(N'app.Mute',N'U') IS NULL CREATE TABLE app.Mute(
 MuteKey BIGINT IDENTITY PRIMARY KEY, AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(8) NOT NULL, SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NOT NULL,
 UntilUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_Mute UNIQUE(AppUserKey,KindCode,SubjectTypeCode,SubjectPublicId),
 CONSTRAINT FK_Mute_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Mute_Kind CHECK(KindCode IN(N'MUTE',N'SNOOZE')),
 CONSTRAINT CK_Mute_Snooze CHECK(KindCode<>N'SNOOZE' OR UntilUtc IS NOT NULL));
/* SLACK, SIMULATED (collaboration SL1, docs/collaboration-sl1-plan.md). The product's side of a Slack integration: the installation, which channels may receive what, the outbox and the
   message references. Slack identifiers are opaque text. No token is stored, only where it would be kept. The pretend Slack itself is the slacksim schema (db/slack-sim.sql). */
IF OBJECT_ID(N'comm.SlackInstallation',N'U') IS NULL CREATE TABLE comm.SlackInstallation(
 SlackInstallationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), WorkspaceRef NVARCHAR(64) NOT NULL, WorkspaceName NVARCHAR(128) NOT NULL, AppRef NVARCHAR(64) NOT NULL,
 ScopesText NVARCHAR(400) NOT NULL, TokenSecretRef NVARCHAR(200) NOT NULL, StatusCode NVARCHAR(10) NOT NULL, InstalledByUserKey BIGINT NULL, InstalledAtUtc DATETIME2(3) NOT NULL, RevokedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackInstallation_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_SlackInstallation_Workspace UNIQUE(WorkspaceRef),
 CONSTRAINT FK_SlackInstallation_User FOREIGN KEY(InstalledByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SlackInstallation_Status CHECK(StatusCode IN(N'INSTALLED',N'REVOKED')));
IF OBJECT_ID(N'comm.SlackChannelBinding',N'U') IS NULL CREATE TABLE comm.SlackChannelBinding(
 SlackChannelBindingKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SlackInstallationKey BIGINT NOT NULL, ChannelRef NVARCHAR(64) NOT NULL, ChannelName NVARCHAR(128) NOT NULL,
 PurposeCode NVARCHAR(10) NOT NULL, RegionKey BIGINT NULL, PropertyKey BIGINT NULL, DutyCode NVARCHAR(20) NULL, CategoriesText NVARCHAR(100) NOT NULL, MinSeverityCode NVARCHAR(14) NULL,
 AllowActions BIT NOT NULL DEFAULT(0), AllowExternal BIT NOT NULL DEFAULT(0), OwnerUserKey BIGINT NOT NULL, BackupUserKey BIGINT NULL, ExpiresAtUtc DATETIME2(3) NULL, StatusCode NVARCHAR(8) NOT NULL DEFAULT N'ACTIVE',
 CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackBinding_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_SlackBinding_Channel UNIQUE(SlackInstallationKey,ChannelRef),
 CONSTRAINT FK_SlackBinding_Installation FOREIGN KEY(SlackInstallationKey) REFERENCES comm.SlackInstallation(SlackInstallationKey),
 CONSTRAINT FK_SlackBinding_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_SlackBinding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_SlackBinding_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_SlackBinding_Backup FOREIGN KEY(BackupUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SlackBinding_Purpose CHECK(PurposeCode IN(N'ANNOUNCE',N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY',N'DUTY',N'DATA')),
 CONSTRAINT CK_SlackBinding_Scope CHECK((PurposeCode<>N'REGION' OR RegionKey IS NOT NULL) AND (PurposeCode<>N'PROPERTY' OR PropertyKey IS NOT NULL) AND (PurposeCode<>N'DUTY' OR DutyCode IS NOT NULL)),
 CONSTRAINT CK_SlackBinding_Status CHECK(StatusCode IN(N'ACTIVE',N'OFF')));
/* Administrator overrides over the event catalogue. No row means the catalogue's default. */
IF OBJECT_ID(N'comm.NotificationPolicy',N'U') IS NULL CREATE TABLE comm.NotificationPolicy(
 NotificationPolicyKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), EventCode NVARCHAR(40) NOT NULL, IsEnabled BIT NOT NULL, MinSeverityCode NVARCHAR(14) NULL,
 ChangedByUserKey BIGINT NULL, ChangedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CommPolicy_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_CommPolicy_Event UNIQUE(EventCode),
 CONSTRAINT FK_CommPolicy_User FOREIGN KEY(ChangedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'comm.SlackOutbox',N'U') IS NULL CREATE TABLE comm.SlackOutbox(
 SlackOutboxKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SlackInstallationKey BIGINT NOT NULL, SlackChannelBindingKey BIGINT NOT NULL, EventKey BIGINT NOT NULL,
 CardKindCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NULL, DedupText NVARCHAR(160) NOT NULL, FallbackText NVARCHAR(300) NOT NULL, BlocksJson NVARCHAR(MAX) NOT NULL, TemplateVersion INT NOT NULL,
 StatusCode NVARCHAR(12) NOT NULL DEFAULT N'PENDING', AttemptCount INT NOT NULL DEFAULT(0), NextAttemptAtUtc DATETIME2(3) NOT NULL, LastErrorCode NVARCHAR(60) NULL, MessageTs NVARCHAR(32) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, SentAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackOutbox_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_SlackOutbox_Dedup UNIQUE(DedupText),
 CONSTRAINT FK_SlackOutbox_Installation FOREIGN KEY(SlackInstallationKey) REFERENCES comm.SlackInstallation(SlackInstallationKey),
 CONSTRAINT FK_SlackOutbox_Binding FOREIGN KEY(SlackChannelBindingKey) REFERENCES comm.SlackChannelBinding(SlackChannelBindingKey),
 CONSTRAINT FK_SlackOutbox_Event FOREIGN KEY(EventKey) REFERENCES comm.Event(EventKey),
 CONSTRAINT CK_SlackOutbox_Status CHECK(StatusCode IN(N'PENDING',N'SENT',N'FAILED',N'UNCONFIRMED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SlackOutbox_Due' AND object_id=OBJECT_ID(N'comm.SlackOutbox')) CREATE INDEX IX_SlackOutbox_Due ON comm.SlackOutbox(StatusCode,NextAttemptAtUtc);
IF OBJECT_ID(N'comm.SlackMessageReference',N'U') IS NULL CREATE TABLE comm.SlackMessageReference(
 SlackMessageReferenceKey BIGINT IDENTITY PRIMARY KEY, SlackInstallationKey BIGINT NOT NULL, ChannelRef NVARCHAR(64) NOT NULL, MessageTs NVARCHAR(32) NOT NULL,
 SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NULL, PurposeCode NVARCHAR(20) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackMessageRef_Ts UNIQUE(SlackInstallationKey,ChannelRef,MessageTs),
 CONSTRAINT FK_SlackMessageRef_Installation FOREIGN KEY(SlackInstallationKey) REFERENCES comm.SlackInstallation(SlackInstallationKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SlackMessageRef_Subject' AND object_id=OBJECT_ID(N'comm.SlackMessageReference')) CREATE INDEX IX_SlackMessageRef_Subject ON comm.SlackMessageReference(SubjectTypeCode,SubjectPublicId);
/* SL2: a card is posted, replied to in its thread, or rewritten; the reference remembers what it last said about the record. */
IF COL_LENGTH(N'comm.SlackOutbox',N'MethodCode') IS NULL ALTER TABLE comm.SlackOutbox ADD MethodCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SlackOutbox_Method DEFAULT N'POST';
IF COL_LENGTH(N'comm.SlackOutbox',N'ThreadTs') IS NULL ALTER TABLE comm.SlackOutbox ADD ThreadTs NVARCHAR(32) NULL;
IF COL_LENGTH(N'comm.SlackOutbox',N'TargetTs') IS NULL ALTER TABLE comm.SlackOutbox ADD TargetTs NVARCHAR(32) NULL;
IF COL_LENGTH(N'comm.SlackOutbox',N'StateText') IS NULL ALTER TABLE comm.SlackOutbox ADD StateText NVARCHAR(80) NULL;
IF COL_LENGTH(N'comm.SlackMessageReference',N'StateText') IS NULL ALTER TABLE comm.SlackMessageReference ADD StateText NVARCHAR(80) NULL;
IF COL_LENGTH(N'comm.SlackMessageReference',N'UpdateCount') IS NULL ALTER TABLE comm.SlackMessageReference ADD UpdateCount INT NOT NULL CONSTRAINT DF_SlackMessageRef_Updates DEFAULT(0);
/* SL3: a direct message or a shared record has no channel binding and may have no event. A direct message names the member; the channel is opened when it is sent. */
IF COLUMNPROPERTY(OBJECT_ID(N'comm.SlackOutbox'),N'SlackChannelBindingKey','AllowsNull')=0 ALTER TABLE comm.SlackOutbox ALTER COLUMN SlackChannelBindingKey BIGINT NULL;
IF COLUMNPROPERTY(OBJECT_ID(N'comm.SlackOutbox'),N'EventKey','AllowsNull')=0 ALTER TABLE comm.SlackOutbox ALTER COLUMN EventKey BIGINT NULL;
IF COL_LENGTH(N'comm.SlackOutbox',N'DirectUserRef') IS NULL ALTER TABLE comm.SlackOutbox ADD DirectUserRef NVARCHAR(64) NULL;
IF COL_LENGTH(N'comm.SlackOutbox',N'SharedByUserKey') IS NULL ALTER TABLE comm.SlackOutbox ADD SharedByUserKey BIGINT NULL;
IF COL_LENGTH(N'comm.SlackOutbox',N'SharedSubjectType') IS NULL ALTER TABLE comm.SlackOutbox ADD SharedSubjectType NVARCHAR(20) NULL;
/* SL2: a Slack member and the person they are here, proved from a signed-in session. No email is matched or stored. */
IF OBJECT_ID(N'comm.SlackUserLink',N'U') IS NULL CREATE TABLE comm.SlackUserLink(
 SlackUserLinkKey BIGINT IDENTITY PRIMARY KEY, SlackInstallationKey BIGINT NOT NULL, SlackUserRef NVARCHAR(64) NOT NULL, AppUserKey BIGINT NOT NULL, LinkMethodCode NVARCHAR(12) NOT NULL,
 StatusCode NVARCHAR(10) NOT NULL DEFAULT N'ACTIVE', LinkedAtUtc DATETIME2(3) NOT NULL, UnlinkedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_SlackUserLink_Installation FOREIGN KEY(SlackInstallationKey) REFERENCES comm.SlackInstallation(SlackInstallationKey),
 CONSTRAINT FK_SlackUserLink_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SlackUserLink_Method CHECK(LinkMethodCode IN(N'CONSENT',N'DEMO_SEED')),
 CONSTRAINT CK_SlackUserLink_Status CHECK(StatusCode IN(N'ACTIVE',N'UNLINKED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_SlackUserLink_Member' AND object_id=OBJECT_ID(N'comm.SlackUserLink')) CREATE UNIQUE INDEX UX_SlackUserLink_Member ON comm.SlackUserLink(SlackInstallationKey,SlackUserRef) WHERE StatusCode=N'ACTIVE';
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_SlackUserLink_Person' AND object_id=OBJECT_ID(N'comm.SlackUserLink')) CREATE UNIQUE INDEX UX_SlackUserLink_Person ON comm.SlackUserLink(SlackInstallationKey,AppUserKey) WHERE StatusCode=N'ACTIVE';
/* The one-time state of a link attempt, kept only as a hash. */
IF OBJECT_ID(N'comm.SlackLinkState',N'U') IS NULL CREATE TABLE comm.SlackLinkState(
 SlackLinkStateKey BIGINT IDENTITY PRIMARY KEY, StateHash BINARY(32) NOT NULL, AppUserKey BIGINT NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, UsedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackLinkState_Hash UNIQUE(StateHash),
 CONSTRAINT FK_SlackLinkState_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
/* Received callbacks, cut down to what the handler needs, one row however often Slack sends it. */
IF OBJECT_ID(N'comm.SlackInbox',N'U') IS NULL CREATE TABLE comm.SlackInbox(
 SlackInboxKey BIGINT IDENTITY PRIMARY KEY, KindCode NVARCHAR(12) NOT NULL, DedupText NVARCHAR(200) NOT NULL, PayloadJson NVARCHAR(1000) NOT NULL, StatusCode NVARCHAR(8) NOT NULL DEFAULT N'PENDING',
 AttemptCount INT NOT NULL DEFAULT(0), ReceivedAtUtc DATETIME2(3) NOT NULL, ProcessedAtUtc DATETIME2(3) NULL, LastErrorCode NVARCHAR(60) NULL,
 CONSTRAINT UQ_SlackInbox_Dedup UNIQUE(DedupText),
 CONSTRAINT CK_SlackInbox_Kind CHECK(KindCode IN(N'INTERACTION',N'EVENT')),
 CONSTRAINT CK_SlackInbox_Status CHECK(StatusCode IN(N'PENDING',N'DONE',N'FAILED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SlackInbox_Pending' AND object_id=OBJECT_ID(N'comm.SlackInbox')) CREATE INDEX IX_SlackInbox_Pending ON comm.SlackInbox(StatusCode,SlackInboxKey);
/* What each press came to. */
IF OBJECT_ID(N'comm.SlackInteractionReceipt',N'U') IS NULL CREATE TABLE comm.SlackInteractionReceipt(
 SlackInteractionReceiptKey BIGINT IDENTITY PRIMARY KEY, SlackInboxKey BIGINT NOT NULL, SlackUserRef NVARCHAR(64) NOT NULL, ChannelRef NVARCHAR(64) NOT NULL, MessageTs NVARCHAR(32) NOT NULL, ActionCode NVARCHAR(40) NOT NULL,
 AppUserKey BIGINT NULL, SubjectPublicId UNIQUEIDENTIFIER NOT NULL, ResultCode NVARCHAR(20) NOT NULL, CompletedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackReceipt_Inbox UNIQUE(SlackInboxKey),
 CONSTRAINT FK_SlackReceipt_Inbox FOREIGN KEY(SlackInboxKey) REFERENCES comm.SlackInbox(SlackInboxKey),
 CONSTRAINT FK_SlackReceipt_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* CROSS-APP HAND-OFF (collaboration C1f, RSP-08). Any staff app passes an item to a duty at a property; it goes to the person the responsibility map names. The sender sees the
   state only. Responsibility never grants access: the recipient is chosen by app.fnDutyCandidates among people who already see the property. */
IF OBJECT_ID(N'app.DutyHandoff',N'U') IS NULL CREATE TABLE app.DutyHandoff(
 DutyHandoffKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NOT NULL, SourceAppCode NVARCHAR(16) NOT NULL,
 BodyText NVARCHAR(300) NOT NULL, FromUserKey BIGINT NOT NULL, ToUserKey BIGINT NOT NULL, StatusCode NVARCHAR(10) NOT NULL DEFAULT N'SENT', ReplyText NVARCHAR(300) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_DutyHandoff_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DutyHandoff_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DutyHandoff_From FOREIGN KEY(FromUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DutyHandoff_To FOREIGN KEY(ToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DutyHandoff_App CHECK(SourceAppCode IN(N'INSIGHTS',N'LIVING_TEAM',N'LEASING_TEAM')),
 CONSTRAINT CK_DutyHandoff_Status CHECK(StatusCode IN(N'SENT',N'ACCEPTED',N'DONE',N'RETURNED')),
 CONSTRAINT CK_DutyHandoff_Other CHECK(ToUserKey<>FromUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DutyHandoff_To' AND object_id=OBJECT_ID(N'app.DutyHandoff')) CREATE INDEX IX_DutyHandoff_To ON app.DutyHandoff(ToUserKey,StatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DutyHandoff_From' AND object_id=OBJECT_ID(N'app.DutyHandoff')) CREATE INDEX IX_DutyHandoff_From ON app.DutyHandoff(FromUserKey,UpdatedAtUtc);
GO
/* CONVERSATIONS (collaboration C2, docs/collaboration-c2-plan.md). One thread per record, chart mark and side. The side is fixed when the thread is made and a message never moves.
   A thread names its record by type and public id and grants no access: the API asks the record's own rule every time. */
IF OBJECT_ID(N'comm.Thread',N'U') IS NULL CREATE TABLE comm.Thread(
 ThreadKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NOT NULL,
 MarkText NVARCHAR(200) NOT NULL DEFAULT N'', SideCode NVARCHAR(8) NOT NULL, PropertyKey BIGINT NULL, StandsText NVARCHAR(500) NULL, StandsByUserKey BIGINT NULL, StandsAtUtc DATETIME2(3) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_Thread_PublicId UNIQUE(PublicId), CONSTRAINT UQ_Thread_Subject UNIQUE(SubjectTypeCode,SubjectPublicId,MarkText,SideCode),
 CONSTRAINT FK_Thread_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Thread_StandsBy FOREIGN KEY(StandsByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Thread_Side CHECK(SideCode IN(N'INTERNAL',N'SHARED')));
/* Replies are one level deep. SourceCode and SourceKey mark a row carried over from an older comment table, so it is copied once. */
IF OBJECT_ID(N'comm.Message',N'U') IS NULL CREATE TABLE comm.Message(
 MessageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ThreadKey BIGINT NOT NULL, ParentMessageKey BIGINT NULL, AuthorUserKey BIGINT NOT NULL,
 TypeCode NVARCHAR(10) NOT NULL, BodyText NVARCHAR(2000) NOT NULL, AskedOfUserKey BIGINT NULL, DueDate DATE NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CreatedAtUtc DATETIME2(3) NOT NULL, EditedAtUtc DATETIME2(3) NULL, WithdrawnAtUtc DATETIME2(3) NULL, SourceCode NVARCHAR(20) NULL, SourceKey BIGINT NULL,
 CONSTRAINT UQ_Message_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Message_Thread FOREIGN KEY(ThreadKey) REFERENCES comm.Thread(ThreadKey),
 CONSTRAINT FK_Message_Parent FOREIGN KEY(ParentMessageKey) REFERENCES comm.Message(MessageKey),
 CONSTRAINT FK_Message_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Message_AskedOf FOREIGN KEY(AskedOfUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Message_Type CHECK(TypeCode IN(N'COMMENT',N'QUESTION',N'UPDATE',N'CONCERN',N'DECISION',N'HANDOVER')),
 CONSTRAINT CK_Message_Question CHECK(TypeCode<>N'QUESTION' OR (AskedOfUserKey IS NOT NULL AND DueDate IS NOT NULL)));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Message_Thread' AND object_id=OBJECT_ID(N'comm.Message')) CREATE INDEX IX_Message_Thread ON comm.Message(ThreadKey,MessageKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Message_Source' AND object_id=OBJECT_ID(N'comm.Message')) CREATE UNIQUE INDEX UX_Message_Source ON comm.Message(SourceCode,SourceKey) WHERE SourceCode IS NOT NULL;
/* What a message said before each edit, and before it was withdrawn (CNV-07). */
IF OBJECT_ID(N'comm.MessageRevision',N'U') IS NULL CREATE TABLE comm.MessageRevision(
 MessageRevisionKey BIGINT IDENTITY PRIMARY KEY, MessageKey BIGINT NOT NULL, BodyText NVARCHAR(2000) NOT NULL, ReplacedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_MessageRevision_Message FOREIGN KEY(MessageKey) REFERENCES comm.Message(MessageKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MessageRevision_Message' AND object_id=OBJECT_ID(N'comm.MessageRevision')) CREATE INDEX IX_MessageRevision_Message ON comm.MessageRevision(MessageKey);
IF OBJECT_ID(N'comm.Mention',N'U') IS NULL CREATE TABLE comm.Mention(
 MentionKey BIGINT IDENTITY PRIMARY KEY, MessageKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL,
 CONSTRAINT UQ_Mention UNIQUE(MessageKey,AppUserKey),
 CONSTRAINT FK_Mention_Message FOREIGN KEY(MessageKey) REFERENCES comm.Message(MessageKey),
 CONSTRAINT FK_Mention_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'comm.Reaction',N'U') IS NULL CREATE TABLE comm.Reaction(
 ReactionKey BIGINT IDENTITY PRIMARY KEY, MessageKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, ReactionCode NVARCHAR(10) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_Reaction UNIQUE(MessageKey,AppUserKey,ReactionCode),
 CONSTRAINT FK_Reaction_Message FOREIGN KEY(MessageKey) REFERENCES comm.Message(MessageKey),
 CONSTRAINT FK_Reaction_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Reaction_Code CHECK(ReactionCode IN(N'SEEN',N'ON_IT',N'DONE',N'AGREE',N'DISAGREE')));
/* How far each person has read (CNV-06). */
IF OBJECT_ID(N'comm.ThreadRead',N'U') IS NULL CREATE TABLE comm.ThreadRead(
 ThreadReadKey BIGINT IDENTITY PRIMARY KEY, ThreadKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, LastReadMessageKey BIGINT NOT NULL, ReadAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ThreadRead UNIQUE(ThreadKey,AppUserKey),
 CONSTRAINT FK_ThreadRead_Thread FOREIGN KEY(ThreadKey) REFERENCES comm.Thread(ThreadKey),
 CONSTRAINT FK_ThreadRead_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ThreadRead_Message FOREIGN KEY(LastReadMessageKey) REFERENCES comm.Message(MessageKey));
GO
/* CASES, BLOCKERS AND QUESTIONS ON FIGURES (collaboration C3, docs/collaboration-c3-plan.md). A case grants no access: each link is read by the record's own rule. */
IF OBJECT_ID(N'app.CaseFile',N'U') IS NULL CREATE TABLE app.CaseFile(
 CaseFileKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, TemplateCode NVARCHAR(30) NULL,
 SourceTypeCode NVARCHAR(20) NOT NULL, StageCode NVARCHAR(12) NOT NULL DEFAULT N'SPOTTED', LeadUserKey BIGINT NOT NULL, OfferedUserKey BIGINT NULL,
 StandsText NVARCHAR(500) NULL, TurnUserKey BIGINT NULL, NextDate DATE NULL, CauseText NVARCHAR(500) NULL, IsCauseUnknown BIT NOT NULL DEFAULT(0),
 OutcomeCode NVARCHAR(16) NULL, OutcomeText NVARCHAR(500) NULL, StakeAmount DECIMAL(19,4) NULL, StakeBasisText NVARCHAR(200) NULL,
 OpenedByUserKey BIGINT NOT NULL, OpenedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_CaseFile_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CaseFile_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CaseFile_Lead FOREIGN KEY(LeadUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CaseFile_Offered FOREIGN KEY(OfferedUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CaseFile_Turn FOREIGN KEY(TurnUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CaseFile_OpenedBy FOREIGN KEY(OpenedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CaseFile_Stage CHECK(StageCode IN(N'SPOTTED',N'DIAGNOSING',N'DECIDING',N'DOING',N'CHECKING',N'CLOSED')),
 CONSTRAINT CK_CaseFile_Outcome CHECK((StageCode=N'CLOSED' AND OutcomeCode IS NOT NULL AND ClosedAtUtc IS NOT NULL) OR (StageCode<>N'CLOSED' AND ClosedAtUtc IS NULL)),
 CONSTRAINT CK_CaseFile_OutcomeCode CHECK(OutcomeCode IS NULL OR OutcomeCode IN(N'FIXED',N'IMPROVED',N'NO_CHANGE',N'NOT_A_PROBLEM')),
 CONSTRAINT CK_CaseFile_Stake CHECK((StakeAmount IS NULL AND StakeBasisText IS NULL) OR (StakeAmount IS NOT NULL AND StakeBasisText IS NOT NULL)));
/* The column was first made too narrow for NOT_A_PROBLEM. */
IF COL_LENGTH(N'app.CaseFile',N'OutcomeCode')<32 ALTER TABLE app.CaseFile ALTER COLUMN OutcomeCode NVARCHAR(16) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CaseFile_Property' AND object_id=OBJECT_ID(N'app.CaseFile')) CREATE INDEX IX_CaseFile_Property ON app.CaseFile(PropertyKey,StageCode);
IF OBJECT_ID(N'app.CaseLink',N'U') IS NULL CREATE TABLE app.CaseLink(
 CaseLinkKey BIGINT IDENTITY PRIMARY KEY, CaseFileKey BIGINT NOT NULL, SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NOT NULL,
 AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL, RemovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_CaseLink_Case FOREIGN KEY(CaseFileKey) REFERENCES app.CaseFile(CaseFileKey),
 CONSTRAINT FK_CaseLink_AddedBy FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CaseLink_Type CHECK(SubjectTypeCode IN(N'EXCEPTION',N'FINDING',N'ACTION',N'REVIEW',N'NOTE',N'CREW_JOB')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_CaseLink_Current' AND object_id=OBJECT_ID(N'app.CaseLink')) CREATE UNIQUE INDEX UX_CaseLink_Current ON app.CaseLink(CaseFileKey,SubjectTypeCode,SubjectPublicId) WHERE RemovedAtUtc IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CaseLink_Subject' AND object_id=OBJECT_ID(N'app.CaseLink')) CREATE INDEX IX_CaseLink_Subject ON app.CaseLink(SubjectTypeCode,SubjectPublicId);
IF OBJECT_ID(N'app.CaseParticipant',N'U') IS NULL CREATE TABLE app.CaseParticipant(
 CaseParticipantKey BIGINT IDENTITY PRIMARY KEY, CaseFileKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NOT NULL,
 AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL, RemovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_CaseParticipant_Case FOREIGN KEY(CaseFileKey) REFERENCES app.CaseFile(CaseFileKey),
 CONSTRAINT FK_CaseParticipant_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CaseParticipant_AddedBy FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_CaseParticipant_Current' AND object_id=OBJECT_ID(N'app.CaseParticipant')) CREATE UNIQUE INDEX UX_CaseParticipant_Current ON app.CaseParticipant(CaseFileKey,AppUserKey) WHERE RemovedAtUtc IS NULL;
IF OBJECT_ID(N'app.CaseEvent',N'U') IS NULL CREATE TABLE app.CaseEvent(
 CaseEventKey BIGINT IDENTITY PRIMARY KEY, CaseFileKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, DetailText NVARCHAR(500) NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_CaseEvent_Case FOREIGN KEY(CaseFileKey) REFERENCES app.CaseFile(CaseFileKey),
 CONSTRAINT FK_CaseEvent_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CaseEvent_Kind CHECK(KindCode IN(N'OPENED',N'STAGE',N'LEAD',N'LINK',N'PEOPLE',N'STANDS',N'BLOCKER')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CaseEvent_Case' AND object_id=OBJECT_ID(N'app.CaseEvent')) CREATE INDEX IX_CaseEvent_Case ON app.CaseEvent(CaseFileKey,AtUtc);
/* What an action or a case is waiting on, and who can unstick it (BLK). */
IF OBJECT_ID(N'app.Blocker',N'U') IS NULL CREATE TABLE app.Blocker(
 BlockerKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ItemTypeCode NVARCHAR(8) NOT NULL, ItemPublicId UNIQUEIDENTIFIER NOT NULL, PropertyKey BIGINT NOT NULL,
 KindCode NVARCHAR(12) NOT NULL, OnTypeCode NVARCHAR(20) NULL, OnPublicId UNIQUEIDENTIFIER NULL, OnUserKey BIGINT NULL, NoteText NVARCHAR(300) NULL,
 CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ClearedByUserKey BIGINT NULL, ClearedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Blocker_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Blocker_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Blocker_OnUser FOREIGN KEY(OnUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Blocker_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Blocker_ClearedBy FOREIGN KEY(ClearedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Blocker_Item CHECK(ItemTypeCode IN(N'ACTION',N'CASE')),
 CONSTRAINT CK_Blocker_Kind CHECK(KindCode IN(N'ACTION',N'APPROVAL',N'ANSWER',N'VENDOR_JOB',N'DATA_FEED',N'OTHER')),
 CONSTRAINT CK_Blocker_On CHECK((OnTypeCode IS NULL AND OnPublicId IS NULL) OR (OnTypeCode IS NOT NULL AND OnPublicId IS NOT NULL)));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Blocker_Item' AND object_id=OBJECT_ID(N'app.Blocker')) CREATE INDEX IX_Blocker_Item ON app.Blocker(ItemTypeCode,ItemPublicId,ClearedAtUtc);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Blocker_OnUser' AND object_id=OBJECT_ID(N'app.Blocker')) CREATE INDEX IX_Blocker_OnUser ON app.Blocker(OnUserKey,ClearedAtUtc);
/* A question on a figure and its answer (ASK). The figure is named by codes and public ids, never by its value. */
IF OBJECT_ID(N'app.FigureQuestion',N'U') IS NULL CREATE TABLE app.FigureQuestion(
 FigureQuestionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, AnchorKindCode NVARCHAR(8) NOT NULL, AnchorCode NVARCHAR(60) NOT NULL,
 RowRefText NVARCHAR(100) NOT NULL DEFAULT N'', AcademicYearPublicId UNIQUEIDENTIFIER NULL, TermTypeCode NVARCHAR(20) NULL, QuestionText NVARCHAR(500) NOT NULL,
 AskedByUserKey BIGINT NOT NULL, AskedAtUtc DATETIME2(3) NOT NULL, RespondByDate DATE NOT NULL, AnswerText NVARCHAR(1000) NULL, AnsweredByUserKey BIGINT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_FigureQuestion_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_FigureQuestion_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_FigureQuestion_AskedBy FOREIGN KEY(AskedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_FigureQuestion_AnsweredBy FOREIGN KEY(AnsweredByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FigureQuestion_Anchor CHECK(AnchorKindCode IN(N'METRIC',N'REVIEW')),
 CONSTRAINT CK_FigureQuestion_Answer CHECK((AnsweredAtUtc IS NULL AND AnswerText IS NULL AND AnsweredByUserKey IS NULL) OR (AnsweredAtUtc IS NOT NULL AND AnswerText IS NOT NULL AND AnsweredByUserKey IS NOT NULL)));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FigureQuestion_Anchor' AND object_id=OBJECT_ID(N'app.FigureQuestion')) CREATE INDEX IX_FigureQuestion_Anchor ON app.FigureQuestion(PropertyKey,AnchorCode);
IF OBJECT_ID(N'app.FigureQuestionTarget',N'U') IS NULL CREATE TABLE app.FigureQuestionTarget(
 FigureQuestionTargetKey BIGINT IDENTITY PRIMARY KEY, FigureQuestionKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL,
 CONSTRAINT UQ_FigureQuestionTarget UNIQUE(FigureQuestionKey,AppUserKey),
 CONSTRAINT FK_FigureQuestionTarget_Question FOREIGN KEY(FigureQuestionKey) REFERENCES app.FigureQuestion(FigureQuestionKey),
 CONSTRAINT FK_FigureQuestionTarget_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* PLACE PAGES, ANNOUNCEMENTS AND THE SITE TEAM'S DAY (collaboration C4, docs/collaboration-c4-plan.md). Who belongs to a place is read from access, never stored. */
IF OBJECT_ID(N'app.Room',N'U') IS NULL CREATE TABLE app.Room(
 RoomKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), KindCode NVARCHAR(8) NOT NULL, PropertyKey BIGINT NULL, RegionKey BIGINT NULL, DutyCode NVARCHAR(20) NULL, ProjectKey BIGINT NULL,
 ArchivedAtUtc DATETIME2(3) NULL, ArchivedByUserKey BIGINT NULL,
 CONSTRAINT UQ_Room_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Room_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Room_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_Room_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey),
 CONSTRAINT FK_Room_ArchivedBy FOREIGN KEY(ArchivedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Room_Kind CHECK((KindCode=N'PROPERTY' AND PropertyKey IS NOT NULL AND RegionKey IS NULL AND DutyCode IS NULL AND ProjectKey IS NULL)
   OR (KindCode=N'REGION' AND RegionKey IS NOT NULL AND PropertyKey IS NULL AND DutyCode IS NULL AND ProjectKey IS NULL)
   OR (KindCode=N'DUTY' AND DutyCode IS NOT NULL AND PropertyKey IS NULL AND RegionKey IS NULL AND ProjectKey IS NULL)
   OR (KindCode=N'PROJECT' AND ProjectKey IS NOT NULL AND PropertyKey IS NULL AND RegionKey IS NULL AND DutyCode IS NULL)),
 CONSTRAINT CK_Room_Archive CHECK(ArchivedAtUtc IS NULL OR KindCode=N'PROJECT')
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Room_Property' AND object_id=OBJECT_ID(N'app.Room')) CREATE UNIQUE INDEX UX_Room_Property ON app.Room(PropertyKey) WHERE PropertyKey IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Room_Region' AND object_id=OBJECT_ID(N'app.Room')) CREATE UNIQUE INDEX UX_Room_Region ON app.Room(RegionKey) WHERE RegionKey IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Room_Duty' AND object_id=OBJECT_ID(N'app.Room')) CREATE UNIQUE INDEX UX_Room_Duty ON app.Room(DutyCode) WHERE DutyCode IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Room_Project' AND object_id=OBJECT_ID(N'app.Room')) CREATE UNIQUE INDEX UX_Room_Project ON app.Room(ProjectKey) WHERE ProjectKey IS NOT NULL;
IF OBJECT_ID(N'app.RoomThread',N'U') IS NULL CREATE TABLE app.RoomThread(
 RoomThreadKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), RoomKey BIGINT NOT NULL, TypeCode NVARCHAR(10) NOT NULL, Title NVARCHAR(80) NOT NULL,
 StartedByUserKey BIGINT NOT NULL, StartedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_RoomThread_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_RoomThread_Room FOREIGN KEY(RoomKey) REFERENCES app.Room(RoomKey),
 CONSTRAINT FK_RoomThread_StartedBy FOREIGN KEY(StartedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_RoomThread_Type CHECK(TypeCode IN(N'QUESTION',N'UPDATE',N'IDEA',N'PROBLEM'))
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_RoomThread_Room' AND object_id=OBJECT_ID(N'app.RoomThread')) CREATE INDEX IX_RoomThread_Room ON app.RoomThread(RoomKey,StartedAtUtc);
IF OBJECT_ID(N'app.Announcement',N'U') IS NULL CREATE TABLE app.Announcement(
 AnnouncementKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AudienceCode NVARCHAR(10) NOT NULL, ScopeTypeCode NVARCHAR(12) NOT NULL, PropertyKey BIGINT NULL, RegionKey BIGINT NULL, DutyCode NVARCHAR(20) NULL,
 Title NVARCHAR(80) NOT NULL, BodyText NVARCHAR(400) NOT NULL, EffectiveDate DATE NOT NULL, ExpiryDate DATE NOT NULL, NeedsConfirm BIT NOT NULL DEFAULT(0), SourceTypeCode NVARCHAR(10) NULL, SourceText NVARCHAR(120) NULL,
 PostToSlack BIT NOT NULL DEFAULT(0), StateCode NVARCHAR(10) NOT NULL, ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, RemindedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Announcement_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Announcement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Announcement_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_Announcement_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Announcement_DecidedBy FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Announcement_Audience CHECK(AudienceCode IN(N'STAFF',N'RESIDENTS',N'FAMILIES')),
 CONSTRAINT CK_Announcement_Scope CHECK((ScopeTypeCode=N'PROPERTY' AND PropertyKey IS NOT NULL AND RegionKey IS NULL)
   OR (ScopeTypeCode=N'REGION' AND RegionKey IS NOT NULL AND PropertyKey IS NULL) OR (ScopeTypeCode=N'COMPANY' AND PropertyKey IS NULL AND RegionKey IS NULL)),
 CONSTRAINT CK_Announcement_State CHECK(StateCode IN(N'PENDING',N'PUBLISHED',N'RETURNED',N'WITHDRAWN')),
 CONSTRAINT CK_Announcement_Dates CHECK(ExpiryDate>=EffectiveDate),
 CONSTRAINT CK_Announcement_StaffOnly CHECK(AudienceCode=N'STAFF' OR (NeedsConfirm=0 AND PostToSlack=0 AND DutyCode IS NULL)),
 CONSTRAINT CK_Announcement_Source CHECK(SourceTypeCode IS NULL OR SourceTypeCode IN(N'RULE',N'FEE',N'RATE',N'PLAYBOOK')),
 CONSTRAINT CK_Announcement_Separation CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>ByUserKey)
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Announcement_State' AND object_id=OBJECT_ID(N'app.Announcement')) CREATE INDEX IX_Announcement_State ON app.Announcement(StateCode,ExpiryDate);
IF OBJECT_ID(N'app.Acknowledgement',N'U') IS NULL CREATE TABLE app.Acknowledgement(
 AcknowledgementKey BIGINT IDENTITY PRIMARY KEY, AnnouncementKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, PropertyKey BIGINT NULL, AskedAtUtc DATETIME2(3) NOT NULL, ConfirmedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Acknowledgement UNIQUE(AnnouncementKey,AppUserKey),
 CONSTRAINT FK_Acknowledgement_Announcement FOREIGN KEY(AnnouncementKey) REFERENCES app.Announcement(AnnouncementKey),
 CONSTRAINT FK_Acknowledgement_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Acknowledgement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Acknowledgement_User' AND object_id=OBJECT_ID(N'app.Acknowledgement')) CREATE INDEX IX_Acknowledgement_User ON app.Acknowledgement(AppUserKey,ConfirmedAtUtc);
IF OBJECT_ID(N'app.AnnouncementQuestion',N'U') IS NULL CREATE TABLE app.AnnouncementQuestion(
 AnnouncementQuestionKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AnnouncementKey BIGINT NOT NULL, QuestionText NVARCHAR(300) NOT NULL, AskedByUserKey BIGINT NOT NULL, AskedAtUtc DATETIME2(3) NOT NULL,
 AnswerText NVARCHAR(600) NULL, AnsweredByUserKey BIGINT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_AnnouncementQuestion_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AnnouncementQuestion_Announcement FOREIGN KEY(AnnouncementKey) REFERENCES app.Announcement(AnnouncementKey),
 CONSTRAINT FK_AnnouncementQuestion_AskedBy FOREIGN KEY(AskedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_AnnouncementQuestion_AnsweredBy FOREIGN KEY(AnsweredByUserKey) REFERENCES app.AppUser(AppUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_AnnouncementQuestion' AND object_id=OBJECT_ID(N'app.AnnouncementQuestion')) CREATE INDEX IX_AnnouncementQuestion ON app.AnnouncementQuestion(AnnouncementKey);
IF OBJECT_ID(N'app.DayEntry',N'U') IS NULL CREATE TABLE app.DayEntry(
 DayEntryKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, TypeCode NVARCHAR(10) NOT NULL, DutyCode NVARCHAR(20) NOT NULL, UnitCode NVARCHAR(20) NULL,
 BodyText NVARCHAR(300) NOT NULL, DueDate DATE NOT NULL, ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, ToUserKey BIGINT NULL, AcknowledgedByUserKey BIGINT NULL, AcknowledgedAtUtc DATETIME2(3) NULL,
 DoneByUserKey BIGINT NULL, DoneAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_DayEntry_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DayEntry_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DayEntry_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DayEntry_To FOREIGN KEY(ToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DayEntry_AcknowledgedBy FOREIGN KEY(AcknowledgedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DayEntry_DoneBy FOREIGN KEY(DoneByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DayEntry_Type CHECK(TypeCode IN(N'NOTE',N'PROMISE',N'HANDOVER')),
 CONSTRAINT CK_DayEntry_Ack CHECK(AcknowledgedByUserKey IS NULL OR AcknowledgedByUserKey<>ByUserKey)
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DayEntry_Property' AND object_id=OBJECT_ID(N'app.DayEntry')) CREATE INDEX IX_DayEntry_Property ON app.DayEntry(PropertyKey,DueDate);
IF OBJECT_ID(N'app.Checklist',N'U') IS NULL CREATE TABLE app.Checklist(
 ChecklistKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, Title NVARCHAR(120) NOT NULL, CadenceCode NVARCHAR(8) NOT NULL, DutyCode NVARCHAR(20) NOT NULL,
 StartDate DATE NOT NULL, AddedByUserKey BIGINT NOT NULL, RemovedDate DATE NULL,
 CONSTRAINT UQ_Checklist_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Checklist_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Checklist_AddedBy FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Checklist_Cadence CHECK(CadenceCode IN(N'DAILY',N'WEEKLY'))
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Checklist_Property' AND object_id=OBJECT_ID(N'app.Checklist')) CREATE INDEX IX_Checklist_Property ON app.Checklist(PropertyKey);
IF OBJECT_ID(N'app.ChecklistTick',N'U') IS NULL CREATE TABLE app.ChecklistTick(
 ChecklistTickKey BIGINT IDENTITY PRIMARY KEY, ChecklistKey BIGINT NOT NULL, PeriodDate DATE NOT NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_ChecklistTick UNIQUE(ChecklistKey,PeriodDate),
 CONSTRAINT FK_ChecklistTick_Checklist FOREIGN KEY(ChecklistKey) REFERENCES app.Checklist(ChecklistKey),
 CONSTRAINT FK_ChecklistTick_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* LEAD DESK (industry expansion V2a, E25). Contact history and lost reasons over the warehouse prospects: codes only, no names or message text. Read-only to the API. */
IF OBJECT_ID(N'dw.FactLeadContact',N'U') IS NULL CREATE TABLE dw.FactLeadContact(
 LeadContactKey BIGINT IDENTITY PRIMARY KEY, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ContactAtUtc DATETIME2(3) NOT NULL,
 DirectionCode NVARCHAR(3) NOT NULL, ChannelCode NVARCHAR(12) NOT NULL, OutcomeCode NVARCHAR(12) NOT NULL,
 CONSTRAINT FK_LeadContact_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_LeadContact_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeadContact_Direction CHECK(DirectionCode IN(N'IN',N'OUT')),
 CONSTRAINT CK_LeadContact_Channel CHECK(ChannelCode IN(N'EMAIL',N'PHONE',N'TEXT',N'IN_PERSON')),
 CONSTRAINT CK_LeadContact_Outcome CHECK(OutcomeCode IN(N'INQUIRY',N'REACHED',N'NO_ANSWER',N'MESSAGE_LEFT')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_LeadContact_Prospect' AND object_id=OBJECT_ID(N'dw.FactLeadContact')) CREATE INDEX IX_LeadContact_Prospect ON dw.FactLeadContact(ProspectKey,ContactAtUtc) INCLUDE(DirectionCode);
IF OBJECT_ID(N'dw.FactLeadLoss',N'U') IS NULL CREATE TABLE dw.FactLeadLoss(
 LeadLossKey BIGINT IDENTITY PRIMARY KEY, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, LostDate DATE NOT NULL, ReasonCode NVARCHAR(20) NOT NULL,
 CONSTRAINT UQ_LeadLoss_Prospect UNIQUE(ProspectKey),
 CONSTRAINT FK_LeadLoss_Prospect FOREIGN KEY(ProspectKey) REFERENCES dw.FactProspect(ProspectKey),
 CONSTRAINT FK_LeadLoss_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeadLoss_Reason CHECK(ReasonCode IN(N'PRICE',N'LOCATION',N'NO_REPLY',N'CHOSE_ELSEWHERE',N'PLANS_CHANGED',N'NO_AVAILABILITY')));
GO
/* RENEWAL DESK (industry expansion V2b, E26). The sales history of renewal offers, one to a lease. Read-only to the API: offers and answers people record are app.ReviewRecord. */
IF OBJECT_ID(N'dw.FactRenewalOffer',N'U') IS NULL CREATE TABLE dw.FactRenewalOffer(
 RenewalOfferKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, OfferDate DATE NOT NULL, DeadlineDate DATE NOT NULL,
 OfferedMonthlyRent DECIMAL(19,4) NOT NULL, ResponseCode NVARCHAR(10) NULL, ResponseDate DATE NULL, CounterMonthlyRent DECIMAL(19,4) NULL,
 CONSTRAINT UQ_RenewalOffer_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_RenewalOffer_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_RenewalOffer_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_RenewalOffer_Amounts CHECK(OfferedMonthlyRent>0 AND (CounterMonthlyRent IS NULL OR CounterMonthlyRent>0)),
 CONSTRAINT CK_RenewalOffer_Response CHECK((ResponseCode IS NULL AND ResponseDate IS NULL) OR (ResponseCode IN(N'ACCEPTED',N'DECLINED') AND ResponseDate>=OfferDate)));
GO
/* REVENUE ASSURANCE (industry expansion V2c, E28). What billing actually posted for each lease and month, to check against the contract schedule, and the resident liability
   cover on file. Read-only to the API. */
IF OBJECT_ID(N'dw.FactLeaseBilling',N'U') IS NULL CREATE TABLE dw.FactLeaseBilling(
 LeaseBillingKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ChargeDate DATE NOT NULL,
 BilledRent DECIMAL(19,4) NOT NULL, BilledConcession DECIMAL(19,4) NOT NULL DEFAULT(0), CorrectedDate DATE NULL, CorrectedAmount DECIMAL(19,4) NULL,
 CONSTRAINT UQ_LeaseBilling_Grain UNIQUE(LeaseKey,ChargeDate),
 CONSTRAINT FK_LeaseBilling_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseBilling_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeaseBilling_Amounts CHECK(BilledRent>=0 AND BilledConcession>=0),
 CONSTRAINT CK_LeaseBilling_Corrected CHECK((CorrectedDate IS NULL AND CorrectedAmount IS NULL) OR (CorrectedDate IS NOT NULL AND CorrectedAmount>0)));
IF OBJECT_ID(N'dw.FactLeaseCover',N'U') IS NULL CREATE TABLE dw.FactLeaseCover(
 LeaseCoverKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ProvidedDate DATE NOT NULL, ExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_LeaseCover_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_LeaseCover_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseCover_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeaseCover_Dates CHECK(ExpiryDate>=ProvidedDate));
GO
/* SCREENING AND GUARANTORS (industry expansion V2d, E1). Checks a person made on an application, as codes: no document, score or personal detail. Read-only to the API. */
IF OBJECT_ID(N'dw.FactApplicationCheck',N'U') IS NULL CREATE TABLE dw.FactApplicationCheck(
 ApplicationCheckKey BIGINT IDENTITY PRIMARY KEY, ApplicationKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, CheckTypeCode NVARCHAR(20) NOT NULL,
 RequestedDate DATE NOT NULL, CompletedDate DATE NULL, ResultCode NVARCHAR(12) NULL, FlagCode NVARCHAR(20) NULL,
 CONSTRAINT UQ_ApplicationCheck_Type UNIQUE(ApplicationKey,CheckTypeCode),
 CONSTRAINT FK_ApplicationCheck_Application FOREIGN KEY(ApplicationKey) REFERENCES dw.FactApplication(ApplicationKey),
 CONSTRAINT FK_ApplicationCheck_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ApplicationCheck_Type CHECK(CheckTypeCode IN(N'IDENTITY',N'INCOME',N'RENTAL_HISTORY',N'GUARANTOR')),
 CONSTRAINT CK_ApplicationCheck_Result CHECK(ResultCode IS NULL OR ResultCode IN(N'VERIFIED',N'NEEDS_MORE',N'FLAGGED')),
 CONSTRAINT CK_ApplicationCheck_Flag CHECK(FlagCode IS NULL OR FlagCode IN(N'NAME_MISMATCH',N'EXPIRED_DOCUMENT',N'ALTERED_DOCUMENT',N'UNREADABLE',N'INCOMPLETE')));
GO
/* LEASE CHANGES (industry expansion V2e, E2). What happened to a signed lease, with a coded reason, and who has said they are coming. Read-only to the API. */
IF OBJECT_ID(N'dw.FactLeaseChange',N'U') IS NULL CREATE TABLE dw.FactLeaseChange(
 LeaseChangeKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ChangeTypeCode NVARCHAR(12) NOT NULL, ReasonCode NVARCHAR(20) NOT NULL,
 ChangeDate DATE NOT NULL, ReletDate DATE NULL, RecoveredAmount DECIMAL(19,4) NULL,
 CONSTRAINT UQ_LeaseChange_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_LeaseChange_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_LeaseChange_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_LeaseChange_Type CHECK(ChangeTypeCode IN(N'CANCELLATION',N'NO_SHOW',N'TRANSFER',N'EARLY_END')),
 CONSTRAINT CK_LeaseChange_Reason CHECK(ReasonCode IN(N'FOUND_ELSEWHERE',N'PRICE',N'SCHOOL_PLANS',N'FINANCES',N'ROOMMATES',N'NOT_ADMITTED',N'UNIT_ISSUE',N'OTHER')),
 CONSTRAINT CK_LeaseChange_Relet CHECK((ReletDate IS NULL AND RecoveredAmount IS NULL) OR (ReletDate>=ChangeDate AND RecoveredAmount>=0)));
IF OBJECT_ID(N'dw.FactArrivalConfirmation',N'U') IS NULL CREATE TABLE dw.FactArrivalConfirmation(
 ArrivalConfirmationKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ConfirmedDate DATE NOT NULL,
 CONSTRAINT UQ_ArrivalConfirmation_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_ArrivalConfirmation_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_ArrivalConfirmation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* ROOM ASSIGNMENT (industry expansion V2f, E3). Which bed a signed resident has, two coded living preferences and requests to change room. No protected characteristic is
   held or used. Read-only to the API. */
IF OBJECT_ID(N'dw.FactResidentPreference',N'U') IS NULL CREATE TABLE dw.FactResidentPreference(
 ResidentPreferenceKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, EarlyRiser BIT NOT NULL, PrefersQuiet BIT NOT NULL,
 CONSTRAINT UQ_ResidentPreference_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_ResidentPreference_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_ResidentPreference_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactRoomAssignment',N'U') IS NULL CREATE TABLE dw.FactRoomAssignment(
 RoomAssignmentKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, BedKey BIGINT NOT NULL, AssignedDate DATE NOT NULL,
 CONSTRAINT UQ_RoomAssignment_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_RoomAssignment_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_RoomAssignment_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_RoomAssignment_Bed FOREIGN KEY(BedKey) REFERENCES dw.DimBed(BedKey));
IF OBJECT_ID(N'dw.FactRoomChangeRequest',N'U') IS NULL CREATE TABLE dw.FactRoomChangeRequest(
 RoomChangeRequestKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, RequestedDate DATE NOT NULL, ReasonCode NVARCHAR(16) NOT NULL,
 CONSTRAINT UQ_RoomChangeRequest_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_RoomChangeRequest_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_RoomChangeRequest_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_RoomChangeRequest_Reason CHECK(ReasonCode IN(N'ROOMMATE',N'NOISE',N'SCHEDULE',N'ROOM',N'FRIENDS')));
GO
/* SECURITY DEPOSITS (industry expansion V2g, E4). The history of deposits at move-out. The statements people build are app.ReviewRecord with its lines; Campus Living's own
   residents stay in app.ResidentDeposit. Read-only to the API. */
IF OBJECT_ID(N'dw.FactDeposit',N'U') IS NULL CREATE TABLE dw.FactDeposit(
 DepositKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, HeldAmount DECIMAL(19,4) NOT NULL, MoveOutDate DATE NOT NULL,
 DeadlineDate DATE NOT NULL, ReturnedDate DATE NULL, DisputedDate DATE NULL,
 CONSTRAINT UQ_Deposit_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_Deposit_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_Deposit_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Deposit_Amount CHECK(HeldAmount>=0),
 CONSTRAINT CK_Deposit_Dates CHECK(DeadlineDate>=MoveOutDate AND (ReturnedDate IS NULL OR ReturnedDate>=MoveOutDate)));
IF OBJECT_ID(N'dw.FactDepositDeduction',N'U') IS NULL CREATE TABLE dw.FactDepositDeduction(
 DepositDeductionKey BIGINT IDENTITY PRIMARY KEY, DepositKey BIGINT NOT NULL, DeductionTypeCode NVARCHAR(16) NOT NULL, DeductionAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_DepositDeduction_Type UNIQUE(DepositKey,DeductionTypeCode),
 CONSTRAINT FK_DepositDeduction_Deposit FOREIGN KEY(DepositKey) REFERENCES dw.FactDeposit(DepositKey),
 CONSTRAINT CK_DepositDeduction_Type CHECK(DeductionTypeCode IN(N'CLEANING',N'DAMAGE',N'PAINT',N'KEYS',N'UNPAID_RENT')),
 CONSTRAINT CK_DepositDeduction_Amount CHECK(DeductionAmount>0));
GO
/* PAYMENTS AND CASH TIMING (industry expansion V2h, E5). How each month's rent was paid, what came back, and when financial aid reaches each campus. No card or bank
   detail is held. Read-only to the API. */
IF OBJECT_ID(N'dw.FactRentPayment',N'U') IS NULL CREATE TABLE dw.FactRentPayment(
 RentPaymentKey BIGINT IDENTITY PRIMARY KEY, LeaseKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, DueDate DATE NOT NULL, PaidDate DATE NULL, PaymentAmount DECIMAL(19,4) NOT NULL,
 MethodCode NVARCHAR(12) NOT NULL, IsAutopay BIT NOT NULL, ReturnedAtUtc DATETIME2(3) NULL, ProcessingCost DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_RentPayment_Grain UNIQUE(LeaseKey,DueDate),
 CONSTRAINT FK_RentPayment_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT FK_RentPayment_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_RentPayment_Method CHECK(MethodCode IN(N'BANK',N'CARD',N'CHECK',N'MONEY_ORDER')),
 CONSTRAINT CK_RentPayment_Amounts CHECK(PaymentAmount>0 AND ProcessingCost>=0));
IF OBJECT_ID(N'dw.FactAidDisbursement',N'U') IS NULL CREATE TABLE dw.FactAidDisbursement(
 AidDisbursementKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, DisbursementDate DATE NOT NULL,
 CONSTRAINT UQ_AidDisbursement UNIQUE(CampusKey,DisbursementDate),
 CONSTRAINT FK_AidDisbursement_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
GO
/* ADD-ON REVENUE (industry expansion V2i, E6). What each property can let besides beds, who holds it, whether it is billed and who is waiting. Read-only to the API. */
IF OBJECT_ID(N'dw.FactAddOnInventory',N'U') IS NULL CREATE TABLE dw.FactAddOnInventory(
 AddOnInventoryKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, Capacity INT NOT NULL, MonthlyPrice DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_AddOnInventory UNIQUE(PropertyKey,KindCode),
 CONSTRAINT FK_AddOnInventory_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_AddOnInventory_Kind CHECK(KindCode IN(N'PARKING',N'PET',N'FURNITURE',N'STORAGE')),
 CONSTRAINT CK_AddOnInventory_Values CHECK(Capacity>=0 AND MonthlyPrice>0));
IF OBJECT_ID(N'dw.FactAddOnUse',N'U') IS NULL CREATE TABLE dw.FactAddOnUse(
 AddOnUseKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LeaseKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, StartDate DATE NOT NULL, IsBilled BIT NOT NULL,
 IsWaiting BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_AddOnUse UNIQUE(LeaseKey,KindCode),
 CONSTRAINT FK_AddOnUse_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AddOnUse_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT CK_AddOnUse_Kind CHECK(KindCode IN(N'PARKING',N'PET',N'FURNITURE',N'STORAGE')));
/* SHORT STAYS (V2j, E7). Summer, intern, conference and partner enquiries and blocks. */
IF OBJECT_ID(N'dw.FactShortStay',N'U') IS NULL CREATE TABLE dw.FactShortStay(
 ShortStayKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, BookingCode NVARCHAR(40) NOT NULL, SegmentCode NVARCHAR(12) NOT NULL, Beds INT NOT NULL,
 NightlyRate DECIMAL(19,4) NOT NULL, ArrivalDate DATE NOT NULL, DepartureDate DATE NOT NULL, EnquiryDate DATE NOT NULL, QuotedDate DATE NULL, HeldDate DATE NULL, ConfirmedDate DATE NULL,
 CONSTRAINT UQ_ShortStay_Code UNIQUE(BookingCode),
 CONSTRAINT FK_ShortStay_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ShortStay_Segment CHECK(SegmentCode IN(N'INTERN',N'CONFERENCE',N'SUMMER',N'PARTNER')),
 CONSTRAINT CK_ShortStay_Values CHECK(Beds>0 AND NightlyRate>0 AND DepartureDate>ArrivalDate));
/* MOVE-IN DAYS (V2k, E8). Arrival slots and who booked them, with what happened on the day. */
IF OBJECT_ID(N'dw.FactArrivalSlot',N'U') IS NULL CREATE TABLE dw.FactArrivalSlot(
 ArrivalSlotKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, SlotStart DATETIME2(0) NOT NULL, Capacity INT NOT NULL, StaffCount INT NOT NULL,
 CONSTRAINT UQ_ArrivalSlot UNIQUE(PropertyKey,SlotStart),
 CONSTRAINT FK_ArrivalSlot_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ArrivalSlot_Values CHECK(Capacity>0 AND StaffCount>0));
IF OBJECT_ID(N'dw.FactArrival',N'U') IS NULL CREATE TABLE dw.FactArrival(
 ArrivalKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LeaseKey BIGINT NOT NULL, SlotStart DATETIME2(0) NOT NULL, BookedDate DATE NOT NULL,
 ArrivedDate DATE NULL, QueueMinutes INT NULL, IssueCode NVARCHAR(16) NULL,
 CONSTRAINT UQ_Arrival_Lease UNIQUE(LeaseKey),
 CONSTRAINT FK_Arrival_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Arrival_Lease FOREIGN KEY(LeaseKey) REFERENCES dw.FactLeaseAgreement(LeaseKey),
 CONSTRAINT CK_Arrival_Issue CHECK(IssueCode IS NULL OR IssueCode IN(N'CLEANING',N'DAMAGE',N'KEY_FOB',N'INTERNET',N'APPLIANCE',N'FURNITURE')));
/* EARLY WARNING (collaboration C5, docs/collaboration-c5-plan.md). A heads-up is something a member of staff says may happen. A knock-on alert tells another team that one team's
   problem may affect them; one row per rule, subject, ISO week and receiver. The horizon itself is computed, not stored. */
IF OBJECT_ID(N'app.HeadsUp',N'U') IS NULL CREATE TABLE app.HeadsUp(
 HeadsUpKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NOT NULL, NoteText NVARCHAR(300) NOT NULL,
 ExpectedDate DATE NOT NULL, RaisedByUserKey BIGINT NOT NULL, RaisedAtUtc DATETIME2(3) NOT NULL, OwnerUserKey BIGINT NULL, OutcomeCode NVARCHAR(16) NULL, ClosedByUserKey BIGINT NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_HeadsUp_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_HeadsUp_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_HeadsUp_RaisedBy FOREIGN KEY(RaisedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_HeadsUp_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_HeadsUp_ClosedBy FOREIGN KEY(ClosedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_HeadsUp_Outcome CHECK((OutcomeCode IS NULL AND ClosedAtUtc IS NULL) OR (OutcomeCode IN(N'HAPPENED',N'PREVENTED',N'DID_NOT_HAPPEN') AND ClosedAtUtc IS NOT NULL)));
IF OBJECT_ID(N'ops.KnockOnRule',N'U') IS NULL CREATE TABLE ops.KnockOnRule(
 KnockOnRuleKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(30) NOT NULL, IsEnabled BIT NOT NULL DEFAULT(1), UpdatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_KnockOnRule_Code UNIQUE(RuleCode));
IF OBJECT_ID(N'app.KnockOnAlert',N'U') IS NULL CREATE TABLE app.KnockOnAlert(
 KnockOnAlertKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), KnockOnRuleKey BIGINT NOT NULL, SubjectCode NVARCHAR(80) NOT NULL, PropertyKey BIGINT NULL,
 PeriodCode NVARCHAR(10) NOT NULL, RecipientUserKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NULL, WhatText NVARCHAR(200) NOT NULL, RaisedAtUtc DATETIME2(3) NOT NULL,
 ResponseCode NVARCHAR(12) NULL, RespondedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_KnockOnAlert_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_KnockOnAlert_Once UNIQUE(KnockOnRuleKey,SubjectCode,PeriodCode,RecipientUserKey),
 CONSTRAINT FK_KnockOnAlert_Rule FOREIGN KEY(KnockOnRuleKey) REFERENCES ops.KnockOnRule(KnockOnRuleKey),
 CONSTRAINT FK_KnockOnAlert_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_KnockOnAlert_Recipient FOREIGN KEY(RecipientUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_KnockOnAlert_Response CHECK(ResponseCode IS NULL OR ResponseCode IN(N'USEFUL',N'NOT_RELEVANT',N'CASE')));
GO

/* Operating cycles and write-once commentary (collaboration C7). A cycle is one run of a template for a period; its steps carry their own owner and date, so changing a template leaves a
   running cycle alone. Commentary is one block per place, period and subject. */
IF OBJECT_ID(N'app.Cycle',N'U') IS NULL CREATE TABLE app.Cycle(
 CycleKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), TemplateCode NVARCHAR(30) NOT NULL, PeriodStartDate DATE NOT NULL,
 StartedByUserKey BIGINT NOT NULL, StartedAtUtc DATETIME2(3) NOT NULL, CompletedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Cycle_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_Cycle_Period UNIQUE(TemplateCode,PeriodStartDate),
 CONSTRAINT FK_Cycle_StartedBy FOREIGN KEY(StartedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.CycleStep',N'U') IS NULL CREATE TABLE app.CycleStep(
 CycleStepKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CycleKey BIGINT NOT NULL, StepCode NVARCHAR(30) NOT NULL, Title NVARCHAR(100) NOT NULL,
 PropertyKey BIGINT NULL, DutyCode NVARCHAR(20) NULL, RoleCode NVARCHAR(40) NULL, OwnerUserKey BIGINT NULL, DueDate DATE NOT NULL, EvidenceCode NVARCHAR(30) NULL,
 AfterCodes NVARCHAR(300) NOT NULL DEFAULT N'', Position INT NOT NULL, StateCode NVARCHAR(10) NOT NULL, OpenedAtUtc DATETIME2(3) NULL, CompletedAtUtc DATETIME2(3) NULL,
 CompletedByUserKey BIGINT NULL, NoteText NVARCHAR(300) NULL, OverdueToldAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_CycleStep_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_CycleStep_Once UNIQUE(CycleKey,StepCode,PropertyKey),
 CONSTRAINT FK_CycleStep_Cycle FOREIGN KEY(CycleKey) REFERENCES app.Cycle(CycleKey),
 CONSTRAINT FK_CycleStep_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CycleStep_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CycleStep_CompletedBy FOREIGN KEY(CompletedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CycleStep_State CHECK(StateCode IN(N'WAITING',N'OPEN',N'DONE')));
/* A change to a template: a new due day for one of its steps, or a step a manager added (with a title and a duty). */
IF OBJECT_ID(N'app.CycleTemplateStep',N'U') IS NULL CREATE TABLE app.CycleTemplateStep(
 CycleTemplateStepKey BIGINT IDENTITY PRIMARY KEY, TemplateCode NVARCHAR(30) NOT NULL, StepCode NVARCHAR(30) NOT NULL, Title NVARCHAR(100) NULL, DutyCode NVARCHAR(20) NULL,
 DueDay INT NOT NULL, PerProperty BIT NOT NULL DEFAULT(0), AfterCodes NVARCHAR(300) NOT NULL DEFAULT N'', UpdatedByUserKey BIGINT NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_CycleTemplateStep UNIQUE(TemplateCode,StepCode),
 CONSTRAINT FK_CycleTemplateStep_User FOREIGN KEY(UpdatedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.Commentary',N'U') IS NULL CREATE TABLE app.Commentary(
 CommentaryKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), LevelCode NVARCHAR(10) NOT NULL, PropertyKey BIGINT NULL, RegionKey BIGINT NULL,
 OrganizationKey BIGINT NULL, PeriodStartDate DATE NOT NULL, SubjectCode NVARCHAR(40) NOT NULL, WhatText NVARCHAR(600) NOT NULL, WhyText NVARCHAR(600) NULL, DoingText NVARCHAR(600) NULL,
 HelpText NVARCHAR(600) NULL, StatusCode NVARCHAR(10) NOT NULL, AuthorUserKey BIGINT NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL, SubmittedAtUtc DATETIME2(3) NULL,
 ReviewedByUserKey BIGINT NULL, ReviewedAtUtc DATETIME2(3) NULL, ReviewedActual DECIMAL(19,4) NULL, ReviewedBudget DECIMAL(19,4) NULL, LockedByUserKey BIGINT NULL,
 LockedAtUtc DATETIME2(3) NULL, ReturnQuestion NVARCHAR(300) NULL,
 CONSTRAINT UQ_Commentary_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_Commentary_Once UNIQUE(LevelCode,PeriodStartDate,SubjectCode,PropertyKey,RegionKey,OrganizationKey),
 CONSTRAINT FK_Commentary_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Commentary_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT FK_Commentary_Organization FOREIGN KEY(OrganizationKey) REFERENCES dw.DimOrganization(OrganizationKey),
 CONSTRAINT FK_Commentary_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Commentary_Reviewer FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Commentary_LockedBy FOREIGN KEY(LockedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Commentary_Status CHECK(StatusCode IN(N'DRAFT',N'SUBMITTED',N'REVIEWED',N'LOCKED')),
 CONSTRAINT CK_Commentary_Level CHECK((LevelCode=N'PROPERTY' AND PropertyKey IS NOT NULL AND RegionKey IS NULL AND OrganizationKey IS NULL)
   OR (LevelCode=N'REGION' AND RegionKey IS NOT NULL AND PropertyKey IS NULL AND OrganizationKey IS NULL)
   OR (LevelCode=N'PORTFOLIO' AND OrganizationKey IS NOT NULL AND PropertyKey IS NULL AND RegionKey IS NULL)));
/* The locked blocks chosen to go out with a partner pack (COM-04). */
IF OBJECT_ID(N'app.PartnerPackBlock',N'U') IS NULL CREATE TABLE app.PartnerPackBlock(
 PartnerPackBlockKey BIGINT IDENTITY PRIMARY KEY, PartnerPackKey BIGINT NOT NULL, CommentaryKey BIGINT NOT NULL, AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_PartnerPackBlock UNIQUE(PartnerPackKey,CommentaryKey),
 CONSTRAINT FK_PartnerPackBlock_Pack FOREIGN KEY(PartnerPackKey) REFERENCES app.PartnerPack(PartnerPackKey),
 CONSTRAINT FK_PartnerPackBlock_Commentary FOREIGN KEY(CommentaryKey) REFERENCES app.Commentary(CommentaryKey),
 CONSTRAINT FK_PartnerPackBlock_User FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey));
GO
/* PROPERTY TAX (industry expansion V3a, E9). One assessment a property a year, its appeal window and what came of an appeal. Read-only to the API. */
IF OBJECT_ID(N'dw.FactTaxAssessment',N'U') IS NULL CREATE TABLE dw.FactTaxAssessment(
 TaxAssessmentKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, TaxYear INT NOT NULL, AssessedValue DECIMAL(19,4) NOT NULL, TaxRate DECIMAL(9,6) NOT NULL, BudgetTax DECIMAL(19,4) NOT NULL,
 NoticeDate DATE NOT NULL, AppealDeadline DATE NOT NULL, PaymentDueDate DATE NOT NULL, FiledDate DATE NULL, DecidedDate DATE NULL, ResultCode NVARCHAR(12) NULL, ReducedValue DECIMAL(19,4) NULL,
 CONSTRAINT UQ_TaxAssessment_Year UNIQUE(PropertyKey,TaxYear),
 CONSTRAINT FK_TaxAssessment_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_TaxAssessment_Result CHECK(ResultCode IS NULL OR ResultCode IN(N'WON',N'SETTLED',N'LOST')),
 CONSTRAINT CK_TaxAssessment_Dates CHECK(AppealDeadline>=NoticeDate));
GO
/* CASH, RESERVES AND HEDGES (industry expansion V3b, E10). Weekly receipts and payments by property and owning entity, reserves and interest-rate caps. No account number,
   bank or payment instruction is held. Read-only to the API. */
IF OBJECT_ID(N'dw.FactCashWeek',N'U') IS NULL CREATE TABLE dw.FactCashWeek(
 CashWeekKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, LegalEntityKey BIGINT NOT NULL, WeekStart DATE NOT NULL,
 Receipts DECIMAL(19,4) NOT NULL, Payments DECIMAL(19,4) NOT NULL, ClosingBalance DECIMAL(19,4) NOT NULL, PlannedNet DECIMAL(19,4) NOT NULL, FloorBalance DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_CashWeek UNIQUE(PropertyKey,WeekStart),
 CONSTRAINT FK_CashWeek_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_CashWeek_Entity FOREIGN KEY(LegalEntityKey) REFERENCES dw.DimLegalEntity(LegalEntityKey));
IF OBJECT_ID(N'dw.FactReserve',N'U') IS NULL CREATE TABLE dw.FactReserve(
 ReserveKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, ReserveCode NVARCHAR(16) NOT NULL, AsOfDate DATE NOT NULL, RequiredAmount DECIMAL(19,4) NOT NULL, BalanceAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Reserve UNIQUE(PropertyKey,ReserveCode,AsOfDate),
 CONSTRAINT FK_Reserve_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Reserve_Code CHECK(ReserveCode IN(N'REPLACEMENT',N'TAX',N'INSURANCE')));
IF OBJECT_ID(N'dw.FactRateHedge',N'U') IS NULL CREATE TABLE dw.FactRateHedge(
 RateHedgeKey BIGINT IDENTITY PRIMARY KEY, LoanKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, StrikePercent DECIMAL(7,4) NOT NULL, StartDate DATE NOT NULL, ExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_RateHedge UNIQUE(LoanKey,StartDate),
 CONSTRAINT FK_RateHedge_Loan FOREIGN KEY(LoanKey) REFERENCES dw.FactLoan(LoanKey),
 CONSTRAINT FK_RateHedge_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_RateHedge_Dates CHECK(ExpiryDate>StartDate));
GO
/* ACQUISITIONS AND DISPOSALS (industry expansion V3c, E11). Fictional targets and disposals, the stages they reached, diligence and comparable sales. Each deal is anchored to a property
   for scope. Read-only to the API; what is decided is an app.ReviewRecord. */
IF OBJECT_ID(N'dw.FactDeal',N'U') IS NULL CREATE TABLE dw.FactDeal(
 DealKey BIGINT IDENTITY PRIMARY KEY, DealCode NVARCHAR(20) NOT NULL, DealName NVARCHAR(120) NOT NULL, DirectionCode NVARCHAR(12) NOT NULL, CampusKey BIGINT NOT NULL, AnchorPropertyKey BIGINT NOT NULL,
 Beds INT NOT NULL, Price DECIMAL(19,4) NOT NULL, CapRate DECIMAL(9,6) NOT NULL, DecisionDate DATE NULL, PlanX DECIMAL(5,2) NOT NULL, PlanY DECIMAL(5,2) NOT NULL,
 CONSTRAINT UQ_Deal_Code UNIQUE(DealCode),
 CONSTRAINT FK_Deal_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT FK_Deal_Property FOREIGN KEY(AnchorPropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Deal_Direction CHECK(DirectionCode IN(N'ACQUISITION',N'DISPOSAL')),
 CONSTRAINT CK_Deal_Size CHECK(Beds>0 AND Price>=0 AND CapRate>0));
IF OBJECT_ID(N'dw.FactDealStage',N'U') IS NULL CREATE TABLE dw.FactDealStage(
 DealStageKey BIGINT IDENTITY PRIMARY KEY, DealKey BIGINT NOT NULL, StageCode NVARCHAR(14) NOT NULL, EnteredDate DATE NOT NULL,
 CONSTRAINT UQ_DealStage UNIQUE(DealKey,StageCode),
 CONSTRAINT FK_DealStage_Deal FOREIGN KEY(DealKey) REFERENCES dw.FactDeal(DealKey),
 CONSTRAINT CK_DealStage_Code CHECK(StageCode IN(N'SCREENING',N'UNDERWRITING',N'DILIGENCE',N'COMMITTEE',N'CLOSED',N'DROPPED')));
IF OBJECT_ID(N'dw.FactDealDiligence',N'U') IS NULL CREATE TABLE dw.FactDealDiligence(
 DealDiligenceKey BIGINT IDENTITY PRIMARY KEY, DealKey BIGINT NOT NULL, ItemCode NVARCHAR(16) NOT NULL, Title NVARCHAR(120) NOT NULL, OpenedDate DATE NOT NULL, DueDate DATE NOT NULL, CompletedDate DATE NULL,
 CONSTRAINT UQ_DealDiligence UNIQUE(DealKey,ItemCode),
 CONSTRAINT FK_DealDiligence_Deal FOREIGN KEY(DealKey) REFERENCES dw.FactDeal(DealKey));
IF OBJECT_ID(N'dw.FactComparableSale',N'U') IS NULL CREATE TABLE dw.FactComparableSale(
 ComparableSaleKey BIGINT IDENTITY PRIMARY KEY, SaleCode NVARCHAR(20) NOT NULL, CampusKey BIGINT NOT NULL, SaleDate DATE NOT NULL, Beds INT NOT NULL, Price DECIMAL(19,4) NOT NULL, CapRate DECIMAL(9,6) NOT NULL,
 CONSTRAINT UQ_ComparableSale_Code UNIQUE(SaleCode),
 CONSTRAINT FK_ComparableSale_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
GO
/* V6a: a public id, so the record can have a page. The default fills existing rows and the seeds' inserts. */
IF COL_LENGTH(N'dw.FactDeal',N'PublicId') IS NULL ALTER TABLE dw.FactDeal ADD PublicId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FactDeal_PublicId DEFAULT NEWID() CONSTRAINT UQ_FactDeal_PublicId UNIQUE;
GO
/* MANAGEMENT AGREEMENTS AND OWNER SERVICES (industry expansion V3d, E12). Fictional owners: fees, monthly service results, onboarding tasks and owner requests as codes. Read-only to the API. */
IF OBJECT_ID(N'dw.FactAgreement',N'U') IS NULL CREATE TABLE dw.FactAgreement(
 AgreementKey BIGINT IDENTITY PRIMARY KEY, AgreementCode NVARCHAR(20) NOT NULL, PropertyKey BIGINT NOT NULL, OwnerName NVARCHAR(120) NOT NULL, FeePercent DECIMAL(7,4) NOT NULL,
 StartDate DATE NOT NULL, EndDate DATE NOT NULL, NoticeDays INT NOT NULL,
 CONSTRAINT UQ_Agreement_Code UNIQUE(AgreementCode),
 CONSTRAINT FK_Agreement_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Agreement_Dates CHECK(EndDate>StartDate));
IF OBJECT_ID(N'dw.FactAgreementFee',N'U') IS NULL CREATE TABLE dw.FactAgreementFee(
 AgreementFeeKey BIGINT IDENTITY PRIMARY KEY, AgreementKey BIGINT NOT NULL, MonthStart DATE NOT NULL, BaseFee DECIMAL(19,4) NOT NULL, IncentiveFee DECIMAL(19,4) NOT NULL, Deduction DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_AgreementFee UNIQUE(AgreementKey,MonthStart),
 CONSTRAINT FK_AgreementFee_Agreement FOREIGN KEY(AgreementKey) REFERENCES dw.FactAgreement(AgreementKey));
IF OBJECT_ID(N'dw.FactServiceResult',N'U') IS NULL CREATE TABLE dw.FactServiceResult(
 ServiceResultKey BIGINT IDENTITY PRIMARY KEY, AgreementKey BIGINT NOT NULL, MonthStart DATE NOT NULL, MeasureCode NVARCHAR(20) NOT NULL, Actual DECIMAL(9,6) NOT NULL, Threshold DECIMAL(9,6) NOT NULL,
 HigherIsBetter BIT NOT NULL, Deduction DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_ServiceResult UNIQUE(AgreementKey,MonthStart,MeasureCode),
 CONSTRAINT FK_ServiceResult_Agreement FOREIGN KEY(AgreementKey) REFERENCES dw.FactAgreement(AgreementKey),
 CONSTRAINT CK_ServiceResult_Measure CHECK(MeasureCode IN(N'OCCUPANCY',N'ORDERS_ON_TIME',N'COLLECTIONS',N'RESIDENT_SCORE')));
IF OBJECT_ID(N'dw.FactOnboardingTask',N'U') IS NULL CREATE TABLE dw.FactOnboardingTask(
 OnboardingTaskKey BIGINT IDENTITY PRIMARY KEY, AgreementKey BIGINT NOT NULL, TaskCode NVARCHAR(16) NOT NULL, Title NVARCHAR(120) NOT NULL, DueDate DATE NOT NULL, CompletedDate DATE NULL,
 CONSTRAINT UQ_OnboardingTask UNIQUE(AgreementKey,TaskCode),
 CONSTRAINT FK_OnboardingTask_Agreement FOREIGN KEY(AgreementKey) REFERENCES dw.FactAgreement(AgreementKey));
IF OBJECT_ID(N'dw.FactOwnerRequest',N'U') IS NULL CREATE TABLE dw.FactOwnerRequest(
 OwnerRequestKey BIGINT IDENTITY PRIMARY KEY, RequestCode NVARCHAR(30) NOT NULL, AgreementKey BIGINT NOT NULL, TopicCode NVARCHAR(20) NOT NULL, RaisedDate DATE NOT NULL, DueDate DATE NOT NULL, AnsweredDate DATE NULL,
 CONSTRAINT UQ_OwnerRequest_Code UNIQUE(RequestCode),
 CONSTRAINT FK_OwnerRequest_Agreement FOREIGN KEY(AgreementKey) REFERENCES dw.FactAgreement(AgreementKey));
GO
/* EMERGENCIES AND CONTINUITY (industry expansion V3e, E13). Fictional events, hazard levels and plan and drill dates. Not an alerting or dispatch system. Read-only to the API. */
IF OBJECT_ID(N'dw.FactEmergencyEvent',N'U') IS NULL CREATE TABLE dw.FactEmergencyEvent(
 EmergencyEventKey BIGINT IDENTITY PRIMARY KEY, EventCode NVARCHAR(20) NOT NULL, PropertyKey BIGINT NOT NULL, HazardCode NVARCHAR(10) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NULL,
 DamageEstimate DECIMAL(19,4) NOT NULL, AffectedBuildings NVARCHAR(200) NOT NULL,
 CONSTRAINT UQ_EmergencyEvent_Code UNIQUE(EventCode),
 CONSTRAINT FK_EmergencyEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_EmergencyEvent_Hazard CHECK(HazardCode IN(N'STORM',N'FLOOD',N'FIRE',N'HEAT',N'WINTER',N'POWER')));
IF OBJECT_ID(N'dw.FactEventDay',N'U') IS NULL CREATE TABLE dw.FactEventDay(
 EventDayKey BIGINT IDENTITY PRIMARY KEY, EmergencyEventKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, DayDate DATE NOT NULL, BedsOut INT NOT NULL,
 CONSTRAINT UQ_EventDay UNIQUE(EmergencyEventKey,DayDate),
 CONSTRAINT FK_EventDay_Event FOREIGN KEY(EmergencyEventKey) REFERENCES dw.FactEmergencyEvent(EmergencyEventKey),
 CONSTRAINT FK_EventDay_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactHazardExposure',N'U') IS NULL CREATE TABLE dw.FactHazardExposure(
 HazardExposureKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, HazardCode NVARCHAR(10) NOT NULL, LevelNumber TINYINT NOT NULL,
 CONSTRAINT UQ_HazardExposure UNIQUE(PropertyKey,HazardCode),
 CONSTRAINT FK_HazardExposure_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_HazardExposure_Level CHECK(LevelNumber BETWEEN 0 AND 3));
IF OBJECT_ID(N'dw.FactContinuityPlan',N'U') IS NULL CREATE TABLE dw.FactContinuityPlan(
 ContinuityPlanKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, PlanReviewedDate DATE NULL, LastDrillDate DATE NULL, InsuredValue DECIMAL(19,4) NOT NULL, Deductible DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_ContinuityPlan UNIQUE(PropertyKey),
 CONSTRAINT FK_ContinuityPlan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* ENERGY AND SUSTAINABILITY (industry expansion V3f, E14). Whole-year energy and floor area, fictional local limits, waste and proposed projects. Read-only to the API. */
IF OBJECT_ID(N'dw.FactEnergyYear',N'U') IS NULL CREATE TABLE dw.FactEnergyYear(
 EnergyYearKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CalendarYear INT NOT NULL, FloorAreaSqFt DECIMAL(19,4) NOT NULL, EnergyKbtu DECIMAL(19,4) NOT NULL,
 LimitIntensity DECIMAL(9,2) NULL, LimitFromYear INT NULL, FilingDueDate DATE NULL, FiledDate DATE NULL,
 CONSTRAINT UQ_EnergyYear UNIQUE(PropertyKey,CalendarYear),
 CONSTRAINT FK_EnergyYear_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_EnergyYear_Area CHECK(FloorAreaSqFt>0 AND EnergyKbtu>=0));
IF OBJECT_ID(N'dw.FactWaste',N'U') IS NULL CREATE TABLE dw.FactWaste(
 WasteKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CalendarYear INT NOT NULL, StreamCode NVARCHAR(12) NOT NULL, Tonnes DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Waste UNIQUE(PropertyKey,CalendarYear,StreamCode),
 CONSTRAINT FK_Waste_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Waste_Stream CHECK(StreamCode IN(N'LANDFILL',N'RECYCLING',N'COMPOST',N'DONATION')));
IF OBJECT_ID(N'dw.FactEnergyProject',N'U') IS NULL CREATE TABLE dw.FactEnergyProject(
 EnergyProjectKey BIGINT IDENTITY PRIMARY KEY, ProjectCode NVARCHAR(20) NOT NULL, PropertyKey BIGINT NOT NULL, Title NVARCHAR(120) NOT NULL, SavingShare DECIMAL(9,6) NOT NULL, Cost DECIMAL(19,4) NOT NULL, ProposedDate DATE NOT NULL,
 CONSTRAINT UQ_EnergyProject_Code UNIQUE(ProjectCode),
 CONSTRAINT FK_EnergyProject_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* LICENCES, TRAINING AND RULE CHANGES (industry expansion V3g, E15). Fictional dates and counts; no person's training record. Read-only to the API. */
IF OBJECT_ID(N'dw.FactLicence',N'U') IS NULL CREATE TABLE dw.FactLicence(
 LicenceKey BIGINT IDENTITY PRIMARY KEY, LicenceCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, TypeCode NVARCHAR(12) NOT NULL, IssuedDate DATE NOT NULL, ExpiryDate DATE NOT NULL,
 CONSTRAINT UQ_Licence_Code UNIQUE(LicenceCode),
 CONSTRAINT FK_Licence_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Licence_Type CHECK(TypeCode IN(N'RENTAL',N'ELEVATOR',N'FIRE',N'BOILER',N'POOL')),
 CONSTRAINT CK_Licence_Dates CHECK(ExpiryDate>IssuedDate));
IF OBJECT_ID(N'dw.FactTrainingCoverage',N'U') IS NULL CREATE TABLE dw.FactTrainingCoverage(
 TrainingCoverageKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, CourseCode NVARCHAR(20) NOT NULL, AsOfDate DATE NOT NULL, RoleCount INT NOT NULL, TrainedCount INT NOT NULL,
 CONSTRAINT UQ_TrainingCoverage UNIQUE(PropertyKey,CourseCode,AsOfDate),
 CONSTRAINT FK_TrainingCoverage_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_TrainingCoverage_Counts CHECK(RoleCount>=0 AND TrainedCount>=0));
IF OBJECT_ID(N'dw.FactRuleChange',N'U') IS NULL CREATE TABLE dw.FactRuleChange(
 RuleChangeKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(20) NOT NULL, RegionKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, PublishedDate DATE NOT NULL, EffectiveDate DATE NOT NULL, AssessedDate DATE NULL,
 CONSTRAINT UQ_RuleChange_Code UNIQUE(RuleCode),
 CONSTRAINT FK_RuleChange_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey));
GO
/* FURNITURE, PESTS, WATER AND MOULD (industry expansion V3h, E16). The state of each unit's furniture and coded reports about a unit. No resident is named. Read-only to the API. */
IF OBJECT_ID(N'dw.FactFurniture',N'U') IS NULL CREATE TABLE dw.FactFurniture(
 FurnitureKey BIGINT IDENTITY PRIMARY KEY, UnitKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ConditionCode NVARCHAR(8) NOT NULL, InstalledDate DATE NOT NULL, ReplacementCost DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Furniture_Unit UNIQUE(UnitKey),
 CONSTRAINT FK_Furniture_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_Furniture_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Furniture_Condition CHECK(ConditionCode IN(N'GOOD',N'FAIR',N'POOR')));
IF OBJECT_ID(N'dw.FactUnitIssue',N'U') IS NULL CREATE TABLE dw.FactUnitIssue(
 UnitIssueKey BIGINT IDENTITY PRIMARY KEY, ReportCode NVARCHAR(30) NOT NULL, UnitKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, IssueCode NVARCHAR(8) NOT NULL, ReportedDate DATE NOT NULL, ClearedDate DATE NULL,
 CONSTRAINT UQ_UnitIssue_Code UNIQUE(ReportCode),
 CONSTRAINT FK_UnitIssue_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_UnitIssue_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_UnitIssue_Code CHECK(IssueCode IN(N'PEST',N'LEAK',N'MOULD')),
 CONSTRAINT CK_UnitIssue_Dates CHECK(ClearedDate IS NULL OR ClearedDate>=ReportedDate));
GO
/* OPENING A NEW BUILDING (industry expansion V3i, E27). A programme of dependent items with their forecasts over time, the units to be handed over and the punch list. Read-only to the API. */
IF OBJECT_ID(N'dw.FactOpening',N'U') IS NULL CREATE TABLE dw.FactOpening(
 OpeningKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, ProjectKey BIGINT NOT NULL, PlannedOpenDate DATE NOT NULL,
 CONSTRAINT UQ_Opening_Project UNIQUE(ProjectKey),
 CONSTRAINT FK_Opening_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_Opening_Project FOREIGN KEY(ProjectKey) REFERENCES dw.DimProject(ProjectKey));
IF OBJECT_ID(N'dw.FactOpeningItem',N'U') IS NULL CREATE TABLE dw.FactOpeningItem(
 OpeningItemKey BIGINT IDENTITY PRIMARY KEY, OpeningKey BIGINT NOT NULL, ItemCode NVARCHAR(16) NOT NULL, WorkstreamCode NVARCHAR(16) NOT NULL, Title NVARCHAR(120) NOT NULL, DependsOn NVARCHAR(200) NOT NULL,
 StartDate DATE NOT NULL, PlannedDate DATE NOT NULL, CompletedDate DATE NULL,
 CONSTRAINT UQ_OpeningItem UNIQUE(OpeningKey,ItemCode),
 CONSTRAINT FK_OpeningItem_Opening FOREIGN KEY(OpeningKey) REFERENCES dw.FactOpening(OpeningKey));
IF OBJECT_ID(N'dw.FactOpeningForecast',N'U') IS NULL CREATE TABLE dw.FactOpeningForecast(
 OpeningForecastKey BIGINT IDENTITY PRIMARY KEY, OpeningItemKey BIGINT NOT NULL, ForecastOn DATE NOT NULL, ForecastDate DATE NOT NULL,
 CONSTRAINT UQ_OpeningForecast UNIQUE(OpeningItemKey,ForecastOn),
 CONSTRAINT FK_OpeningForecast_Item FOREIGN KEY(OpeningItemKey) REFERENCES dw.FactOpeningItem(OpeningItemKey));
IF OBJECT_ID(N'dw.FactOpeningUnit',N'U') IS NULL CREATE TABLE dw.FactOpeningUnit(
 OpeningUnitKey BIGINT IDENTITY PRIMARY KEY, OpeningKey BIGINT NOT NULL, UnitLabel NVARCHAR(16) NOT NULL, FloorNumber TINYINT NOT NULL, ForecastReadyDate DATE NOT NULL, ReadyDate DATE NULL, SignedBeds INT NOT NULL,
 CONSTRAINT UQ_OpeningUnit UNIQUE(OpeningKey,UnitLabel),
 CONSTRAINT FK_OpeningUnit_Opening FOREIGN KEY(OpeningKey) REFERENCES dw.FactOpening(OpeningKey));
IF OBJECT_ID(N'dw.FactPunchWeek',N'U') IS NULL CREATE TABLE dw.FactPunchWeek(
 PunchWeekKey BIGINT IDENTITY PRIMARY KEY, OpeningKey BIGINT NOT NULL, WeekStart DATE NOT NULL, OpenItems INT NOT NULL,
 CONSTRAINT UQ_PunchWeek UNIQUE(OpeningKey,WeekStart),
 CONSTRAINT FK_PunchWeek_Opening FOREIGN KEY(OpeningKey) REFERENCES dw.FactOpening(OpeningKey));
GO
/* INCIDENT COMMAND AND RESIDENT NOTICES (collaboration C6, docs/collaboration-c6-plan.md). Not an alarm system. The log is append only; "reachable and safe" holds no location. */
IF OBJECT_ID(N'app.Incident',N'U') IS NULL CREATE TABLE app.Incident(
 IncidentKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), TypeCode NVARCHAR(12) NOT NULL, SeverityCode NVARCHAR(10) NOT NULL, Title NVARCHAR(80) NOT NULL, StateCode NVARCHAR(12) NOT NULL,
 DeclaredByUserKey BIGINT NOT NULL, DeclaredAtUtc DATETIME2(3) NOT NULL, ReportDueAtUtc DATETIME2(3) NULL, ReportFlaggedAtUtc DATETIME2(3) NULL, StoodDownAtUtc DATETIME2(3) NULL, ClosedAtUtc DATETIME2(3) NULL,
 StatusText NVARCHAR(160) NULL, StatusStateCode NVARCHAR(10) NULL, StatusByUserKey BIGINT NULL, StatusApprovedByUserKey BIGINT NULL, StatusAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Incident_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Incident_DeclaredBy FOREIGN KEY(DeclaredByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Incident_StatusBy FOREIGN KEY(StatusByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Incident_StatusApprovedBy FOREIGN KEY(StatusApprovedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Incident_Type CHECK(TypeCode IN(N'STORM',N'FLOOD',N'FIRE',N'HEAT',N'WINTER',N'POWER',N'LEAK',N'OUTAGE',N'OTHER')),
 CONSTRAINT CK_Incident_Severity CHECK(SeverityCode IN(N'CRITICAL',N'SERIOUS',N'MINOR')),
 CONSTRAINT CK_Incident_State CHECK(StateCode IN(N'OPEN',N'STOOD_DOWN',N'CLOSED')),
 CONSTRAINT CK_Incident_StatusState CHECK(StatusStateCode IS NULL OR StatusStateCode IN(N'DRAFT',N'APPROVED')),
 CONSTRAINT CK_Incident_StatusSeparation CHECK(StatusApprovedByUserKey IS NULL OR StatusApprovedByUserKey<>StatusByUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Incident_State' AND object_id=OBJECT_ID(N'app.Incident')) CREATE INDEX IX_Incident_State ON app.Incident(StateCode,DeclaredAtUtc);
IF OBJECT_ID(N'app.IncidentProperty',N'U') IS NULL CREATE TABLE app.IncidentProperty(
 IncidentPropertyKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT UQ_IncidentProperty UNIQUE(IncidentKey,PropertyKey),
 CONSTRAINT FK_IncidentProperty_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'app.IncidentRole',N'U') IS NULL CREATE TABLE app.IncidentRole(
 IncidentRoleKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, RoleCode NVARCHAR(14) NOT NULL, AppUserKey BIGINT NOT NULL, OfferedToUserKey BIGINT NULL, OfferedAtUtc DATETIME2(3) NULL, SinceUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_IncidentRole UNIQUE(IncidentKey,RoleCode),
 CONSTRAINT FK_IncidentRole_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentRole_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_IncidentRole_Offered FOREIGN KEY(OfferedToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_IncidentRole_Code CHECK(RoleCode IN(N'LEAD',N'OPERATIONS',N'COMMUNICATIONS',N'RECORDS')));
IF OBJECT_ID(N'app.IncidentLogEntry',N'U') IS NULL CREATE TABLE app.IncidentLogEntry(
 IncidentLogEntryKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, BodyText NVARCHAR(300) NOT NULL, ByUserKey BIGINT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_IncidentLog_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentLog_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_IncidentLog_Kind CHECK(KindCode IN(N'DECLARED',N'NOTE',N'ROLE',N'REPORT',N'TASK',N'STATUS',N'SEVERITY',N'STOOD_DOWN',N'REVIEW',N'ESCALATION')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_IncidentLog_Incident' AND object_id=OBJECT_ID(N'app.IncidentLogEntry')) CREATE INDEX IX_IncidentLog_Incident ON app.IncidentLogEntry(IncidentKey,IncidentLogEntryKey);
IF OBJECT_ID(N'app.SituationReport',N'U') IS NULL CREATE TABLE app.SituationReport(
 SituationReportKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, ReportNumber INT NOT NULL, HappeningText NVARCHAR(400) NOT NULL, DoingText NVARCHAR(400) NOT NULL, NextText NVARCHAR(400) NOT NULL,
 ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SituationReport UNIQUE(IncidentKey,ReportNumber),
 CONSTRAINT FK_SituationReport_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_SituationReport_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
/* PhaseCode AFTER is a follow-up from the after-action review (INC-07). */
IF OBJECT_ID(N'app.IncidentTask',N'U') IS NULL CREATE TABLE app.IncidentTask(
 IncidentTaskKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), IncidentKey BIGINT NOT NULL, PhaseCode NVARCHAR(8) NOT NULL, StepCode NVARCHAR(30) NULL, RoleCode NVARCHAR(14) NOT NULL, Title NVARCHAR(120) NOT NULL,
 AssigneeUserKey BIGINT NULL, DueDate DATE NULL, DoneByUserKey BIGINT NULL, DoneAtUtc DATETIME2(3) NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_IncidentTask_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_IncidentTask_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentTask_Assignee FOREIGN KEY(AssigneeUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_IncidentTask_DoneBy FOREIGN KEY(DoneByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_IncidentTask_Phase CHECK(PhaseCode IN(N'DURING',N'AFTER')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_IncidentTask_Incident' AND object_id=OBJECT_ID(N'app.IncidentTask')) CREATE INDEX IX_IncidentTask_Incident ON app.IncidentTask(IncidentKey);
IF OBJECT_ID(N'app.IncidentCheck',N'U') IS NULL CREATE TABLE app.IncidentCheck(
 IncidentCheckKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, AskedAtUtc DATETIME2(3) NOT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_IncidentCheck UNIQUE(IncidentKey,AppUserKey),
 CONSTRAINT FK_IncidentCheck_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentCheck_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.IncidentReview',N'U') IS NULL CREATE TABLE app.IncidentReview(
 IncidentReviewKey BIGINT IDENTITY PRIMARY KEY, IncidentKey BIGINT NOT NULL, WentWellText NVARCHAR(600) NOT NULL, ToChangeText NVARCHAR(600) NOT NULL, PlaybookText NVARCHAR(600) NULL, ByUserKey BIGINT NOT NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_IncidentReview UNIQUE(IncidentKey),
 CONSTRAINT FK_IncidentReview_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_IncidentReview_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey));
/* RES-01..05. Composed from required parts, sent to residents' updates through the touchpoint store, always approved by a second person. */
IF OBJECT_ID(N'app.ResidentNotice',N'U') IS NULL CREATE TABLE app.ResidentNotice(
 ResidentNoticeKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, IncidentKey BIGINT NULL, TemplateCode NVARCHAR(12) NOT NULL,
 AudienceKind NVARCHAR(10) NOT NULL, AudienceCode NVARCHAR(40) NULL, TitleText NVARCHAR(80) NOT NULL, BodyText NVARCHAR(400) NOT NULL, FamilyCopy BIT NOT NULL DEFAULT(0), StateCode NVARCHAR(10) NOT NULL,
 ByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, SentCount INT NULL,
 CONSTRAINT UQ_ResidentNotice_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_ResidentNotice_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ResidentNotice_Incident FOREIGN KEY(IncidentKey) REFERENCES app.Incident(IncidentKey),
 CONSTRAINT FK_ResidentNotice_By FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_ResidentNotice_DecidedBy FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_ResidentNotice_Template CHECK(TemplateCode IN(N'ENTRY',N'OUTAGE',N'MOVEIN',N'DEPOSIT',N'RENEWAL',N'INCIDENT')),
 CONSTRAINT CK_ResidentNotice_Audience CHECK(AudienceKind IN(N'UNIT',N'BUILDING',N'PHASE',N'PROPERTY')),
 CONSTRAINT CK_ResidentNotice_Code CHECK((AudienceKind=N'PROPERTY' AND AudienceCode IS NULL) OR (AudienceKind<>N'PROPERTY' AND AudienceCode IS NOT NULL)),
 CONSTRAINT CK_ResidentNotice_Family CHECK(FamilyCopy=0 OR AudienceKind=N'PROPERTY'),
 CONSTRAINT CK_ResidentNotice_State CHECK(StateCode IN(N'PENDING',N'PUBLISHED',N'RETURNED',N'WITHDRAWN')),
 CONSTRAINT CK_ResidentNotice_Separation CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>ByUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ResidentNotice_Property' AND object_id=OBJECT_ID(N'app.ResidentNotice')) CREATE INDEX IX_ResidentNotice_Property ON app.ResidentNotice(PropertyKey,StateCode,CreatedAtUtc);
/* One temporary Slack channel per incident, archived at review (SLK-055: never the only route). */
IF COL_LENGTH(N'comm.SlackChannelBinding',N'IncidentKey') IS NULL ALTER TABLE comm.SlackChannelBinding ADD IncidentKey BIGINT NULL CONSTRAINT FK_SlackBinding_Incident FOREIGN KEY REFERENCES app.Incident(IncidentKey);
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackBinding_Purpose' AND definition NOT LIKE N'%INCIDENT%')
BEGIN
 ALTER TABLE comm.SlackChannelBinding DROP CONSTRAINT CK_SlackBinding_Purpose;
 ALTER TABLE comm.SlackChannelBinding ADD CONSTRAINT CK_SlackBinding_Purpose CHECK(PurposeCode IN(N'ANNOUNCE',N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY',N'DUTY',N'DATA',N'INCIDENT',N'TURN'));
END;
/* SL4: temporary turn-season channels, and commands, shortcuts and modals in the inbox. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackBinding_Purpose' AND definition NOT LIKE N'%TURN%')
BEGIN
 ALTER TABLE comm.SlackChannelBinding DROP CONSTRAINT CK_SlackBinding_Purpose;
 ALTER TABLE comm.SlackChannelBinding ADD CONSTRAINT CK_SlackBinding_Purpose CHECK(PurposeCode IN(N'ANNOUNCE',N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY',N'DUTY',N'DATA',N'INCIDENT',N'TURN'));
END;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackInbox_Kind' AND definition NOT LIKE N'%COMMAND%')
BEGIN
 ALTER TABLE comm.SlackInbox DROP CONSTRAINT CK_SlackInbox_Kind;
 ALTER TABLE comm.SlackInbox ADD CONSTRAINT CK_SlackInbox_Kind CHECK(KindCode IN(N'INTERACTION',N'EVENT',N'COMMAND',N'SHORTCUT',N'VIEW'));
END;
GO
/* FEES AND PRICE DISCLOSURE (industry expansion V4a, E17). The fee schedule by property, what each listing showed when checked and the disclosure rule by region. Fictional rules. Read-only to the API. */
IF OBJECT_ID(N'dw.FactFee',N'U') IS NULL CREATE TABLE dw.FactFee(
 FeeKey BIGINT IDENTITY PRIMARY KEY, FeeCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, FeeTypeCode NVARCHAR(12) NOT NULL, MonthlyAmount DECIMAL(19,4) NOT NULL, IsMandatory BIT NOT NULL,
 ApprovedDate DATE NULL, YearIncome DECIMAL(19,4) NOT NULL, BilledCount INT NOT NULL, WaivedCount INT NOT NULL, WaivedAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_Fee_Code UNIQUE(FeeCode),
 CONSTRAINT FK_Fee_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Fee_Type CHECK(FeeTypeCode IN(N'UTILITY',N'TECHNOLOGY',N'AMENITY',N'VALET_TRASH',N'PEST',N'PARKING',N'PET')),
 CONSTRAINT CK_Fee_Counts CHECK(WaivedCount<=BilledCount));
IF OBJECT_ID(N'dw.FactListingCheck',N'U') IS NULL CREATE TABLE dw.FactListingCheck(
 ListingCheckKey BIGINT IDENTITY PRIMARY KEY, CheckCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, ChannelCode NVARCHAR(12) NOT NULL, CheckedDate DATE NOT NULL, AdvertisedRent DECIMAL(19,4) NOT NULL, MandatoryShown INT NOT NULL,
 CONSTRAINT UQ_ListingCheck_Code UNIQUE(CheckCode),
 CONSTRAINT FK_ListingCheck_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ListingCheck_Channel CHECK(ChannelCode IN(N'WEBSITE',N'PARTNER_SITE',N'SOCIAL',N'PRINT')));
IF OBJECT_ID(N'dw.FactDisclosureRule',N'U') IS NULL CREATE TABLE dw.FactDisclosureRule(
 DisclosureRuleKey BIGINT IDENTITY PRIMARY KEY, RegionKey BIGINT NOT NULL, RequirementCode NVARCHAR(12) NOT NULL, EffectiveDate DATE NOT NULL,
 CONSTRAINT UQ_DisclosureRule_Region UNIQUE(RegionKey),
 CONSTRAINT FK_DisclosureRule_Region FOREIGN KEY(RegionKey) REFERENCES dw.DimRegion(RegionKey),
 CONSTRAINT CK_DisclosureRule_Requirement CHECK(RequirementCode IN(N'TOTAL_PRICE',N'ITEMISED')));
GO
/* RESIDENT REQUESTS AND RESPONSE (industry expansion V4b, E18). One row a request: topic, channel and times. No message text and no resident. Separate from a Campus Living resident's own requests. Read-only to the API. */
IF OBJECT_ID(N'dw.FactServiceRequest',N'U') IS NULL CREATE TABLE dw.FactServiceRequest(
 ServiceRequestKey BIGINT IDENTITY PRIMARY KEY, RequestCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, TopicCode NVARCHAR(12) NOT NULL, ChannelCode NVARCHAR(8) NOT NULL,
 OpenedAtUtc DATETIME2(0) NOT NULL, FirstReplyAtUtc DATETIME2(0) NULL, ClosedAtUtc DATETIME2(0) NULL, OutcomeCode NVARCHAR(12) NULL,
 CONSTRAINT UQ_ServiceRequest_Code UNIQUE(RequestCode),
 CONSTRAINT FK_ServiceRequest_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ServiceRequest_Topic CHECK(TopicCode IN(N'MAINTENANCE',N'BILLING',N'ACCESS',N'NOISE',N'PACKAGE',N'INTERNET',N'OTHER')),
 CONSTRAINT CK_ServiceRequest_Outcome CHECK(OutcomeCode IS NULL OR OutcomeCode IN(N'ANSWERED',N'WORK_ORDER',N'ESCALATED',N'NO_REPLY')),
 CONSTRAINT CK_ServiceRequest_Times CHECK((FirstReplyAtUtc IS NULL OR FirstReplyAtUtc>=OpenedAtUtc) AND (ClosedAtUtc IS NULL OR ClosedAtUtc>=OpenedAtUtc)));
GO
/* DataScope DS6c: resident service requests and survey months, as of the date. No person, request code or text is projected; small groups are hidden by the API. */
CREATE OR ALTER FUNCTION sem.fnDsService(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       s.TopicCode,s.ChannelCode,CASE WHEN CONVERT(date,s.ClosedAtUtc)<=@AsOfDate THEN ISNULL(s.OutcomeCode,N'NOT_RECORDED') ELSE N'OPEN' END OutcomeCode,
       CONVERT(date,s.OpenedAtUtc) OpenedDate,
       CASE WHEN CONVERT(date,s.FirstReplyAtUtc)<=@AsOfDate THEN 1 ELSE 0 END IsReplied,
       CASE WHEN CONVERT(date,s.FirstReplyAtUtc)<=@AsOfDate THEN DATEDIFF(MINUTE,s.OpenedAtUtc,s.FirstReplyAtUtc) ELSE 0 END ReplyMinutes,
       CASE WHEN CONVERT(date,s.ClosedAtUtc)<=@AsOfDate AND s.OutcomeCode=N'ESCALATED' THEN 1 ELSE 0 END IsEscalated
FROM dw.FactServiceRequest s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE CONVERT(date,s.OpenedAtUtc)<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsFeedback(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       s.MonthStartDate MonthDate,s.ResponseCount,s.ScoreSum,s.ServiceRatingCount,s.ServiceRatingSum
FROM dw.FactResidentSurvey s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE s.MonthStartDate<=@AsOfDate;
GO
/* DataScope DS12: capital projects, milestones, staffing weeks and safety. Projects are reached only through app.fnAllowedProject; the rest through the
   person's properties. Nothing here names a person. */
CREATE OR ALTER FUNCTION sem.fnDsProjects(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       pr.PublicId ProjectId,pr.ProjectName,pr.ProjectTypeCode,pr.ProjectStatusCode,pr.BaselineStartDate StartedDate,pr.ApprovedBudget,cur.CurrencyCode,
       ISNULL(k.SpentCost,0) SpentCost,ISNULL(k.CommittedCost,0) CommittedCost,ISNULL(k.PendingChange,0) PendingChange
FROM dw.DimProject pr
JOIN app.fnAllowedProject(@AppUserKey,@AsOfUtc) a ON a.ProjectKey=pr.ProjectKey
JOIN ref.Currency cur ON cur.CurrencyId=pr.CurrencyId
LEFT JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey
LEFT JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
LEFT JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
LEFT JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
OUTER APPLY(SELECT SUM(CASE WHEN f.CostTypeCode=N'ACTUAL' AND f.CostStatusCode=N'APPROVED' THEN f.CostAmount END) SpentCost,
                   SUM(CASE WHEN f.CostTypeCode=N'COMMITMENT' AND f.CostStatusCode=N'APPROVED' THEN f.CostAmount END) CommittedCost,
                   SUM(CASE WHEN f.CostTypeCode=N'PENDING_CHANGE' AND f.CostStatusCode=N'PENDING' THEN f.CostAmount END) PendingChange
            FROM dw.FactCapitalProjectCost f JOIN dw.DimDate d ON d.DateKey=f.CostDateKey
            WHERE f.ProjectKey=pr.ProjectKey AND d.DateValue<=@AsOfDate)k
WHERE pr.BaselineStartDate<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsMilestones(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       pr.PublicId ProjectId,pr.ProjectName,pr.ProjectTypeCode,s.MilestoneName,CASE WHEN s.IsCritical=1 THEN N'CRITICAL' ELSE N'OTHER' END CriticalCode,
       CASE WHEN s.ActualDate<=@AsOfDate THEN CASE WHEN s.ActualDate<=s.BaselineDate THEN N'ON_TIME' ELSE N'LATE' END ELSE N'NOT_DONE' END StateCode,
       s.BaselineDate,CASE WHEN s.ActualDate<=@AsOfDate THEN s.ActualDate END ActualDate,
       CASE WHEN s.ActualDate<=@AsOfDate THEN 1 ELSE 0 END IsComplete,
       CASE WHEN s.ActualDate<=@AsOfDate AND s.ActualDate<=s.BaselineDate THEN 1 ELSE 0 END IsOnTime,
       CASE WHEN s.ActualDate<=@AsOfDate THEN DATEDIFF(DAY,s.BaselineDate,s.ActualDate) ELSE 0 END SlipDays
FROM dw.FactProjectMilestone s
JOIN app.fnAllowedProject(@AppUserKey,@AsOfUtc) a ON a.ProjectKey=s.ProjectKey
JOIN dw.DimProject pr ON pr.ProjectKey=s.ProjectKey
LEFT JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey
LEFT JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
LEFT JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
LEFT JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE s.BaselineDate<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsStaffing(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       s.RoleCode,s.WeekStartDate WeekDate,s.ScheduledHours,s.OvertimeHours,s.WorkItems
FROM dw.FactStaffWeek s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE s.WeekStartDate<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsIncidents(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       s.CategoryCode,s.SeverityCode,s.IncidentDate
FROM dw.FactSafetyIncident s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE s.IncidentDate<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsInspections(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       s.InspectionCode,s.InspectionTypeCode,
       CASE WHEN s.CompletedDate<=@AsOfDate THEN ISNULL(s.ResultCode,N'NOT_RECORDED') ELSE N'OUTSTANDING' END ResultCode,
       s.DueDate,CASE WHEN s.CompletedDate<=@AsOfDate THEN s.CompletedDate END CompletedDate,
       CASE WHEN s.CompletedDate<=@AsOfDate THEN 1 ELSE 0 END IsCompleted,
       CASE WHEN s.CompletedDate<=@AsOfDate AND s.ResultCode=N'PASS' THEN 1 ELSE 0 END IsPassed,
       CASE WHEN s.DueDate<@AsOfDate AND (s.CompletedDate IS NULL OR s.CompletedDate>@AsOfDate) THEN 1 ELSE 0 END IsOverdue
FROM dw.FactSafetyInspection s
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=s.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE s.DueDate<=@AsOfDate;
GO
/* COMMUNITY PROGRAMMES (industry expansion V4c, E19). Planned and held events with counts and cost. No resident is named. Read-only to the API. */
IF OBJECT_ID(N'dw.FactProgrammeEvent',N'U') IS NULL CREATE TABLE dw.FactProgrammeEvent(
 ProgrammeEventKey BIGINT IDENTITY PRIMARY KEY, EventCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, TypeCode NVARCHAR(10) NOT NULL, EventDate DATE NOT NULL,
 PlannedCost DECIMAL(19,4) NOT NULL, ActualCost DECIMAL(19,4) NULL, Attendance INT NULL, AssistantHours INT NOT NULL,
 CONSTRAINT UQ_ProgrammeEvent_Code UNIQUE(EventCode),
 CONSTRAINT FK_ProgrammeEvent_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ProgrammeEvent_Type CHECK(TypeCode IN(N'SOCIAL',N'WELCOME',N'ACADEMIC',N'WELLBEING',N'SERVICE')));
GO
/* REPUTATION AND PUBLIC REVIEWS (industry expansion V4d, E20). Invented ratings and theme codes. No review text and no reviewer. Read-only to the API. */
IF OBJECT_ID(N'dw.FactPublicReview',N'U') IS NULL CREATE TABLE dw.FactPublicReview(
 PublicReviewKey BIGINT IDENTITY PRIMARY KEY, ReviewCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, ChannelCode NVARCHAR(10) NOT NULL, PostedDate DATE NOT NULL, Stars TINYINT NOT NULL, ThemeCode NVARCHAR(12) NOT NULL, RespondedDate DATE NULL,
 CONSTRAINT UQ_PublicReview_Code UNIQUE(ReviewCode),
 CONSTRAINT FK_PublicReview_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_PublicReview_Stars CHECK(Stars BETWEEN 1 AND 5),
 CONSTRAINT CK_PublicReview_Response CHECK(RespondedDate IS NULL OR RespondedDate>=PostedDate));
IF OBJECT_ID(N'dw.FactReviewTheme',N'U') IS NULL CREATE TABLE dw.FactReviewTheme(
 ReviewThemeKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, ThemeCode NVARCHAR(12) NOT NULL, PraiseCount INT NOT NULL, CriticiseCount INT NOT NULL,
 CONSTRAINT UQ_ReviewTheme UNIQUE(PropertyKey,MonthStartDate,ThemeCode),
 CONSTRAINT FK_ReviewTheme_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* CONDUCT AND COMMUNITY STANDARDS (industry expansion V4e, E21). Coded cases by building. No resident, no narrative and nothing about health. Restricted; read-only to the API. */
IF OBJECT_ID(N'dw.FactConductCase',N'U') IS NULL CREATE TABLE dw.FactConductCase(
 ConductCaseKey BIGINT IDENTITY PRIMARY KEY, CaseCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL, TypeCode NVARCHAR(12) NOT NULL, OccurredAtUtc DATETIME2(0) NOT NULL,
 NoticeDate DATE NULL, FollowUpDueDate DATE NULL, ClosedDate DATE NULL, OutcomeCode NVARCHAR(10) NULL, IsRepeat BIT NOT NULL,
 CONSTRAINT UQ_ConductCase_Code UNIQUE(CaseCode),
 CONSTRAINT FK_ConductCase_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_ConductCase_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT CK_ConductCase_Type CHECK(TypeCode IN(N'QUIET_HOURS',N'GUESTS',N'PETS',N'SMOKING',N'PARKING',N'TRASH',N'COMMON_AREA')),
 CONSTRAINT CK_ConductCase_Outcome CHECK(OutcomeCode IS NULL OR OutcomeCode IN(N'REMINDER',N'WARNING',N'FEE',N'NO_ACTION')));
GO
/* ACCOMMODATION REQUESTS (industry expansion V4f, E22). Type, stage, dates and outcome code only: no diagnosis, document or reason. Restricted; read-only to the API. */
IF OBJECT_ID(N'dw.FactAccommodation',N'U') IS NULL CREATE TABLE dw.FactAccommodation(
 AccommodationKey BIGINT IDENTITY PRIMARY KEY, RequestCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, TypeCode NVARCHAR(16) NOT NULL, ReceivedDate DATE NOT NULL, AcknowledgedDate DATE NULL,
 DecidedDate DATE NULL, OutcomeCode NVARCHAR(12) NULL, DoneDate DATE NULL, MoveInDate DATE NULL,
 CONSTRAINT UQ_Accommodation_Code UNIQUE(RequestCode),
 CONSTRAINT FK_Accommodation_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_Accommodation_Type CHECK(TypeCode IN(N'ANIMAL',N'ACCESSIBLE_UNIT',N'ADAPTATION',N'PARKING',N'COMMUNICATION')),
 CONSTRAINT CK_Accommodation_Outcome CHECK(OutcomeCode IS NULL OR OutcomeCode IN(N'APPROVED',N'ALTERNATIVE',N'DECLINED',N'WITHDRAWN')));
/* The column was first made too narrow for ACCESSIBLE_UNIT. */
IF COL_LENGTH(N'dw.FactAccommodation',N'TypeCode')<32 ALTER TABLE dw.FactAccommodation ALTER COLUMN TypeCode NVARCHAR(16) NOT NULL;
GO
/* INTERNET AND BUILDING TECHNOLOGY (industry expansion V4g, E23). The provider promise by property, a day of uptime and speed by building, and tickets. Invented providers. Read-only to the API. */
IF OBJECT_ID(N'dw.FactNetworkService',N'U') IS NULL CREATE TABLE dw.FactNetworkService(
 NetworkServiceKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, ProviderName NVARCHAR(60) NOT NULL, UptimeTarget DECIMAL(5,4) NOT NULL, PromisedMbps INT NOT NULL, CreditPerDay DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_NetworkService UNIQUE(PropertyKey),
 CONSTRAINT FK_NetworkService_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactNetworkDay',N'U') IS NULL CREATE TABLE dw.FactNetworkDay(
 NetworkDayKey BIGINT IDENTITY PRIMARY KEY, BuildingKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, ServiceDate DATE NOT NULL, UptimeShare DECIMAL(5,4) NOT NULL, SampleMbps INT NOT NULL, DeviceCount INT NOT NULL,
 CONSTRAINT UQ_NetworkDay UNIQUE(BuildingKey,ServiceDate),
 CONSTRAINT FK_NetworkDay_Building FOREIGN KEY(BuildingKey) REFERENCES dw.DimBuilding(BuildingKey),
 CONSTRAINT FK_NetworkDay_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactNetworkTicket',N'U') IS NULL CREATE TABLE dw.FactNetworkTicket(
 NetworkTicketKey BIGINT IDENTITY PRIMARY KEY, TicketCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, CauseCode NVARCHAR(10) NOT NULL, OpenedDate DATE NOT NULL, ClosedDate DATE NULL,
 CONSTRAINT UQ_NetworkTicket_Code UNIQUE(TicketCode),
 CONSTRAINT FK_NetworkTicket_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_NetworkTicket_Cause CHECK(CauseCode IN(N'OUTAGE',N'SLOW',N'WIFI',N'HARDWARE',N'ACCOUNT')));
GO
/* ACCESS, KEYS AND SITE SECURITY (industry expansion V4h, E24). Places on a schematic site, their faults, lockout times, keys by status and patrol hours. No record of who went where. Read-only to the API. */
IF OBJECT_ID(N'dw.FactSiteSpot',N'U') IS NULL CREATE TABLE dw.FactSiteSpot(
 SiteSpotKey BIGINT IDENTITY PRIMARY KEY, SpotCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(8) NOT NULL, SpotName NVARCHAR(40) NOT NULL, PlanX INT NOT NULL, PlanY INT NOT NULL,
 CONSTRAINT UQ_SiteSpot_Code UNIQUE(SpotCode),
 CONSTRAINT FK_SiteSpot_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_SiteSpot_Kind CHECK(KindCode IN(N'DOOR',N'CAMERA',N'LIGHT')));
IF OBJECT_ID(N'dw.FactSiteFault',N'U') IS NULL CREATE TABLE dw.FactSiteFault(
 SiteFaultKey BIGINT IDENTITY PRIMARY KEY, FaultCode NVARCHAR(30) NOT NULL, SiteSpotKey BIGINT NOT NULL, OpenedDate DATE NOT NULL, ClosedDate DATE NULL,
 CONSTRAINT UQ_SiteFault_Code UNIQUE(FaultCode),
 CONSTRAINT FK_SiteFault_Spot FOREIGN KEY(SiteSpotKey) REFERENCES dw.FactSiteSpot(SiteSpotKey),
 CONSTRAINT CK_SiteFault_Dates CHECK(ClosedDate IS NULL OR ClosedDate>=OpenedDate));
IF OBJECT_ID(N'dw.FactLockout',N'U') IS NULL CREATE TABLE dw.FactLockout(
 LockoutKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, OccurredAtUtc DATETIME2(0) NOT NULL,
 CONSTRAINT FK_Lockout_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactAccessKey',N'U') IS NULL CREATE TABLE dw.FactAccessKey(
 AccessKeyKey BIGINT IDENTITY PRIMARY KEY, KeyCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(4) NOT NULL, MoveOutDate DATE NOT NULL, ReturnedDate DATE NULL, DeactivatedDate DATE NULL,
 CONSTRAINT UQ_AccessKey_Code UNIQUE(KeyCode),
 CONSTRAINT FK_AccessKey_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_AccessKey_Kind CHECK(KindCode IN(N'KEY',N'FOB')));
IF OBJECT_ID(N'dw.FactPatrolWeek',N'U') IS NULL CREATE TABLE dw.FactPatrolWeek(
 PatrolWeekKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, WeekStartDate DATE NOT NULL, PlannedHours INT NOT NULL, DoneHours INT NOT NULL,
 CONSTRAINT UQ_PatrolWeek UNIQUE(PropertyKey,WeekStartDate),
 CONSTRAINT FK_PatrolWeek_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* HEAD OFFICE AND SHARED SERVICES (industry expansion V4i, E29). Work by type, place and team, the steps it took and team queues. Teams only, never a person. Read-only to the API. */
IF OBJECT_ID(N'dw.FactServiceWork',N'U') IS NULL CREATE TABLE dw.FactServiceWork(
 ServiceWorkKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, WorkTypeCode NVARCHAR(12) NOT NULL, PlaceCode NVARCHAR(8) NOT NULL, TeamCode NVARCHAR(12) NOT NULL,
 Volume INT NOT NULL, ElapsedHours INT NOT NULL, HandBacks INT NOT NULL, Cost DECIMAL(19,4) NOT NULL, TargetHours INT NOT NULL,
 CONSTRAINT UQ_ServiceWork UNIQUE(PropertyKey,MonthStartDate,WorkTypeCode),
 CONSTRAINT FK_ServiceWork_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ServiceWork_Place CHECK(PlaceCode IN(N'SITE',N'CENTRAL')),
 CONSTRAINT CK_ServiceWork_Counts CHECK(Volume>0 AND HandBacks<=Volume));
IF OBJECT_ID(N'dw.FactWorkStep',N'U') IS NULL CREATE TABLE dw.FactWorkStep(
 WorkStepKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, StepCode NVARCHAR(10) NOT NULL, NextStepCode NVARCHAR(10) NULL, Volume INT NOT NULL, TotalHours INT NOT NULL,
 CONSTRAINT FK_WorkStep_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactTeamQueue',N'U') IS NULL CREATE TABLE dw.FactTeamQueue(
 TeamQueueKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, TeamCode NVARCHAR(12) NOT NULL, WeekStartDate DATE NOT NULL, WaitingCount INT NOT NULL,
 CONSTRAINT UQ_TeamQueue UNIQUE(PropertyKey,TeamCode,WeekStartDate),
 CONSTRAINT FK_TeamQueue_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* CONTROLS AND INTERNAL AUDIT (industry expansion V4j, E30). Invented controls, their tests and findings. Restricted; read-only to the API. */
IF OBJECT_ID(N'dw.FactControl',N'U') IS NULL CREATE TABLE dw.FactControl(
 ControlKey BIGINT IDENTITY PRIMARY KEY, ControlCode NVARCHAR(12) NOT NULL, ControlName NVARCHAR(80) NOT NULL, RiskLevel TINYINT NOT NULL, LikelihoodLevel TINYINT NOT NULL,
 CONSTRAINT UQ_Control_Code UNIQUE(ControlCode),
 CONSTRAINT CK_Control_Levels CHECK(RiskLevel BETWEEN 1 AND 3 AND LikelihoodLevel BETWEEN 1 AND 3));
IF OBJECT_ID(N'dw.FactControlTest',N'U') IS NULL CREATE TABLE dw.FactControlTest(
 ControlTestKey BIGINT IDENTITY PRIMARY KEY, ControlKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, TestedDate DATE NOT NULL, SampleSize INT NOT NULL, ExceptionCount INT NOT NULL,
 CONSTRAINT UQ_ControlTest UNIQUE(ControlKey,PropertyKey,TestedDate),
 CONSTRAINT FK_ControlTest_Control FOREIGN KEY(ControlKey) REFERENCES dw.FactControl(ControlKey),
 CONSTRAINT FK_ControlTest_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ControlTest_Counts CHECK(ExceptionCount<=SampleSize));
IF OBJECT_ID(N'dw.FactControlFinding',N'U') IS NULL CREATE TABLE dw.FactControlFinding(
 ControlFindingKey BIGINT IDENTITY PRIMARY KEY, FindingCode NVARCHAR(30) NOT NULL, ControlKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, RaisedDate DATE NOT NULL, DueDate DATE NOT NULL, ClosedDate DATE NULL,
 CONSTRAINT UQ_ControlFinding_Code UNIQUE(FindingCode),
 CONSTRAINT FK_ControlFinding_Control FOREIGN KEY(ControlKey) REFERENCES dw.FactControl(ControlKey),
 CONSTRAINT FK_ControlFinding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* STORES, TURN MATERIALS, EQUIPMENT AND WARRANTIES (industry expansion V4k, E31). Stock by property, supplier orders, turn kit needs, warranty cover, tools and vehicles and work waiting on parts. Invented suppliers. Read-only to the API. */
IF OBJECT_ID(N'dw.FactStockItem',N'U') IS NULL CREATE TABLE dw.FactStockItem(
 StockItemKey BIGINT IDENTITY PRIMARY KEY, ItemCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, PartCode NVARCHAR(10) NOT NULL, PartName NVARCHAR(60) NOT NULL, GroupCode NVARCHAR(10) NOT NULL,
 OnHand INT NOT NULL, ReorderLevel INT NOT NULL, UnitCost DECIMAL(19,4) NOT NULL, WeeklyUse DECIMAL(9,2) NOT NULL, CountedQuantity INT NOT NULL, CountedDate DATE NOT NULL,
 CONSTRAINT UQ_StockItem_Code UNIQUE(ItemCode),
 CONSTRAINT FK_StockItem_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_StockItem_Group CHECK(GroupCode IN(N'PAINT',N'FLOORING',N'PLUMBING',N'ELECTRICAL',N'HVAC',N'HARDWARE')));
IF OBJECT_ID(N'dw.FactSupplierOrder',N'U') IS NULL CREATE TABLE dw.FactSupplierOrder(
 SupplierOrderKey BIGINT IDENTITY PRIMARY KEY, OrderCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, SupplierName NVARCHAR(60) NOT NULL, PartCode NVARCHAR(10) NOT NULL, GroupCode NVARCHAR(10) NOT NULL,
 OrderedDate DATE NOT NULL, PromisedDate DATE NOT NULL, DeliveredDate DATE NULL, OrderedQuantity INT NOT NULL, ReceivedQuantity INT NULL, UnitPrice DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_SupplierOrder_Code UNIQUE(OrderCode),
 CONSTRAINT FK_SupplierOrder_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactTurnKit',N'U') IS NULL CREATE TABLE dw.FactTurnKit(
 TurnKitKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, WeekStartDate DATE NOT NULL, KitCode NVARCHAR(10) NOT NULL, NeededCount INT NOT NULL, HeldCount INT NOT NULL,
 CONSTRAINT UQ_TurnKit UNIQUE(PropertyKey,WeekStartDate,KitCode),
 CONSTRAINT FK_TurnKit_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactWarrantyCover',N'U') IS NULL CREATE TABLE dw.FactWarrantyCover(
 WarrantyCoverKey BIGINT IDENTITY PRIMARY KEY, CoverCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, ItemName NVARCHAR(60) NOT NULL, EndDate DATE NOT NULL, RecallDate DATE NULL, RepairPaid DECIMAL(19,4) NOT NULL, ClaimedAmount DECIMAL(19,4) NOT NULL,
 CONSTRAINT UQ_WarrantyCover_Code UNIQUE(CoverCode),
 CONSTRAINT FK_WarrantyCover_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactToolAsset',N'U') IS NULL CREATE TABLE dw.FactToolAsset(
 ToolAssetKey BIGINT IDENTITY PRIMARY KEY, AssetCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, AssetName NVARCHAR(60) NOT NULL, ServiceDueDate DATE NOT NULL,
 CONSTRAINT UQ_ToolAsset_Code UNIQUE(AssetCode),
 CONSTRAINT FK_ToolAsset_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactToolOutage',N'U') IS NULL CREATE TABLE dw.FactToolOutage(
 ToolOutageKey BIGINT IDENTITY PRIMARY KEY, ToolAssetKey BIGINT NOT NULL, FromDate DATE NOT NULL, ToDate DATE NULL,
 CONSTRAINT FK_ToolOutage_Asset FOREIGN KEY(ToolAssetKey) REFERENCES dw.FactToolAsset(ToolAssetKey));
IF OBJECT_ID(N'dw.FactWaitingWork',N'U') IS NULL CREATE TABLE dw.FactWaitingWork(
 WaitingWorkKey BIGINT IDENTITY PRIMARY KEY, WaitCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, CauseCode NVARCHAR(14) NOT NULL, PartCode NVARCHAR(10) NULL, IsUrgent BIT NOT NULL, SinceDate DATE NOT NULL, ResolvedDate DATE NULL,
 CONSTRAINT UQ_WaitingWork_Code UNIQUE(WaitCode),
 CONSTRAINT FK_WaitingWork_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_WaitingWork_Cause CHECK(CauseCode IN(N'NOT_STOCKED',N'RUN_OUT',N'LATE_DELIVERY',N'WRONG_PART')));
GO
/* CAMPUS INTELLIGENCE (industry expansion V4l, E32). Invented campus dates, housing rules, admissions signals, beds, shuttle service, walk and ride times, large events and coded area safety counts. Nothing identifies or tracks a student. Read-only to the API. */
IF OBJECT_ID(N'dw.FactCampusDate',N'U') IS NULL CREATE TABLE dw.FactCampusDate(
 CampusDateKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, FromDate DATE NOT NULL, ToDate DATE NOT NULL,
 CONSTRAINT FK_CampusDate_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey),
 CONSTRAINT CK_CampusDate_Kind CHECK(KindCode IN(N'TERM',N'EXAM',N'BREAK',N'ORIENTATION',N'AID')),
 CONSTRAINT CK_CampusDate_Order CHECK(ToDate>=FromDate));
IF OBJECT_ID(N'dw.FactHousingRule',N'U') IS NULL CREATE TABLE dw.FactHousingRule(
 HousingRuleKey BIGINT IDENTITY PRIMARY KEY, RuleCode NVARCHAR(30) NOT NULL, CampusKey BIGINT NOT NULL, AnnouncedDate DATE NOT NULL, EffectiveFallYear INT NOT NULL, LiveOnThroughYear TINYINT NOT NULL, StudentsAffected INT NOT NULL,
 CONSTRAINT UQ_HousingRule_Code UNIQUE(RuleCode),
 CONSTRAINT FK_HousingRule_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactAdmissionSignal',N'U') IS NULL CREATE TABLE dw.FactAdmissionSignal(
 AdmissionSignalKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, FallYear INT NOT NULL, AsOfDate DATE NOT NULL, Admitted INT NOT NULL, Deposited INT NOT NULL, Housed INT NOT NULL,
 CONSTRAINT UQ_AdmissionSignal UNIQUE(CampusKey,FallYear,AsOfDate),
 CONSTRAINT FK_AdmissionSignal_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactCampusBedYear',N'U') IS NULL CREATE TABLE dw.FactCampusBedYear(
 CampusBedYearKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, FallYear INT NOT NULL, OnCampusBeds INT NOT NULL, PrivateBeds INT NOT NULL,
 CONSTRAINT UQ_CampusBedYear UNIQUE(CampusKey,FallYear),
 CONSTRAINT FK_CampusBedYear_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactShuttleDay',N'U') IS NULL CREATE TABLE dw.FactShuttleDay(
 ShuttleDayKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, RouteCode NVARCHAR(10) NOT NULL, ServiceDate DATE NOT NULL, OnTimeShare DECIMAL(5,4) NOT NULL, Riders INT NOT NULL, Capacity INT NOT NULL,
 CONSTRAINT UQ_ShuttleDay UNIQUE(CampusKey,RouteCode,ServiceDate),
 CONSTRAINT FK_ShuttleDay_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactShuttleHour',N'U') IS NULL CREATE TABLE dw.FactShuttleHour(
 ShuttleHourKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, WeekdayNumber TINYINT NOT NULL, HourNumber TINYINT NOT NULL, Riders INT NOT NULL,
 CONSTRAINT UQ_ShuttleHour UNIQUE(CampusKey,WeekdayNumber,HourNumber),
 CONSTRAINT FK_ShuttleHour_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactPropertyAccess',N'U') IS NULL CREATE TABLE dw.FactPropertyAccess(
 PropertyKey BIGINT NOT NULL PRIMARY KEY, WalkMinutes INT NOT NULL, RideMinutes INT NOT NULL, MonthlyRent DECIMAL(19,4) NOT NULL, PlanX INT NOT NULL, PlanY INT NOT NULL,
 CONSTRAINT FK_PropertyAccess_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'dw.FactCampusEvent',N'U') IS NULL CREATE TABLE dw.FactCampusEvent(
 CampusEventKey BIGINT IDENTITY PRIMARY KEY, EventCode NVARCHAR(30) NOT NULL, CampusKey BIGINT NOT NULL, EventName NVARCHAR(60) NOT NULL, EventDate DATE NOT NULL, ExpectedCrowd INT NOT NULL, ParkingLevel TINYINT NOT NULL, NoiseLevel TINYINT NOT NULL,
 CONSTRAINT UQ_CampusEvent_Code UNIQUE(EventCode),
 CONSTRAINT FK_CampusEvent_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
IF OBJECT_ID(N'dw.FactCampusSafetyMonth',N'U') IS NULL CREATE TABLE dw.FactCampusSafetyMonth(
 CampusSafetyMonthKey BIGINT IDENTITY PRIMARY KEY, CampusKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, ReportCount INT NOT NULL,
 CONSTRAINT UQ_CampusSafetyMonth UNIQUE(CampusKey,MonthStartDate),
 CONSTRAINT FK_CampusSafetyMonth_Campus FOREIGN KEY(CampusKey) REFERENCES dw.DimCampus(CampusKey));
GO
/* MEETINGS AND DECISIONS (collaboration C8). A pack keeps its attendees and topics; what is not finished stays. A decision request names its options, its decider and who is
   consulted or votes; the history keeps every return, answer and outcome. */
IF OBJECT_ID(N'app.MeetingAttendee',N'U') IS NULL CREATE TABLE app.MeetingAttendee(
 MeetingAttendeeKey BIGINT IDENTITY PRIMARY KEY, MeetingPackKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, RoleCode NVARCHAR(12) NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL, RemovedAtUtc DATETIME2(3) NULL,
 CONSTRAINT FK_MeetingAttendee_Pack FOREIGN KEY(MeetingPackKey) REFERENCES app.MeetingPack(MeetingPackKey),
 CONSTRAINT FK_MeetingAttendee_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MeetingAttendee_Role CHECK(RoleCode IN(N'FACILITATOR',N'ATTENDEE')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_MeetingAttendee_Current' AND object_id=OBJECT_ID(N'app.MeetingAttendee')) CREATE UNIQUE INDEX UX_MeetingAttendee_Current ON app.MeetingAttendee(MeetingPackKey,AppUserKey) WHERE RemovedAtUtc IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MeetingAttendee_User' AND object_id=OBJECT_ID(N'app.MeetingAttendee')) CREATE INDEX IX_MeetingAttendee_User ON app.MeetingAttendee(AppUserKey);
IF OBJECT_ID(N'app.MeetingTopic',N'U') IS NULL CREATE TABLE app.MeetingTopic(
 MeetingTopicKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), MeetingPackKey BIGINT NOT NULL, Title NVARCHAR(160) NOT NULL, SourceCode NVARCHAR(12) NOT NULL,
 SubjectPublicId UNIQUEIDENTIFIER NULL, Route NVARCHAR(200) NULL, StateCode NVARCHAR(10) NOT NULL, Position INT NOT NULL, CarriedCount INT NOT NULL DEFAULT(0),
 AddedByUserKey BIGINT NOT NULL, AddedAtUtc DATETIME2(3) NOT NULL, ClosedOn DATE NULL,
 CONSTRAINT UQ_MeetingTopic_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_MeetingTopic_Pack FOREIGN KEY(MeetingPackKey) REFERENCES app.MeetingPack(MeetingPackKey),
 CONSTRAINT FK_MeetingTopic_User FOREIGN KEY(AddedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_MeetingTopic_Source CHECK(SourceCode IN(N'MANUAL',N'CASE',N'ESCALATION',N'OVERDUE',N'CHANGE',N'DECISION')),
 CONSTRAINT CK_MeetingTopic_State CHECK(StateCode IN(N'PROPOSED',N'ACCEPTED',N'DROPPED',N'DONE')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MeetingTopic_Pack' AND object_id=OBJECT_ID(N'app.MeetingTopic')) CREATE INDEX IX_MeetingTopic_Pack ON app.MeetingTopic(MeetingPackKey,StateCode);
IF OBJECT_ID(N'app.DecisionRequest',N'U') IS NULL CREATE TABLE app.DecisionRequest(
 DecisionRequestKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), Title NVARCHAR(160) NOT NULL, QuestionText NVARCHAR(500) NOT NULL, OptionsText NVARCHAR(700) NOT NULL,
 RecommendedOption INT NOT NULL, RecommendationText NVARCHAR(500) NULL, RequestedByUserKey BIGINT NOT NULL, DeciderUserKey BIGINT NOT NULL, PropertyKey BIGINT NULL, CaseFileKey BIGINT NULL,
 NeededByDate DATE NOT NULL, ReviewDate DATE NULL, IsCommittee BIT NOT NULL DEFAULT(0), StatusCode NVARCHAR(10) NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL,
 ChosenOption INT NULL, ReasonText NVARCHAR(600) NULL, DecidedByUserKey BIGINT NULL, CoveringUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, DecisionKey BIGINT NULL,
 ReviewOutcomeCode NVARCHAR(12) NULL, ReviewNote NVARCHAR(600) NULL, ReviewedByUserKey BIGINT NULL, ReviewedAtUtc DATETIME2(3) NULL, KindCode NVARCHAR(12) NULL,
 CONSTRAINT UQ_DecisionRequest_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_DecisionRequest_Requester FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DecisionRequest_Decider FOREIGN KEY(DeciderUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DecisionRequest_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_DecisionRequest_Case FOREIGN KEY(CaseFileKey) REFERENCES app.CaseFile(CaseFileKey),
 CONSTRAINT FK_DecisionRequest_DecidedBy FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DecisionRequest_Covering FOREIGN KEY(CoveringUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_DecisionRequest_Decision FOREIGN KEY(DecisionKey) REFERENCES app.Decision(DecisionKey),
 CONSTRAINT FK_DecisionRequest_ReviewedBy FOREIGN KEY(ReviewedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DecisionRequest_Status CHECK(StatusCode IN(N'OPEN',N'RETURNED',N'DECIDED',N'WITHDRAWN')),
 CONSTRAINT CK_DecisionRequest_Review CHECK(ReviewOutcomeCode IS NULL OR ReviewOutcomeCode IN(N'AS_EXPECTED',N'PARTLY',N'NOT',N'TOO_EARLY')),
 CONSTRAINT CK_DecisionRequest_SecondPerson CHECK(RequestedByUserKey<>DeciderUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DecisionRequest_Decider' AND object_id=OBJECT_ID(N'app.DecisionRequest')) CREATE INDEX IX_DecisionRequest_Decider ON app.DecisionRequest(DeciderUserKey,StatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DecisionRequest_Requester' AND object_id=OBJECT_ID(N'app.DecisionRequest')) CREATE INDEX IX_DecisionRequest_Requester ON app.DecisionRequest(RequestedByUserKey);
IF OBJECT_ID(N'app.DecisionView',N'U') IS NULL CREATE TABLE app.DecisionView(
 DecisionViewKey BIGINT IDENTITY PRIMARY KEY, DecisionRequestKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, RoleCode NVARCHAR(10) NOT NULL, RespondByDate DATE NOT NULL,
 ResponseCode NVARCHAR(10) NULL, OptionNo INT NULL, NoteText NVARCHAR(400) NULL, RespondedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_DecisionView_Person UNIQUE(DecisionRequestKey,AppUserKey),
 CONSTRAINT FK_DecisionView_Request FOREIGN KEY(DecisionRequestKey) REFERENCES app.DecisionRequest(DecisionRequestKey),
 CONSTRAINT FK_DecisionView_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DecisionView_Role CHECK(RoleCode IN(N'CONSULTED',N'VOTER')),
 CONSTRAINT CK_DecisionView_Response CHECK(ResponseCode IS NULL OR ResponseCode IN(N'AGREE',N'DISAGREE',N'NO_VIEW',N'VOTE',N'ABSTAIN')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DecisionView_User' AND object_id=OBJECT_ID(N'app.DecisionView')) CREATE INDEX IX_DecisionView_User ON app.DecisionView(AppUserKey);
IF OBJECT_ID(N'app.DecisionEvent',N'U') IS NULL CREATE TABLE app.DecisionEvent(
 DecisionEventKey BIGINT IDENTITY PRIMARY KEY, DecisionRequestKey BIGINT NOT NULL, AppUserKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, NoteText NVARCHAR(600) NULL, AtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_DecisionEvent_Request FOREIGN KEY(DecisionRequestKey) REFERENCES app.DecisionRequest(DecisionRequestKey),
 CONSTRAINT FK_DecisionEvent_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_DecisionEvent_Kind CHECK(KindCode IN(N'ASKED',N'RETURNED',N'ANSWERED',N'DECIDED',N'WITHDRAWN',N'REVIEWED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_DecisionEvent_Request' AND object_id=OBJECT_ID(N'app.DecisionEvent')) CREATE INDEX IX_DecisionEvent_Request ON app.DecisionEvent(DecisionRequestKey);
GO
/* Collaboration C9: what staff publish to a vendor job, a university package or an ownership vehicle, and the questions and answers under an owner publication.
   Nothing is shared by default; a withdrawal is kept. ContentJson is a frozen copy of an approved snapshot. */
IF OBJECT_ID(N'app.Publication',N'U') IS NULL CREATE TABLE app.Publication(
 PublicationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), KindCode NVARCHAR(20) NOT NULL,
 CrewJobKey BIGINT NULL, ConnectPackageKey BIGINT NULL, OwnershipVehicleKey BIGINT NULL,
 Title NVARCHAR(160) NULL, BodyText NVARCHAR(1000) NOT NULL, ContentJson NVARCHAR(MAX) NULL, AsOfDate DATE NULL, ReplyByDate DATE NULL,
 PublishedByUserKey BIGINT NOT NULL, PublishedAtUtc DATETIME2(3) NOT NULL, WithdrawnByUserKey BIGINT NULL, WithdrawnAtUtc DATETIME2(3) NULL,
 AcknowledgedByUserKey BIGINT NULL, AcknowledgedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Publication_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Publication_CrewJob FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT FK_Publication_Package FOREIGN KEY(ConnectPackageKey) REFERENCES app.ConnectPackage(ConnectPackageKey),
 CONSTRAINT FK_Publication_Vehicle FOREIGN KEY(OwnershipVehicleKey) REFERENCES dw.DimOwnershipVehicle(OwnershipVehicleKey),
 CONSTRAINT FK_Publication_PublishedBy FOREIGN KEY(PublishedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Publication_WithdrawnBy FOREIGN KEY(WithdrawnByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Publication_AcknowledgedBy FOREIGN KEY(AcknowledgedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Publication_Target CHECK((KindCode=N'CREW_JOB' AND CrewJobKey IS NOT NULL AND ConnectPackageKey IS NULL AND OwnershipVehicleKey IS NULL)
   OR (KindCode=N'CONNECT_PACKAGE' AND ConnectPackageKey IS NOT NULL AND CrewJobKey IS NULL AND OwnershipVehicleKey IS NULL)
   OR (KindCode=N'OWNER' AND OwnershipVehicleKey IS NOT NULL AND CrewJobKey IS NULL AND ConnectPackageKey IS NULL)),
 CONSTRAINT CK_Publication_Json CHECK(ContentJson IS NULL OR ISJSON(ContentJson)=1));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Publication_CrewJob' AND object_id=OBJECT_ID(N'app.Publication')) CREATE INDEX IX_Publication_CrewJob ON app.Publication(CrewJobKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Publication_Package' AND object_id=OBJECT_ID(N'app.Publication')) CREATE INDEX IX_Publication_Package ON app.Publication(ConnectPackageKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_Publication_Vehicle' AND object_id=OBJECT_ID(N'app.Publication')) CREATE INDEX IX_Publication_Vehicle ON app.Publication(OwnershipVehicleKey);
IF OBJECT_ID(N'app.PublicationNote',N'U') IS NULL CREATE TABLE app.PublicationNote(
 PublicationNoteKey BIGINT IDENTITY PRIMARY KEY, PublicationKey BIGINT NOT NULL, SideCode NVARCHAR(8) NOT NULL, AuthorUserKey BIGINT NOT NULL, NoteText NVARCHAR(500) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_PublicationNote_Publication FOREIGN KEY(PublicationKey) REFERENCES app.Publication(PublicationKey),
 CONSTRAINT FK_PublicationNote_Author FOREIGN KEY(AuthorUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_PublicationNote_Side CHECK(SideCode IN(N'OWNER',N'CAMPUS')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PublicationNote_Publication' AND object_id=OBJECT_ID(N'app.PublicationNote')) CREATE INDEX IX_PublicationNote_Publication ON app.PublicationNote(PublicationKey);
GO
/* SLACK CONNECT, SIMULATED (collaboration SL5, docs/collaboration-sl5-plan.md). A channel shared with one vendor or university partner. Off until a second person approves it. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackBinding_Purpose' AND definition NOT LIKE N'%CONNECT%')
BEGIN
 ALTER TABLE comm.SlackChannelBinding DROP CONSTRAINT CK_SlackBinding_Purpose;
 ALTER TABLE comm.SlackChannelBinding ADD CONSTRAINT CK_SlackBinding_Purpose CHECK(PurposeCode IN(N'ANNOUNCE',N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY',N'DUTY',N'DATA',N'INCIDENT',N'TURN',N'CONNECT'));
END
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackBinding_External')
 ALTER TABLE comm.SlackChannelBinding ADD CONSTRAINT CK_SlackBinding_External CHECK((PurposeCode=N'CONNECT' AND AllowExternal=1 AND AllowActions=0) OR (PurposeCode<>N'CONNECT' AND AllowExternal=0));
IF OBJECT_ID(N'comm.SlackExternalShare',N'U') IS NULL CREATE TABLE comm.SlackExternalShare(
 SlackExternalShareKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), SlackInstallationKey BIGINT NOT NULL, OrganizationKey BIGINT NOT NULL, ChannelName NVARCHAR(128) NOT NULL,
 SlackChannelBindingKey BIGINT NULL, ScopeCode NVARCHAR(6) NOT NULL, StatusCode NVARCHAR(8) NOT NULL, ExpiresOn DATE NOT NULL, RequestedByUserKey BIGINT NOT NULL, RequestedAtUtc DATETIME2(3) NOT NULL,
 DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, RevokedByUserKey BIGINT NULL, RevokedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackExternalShare_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_SlackExternalShare_Installation FOREIGN KEY(SlackInstallationKey) REFERENCES comm.SlackInstallation(SlackInstallationKey),
 CONSTRAINT FK_SlackExternalShare_Organization FOREIGN KEY(OrganizationKey) REFERENCES app.Organization(OrganizationKey),
 CONSTRAINT FK_SlackExternalShare_Binding FOREIGN KEY(SlackChannelBindingKey) REFERENCES comm.SlackChannelBinding(SlackChannelBindingKey),
 CONSTRAINT FK_SlackExternalShare_RequestedBy FOREIGN KEY(RequestedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_SlackExternalShare_DecidedBy FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_SlackExternalShare_RevokedBy FOREIGN KEY(RevokedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SlackExternalShare_Scope CHECK(ScopeCode IN(N'NOTICE',N'TEXT')),
 CONSTRAINT CK_SlackExternalShare_Status CHECK(StatusCode IN(N'PROPOSED',N'APPROVED',N'REVOKED')),
 CONSTRAINT CK_SlackExternalShare_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>RequestedByUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SlackExternalShare_Organization' AND object_id=OBJECT_ID(N'comm.SlackExternalShare')) CREATE INDEX IX_SlackExternalShare_Organization ON comm.SlackExternalShare(OrganizationKey);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_SlackExternalShare_Binding' AND object_id=OBJECT_ID(N'comm.SlackExternalShare')) CREATE INDEX IX_SlackExternalShare_Binding ON comm.SlackExternalShare(SlackChannelBindingKey);
/* Field mode (industry expansion V5e): a check of a unit, as codes. No photos, files or free text, and nothing about the people who live there. */
IF OBJECT_ID(N'app.FieldCheck',N'U') IS NULL CREATE TABLE app.FieldCheck(
 FieldCheckKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, UnitKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL,
 CrewJobKey BIGINT NULL, ByUserKey BIGINT NOT NULL, BusinessDate DATE NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_FieldCheck_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_FieldCheck_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_FieldCheck_Unit FOREIGN KEY(UnitKey) REFERENCES dw.DimUnit(UnitKey),
 CONSTRAINT FK_FieldCheck_Job FOREIGN KEY(CrewJobKey) REFERENCES app.CrewJob(CrewJobKey),
 CONSTRAINT FK_FieldCheck_User FOREIGN KEY(ByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_FieldCheck_Kind CHECK(KindCode IN(N'MOVE_IN',N'MOVE_OUT',N'INSPECTION',N'PEST',N'WATER')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FieldCheck_Property' AND object_id=OBJECT_ID(N'app.FieldCheck')) CREATE INDEX IX_FieldCheck_Property ON app.FieldCheck(PropertyKey,BusinessDate);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_FieldCheck_Job' AND object_id=OBJECT_ID(N'app.FieldCheck')) CREATE INDEX IX_FieldCheck_Job ON app.FieldCheck(CrewJobKey);
IF OBJECT_ID(N'app.FieldCheckItem',N'U') IS NULL CREATE TABLE app.FieldCheckItem(
 FieldCheckItemKey BIGINT IDENTITY PRIMARY KEY, FieldCheckKey BIGINT NOT NULL, ItemCode NVARCHAR(20) NOT NULL, ConditionCode NVARCHAR(12) NOT NULL,
 CONSTRAINT UQ_FieldCheckItem UNIQUE(FieldCheckKey,ItemCode),
 CONSTRAINT FK_FieldCheckItem_Check FOREIGN KEY(FieldCheckKey) REFERENCES app.FieldCheck(FieldCheckKey),
 CONSTRAINT CK_FieldCheckItem_Condition CHECK(ConditionCode IN(N'GOOD',N'WORN',N'DAMAGED',N'MISSING',N'CLEAR',N'SIGNS',N'ACTIVE',N'NOT_CHECKED')));
GO
/* Handover, saved answers, saved case templates and roll-outs (collaboration C10, docs/collaboration-c10-plan.md). A handover moves ownership, never access. Saved answers are free text read only by staff
   who see the place; they never go into a notice, Slack or the audit log. A roll-out's progress is read from its actions, which carry its initiative code. */
IF OBJECT_ID(N'app.HandoverPack',N'U') IS NULL CREATE TABLE app.HandoverPack(
 HandoverPackKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PropertyKey BIGINT NOT NULL, DutyCode NVARCHAR(20) NULL, FromUserKey BIGINT NOT NULL, ToUserKey BIGINT NOT NULL,
 NoteText NVARCHAR(500) NULL, StatusCode NVARCHAR(10) NOT NULL, ReasonText NVARCHAR(300) NULL, CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, AnsweredAtUtc DATETIME2(3) NULL,
 MovedDutyCount INT NOT NULL DEFAULT(0), MovedExceptionCount INT NOT NULL DEFAULT(0), MovedCaseCount INT NOT NULL DEFAULT(0), MovedChannelCount INT NOT NULL DEFAULT(0), MovedNoteCount INT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_HandoverPack_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_HandoverPack_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_HandoverPack_From FOREIGN KEY(FromUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_HandoverPack_To FOREIGN KEY(ToUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_HandoverPack_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_HandoverPack_People CHECK(FromUserKey<>ToUserKey),
 CONSTRAINT CK_HandoverPack_Status CHECK(StatusCode IN(N'OFFERED',N'ACCEPTED',N'RETURNED',N'WITHDRAWN')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HandoverPack_To' AND object_id=OBJECT_ID(N'app.HandoverPack')) CREATE INDEX IX_HandoverPack_To ON app.HandoverPack(ToUserKey,StatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_HandoverPack_From' AND object_id=OBJECT_ID(N'app.HandoverPack')) CREATE INDEX IX_HandoverPack_From ON app.HandoverPack(FromUserKey,StatusCode);
IF OBJECT_ID(N'app.KnowledgeNote',N'U') IS NULL CREATE TABLE app.KnowledgeNote(
 KnowledgeNoteKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), Title NVARCHAR(120) NOT NULL, QuestionText NVARCHAR(300) NOT NULL, AnswerText NVARCHAR(1500) NOT NULL,
 PropertyKey BIGINT NULL, DutyCode NVARCHAR(20) NULL, PlaybookCode NVARCHAR(40) NULL, SourceTypeCode NVARCHAR(16) NOT NULL, SourcePublicId UNIQUEIDENTIFIER NULL,
 OwnerUserKey BIGINT NOT NULL, ReviewDate DATE NOT NULL, StatusCode NVARCHAR(8) NOT NULL, CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL, ReviewAskedDate DATE NULL,
 CONSTRAINT UQ_KnowledgeNote_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_KnowledgeNote_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_KnowledgeNote_Owner FOREIGN KEY(OwnerUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_KnowledgeNote_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_KnowledgeNote_Source CHECK(SourceTypeCode IN(N'SCRATCH',N'FIGURE_QUESTION',N'CASE')),
 CONSTRAINT CK_KnowledgeNote_Status CHECK(StatusCode IN(N'CURRENT',N'RETIRED')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_KnowledgeNote_Property' AND object_id=OBJECT_ID(N'app.KnowledgeNote')) CREATE INDEX IX_KnowledgeNote_Property ON app.KnowledgeNote(PropertyKey,StatusCode);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_KnowledgeNote_Owner' AND object_id=OBJECT_ID(N'app.KnowledgeNote')) CREATE INDEX IX_KnowledgeNote_Owner ON app.KnowledgeNote(OwnerUserKey,StatusCode);
IF OBJECT_ID(N'app.CaseTemplateSaved',N'U') IS NULL CREATE TABLE app.CaseTemplateSaved(
 CaseTemplateSavedKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), CaseFileKey BIGINT NOT NULL, Label NVARCHAR(80) NOT NULL, TitleText NVARCHAR(160) NOT NULL, DutyCodesText NVARCHAR(200) NOT NULL,
 StateCode NVARCHAR(10) NOT NULL, ProposedByUserKey BIGINT NOT NULL, ProposedAtUtc DATETIME2(3) NOT NULL, DecidedByUserKey BIGINT NULL, DecidedAtUtc DATETIME2(3) NULL, ReasonText NVARCHAR(300) NULL,
 CONSTRAINT UQ_CaseTemplateSaved_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_CaseTemplateSaved_Case FOREIGN KEY(CaseFileKey) REFERENCES app.CaseFile(CaseFileKey),
 CONSTRAINT FK_CaseTemplateSaved_Proposer FOREIGN KEY(ProposedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_CaseTemplateSaved_Decider FOREIGN KEY(DecidedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_CaseTemplateSaved_State CHECK(StateCode IN(N'PROPOSED',N'APPROVED',N'RETURNED')),
 CONSTRAINT CK_CaseTemplateSaved_SecondPerson CHECK(DecidedByUserKey IS NULL OR DecidedByUserKey<>ProposedByUserKey));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_CaseTemplateSaved_Case' AND object_id=OBJECT_ID(N'app.CaseTemplateSaved')) CREATE INDEX IX_CaseTemplateSaved_Case ON app.CaseTemplateSaved(CaseFileKey);
IF OBJECT_ID(N'app.RollOut',N'U') IS NULL CREATE TABLE app.RollOut(
 RollOutKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), Title NVARCHAR(200) NOT NULL, DescriptionText NVARCHAR(1000) NULL, PriorityCode NVARCHAR(20) NOT NULL, DueDate DATE NULL,
 InitiativeCode NVARCHAR(60) NOT NULL, LeadUserKey BIGINT NOT NULL, CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_RollOut_PublicId UNIQUE(PublicId), CONSTRAINT UQ_RollOut_Code UNIQUE(InitiativeCode),
 CONSTRAINT FK_RollOut_Lead FOREIGN KEY(LeadUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_RollOut_CreatedBy FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey));
/* V6 (industry expansion): accepted plans, vendor quotes, process steps and changes, and the value record. */
IF OBJECT_ID(N'app.AcceptedPlan',N'U') IS NULL CREATE TABLE app.AcceptedPlan(
 AcceptedPlanKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), PlannerCode NVARCHAR(16) NOT NULL, PropertyKey BIGINT NULL, GoalText NVARCHAR(300) NOT NULL,
 AcceptedByUserKey BIGINT NOT NULL, BusinessDate DATE NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_AcceptedPlan_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_AcceptedPlan_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AcceptedPlan_User FOREIGN KEY(AcceptedByUserKey) REFERENCES app.AppUser(AppUserKey));
IF OBJECT_ID(N'app.AcceptedPlanLine',N'U') IS NULL CREATE TABLE app.AcceptedPlanLine(
 AcceptedPlanLineKey BIGINT IDENTITY PRIMARY KEY, AcceptedPlanKey BIGINT NOT NULL, SortOrder INT NOT NULL, SubjectCode NVARCHAR(60) NOT NULL, DetailText NVARCHAR(600) NOT NULL,
 CONSTRAINT UQ_AcceptedPlanLine UNIQUE(AcceptedPlanKey,SortOrder),
 CONSTRAINT FK_AcceptedPlanLine_Plan FOREIGN KEY(AcceptedPlanKey) REFERENCES app.AcceptedPlan(AcceptedPlanKey));
IF OBJECT_ID(N'app.VendorQuote',N'U') IS NULL CREATE TABLE app.VendorQuote(
 VendorQuoteKey BIGINT IDENTITY PRIMARY KEY, WorkOrderKey BIGINT NOT NULL, VendorKey BIGINT NOT NULL,
 Amount DECIMAL(19,4) NOT NULL, QuotedDate DATE NOT NULL, ValidUntilDate DATE NOT NULL, LeadDays INT NOT NULL,
 CONSTRAINT UQ_VendorQuote UNIQUE(WorkOrderKey,VendorKey),
 CONSTRAINT FK_VendorQuote_WorkOrder FOREIGN KEY(WorkOrderKey) REFERENCES dw.FactWorkOrder(WorkOrderKey),
 CONSTRAINT FK_VendorQuote_Vendor FOREIGN KEY(VendorKey) REFERENCES dw.DimVendor(VendorKey),
 CONSTRAINT CK_VendorQuote_Values CHECK(Amount>0 AND LeadDays>=0));
IF OBJECT_ID(N'dw.FactProcessStep',N'U') IS NULL CREATE TABLE dw.FactProcessStep(
 ProcessStepKey BIGINT IDENTITY PRIMARY KEY, ProcessCode NVARCHAR(10) NOT NULL, PropertyKey BIGINT NOT NULL, CaseRef NVARCHAR(40) NOT NULL, StepSequence SMALLINT NOT NULL,
 StepCode NVARCHAR(24) NOT NULL, TeamCode NVARCHAR(24) NOT NULL, EnteredDate DATE NOT NULL, LeftDate DATE NULL, IsReturn BIT NOT NULL DEFAULT(0),
 CONSTRAINT UQ_ProcessStep UNIQUE(ProcessCode,CaseRef,StepSequence),
 CONSTRAINT FK_ProcessStep_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ProcessStep_Dates CHECK(LeftDate IS NULL OR LeftDate>=EnteredDate));
IF OBJECT_ID(N'dw.FactProcessChange',N'U') IS NULL CREATE TABLE dw.FactProcessChange(
 ProcessChangeKey BIGINT IDENTITY PRIMARY KEY, ProcessCode NVARCHAR(10) NOT NULL, ChangeDate DATE NOT NULL, DescriptionText NVARCHAR(200) NOT NULL,
 CONSTRAINT UQ_ProcessChange UNIQUE(ProcessCode,ChangeDate));
IF OBJECT_ID(N'app.ValueFinding',N'U') IS NULL CREATE TABLE app.ValueFinding(
 ValueFindingKey BIGINT IDENTITY PRIMARY KEY, KindCode NVARCHAR(24) NOT NULL, SubjectCode NVARCHAR(60) NOT NULL, PropertyKey BIGINT NOT NULL,
 ReviewCode NVARCHAR(16) NOT NULL, Title NVARCHAR(200) NOT NULL, FoundAmount DECIMAL(19,4) NOT NULL, FoundDate DATE NOT NULL, ActedDate DATE NULL, ClosedDate DATE NULL,
 BasisCode NVARCHAR(10) NOT NULL DEFAULT N'UNKNOWN', ValueAmount DECIMAL(19,4) NULL, BasisText NVARCHAR(300) NULL,
 CONSTRAINT UQ_ValueFinding UNIQUE(KindCode,SubjectCode,PropertyKey),
 CONSTRAINT FK_ValueFinding_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_ValueFinding_Basis CHECK((BasisCode IN(N'MEASURED',N'ESTIMATED') AND ValueAmount IS NOT NULL) OR (BasisCode=N'UNKNOWN' AND ValueAmount IS NULL)));
GO
/* Industry expansion V7a: the living simulation. A run is one season; SimChange is its undo journal (the values each fact held before, or that a row was added); facts change only in the
   procedures of db/sim-procedures.sql, which journal in the same transaction. ActiveSlot is 1 until the run is reset, so only one run can hold changes. */
IF OBJECT_ID(N'app.SimRun',N'U') IS NULL CREATE TABLE app.SimRun(
 SimRunKey BIGINT IDENTITY PRIMARY KEY, SeasonCode NVARCHAR(16) NOT NULL, RandomSeed INT NOT NULL,
 StartDate DATE NOT NULL, SeasonDate DATE NOT NULL, WeekNo INT NOT NULL DEFAULT(0), TotalWeeks INT NOT NULL, ShockPercent DECIMAL(9,4) NOT NULL,
 StateCode NVARCHAR(10) NOT NULL, ActiveSlot TINYINT NULL, StartedByUserKey BIGINT NOT NULL, StartedAtUtc DATETIME2(3) NOT NULL, EndedAtUtc DATETIME2(3) NULL, ResetAtUtc DATETIME2(3) NULL,
 CheckResult NVARCHAR(4) NULL, JournalRows INT NULL, ResetMilliseconds INT NULL,
 CONSTRAINT FK_SimRun_User FOREIGN KEY(StartedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SimRun_State CHECK(StateCode IN(N'RUNNING',N'ENDED',N'RESET')),
 CONSTRAINT CK_SimRun_Weeks CHECK(TotalWeeks BETWEEN 2 AND 12 AND WeekNo BETWEEN 0 AND TotalWeeks));
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_SimRun_Active' AND object_id=OBJECT_ID(N'app.SimRun')) CREATE UNIQUE INDEX UX_SimRun_Active ON app.SimRun(ActiveSlot) WHERE ActiveSlot IS NOT NULL;
GO
IF OBJECT_ID(N'app.SimRunProperty',N'U') IS NULL CREATE TABLE app.SimRunProperty(
 SimRunPropertyKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL,
 CONSTRAINT UQ_SimRunProperty UNIQUE(SimRunKey,PropertyKey),
 CONSTRAINT FK_SimRunProperty_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey),
 CONSTRAINT FK_SimRunProperty_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
IF OBJECT_ID(N'app.SimBaseline',N'U') IS NULL CREATE TABLE app.SimBaseline(
 SimBaselineKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, TableName NVARCHAR(60) NOT NULL, RowTotal BIGINT NOT NULL, ValueTotal DECIMAL(28,4) NOT NULL,
 CONSTRAINT UQ_SimBaseline UNIQUE(SimRunKey,TableName),
 CONSTRAINT FK_SimBaseline_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey));
IF OBJECT_ID(N'app.SimChange',N'U') IS NULL CREATE TABLE app.SimChange(
 SimChangeKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, TableName NVARCHAR(60) NOT NULL, RowKey BIGINT NOT NULL, ChangeCode NCHAR(1) NOT NULL, BeforeJson NVARCHAR(400) NULL, WeekNo INT NOT NULL,
 CONSTRAINT UQ_SimChange UNIQUE(SimRunKey,TableName,RowKey),
 CONSTRAINT FK_SimChange_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey),
 CONSTRAINT CK_SimChange_Code CHECK((ChangeCode=N'U' AND BeforeJson IS NOT NULL) OR (ChangeCode=N'I' AND BeforeJson IS NULL)));
IF OBJECT_ID(N'app.SimDecision',N'U') IS NULL CREATE TABLE app.SimDecision(
 SimDecisionKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, WeekNo INT NOT NULL, PropertyKey BIGINT NOT NULL, LeverCode NVARCHAR(16) NOT NULL, LeverValue DECIMAL(19,4) NOT NULL,
 AppUserKey BIGINT NOT NULL, DecidedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT FK_SimDecision_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey),
 CONSTRAINT FK_SimDecision_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_SimDecision_User FOREIGN KEY(AppUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_SimDecision_Lever CHECK(LeverCode IN(N'RENT',N'CONCESSION',N'FOLLOWUP',N'HOURS',N'CREWS')));
IF OBJECT_ID(N'app.SimWeek',N'U') IS NULL CREATE TABLE app.SimWeek(
 SimWeekKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, WeekNo INT NOT NULL, WeekEnding DATE NOT NULL, PropertyKey BIGINT NOT NULL,
 SeededLeases INT NOT NULL, SimulatedLeases INT NOT NULL, ConcessionCost DECIMAL(19,4) NOT NULL, LeasingCost DECIMAL(19,4) NOT NULL,
 WorkOpened INT NOT NULL DEFAULT(0), WorkDone INT NOT NULL DEFAULT(0), TurnsOpened INT NOT NULL DEFAULT(0), TurnsReady INT NOT NULL DEFAULT(0), OtherCost DECIMAL(19,4) NOT NULL DEFAULT(0),
 CONSTRAINT UQ_SimWeek UNIQUE(SimRunKey,WeekNo,PropertyKey),
 CONSTRAINT FK_SimWeek_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey),
 CONSTRAINT FK_SimWeek_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey));
GO
/* V7b: the decision lab. A request may carry a kind and, on each option, up to four named figures with their basis; the actual is recorded at review. */
IF COL_LENGTH(N'app.DecisionRequest',N'KindCode') IS NULL ALTER TABLE app.DecisionRequest ADD KindCode NVARCHAR(12) NULL;
GO
IF OBJECT_ID(N'app.DecisionFigure',N'U') IS NULL CREATE TABLE app.DecisionFigure(
 DecisionFigureKey BIGINT IDENTITY PRIMARY KEY, DecisionRequestKey BIGINT NOT NULL, OptionNo INT NOT NULL, FigureNo INT NOT NULL, FigureLabel NVARCHAR(60) NOT NULL, UnitCode NVARCHAR(10) NOT NULL,
 ProjectedValue DECIMAL(19,4) NOT NULL, BasisText NVARCHAR(200) NOT NULL, ActualValue DECIMAL(19,4) NULL,
 CONSTRAINT UQ_DecisionFigure UNIQUE(DecisionRequestKey,OptionNo,FigureNo),
 CONSTRAINT FK_DecisionFigure_Request FOREIGN KEY(DecisionRequestKey) REFERENCES app.DecisionRequest(DecisionRequestKey),
 CONSTRAINT CK_DecisionFigure_Unit CHECK(UnitCode IN(N'CURRENCY',N'NUMBER',N'PERCENT',N'DAYS')),
 CONSTRAINT CK_DecisionFigure_Numbers CHECK(OptionNo BETWEEN 1 AND 5 AND FigureNo BETWEEN 1 AND 4));
/* V7g: work seasons record what was opened and cleared, and outside crews are a choice. */
IF COL_LENGTH(N'app.SimWeek',N'WorkOpened') IS NULL ALTER TABLE app.SimWeek ADD
 WorkOpened INT NOT NULL DEFAULT(0), WorkDone INT NOT NULL DEFAULT(0), TurnsOpened INT NOT NULL DEFAULT(0), TurnsReady INT NOT NULL DEFAULT(0), OtherCost DECIMAL(19,4) NOT NULL DEFAULT(0);
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SimDecision_Lever' AND definition NOT LIKE N'%CREWS%')
BEGIN
 ALTER TABLE app.SimDecision DROP CONSTRAINT CK_SimDecision_Lever;
 ALTER TABLE app.SimDecision ADD CONSTRAINT CK_SimDecision_Lever CHECK(LeverCode IN(N'RENT',N'CONCESSION',N'FOLLOWUP',N'HOURS',N'CREWS'));
END
GO
/* V7f: the highest key each work table held when a season started. Reset removes what was added above it for the season's properties. */
IF OBJECT_ID(N'app.SimWatermark',N'U') IS NULL CREATE TABLE app.SimWatermark(
 SimWatermarkKey BIGINT IDENTITY PRIMARY KEY, SimRunKey BIGINT NOT NULL, TableName NVARCHAR(60) NOT NULL, LastKey BIGINT NOT NULL,
 CONSTRAINT UQ_SimWatermark UNIQUE(SimRunKey,TableName),
 CONSTRAINT FK_SimWatermark_Run FOREIGN KEY(SimRunKey) REFERENCES app.SimRun(SimRunKey));
GO
/* V7d: the automation builder. "When this, draft that and tell them": it drafts and notifies only, and a second person switches it on. */
IF OBJECT_ID(N'ops.Automation',N'U') IS NULL CREATE TABLE ops.Automation(
 AutomationKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), Title NVARCHAR(120) NOT NULL, TriggerKindCode NVARCHAR(10) NOT NULL, TriggerCode NVARCHAR(40) NOT NULL,
 ActionTitle NVARCHAR(160) NOT NULL, ChecklistText NVARCHAR(2000) NOT NULL, NotifyRoleCode NVARCHAR(40) NOT NULL, StateCode NVARCHAR(6) NOT NULL DEFAULT N'DRAFT',
 CreatedByUserKey BIGINT NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, SwitchedByUserKey BIGINT NULL, SwitchedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_Automation_PublicId UNIQUE(PublicId),
 CONSTRAINT FK_Automation_Creator FOREIGN KEY(CreatedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT FK_Automation_Switcher FOREIGN KEY(SwitchedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_Automation_Trigger CHECK(TriggerKindCode IN(N'EXCEPTION',N'KNOCKON',N'WATCH')),
 CONSTRAINT CK_Automation_State CHECK(StateCode IN(N'DRAFT',N'ON',N'OFF')),
 CONSTRAINT CK_Automation_SecondPerson CHECK(StateCode<>N'ON' OR (SwitchedByUserKey IS NOT NULL AND SwitchedByUserKey<>CreatedByUserKey)));
IF OBJECT_ID(N'app.AutomationDraft',N'U') IS NULL CREATE TABLE app.AutomationDraft(
 AutomationDraftKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), AutomationKey BIGINT NOT NULL, SourceCode NVARCHAR(100) NOT NULL, PropertyKey BIGINT NOT NULL,
 SourceText NVARCHAR(200) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL, StateCode NVARCHAR(10) NOT NULL DEFAULT N'OPEN', ClosedByUserKey BIGINT NULL, ClosedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_AutomationDraft_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_AutomationDraft_Once UNIQUE(AutomationKey,SourceCode),
 CONSTRAINT FK_AutomationDraft_Automation FOREIGN KEY(AutomationKey) REFERENCES ops.Automation(AutomationKey),
 CONSTRAINT FK_AutomationDraft_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT FK_AutomationDraft_User FOREIGN KEY(ClosedByUserKey) REFERENCES app.AppUser(AppUserKey),
 CONSTRAINT CK_AutomationDraft_State CHECK(StateCode IN(N'OPEN',N'USED',N'DISMISSED')));
GO
/* DS9: a figure watched from DataScope. The watch is codes, member keys and a limit; the address opens the analysis again. An action may link back to one too. */
IF COL_LENGTH(N'ops.Automation',N'WatchJson') IS NULL ALTER TABLE ops.Automation ADD WatchJson NVARCHAR(MAX) NULL, WatchAddress NVARCHAR(2000) NULL;
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Automation_Trigger' AND parent_object_id=OBJECT_ID(N'ops.Automation') AND definition NOT LIKE N'%WATCH%')
BEGIN
 ALTER TABLE ops.Automation DROP CONSTRAINT CK_Automation_Trigger;
 ALTER TABLE ops.Automation ADD CONSTRAINT CK_Automation_Trigger CHECK(TriggerKindCode IN(N'EXCEPTION',N'KNOCKON',N'WATCH'));
END
GO
IF COL_LENGTH(N'app.ActionItem',N'AnalysisAddress') IS NULL ALTER TABLE app.ActionItem ADD AnalysisAddress NVARCHAR(2000) NULL;
GO
/* DataScope DS10: community activity for the Living team. Counts by property only; no resident is in a row, and the resident pages do not read these. */
IF OBJECT_ID(N'dw.FactCommunityActivity',N'U') IS NULL CREATE TABLE dw.FactCommunityActivity(
 CommunityActivityKey BIGINT IDENTITY PRIMARY KEY, ActivityCode NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, KindCode NVARCHAR(12) NOT NULL, EventDate DATE NOT NULL,
 Capacity INT NOT NULL, Going INT NOT NULL, Attended INT NOT NULL,
 CONSTRAINT UQ_CommunityActivity_Code UNIQUE(ActivityCode),
 CONSTRAINT FK_CommunityActivity_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_CommunityActivity_Kind CHECK(KindCode IN(N'SOCIAL',N'STUDY',N'WELLNESS',N'CULTURE',N'FOOD')),
 CONSTRAINT CK_CommunityActivity_Counts CHECK(Capacity>0 AND Going BETWEEN 0 AND Capacity AND Attended BETWEEN 0 AND Going));
IF OBJECT_ID(N'dw.FactAmenityUse',N'U') IS NULL CREATE TABLE dw.FactAmenityUse(
 AmenityUseKey BIGINT IDENTITY PRIMARY KEY, PropertyKey BIGINT NOT NULL, MonthStartDate DATE NOT NULL, AmenityCode NVARCHAR(20) NOT NULL, TimeBandCode NVARCHAR(12) NOT NULL,
 SlotsOpen INT NOT NULL, SlotsBooked INT NOT NULL, SlotsUsed INT NOT NULL,
 CONSTRAINT UQ_AmenityUse UNIQUE(PropertyKey,MonthStartDate,AmenityCode,TimeBandCode),
 CONSTRAINT FK_AmenityUse_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey),
 CONSTRAINT CK_AmenityUse_Band CHECK(TimeBandCode IN(N'MORNING',N'AFTERNOON',N'EVENING')),
 CONSTRAINT CK_AmenityUse_Counts CHECK(SlotsOpen>0 AND SlotsBooked BETWEEN 0 AND SlotsOpen AND SlotsUsed BETWEEN 0 AND SlotsBooked));
GO
CREATE OR ALTER FUNCTION sem.fnDsEvents(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       f.KindCode,f.EventDate,f.Capacity,f.Going,f.Attended
FROM dw.FactCommunityActivity f
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=f.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=f.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE f.EventDate<=@AsOfDate;
GO
CREATE OR ALTER FUNCTION sem.fnDsAmenityUse(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT r.PublicId RegionId,r.RegionName,m.PublicId MarketId,m.MarketName,c.PublicId CampusId,c.CampusName,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,
       f.AmenityCode,CASE f.AmenityCode WHEN N'study-room' THEN N'Study room' WHEN N'game-room' THEN N'Game room' WHEN N'gym' THEN N'Fitness room' ELSE N'Laundry lounge' END AmenityName,
       f.TimeBandCode,f.MonthStartDate MonthDate,f.SlotsOpen,f.SlotsBooked,f.SlotsUsed
FROM dw.FactAmenityUse f
JOIN app.fnAllowedProperty(@AppUserKey,@AsOfUtc) a ON a.PropertyKey=f.PropertyKey
JOIN dw.DimProperty p ON p.PropertyKey=f.PropertyKey AND p.IsActive=1
JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN dw.DimMarket m ON m.MarketKey=p.MarketKey
JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey
WHERE f.MonthStartDate<=@AsOfDate;
GO
/* DataScope DS11: a vendor company's own crew jobs. The company is the one of the person's own crew relationship in force (the oldest), and only for an administrator,
   dispatcher or supervisor: nothing else can reach a row. No worker, resident, amount or internal key is projected. */
CREATE OR ALTER FUNCTION sem.fnDsCrewJobs(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,w.CategoryCode,j.WindowCode,CONVERT(date,j.OfferedAtUtc) OfferedDate,
       CASE WHEN d.Decided=1 THEN j.StatusCode WHEN j.OfferedUntil<@AsOfDate THEN N'EXPIRED' ELSE N'OFFERED' END JobStateCode,
       CASE WHEN d.Decided=1 AND j.StatusCode=N'DECLINED' THEN j.DeclineReasonCode ELSE N'NOT_DECLINED' END DeclineReasonCode,
       ISNULL(rv.DecisionCode,N'NOT_REVIEWED') ReviewCode,
       CASE WHEN d.Decided=1 THEN 1 ELSE 0 END IsAnswered,
       CASE WHEN d.Decided=1 AND j.StatusCode=N'ACCEPTED' THEN 1 ELSE 0 END IsAccepted,
       CASE WHEN d.Decided=1 AND j.StatusCode=N'DECLINED' THEN 1 ELSE 0 END IsDeclined,
       CASE WHEN v.StatusCode=N'COMPLETED' AND CONVERT(date,v.CompletedAtUtc)<=@AsOfDate THEN 1 ELSE 0 END IsCompleted,
       CASE WHEN rv.DecisionCode IS NOT NULL THEN 1 ELSE 0 END IsReviewed,
       CASE WHEN rw.Rounds>0 THEN 1 ELSE 0 END IsReworked
FROM (SELECT TOP(1) r.OrganizationKey,r.RelationshipCode
      FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey=r.OrganizationKey AND o.OrganizationTypeCode=N'VENDOR'
      WHERE r.AppUserKey=@AppUserKey AND r.ProductCode=N'crew' AND r.StatusCode=N'ACTIVE' AND r.StartUtc<=@AsOfUtc AND (r.EndUtc IS NULL OR r.EndUtc>@AsOfUtc)
      ORDER BY r.StartUtc,r.RelationshipKey) me
JOIN app.CrewJob j ON j.OrganizationKey=me.OrganizationKey
JOIN dw.FactWorkOrder w ON w.WorkOrderKey=j.WorkOrderKey
JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey AND p.IsActive=1
CROSS APPLY(SELECT CASE WHEN j.StatusCode<>N'OFFERED' AND (j.DecidedAtUtc IS NULL OR CONVERT(date,j.DecidedAtUtc)<=@AsOfDate) THEN 1 ELSE 0 END Decided) d
LEFT JOIN app.CrewJobVisit v ON v.CrewJobKey=j.CrewJobKey
OUTER APPLY(SELECT TOP(1) x.DecisionCode FROM app.CrewJobReview x WHERE x.CrewJobKey=j.CrewJobKey AND CONVERT(date,x.ReviewedAtUtc)<=@AsOfDate ORDER BY x.ReviewedAtUtc DESC,x.CrewJobReviewKey DESC) rv
OUTER APPLY(SELECT COUNT(*) Rounds FROM app.CrewJobReview y WHERE y.CrewJobKey=j.CrewJobKey AND y.DecisionCode=N'REWORK' AND CONVERT(date,y.ReviewedAtUtc)<=@AsOfDate) rw
WHERE me.RelationshipCode IN(N'ADMIN',N'DISPATCHER',N'SUPERVISOR') AND CONVERT(date,j.OfferedAtUtc)<=@AsOfDate;
GO
/* DataScope DS11: the approved reporting packages of the person's own organization. Which agreements may be read (access in force, the product and the role) is decided by
   the API, which narrows the query to them. A package with any figure not shown (small-number suppression) is left out whole, so nothing hidden is read as 0. */
CREATE OR ALTER FUNCTION sem.fnDsConnectPackages(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT x.AgreementId,x.AgreementCode,x.PropertyId,x.PropertyName,x.PropertyTypeCode,x.PackageDate,x.RentableBeds,x.LeasedBeds,x.VacantBeds
FROM (
 SELECT ca.PublicId AgreementId,a.AgreementCode,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,k.AsOfDate PackageDate,m.RentableBeds,m.LeasedBeds,m.VacantBeds,
        ROW_NUMBER() OVER(PARTITION BY k.ConnectAgreementKey,k.AsOfDate ORDER BY k.DecidedAtUtc DESC,k.ConnectPackageKey DESC) Pick
 FROM (SELECT TOP(1) r.OrganizationKey
       FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey=r.OrganizationKey AND o.OrganizationTypeCode=N'UNIVERSITY'
       WHERE r.AppUserKey=@AppUserKey AND r.ProductCode=N'connect' AND r.StatusCode=N'ACTIVE' AND r.StartUtc<=@AsOfUtc AND (r.EndUtc IS NULL OR r.EndUtc>@AsOfUtc)
       ORDER BY r.StartUtc,r.RelationshipKey) me
 JOIN app.ConnectAgreement ca ON ca.OrganizationKey=me.OrganizationKey
 JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey
 JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey
 JOIN app.ConnectPackage k ON k.ConnectAgreementKey=ca.ConnectAgreementKey AND k.StatusCode=N'APPROVED' AND k.AsOfDate<=@AsOfDate AND CONVERT(date,k.DecidedAtUtc)<=@AsOfDate
 CROSS APPLY(SELECT MAX(CASE WHEN pm.MeasureCode=N'RENTABLE_BEDS' THEN pm.ValueNumber END) RentableBeds,
                    MAX(CASE WHEN pm.MeasureCode=N'LEASED_BEDS' THEN pm.ValueNumber END) LeasedBeds,
                    MAX(CASE WHEN pm.MeasureCode=N'VACANT_BEDS' THEN pm.ValueNumber END) VacantBeds
             FROM app.ConnectPackageMeasure pm WHERE pm.ConnectPackageKey=k.ConnectPackageKey) m
) x
WHERE x.Pick=1 AND x.RentableBeds IS NOT NULL AND x.LeasedBeds IS NOT NULL AND x.VacantBeds IS NOT NULL;
GO
/* DataScope DS11: the obligations of the person's own organization's agreements, as the partner register reads them. No name of a person and no amount. */
CREATE OR ALTER FUNCTION sem.fnDsConnectObligations(@AppUserKey BIGINT,@AsOfUtc DATETIME2(3),@AsOfDate DATE)
RETURNS TABLE AS RETURN
SELECT ca.PublicId AgreementId,a.AgreementCode,p.PublicId PropertyId,p.PropertyName,p.PropertyTypeCode,o.ObligationStatusCode,o.EvidenceStatusCode,o.DueDate,c.IsComplete,
       CASE WHEN c.IsComplete=0 AND o.DueDate<@AsOfDate THEN 1 ELSE 0 END IsOverdue
FROM (SELECT TOP(1) r.OrganizationKey
      FROM app.Relationship r JOIN app.Organization g ON g.OrganizationKey=r.OrganizationKey AND g.OrganizationTypeCode=N'UNIVERSITY'
      WHERE r.AppUserKey=@AppUserKey AND r.ProductCode=N'connect' AND r.StatusCode=N'ACTIVE' AND r.StartUtc<=@AsOfUtc AND (r.EndUtc IS NULL OR r.EndUtc>@AsOfUtc)
      ORDER BY r.StartUtc,r.RelationshipKey) me
JOIN app.ConnectAgreement ca ON ca.OrganizationKey=me.OrganizationKey
JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey
JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey
JOIN dw.FactPartnershipObligation o ON o.PartnershipAgreementKey=a.PartnershipAgreementKey
CROSS APPLY(SELECT CASE WHEN o.ObligationStatusCode IN(N'COMPLETE',N'ACCEPTED') AND o.EvidenceStatusCode IN(N'COMPLETE',N'ACCEPTED') THEN 1 ELSE 0 END IsComplete) c
WHERE o.DueDate<=@AsOfDate;
GO
SET NOEXEC OFF;
GO
