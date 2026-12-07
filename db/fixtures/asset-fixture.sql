/*
Campus Insights - AST-002 to AST-006 SQL fixture check (db/fixtures/asset-fixture.sql)

Phase 12 close-out. Proves that sem.fnUnderwritingNoi, sem.fnAssetPlanMilestones, sem.fnPropertyValuationAsOf, sem.fnDebtService and sem.fnProjectReturns return the amounts hand
calculated in docs/kpi-fixtures.md section 13d. Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows and the USD currency), inside the
CampusInsights database.

What it does: inserts one fictional property (code FX-E) with original and reforecast underwriting, plan milestones, two value estimates, debt rows and one completed project with a
measured benefit; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is kept. It changes no demo
data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06. Expect: every Result column says PASS (a final summary row says how many FAIL).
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
IF OBJECT_ID(N'sem.fnProjectReturns',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnProjectReturns does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-E') RAISERROR(N'FX-E fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXE-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXE-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXE-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXE-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-E',N'FX-E fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();

 /* Underwriting: the ORIGINAL version is returned, the REFORECAST version is not. */
 INSERT INTO dw.FactUnderwritingNoi(PropertyKey,VersionCode,VersionTypeCode,MonthStartDate,NoiAmount,CurrencyId) VALUES
  (@p,N'UW-ORIG',N'ORIGINAL','2026-10-01',44000,@cur),(@p,N'UW-ORIG',N'ORIGINAL','2026-11-01',50000,@cur),
  (@p,N'UW-RE',N'REFORECAST','2026-10-01',99999,@cur),(@p,N'UW-RE',N'REFORECAST','2026-11-01',99999,@cur);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-002 two original months returned (the reforecast is ignored)',2,COUNT(*),N'' FROM sem.fnUnderwritingNoi('2026-10-01','2026-11-01') WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-002 original underwriting total (44,000 + 50,000)',94000,SUM(NoiAmount),N'' FROM sem.fnUnderwritingNoi('2026-10-01','2026-11-01') WHERE PropertyKey=@p;

 /* Plan milestones: due 2026-10-15 done 2026-10-10; due 2026-11-20 done 2026-12-10 (after the as-of date, so open); due 2026-11-25 never; due 2026-12-31 (after as-of, not due). */
 INSERT INTO dw.FactAssetPlanMilestone(PropertyKey,MilestoneCode,MilestoneName,DueDate,CompletedDate) VALUES
  (@p,N'M1',N'One','2026-10-15','2026-10-10'),(@p,N'M2',N'Two','2026-11-20','2026-12-10'),(@p,N'M3',N'Three','2026-11-25',NULL),(@p,N'M4',N'Four','2026-12-31',NULL);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-003 milestones due in the period (M4 is due after the as-of date)',3,DueInPeriod,N'' FROM sem.fnAssetPlanMilestones('2026-10-01','2026-11-30',@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-003 completed by the as-of date (M2 was completed after it)',1,CompletedInPeriod,N'' FROM sem.fnAssetPlanMilestones('2026-10-01','2026-11-30',@AsOf) WHERE PropertyKey=@p;

 /* Value estimates: the latest on or before the as-of date applies. */
 INSERT INTO dw.FactPropertyValuation(PropertyKey,ValuationDate,ValueAmount,ValuationSourceCode,CurrencyId) VALUES
  (@p,'2025-12-31',7000000,N'INTERNAL_ESTIMATE',@cur),(@p,'2026-06-30',8000000,N'INTERNAL_ESTIMATE',@cur),(@p,'2027-03-31',9000000,N'INTERNAL_ESTIMATE',@cur);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-005 latest value on or before the as-of date (not the 2027 estimate)',8000000,ValueAmount,N'' FROM sem.fnPropertyValuationAsOf(@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-005 earlier as-of date picks the earlier estimate',7000000,ValueAmount,N'' FROM sem.fnPropertyValuationAsOf('2026-03-01') WHERE PropertyKey=@p;

 /* Debt: two loans in October are summed. */
 INSERT INTO dw.FactDebtService(PropertyKey,LoanCode,MonthStartDate,InterestAmount,PrincipalAmount,ReplacementReserve,CurrencyId) VALUES
  (@p,N'LN-A','2026-10-01',15000,5000,1000,@cur),(@p,N'LN-B','2026-10-01',7000,3000,1000,@cur),(@p,N'LN-A','2026-11-01',15000,5000,1000,@cur);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-006 October debt service over two loans (20,000 + 10,000)',30000,DebtService,N'' FROM sem.fnDebtService('2026-10-01','2026-11-01') WHERE PropertyKey=@p AND MonthStartDate='2026-10-01';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-006 October reserve over two loans',2000,ReplacementReserve,N'' FROM sem.fnDebtService('2026-10-01','2026-11-01') WHERE PropertyKey=@p AND MonthStartDate='2026-10-01';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-006 two months returned',2,COUNT(*),N'' FROM sem.fnDebtService('2026-10-01','2026-11-01') WHERE PropertyKey=@p;

 /* Project return: a COMPLETE project with a measured benefit; an in-progress project is not returned; a benefit measured after the as-of date is not read. */
 INSERT INTO dw.DimProject(ProjectCode,ProjectName,PropertyKey,ProjectTypeCode,ProjectStatusCode,BaselineStartDate,BaselineEndDate,ApprovedBudget,CurrencyId) VALUES
  (N'FXE-DONE',N'Done',@p,N'RENOVATION',N'COMPLETE','2025-01-01','2025-09-30',500000,@cur),(N'FXE-OPEN',N'Open',@p,N'RENOVATION',N'IN_PROGRESS','2026-01-01','2027-06-01',500000,@cur);
 DECLARE @pd BIGINT=(SELECT ProjectKey FROM dw.DimProject WHERE ProjectCode=N'FXE-DONE'),@po BIGINT=(SELECT ProjectKey FROM dw.DimProject WHERE ProjectCode=N'FXE-OPEN');
 INSERT INTO dw.FactCapitalProjectCost(ProjectKey,PropertyKey,CostDateKey,CostTypeCode,CostStatusCode,CostAmount,CurrencyId)
 SELECT v.Project,@p,d.DateKey,v.Type,v.Status,v.Amount,@cur
 FROM(VALUES(@pd,N'ACTUAL',N'APPROVED','2025-06-01',300000),(@pd,N'ACTUAL',N'APPROVED','2025-09-01',150000),(@pd,N'COMMITMENT',N'APPROVED','2025-03-01',999999),
            (@pd,N'ACTUAL',N'APPROVED','2027-01-01',77777),(@po,N'ACTUAL',N'APPROVED','2026-05-01',10000))v(Project,Type,Status,Dt,Amount)
 JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);
 INSERT INTO dw.FactProjectBenefit(ProjectKey,BaselineAnnualNoi,MeasuredAnnualNoi,MeasuredThroughDate) VALUES
  (@pd,100000,140000,'2026-06-30'),(@pd,100000,999999,'2027-06-30'),(@po,1,2,'2026-06-30');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-004 only the COMPLETE project is returned',1,COUNT(*),N'' FROM sem.fnProjectReturns(@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-004 invested capital is approved actual cost to the as-of date (300,000 + 150,000)',450000,InvestedCapital,N'' FROM sem.fnProjectReturns(@AsOf) WHERE ProjectKey=@pd;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-004 the benefit measured on or before the as-of date is used (not the 2027 reading)',140000,MeasuredAnnualNoi,N'' FROM sem.fnProjectReturns(@AsOf) WHERE ProjectKey=@pd;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-004 return (140,000 - 100,000) / 450,000 x 1,000,000',ROUND(40000.0/450000.0*1000000,0),ROUND((MeasuredAnnualNoi-BaselineAnnualNoi)/InvestedCapital*1000000,0),N'' FROM sem.fnProjectReturns(@AsOf) WHERE ProjectKey=@pd;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'AST-004 nothing is returned before the benefit was measured',0,COUNT(*),N'' FROM sem.fnProjectReturns('2026-05-01') WHERE ProjectKey=@pd;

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-E') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
