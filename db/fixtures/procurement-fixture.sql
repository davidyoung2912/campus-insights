/*
Campus Insights - vendor spend SQL fixture check (db/fixtures/procurement-fixture.sql)

Phase 12.5 part D. Proves that sem.fnVendorSpend returns the hand-calculated figures in docs/kpi-fixtures.md section 22. Run it AFTER db/01-schema.sql and
db/seed/01-synthetic-seed.sql (it needs the USD currency), inside the CampusInsights database.

What it does: inserts one fictional property (FX-V), two fictional vendors and seven work orders; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is
kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06, period 2026-09-07 to 2026-12-06,  Expect: every Result column says PASS (a final summary row says how many FAIL).
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_NAME() <> N'CampusInsights'
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
IF OBJECT_ID(N'sem.fnVendorSpend',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnVendorSpend does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-V') RAISERROR(N'FX-V fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXV-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXV-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXV-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXV-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-V',N'FX-V fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimVendor(VendorCode,VendorName,VendorCategoryCode) VALUES(N'FXV-A',N'Fixture Vendor A',N'PLUMBING'),(N'FXV-B',N'Fixture Vendor B',N'HVAC');
 DECLARE @va BIGINT=(SELECT VendorKey FROM dw.DimVendor WHERE VendorCode=N'FXV-A'),@vb BIGINT=(SELECT VendorKey FROM dw.DimVendor WHERE VendorCode=N'FXV-B');

 /* Work orders. A: W1 high completed in 2 days (on time, target 3), W2 medium completed in 11 days (late, target 7). B: W3 low completed in 9 days (on time, target 14). W4 has no vendor; W5 is completed
    after the as-of date, W6 is still open and W7 was completed before the period: none of them count. */
 INSERT INTO dw.FactWorkOrder(WorkOrderCode,PropertyKey,VendorKey,OpenedDateKey,CompletedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,ActualCost,Summary)
 SELECT v.Code,@p,CASE v.Vendor WHEN 'A' THEN @va WHEN 'B' THEN @vb ELSE NULL END,o.DateKey,c.DateKey,N'GENERAL',v.Priority,v.Status,100,v.Cost,N'Fixture work order'
 FROM(VALUES(N'FXV-W1','A','HIGH',N'COMPLETED','2026-11-01','2026-11-03',1000),(N'FXV-W2','A','MEDIUM',N'COMPLETED','2026-11-01','2026-11-12',500),(N'FXV-W3','B','LOW',N'COMPLETED','2026-10-01','2026-10-10',250),
            (N'FXV-W4',NULL,'LOW',N'COMPLETED','2026-11-01','2026-11-02',9999),(N'FXV-W5','A','LOW',N'COMPLETED','2026-12-03','2026-12-08',9999),(N'FXV-W6','A','LOW',N'OPEN','2026-11-20',NULL,NULL),
            (N'FXV-W7','A','LOW',N'COMPLETED','2026-07-20','2026-08-01',9999))v(Code,Vendor,Priority,Status,Opened,Completed,Cost)
 JOIN dw.DimDate o ON o.DateValue=CONVERT(date,v.Opened) LEFT JOIN dw.DimDate c ON c.DateValue=CONVERT(date,v.Completed);

 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor A completed 2',2,CompletedCount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor A on time 1',1,OnTimeCount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor A spend 1,500 (later, open, earlier and vendor-less work excluded)',1500,SpendAmount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor B completed 1',1,CompletedCount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-B';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor B on time 1',1,OnTimeCount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-B';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Vendor B spend 250',250,SpendAmount,N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p AND VendorCode=N'FXV-B';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Only the two vendors appear for the property',2,COUNT(*),N'' FROM sem.fnVendorSpend(@From,@AsOf,@AsOf,1,3,7,14) WHERE PropertyKey=@p;

 ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 INSERT INTO @R(CheckName,Expected,Actual,Result) VALUES(N'SCRIPT ERROR: '+ERROR_MESSAGE(),0,1,N'FAIL');
END CATCH;

UPDATE @R SET Result=CASE WHEN Result=N'FAIL' THEN N'FAIL' WHEN (Expected IS NULL AND Actual IS NULL) OR Expected=Actual THEN N'PASS' ELSE N'FAIL' END;
SELECT Seq,CheckName,Expected,Actual,Result FROM @R ORDER BY Seq;
SELECT N'SUMMARY' CheckName,COUNT(*) Checks,SUM(CASE WHEN Result=N'PASS' THEN 1 ELSE 0 END) Passed,SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END) Failed,
 CASE WHEN SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM @R;
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-V') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
