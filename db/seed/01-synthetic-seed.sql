/*
Campus Insights - synthetic enterprise seed (db/seed/01-synthetic-seed.sql)
Run after db/01-schema.sql, inside the CampusInsights database. All records are fictional.
The seed is one atomic transaction (it shares variables and a temp table across its steps, so it is deliberately a single file). It runs only
when dw.DimProperty is empty; otherwise it prints a skip message. To start again, run db/00-drop-all.sql and db/01-schema.sql first.
Fixed codes and deterministic modulo formulas, no random numbers: a reset reproduces the same data.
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
   (N'SYN-PARTNER',N'Synthetic Partnership Feed',N'PARTNERSHIPS',1),(N'SYN-OWNER',N'Synthetic Ownership Reporting Feed',N'OWNERSHIP',1),(N'SYN-LEGAL',N'Synthetic Legal Register Feed',N'LEGAL',1);
  INSERT INTO stg.IngestionBatch(SourceSystemId,DatasetCode,BatchCode,StartedAtUtc,CompletedAtUtc,StatusCode,RowsReceived,RowsAccepted,RowsRejected,GeneratorVersion)
  SELECT SourceSystemId,DomainCode,N'SYN-SEED-'+SourceCode,'2026-12-01T08:00:00','2026-12-01T08:05:00',N'SUCCEEDED',100,100,0,N'1.1'
  FROM ref.SourceSystem;
  INSERT INTO stg.InboundRecord(IngestionBatchKey,SourceRecordCode,SourceModifiedAtUtc,PayloadJson,ValidationStatusCode)
  SELECT b.IngestionBatchKey,N'SAMPLE-'+b.DatasetCode,'2026-12-01T07:55:00',
         N'{"synthetic":true,"dataset":"'+STRING_ESCAPE(b.DatasetCode,'json')+N'","note":"Campus Insights sample staging payload"}',N'VALIDATED'
  FROM stg.IngestionBatch b;

  /* 2022-01-01 through 2031-12-31 supports pace milestones for 2023 terms. */
  ;WITH N AS(SELECT TOP(3653) ROW_NUMBER() OVER(ORDER BY(SELECT NULL))-1 n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  D AS(SELECT DATEADD(DAY,n,CONVERT(date,'20220101')) DateValue FROM N)
  INSERT INTO dw.DimDate(DateKey,DateValue,CalendarYear,CalendarQuarter,MonthNumber,MonthName,DayOfMonth,DayOfWeekNumber,DayName,WeekStartDate,MonthStartDate,MonthEndDate,IsWeekend)
  SELECT CONVERT(bigint,YEAR(DateValue))*10000+MONTH(DateValue)*100+DAY(DateValue),DateValue,YEAR(DateValue),DATEPART(QUARTER,DateValue),MONTH(DateValue),DATENAME(MONTH,DateValue),DAY(DateValue),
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

  /* Property profiles: the story behind each property's numbers. Every fact generator below reads this table, so a property behaves the same way in leasing, finance and operations.
     LeasedOff / LeasedPeak: the leased share of rentable beds outside and in June to August; Drift: change in that share per year; OpenMonth and RampMonths: a lease-up property's
     first month and how long it takes to reach its level; RentIdx: rent and revenue level (1.0 is the standard); RepairMult and UtilMult: repairs and utilities cost level; LeaseRate:
     percent of beds with a lease for the coming Fall; RenewRate: share of eligible beds that accept a renewal in the latest cohort and RenewSlope: how much it rises each year (negative
     is falling); DelinqIdx: size of the past-due buckets; TurnLag: days added to a turn; LeadMult: share of inquiries relative to size; ConvMult: how well applications convert;
     RespMult: how slowly leads get a response; PaceSlope: how much stronger earlier years paced (positive is a decline); CancelRate: cancelled share of gross leased beds;
     CancelDiv: one lease in this many is cancelled (0 is the standard); ExpDrift: extra yearly growth in utilities, repairs and contracts; MktTrend: yearly growth in marketing spend.
     The rows follow the scenario catalogue (docs/03, SCN-001 to SCN-015): W-004 strong demand and weak conversion, W-002 full but costs rising, S-002 renewals falling,
     C-003 slow turns, E-004 pace behind last year, S-003 a utility spike, E-002 cancellations, E-001 renewals improving, S-001 more marketing for little gain, W-003 lease-up.
     Fixed values, no random numbers. */
  CREATE TABLE #Prof(PropertyKey BIGINT NOT NULL,PropertyCode NVARCHAR(30) NOT NULL PRIMARY KEY,LeasedOff DECIMAL(6,4) NOT NULL,LeasedPeak DECIMAL(6,4) NOT NULL,Drift DECIMAL(6,4) NOT NULL,
    OpenMonth DATE NULL,RampMonths INT NOT NULL,RentIdx DECIMAL(6,3) NOT NULL,RepairMult DECIMAL(6,3) NOT NULL,UtilMult DECIMAL(6,3) NOT NULL,LeaseRate INT NOT NULL,
    RenewRate DECIMAL(6,3) NOT NULL,DelinqIdx DECIMAL(6,3) NOT NULL,TurnLag INT NOT NULL,RenewSlope DECIMAL(6,3) NOT NULL,LeadMult DECIMAL(6,3) NOT NULL,ConvMult DECIMAL(6,3) NOT NULL,
    RespMult DECIMAL(6,3) NOT NULL,PaceSlope DECIMAL(6,3) NOT NULL,CancelRate DECIMAL(6,3) NOT NULL,CancelDiv INT NOT NULL,ExpDrift DECIMAL(6,3) NOT NULL,MktTrend DECIMAL(6,3) NOT NULL);
  INSERT INTO #Prof(PropertyKey,PropertyCode,LeasedOff,LeasedPeak,Drift,OpenMonth,RampMonths,RentIdx,RepairMult,UtilMult,LeaseRate,RenewRate,DelinqIdx,TurnLag,RenewSlope,LeadMult,ConvMult,RespMult,PaceSlope,CancelRate,CancelDiv,ExpDrift,MktTrend)
  SELECT p.PropertyKey,v.Code,v.LeasedOff,v.LeasedPeak,v.Drift,v.OpenMonth,v.RampMonths,v.RentIdx,v.RepairMult,v.UtilMult,v.LeaseRate,v.RenewRate,v.DelinqIdx,v.TurnLag,
         v.RenewSlope,v.LeadMult,v.ConvMult,v.RespMult,v.PaceSlope,v.CancelRate,v.CancelDiv,v.ExpDrift,v.MktTrend
  FROM(VALUES
   (N'E-001',0.950,0.985, 0.005,CONVERT(date,NULL), 0,1.12,0.90,1.00,94,0.62,0.6,-1, 0.050,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'E-002',0.920,0.960, 0.000,CONVERT(date,NULL), 0,0.98,1.10,1.00,90,0.52,1.1, 1, 0.020,1.0,1.0,1.0,0.000,0.12,6, 0.00,0.05),
   (N'E-003',0.940,0.970, 0.004,CONVERT(date,NULL), 0,1.02,1.00,1.00,92,0.58,0.9, 0, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'E-004',0.880,0.920, 0.000,CONVERT(date,'20250701'),18,1.15,1.00,1.00,78,0.40,1.0, 2, 0.020,0.8,0.9,1.0,0.100,0.02,0, 0.00,0.05),
   (N'C-001',0.950,0.980, 0.002,CONVERT(date,NULL), 0,1.00,0.90,1.00,93,0.60,0.7,-1, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'C-002',0.930,0.950,-0.015,CONVERT(date,NULL), 0,0.97,1.15,1.05,86,0.46,1.6, 3, 0.000,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'C-003',0.900,0.930,-0.005,CONVERT(date,NULL), 0,0.93,1.65,1.10,85,0.44,1.8, 7, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'C-004',0.900,0.940, 0.000,CONVERT(date,'20250101'),24,1.08,1.00,1.00,82,0.45,1.1, 1, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'S-001',0.950,0.975, 0.008,CONVERT(date,NULL), 0,1.10,0.95,0.95,94,0.60,0.6,-2, 0.020,1.4,0.6,1.0,0.000,0.02,0, 0.00,0.45),
   (N'S-002',0.880,0.920,-0.010,CONVERT(date,NULL), 0,0.90,1.20,1.00,82,0.38,2.0, 4,-0.070,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'S-003',0.920,0.950, 0.000,CONVERT(date,NULL), 0,1.00,1.00,1.00,89,0.50,1.0, 1, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'S-004',0.910,0.940, 0.000,CONVERT(date,NULL), 0,0.95,1.30,1.00,80,0.42,1.2, 3, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'W-001',0.940,0.970, 0.003,CONVERT(date,NULL), 0,0.99,1.00,1.00,92,0.55,0.8, 0, 0.020,1.0,1.0,1.0,0.030,0.02,0, 0.00,0.05),
   (N'W-002',0.960,0.985, 0.006,CONVERT(date,NULL), 0,1.04,0.90,1.00,95,0.64,0.5,-2, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.07,0.05),
   (N'W-003',0.880,0.920, 0.000,CONVERT(date,'20260101'),14,1.12,1.00,1.00,70,0.35,1.2, 2, 0.020,1.0,1.0,1.0,0.000,0.02,0, 0.00,0.05),
   (N'W-004',0.910,0.945,-0.002,CONVERT(date,NULL), 0,0.96,1.10,1.00,88,0.48,1.3, 3, 0.020,1.5,0.45,2.2,0.000,0.02,0, 0.00,0.05)
  )v(Code,LeasedOff,LeasedPeak,Drift,OpenMonth,RampMonths,RentIdx,RepairMult,UtilMult,LeaseRate,RenewRate,DelinqIdx,TurnLag,RenewSlope,LeadMult,ConvMult,RespMult,PaceSlope,CancelRate,CancelDiv,ExpDrift,MktTrend)
  JOIN dw.DimProperty p ON p.PropertyCode=v.Code;
  /* Cumulative ranges, so a generator can pick a property in proportion to size (CumStart/CumEnd), to size times repairs index (MStart/MEnd) or to size times inquiry share (LStart/LEnd). */
  CREATE TABLE #PropCum(PropertyKey BIGINT NOT NULL PRIMARY KEY,CumStart BIGINT NOT NULL,CumEnd BIGINT NOT NULL,MStart BIGINT NOT NULL,MEnd BIGINT NOT NULL,LStart BIGINT NOT NULL,LEnd BIGINT NOT NULL);
  INSERT INTO #PropCum(PropertyKey,CumStart,CumEnd,MStart,MEnd,LStart,LEnd)
  SELECT p.PropertyKey,SUM(CONVERT(bigint,p.TotalBedCapacity)) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING)-p.TotalBedCapacity,
         SUM(CONVERT(bigint,p.TotalBedCapacity)) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING),
         SUM(w.W) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING)-w.W,SUM(w.W) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING),
         SUM(w.LW) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING)-w.LW,SUM(w.LW) OVER(ORDER BY p.PropertyKey ROWS UNBOUNDED PRECEDING)
  FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey CROSS APPLY(SELECT CONVERT(bigint,ROUND(p.TotalBedCapacity*pr.RepairMult*10,0)) W,CONVERT(bigint,ROUND(p.TotalBedCapacity*pr.LeadMult*10,0)) LW)w;
  /* Weighted calendars: each day appears once to three or four times, so inquiries cluster in the leasing season (October to February) and move-outs in May to August. */
  CREATE TABLE #CalLead(Slot BIGINT NOT NULL PRIMARY KEY,DateKey BIGINT NOT NULL,DateValue DATE NOT NULL);
  INSERT INTO #CalLead(Slot,DateKey,DateValue)
  SELECT ROW_NUMBER() OVER(ORDER BY w.DateValue,v.i),w.DateKey,w.DateValue
  FROM(SELECT d.DateKey,d.DateValue,CASE WHEN d.MonthNumber IN(10,11,12,1,2) THEN 3 WHEN d.MonthNumber IN(3,4) THEN 2 ELSE 1 END W FROM dw.DimDate d WHERE d.DateValue BETWEEN '2024-01-01' AND '2026-12-01')w
  JOIN(VALUES(1),(2),(3))v(i) ON v.i<=w.W;
  CREATE TABLE #CalTurn(Slot BIGINT NOT NULL PRIMARY KEY,DateKey BIGINT NOT NULL,DateValue DATE NOT NULL);
  INSERT INTO #CalTurn(Slot,DateKey,DateValue)
  SELECT ROW_NUMBER() OVER(ORDER BY w.DateValue,v.i),w.DateKey,w.DateValue
  FROM(SELECT d.DateKey,d.DateValue,CASE WHEN d.MonthNumber IN(5,6,7,8) THEN 4 WHEN d.MonthNumber IN(12,1) THEN 2 ELSE 1 END W FROM dw.DimDate d WHERE d.DateValue BETWEEN '2025-01-01' AND '2026-11-24')w
  JOIN(VALUES(1),(2),(3),(4))v(i) ON v.i<=w.W;
  DECLARE @Cap BIGINT=(SELECT MAX(CumEnd) FROM #PropCum),@MTot BIGINT=(SELECT MAX(MEnd) FROM #PropCum),@LTot BIGINT=(SELECT MAX(LEnd) FROM #PropCum),@LeadSlots BIGINT=(SELECT MAX(Slot) FROM #CalLead),@TurnSlots BIGINT=(SELECT MAX(Slot) FROM #CalTurn);

  /* Money scale (docs/data-and-review-expansion-plan.md, R0). The per-bed rates below are relative weights; these two constants put the ledger, budget, forecast, receivables
     and cash on the same scale as the lease rents, near the control totals in the scenario catalogue (section 4.1). db/02-verify.sql checks the result. Untuned starting values. */
  DECLARE @RevScale FLOAT=10.17,@ExpScale FLOAT=7.3;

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
  /* Phase 9: the approved account-to-category mapping (effective-dated) and the financial period status. Capital improvements are mapped EXCLUDED: not NOI. */
  INSERT INTO dw.AccountMapping(AccountKey,NoiClassCode,ReportingCategoryCode,IsControllable,EffectiveStartDate,EffectiveEndDate,ApprovalStatusCode,ApprovedDate)
  SELECT a.AccountKey,CASE WHEN a.IsOperatingRevenue=1 THEN N'REVENUE' WHEN a.IsContraRevenue=1 THEN N'CONTRA_REVENUE' WHEN a.IsOperatingExpense=1 THEN N'OPERATING_EXPENSE' ELSE N'EXCLUDED' END,
         a.AccountCategoryCode,a.IsControllable,CAST('20240101' AS DATE),NULL,N'APPROVED',CAST('20231215' AS DATE)
  FROM dw.DimAccount a;
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-09-01')
  INSERT INTO dw.FinancialPeriodStatus(PeriodMonthStartDate,PeriodStatusCode,StatusChangedDate,Note)
  SELECT m.MonthStart,
         CASE WHEN m.MonthStart='2026-11-01' THEN N'PROVISIONAL' WHEN m.MonthStart='2025-03-01' THEN N'RESTATED' ELSE N'CLOSED' END,
         CASE WHEN m.MonthStart='2026-11-01' THEN CAST('20261201' AS DATE) ELSE DATEADD(DAY,14,EOMONTH(m.MonthStart)) END,
         CASE WHEN m.MonthStart='2025-03-01' THEN N'Synthetic restatement of an accrual after close.' ELSE NULL END
  FROM Months m OPTION(MAXRECURSION 100);
  INSERT INTO dw.DimVendor(VendorCode,VendorName,VendorCategoryCode)
  VALUES(N'VEN-001',N'Atlas Facilities Services',N'MAINTENANCE'),(N'VEN-002',N'BlueSky Mechanical',N'HVAC'),
        (N'VEN-003',N'Pioneer Utilities Group',N'UTILITIES'),(N'VEN-004',N'Campus Clean & Care',N'HOUSEKEEPING'),(N'VEN-005',N'Keystone General Contracting',N'CONSTRUCTION');
  INSERT INTO dw.DimProject(ProjectCode,ProjectName,PropertyKey,ProjectTypeCode,ProjectStatusCode,BaselineStartDate,BaselineEndDate,ApprovedBudget,CurrencyId)
  SELECT v.Code,v.Name,p.PropertyKey,v.TypeCode,v.StatusCode,v.StartDate,v.EndDate,v.Budget,c.CurrencyId FROM(VALUES
   (N'PRJ-C001',N'Juniper Hall P3 Capital Renewal',N'C-001',N'P3_CAPITAL',N'IN_PROGRESS',CONVERT(date,'20260101'),CONVERT(date,'20270831'),2500000),
   (N'PRJ-C004',N'Summit Commons Phase 2',N'C-004',N'DEVELOPMENT',N'AT_RISK',CONVERT(date,'20250101'),CONVERT(date,'20270930'),12500000),
   (N'PRJ-S004',N'Copperfield House Renovation',N'S-004',N'RENOVATION',N'IN_PROGRESS',CONVERT(date,'20260601'),CONVERT(date,'20271231'),4200000),
   (N'PRJ-W003',N'Southbank Landing Lease-up',N'W-003',N'STABILIZATION',N'IN_PROGRESS',CONVERT(date,'20260101'),CONVERT(date,'20280831'),18000000),
   (N'PRJ-E004',N'Foundry Lofts Stabilization',N'E-004',N'STABILIZATION',N'IN_PROGRESS',CONVERT(date,'20250701'),CONVERT(date,'20270831'),1600000),
   (N'PRJ-E002',N'Maple Row Unit Refresh',N'E-002',N'RENOVATION',N'COMPLETE',CONVERT(date,'20250101'),CONVERT(date,'20250930'),480000)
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
    INSERT INTO dw.DimUnit(PropertyKey,BuildingKey,FloorPlanKey,UnitCode,BedCapacity,UnitStatusCode,IsRentable,FloorNumber)
    VALUES(@PKey,@BKey,@FPKey,@PCode+N'-U'+RIGHT(N'0000'+CONVERT(nvarchar(4),@UnitNo),4),@UnitCap,N'ACTIVE',1,1+((@UnitNo-1)/@BCount)/12);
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

  /* 30,000 pseudonymous prospects and 70,000 lead events. No PII is stored. A prospect belongs to a property in proportion to its size, inquires mostly in the leasing season
     (October to February), and comes from a source mix that depends on the kind of property (campus, urban, or general). A lease-up property has none long before it opens. */
  ;WITH N AS(SELECT TOP(30000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b)
  INSERT INTO dw.FactProspect(ProspectCode,PropertyKey,LeadSourceKey,FirstInquiryDateKey,ProspectStatusCode,SyntheticCohortCode)
  SELECT N'PR-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),pc.PropertyKey,l.LeadSourceKey,cl.DateKey,
         CASE WHEN n.n%11=0 THEN N'LOST' WHEN n.n%7=0 THEN N'APPLICATION' WHEN n.n%5=0 THEN N'QUALIFIED' ELSE N'ACTIVE' END,
         N'AY'+CONVERT(nvarchar(4),2024+(n.n%3))
  FROM N n
  CROSS APPLY(SELECT (CONVERT(bigint,n.n)*7919)%@LTot Slot)sl
  JOIN #PropCum pc ON sl.Slot>=pc.LStart AND sl.Slot<pc.LEnd
  JOIN dw.DimProperty p ON p.PropertyKey=pc.PropertyKey JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
  JOIN #CalLead cl ON cl.Slot=((CONVERT(bigint,n.n)*104729)%@LeadSlots)+1
  CROSS APPLY(SELECT (CONVERT(bigint,n.n)*13)%100 R,
              CASE WHEN p.ArchetypeCode IN(N'P3',N'UNIVERSITY_COORDINATION') OR p.PropertyTypeCode IN(N'ON_CAMPUS',N'UNIVERSITY_ADJACENT') THEN 1
                   WHEN p.ArchetypeCode=N'URBAN' OR p.PropertyTypeCode IN(N'HIGH_RISE',N'URBAN_MID_RISE') THEN 2 ELSE 0 END Mix)m
  CROSS APPLY(SELECT CASE WHEN m.R<CASE m.Mix WHEN 1 THEN 15 ELSE 25 END THEN N'ORGANIC'
                          WHEN m.R<CASE m.Mix WHEN 1 THEN 25 WHEN 2 THEN 55 ELSE 50 END THEN N'PAID_SEARCH'
                          WHEN m.R<CASE m.Mix WHEN 1 THEN 70 WHEN 2 THEN 60 ELSE 65 END THEN N'UNIVERSITY'
                          WHEN m.R<CASE m.Mix WHEN 1 THEN 80 WHEN 2 THEN 72 ELSE 80 END THEN N'REFERRAL'
                          WHEN m.R<CASE m.Mix WHEN 1 THEN 92 WHEN 2 THEN 76 ELSE 90 END THEN N'WALK_IN' ELSE N'LISTING' END SrcCode)sc
  JOIN dw.DimLeadSource l ON l.LeadSourceCode=sc.SrcCode
  WHERE pr.OpenMonth IS NULL OR cl.DateValue>=DATEADD(MONTH,-4,pr.OpenMonth);

  ;WITH N AS(SELECT TOP(70000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b),
  P AS(SELECT ProspectKey,PropertyKey,FirstInquiryDateKey,ROW_NUMBER() OVER(ORDER BY ProspectKey) rn FROM dw.FactProspect),
  T AS(SELECT COUNT_BIG(*) c FROM dw.FactProspect)
  INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode,ResponseMinutes,CampaignCode)
  SELECT p.ProspectKey,p.PropertyKey,p.FirstInquiryDateKey,
    CASE WHEN n.n%4=0 THEN N'WEB_INQUIRY' WHEN n.n%4=1 THEN N'PHONE_INQUIRY' WHEN n.n%4=2 THEN N'FOLLOW_UP' ELSE N'TOUR_BOOKED' END,
    CONVERT(int,(20+(n.n%480))*(0.55+(p.PropertyKey%5)*0.22)*pr.RespMult),N'CAMP-'+RIGHT(N'00'+CONVERT(nvarchar(2),n.n%12+1),2)
  FROM N n CROSS JOIN T t JOIN P p ON p.rn=((n.n-1)%t.c)+1 JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey;

  /* First-class application header plus five staged events per application. Up to 15,000 applications, one for every second prospect; the share that reaches a lease depends on the
     lead source (referral and university leads convert best, paid leads least). */
  ;WITH P AS(SELECT TOP(15000) fp.ProspectKey,fp.PropertyKey,fp.FirstInquiryDateKey,ls.LeadSourceCode,ROW_NUMBER() OVER(ORDER BY fp.ProspectKey) rn
             FROM dw.FactProspect fp JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=fp.LeadSourceKey WHERE fp.ProspectKey%2=0 ORDER BY fp.ProspectKey),
  X AS(SELECT q.ProspectKey,q.PropertyKey,q.FirstInquiryDateKey,q.rn,CASE WHEN (q.rn*7)%100<CASE q.LeadSourceCode WHEN N'REFERRAL' THEN 34 WHEN N'UNIVERSITY' THEN 30 WHEN N'WALK_IN' THEN 26 WHEN N'ORGANIC' THEN 20 WHEN N'LISTING' THEN 15 ELSE 12 END*pr.ConvMult THEN 1 ELSE 0 END Converted FROM P q JOIN #Prof pr ON pr.PropertyKey=q.PropertyKey)
  INSERT INTO dw.FactApplication(ApplicationCode,ProspectKey,PropertyKey,CreatedDateKey,CurrentStageCode,ApplicationStatusCode,DecisionDateKey,IsSynthetic)
  SELECT N'APP-'+RIGHT(N'000000'+CONVERT(nvarchar(6),x.rn),6),x.ProspectKey,x.PropertyKey,x.FirstInquiryDateKey,
         CASE WHEN x.Converted=1 THEN N'EXECUTED' WHEN x.rn%7=0 THEN N'LEASE_OFFERED' ELSE N'APPLICATION_SUBMITTED' END,
         CASE WHEN x.Converted=1 THEN N'APPROVED' WHEN x.rn%11=0 THEN N'WITHDRAWN' ELSE N'IN_PROGRESS' END,
         CASE WHEN x.Converted=1 THEN dd.DateKey ELSE NULL END,1
  FROM X x JOIN dw.DimDate d ON d.DateKey=x.FirstInquiryDateKey
  LEFT JOIN dw.DimDate dd ON dd.DateValue=DATEADD(DAY,14,d.DateValue);

  /* An application has events only up to the stage it reached. The days between stages vary, and approval is slower where leads get a slow response (RespMult), so a bottleneck shows. */
  ;WITH S AS(SELECT LeaseStageKey,StageCode,StageSequence FROM dw.DimLeaseStage WHERE StageCode IN(N'APPLICATION_STARTED',N'APPLICATION_SUBMITTED',N'APPROVED',N'LEASE_OFFERED',N'EXECUTED'))
  INSERT INTO dw.FactApplicationStageEvent(ApplicationKey,ProspectKey,PropertyKey,LeaseStageKey,EventDateKey,EventAtUtc,OutcomeCode)
  SELECT a.ApplicationKey,a.ProspectKey,a.PropertyKey,s.LeaseStageKey,d.DateKey,DATEADD(HOUR,5+s.StageSequence,CAST(d.DateValue AS DATETIME2(3))),
         CASE WHEN s.StageCode=N'EXECUTED' THEN N'EXECUTED' ELSE NULL END
  FROM dw.FactApplication a JOIN dw.DimDate base ON base.DateKey=a.CreatedDateKey JOIN #Prof pr ON pr.PropertyKey=a.PropertyKey
  CROSS APPLY(SELECT 1+a.ApplicationKey%3 Submitted,CONVERT(int,CEILING((1+(a.ApplicationKey/3)%4)*pr.RespMult)) Approval,1+(a.ApplicationKey/12)%2 Offer,1+(a.ApplicationKey/24)%5 Signing,
                     CASE a.CurrentStageCode WHEN N'EXECUTED' THEN N'EXECUTED' WHEN N'LEASE_OFFERED' THEN N'LEASE_OFFERED' ELSE N'APPLICATION_SUBMITTED' END Reached)g
  JOIN S s ON s.StageSequence<=(SELECT r.StageSequence FROM S r WHERE r.StageCode=g.Reached)
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,CONVERT(int,CASE s.StageCode WHEN N'APPLICATION_STARTED' THEN 0 WHEN N'APPLICATION_SUBMITTED' THEN g.Submitted WHEN N'APPROVED' THEN g.Submitted+g.Approval
                        WHEN N'LEASE_OFFERED' THEN g.Submitted+g.Approval+g.Offer ELSE g.Submitted+g.Approval+g.Offer+g.Signing END),base.DateValue);
  /* An approved application's decision date is the day it was approved. */
  UPDATE a SET DecisionDateKey=e.EventDateKey
  FROM dw.FactApplication a JOIN dw.FactApplicationStageEvent e ON e.ApplicationKey=a.ApplicationKey JOIN dw.DimLeaseStage s ON s.LeaseStageKey=e.LeaseStageKey AND s.StageCode=N'APPROVED'
  WHERE a.ApplicationStatusCode=N'APPROVED';

  /* Lease inventory: fourth unit is whole-unit leased (one agreement, multiple bed equivalents);
     other units are bed-leased. Fall 2025-26 (history), 2026-27 and future Fall 2027-28. Each property fills at its own lease rate, a building can run ahead of or behind it,
     and rent follows the property's rent level, the floor plan (smaller plans cost more a bed), the building and the year. */
  CREATE TABLE #LeaseSeed(LeaseBusinessCode NVARCHAR(60),PropertyKey BIGINT,AcademicTermKey BIGINT,LeaseTypeKey BIGINT,
    BedKey BIGINT NULL,UnitKey BIGINT,BedCount SMALLINT,ExecutionDate DATE,StartDate DATE,EndDate DATE,Rent DECIMAL(19,4),
    Concession DECIMAL(19,4),LeaseStatusCode NVARCHAR(30));
  INSERT INTO #LeaseSeed
  SELECT N'L-'+p.PropertyCode+N'-'+t.AcademicTermCode+N'-U'+CONVERT(nvarchar(20),u.UnitKey),p.PropertyKey,t.AcademicTermKey,lt.LeaseTypeKey,
         NULL,u.UnitKey,u.BedCapacity,t.StartDate,t.StartDate,t.EndDate,
         CAST(ROUND(965*pr.RentIdx*f.YearFactor*f.PlanFactor*f.BldgFactor,2)*u.BedCapacity AS DECIMAL(19,4)),CAST(CASE WHEN u.UnitKey%f.ConcDiv=0 THEN 150*u.BedCapacity ELSE 0 END AS DECIMAL(19,4)),
         CASE WHEN u.UnitKey%(CASE WHEN pr.CancelDiv>0 THEN pr.CancelDiv ELSE 37 END)=0 THEN N'CANCELLED' ELSE N'EXECUTED' END
  FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey
  JOIN dw.DimLeaseType lt ON lt.LeaseTypeCode=N'UNIT'
  CROSS APPLY(SELECT CASE t.AcademicTermCode WHEN N'2025-26-FALL' THEN 0.96 WHEN N'2027-28-FALL' THEN 1.035 ELSE 1.0 END YearFactor,
                     CASE u.BedCapacity WHEN 1 THEN 1.30 WHEN 2 THEN 1.10 WHEN 3 THEN 1.0 ELSE 0.94 END PlanFactor,
                     CASE u.BuildingKey%3 WHEN 0 THEN 0.97 WHEN 1 THEN 1.03 ELSE 1.0 END BldgFactor,
                     CASE WHEN pr.DelinqIdx>=1.3 OR pr.OpenMonth IS NOT NULL THEN 3 ELSE 8 END ConcDiv,
                     CASE t.AcademicTermCode WHEN N'2026-27-FALL' THEN pr.LeaseRate
                       WHEN N'2025-26-FALL' THEN CASE WHEN pr.OpenMonth IS NULL THEN LEAST(97,CONVERT(int,ROUND(pr.LeaseRate*0.985*(1.0+pr.PaceSlope),0))) ELSE pr.LeaseRate-15 END
                       ELSE LEAST(98,CONVERT(int,ROUND(pr.LeaseRate*(1.0-pr.PaceSlope),0))) END+CASE u.BuildingKey%3 WHEN 0 THEN -6 WHEN 1 THEN 3 ELSE 0 END Fill)f
  WHERE t.AcademicTermCode IN(N'2025-26-FALL',N'2026-27-FALL',N'2027-28-FALL') AND u.UnitKey%4=0 AND u.UnitKey%100<f.Fill
    AND (pr.OpenMonth IS NULL OR t.StartDate>=DATEADD(MONTH,-3,pr.OpenMonth));
  INSERT INTO #LeaseSeed
  SELECT N'L-'+p.PropertyCode+N'-'+t.AcademicTermCode+N'-B'+CONVERT(nvarchar(20),b.BedKey),p.PropertyKey,t.AcademicTermKey,lt.LeaseTypeKey,
         b.BedKey,b.UnitKey,1,t.StartDate,t.StartDate,t.EndDate,
         CAST(ROUND(965*pr.RentIdx*f.YearFactor*f.PlanFactor*f.BldgFactor,2) AS DECIMAL(19,4)),CAST(CASE WHEN b.BedKey%f.ConcDiv=0 THEN 175 ELSE 0 END AS DECIMAL(19,4)),
         CASE WHEN b.BedKey%(CASE WHEN pr.CancelDiv>0 THEN pr.CancelDiv ELSE 41 END)=0 THEN N'CANCELLED' ELSE N'EXECUTED' END
  FROM dw.DimBed b JOIN dw.DimUnit u ON u.UnitKey=b.UnitKey JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey
  JOIN dw.DimLeaseType lt ON lt.LeaseTypeCode=N'BED'
  CROSS APPLY(SELECT CASE t.AcademicTermCode WHEN N'2025-26-FALL' THEN 0.96 WHEN N'2027-28-FALL' THEN 1.035 ELSE 1.0 END YearFactor,
                     CASE u.BedCapacity WHEN 1 THEN 1.30 WHEN 2 THEN 1.10 WHEN 3 THEN 1.0 ELSE 0.94 END PlanFactor,
                     CASE u.BuildingKey%3 WHEN 0 THEN 0.97 WHEN 1 THEN 1.03 ELSE 1.0 END BldgFactor,
                     CASE WHEN pr.DelinqIdx>=1.3 OR pr.OpenMonth IS NOT NULL THEN 6 ELSE 23 END ConcDiv,
                     CASE t.AcademicTermCode WHEN N'2026-27-FALL' THEN pr.LeaseRate
                       WHEN N'2025-26-FALL' THEN CASE WHEN pr.OpenMonth IS NULL THEN LEAST(97,CONVERT(int,ROUND(pr.LeaseRate*0.985*(1.0+pr.PaceSlope),0))) ELSE pr.LeaseRate-15 END
                       ELSE LEAST(98,CONVERT(int,ROUND(pr.LeaseRate*(1.0-pr.PaceSlope),0))) END+CASE u.BuildingKey%3 WHEN 0 THEN -6 WHEN 1 THEN 3 ELSE 0 END Fill)f
  WHERE t.AcademicTermCode IN(N'2025-26-FALL',N'2026-27-FALL',N'2027-28-FALL') AND b.UnitKey%4<>0 AND b.BedKey%100<f.Fill
    AND (pr.OpenMonth IS NULL OR t.StartDate>=DATEADD(MONTH,-3,pr.OpenMonth));
  /* The signing curve: the share of a term's leases signed by so many days before it starts. A lease takes a fixed-seed point on the curve, so leases build up through the cycle as the
     pace snapshots show, and those signed after the demonstration date are there for the time machine. Every read of leases is limited to the as-of date. */
  CREATE TABLE #Curve(LoShare DECIMAL(6,4) NOT NULL PRIMARY KEY,HiShare DECIMAL(6,4) NOT NULL,FromDays INT NOT NULL,ToDays INT NOT NULL);
  INSERT INTO #Curve(LoShare,HiShare,FromDays,ToDays) VALUES(0.00,0.05,455,365),(0.05,0.12,365,270),(0.12,0.28,270,180),(0.28,0.45,180,120),(0.45,0.58,120,90),
   (0.58,0.72,90,60),(0.72,0.86,60,30),(0.86,0.93,30,14),(0.93,0.96,14,0);
  UPDATE s SET ExecutionDate=DATEADD(DAY,-CONVERT(int,ROUND(c.FromDays-(x.Share-c.LoShare)/(c.HiShare-c.LoShare)*(c.FromDays-c.ToDays),0)),s.StartDate)
  FROM #LeaseSeed s CROSS APPLY(SELECT CONVERT(decimal(9,4),((CONVERT(bigint,COALESCE(s.BedKey,s.UnitKey))*7919)%960)/1000.0) Share)x
  JOIN #Curve c ON x.Share>=c.LoShare AND x.Share<c.HiShare;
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
  SELECT l.LeaseKey,l.ExecutedDateKey,N'LEASE_EXECUTED',DATEADD(HOUR,12,CAST(d.DateValue AS DATETIME2(3))),NULL
  FROM dw.FactLeaseAgreement l JOIN dw.DimDate d ON d.DateKey=l.ExecutedDateKey;
  INSERT INTO dw.FactLeaseEvent(LeaseKey,EventDateKey,EventTypeCode,EventAtUtc,EventReasonCode)
  SELECT l.LeaseKey,d2.DateKey,N'LEASE_CANCELLED',DATEADD(HOUR,12,CAST(d2.DateValue AS DATETIME2(3))),N'SYNTHETIC_COHORT_CANCELLATION'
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
  /* Link each non-cancelled lease to the nearest earlier prospect of the same property (first inquiry within 60 days before execution), so lead-to-lease (LEA-020) has data. */
  UPDATE l SET ProspectKey=m.ProspectKey
  FROM dw.FactLeaseAgreement l JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey
  CROSS APPLY(SELECT TOP(1) pr.ProspectKey FROM dw.FactProspect pr JOIN dw.DimDate fd ON fd.DateKey=pr.FirstInquiryDateKey
              WHERE pr.PropertyKey=l.PropertyKey AND fd.DateValue BETWEEN DATEADD(DAY,-60,ex.DateValue) AND ex.DateValue ORDER BY fd.DateValue DESC,pr.ProspectKey) m
  WHERE l.ProspectKey IS NULL AND l.LeaseStatusCode<>N'CANCELLED';
  DROP TABLE #LeaseSeed;

  /* Weekly pace, every seven days from 455 days before each Fall term starts, so the same day exists in every year. From Fall 2025 the counts come from the leases themselves
     (a cancelled lease leaves the net figure 20 days after it was signed, as its event says). Fall 2023 and 2024 have no lease records and follow the signing curve at the property's rate,
     a little lower each earlier year. Lead and application counts follow the curve in every year: the prospect records are a sample, not the whole funnel. A lease-up property has
     curves only from the Fall it leases for. Snapshots after the demonstration date are not read until their date. */
  CREATE TABLE #Signed(PropertyKey BIGINT NOT NULL,AcademicTermKey BIGINT NOT NULL,SignedDays INT NOT NULL,Beds INT NOT NULL,Cancelled BIT NOT NULL);
  INSERT INTO #Signed(PropertyKey,AcademicTermKey,SignedDays,Beds,Cancelled)
  SELECT l.PropertyKey,l.AcademicTermKey,DATEDIFF(DAY,ex.DateValue,t.StartDate),l.AllocatedBedCount,CASE WHEN l.LeaseStatusCode=N'CANCELLED' THEN 1 ELSE 0 END
  FROM dw.FactLeaseAgreement l JOIN dw.DimDate ex ON ex.DateKey=l.ExecutedDateKey JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey;
  CREATE CLUSTERED INDEX IX_Signed ON #Signed(PropertyKey,AcademicTermKey,SignedDays);

  ;WITH W AS(SELECT TOP(66) CONVERT(int,ROW_NUMBER() OVER(ORDER BY(SELECT NULL))-1)*7 DaysBeforeTermStart FROM sys.all_objects),
  P AS(SELECT p.PropertyKey,p.TargetRentableBeds,t.AcademicTermKey,t.StartDate,pr.LeaseRate/92.0 PaceIdx,pr.CancelRate,CONVERT(int,LEFT(t.AcademicTermCode,4)) FallYear,
       CASE LEFT(t.AcademicTermCode,4) WHEN N'2023' THEN 0.93 ELSE 0.96 END*(1.0+pr.PaceSlope*(2026-CONVERT(int,LEFT(t.AcademicTermCode,4)))) YearEff
       FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
       JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey WHERE t.TermTypeCode=N'FALL' AND (pr.OpenMonth IS NULL OR t.StartDate>=DATEADD(MONTH,-3,pr.OpenMonth))),
  X AS(SELECT p.*,w.DaysBeforeTermStart,COALESCE(r.PaceRate,0.96) PaceRate,DATEADD(DAY,-w.DaysBeforeTermStart,p.StartDate) SnapshotDate
       FROM P p CROSS JOIN W w
       OUTER APPLY(SELECT c.LoShare+(c.FromDays-w.DaysBeforeTermStart)*1.0/(c.FromDays-c.ToDays)*(c.HiShare-c.LoShare) PaceRate FROM #Curve c
                   WHERE w.DaysBeforeTermStart<=c.FromDays AND w.DaysBeforeTermStart>c.ToDays)r)
  INSERT INTO dw.FactLeasingPaceSnapshot(PropertyKey,AcademicTermKey,SnapshotDateKey,DaysBeforeTermStart,TargetBeds,GrossLeasedBeds,CancelledBeds,NetLeasedBeds,LeadCount,ApplicationCount,ExecutedLeaseCount)
  SELECT x.PropertyKey,x.AcademicTermKey,d.DateKey,x.DaysBeforeTermStart,CONVERT(int,ROUND(x.TargetRentableBeds*0.95,0)),
    CASE WHEN x.FallYear>=2025 THEN s.Gross ELSE m.Net+m.Cancelled END,
    CASE WHEN x.FallYear>=2025 THEN s.Cancelled ELSE m.Cancelled END,
    CASE WHEN x.FallYear>=2025 THEN s.Gross-s.Cancelled ELSE m.Net END,
    CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*2.15,0)),CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*1.25,0)),
    CASE WHEN x.FallYear>=2025 THEN s.Leases ELSE CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*0.90,0)) END
  FROM X x JOIN dw.DimDate d ON d.DateValue=x.SnapshotDate
  CROSS APPLY(SELECT CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*x.PaceIdx*x.YearEff,0)) Net,CONVERT(int,ROUND(x.TargetRentableBeds*x.PaceRate*x.CancelRate,0)) Cancelled)m
  CROSS APPLY(SELECT COALESCE(SUM(q.Beds),0) Gross,COALESCE(SUM(q.Beds*q.Gone),0) Cancelled,COALESCE(SUM(1-q.Gone),0) Leases
              FROM(SELECT g.Beds,CASE WHEN g.Cancelled=1 AND g.SignedDays-20>=x.DaysBeforeTermStart THEN 1 ELSE 0 END Gone
                   FROM #Signed g WHERE g.PropertyKey=x.PropertyKey AND g.AcademicTermKey=x.AcademicTermKey AND g.SignedDays>=x.DaysBeforeTermStart)q)s;
  DROP TABLE #Signed; DROP TABLE #Curve;

  /* Monthly operating snapshots per property, 2024-01 through 2027-09, the months after the demonstration date being there for the time machine (a lease-up property starts in its opening month and ramps up). The inventory bridge reconciles on every row:
     RentableBeds + OfflineBeds = TotalBedCapacity, and AvailableBeds = RentableBeds - LeasedBeds (no held or reserved beds are modelled; see docs/kpi-fixtures.md). Each property's
     leased share comes from its profile: an off-season level, a summer peak, a yearly drift and a small fixed-seed wobble. Copperfield House takes beds offline for its renovation. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-09-01')
  INSERT INTO dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey,AcademicTermKey,TotalBedCapacity,RentableBeds,OfflineBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,ReadyVacantBeds)
  SELECT p.PropertyKey,d.DateKey,NULL,p.TotalBedCapacity,rb.RentableBeds,ob.OfflineBeds,
         CONVERT(int,ROUND(lb.LeasedBeds*(CASE WHEN MONTH(m.MonthStart) IN(8,9,10) THEN 0.995 WHEN MONTH(m.MonthStart) IN(6,7) THEN 0.93 ELSE 0.975 END),0)),
         lb.LeasedBeds,rb.RentableBeds-lb.LeasedBeds,CONVERT(int,ROUND((rb.RentableBeds-lb.LeasedBeds)*0.78,0))
  FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS APPLY(SELECT (YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0 Yrs)y
  CROSS APPLY(SELECT CASE WHEN pr.OpenMonth IS NULL THEN 1.0 ELSE 0.25+0.75*CASE WHEN DATEDIFF(MONTH,pr.OpenMonth,m.MonthStart)>=pr.RampMonths THEN 1.0 ELSE DATEDIFF(MONTH,pr.OpenMonth,m.MonthStart)*1.0/pr.RampMonths END END Ramp)rp
  CROSS APPLY(SELECT CONVERT(int,ROUND(p.TotalBedCapacity*CASE WHEN p.PropertyCode=N'S-004' AND m.MonthStart BETWEEN '2026-03-01' AND '2026-10-01' THEN 0.14
                WHEN p.PropertyCode=N'S-004' AND m.MonthStart>'2026-10-01' THEN 0.04 WHEN p.PropertyCode=N'C-003' THEN 0.03 WHEN p.PropertyKey%9=0 THEN 0.025 ELSE 0.006 END,0)) OfflineBeds)ob
  CROSS APPLY(SELECT p.TargetRentableBeds-ob.OfflineBeds RentableBeds)rb
  CROSS APPLY(SELECT CONVERT(int,ROUND(rb.RentableBeds*CONVERT(float,CASE WHEN LEAST(0.995e0,(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN pr.LeasedPeak ELSE pr.LeasedOff END+pr.Drift*y.Yrs
                +((ABS(CHECKSUM(pr.PropertyCode,CONVERT(char(8),m.MonthStart,112)))%21)-10)*0.0012)*rp.Ramp)<0.05 THEN 0.05
                ELSE LEAST(0.995e0,(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN pr.LeasedPeak ELSE pr.LeasedOff END+pr.Drift*y.Yrs
                +((ABS(CHECKSUM(pr.PropertyCode,CONVERT(char(8),m.MonthStart,112)))%21)-10)*0.0012)*rp.Ramp) END),0)) LeasedBeds)lb
  WHERE pr.OpenMonth IS NULL OR m.MonthStart>=pr.OpenMonth
  OPTION(MAXRECURSION 100);

  /* Renewal cohorts for the Fall terms of 2024, 2025 and 2026, each property at its own renewal rate and yearly trend (a lease-up property has fewer eligible beds, and no earlier cohorts
     until it has been open a year). Offers, accepted, declined and pending reconcile: accepted + declined + pending = offers sent. */
  INSERT INTO dw.FactRenewalEvent(PropertyKey,AcademicTermKey,EventDateKey,RenewalCohortCode,EligibleBeds,OffersSentBeds,AcceptedBeds,ExecutedRenewalBeds,DeclinedBeds,PendingBeds)
  SELECT p.PropertyKey,t.AcademicTermKey,d.DateKey,c.Cohort,e.Elig,o.Offers,a.Acc,CONVERT(int,a.Acc*0.94),CONVERT(int,(o.Offers-a.Acc)*0.6),o.Offers-a.Acc-CONVERT(int,(o.Offers-a.Acc)*0.6)
  FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
  CROSS JOIN(VALUES(N'RENEWAL-2026-FALL',N'2026-27-FALL','2026-06-01',0),(N'RENEWAL-2025-FALL',N'2025-26-FALL','2025-06-01',1),(N'RENEWAL-2024-FALL',N'2024-25-FALL','2024-06-01',2))c(Cohort,TermCode,EventDate,YearsBack)
  JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicTermCode=c.TermCode
  JOIN dw.DimDate d ON d.DateValue=CONVERT(date,c.EventDate)
  CROSS APPLY(SELECT CONVERT(int,p.TargetRentableBeds*CASE WHEN pr.OpenMonth IS NULL THEN 0.55 ELSE 0.33 END) Elig)e
  CROSS APPLY(SELECT CONVERT(int,e.Elig*0.94) Offers)o
  CROSS APPLY(SELECT CONVERT(int,e.Elig*(pr.RenewRate-c.YearsBack*pr.RenewSlope)) Acc)a
  WHERE c.TermCode=N'2026-27-FALL' OR pr.OpenMonth IS NULL OR DATEADD(MONTH,12,pr.OpenMonth)<=t.StartDate;

  /* Monthly actual transaction facts, 2024-01 through 2027-09 (months after the demonstration date are for the time machine and are read only once complete at the as-of date; a lease-up property has none before it opens). Amount is positive magnitude; account classification drives
     revenue/expense sign in semantic layer. Revenue follows each property's occupancy (the same formula as the operating snapshots), rent level and 3.5% a year growth;
     expenses grow 3% a year, repairs and utilities follow the property's index (utilities also the season), a property can have extra yearly growth in utilities, repairs and contracts (Union Yard) or a recent utility spike (Lakeside Exchange, from June 2026), and part of the cost base is fixed while a lease-up ramps. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-09-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,p.PropertyCode,p.PropertyName,le.LegalEntityKey,pr.RentIdx,pr.RepairMult,pr.UtilMult,pr.LeasedOff,pr.LeasedPeak,pr.Drift,pr.OpenMonth,pr.RampMonths,pr.ExpDrift FROM dw.DimProperty p
       JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey), A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactFinancialTransaction(TransactionCode,PropertyKey,LegalEntityKey,AccountKey,PostingDateKey,AccountingDateKey,CurrencyId,Amount,Description,SourceSystemId,SourceRecordCode)
  SELECT N'TX-'+p.PropertyCode+N'-'+a.AccountCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart)),
         p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,d.DateKey,cur.CurrencyId,
         CAST(CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 84.0 ELSE 4.2 END*p.RentIdx*g.Growth*g.Occ/0.945
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*CASE WHEN MONTH(m.MonthStart) IN(7,8) THEN 3.0 ELSE 1.4 END*(1.0+(1.0-g.Occ)*6.0)*g.Ramp
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.5 WHEN N'5000' THEN 22.0 WHEN N'5100' THEN 11.0
               WHEN N'5200' THEN 6.0 WHEN N'5300' THEN 5.5 WHEN N'5400' THEN 4.2 WHEN N'5500' THEN 6.5 WHEN N'5600' THEN 2.2
               WHEN N'5700' THEN 1.1 WHEN N'5800' THEN 3.0 WHEN N'5900' THEN 1.6 WHEN N'6000' THEN 1.8 ELSE 0 END
               *g.CostGrowth*(0.6+0.4*g.Ramp)*CASE a.AccountCode WHEN N'5200' THEN p.RepairMult*(1.0+p.ExpDrift*y.Yrs) WHEN N'5300' THEN 1.0+p.ExpDrift*y.Yrs
                 WHEN N'5100' THEN p.UtilMult*g.UtilSeason*(1.0+p.ExpDrift*y.Yrs)*CASE WHEN p.PropertyCode=N'S-003' AND m.MonthStart>='2026-06-01' THEN 1.55 ELSE 1.0 END ELSE 1.0 END END
              *(1.0+((ABS(CHECKSUM(p.PropertyCode,a.AccountCode))%9)-4)*0.004)
              *CASE WHEN a.IsOperatingRevenue=1 OR a.IsContraRevenue=1 THEN @RevScale ELSE @ExpScale END AS DECIMAL(19,4)),
         N'Synthetic monthly '+a.AccountName+N' - '+p.PropertyName,src.SourceSystemId,
         N'SYNGL-'+p.PropertyCode+N'-'+a.AccountCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS APPLY(SELECT (YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0 Yrs)y
  CROSS APPLY(SELECT CASE WHEN p.OpenMonth IS NULL THEN 1.0 ELSE 0.25+0.75*CASE WHEN DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)>=p.RampMonths THEN 1.0 ELSE DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)*1.0/p.RampMonths END END Ramp)rp
  CROSS APPLY(SELECT 1.0+0.035*y.Yrs Growth,1.0+0.03*y.Yrs CostGrowth,rp.Ramp Ramp,
                     1.0+0.22*CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN 1.0 WHEN MONTH(m.MonthStart) IN(12,1,2) THEN 0.6 ELSE 0.0 END UtilSeason,
                     CONVERT(float,CASE WHEN LEAST(0.995e0,(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN p.LeasedPeak ELSE p.LeasedOff END+p.Drift*y.Yrs
                       +((ABS(CHECKSUM(p.PropertyCode,CONVERT(char(8),m.MonthStart,112)))%21)-10)*0.0012)*rp.Ramp)<0.05 THEN 0.05
                       ELSE LEAST(0.995e0,(CASE WHEN MONTH(m.MonthStart) IN(6,7,8) THEN p.LeasedPeak ELSE p.LeasedOff END+p.Drift*y.Yrs
                       +((ABS(CHECKSUM(p.PropertyCode,CONVERT(char(8),m.MonthStart,112)))%21)-10)*0.0012)*rp.Ramp) END) Occ)g
  CROSS JOIN ref.Currency cur CROSS JOIN ref.SourceSystem src WHERE cur.CurrencyCode='USD' AND src.SourceCode=N'SYN-GL' AND (p.OpenMonth IS NULL OR m.MonthStart>=p.OpenMonth) OPTION(MAXRECURSION 100);

  /* Budgets: FY2026 and FY2027 monthly lines. Revenue plans in a 94.5% occupancy, 3.5% a year rent growth and part of each property's rent premium; expenses plan at the standard
     rates with 3% a year growth, so a property with a rent premium runs ahead, one with weak occupancy or heavy repairs runs behind. A lease-up property plans a fast ramp. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2026,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-12-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,le.LegalEntityKey,pr.RentIdx,pr.OpenMonth,pr.RampMonths FROM dw.DimProperty p
       JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey),A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactBudgetLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,CurrencyId,BudgetAmount)
  SELECT p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,pv.PlanVersionKey,cur.CurrencyId,
         CAST(CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 85.5 ELSE 4.4 END*(1.0+(p.RentIdx-1.0)*0.6)*g.Growth*g.Ramp
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*1.6*g.Ramp
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.4 WHEN N'5000' THEN 21.5 WHEN N'5100' THEN 10.0
               WHEN N'5200' THEN 5.4 WHEN N'5300' THEN 5.2 WHEN N'5400' THEN 4.1 WHEN N'5500' THEN 6.3 WHEN N'5600' THEN 2.0
               WHEN N'5700' THEN 1.0 WHEN N'5800' THEN 2.9 WHEN N'5900' THEN 1.5 WHEN N'6000' THEN 1.7 ELSE 0 END*g.CostGrowth*(0.6+0.4*g.Ramp) END
              *CASE WHEN a.IsOperatingRevenue=1 OR a.IsContraRevenue=1 THEN @RevScale ELSE @ExpScale END AS DECIMAL(19,4))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS APPLY(SELECT 1.0+0.035*((YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0) Growth,1.0+0.03*((YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0) CostGrowth,
                     CASE WHEN p.OpenMonth IS NULL THEN 1.0 ELSE 0.70+0.30*CASE WHEN DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)>=p.RampMonths THEN 1.0 ELSE DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)*1.0/p.RampMonths END END Ramp)g
  JOIN dw.DimPlanVersion pv ON pv.PlanVersionCode=CASE WHEN YEAR(m.MonthStart)=2026 THEN N'FY2026-BUDGET-V1' ELSE N'FY2027-BUDGET-V1' END
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' OPTION(MAXRECURSION 100);

  /* Forecasts: 2026-12 to 2027-12, Base/Downside/Upside versions. */
  /* Receivable aging and cash application are not recognized revenue. */
  /* Receivable ageing: month-start snapshots (the latest on or before a date applies) from 2025-12 to 2026-07, before the resident ledger begins; the past-due buckets scale with each
     property's delinquency index and bulge in the new year. From 2026-08 the snapshots are totalled from the resident charges by seed 03, so the two agree. */
  ;WITH P AS(SELECT p.PropertyKey,p.TotalBedCapacity,pr.DelinqIdx,ROW_NUMBER() OVER(ORDER BY p.PropertyKey) rn FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey),
  B AS(SELECT v.BucketCode,v.Multiplier,v.Delinq FROM(VALUES(N'CURRENT',1.00,0),(N'1_30',0.34,1),(N'31_60',0.17,1),(N'61_90',0.08,1),(N'90_PLUS',0.04,1))v(BucketCode,Multiplier,Delinq)),
  Mo AS(SELECT DATEFROMPARTS(2025,12,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Mo WHERE MonthStart<'2026-07-01')
  INSERT INTO dw.FactReceivableSnapshot(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode,OpenBalance,PastDueBalance,CurrencyId,IsSynthetic)
  SELECT p.PropertyKey,le.LegalEntityKey,d.DateKey,b.BucketCode,CAST(x.Amount AS DECIMAL(19,4)),CAST(CASE WHEN b.BucketCode=N'CURRENT' THEN 0 ELSE x.Amount END AS DECIMAL(19,4)),cur.CurrencyId,1
  FROM P p CROSS JOIN B b CROSS JOIN Mo m JOIN dw.DimDate d ON d.DateValue=m.MonthStart CROSS JOIN ref.Currency cur
  JOIN dw.BridgePropertyOwnership le ON le.PropertyKey=p.PropertyKey AND le.EffectiveEndDate IS NULL
  CROSS APPLY(SELECT p.TotalBedCapacity*16.0*@RevScale*b.Multiplier*CASE WHEN b.Delinq=1 THEN p.DelinqIdx*CASE WHEN MONTH(m.MonthStart) IN(9,10,11) THEN 1.3 WHEN MONTH(m.MonthStart) IN(1,2) THEN 1.15 ELSE 1.0 END ELSE 1.0 END Amount)x
  WHERE cur.CurrencyCode=N'USD' OPTION(MAXRECURSION 100);

  /* Cash applications, derived from the ledger for 2025-01 to 2027-09: net received in a month is that month's rent and other revenue less concessions, less a shortfall that grows with the
     property's delinquency index. It arrives as ten receipts, mostly early in the month, and one reversal of 2% (the receipts are 2% higher to match). */
  ;WITH R AS(SELECT t.PropertyKey,t.LegalEntityKey,d.MonthStartDate,SUM(CASE WHEN a.IsContraRevenue=1 THEN -t.Amount ELSE t.Amount END) NetRevenue
             FROM dw.FactFinancialTransaction t JOIN dw.DimAccount a ON a.AccountKey=t.AccountKey AND (a.IsOperatingRevenue=1 OR a.IsContraRevenue=1)
             JOIN dw.DimDate d ON d.DateKey=t.AccountingDateKey WHERE d.MonthStartDate>='2025-01-01'
             GROUP BY t.PropertyKey,t.LegalEntityKey,d.MonthStartDate),
  V AS(SELECT v.Seq,v.DayNo,v.Share,v.TypeCode FROM(VALUES(1,1,0.22,N'RENT_RECEIPT'),(2,2,0.18,N'RENT_RECEIPT'),(3,3,0.14,N'RENT_RECEIPT'),(4,5,0.10,N'RENT_RECEIPT'),(5,8,0.09,N'RENT_RECEIPT'),
        (6,10,0.08,N'RENT_RECEIPT'),(7,12,0.07,N'RENT_RECEIPT'),(8,15,0.05,N'RENT_RECEIPT'),(9,20,0.04,N'RENT_RECEIPT'),(10,25,0.03,N'RENT_RECEIPT'),(11,18,0.02,N'REVERSAL'))v(Seq,DayNo,Share,TypeCode))
  INSERT INTO dw.FactCashApplication(PropertyKey,LegalEntityKey,ApplicationDateKey,CashReferenceCode,AppliedAmount,CurrencyId,ApplicationTypeCode,IsSynthetic)
  SELECT r.PropertyKey,r.LegalEntityKey,d.DateKey,N'CASH-'+p.PropertyCode+N'-'+CONVERT(nvarchar(6),YEAR(r.MonthStartDate)*100+MONTH(r.MonthStartDate))+N'-'+RIGHT(N'0'+CONVERT(nvarchar(2),v.Seq),2),
         CAST(r.NetRevenue*v.Share*CASE v.TypeCode WHEN N'REVERSAL' THEN 1.0 ELSE 1.0-0.012*pr.DelinqIdx+0.02 END AS DECIMAL(19,4)),p.CurrencyId,v.TypeCode,1
  FROM R r JOIN dw.DimProperty p ON p.PropertyKey=r.PropertyKey JOIN #Prof pr ON pr.PropertyKey=r.PropertyKey CROSS JOIN V v
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,v.DayNo-1,r.MonthStartDate);

  ;WITH Months AS(SELECT DATEFROMPARTS(2026,12,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2027-12-01'),
  P AS(SELECT p.PropertyKey,p.TotalBedCapacity,le.LegalEntityKey,pr.RentIdx,pr.OpenMonth,pr.RampMonths FROM dw.DimProperty p
       JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey
       JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
       JOIN dw.DimLegalEntity le ON le.LegalEntityKey=bo.LegalEntityKey),A AS(SELECT * FROM dw.DimAccount WHERE AccountCode<>N'7000')
  INSERT INTO dw.FactForecastLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,ScenarioKey,CurrencyId,ForecastAmount)
  SELECT p.PropertyKey,p.LegalEntityKey,a.AccountKey,d.DateKey,pv.PlanVersionKey,s.ScenarioKey,cur.CurrencyId,
         CAST((CASE WHEN a.IsOperatingRevenue=1 THEN p.TotalBedCapacity*CASE a.AccountCode WHEN N'4000' THEN 84.5 ELSE 4.3 END*(1.0+(p.RentIdx-1.0)*0.8)*g.Growth*g.Ramp
              WHEN a.IsContraRevenue=1 THEN p.TotalBedCapacity*1.8*g.Ramp
              ELSE p.TotalBedCapacity*CASE a.AccountCode WHEN N'4100' THEN 1.5 WHEN N'5000' THEN 22.0 WHEN N'5100' THEN 10.7 WHEN N'5200' THEN 5.8
               WHEN N'5300' THEN 5.3 WHEN N'5400' THEN 4.2 WHEN N'5500' THEN 6.4 WHEN N'5600' THEN 2.1 WHEN N'5700' THEN 1.0
               WHEN N'5800' THEN 3.0 WHEN N'5900' THEN 1.6 WHEN N'6000' THEN 1.8 ELSE 0 END*g.CostGrowth*(0.6+0.4*g.Ramp) END)
             *CASE WHEN a.IsOperatingRevenue=1 THEN CASE s.ScenarioCode WHEN N'DOWNSIDE' THEN 0.96 WHEN N'UPSIDE' THEN 1.02 ELSE 1.0 END
                   ELSE CASE s.ScenarioCode WHEN N'DOWNSIDE' THEN 1.04 WHEN N'UPSIDE' THEN 0.98 ELSE 1.0 END END
             *CASE WHEN a.IsOperatingRevenue=1 OR a.IsContraRevenue=1 THEN @RevScale ELSE @ExpScale END AS DECIMAL(19,4))
  FROM P p CROSS JOIN A a CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS APPLY(SELECT 1.0+0.035*((YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0) Growth,1.0+0.03*((YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0) CostGrowth,
                     CASE WHEN p.OpenMonth IS NULL THEN 1.0 ELSE 0.8+0.2*CASE WHEN DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)>=p.RampMonths THEN 1.0 ELSE DATEDIFF(MONTH,p.OpenMonth,m.MonthStart)*1.0/p.RampMonths END END Ramp)g
  JOIN dw.DimPlanVersion pv ON pv.PlanVersionCode=N'FY2027-FORECAST-V1' CROSS JOIN dw.DimScenario s CROSS JOIN ref.Currency cur
  WHERE cur.CurrencyCode='USD' OPTION(MAXRECURSION 100);

  /* Phase 9: the current FY2026 forecast (v2, base case, no scenario row), January to December 2026, derived from the approved FY2026 budget so it is a different
     number from both the budget and the actuals. */
  INSERT INTO dw.FactForecastLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,ScenarioKey,CurrencyId,ForecastAmount)
  SELECT b.PropertyKey,b.LegalEntityKey,b.AccountKey,b.PeriodDateKey,fv.PlanVersionKey,NULL,b.CurrencyId,
         CAST(b.BudgetAmount*CASE WHEN a.IsOperatingRevenue=1 THEN 0.99 WHEN a.IsContraRevenue=1 THEN 1.15 ELSE 1.02 END AS DECIMAL(19,4))
  FROM dw.FactBudgetLine b JOIN dw.DimPlanVersion bv ON bv.PlanVersionKey=b.PlanVersionKey AND bv.PlanVersionCode=N'FY2026-BUDGET-V1'
  JOIN dw.DimAccount a ON a.AccountKey=b.AccountKey JOIN dw.DimPlanVersion fv ON fv.PlanVersionCode=N'FY2026-FORECAST-V2';

  /* 9,000 work orders and their lifecycle events. Properties receive work in proportion to size and a repairs index (Riverbend is maintenance-intensive); HVAC peaks in summer
     and winter; a vendor is chosen by trade, and vendors differ in price overrun and speed. Recent orders are mostly open, older ones are completed, with a few stale ones. */
  ;WITH N AS(SELECT TOP(9000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b)
  INSERT INTO dw.FactWorkOrder(WorkOrderCode,PropertyKey,UnitKey,BedKey,VendorKey,OpenedDateKey,CompletedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,ActualCost,Summary)
  SELECT N'WO-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),pc.PropertyKey,u.UnitKey,NULL,v.VendorKey,od.DateKey,cd.DateKey,cat.Cat,
    CASE n.n%4 WHEN 0 THEN N'HIGH' WHEN 1 THEN N'MEDIUM' ELSE N'LOW' END,st.Status,
    CAST(est.Est AS DECIMAL(19,4)),CASE WHEN st.Status=N'COMPLETED' THEN CAST(est.Est*(0.85+(n.n%31)*0.012)*vi.Overrun AS DECIMAL(19,4)) ELSE NULL END,
    CASE cat.Cat WHEN N'PLUMBING' THEN N'Plumbing service request' WHEN N'HVAC' THEN N'HVAC inspection / repair' WHEN N'ELECTRICAL' THEN N'Electrical service request'
     WHEN N'APPLIANCE' THEN N'Appliance repair' WHEN N'GENERAL' THEN N'General maintenance' ELSE N'Interior touch-up' END
  FROM N n
  CROSS APPLY(SELECT (CONVERT(bigint,n.n)*7919)%@MTot Slot)sl
  JOIN #PropCum pc ON sl.Slot>=pc.MStart AND sl.Slot<pc.MEnd
  CROSS APPLY(SELECT n.n%900 Age)ag
  JOIN dw.DimDate od ON od.DateValue=DATEADD(DAY,-ag.Age,CONVERT(date,'20261201'))
  CROSS APPLY(SELECT CASE WHEN MONTH(od.DateValue) IN(6,7,8,12,1) AND n.n%3=0 THEN N'HVAC'
              ELSE CASE n.n%6 WHEN 0 THEN N'PLUMBING' WHEN 1 THEN N'HVAC' WHEN 2 THEN N'ELECTRICAL' WHEN 3 THEN N'APPLIANCE' WHEN 4 THEN N'GENERAL' ELSE N'PAINTING' END END Cat)cat
  CROSS APPLY(SELECT CASE cat.Cat WHEN N'HVAC' THEN N'VEN-002' WHEN N'PLUMBING' THEN N'VEN-001' WHEN N'APPLIANCE' THEN N'VEN-001'
              WHEN N'ELECTRICAL' THEN CASE WHEN n.n%2=0 THEN N'VEN-001' ELSE N'VEN-005' END WHEN N'PAINTING' THEN N'VEN-004'
              ELSE CASE WHEN n.n%11=0 THEN N'VEN-003' WHEN n.n%3=0 THEN N'VEN-005' ELSE N'VEN-004' END END VCode)vm
  JOIN dw.DimVendor v ON v.VendorCode=vm.VCode
  CROSS APPLY(SELECT CASE v.VendorCode WHEN N'VEN-002' THEN 1.12 WHEN N'VEN-005' THEN 1.20 WHEN N'VEN-001' THEN 0.98 WHEN N'VEN-003' THEN 0.95 ELSE 1.0 END Overrun,
                     CASE v.VendorCode WHEN N'VEN-002' THEN 3 WHEN N'VEN-005' THEN 6 WHEN N'VEN-003' THEN 2 WHEN N'VEN-004' THEN 1 ELSE 0 END Lag)vi
  CROSS APPLY(SELECT CASE WHEN (ag.Age<30 AND n.n%3<2) OR (ag.Age>=30 AND n.n%45=0) THEN CASE WHEN n.n%7=0 THEN N'ON_HOLD' ELSE N'OPEN' END ELSE N'COMPLETED' END Status,
                     1+(n.n%21)+vi.Lag Days)st
  CROSS APPLY(SELECT (75+(n.n%17)*42)*CASE cat.Cat WHEN N'HVAC' THEN 2.2 WHEN N'PLUMBING' THEN 1.4 WHEN N'ELECTRICAL' THEN 1.3 WHEN N'APPLIANCE' THEN 1.1 WHEN N'GENERAL' THEN 0.8 ELSE 0.7 END
              *(1.0+0.04*DATEDIFF(DAY,CONVERT(date,'20240101'),od.DateValue)/365.0) Est)est
  CROSS APPLY(SELECT UnitKey FROM (SELECT UnitKey,ROW_NUMBER() OVER(ORDER BY UnitKey) rn FROM dw.DimUnit WHERE PropertyKey=pc.PropertyKey) z WHERE z.rn=((n.n*7)%150)+1)u
  LEFT JOIN dw.DimDate cd ON st.Status=N'COMPLETED' AND cd.DateValue=DATEADD(DAY,-ag.Age+CASE WHEN ag.Age<st.Days THEN ag.Age ELSE st.Days END,CONVERT(date,'20261201'));
  INSERT INTO dw.FactWorkOrderEvent(WorkOrderKey,EventDateKey,EventAtUtc,EventTypeCode,Notes)
  SELECT w.WorkOrderKey,w.OpenedDateKey,DATEADD(HOUR,9,CAST(d.DateValue AS DATETIME2(3))),N'OPENED',N'Synthetic work order created.'
  FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.OpenedDateKey;
  INSERT INTO dw.FactWorkOrderEvent(WorkOrderKey,EventDateKey,EventAtUtc,EventTypeCode,Notes)
  SELECT w.WorkOrderKey,w.CompletedDateKey,DATEADD(HOUR,16,CAST(d.DateValue AS DATETIME2(3))),N'COMPLETED',N'Synthetic work order completed.'
  FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.CompletedDateKey WHERE w.CompletedDateKey IS NOT NULL;

  /* 3,000 unit turns across the properties (by size), moving out mostly in May to August. A turn is ready after a property-specific number of days (the profile's turn lag),
     so some properties meet the 12-day ready target and some miss it. A turn not yet ready today is in progress. */
  ;WITH N AS(SELECT TOP(3000) ROW_NUMBER() OVER(ORDER BY(SELECT NULL)) n FROM sys.all_objects a CROSS JOIN sys.all_objects b)
  INSERT INTO dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,ReadyDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
  SELECT N'TURN-'+RIGHT(N'000000'+CONVERT(nvarchar(6),n.n),6),pc.PropertyKey,u.UnitKey,mo.DateKey,ts.DateKey,
         CASE WHEN ip.InProg=0 THEN rd.DateKey ELSE NULL END,CASE WHEN ip.InProg=0 THEN N'READY' ELSE N'IN_PROGRESS' END,
         CAST((300+(n.n%13)*125)*(0.8+pr.RepairMult*0.2) AS DECIMAL(19,4)),DATEADD(DAY,12,mo.DateValue)
  FROM N n
  CROSS APPLY(SELECT (CONVERT(bigint,n.n)*7919)%@Cap Slot)sl
  JOIN #PropCum pc ON sl.Slot>=pc.CumStart AND sl.Slot<pc.CumEnd
  JOIN #Prof pr ON pr.PropertyKey=pc.PropertyKey
  JOIN #CalTurn ct ON ct.Slot=((CONVERT(bigint,n.n)*104729)%@TurnSlots)+1
  JOIN dw.DimDate mo ON mo.DateKey=ct.DateKey
  CROSS APPLY(SELECT UnitKey FROM (SELECT UnitKey,ROW_NUMBER() OVER(ORDER BY UnitKey) rn FROM dw.DimUnit WHERE PropertyKey=pc.PropertyKey) z WHERE z.rn=((n.n*13)%150)+1)u
  JOIN dw.DimDate ts ON ts.DateValue=DATEADD(DAY,1,mo.DateValue)
  CROSS APPLY(SELECT CASE WHEN 2+(n.n%14)+pr.TurnLag<0 THEN 0 ELSE 2+(n.n%14)+pr.TurnLag END Days)dy
  CROSS APPLY(SELECT CASE WHEN DATEADD(DAY,dy.Days,mo.DateValue)>CONVERT(date,'20261201') THEN 1 ELSE 0 END InProg)ip
  LEFT JOIN dw.DimDate rd ON rd.DateValue=DATEADD(DAY,dy.Days,mo.DateValue);

  /* Marketing spend, 2024-01 through 2026-10 by property and source. Paid and listing sources cost most; spend peaks in the leasing season and runs heavier while a
     lease-up property ramps. Nothing is spent for a property before it is about to open. */
  ;WITH Months AS(SELECT DATEFROMPARTS(2024,1,1) MonthStart UNION ALL SELECT DATEADD(MONTH,1,MonthStart) FROM Months WHERE MonthStart<'2026-11-01'),
  L AS(SELECT LeadSourceKey,LeadSourceCode FROM dw.DimLeadSource)
  INSERT INTO dw.FactMarketingSpend(PropertyKey,LeadSourceKey,SpendDateKey,CampaignCode,SpendAmount,CurrencyId)
  SELECT p.PropertyKey,l.LeadSourceKey,d.DateKey,N'CAM-'+l.LeadSourceCode+N'-'+CONVERT(nvarchar(6),YEAR(m.MonthStart)*100+MONTH(m.MonthStart)),
         CAST((300+(p.PropertyKey%11)*60+(l.LeadSourceKey%5)*40)*w.SourceWeight*(p.TotalBedCapacity/700.0)*w.Season*w.Boost AS DECIMAL(19,4)),cur.CurrencyId
  FROM dw.DimProperty p JOIN #Prof pr ON pr.PropertyKey=p.PropertyKey CROSS JOIN L l CROSS JOIN Months m JOIN dw.DimDate d ON d.DateValue=EOMONTH(m.MonthStart)
  CROSS APPLY(SELECT CASE l.LeadSourceCode WHEN N'PAID_SEARCH' THEN 2.2 WHEN N'LISTING' THEN 1.4 WHEN N'UNIVERSITY' THEN 0.5 WHEN N'ORGANIC' THEN 0.6 WHEN N'REFERRAL' THEN 0.3 ELSE 0.4 END SourceWeight,
                     CASE WHEN MONTH(m.MonthStart) IN(10,11,12,1,2,3) THEN 1.4 WHEN MONTH(m.MonthStart) IN(6,7) THEN 0.7 ELSE 1.0 END Season,
                     CASE WHEN pr.OpenMonth IS NOT NULL AND m.MonthStart<DATEADD(MONTH,pr.RampMonths,pr.OpenMonth) THEN 1.6 ELSE 1.0 END*(1.0+pr.MktTrend*((YEAR(m.MonthStart)-2024)+(MONTH(m.MonthStart)-1)/12.0)) Boost)w
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' AND (pr.OpenMonth IS NULL OR m.MonthStart>=DATEADD(MONTH,-3,pr.OpenMonth)) OPTION(MAXRECURSION 100);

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
  SELECT p.ProjectKey,p.PropertyKey,d.DateKey,CASE WHEN p.n%3=0 THEN N'COMMITMENT' WHEN p.n%3=1 THEN N'ACTUAL' ELSE N'PENDING_CHANGE' END,
         CASE WHEN p.n%3=2 THEN N'PENDING' ELSE N'APPROVED' END,CAST(15000+(p.n%13)*7500 AS DECIMAL(19,4)),cur.CurrencyId
  FROM(SELECT pr.ProjectKey,pr.PropertyKey,ROW_NUMBER() OVER(ORDER BY pr.ProjectKey) n FROM dw.DimProject pr CROSS JOIN(VALUES(1),(2),(3),(4))x(v))p
  JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,-(p.n*17),CONVERT(date,'20261201')) CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD';
  /* Asset management data (Phase 12 close-out). All synthetic best guesses for the demonstration: underwriting NOI is the 2026-27 budget NOI scaled by a fixed per-property factor
     (0.94 to 1.06), so some properties run ahead of underwriting and some behind; asset plans are five milestones a property, a few late or open; value estimates capitalise the
     2026 budget NOI at 5.5% to 6.75%; 12 of 16 properties carry debt sized at a 1.30 to 1.60 coverage on budget NOI, and four are unlevered (no debt row, so no DSCR, never 0);
     one completed project (PRJ-E002, Maple Row Unit Refresh) has a measured NOI benefit against its actual cost. A few properties also carry a reforecast underwriting version,
     which AST-002 ignores. */
  ;WITH B AS(SELECT bl.PropertyKey,d.MonthStartDate,SUM(CASE WHEN a.IsOperatingRevenue=1 THEN bl.BudgetAmount WHEN a.IsContraRevenue=1 OR a.StatementSectionCode=N'EXPENSE' THEN -bl.BudgetAmount ELSE 0 END) Noi
             FROM dw.FactBudgetLine bl JOIN dw.DimDate d ON d.DateKey=bl.PeriodDateKey JOIN dw.DimAccount a ON a.AccountKey=bl.AccountKey
             JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=bl.PlanVersionKey AND pv.PlanTypeCode=N'BUDGET' WHERE d.MonthStartDate BETWEEN '2026-01-01' AND '2027-12-01' GROUP BY bl.PropertyKey,d.MonthStartDate)
  INSERT INTO dw.FactUnderwritingNoi(PropertyKey,VersionCode,VersionTypeCode,MonthStartDate,NoiAmount,CurrencyId)
  SELECT B.PropertyKey,v.VersionCode,v.TypeCode,B.MonthStartDate,CAST(B.Noi*v.Factor AS DECIMAL(19,4)),cur.CurrencyId
  FROM B CROSS APPLY(VALUES(N'UW-2024-ORIGINAL',N'ORIGINAL',0.94+(B.PropertyKey%7)*0.02),(N'UW-2026-REFORECAST',N'REFORECAST',0.97+(B.PropertyKey%7)*0.02))v(VersionCode,TypeCode,Factor)
  CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' AND (v.TypeCode=N'ORIGINAL' OR B.PropertyKey%4=0);

  INSERT INTO dw.FactAssetPlanMilestone(PropertyKey,MilestoneCode,MilestoneName,DueDate,CompletedDate)
  SELECT p.PropertyKey,v.Code,v.Name,v.DueDate,
         CASE WHEN v.DueDate>'2026-12-01' OR (p.PropertyKey+v.N)%5=0 THEN NULL ELSE DATEADD(DAY,-((p.PropertyKey+v.N)%4)*6,v.DueDate) END
  FROM dw.DimProperty p CROSS APPLY(VALUES
    (1,N'RENEWAL_PUSH',N'Renewal campaign launched',CONVERT(date,'20260331')),(2,N'EXPENSE_PROGRAM',N'Expense reduction program in place',CONVERT(date,'20260630')),
    (3,N'CAPEX_REFRESH',N'Common-area refresh complete',CONVERT(date,'20260930')),(4,N'RATE_STRATEGY',N'Next-year rate strategy approved',CONVERT(date,'20261115')),
    (5,N'YEAR_END_REVIEW',N'Year-end asset review held',CONVERT(date,'20261231')))v(N,Code,Name,DueDate);

  ;WITH Y AS(SELECT bl.PropertyKey,SUM(CASE WHEN a.IsOperatingRevenue=1 THEN bl.BudgetAmount WHEN a.IsContraRevenue=1 OR a.StatementSectionCode=N'EXPENSE' THEN -bl.BudgetAmount ELSE 0 END) AnnualNoi
             FROM dw.FactBudgetLine bl JOIN dw.DimDate d ON d.DateKey=bl.PeriodDateKey JOIN dw.DimAccount a ON a.AccountKey=bl.AccountKey
             JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=bl.PlanVersionKey AND pv.PlanTypeCode=N'BUDGET' WHERE d.MonthStartDate BETWEEN '2026-01-01' AND '2026-12-01' GROUP BY bl.PropertyKey)
  INSERT INTO dw.FactPropertyValuation(PropertyKey,ValuationDate,ValueAmount,ValuationSourceCode,CurrencyId)
  SELECT Y.PropertyKey,v.ValuationDate,CAST(Y.AnnualNoi/(0.055+(Y.PropertyKey%6)*0.0025+v.CapShift) AS DECIMAL(19,4)),N'INTERNAL_ESTIMATE',cur.CurrencyId
  FROM Y CROSS APPLY(VALUES(CONVERT(date,'20251231'),0.0025),(CONVERT(date,'20260630'),0.0))v(ValuationDate,CapShift) CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD';

  ;WITH B AS(SELECT bl.PropertyKey,pp.PropertyCode,d.MonthStartDate,SUM(CASE WHEN a.IsOperatingRevenue=1 THEN bl.BudgetAmount WHEN a.IsContraRevenue=1 OR a.StatementSectionCode=N'EXPENSE' THEN -bl.BudgetAmount ELSE 0 END) Noi
             FROM dw.FactBudgetLine bl JOIN dw.DimDate d ON d.DateKey=bl.PeriodDateKey JOIN dw.DimAccount a ON a.AccountKey=bl.AccountKey JOIN dw.DimProperty pp ON pp.PropertyKey=bl.PropertyKey
             JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=bl.PlanVersionKey AND pv.PlanTypeCode=N'BUDGET' WHERE d.MonthStartDate BETWEEN '2026-01-01' AND '2026-12-01' GROUP BY bl.PropertyKey,pp.PropertyCode,d.MonthStartDate)
  INSERT INTO dw.FactDebtService(PropertyKey,LoanCode,MonthStartDate,InterestAmount,PrincipalAmount,ReplacementReserve,CurrencyId)
  SELECT B.PropertyKey,N'LN-'+B.PropertyCode,B.MonthStartDate,CAST(B.Noi/(1.3+(B.PropertyKey%4)*0.1)*0.7 AS DECIMAL(19,4)),CAST(B.Noi/(1.3+(B.PropertyKey%4)*0.1)*0.3 AS DECIMAL(19,4)),
         CAST(B.Noi*0.04 AS DECIMAL(19,4)),cur.CurrencyId
  FROM B CROSS JOIN ref.Currency cur WHERE cur.CurrencyCode='USD' AND B.PropertyKey%4<>3;

  INSERT INTO dw.FactCapitalProjectCost(ProjectKey,PropertyKey,CostDateKey,CostTypeCode,CostStatusCode,CostAmount,CurrencyId)
  SELECT pr.ProjectKey,pr.PropertyKey,d.DateKey,N'ACTUAL',N'APPROVED',CAST(455000 AS DECIMAL(19,4)),cur.CurrencyId
  FROM dw.DimProject pr JOIN dw.DimDate d ON d.DateValue='2025-09-15' CROSS JOIN ref.Currency cur WHERE pr.ProjectCode=N'PRJ-E002' AND cur.CurrencyCode='USD';
  ;WITH Y AS(SELECT bl.PropertyKey,SUM(CASE WHEN a.IsOperatingRevenue=1 THEN bl.BudgetAmount WHEN a.IsContraRevenue=1 OR a.StatementSectionCode=N'EXPENSE' THEN -bl.BudgetAmount ELSE 0 END) AnnualNoi
             FROM dw.FactBudgetLine bl JOIN dw.DimDate d ON d.DateKey=bl.PeriodDateKey JOIN dw.DimAccount a ON a.AccountKey=bl.AccountKey
             JOIN dw.DimPlanVersion pv ON pv.PlanVersionKey=bl.PlanVersionKey AND pv.PlanTypeCode=N'BUDGET' WHERE d.MonthStartDate BETWEEN '2026-01-01' AND '2026-12-01' GROUP BY bl.PropertyKey)
  INSERT INTO dw.FactProjectBenefit(ProjectKey,BaselineAnnualNoi,MeasuredAnnualNoi,MeasuredThroughDate)
  SELECT pr.ProjectKey,CAST(Y.AnnualNoi*0.99 AS DECIMAL(19,4)),CAST(Y.AnnualNoi*1.02 AS DECIMAL(19,4)),'2026-09-30'
  FROM dw.DimProject pr JOIN Y ON Y.PropertyKey=pr.PropertyKey WHERE pr.ProjectCode=N'PRJ-E002';

  INSERT INTO dw.FactPartnershipAgreement(AgreementCode,UniversityKey,PropertyKey,AgreementTypeCode,AgreementStatusCode,EffectiveStartDate,IsConfidential)
  SELECT v.Code,u.UniversityKey,p.PropertyKey,v.TypeCode,N'ACTIVE','2020-01-01',1 FROM(VALUES
   (N'P3-JUNIPER',N'UNI-C01',N'C-001',N'P3'),(N'P3-CEDAR',N'UNI-E02',N'E-003',N'JV'),
   (N'P3-SUMMIT',N'UNI-C03',N'C-004',N'DEVELOPMENT_PARTNERSHIP'),(N'P3-SOUTHBANK',N'UNI-W01',N'W-003',N'DEVELOPMENT_PARTNERSHIP')
  )v(Code,UniversityCode,PropertyCode,TypeCode) JOIN dw.DimUniversity u ON u.UniversityCode=v.UniversityCode JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;
  INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
  SELECT PartnershipAgreementKey,AgreementCode+N'-RPT',N'Quarterly operating and financial report','2027-01-31',N'IN_PROGRESS',N'INCOMPLETE',N'UNIVERSITY_PARTNERSHIP' FROM dw.FactPartnershipAgreement;
  INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
  SELECT PartnershipAgreementKey,AgreementCode+N'-CAP',N'Capital milestone evidence package','2027-03-31',N'OPEN',N'NOT_STARTED',N'DEVELOPMENT' FROM dw.FactPartnershipAgreement;
  /* Last quarter's report: complete everywhere except Cedar (work done, evidence still missing) and Summit (not finished, so overdue). */
  INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
  SELECT PartnershipAgreementKey,AgreementCode+N'-Q3',N'Prior quarter operating and financial report','2026-10-31',
         CASE WHEN AgreementCode=N'P3-SUMMIT' THEN N'IN_PROGRESS' ELSE N'COMPLETE' END,
         CASE WHEN AgreementCode=N'P3-SUMMIT' THEN N'NOT_STARTED' WHEN AgreementCode=N'P3-CEDAR' THEN N'INCOMPLETE' ELSE N'COMPLETE' END,N'UNIVERSITY_PARTNERSHIP' FROM dw.FactPartnershipAgreement;
  /* Approved financial commitments (synthetic amounts, in the property's currency) and a few logged issues. */
  INSERT INTO dw.FactPartnershipCommitment(PartnershipAgreementKey,CommitmentCode,Description,CommittedAmount,DeliveredAmount,CurrencyId,DueDate)
  SELECT a.PartnershipAgreementKey,a.AgreementCode+v.Suffix,v.Descr,v.Committed,v.Delivered,p.CurrencyId,v.DueDate FROM dw.FactPartnershipAgreement a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey CROSS JOIN(VALUES
   (N'-C1',N'Annual partner contribution',1200000.00,900000.00,CONVERT(date,'20261231')),(N'-C2',N'Capital improvement fund',2500000.00,1000000.00,CONVERT(date,'20270630')))v(Suffix,Descr,Committed,Delivered,DueDate);

  /* Ownership commitments, distributions and legal obligations (Phase 12 part 4), all USD. Commitment rows are quarterly snapshots (the latest on or before the as-of date applies).
     OV-SINGLE has no commitment row (no value, never 0). The 2027-03-31 FUND distribution is dated after today, so it is never read until its date. Legal rows are metadata only. */
  INSERT INTO dw.FactOwnershipCommitment(OwnershipVehicleKey,AsOfDate,CommittedAmount,ContributedAmount,CurrencyId)
  SELECT v.OwnershipVehicleKey,x.AsOfDate,x.Committed,x.Contributed,c.CurrencyId
  FROM(VALUES(N'OV-FUND','2026-06-30',250000000.0,150000000.0),(N'OV-FUND','2026-09-30',250000000.0,180000000.0),
             (N'OV-JV','2026-09-30',60000000.0,60000000.0),(N'OV-P3','2026-09-30',90000000.0,45000000.0))x(VehicleCode,AsOfDate,Committed,Contributed)
  JOIN dw.DimOwnershipVehicle v ON v.VehicleCode=x.VehicleCode CROSS JOIN ref.Currency c WHERE c.CurrencyCode=N'USD';
  INSERT INTO dw.FactOwnershipDistribution(OwnershipVehicleKey,DistributionDate,DistributionTypeCode,DistributionAmount,CurrencyId)
  SELECT v.OwnershipVehicleKey,x.DistDate,x.TypeCode,x.Amount,c.CurrencyId
  FROM(VALUES(N'OV-FUND','2026-03-31',N'INCOME',3500000.0),(N'OV-FUND','2026-06-30',N'INCOME',4000000.0),(N'OV-FUND','2026-09-30',N'CAPITAL',12000000.0),(N'OV-FUND','2027-03-31',N'INCOME',4200000.0),
             (N'OV-JV','2026-09-30',N'INCOME',2400000.0))x(VehicleCode,DistDate,TypeCode,Amount)
  JOIN dw.DimOwnershipVehicle v ON v.VehicleCode=x.VehicleCode CROSS JOIN ref.Currency c WHERE c.CurrencyCode=N'USD';
  INSERT INTO dw.FactLegalObligation(OwnershipVehicleKey,ObligationCode,ObligationName,CategoryCode,DueDate,ObligationStatusCode,EvidenceStatusCode,OwnerRoleCode)
  SELECT v.OwnershipVehicleKey,x.Code,x.Name,x.Category,x.DueDate,x.StatusCode,x.EvidenceCode,x.OwnerRole
  FROM(VALUES(N'OV-FUND',N'LG-FUND-AUD',N'Annual audited financial statements',N'REPORTING','2026-10-31',N'COMPLETE',N'COMPLETE',N'FINANCE'),
             (N'OV-FUND',N'LG-FUND-TAX',N'Investor tax package',N'TAX','2026-11-15',N'COMPLETE',N'INCOMPLETE',N'INVESTOR_REPORTING'),
             (N'OV-FUND',N'LG-FUND-CERT',N'Quarterly compliance certificate',N'COMPLIANCE','2026-12-20',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
             (N'OV-JV',N'LG-JV-COV',N'Lender covenant certificate',N'FINANCING','2026-11-30',N'IN_PROGRESS',N'NOT_STARTED',N'FINANCE'),
             (N'OV-JV',N'LG-JV-INS',N'Insurance renewal confirmation',N'INSURANCE','2027-02-28',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
             (N'OV-P3',N'LG-P3-EST',N'Ground lease estoppel',N'PROPERTY','2026-09-30',N'ACCEPTED',N'ACCEPTED',N'LEGAL_RISK'),
             (N'OV-P3',N'LG-P3-ATT',N'Annual compliance attestation',N'COMPLIANCE','2027-03-31',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
             (N'OV-SINGLE',N'LG-SGL-GS',N'Entity good-standing confirmation',N'ENTITY','2026-08-15',N'COMPLETE',N'COMPLETE',N'LEGAL_RISK'))
        x(VehicleCode,Code,Name,Category,DueDate,StatusCode,EvidenceCode,OwnerRole)
  JOIN dw.DimOwnershipVehicle v ON v.VehicleCode=x.VehicleCode;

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
   (N'PARTNER.READ',N'Read partnership reports',N'View permitted partner data.'),(N'INVESTOR.READ',N'Read investor reporting',N'View permitted ownership report packages.'),(N'LEGAL.READ',N'Read legal obligations',N'View the register of obligation dates, owners and evidence status for permitted ownership vehicles.'),
   (N'REPORTS.APPROVE',N'Approve reports for distribution',N'Approve or reject partner and investor reports before they can be exported.'),
   (N'FORECAST.MANAGE',N'Create forecast versions and scenarios',N'Create draft baseline forecasts and what-if scenarios within permitted scope.'),
   (N'FORECAST.PUBLISH',N'Review and publish forecast versions',N'Review and publish a forecast version written by someone else.'),
   (N'AI.USE',N'Use the governed assistant',N'Ask the governed assistant questions answered only from the permitted analytics tools.');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'EXECUTIVE',N'COO') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'FINANCE' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'REPORTS.EXPORT',N'ACTIONS.WRITE'))
   OR (r.RoleCode IN(N'ASSET_MANAGER',N'REGIONAL_MANAGER') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ANALYST') AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'ASSET_MANAGER' AND p.PermissionCode IN(N'INVESTOR.READ',N'PARTNER.READ'))
   OR (r.RoleCode=N'MARKETING' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'LEASING.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'UNIVERSITY_PARTNERSHIP' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'PARTNER.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'FACILITIES' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE'))
   OR (r.RoleCode=N'PROCUREMENT' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'OPERATIONS.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'DEVELOPMENT' AND p.PermissionCode IN(N'PORTFOLIO.READ',N'FINANCE.READ',N'OPERATIONS.READ',N'ACTIONS.WRITE',N'REPORTS.EXPORT'))
   OR (r.RoleCode=N'INVESTOR_REPORTING' AND p.PermissionCode IN(N'INVESTOR.READ',N'REPORTS.EXPORT'))
   OR (r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'ASSET_MANAGER',N'REGIONAL_MANAGER',N'ANALYST',N'LEASING_MANAGER') AND p.PermissionCode=N'FORECAST.MANAGE')
   OR (r.RoleCode IN(N'EXECUTIVE',N'FINANCE',N'ASSET_MANAGER',N'REGIONAL_MANAGER') AND p.PermissionCode=N'FORECAST.PUBLISH')
   OR (r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'ASSET_MANAGER',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ANALYST',N'FACILITIES',N'PROCUREMENT',N'DEVELOPMENT',N'MARKETING') AND p.PermissionCode=N'AI.USE')
   OR (r.RoleCode=N'DATA_ADMIN' AND p.PermissionCode IN(N'ADMIN.DATA',N'ADMIN.ACCESS'))
   OR (r.RoleCode=N'LEGAL_RISK' AND p.PermissionCode IN(N'PARTNER.READ',N'INVESTOR.READ',N'LEGAL.READ',N'ADMIN.DATA',N'REPORTS.APPROVE'));
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES
   (N'demo.ceo',N'Demo Executive',N'demo.ceo@campusinsights.local',1),(N'demo.coo',N'Demo COO',N'demo.coo@campusinsights.local',1),
   (N'demo.cfo',N'Demo Finance',N'demo.cfo@campusinsights.local',1),(N'demo.asset.east',N'Demo East Asset Manager',N'demo.asset.east@campusinsights.local',1),
   (N'demo.regional.east',N'Demo East Regional Manager',N'demo.regional.east@campusinsights.local',1),(N'demo.pm.e001',N'Demo Harborstone Property Manager',N'demo.pm.e001@campusinsights.local',1),
   (N'demo.leasing',N'Demo Leasing Manager',N'demo.leasing@campusinsights.local',1),(N'demo.analyst',N'Demo Business Analyst',N'demo.analyst@campusinsights.local',1),
   (N'demo.marketing',N'Demo Marketing Analyst',N'demo.marketing@campusinsights.local',1),(N'demo.partner',N'Demo University Partnership Manager',N'demo.partner@campusinsights.local',1),
   (N'demo.facilities',N'Demo Facilities Leader',N'demo.facilities@campusinsights.local',1),(N'demo.procurement',N'Demo Procurement Manager',N'demo.procurement@campusinsights.local',1),
   (N'demo.development',N'Demo Development Lead',N'demo.development@campusinsights.local',1),(N'demo.investor',N'Demo Investor Reporting User',N'demo.investor@campusinsights.local',1),
   (N'demo.dataadmin',N'Demo Data Administrator',N'demo.dataadmin@campusinsights.local',1),(N'demo.legal',N'Demo Legal and Risk User',N'demo.legal@campusinsights.local',1);
  /* Every demo user signs in with the same fictional demo password (docs/demo-accounts.md). PBKDF2-HMAC-SHA512, 600,000 iterations, the API's stored format. */
  UPDATE app.AppUser SET PasswordHash=N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ==' WHERE IsSynthetic=1;
  /* Access domains (IAM-005). Roles and users carry one domain; the trigger on app.UserRole refuses a mismatch, so the domains are set before the roles are assigned. Every
     other persona is an employee persona. A domain's permissions are the only ones a user in it can hold, whatever a role says. */
  UPDATE app.Role SET AccessDomainCode=N'INVESTOR' WHERE RoleCode=N'INVESTOR_REPORTING';
  UPDATE app.Role SET AccessDomainCode=N'PLATFORM_ADMIN' WHERE RoleCode=N'DATA_ADMIN';
  UPDATE app.AppUser SET AccessDomainCode=N'INVESTOR' WHERE ExternalSubject=N'demo.investor';
  UPDATE app.AppUser SET AccessDomainCode=N'PLATFORM_ADMIN' WHERE ExternalSubject=N'demo.dataadmin';
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT v.DomainCode,p.PermissionKey FROM(VALUES
   (N'INVESTOR',N'INVESTOR.READ'),(N'INVESTOR',N'REPORTS.EXPORT'),
   (N'UNIVERSITY_PARTNER',N'PARTNER.READ'),(N'UNIVERSITY_PARTNER',N'REPORTS.EXPORT'),
   (N'PLATFORM_ADMIN',N'ADMIN.DATA'),(N'PLATFORM_ADMIN',N'ADMIN.ACCESS'))v(DomainCode,PermissionCode)
  JOIN app.Permission p ON p.PermissionCode=v.PermissionCode;
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode<>N'ADMIN.ACCESS';
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM(VALUES
   (N'demo.ceo',N'EXECUTIVE'),(N'demo.coo',N'COO'),(N'demo.cfo',N'FINANCE'),(N'demo.asset.east',N'ASSET_MANAGER'),
   (N'demo.regional.east',N'REGIONAL_MANAGER'),(N'demo.pm.e001',N'PROPERTY_MANAGER'),(N'demo.leasing',N'LEASING_MANAGER'),
   (N'demo.analyst',N'ANALYST'),(N'demo.marketing',N'MARKETING'),(N'demo.partner',N'UNIVERSITY_PARTNERSHIP'),
   (N'demo.facilities',N'FACILITIES'),(N'demo.procurement',N'PROCUREMENT'),(N'demo.development',N'DEVELOPMENT'),
   (N'demo.investor',N'INVESTOR_REPORTING'),(N'demo.dataadmin',N'DATA_ADMIN'),(N'demo.legal',N'LEGAL_RISK')
  )x(SubjectCode,RoleCode) JOIN app.AppUser u ON u.ExternalSubject=x.SubjectCode JOIN app.Role r ON r.RoleCode=x.RoleCode;
  /* Scope grants use one typed foreign key per scope type; the database checks the target exists. */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,OrganizationKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'ORGANIZATION',o.OrganizationKey,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimOrganization o
  WHERE u.ExternalSubject IN(N'demo.ceo',N'demo.coo',N'demo.cfo',N'demo.analyst',N'demo.dataadmin',N'demo.leasing',N'demo.marketing',N'demo.procurement')
    AND o.OrganizationCode=N'CI-MGMT';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROPERTY',p.PropertyKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimProperty p
  WHERE (u.ExternalSubject=N'demo.pm.e001' AND p.PropertyCode=N'E-001')
     OR (u.ExternalSubject=N'demo.facilities' AND p.PropertyCode IN(N'E-003',N'C-003',N'S-003',N'S-004'));
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'REGION',r.RegionKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimRegion r
  WHERE u.ExternalSubject IN(N'demo.regional.east',N'demo.asset.east') AND r.RegionCode=N'EAST';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PartnershipAgreementKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PARTNERSHIP',a.PartnershipAgreementKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.FactPartnershipAgreement a
  WHERE u.ExternalSubject IN(N'demo.partner',N'demo.legal');
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,ProjectKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROJECT',p.ProjectKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimProject p WHERE u.ExternalSubject=N'demo.development';
  /* The East asset manager reaches the East projects only through grants of their own (a project is never reached through region access). */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,ProjectKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROJECT',pr.ProjectKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimProject pr JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey
  JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey AND r.RegionCode=N'EAST' WHERE u.ExternalSubject=N'demo.asset.east';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,OwnershipVehicleKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'OWNERSHIP_VEHICLE',v.OwnershipVehicleKey,N'ALLOW','2026-01-01',N'demo.seed'
  FROM app.AppUser u CROSS JOIN dw.DimOwnershipVehicle v WHERE (u.ExternalSubject=N'demo.investor' AND v.VehicleCode=N'OV-FUND') OR u.ExternalSubject=N'demo.legal';

  /* Property structure (Phase 16 part E). Lifecycle history is derived from the opening and stabilisation dates; Copperfield House moved to repositioning in July 2026. */
  INSERT INTO dw.PropertyLifecycleState(PropertyKey,StateCode,EffectiveStartDate,EffectiveEndDate,NoteText,RecordedBySubject)
  SELECT PropertyKey,N'DEVELOPMENT',DATEADD(YEAR,-2,OpenedDate),DATEADD(DAY,-1,OpenedDate),N'Construction and pre-opening.',N'demo.seed' FROM dw.DimProperty WHERE OpenedDate IS NOT NULL;
  INSERT INTO dw.PropertyLifecycleState(PropertyKey,StateCode,EffectiveStartDate,EffectiveEndDate,NoteText,RecordedBySubject)
  SELECT PropertyKey,N'LEASE_UP',OpenedDate,CASE WHEN StabilizedDate IS NULL THEN NULL ELSE DATEADD(DAY,-1,StabilizedDate) END,N'Opened and leasing up.',N'demo.seed' FROM dw.DimProperty WHERE OpenedDate IS NOT NULL;
  INSERT INTO dw.PropertyLifecycleState(PropertyKey,StateCode,EffectiveStartDate,EffectiveEndDate,NoteText,RecordedBySubject)
  SELECT PropertyKey,N'STABILIZED',StabilizedDate,CASE WHEN PropertyCode=N'S-004' THEN CONVERT(date,'20260630') ELSE NULL END,N'Reached stabilised occupancy.',N'demo.seed' FROM dw.DimProperty WHERE StabilizedDate IS NOT NULL;
  INSERT INTO dw.PropertyLifecycleState(PropertyKey,StateCode,EffectiveStartDate,EffectiveEndDate,NoteText,RecordedBySubject)
  SELECT PropertyKey,N'REPOSITIONING',CONVERT(date,'20260701'),NULL,N'Renovation programme under way.',N'demo.seed' FROM dw.DimProperty WHERE PropertyCode=N'S-004';
  /* One site per property, except Riverbend Student Village, which is three buildings away from each other (scattered-site). Distances are synthetic starting values. */
  INSERT INTO dw.PropertySite(PropertyKey,SiteName,SiteTypeCode,BedCount,DistanceToCampusKm)
  SELECT PropertyKey,PropertyName,CASE WHEN PropertyTypeCode=N'ON_CAMPUS' THEN N'ON_CAMPUS' WHEN PropertyTypeCode=N'MIXED_USE' THEN N'MIXED_USE' ELSE N'OFF_CAMPUS' END,TotalBedCapacity,
         CASE WHEN PropertyTypeCode=N'ON_CAMPUS' THEN 0 WHEN PropertyTypeCode=N'MIXED_USE' THEN 0.4 ELSE 0.8 END
  FROM dw.DimProperty WHERE PropertyCode<>N'C-003';
  INSERT INTO dw.PropertySite(PropertyKey,SiteName,SiteTypeCode,BedCount,DistanceToCampusKm)
  SELECT p.PropertyKey,v.SiteName,N'OFF_CAMPUS',v.Beds,v.Km FROM dw.DimProperty p CROSS JOIN(VALUES
   (N'Riverbend North Building',400,0.6),(N'Riverbend Garden Building',300,1.1),(N'Riverbend Annex',200,1.8))v(SiteName,Beds,Km) WHERE p.PropertyCode=N'C-003';
  INSERT INTO dw.PropertyContact(PropertyKey,ContactRoleCode,ContactName,EmailAddress)
  SELECT p.PropertyKey,v.RoleCode,v.RoleName+N' ('+p.PropertyCode+N')',LOWER(REPLACE(p.PropertyCode,N'-',N''))+v.Suffix+N'@campusinsights.local'
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'PROPERTY_MANAGER',N'Demo Property Manager',N'.pm'),(N'LEASING_LEAD',N'Demo Leasing Lead',N'.leasing'),(N'CAMPUS_LIAISON',N'Demo Campus Housing Liaison',N'.campus'))v(RoleCode,RoleName,Suffix);
  INSERT INTO dw.PropertyDocument(PropertyKey,DocumentTypeCode,Title,ReferenceCode,DocumentDate,ValidToDate)
  SELECT p.PropertyKey,v.TypeCode,v.Title,N'DOC-'+p.PropertyCode+v.Suffix,v.DocDate,v.ValidTo FROM dw.DimProperty p CROSS JOIN(VALUES
   (N'BUDGET',N'Operating budget, academic year 2026-27',N'-BUD',CONVERT(date,'20260601'),CONVERT(date,'20270731')),
   (N'INSURANCE',N'Property insurance certificate',N'-INS',CONVERT(date,'20260101'),CONVERT(date,'20261231')),
   (N'AGREEMENT',N'Management agreement',N'-MGT',CONVERT(date,'20200101'),NULL))v(TypeCode,Title,Suffix,DocDate,ValidTo);
  /* Collaboration examples: a weekly meeting pack and a property note, both from the demo COO. */
  INSERT INTO app.MeetingPack(OwnerUserKey,Title,CadenceCode,NextMeetingDate,CreatedAtUtc)
  SELECT u.AppUserKey,N'Monday portfolio review',N'WEEKLY',CONVERT(date,'20261214'),'2026-12-01' FROM app.AppUser u WHERE u.ExternalSubject=N'demo.coo';
  INSERT INTO app.MeetingAgendaItem(MeetingPackKey,Position,Title,ViewRoute)
  SELECT mp.MeetingPackKey,v.Pos,v.Title,v.Route FROM app.MeetingPack mp CROSS JOIN(VALUES
   (1,N'Occupancy and preleasing',N'/performance'),(2,N'Open exceptions and actions',N'/work'),(3,N'Facilities backlog',N'/facilities'))v(Pos,Title,Route) WHERE mp.Title=N'Monday portfolio review';
  INSERT INTO app.Annotation(AuthorUserKey,PropertyKey,BodyText,CreatedAtUtc)
  SELECT u.AppUserKey,p.PropertyKey,N'Scattered-site leasing is tracked per building, so review the three sites together.','2026-12-01' FROM app.AppUser u CROSS JOIN dw.DimProperty p WHERE u.ExternalSubject=N'demo.coo' AND p.PropertyCode=N'C-003';
  /* Rows that name a demo user, so they come after the users are seeded. */
  INSERT INTO app.PartnerIssue(PartnershipAgreementKey,Title,SeverityCode,StatusCode,RaisedByUserKey,RaisedAtUtc,DueDate,ResolvedAtUtc,ResolutionNote)
  SELECT a.PartnershipAgreementKey,v.Title,v.Severity,v.Status,u.AppUserKey,'2026-11-15',v.DueDate,v.Resolved,v.Note FROM dw.FactPartnershipAgreement a JOIN app.AppUser u ON u.ExternalSubject=N'demo.coo' JOIN(VALUES
   (N'P3-CEDAR',N'Prior quarter report evidence still missing',N'HIGH',N'OPEN',CONVERT(date,'20261130'),CAST(NULL AS DATETIME2(3)),CAST(NULL AS NVARCHAR(500))),
   (N'P3-SUMMIT',N'Capital milestone date to be confirmed with the university',N'MEDIUM',N'OPEN',CONVERT(date,'20261231'),NULL,NULL),
   (N'P3-JUNIPER',N'Parking allocation question',N'LOW',N'RESOLVED',NULL,'2026-11-20',N'Agreed allocation confirmed in writing'))v(Code,Title,Severity,Status,DueDate,Resolved,Note) ON v.Code=a.AgreementCode;
  /* Stage gates: the completed refresh passed every gate; Summit passed two and has the third waiting for a decision. Evidence is a title and a reference code, never a link. */
  INSERT INTO app.ProjectStageGate(ProjectKey,GateCode,StatusCode,RequestedByUserKey,RequestedAtUtc,DecidedByUserKey,DecidedAtUtc,DecisionNote)
  SELECT pr.ProjectKey,v.GateCode,v.Status,rq.AppUserKey,'2025-01-15',CASE WHEN v.Status=N'PENDING' THEN NULL ELSE dc.AppUserKey END,CASE WHEN v.Status=N'PENDING' THEN NULL ELSE '2025-02-01' END,CASE WHEN v.Status=N'PENDING' THEN NULL ELSE N'Evidence reviewed' END
  FROM dw.DimProject pr JOIN app.AppUser rq ON rq.ExternalSubject=N'demo.coo' JOIN app.AppUser dc ON dc.ExternalSubject=N'demo.cfo' JOIN(VALUES
   (N'PRJ-E002',N'FEASIBILITY',N'APPROVED'),(N'PRJ-E002',N'DESIGN_APPROVAL',N'APPROVED'),(N'PRJ-E002',N'CONSTRUCTION_START',N'APPROVED'),(N'PRJ-E002',N'COMPLETION',N'APPROVED'),
   (N'PRJ-C004',N'FEASIBILITY',N'APPROVED'),(N'PRJ-C004',N'DESIGN_APPROVAL',N'APPROVED'),(N'PRJ-C004',N'CONSTRUCTION_START',N'PENDING'))v(Code,GateCode,Status) ON v.Code=pr.ProjectCode;
  INSERT INTO app.ProjectGateEvidence(ProjectStageGateKey,Title,ReferenceCode,AddedByUserKey,AddedAtUtc)
  SELECT g.ProjectStageGateKey,v.Title,v.Ref,g.RequestedByUserKey,'2025-01-20' FROM app.ProjectStageGate g JOIN dw.DimProject pr ON pr.ProjectKey=g.ProjectKey JOIN(VALUES
   (N'FEASIBILITY',N'Feasibility study and market assessment',N'DOC-FEAS-01'),(N'DESIGN_APPROVAL',N'Approved design package',N'DOC-DES-01'),(N'CONSTRUCTION_START',N'Signed construction contract',N'DOC-CON-01'),(N'COMPLETION',N'Certificate of completion',N'DOC-CMP-01'))v(GateCode,Title,Ref) ON v.GateCode=g.GateCode;
  /* Annual targets for academic year 2026-27: occupancy for every property and preleasing for stabilised ones. Lease-up properties are still proposed, waiting for a second person. */
  INSERT INTO dw.PropertyAnnualTarget(PropertyKey,AcademicYearKey,MetricCode,TargetValue,StatusCode,ProposedByUserKey,ProposedAtUtc,DecidedByUserKey,DecidedAtUtc,DecisionNote)
  SELECT p.PropertyKey,ay.AcademicYearKey,v.MetricCode,CASE WHEN p.OperatingStageCode=N'LEASE_UP' AND v.MetricCode=N'OCC-005' THEN 85 ELSE v.Value END,
         CASE WHEN p.OperatingStageCode=N'LEASE_UP' THEN N'PROPOSED' ELSE N'APPROVED' END,pr.AppUserKey,'2026-06-15',
         CASE WHEN p.OperatingStageCode=N'LEASE_UP' THEN NULL ELSE dc.AppUserKey END,CASE WHEN p.OperatingStageCode=N'LEASE_UP' THEN NULL ELSE '2026-06-20' END,
         CASE WHEN p.OperatingStageCode=N'LEASE_UP' THEN NULL ELSE N'Agreed with the budget.' END
  FROM dw.DimProperty p CROSS JOIN dw.DimAcademicYear ay CROSS JOIN(VALUES(N'OCC-005',94.0),(N'OCC-006',90.0))v(MetricCode,Value)
  JOIN app.AppUser pr ON pr.ExternalSubject=N'demo.asset.east' JOIN app.AppUser dc ON dc.ExternalSubject=N'demo.cfo'
  WHERE ay.AcademicYearCode=N'2026-27' AND NOT (p.OperatingStageCode=N'LEASE_UP' AND v.MetricCode=N'OCC-006');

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
              (N'FACILITIES',N'SYN-MAINT',2400),(N'MARKETING',N'SYN-MKT',2208),(N'DEVELOPMENT',N'SYN-PROJECT',25),(N'PARTNERSHIPS',N'SYN-PARTNER',4),(N'OWNERSHIP',N'SYN-OWNER',9),(N'LEGAL',N'SYN-LEGAL',9))v(DatasetCode,SourceCode,RowsLoaded)
  JOIN ref.SourceSystem s ON s.SourceCode=v.SourceCode CROSS JOIN(SELECT TOP(1) PipelineRunKey FROM ops.PipelineRun ORDER BY PipelineRunKey DESC)r;
  /* Exception rules (Phase 16 part B). Thresholds are untuned starting values; an administrator can change them. */
  INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue) VALUES
   (N'RULE-OCC-001',N'Physical occupancy below 90 percent',N'OCCUPANCY_BELOW',N'LEASING_PACE',N'OCC-001',NULL,N'HIGH',90),
   (N'RULE-AR-001',N'Balance 31 or more days past due above 15 percent of open balance',N'PAST_DUE_ABOVE',N'FINANCIAL_VARIANCE',N'REV-010',NULL,N'MEDIUM',15),
   (N'RULE-WO-001',N'Five or more work orders past their target days',N'OVERDUE_WORK_ORDERS_ABOVE',N'UNIT_TURN',N'MNT-002',NULL,N'MEDIUM',5),
   (N'RULE-DATA-001',N'Facilities feed partial, stale or unavailable',N'DATASET_STATUS_AT_LEAST',N'DATA_QUALITY',N'DAT-002',N'FACILITIES',N'HIGH',2),
   (N'RULE-DATA-002',N'Inventory feed partial, stale or unavailable',N'DATASET_STATUS_AT_LEAST',N'DATA_QUALITY',N'DAT-002',N'INVENTORY',N'HIGH',2);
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
  VALUES(N'OCC-001',N'Total Physical Inventory',N'OCCUPANCY',N'Count of physical beds under the bed inventory basis, rentable or offline.',N'TotalBedCapacity at the latest snapshot on or before the as-of date',N'BEDS',N'SEMI_ADDITIVE_SUM',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-002',N'Rentable Beds',N'OCCUPANCY',N'Beds considered rentable under the inventory policy at the snapshot date.',N'RentableBeds',N'BEDS',N'SEMI_ADDITIVE_SUM',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-003',N'Offline Beds',N'OCCUPANCY',N'Beds excluded from rentable inventory for an approved reason at the snapshot date.',N'OfflineBeds (Total Physical Inventory - Rentable Beds)',N'BEDS',N'SEMI_ADDITIVE_SUM',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-004',N'Leased Occupancy',N'OCCUPANCY',N'Share of rentable beds covered by qualifying leases at the as-of date.',N'LeasedBeds / RentableBeds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-005',N'Physical Occupancy',N'OCCUPANCY',N'Share of rentable beds physically occupied at the snapshot date.',N'PhysicalOccupiedBeds / RentableBeds',N'PERCENT',N'RATIO_OF_SUMS',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-006',N'Preleasing Percentage',N'OCCUPANCY',N'Share of rentable beds covered by net executed leases for a future academic term, as of a snapshot date.',N'NetLeasedBeds (term, latest pace snapshot on or before as-of) / RentableBeds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-007',N'Available Beds',N'OCCUPANCY',N'Rentable beds not committed under a qualifying lease at the as-of date.',N'RentableBeds - LeasedBeds - HeldBeds (HeldBeds = 0, not modelled)',N'BEDS',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-001',N'Unique Prospects',N'LEASING',N'Count of distinct prospect identities whose first qualifying inquiry falls in the selected period and scope.',N'COUNT(DISTINCT ProspectKey) where first inquiry date is in the period',N'COUNT',N'DISTINCT_COUNT_PER_PROPERTY',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-002',N'Inquiry / Lead Events',N'LEASING',N'Number of qualifying inquiry events (web and phone inquiries) received during the selected period.',N'COUNT(LeadEventKey) where EventTypeCode IN (WEB_INQUIRY, PHONE_INQUIRY) and event date is in the period',N'COUNT',N'SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-003',N'Tours Completed',N'LEASING',N'Count of tours completed in the selected period and scope. A booked tour that has not happened is not counted.',N'COUNT(LeadEventKey) where EventTypeCode = TOUR_COMPLETED and event date is in the period',N'COUNT',N'SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-004',N'Lead-to-Application Conversion',N'LEASING',N'Share of eligible prospect cohort members who submit an application within the conversion window.',N'Prospects with an application within LeadToApplicationWindowDays / Prospects whose window has fully elapsed at the as-of date',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-005',N'Application-to-Executed-Lease Conversion',N'LEASING',N'Share of eligible submitted applications that result in an executed lease within the conversion window.',N'Applications with an EXECUTED stage outcome within ApplicationToLeaseWindowDays / Applications whose window has fully elapsed at the as-of date',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-006',N'Executed Lease Agreements',N'LEASING',N'Count of distinct lease agreements executed for the term, cumulative at the pace snapshot.',N'ExecutedLeaseCount at the latest pace snapshot on or before the as-of date',N'COUNT',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-007',N'Gross Executed Leased Beds',N'LEASING',N'Beds covered by qualifying executed leases for the term, before cancellations, cumulative at the pace snapshot.',N'GrossLeasedBeds at the latest pace snapshot on or before the as-of date',N'BEDS',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-008',N'Cancelled Leased Beds',N'LEASING',N'Beds from executed leases for the term that were subsequently cancelled, cumulative at the pace snapshot.',N'CancelledBeds at the latest pace snapshot on or before the as-of date',N'BEDS',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-009',N'Net Leased Beds',N'LEASING',N'Gross executed leased beds less cancelled leased beds for the term.',N'Gross Executed Leased Beds - Cancelled Leased Beds',N'BEDS',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-010',N'Leasing Pace',N'LEASING',N'Net leased beds for an academic term at a pace snapshot, as a share of the term''s rentable bed basis (the property''s target rentable beds).',N'Net Leased Beds / TargetRentableBeds (basis stated in every response)',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-011',N'Leasing Target Attainment',N'LEASING',N'Net leased beds compared with the approved leasing target for the same scope and snapshot.',N'Net Leased Beds / TargetBeds (leasing target, which is not the rentable basis)',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-012',N'Prior-Year Leasing Pace Delta',N'LEASING',N'Difference between current and prior-year leasing pace at the matched academic milestone, in percentage points, over the properties that have both.',N'Current pace - prior-year pace at the same DaysBeforeTermStart, over the matched property cohort',N'PERCENT_POINTS',N'RATIO_OF_SUMS_DIFFERENCE',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-013',N'Average Days in Funnel Stage',N'LEASING',N'Average elapsed days from entering a funnel stage to the next stage, for completed transitions.',N'SUM(NextStageAt - StageEntryAt) / COUNT(completed transitions); median and 90th percentile reported alongside',N'DAYS',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-015',N'Lease Cancellation Rate',N'LEASING',N'Share of the mature executed lease cohort cancelled within the cancellation window after execution.',N'Mature executed agreements cancelled within CancellationWindowDays / Mature executed agreements (executed at least the window before the as-of date)',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-001',N'Operating Revenue',N'FINANCE',N'Operating revenue on the approved NOI basis: mapped operating revenue accounts less mapped contra-revenue (concessions), the REV-006 net basis, for the scope and accounting months.',N'SUM(Amount, NoiClass REVENUE) - SUM(Amount, NoiClass CONTRA_REVENUE)',N'CURRENCY',N'SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-002',N'Operating Expenses',N'FINANCE',N'Mapped property operating expense accounts for the scope and accounting months. Capital improvements and other excluded accounts are not operating expenses.',N'SUM(Amount, NoiClass OPERATING_EXPENSE)',N'CURRENCY',N'SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-003',N'Net Operating Income (NOI)',N'FINANCE',N'Operating revenue less operating expenses on the approved basis. Synthetic values are illustrative.',N'Operating Revenue - Operating Expenses',N'CURRENCY',N'RECOMPUTE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-004',N'NOI Margin',N'FINANCE',N'Net operating income as a share of operating revenue.',N'NOI / Operating Revenue',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-005',N'Revenue Budget Variance',N'FINANCE',N'Actual operating revenue less approved budget revenue for the same scope, months and currency. Positive is favourable.',N'Actual Operating Revenue - Approved Budget Revenue',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-006',N'Expense Budget Variance',N'FINANCE',N'Actual operating expenses less approved budget expenses for the same scope, months and currency. Positive is unfavourable.',N'Actual Operating Expenses - Approved Budget Expenses',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-007',N'NOI Budget Variance',N'FINANCE',N'Actual NOI less budget NOI on the same basis and period. Positive is favourable. The NOI bridge parts add up to this figure.',N'Actual NOI - Budget NOI',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-008',N'Budget Variance Percentage',N'FINANCE',N'Budget variance (revenue, expenses, NOI or an account) as a share of the absolute budget.',N'(Actual - Budget) / ABS(Budget)',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-009',N'Forecast Variance',N'FINANCE',N'Actual NOI less the latest forecast NOI for the same scope and months (the comparison is named in every response). Positive is favourable.',N'Actual NOI - Latest Forecast NOI',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-010',N'Revenue per Rentable Bed',N'FINANCE',N'Operating revenue for the period over the average rentable beds of the period (a period total, not a monthly rate).',N'Operating Revenue / Average Rentable Beds',N'CURRENCY',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-011',N'Expense per Rentable Bed',N'FINANCE',N'Operating expenses for the period over the average rentable beds of the period.',N'Operating Expenses / Average Rentable Beds',N'CURRENCY',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-012',N'NOI per Rentable Bed',N'FINANCE',N'NOI for the period over the average rentable beds of the period.',N'NOI / Average Rentable Beds',N'CURRENCY',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-013',N'Controllable Expense per Bed',N'FINANCE',N'Controllable operating expenses (accounts the approved mapping marks controllable) over the average rentable beds of the period.',N'Controllable Operating Expenses / Average Rentable Beds',N'CURRENCY',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-007',N'Accounts Receivable Balance',N'FINANCE',N'Open receivable balance at the latest snapshot on or before the as-of date, summed over the properties in scope. Aggregates only.',N'SUM(OpenBalance) at each property''s latest snapshot',N'CURRENCY',N'SEMI_ADDITIVE_SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-008',N'Aged Receivables',N'FINANCE',N'Open receivable balance by age bucket (current, 1-30, 31-60, 61-90, 90+ days) at the latest snapshot. Aggregates only.',N'SUM(OpenBalance) by AgingBucketCode at each property''s latest snapshot',N'CURRENCY',N'SEMI_ADDITIVE_SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-010',N'Delinquent Balance Rate',N'FINANCE',N'Receivables 31 or more days past due as a share of the open receivable balance (the denominator is shown).',N'Open balance in buckets 31_60, 61_90 and 90_PLUS / Open balance in all buckets',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-014',N'Expense Run Rate',N'FINANCE',N'Operating expenses projected for the months left in the calendar year: the average monthly operating expenses of the last 3 months of the period, times the months remaining after the period ends. A simple average with no seasonality adjustment.',N'(Operating expenses of the last 3 months / 3) x Months remaining in the calendar year',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-016',N'Forecast Accuracy (WAPE)',N'FINANCE',N'Weighted absolute percentage error of the latest forecast NOI against actual NOI, over the closed property-months that have both. The forecast is the latest version, not one frozen 30, 60 or 90 days before period end.',N'SUM(ABS(Actual NOI - Forecast NOI)) / SUM(ABS(Actual NOI))',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-017',N'Forecast Bias',N'FINANCE',N'Signed forecast error as a share of actual NOI, on the same property-months as forecast accuracy. Positive means the forecast was above actual; negative means below.',N'SUM(Forecast NOI - Actual NOI) / SUM(ABS(Actual NOI))',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FIN-018',N'Actualized Forecast Share',N'FINANCE',N'Share of the months in the period that have a forecast whose actual NOI is closed. Status metadata decides: a month is actualized only when its period is closed or restated and it has ledger lines.',N'Months with a forecast and closed actuals / Months with a forecast',N'PERCENT',N'RATIO_OF_SUMS',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-001',N'NOI Growth',N'ASSET',N'Growth in NOI against the same months a year earlier, over the same-store cohort: the properties with a NOI in both periods. Not adjusted for ownership share or acquisitions.',N'(Sum of current NOI - Sum of prior-year NOI) / ABS(Sum of prior-year NOI)',N'PERCENT',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-002',N'Underwriting NOI Variance',N'ASSET',N'Actual NOI less the original underwriting NOI for the same properties and months. A reforecast underwriting version is kept separate and never replaces the original. Positive is favourable.',N'Sum of actual NOI - Sum of original underwriting NOI',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-003',N'Asset Plan Milestone Completion',N'ASSET',N'Share of the asset plan milestones due in the period that were completed on or before the as-of date. A milestone count is not a measure of benefit realized.',N'Milestones completed / Milestones due in the period',N'PERCENT',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-004',N'Return on Capital Improvement',N'ASSET',N'Measured annual NOI benefit of completed capital projects over the capital invested in them. A measured association, not a proven cause.',N'Sum of (Measured annual NOI - Baseline annual NOI) / Sum of invested capital',N'PERCENT',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-005',N'Implied Capitalization Rate',N'ASSET',N'Trailing twelve months NOI over the latest value estimate. The estimate is an internal figure, not an appraisal.',N'Sum of trailing twelve months NOI / Sum of latest value estimates',N'PERCENT',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'AST-006',N'Debt Service Coverage Ratio (DSCR)',N'ASSET',N'Net operating cash flow (NOI less the replacement reserve) over debt service (interest and principal), for the months with a loan. A property with no debt has no ratio.',N'Sum of (NOI - Replacement reserve) / Sum of debt service',N'RATIO',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-001',N'Open Work Orders',N'FACILITIES',N'Count of distinct work orders open at the as-of date: opened on or before it, not cancelled and not completed on or before it. A work order is one row, never an event row.',N'COUNT(DISTINCT WorkOrderKey) where opened <= as-of and not cancelled and (no completion or completion > as-of)',N'COUNT',N'SEMI_ADDITIVE_SUM',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-002',N'Work Order Backlog Age',N'FACILITIES',N'Average age in days of the open work orders at the as-of date (as-of date less opened date), with the count older than the SLA target for its priority shown beside it.',N'SUM(AsOf - OpenedDate) / Open Work Orders',N'DAYS',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-003',N'Work Order SLA Compliance',N'FACILITIES',N'Share of work orders completed in the period that were completed within the target days for their priority (starting values, untuned). Open work orders already past their target are reported separately and never dropped.',N'On-time completed work orders / Completed work orders',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-004',N'Average Work Order Resolution Time',N'FACILITIES',N'Average days from opened date to completion date for the work orders completed in the period (an average; a median needs row-level data).',N'SUM(CompletedDate - OpenedDate) / Completed work orders',N'DAYS',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-006',N'Turn Cycle Time',N'FACILITIES',N'Average days from turn start to ready date for the unit turns that became ready in the period. The median and 90th percentile are reported beside it.',N'SUM(ReadyDate - TurnStartDate) / Ready turns',N'DAYS',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-007',N'Turn Cost per Unit / Bed',N'FACILITIES',N'Directly attributed turn cost per unit turned, for the unit turns that became ready in the period. Units are the grain; a per-bed cost is a separate measure and is not built.',N'SUM(TurnCost) / Ready turns',N'CURRENCY',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MNT-008',N'Ready-by-Date Rate',N'FACILITIES',N'Share of the unit turns that became ready in the period that were ready on or before their required-ready date. Turns still open past their required date are reported separately.',N'Turns ready on or before RequiredReadyDate / Ready turns',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-012',N'Future Availability Exposure',N'OCCUPANCY',N'Units whose turn is not yet ready and whose required-ready date has passed or falls within the exposure horizon (starting value, untuned), with the beds they hold. A forecast of readiness, not of leasing: it does not net lease commitments.',N'COUNT(open turns where RequiredReadyDate <= as-of + horizon)',N'COUNT',N'SEMI_ADDITIVE_SUM',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MKT-001',N'Marketing Spend',N'MARKETING',N'Marketing spend dated in the period, in one currency, for the scope.',N'SUM(SpendAmount)',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'MARKETING',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MKT-002',N'Cost per Lead',N'MARKETING',N'Spend over the unique prospects first inquiring in the period (cost per unique prospect). The inquiry events are shown beside it; the denominator is always named.',N'Marketing Spend / Unique prospects',N'CURRENCY',N'RATIO_OF_SUMS',N'MARKETING',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MKT-003',N'Cost per Application',N'MARKETING',N'Spend over the applications created in the period by prospects of the channel (first-source attribution).',N'Marketing Spend / Applications created',N'CURRENCY',N'RATIO_OF_SUMS',N'MARKETING',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MKT-004',N'Cost per Executed Lease',N'MARKETING',N'Spend over the executed lease agreements that came from the applications created in the period (first-source attribution, not lagged). Cost per leased bed is a separate measure and is not built.',N'Marketing Spend / Executed lease agreements',N'CURRENCY',N'RATIO_OF_SUMS',N'MARKETING',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'MKT-005',N'Channel Lead-to-Lease Conversion',N'MARKETING',N'Executed lease agreements over the unique prospects first inquiring in the period, per channel and overall. A period cohort that is not windowed: recent prospects have had little time to convert.',N'Executed lease agreements / Unique prospects',N'PERCENT',N'RATIO_OF_SUMS',N'MARKETING',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'DEV-001',N'Project Cost Variance',N'DEVELOPMENT',N'Forecast at completion less the approved baseline budget, for the capital projects in scope. Forecast at completion is the spent cost plus the approved commitments; pending change requests are shown beside it and never counted as approved. There is no estimate-to-complete source, so it is a floor, not a forecast of the final cost.',N'SUM(Spent + Approved commitments) - SUM(Approved budget)',N'CURRENCY',N'SUM',N'DEVELOPMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'P3-001',N'Partnership Obligation Completion',N'PARTNERSHIP',N'Share of the partnership obligations due in the period, and on or before the as-of date, that are complete: both the work and its evidence are complete or accepted. Finished work without its evidence does not count.',N'Complete obligations due / All obligations due',N'PERCENT',N'RATIO_OF_SUMS',N'PARTNERSHIPS',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'INV-002',N'Capital Contributed Share',N'INVESTOR',N'Share of the committed capital that has been contributed, from the latest commitment snapshot on or before the as-of date. A vehicle with no snapshot has no value.',N'Contributed capital / Committed capital',N'PERCENT',N'RATIO_OF_SUMS',N'INVESTOR',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'INV-003',N'Distributions to Paid-In Capital',N'INVESTOR',N'Distributions (income and return of capital) dated on or before the as-of date, as a share of the contributed capital. A realised measure only: it says nothing of the value still held.',N'Distributions to date / Contributed capital',N'PERCENT',N'RATIO_OF_SUMS',N'INVESTOR',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEG-001',N'Legal Obligation Completion',N'LEGAL',N'Share of the register obligations due on or before the as-of date that are complete: both the work and its evidence are complete or accepted. The register holds dates, owners and statuses only, never document content or legal interpretation.',N'Complete obligations due to date / All obligations due to date',N'PERCENT',N'RATIO_OF_SUMS',N'LEGAL',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'EXP-002',N'Actual Plus Remaining Commitment',N'EXPENSES',N'Invoices received this calendar year up to the as-of date, plus purchase orders raised this year with no invoice yet. An order is counted once: as its invoice when there is one, otherwise as the commitment. One currency per answer.',N'Invoiced amount + Amount of open purchase orders',N'CURRENCY',N'SUM',N'PROCUREMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'EXP-003',N'Vendor Spend Concentration',N'EXPENSES',N'Share of the actual work-order cost completed in the period that sits with the top three vendors (starting value, untuned). Spend is the actual cost of completed work orders with a vendor, the only place a vendor is recorded against cost; purchase orders and invoices are not in the data. One currency per answer.',N'Spend with the top 3 vendors / Spend with all vendors',N'PERCENT',N'RATIO_OF_SUMS',N'PROCUREMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'EXP-006',N'Utility Cost per Rentable Bed',N'EXPENSES',N'Utilities expense (approved operating-expense accounts in the utilities category) per rentable bed per month, for the closed or restated months in the period. Rentable bed-months come from the monthly operating snapshots. Meter consumption is not in the data.',N'Utilities actual expense / Rentable bed-months',N'CURRENCY',N'RATIO_OF_SUMS',N'PROCUREMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'EXP-008',N'Controllable Expense Variance',N'EXPENSES',N'Actual controllable operating expense less the approved budget for it, over that budget, for the closed or restated months in the period. Positive means over budget, which is unfavourable for an expense.',N'(Controllable actual - Controllable budget) / Controllable budget',N'PERCENT',N'RATIO_OF_SUMS',N'PROCUREMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'EXP-010',N'Vendor SLA Compliance',N'EXPENSES',N'Share of the work orders completed in the period by vendors that were completed within the target days for their priority (starting values shared with MNT-003, untuned). Work orders with no vendor are not in it.',N'On-time vendor work orders / Completed vendor work orders',N'PERCENT',N'RATIO_OF_SUMS',N'PROCUREMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'ENT-001',N'Exception Exposure',N'ENTERPRISE',N'Sum of the estimated exposure on exceptions open at the as-of date (open or in progress) that carry an estimate, in the property''s currency. Exceptions with no estimate are counted apart, not valued at 0. Overlap between exceptions is not detected, so the sum is an upper bound.',N'SUM(EstimatedExposure) of open exceptions with an estimate',N'CURRENCY',N'SUM',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'ENT-002',N'Action Overdue Rate',N'ENTERPRISE',N'Share of the open actions that have a due date that are past it. Open means open, in progress or blocked; cancelled and completed actions are out. Count and rate are both shown.',N'Open actions past due date / Open actions with a due date',N'PERCENT',N'RATIO_OF_SUMS',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'ENT-003',N'Time to Acknowledge Exception',N'ENTERPRISE',N'Average calendar hours from an exception being detected to its first status change (the first response, taken from the audit trail), for exceptions detected in the period. An exception nobody has touched is not in the average. Calendar time only.',N'SUM(first status change - detected) / 60 / Exceptions with a response',N'HOURS',N'RATIO_OF_SUMS',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'ENT-004',N'Time to Resolve Exception',N'ENTERPRISE',N'Average calendar hours from an exception being detected to its resolution, for exceptions resolved in the period. A reopened exception counts only for its latest resolution. A median needs row-level data and is not built.',N'SUM(resolved - detected) / 60 / Resolved exceptions',N'HOURS',N'RATIO_OF_SUMS',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-008',N'Notice / Expected Vacancy Beds',N'OCCUPANCY',N'Beds on executed, non-cancelled leases that end within the horizon after the as-of date (starting value 60 days, untuned). This is projected lease expiration only: the data holds no move-out notices, so a confirmed notice is not separated from it, and a renewal is not netted off.',N'SUM(allocated beds) of leases with an end date after the as-of date and within the horizon',N'COUNT',N'SEMI_ADDITIVE_SUM',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-010',N'Unit / Bed Readiness Rate',N'OCCUPANCY',N'Share of the beds in unit turns that were due to be ready in the period that were ready on or before the required-ready date. Bed grain (unit bed capacity); the denominator is the scheduled readiness population, not all inventory. Differs from MNT-008, which is by units that became ready in the period.',N'Beds ready on or before the required date / Beds due to be ready',N'PERCENT',N'RATIO_OF_SUMS',N'PROPERTY_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-011',N'Average Days to Ready',N'OCCUPANCY',N'Average calendar days from turn start to ready date for the unit turns that became ready in the period. The same calculation as MNT-006, published under this code so occupancy views can cite it.',N'SUM(ReadyDate - TurnStartDate) / Ready turns',N'DAYS',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'OCC-013',N'Inventory Utilization',N'OCCUPANCY',N'Occupied rentable beds over rentable beds, summed across the monthly operating snapshots dated in the period. Monthly snapshots stand in for bed-days, so this is occupied bed-months over rentable bed-months, not a daily count.',N'SUM(physically occupied beds) / SUM(rentable beds) over the snapshots in the period',N'PERCENT',N'RATIO_OF_SUMS',N'ASSET_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-014',N'Open Application Age',N'LEASING',N'Average calendar days since the latest stage event of the applications still open at the as-of date (created on or before it, not decided or ended on or before it). The count older than the aging threshold (starting value 30 days, untuned) is shown beside it. Calendar days only; no pause policy is recorded.',N'SUM(AsOf - latest stage event date) / Open applications',N'DAYS',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-019',N'Lead Response Time',N'LEASING',N'Average elapsed calendar hours from an inquiry to its first recorded response, for inquiry events dated in the period. The median and 90th percentile (in minutes) are shown beside it. Business-hours variants are not built: the source records calendar minutes only.',N'SUM(response minutes) / 60 / Inquiries with a response',N'HOURS',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-020',N'Lead-to-Lease Conversion',N'LEASING',N'Share of the prospects whose lead window (120 days from first inquiry, untuned) ended in the period that executed a non-cancelled lease within the window. An end-to-end cohort measure, not the product of the stage rates. Prospects still inside their window are counted apart and never treated as lost.',N'Distinct mature prospects with a lease executed within the window / Distinct mature prospects',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-001',N'Renewal-Eligible Beds',N'RENEWALS',N'Beds in the property''s latest renewal cohort that meet the renewal eligibility rules, from the cohort snapshot on or before the as-of date. Bed grain; the cohort is the latest one per property.',N'EligibleBeds at the latest cohort snapshot on or before the as-of date',N'COUNT',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-002',N'Renewal Offers Issued',N'RENEWALS',N'Eligible beds with a renewal offer sent, from the latest cohort snapshot. Bed grain.',N'OffersSentBeds at the latest cohort snapshot on or before the as-of date',N'COUNT',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-003',N'Renewal Accepted Beds',N'RENEWALS',N'Eligible beds whose renewal offer was accepted, from the latest cohort snapshot. Accepted is not executed.',N'AcceptedBeds at the latest cohort snapshot on or before the as-of date',N'COUNT',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-004',N'Executed Renewal Beds',N'RENEWALS',N'Eligible beds covered by an executed renewal agreement, from the latest cohort snapshot. Bed grain.',N'ExecutedRenewalBeds at the latest cohort snapshot on or before the as-of date',N'COUNT',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-005',N'Renewal Conversion Rate',N'RENEWALS',N'Share of the eligible bed cohort converted to executed renewals. Pending beds stay pending, not declined. PROVISIONAL while any cohort in scope has not passed its maturity window (REN-009).',N'Executed renewal beds / Renewal-eligible beds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-006',N'Renewal Offer Rate',N'RENEWALS',N'Share of the eligible beds that have been issued a renewal offer as of the cohort snapshot.',N'Eligible beds offered / Renewal-eligible beds',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REN-009',N'Renewal Cohort Maturity',N'RENEWALS',N'Share of the property cohorts in scope that have passed the maturity window (starting value 90 days, untuned) since their latest snapshot. It decides whether a conversion rate is certified or provisional.',N'Mature cohorts / Cohorts',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-016',N'Average Contractual Monthly Rent per Leased Bed',N'LEASING',N'Contractual monthly rent of the leases in force at the as-of date over the beds they allocate: executed on or before the as-of date, not cancelled, running on it. A unit lease carries the unit''s rent and its allocated beds. One currency per answer.',N'Sum of monthly contractual rent of in-force leases / Sum of allocated beds of in-force leases',N'CURRENCY',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-017',N'Effective Rent per Bed-Month',N'LEASING',N'Scheduled base rent less the concessions scheduled in the same period, over the lease bed-months of the base-rent charges in the period. Fees and utilities are excluded; kept separate from recognised revenue. One-time concessions are measured in the month they are scheduled, not amortised.',N'(Scheduled base rent - Scheduled concessions) / Lease bed-months',N'CURRENCY',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'LEA-018',N'Concession Rate',N'LEASING',N'Concessions scheduled in the period relative to the scheduled base rent of the same period. One-time credits are measured in their scheduled month, not amortised across the lease term.',N'Scheduled concessions / Scheduled base rent',N'PERCENT',N'RATIO_OF_SUMS',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-001',N'Contractual Scheduled Rent',N'REVENUE',N'Scheduled base rent of the leases executed by the as-of date and not cancelled, for charges dated in the period, in one currency. Contractual, not recognised revenue.',N'SUM(base-rent charge amount)',N'CURRENCY',N'SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-002',N'Scheduled Concessions',N'REVENUE',N'Concession charges scheduled in the period for the leases executed by the as-of date and not cancelled, in one currency, shown as a positive amount.',N'SUM(concession charge amount)',N'CURRENCY',N'SUM',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'REV-003',N'Effective Contractual Rent',N'REVENUE',N'Scheduled contractual rent less scheduled concessions for the period, in one currency. Contractual, not recognised revenue (REV-004 is the ledger measure).',N'Contractual scheduled rent - Scheduled concessions',N'CURRENCY',N'SUM_OF_DIFFERENCE',N'FINANCE',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'DEV-002',N'Project Schedule Variance',N'DEVELOPMENT',N'The largest slip, in calendar days, across a project''s critical milestones: the actual date (or the current forecast date while the milestone is open) less the baseline date. Positive means late. Across projects, the worst project is shown, with the projects past the at-risk threshold counted beside it.',N'MAX over critical milestones of (ActualDate or ForecastDate) - BaselineDate',N'DAYS',N'WORST_CASE_MAX',N'DEVELOPMENT',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FCT-001',N'Leasing Pace Forecast',N'FORECAST',N'Forecast net leased beds at term start for the next term with a pace snapshot, from the latest milestone: this term''s net leased beds scaled by how much earlier terms grew from the same milestone to term start. The range is the lowest to the highest of the earlier terms'' implied results. A baseline until a version of it is published; it is not a fitted model.',N'Current net leased beds x (SUM earlier terms'' beds at term start / SUM earlier terms'' beds at the same milestone)',N'BEDS',N'SEMI_ADDITIVE_SUM',N'LEASING_MANAGER',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FCT-002',N'Occupancy Forecast',N'FORECAST',N'Forecast physical occupancy of rentable beds for each of the coming months: the same month a year earlier plus the change in occupancy between the latest month and the same month a year before it, held between 0% and 100%. The range is the largest miss of the same method at that horizon in the past. A baseline until a version of it is published.',N'Occupancy(month - 12) + (Occupancy(latest) - Occupancy(latest - 12)); occupancy = SUM occupied beds / SUM rentable beds',N'PERCENT',N'RATIO_OF_SUMS',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'FCT-003',N'Forecast Backtest Error (WAPE)',N'FORECAST',N'How far a baseline would have missed in the past: the sum of absolute differences between what the method predicted from earlier data and what happened, over the sum of what happened. Bias, the signed version, is shown beside it. For a published version the same measure is taken against actuals once they exist (the forecast accuracy report).',N'SUM(|predicted - actual|) / SUM(actual)',N'PERCENT',N'RATIO_OF_SUMS',N'COO',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-001',N'Crew Job Acceptance Time',N'FACILITIES',N'Average hours from a Campus Crew job being offered to the company accepting it, over accepted jobs.',N'SUM(accepted at - offered at) in hours / Accepted jobs',N'HOURS',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-002',N'Crew Decline Rate',N'FACILITIES',N'Share of Campus Crew offers the company answered that it declined.',N'Declined offers / (Accepted offers + Declined offers)',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-003',N'Crew First-Time Fix',N'FACILITIES',N'Share of Campus Crew jobs the property has closed that were accepted without being sent back for rework.',N'Accepted jobs with no rework round / Jobs closed (accepted or rejected)',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-004',N'Crew Rework Rate',N'FACILITIES',N'Share of Campus Crew jobs the property has reviewed that were sent back at least once.',N'Jobs with at least one rework round / Jobs reviewed',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-005',N'Crew Late Finish Rate',N'FACILITIES',N'Share of handed-over Campus Crew visits finished after the day they were booked for. The booked day is the window, not a contract term.',N'Visits completed after the window date / Visits handed over',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-006',N'Crew Evidence Completeness',N'FACILITIES',N'Share of handed-over Campus Crew visits with every checklist item ticked and at least one before and one after sample picture.',N'Complete visits / Visits handed over',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0'),
        (N'CRW-007',N'Crew Compliance Expiry',N'FACILITIES',N'Share of Campus Crew company documents that have ended or end within 30 days (untuned).',N'Documents ending within 30 days of the as-of date / Documents on file',N'PERCENT',N'RATIO_OF_SUMS',N'FACILITIES',N'SYNTHETIC_CERTIFIED',N'1.0');
  /* Governance (Phase 16 part C). The data is synthetic and static, so every dataset gets the monthly class: a daily class would show it overdue for ever. */
  UPDATE ops.MetricDefinition SET LastReviewedOn='2026-12-01' WHERE CertificationStatusCode=N'SYNTHETIC_CERTIFIED';
  INSERT INTO ops.FreshnessClass(ClassCode,ClassName,MaxAgeHours) VALUES
   (N'DAILY',N'Daily feed',36),(N'WEEKLY',N'Weekly feed',192),(N'MONTHLY',N'Monthly feed',840),(N'REFERENCE',N'Reference data',8760);
  INSERT INTO ops.DatasetGovernance(DatasetCode,BusinessOwnerRoleCode,DataStewardRoleCode,TechnicalCustodianRoleCode,FreshnessClassKey)
  SELECT v.DatasetCode,v.Owner,N'DATA_STEWARD',N'DATA_ENGINEERING',c.FreshnessClassKey
  FROM(VALUES(N'PROPERTY_MASTER',N'COO',N'REFERENCE'),(N'INVENTORY',N'PROPERTY_MANAGER',N'MONTHLY'),(N'LEASING',N'LEASING_MANAGER',N'MONTHLY'),
              (N'LEASING_FUNNEL',N'LEASING_MANAGER',N'MONTHLY'),(N'FINANCIAL_ACTUALS',N'FINANCE',N'MONTHLY'),(N'BUDGET_FORECAST',N'FINANCE',N'MONTHLY'),
              (N'FACILITIES',N'OPERATIONS',N'MONTHLY'),(N'MARKETING',N'MARKETING',N'MONTHLY'),(N'DEVELOPMENT',N'DEVELOPMENT',N'MONTHLY'),
              (N'PARTNERSHIPS',N'PARTNERSHIPS',N'MONTHLY'),(N'OWNERSHIP',N'INVESTOR_RELATIONS',N'MONTHLY'),(N'LEGAL',N'LEGAL',N'MONTHLY'))v(DatasetCode,Owner,ClassCode)
  JOIN ops.FreshnessClass c ON c.ClassCode=v.ClassCode;
  INSERT INTO ops.Assumption(AssumptionCode,AreaCode,Statement,SourceDocument,OwnerRoleCode,ReviewedOn) VALUES
   (N'ASM-001',N'DATA',N'Every property, university, person, figure and user is synthetic. Nothing is real data or a statement about a real company.',N'docs/03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md',N'COO','2026-12-01'),
   (N'ASM-002',N'FACILITIES',N'Work order target days by priority are 1 (critical), 3 (high), 7 (medium) and 14 (low). Untuned starting values.',N'docs/kpi-fixtures, section 14',N'OPERATIONS',NULL),
   (N'ASM-003',N'LEASING',N'The leasing windows (cancellation cohort and funnel stage windows) are starting values, named constants in LeasingParameters.',N'docs/kpi-fixtures, section 12',N'LEASING_MANAGER',NULL),
   (N'ASM-004',N'FINANCE',N'A balance 31 or more days past due is delinquent (REV-010). The bucket boundaries are a starting value.',N'docs/kpi-fixtures, section 13',N'FINANCE',NULL),
   (N'ASM-005',N'FINANCE',N'An account counts toward NOI only through an approved, effective-dated account mapping; an unmapped account makes the result provisional.',N'docs/02_KPI_and_Financial_Calculation_Dictionary.md',N'FINANCE','2026-12-01'),
   (N'ASM-006',N'MARKETING',N'Marketing attribution is first-source: the first recorded channel gets the lead. Multi-touch attribution is not modelled.',N'docs/kpi-fixtures, section 14',N'MARKETING',NULL),
   (N'ASM-007',N'EXPENSES',N'Vendor spend is the actual cost of completed work orders, the only place a vendor is recorded against cost.',N'docs/kpi-fixtures, section 22',N'FINANCE',NULL),
   (N'ASM-008',N'FORECAST',N'Baseline forecasts are pace-ratio and seasonal-drift projections with backtests. They are baselines, not predictions of record.',N'docs/phase-13-15-plan.md',N'FINANCE',NULL),
   (N'ASM-009',N'ASSET',N'Underwriting NOI, valuations, debt service and project benefits are synthetic best-guess data.',N'docs/kpi-fixtures, section 13c',N'ASSET_MANAGER',NULL),
   (N'ASM-010',N'EXCEPTIONS',N'Exception rule thresholds are untuned starting values. One exception per rule, property and month.',N'docs/requirements-closeout-plan.md',N'COO',NULL),
   (N'ASM-011',N'DATA',N'A dataset feed problem is a demonstration an administrator starts; a partial load keeps 60 percent of the rows.',N'docs/phase-13-15-plan.md',N'DATA_STEWARD','2026-12-01'),
   (N'ASM-012',N'PORTFOLIO',N'Sixteen properties, 11,000 beds, nine campuses and four regions are the canonical synthetic enterprise.',N'docs/03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md',N'COO','2026-12-01');
  INSERT INTO ops.GlossaryTerm(Term,Definition,MetricCode,Synonyms) VALUES
   (N'Bed',N'The unit of inventory: one person''s place in a unit, room or apartment. Occupancy is counted in beds, not units.',N'OCC-001',N'space;bedspace'),
   (N'Rentable bed',N'A bed counted as available to lease under the inventory policy at the snapshot date.',N'OCC-002',N'leasable bed'),
   (N'Offline bed',N'A bed excluded from rentable inventory for an approved reason, such as renovation.',N'OCC-003',N'down bed;out of service bed'),
   (N'Physical occupancy',N'Beds physically occupied as a share of rentable beds, a ratio of sums.',N'OCC-005',N'occupancy;physical occ'),
   (N'Leased occupancy',N'Beds leased as a share of rentable beds, whether or not the resident has moved in.',N'OCC-004',N'leased occ'),
   (N'Preleasing',N'Net leased beds for a future term as a share of the property''s target beds.',N'OCC-006',N'pre-leasing;prelease'),
   (N'Net leased beds',N'Gross leased beds less cancelled leased beds.',N'LEA-009',N'net leases'),
   (N'Leasing pace',N'Net leased beds at a number of days before term start, compared with target and with the same day last year.',N'LEA-010',N'pace;pre-lease pace'),
   (N'Target attainment',N'Net leased beds as a share of the target beds at the same point in the leasing cycle.',N'LEA-011',N'attainment'),
   (N'Cancellation rate',N'Cancelled leased beds as a share of gross leased beds.',N'LEA-015',N'cancels'),
   (N'Renewal conversion',N'Leases renewed as a share of the leases that came up for renewal in the cohort.',N'REN-005',N'renewal rate;retention'),
   (N'NOI',N'Net operating income: operating revenue less operating expense, through approved account mappings.',N'FIN-003',N'net operating income'),
   (N'Delinquent balance',N'The part of the receivable balance 31 or more days past due.',N'REV-010',N'arrears;past due'),
   (N'Work order backlog',N'Work orders opened and not completed or cancelled at the as-of date.',N'MNT-001',N'open work orders;maintenance backlog'),
   (N'Unit turn',N'Preparing a unit between residents. A turn is ready when its beds can be leased.',N'MNT-006',N'turnover;make ready'),
   (N'Exception',N'A flagged condition that needs a person''s attention, raised by a rule or by a person, with severity and status.',NULL,N'alert;flag'),
   (N'Action',N'A task with an owner, due date and status, often raised for an exception.',NULL,N'task;follow-up'),
   (N'Certified metric',N'A metric whose calculation has passed its hand-calculated fixture. Certified here means certified for the synthetic demonstration.',NULL,N'approved metric'),
   (N'Provisional',N'A figure that may change: an unmapped account or an unclosed month is behind it.',NULL,N'preliminary'),
   (N'Stale',N'A dataset that did not arrive in its expected window. Dashboards say so and hold back current-period interpretation.',NULL,N'late data'),
   (N'Exposure',N'The estimated amount at risk on an exception. Overlap between exceptions is not detected, so a sum is an upper bound.',N'ENT-001',N'at risk amount'),
   (N'Baseline forecast',N'A transparent projection from history with a backtest, labelled as a baseline. A published version is a reviewed snapshot of one.',N'FCT-001',N'forecast');
  INSERT INTO dw.MappingEntry(MappingTypeCode,SourceCode,SourceValue,TargetCode,EffectiveStartDate) VALUES
   (N'STATUS',N'SYN-LEASE',N'ACTIVE',N'EXECUTED','2024-01-01'),(N'STATUS',N'SYN-LEASE',N'VOID',N'CANCELLED','2024-01-01'),
   (N'STATUS',N'SYN-MAINT',N'DONE',N'COMPLETED','2024-01-01'),(N'STATUS',N'SYN-MAINT',N'WAITING',N'ON_HOLD','2024-01-01'),
   (N'CAMPAIGN',N'SYN-MKT',N'GOOGLE_SEARCH',N'PAID_SEARCH','2024-01-01'),(N'CAMPAIGN',N'SYN-MKT',N'FB_ADS',N'PAID_SOCIAL','2024-01-01'),
   (N'VENDOR',N'SYN-MAINT',N'ACME-HVAC',N'VENDOR-HVAC-01','2024-01-01'),
   (N'PROPERTY',N'SYN-PMS',N'LEGACY-W004',N'W-004','2024-01-01');
  INSERT INTO app.SavedView(AppUserKey,ViewCode,ViewName,ModuleCode,FilterJson,IsShared)
  SELECT AppUserKey,N'LEASING-EAST-PACE',N'East Region Leasing Pace',N'LEASING',N'{"regionCode":"EAST","academicYearCode":"2026-27","termType":"FALL"}',1
  FROM app.AppUser WHERE ExternalSubject=N'demo.analyst';
  INSERT INTO app.SavedView(AppUserKey,ViewCode,ViewName,ModuleCode,FilterJson,IsShared)
  SELECT AppUserKey,N'FINANCE-NOI-WATCH',N'NOI Watchlist',N'FINANCE',N'{"metric":"FIN-003","severity":["HIGH","MEDIUM"]}',0
  FROM app.AppUser WHERE ExternalSubject=N'demo.cfo';
  DROP TABLE #CalTurn; DROP TABLE #CalLead; DROP TABLE #PropCum; DROP TABLE #Prof;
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
SET NOEXEC OFF;
GO
