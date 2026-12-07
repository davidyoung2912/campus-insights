/*
Campus Insights - readiness and lead SQL fixture check (db/fixtures/pipeline-fixture.sql)

Phase 12.5 part B. Proves that sem.fnExpectedVacancy, fnTurnReadiness, fnInventoryUtilization, fnOpenApplications, fnLeadResponse and fnLeadToLease return the hand-calculated figures in docs/kpi-fixtures.md section 20. Run it AFTER db/01-schema.sql and
db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows, the USD currency, SYN-LEASE, a lease type, a lead source and a lease stage), inside the CampusInsights database.

What it does: inserts one fictional property (FX-P) with unit turns, leases, monthly snapshots, prospects, applications and lead events; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is
kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, vacancy horizon 60 days, aging 30 days, lead window 120 days. Expect: every Result column says PASS (a final summary row says how many FAIL).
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
IF OBJECT_ID(N'sem.fnLeadToLease',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnLeadToLease does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-P') RAISERROR(N'FX-P fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 DECLARE @src BIGINT=(SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode=N'SYN-LEASE');
 DECLARE @ltype BIGINT=(SELECT TOP(1) LeaseTypeKey FROM dw.DimLeaseType ORDER BY LeaseTypeKey);
 DECLARE @lsrc BIGINT=(SELECT TOP(1) LeadSourceKey FROM dw.DimLeadSource ORDER BY LeadSourceKey);
 DECLARE @stage BIGINT=(SELECT TOP(1) LeaseStageKey FROM dw.DimLeaseStage ORDER BY LeaseStageKey);
 IF @cur IS NULL OR @src IS NULL OR @ltype IS NULL OR @lsrc IS NULL OR @stage IS NULL RAISERROR(N'Seed the database first (reference rows are missing).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXP-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXP-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXP-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXP-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate) VALUES(N'FXP-2026-27',N'Fixture 2026-27','2026-07-01','2027-06-30');
 DECLARE @yr BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,PaceAnchorDate)
 VALUES(N'FXP-2026-FALL',N'Fixture Fall 2026-27',@yr,@cam,N'FALL','2026-08-20','2026-12-15','2026-08-20');
 DECLARE @term BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-P',N'FX-P fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimBuilding(PropertyKey,BuildingCode,BuildingName) VALUES(@p,N'B1',N'Building 1');
 DECLARE @b BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimFloorPlan(PropertyKey,FloorPlanCode,FloorPlanName,BedroomCount,BathroomCount,BedCapacity) VALUES(@p,N'F3',N'Three bed',3,2.0,3);
 DECLARE @fp BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUnit(PropertyKey,BuildingKey,FloorPlanKey,UnitCode,BedCapacity) VALUES(@p,@b,@fp,N'U1',3),(@p,@b,@fp,N'U2',3),(@p,@b,@fp,N'U3',3);

 /* Unit turns. Due in the period: T1 (ready on time), T2 (ready late), T3 (open, past its date). T4 is due after the as-of date and is not in the population. */
 INSERT INTO dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,ReadyDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
 SELECT v.Code,@p,u.UnitKey,m.DateKey,s.DateKey,r.DateKey,CASE WHEN v.Ready IS NULL THEN N'IN_PROGRESS' ELSE N'READY' END,0,CONVERT(date,v.Required)
 FROM(VALUES(N'FXPT-1','U1','2026-11-01','2026-11-02','2026-11-10','2026-11-14'),(N'FXPT-2','U2','2026-11-04','2026-11-05','2026-11-25','2026-11-17'),
            (N'FXPT-3','U3','2026-11-19','2026-11-20',NULL,'2026-12-01'),(N'FXPT-4','U1','2026-11-30','2026-12-01',NULL,'2026-12-10'))v(Code,Unit,MoveOut,Start,Ready,Required)
 JOIN dw.DimUnit u ON u.PropertyKey=@p AND u.UnitCode=v.Unit
 JOIN dw.DimDate m ON m.DateValue=CONVERT(date,v.MoveOut) JOIN dw.DimDate s ON s.DateValue=CONVERT(date,v.Start) LEFT JOIN dw.DimDate r ON r.DateValue=CONVERT(date,v.Ready);

 /* Monthly snapshots: three in the period; one before it and one after the as-of date are ignored. */
 INSERT INTO dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey,AcademicTermKey,TotalBedCapacity,RentableBeds,OfflineBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,ReadyVacantBeds)
 SELECT @p,d.DateKey,NULL,100,100,0,v.Occ,v.Occ,100-v.Occ,0
 FROM(VALUES('2026-08-31',10),('2026-09-30',80),('2026-10-31',90),('2026-11-30',95),('2026-12-31',99))v(Dt,Occ) JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);

 /* Prospects: Q1..Q4 have a window that ended in the period (Q1 converted; Q2 leased after the window; Q3 leased then cancelled; Q4 no lease), Q5 ended before it, Q6 and PA are still inside their window. */
 INSERT INTO dw.FactProspect(ProspectCode,PropertyKey,LeadSourceKey,FirstInquiryDateKey,ProspectStatusCode,SyntheticCohortCode)
 SELECT v.Code,@p,@lsrc,d.DateKey,N'ACTIVE',N'FIXTURE' FROM(VALUES(N'FXP-Q1','2026-06-01'),(N'FXP-Q2','2026-06-10'),(N'FXP-Q3','2026-07-01'),(N'FXP-Q4','2026-07-05'),(N'FXP-Q5','2026-04-01'),
   (N'FXP-Q6','2026-09-20'),(N'FXP-PA','2026-10-01'))v(Code,Dt) JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);

 /* Leases. Expected vacancy (60 days after the as-of date, to 2027-02-04): V1 (4 beds) and V5 (2 beds) count; V2 ends later, V3 is cancelled, V4 ends on the as-of date. The prospect leases end 2027-06-30. */
 INSERT INTO dw.FactLeaseAgreement(LeaseBusinessCode,PropertyKey,AcademicTermKey,LeaseTypeKey,ProspectKey,ExecutedDateKey,LeaseStartDateKey,LeaseEndDateKey,LeaseStatusCode,ContractualMonthlyRent,TotalConcessionAmount,LeaseMonths,IsRenewal,AllocatedBedCount,SourceSystemId)
 SELECT v.Code,@p,@term,@ltype,pr.ProspectKey,ex.DateKey,sd.DateKey,ed.DateKey,v.Status,100,0,10,0,v.Beds,@src
 FROM(VALUES(N'FXP-V1',NULL,'2026-08-01','2026-12-31',N'EXECUTED',4),(N'FXP-V2',NULL,'2026-08-01','2027-03-31',N'EXECUTED',3),(N'FXP-V3',NULL,'2026-08-01','2026-12-20',N'CANCELLED',2),
            (N'FXP-V4',NULL,'2026-08-01','2026-12-06',N'EXECUTED',1),(N'FXP-V5',NULL,'2026-08-01','2027-02-04',N'EXECUTED',2),
            (N'FXP-LQ1',N'FXP-Q1','2026-07-15','2027-06-30',N'EXECUTED',1),(N'FXP-LQ2',N'FXP-Q2','2026-11-01','2027-06-30',N'EXECUTED',1),(N'FXP-LQ3',N'FXP-Q3','2026-07-20','2027-06-30',N'CANCELLED',1))
      v(Code,Prospect,Executed,Ended,Status,Beds)
 JOIN dw.DimDate ex ON ex.DateValue=CONVERT(date,v.Executed) JOIN dw.DimDate sd ON sd.DateValue='2026-08-20' JOIN dw.DimDate ed ON ed.DateValue=CONVERT(date,v.Ended)
 LEFT JOIN dw.FactProspect pr ON pr.ProspectCode=v.Prospect;

 /* Applications: A1 (stage event 2026-11-26, age 10), A2 (no events, created 2026-09-01, age 96, aging), A3 approved, A4 created after the as-of date, A5 (decision after the as-of date, stage event 2026-11-16, age 20). */
 DECLARE @pa BIGINT=(SELECT ProspectKey FROM dw.FactProspect WHERE ProspectCode=N'FXP-PA');
 INSERT INTO dw.FactApplication(ApplicationCode,ProspectKey,PropertyKey,CreatedDateKey,CurrentStageCode,ApplicationStatusCode,DecisionDateKey,IsSynthetic)
 SELECT v.Code,@pa,@p,c.DateKey,N'APPLICATION_SUBMITTED',v.Status,dd.DateKey,1
 FROM(VALUES(N'FXP-A1','2026-10-01',N'IN_PROGRESS',NULL),(N'FXP-A2','2026-09-01',N'IN_PROGRESS',NULL),(N'FXP-A3','2026-11-01',N'APPROVED','2026-11-10'),
            (N'FXP-A4','2026-12-10',N'IN_PROGRESS',NULL),(N'FXP-A5','2026-11-01',N'IN_PROGRESS','2026-12-20'))v(Code,Created,Status,Decided)
 JOIN dw.DimDate c ON c.DateValue=CONVERT(date,v.Created) LEFT JOIN dw.DimDate dd ON dd.DateValue=CONVERT(date,v.Decided);
 INSERT INTO dw.FactApplicationStageEvent(ApplicationKey,ProspectKey,PropertyKey,LeaseStageKey,EventDateKey,EventAtUtc,OutcomeCode)
 SELECT a.ApplicationKey,@pa,@p,@stage,d.DateKey,CAST(CONVERT(date,v.Dt) AS DATETIME2(3)),NULL
 FROM(VALUES(N'FXP-A1','2026-11-26'),(N'FXP-A5','2026-11-16'))v(Code,Dt) JOIN dw.FactApplication a ON a.ApplicationCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);

 /* Lead events: two inquiries with a response in the period (60 and 120 minutes); a response after the as-of date, a follow-up, one before the period and one with no response are ignored. */
 INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode,ResponseMinutes,CampaignCode)
 SELECT @pa,@p,d.DateKey,v.Type,v.Minutes,N'FIXTURE'
 FROM(VALUES(N'WEB_INQUIRY','2026-10-01',60),(N'PHONE_INQUIRY','2026-10-05',120),(N'WEB_INQUIRY','2026-12-10',600),(N'FOLLOW_UP','2026-10-06',999),(N'WEB_INQUIRY','2026-08-01',30),(N'WEB_INQUIRY','2026-11-01',NULL))v(Type,Dt,Minutes)
 JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);

 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-008 expiring leases 2 (V1, V5)',2,ExpiringLeases,N'' FROM sem.fnExpectedVacancy(@AsOf,60) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-008 expiring beds 6 (4 + 2; cancelled, later and as-of-date ends excluded)',6,ExpiringBeds,N'' FROM sem.fnExpectedVacancy(@AsOf,60) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-010 due turns 3',3,DueTurns,N'' FROM sem.fnTurnReadiness(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-010 due beds 9',9,DueBeds,N'' FROM sem.fnTurnReadiness(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-010 ready on time beds 3 (T1 only)',3,ReadyOnTimeBeds,N'' FROM sem.fnTurnReadiness(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-011 ready turns 2 and cycle days 28',2*1000+28,ReadyTurns*1000+TotalCycleDays,N'' FROM sem.fnTurnReadiness(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-013 snapshots in period 3',3,Snapshots,N'' FROM sem.fnInventoryUtilization(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-013 occupied beds 265 (80 + 90 + 95)',265,OccupiedBeds,N'' FROM sem.fnInventoryUtilization(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-013 rentable beds 300',300,RentableBeds,N'' FROM sem.fnInventoryUtilization(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-014 open applications 3 (A1, A2, A5)',3,OpenApplications,N'' FROM sem.fnOpenApplications(@AsOf,30) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-014 total age 126 (10 + 96 + 20)',126,TotalAgeDays,N'' FROM sem.fnOpenApplications(@AsOf,30) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-014 aging over 30 days 1 (A2)',1,OverAgingCount,N'' FROM sem.fnOpenApplications(@AsOf,30) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-019 responses 2',2,Responses,N'' FROM sem.fnLeadResponse(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-019 total minutes 180',180,TotalMinutes,N'' FROM sem.fnLeadResponse(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-020 mature prospects 4 (Q1 to Q4)',4,MatureProspects,N'' FROM sem.fnLeadToLease(@From,@AsOf,@AsOf,120) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-020 converted 1 (Q1; Q2 late, Q3 cancelled, Q4 none)',1,ConvertedProspects,N'' FROM sem.fnLeadToLease(@From,@AsOf,@AsOf,120) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-020 immature 2 (Q6 and PA, still inside their window)',2,ImmatureProspects,N'' FROM sem.fnLeadToLease(@From,@AsOf,@AsOf,120) WHERE PropertyKey=@p;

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-P') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
