/*
Campus Insights - OCC-001..007 SQL fixture check (db/fixtures/occupancy-fixture.sql)

Phase 3a. Proves that sem.fnOccupancyInventoryAsOf and sem.fnPreleasingAsOf return the hand-calculated counts in docs/kpi-fixtures.md on a real SQL Server.
Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows and the USD currency), inside the CampusInsights database.

What it does: inserts five fictional properties (codes FX-S, FX-A, FX-W, FX-Z, FX-N) with their own region, market, university, campus, academic year, term,
operating snapshots and pace snapshots; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so
nothing it inserts is kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

Expect: every Result column says PASS (the last result set is the list; a final summary row says how many FAIL).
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
IF OBJECT_ID(N'sem.fnOccupancyInventoryAsOf',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnOccupancyInventoryAsOf does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(120) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @Inv TABLE(PropertyCode NVARCHAR(30),SnapshotDate DATE,Total INT,Rentable INT,Offline INT,Phys INT,Leased INT,Avail INT);
DECLARE @Pre TABLE(PropertyCode NVARCHAR(30),TermStart DATE,PaceDate DATE,Net INT,Gross INT,Rentable INT);
DECLARE @AsOf DATE='2026-10-31';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode LIKE N'FX-%') RAISERROR(N'FX- fixture properties already exist; remove them first. Nothing was changed.',16,1);

 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FX-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FX-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FX-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FX-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate) VALUES(N'FX-2027-28',N'Fixture 2027-28','2027-07-01','2028-06-30');
 DECLARE @yr BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,PaceAnchorDate)
 VALUES(N'FX-2027-FALL',N'Fixture Fall 2027-28',@yr,@cam,N'FALL','2027-08-20','2027-12-15','2027-08-20');
 DECLARE @term BIGINT=SCOPE_IDENTITY();

 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 SELECT v.Code,v.Code+N' fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',v.Total,v.Rentable
 FROM(VALUES(N'FX-S',500,500),(N'FX-A',800,800),(N'FX-W',300,270),(N'FX-Z',100,0),(N'FX-N',200,200))v(Code,Total,Rentable);

 /* docs/kpi-fixtures.md section 1: operating snapshots. FX-N has none. */
 INSERT INTO dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey,AcademicTermKey,TotalBedCapacity,RentableBeds,OfflineBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,ReadyVacantBeds)
 SELECT p.PropertyKey,d.DateKey,NULL,v.Total,v.Rentable,v.Offline,v.Phys,v.Leased,v.Avail,0
 FROM(VALUES(N'FX-S','2026-09-30',500,500,0,470,480,20),(N'FX-S','2026-10-31',500,500,0,485,490,10),(N'FX-S','2026-11-30',500,500,0,400,410,90),
            (N'FX-A','2026-10-31',800,800,0,740,760,40),(N'FX-W','2026-10-31',300,270,30,189,216,54),(N'FX-Z','2026-10-31',100,0,100,0,0,0))
     v(Code,SnapDate,Total,Rentable,Offline,Phys,Leased,Avail)
 JOIN dw.DimProperty p ON p.PropertyCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.SnapDate);

 /* docs/kpi-fixtures.md section 1: pace snapshots for the term. FX-N has none. */
 INSERT INTO dw.FactLeasingPaceSnapshot(PropertyKey,AcademicTermKey,SnapshotDateKey,DaysBeforeTermStart,TargetBeds,GrossLeasedBeds,CancelledBeds,NetLeasedBeds,LeadCount,ApplicationCount,ExecutedLeaseCount)
 SELECT p.PropertyKey,@term,d.DateKey,DATEDIFF(DAY,CONVERT(date,v.SnapDate),'2027-08-20'),400,v.Gross,v.Cancelled,v.Net,0,0,0
 FROM(VALUES(N'FX-S','2026-09-30',400,0,400),(N'FX-S','2026-10-31',460,10,450),(N'FX-S','2026-11-30',470,0,470),
            (N'FX-A','2026-10-31',570,10,560),(N'FX-W','2026-10-31',110,2,108),(N'FX-Z','2026-10-31',0,0,0))
     v(Code,SnapDate,Gross,Cancelled,Net)
 JOIN dw.DimProperty p ON p.PropertyCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.SnapDate);

 /* What the functions return, as of 2026-10-31. */
 INSERT INTO @Inv SELECT p.PropertyCode,i.SnapshotDate,i.TotalBedCapacity,i.RentableBeds,i.OfflineBeds,i.PhysicalOccupiedBeds,i.LeasedBeds,i.AvailableBeds
 FROM dw.DimProperty p JOIN sem.fnOccupancyInventoryAsOf(@AsOf) i ON i.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @Pre SELECT p.PropertyCode,l.TermStartDate,l.PaceSnapshotDate,l.NetLeasedBeds,l.GrossLeasedBeds,i.RentableBeds
 FROM dw.DimProperty p JOIN sem.fnPreleasingAsOf(@AsOf,@yr,N'FALL') l ON l.PropertyKey=p.PropertyKey
 LEFT JOIN sem.fnOccupancyInventoryAsOf(@AsOf) i ON i.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* 1. Property rows: the as-of date picks the latest snapshot on or before it (never the 2026-11-30 one). */
 INSERT INTO @R(CheckName,Expected,Actual,Result)
 SELECT N'Inventory row '+e.Code+N': total/rentable/offline/occupied/leased/available all match',1,CASE WHEN i.PropertyCode IS NOT NULL AND i.SnapshotDate=@AsOf AND i.Total=e.Total AND i.Rentable=e.Rentable
        AND i.Offline=e.Offline AND i.Phys=e.Phys AND i.Leased=e.Leased AND i.Avail=e.Avail THEN 1 ELSE 0 END,N''
 FROM(VALUES(N'FX-S',500,500,0,485,490,10),(N'FX-A',800,800,0,740,760,40),(N'FX-W',300,270,30,189,216,54),(N'FX-Z',100,0,100,0,0,0))e(Code,Total,Rentable,Offline,Phys,Leased,Avail)
 LEFT JOIN @Inv i ON i.PropertyCode=e.Code;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Inventory: FX-N (no snapshot) has no row, not a row of zeros',0,COUNT(*),N'' FROM @Inv WHERE PropertyCode=N'FX-N';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Inventory as of 2026-09-30: FX-S physical occupied is 470 (the older snapshot)',470,
   (SELECT i.PhysicalOccupiedBeds FROM dw.DimProperty p JOIN sem.fnOccupancyInventoryAsOf('2026-09-30') i ON i.PropertyKey=p.PropertyKey WHERE p.PropertyCode=N'FX-S'),N'';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Inventory as of 2026-09-30: FX-A has no row yet',0,
   (SELECT COUNT(*) FROM dw.DimProperty p JOIN sem.fnOccupancyInventoryAsOf('2026-09-30') i ON i.PropertyKey=p.PropertyKey WHERE p.PropertyCode=N'FX-A'),N'';

 /* 2. Bridge checks on every row: rentable + offline = total; stored available = rentable - leased (no held beds modelled). */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Bridge: rows where rentable + offline <> total',0,COUNT(*),N'' FROM @Inv WHERE Rentable+Offline<>Total;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Bridge: rows where stored available <> rentable - leased',0,COUNT(*),N'' FROM @Inv WHERE Avail<>Rentable-Leased;

 /* 3. Portfolio sums and ratio-of-sums (6 decimal places), independent of the C# calculator. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-001 portfolio total physical inventory',1700,SUM(Total),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-002 portfolio rentable beds',1570,SUM(Rentable),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-003 portfolio offline beds',130,SUM(Offline),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-004 portfolio leased occupancy (1466/1570)',0.933758,CAST(1.0*SUM(Leased)/NULLIF(SUM(Rentable),0) AS DECIMAL(19,6)),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-005 portfolio physical occupancy (1414/1570)',0.900637,CAST(1.0*SUM(Phys)/NULLIF(SUM(Rentable),0) AS DECIMAL(19,6)),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-007 portfolio available beds (1570-1466)',104,SUM(Rentable)-SUM(Leased),N'' FROM @Inv;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-005 FX-A physical occupancy (740/800, the dictionary validation case)',0.925,CAST(1.0*Phys/NULLIF(Rentable,0) AS DECIMAL(19,6)),N'' FROM @Inv WHERE PropertyCode=N'FX-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-005 FX-Z physical occupancy has no value (0/0 is unknown, not 0)',NULL,CAST(1.0*Phys/NULLIF(Rentable,0) AS DECIMAL(19,6)),N'' FROM @Inv WHERE PropertyCode=N'FX-Z';

 /* 4. Preleasing (OCC-006): latest pace snapshot on or before the as-of date; FX-N appears with no pace data. */
 INSERT INTO @R(CheckName,Expected,Actual,Result)
 SELECT N'Preleasing row '+e.Code+N': pace date 2026-10-31, net leased '+CAST(e.Net AS NVARCHAR(10)),1,CASE WHEN l.PropertyCode IS NOT NULL AND l.PaceDate=@AsOf AND l.Net=e.Net AND l.TermStart='2027-08-20' THEN 1 ELSE 0 END,N''
 FROM(VALUES(N'FX-S',450),(N'FX-A',560),(N'FX-W',108),(N'FX-Z',0))e(Code,Net) LEFT JOIN @Pre l ON l.PropertyCode=e.Code;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Preleasing: FX-N has the term but no pace snapshot (net leased is NULL)',1,CASE WHEN COUNT(*)=1 AND MAX(CASE WHEN Net IS NULL AND PaceDate IS NULL THEN 1 ELSE 0 END)=1 THEN 1 ELSE 0 END,N'' FROM @Pre WHERE PropertyCode=N'FX-N';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-006 portfolio preleasing (1118/1570)',0.712102,CAST(1.0*SUM(Net)/NULLIF(SUM(Rentable),0) AS DECIMAL(19,6)),N'' FROM @Pre WHERE Net IS NOT NULL AND Rentable IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-006 FX-W preleasing (108/270)',0.4,CAST(1.0*Net/NULLIF(Rentable,0) AS DECIMAL(19,6)),N'' FROM @Pre WHERE PropertyCode=N'FX-W';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-006 FX-Z preleasing has no value (0/0)',NULL,CAST(1.0*Net/NULLIF(Rentable,0) AS DECIMAL(19,6)),N'' FROM @Pre WHERE PropertyCode=N'FX-Z';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Preleasing: a different term type returns no rows',0,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnPreleasingAsOf(@AsOf,@yr,N'SPRING') l ON l.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode LIKE N'FX-%') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
