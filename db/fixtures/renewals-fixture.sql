/*
Campus Insights - renewal and rent SQL fixture check (db/fixtures/renewals-fixture.sql)

Phase 12.5 part A. Proves that sem.fnRenewalCohorts and sem.fnLeaseRent return the hand-calculated figures in docs/kpi-fixtures.md section 19. Run it AFTER db/01-schema.sql and
db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows, the USD currency, SYN-LEASE and a lease type), inside the CampusInsights database.

What it does: inserts two fictional properties (FX-R and FX-Q), one academic term, renewal cohort snapshots (including a later snapshot and one after the as-of date), three leases
(one cancelled) and their charge schedules; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is
kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, maturity window 90 days. Expect: every Result column says PASS (a final summary row says how many FAIL).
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
IF OBJECT_ID(N'sem.fnLeaseRent',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnLeaseRent does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode IN(N'FX-R',N'FX-Q')) RAISERROR(N'FX-R or FX-Q fixture properties already exist; remove them first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 DECLARE @src BIGINT=(SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode=N'SYN-LEASE');
 DECLARE @ltype BIGINT=(SELECT TOP(1) LeaseTypeKey FROM dw.DimLeaseType ORDER BY LeaseTypeKey);
 IF @cur IS NULL OR @src IS NULL OR @ltype IS NULL RAISERROR(N'Seed the database first (reference rows are missing).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXR-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXR-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXR-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXR-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate) VALUES(N'FXR-2026-27',N'Fixture 2026-27','2026-07-01','2027-06-30');
 DECLARE @yr BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,PaceAnchorDate)
 VALUES(N'FXR-2026-FALL',N'Fixture Fall 2026-27',@yr,@cam,N'FALL','2026-08-20','2026-12-15','2026-08-20');
 DECLARE @term BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 SELECT v.Code,v.Code+N' fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',100,100 FROM(VALUES(N'FX-R'),(N'FX-Q'))v(Code);
 DECLARE @pr BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'FX-R'),@pq BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'FX-Q');

 /* Renewal snapshots. FX-R: an older snapshot, the latest one on or before the as-of date (the one reported), and one dated after it (ignored). FX-Q: one snapshot, too young. */
 INSERT INTO dw.FactRenewalEvent(PropertyKey,AcademicTermKey,EventDateKey,RenewalCohortCode,EligibleBeds,OffersSentBeds,AcceptedBeds,ExecutedRenewalBeds,DeclinedBeds,PendingBeds)
 SELECT v.Prop,@term,d.DateKey,N'FXR-COHORT',v.Elig,v.Offers,v.Acc,v.Exec,v.Decl,v.Pend
 FROM(VALUES(@pr,'2026-06-01',80,40,20,10,5,25),(@pr,'2026-09-01',100,90,60,50,20,10),(@pr,'2026-12-20',100,100,100,100,0,0),(@pq,'2026-10-15',50,40,30,20,5,5))v(Prop,Dt,Elig,Offers,Acc,Exec,Decl,Pend)
 JOIN dw.DimDate d ON d.DateValue=CONVERT(DATE,v.Dt);

 /* Leases: L1 two beds at 1000, L2 one bed at 500, L3 cancelled (ignored). */
 INSERT INTO dw.FactLeaseAgreement(LeaseBusinessCode,PropertyKey,AcademicTermKey,LeaseTypeKey,ExecutedDateKey,LeaseStartDateKey,LeaseEndDateKey,LeaseStatusCode,ContractualMonthlyRent,TotalConcessionAmount,LeaseMonths,IsRenewal,AllocatedBedCount,SourceSystemId)
 SELECT v.Code,@pr,@term,@ltype,ex.DateKey,sd.DateKey,ed.DateKey,v.Status,v.Rent,0,10,0,v.Beds,@src
 FROM(VALUES(N'FXR-L1',N'EXECUTED',1000,2),(N'FXR-L2',N'EXECUTED',500,1),(N'FXR-L3',N'CANCELLED',9999,1))v(Code,Status,Rent,Beds)
 JOIN dw.DimDate ex ON ex.DateValue='2026-08-01' JOIN dw.DimDate sd ON sd.DateValue='2026-09-01' JOIN dw.DimDate ed ON ed.DateValue='2027-06-30';
 DECLARE @l1 BIGINT=(SELECT LeaseKey FROM dw.FactLeaseAgreement WHERE LeaseBusinessCode=N'FXR-L1'),@l2 BIGINT=(SELECT LeaseKey FROM dw.FactLeaseAgreement WHERE LeaseBusinessCode=N'FXR-L2'),
         @l3 BIGINT=(SELECT LeaseKey FROM dw.FactLeaseAgreement WHERE LeaseBusinessCode=N'FXR-L3');
 /* Charges. In the period: L1 10-01 and 11-01 (the 09-01 one is before it, the 12-20 one after the as-of date), L2 10-01; L3 is cancelled. One concession of 100 on 10-01. */
 INSERT INTO dw.FactLeaseChargeSchedule(LeaseKey,ChargeDateKey,ChargeTypeCode,ChargeAmount,IsConcession,CurrencyId)
 SELECT v.Lease,d.DateKey,v.Type,v.Amount,v.Conc,@cur
 FROM(VALUES(@l1,'2026-09-01',N'BASE_RENT',1000,0),(@l1,'2026-10-01',N'BASE_RENT',1000,0),(@l1,'2026-11-01',N'BASE_RENT',1000,0),(@l1,'2026-12-20',N'BASE_RENT',1000,0),
            (@l1,'2026-10-01',N'CONCESSION',100,1),(@l2,'2026-10-01',N'BASE_RENT',500,0),(@l3,'2026-10-01',N'BASE_RENT',9999,0))v(Lease,Dt,Type,Amount,Conc)
 JOIN dw.DimDate d ON d.DateValue=CONVERT(DATE,v.Dt);

 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R cohort exists',1,HasCohort,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R reports the latest snapshot on or before the as-of date (eligible 100)',100,EligibleBeds,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R executed renewal beds 50',50,ExecutedRenewalBeds,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R cohort is mature (2026-09-01 + 90 days is before the as-of date)',1,IsMature,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-Q cohort is not mature',0,IsMature,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pq;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-Q eligible beds 50',50,EligibleBeds,N'' FROM sem.fnRenewalCohorts(@AsOf,90) WHERE PropertyKey=@pq;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R leases in force 2 (cancelled lease excluded)',2,InForceLeases,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R in-force beds 3',3,InForceBeds,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R in-force monthly rent 1500',1500,InForceMonthlyRent,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R scheduled rent in the period 2500',2500,ScheduledRent,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R concessions in the period 100',100,Concessions,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-R bed-months 5 (2 beds x 2 months + 1 bed x 1 month)',5,BedMonths,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pr;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FX-Q has no leases and no charges',0,InForceLeases+ScheduledRent+Concessions+BedMonths,N'' FROM sem.fnLeaseRent(@From,@AsOf,@AsOf) WHERE PropertyKey=@pq;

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode IN(N'FX-R',N'FX-Q')) PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
