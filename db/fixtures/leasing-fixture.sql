/*
Campus Insights - LEA-006..015 and trend SQL fixture check (db/fixtures/leasing-fixture.sql)

Phase 3b. Proves that the leasing semantic functions return the hand-calculated values in docs/kpi-fixtures.md (sections 6 to 11) on a real SQL Server:
sem.fnLeasingPaceAsOf (with the matched prior-year milestone), sem.fnLeasingPaceCurve, sem.fnLeasingFunnel, sem.fnApplicationStageTransitions,
sem.fnLeaseCancellationCohort and sem.fnOccupancyTrend.
Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows, DimLeadSource, DimLeaseType, DimLeaseStage, the USD currency and
the SYN-LEASE source system), inside the CampusInsights database.

What it does: inserts five fictional properties (codes FX-S, FX-A, FX-W, FX-Z, FX-N) with their own region, market, university, campus, two academic years and terms,
pace snapshots, prospects, lead events, applications, stage events, lease agreements, cancellation events and operating snapshots; compares what the functions return
with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is kept. It changes no demo data. Safe to run as often as you
like. If it fails part way, the CATCH block rolls back too. It cannot run while the occupancy fixture's rows exist (same FX- codes), which cannot happen outside a transaction.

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
IF OBJECT_ID(N'sem.fnLeasingFunnel',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnLeasingFunnel does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @Pace TABLE(Code NVARCHAR(30),TermStart DATE,PaceDate DATE,Days INT,Target INT,Basis INT,Gross INT,Canc INT,Net INT,Exec INT,PriorDate DATE,PriorNet INT,PriorTarget INT);
DECLARE @Fun TABLE(Code NVARCHAR(30),Uniq INT,Ev INT,ElProsp INT,ProspApp INT,ElApp INT,AppLease INT);
DECLARE @Can TABLE(Code NVARCHAR(30),MatExec INT,MatCanc INT,Immature INT,MatBeds INT,CancBeds INT);
DECLARE @AsOf DATE='2026-11-30';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode LIKE N'FX-%') RAISERROR(N'FX- fixture properties already exist; remove them first. Nothing was changed.',16,1);

 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 DECLARE @src BIGINT=(SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode=N'SYN-LEASE');
 DECLARE @lsrc BIGINT=(SELECT TOP(1) LeadSourceKey FROM dw.DimLeadSource ORDER BY LeadSourceKey);
 DECLARE @ltype BIGINT=(SELECT TOP(1) LeaseTypeKey FROM dw.DimLeaseType ORDER BY LeaseTypeKey);
 IF @cur IS NULL OR @src IS NULL OR @lsrc IS NULL OR @ltype IS NULL RAISERROR(N'Seed the database first (reference rows are missing).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FX-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FX-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FX-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FX-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate) VALUES(N'FX-2026-27',N'Fixture 2026-27','2026-07-01','2027-06-30');
 DECLARE @yrPrior BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicYear(AcademicYearCode,AcademicYearName,StartDate,EndDate) VALUES(N'FX-2027-28',N'Fixture 2027-28','2027-07-01','2028-06-30');
 DECLARE @yr BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,PaceAnchorDate)
 VALUES(N'FX-2026-FALL',N'Fixture Fall 2026-27',@yrPrior,@cam,N'FALL','2026-08-20','2026-12-15','2026-08-20');
 DECLARE @termPrior BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimAcademicTerm(AcademicTermCode,AcademicTermName,AcademicYearKey,CampusKey,TermTypeCode,StartDate,EndDate,PaceAnchorDate)
 VALUES(N'FX-2027-FALL',N'Fixture Fall 2027-28',@yr,@cam,N'FALL','2027-08-20','2027-12-15','2027-08-20');
 DECLARE @term BIGINT=SCOPE_IDENTITY();

 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 SELECT v.Code,v.Code+N' fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',v.Total,v.Rentable
 FROM(VALUES(N'FX-S',500,500),(N'FX-A',800,800),(N'FX-W',300,270),(N'FX-Z',100,0),(N'FX-N',200,200))v(Code,Total,Rentable);

 /* docs/kpi-fixtures.md section 6: pace snapshots. Current term starts 2027-08-20, prior term 2026-08-20; the milestones are 365, 270 and 240 days before start.
    FX-S has a 240-day snapshot (2026-12-22) AFTER the as-of date that must be ignored. FX-W's only prior-year snapshot is at 180 days, not the matched 270, so it has
    no comparison (the nearest milestone is never used). FX-N has none. */
 INSERT INTO dw.FactLeasingPaceSnapshot(PropertyKey,AcademicTermKey,SnapshotDateKey,DaysBeforeTermStart,TargetBeds,GrossLeasedBeds,CancelledBeds,NetLeasedBeds,LeadCount,ApplicationCount,ExecutedLeaseCount)
 SELECT p.PropertyKey,CASE WHEN v.Prior=1 THEN @termPrior ELSE @term END,d.DateKey,v.Days,v.Target,v.Gross,v.Canc,v.Gross-v.Canc,0,0,v.Exec
 FROM(VALUES
   (N'FX-S',0,'2026-08-20',365,475,150,5,40),(N'FX-S',0,'2026-11-23',270,475,400,10,120),(N'FX-S',0,'2026-12-22',240,475,420,10,125),
   (N'FX-A',0,'2026-08-20',365,760,200,10,50),(N'FX-A',0,'2026-11-23',270,760,520,20,160),
   (N'FX-W',0,'2026-11-23',270,256,90,10,30),(N'FX-Z',0,'2026-11-23',270,0,0,0,0),
   (N'FX-S',1,'2025-08-20',365,450,100,0,30),(N'FX-S',1,'2025-11-23',270,450,330,0,100),
   (N'FX-A',1,'2025-08-20',365,720,150,0,45),(N'FX-A',1,'2025-11-23',270,720,480,0,150),
   (N'FX-W',1,'2026-02-21',180,240,60,0,20),(N'FX-Z',1,'2025-11-23',270,0,0,0,0))
   v(Code,Prior,SnapDate,Days,Target,Gross,Canc,Exec)
 JOIN dw.DimProperty p ON p.PropertyCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.SnapDate);

 INSERT INTO @Pace SELECT p.PropertyCode,l.TermStartDate,l.PaceSnapshotDate,l.DaysBeforeTermStart,l.TargetBeds,l.BasisBeds,l.GrossLeasedBeds,l.CancelledBeds,l.NetLeasedBeds,l.ExecutedLeaseCount,
   l.PriorSnapshotDate,l.PriorNetLeasedBeds,l.PriorTargetBeds
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceAsOf(@AsOf,@yr,N'FALL') l ON l.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* 1. Pace rows as of 2026-11-30: the latest snapshot on or before it (2026-11-23), never the 2026-12-22 one. */
 INSERT INTO @R(CheckName,Expected,Actual,Result)
 SELECT N'Pace row '+e.Code+N': 2026-11-23, 270 days, target/basis/gross/cancelled/net/executed match',1,
        CASE WHEN a.Code IS NOT NULL AND a.PaceDate='2026-11-23' AND a.Days=270 AND a.Target=e.Target AND a.Basis=e.Basis AND a.Gross=e.Gross AND a.Canc=e.Canc AND a.Net=e.Net AND a.Exec=e.Exec
             AND a.TermStart='2027-08-20' THEN 1 ELSE 0 END,N''
 FROM(VALUES(N'FX-S',475,500,400,10,390,120),(N'FX-A',760,800,520,20,500,160),(N'FX-W',256,270,90,10,80,30),(N'FX-Z',0,0,0,0,0,0))e(Code,Target,Basis,Gross,Canc,Net,Exec)
 LEFT JOIN @Pace a ON a.Code=e.Code;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Pace: FX-N has the term but no snapshot (pace columns NULL, a row not a zero)',1,
   CASE WHEN COUNT(*)=1 AND MAX(CASE WHEN PaceDate IS NULL AND Net IS NULL AND Gross IS NULL THEN 1 ELSE 0 END)=1 THEN 1 ELSE 0 END,N'' FROM @Pace WHERE Code=N'FX-N';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Pace: a different term type returns no rows',0,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceAsOf(@AsOf,@yr,N'SPRING') l ON l.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* 2. Matched prior year: the SAME 270 days, exact, per property. */
 INSERT INTO @R(CheckName,Expected,Actual,Result)
 SELECT N'Prior year '+e.Code+N': net '+CAST(e.PriorNet AS NVARCHAR(10))+N' at the matched 270-day milestone',1,CASE WHEN a.PriorDate='2025-11-23' AND a.PriorNet=e.PriorNet AND a.PriorTarget=e.PriorTarget THEN 1 ELSE 0 END,N''
 FROM(VALUES(N'FX-S',330,450),(N'FX-A',480,720),(N'FX-Z',0,0))e(Code,PriorNet,PriorTarget) LEFT JOIN @Pace a ON a.Code=e.Code;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Prior year: FX-W has only a 180-day prior snapshot, so no comparison (never the nearest milestone)',1,
   CASE WHEN PriorDate IS NULL AND PriorNet IS NULL THEN 1 ELSE 0 END,N'' FROM @Pace WHERE Code=N'FX-W';

 /* 3. Portfolio sums and ratios of sums (LEA-006..012), independent of the C# calculator. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-006 portfolio executed lease agreements',310,SUM(Exec),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-007 portfolio gross leased beds',1010,SUM(Gross),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-008 portfolio cancelled leased beds',40,SUM(Canc),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-009 portfolio net leased beds (gross - cancelled)',970,SUM(Gross)-SUM(Canc),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-009 stored net equals gross - cancelled on every row',0,COUNT(*),N'' FROM @Pace WHERE PaceDate IS NOT NULL AND Net<>Gross-Canc;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-010 portfolio pace (970/1570)',0.617834,CAST(1.0*(SUM(Gross)-SUM(Canc))/NULLIF(SUM(Basis),0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-011 portfolio target attainment (970/1491)',0.650570,CAST(1.0*(SUM(Gross)-SUM(Canc))/NULLIF(SUM(Target),0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE PaceDate IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-010 FX-S pace (390/500)',0.78,CAST(1.0*Net/NULLIF(Basis,0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-011 FX-S target attainment (390/475)',0.821053,CAST(1.0*Net/NULLIF(Target,0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-010 FX-Z pace has no value (0/0 is unknown, not 0)',NULL,CAST(1.0*Net/NULLIF(Basis,0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE Code=N'FX-Z';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-012 matched cohort (FX-S, FX-A, FX-Z): properties',3,COUNT(*),N'' FROM @Pace WHERE PaceDate IS NOT NULL AND PriorNet IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-012 matched cohort current pace (890/1300)',0.684615,CAST(1.0*(SUM(Gross)-SUM(Canc))/NULLIF(SUM(Basis),0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE PaceDate IS NOT NULL AND PriorNet IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-012 matched cohort prior pace (810/1300)',0.623077,CAST(1.0*SUM(PriorNet)/NULLIF(SUM(Basis),0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE PaceDate IS NOT NULL AND PriorNet IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-012 matched cohort delta in points (80/1300 x 100)',6.153846,CAST(100.0*(SUM(Gross)-SUM(Canc)-SUM(PriorNet))/NULLIF(SUM(Basis),0) AS DECIMAL(19,6)),N'' FROM @Pace WHERE PaceDate IS NOT NULL AND PriorNet IS NOT NULL;

 /* 4. Pace curve: every snapshot of the year and type; the API keeps the current year up to the as-of date. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Curve: current-year snapshots (S 3, A 2, W 1, Z 1)',7,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceCurve(@yr,N'FALL') c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Curve: current-year snapshots on or before 2026-11-30 (the 2026-12-22 one is left out)',6,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceCurve(@yr,N'FALL') c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND c.SnapshotDate<=@AsOf;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Curve: prior-year snapshots (S 2, A 2, W 1, Z 1)',6,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceCurve(@yrPrior,N'FALL') c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Curve: 365-day milestone, current net over basis for FX-S and FX-A (335/1300)',0.257692,CAST(1.0*SUM(c.GrossLeasedBeds-c.CancelledBeds)/NULLIF(SUM(c.BasisBeds),0) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceCurve(@yr,N'FALL') c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND c.DaysBeforeTermStart=365;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Curve: 365-day milestone, prior net over basis for FX-S and FX-A (250/1300)',0.192308,CAST(1.0*SUM(c.GrossLeasedBeds-c.CancelledBeds)/NULLIF(SUM(c.BasisBeds),0) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnLeasingPaceCurve(@yrPrior,N'FALL') c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND c.DaysBeforeTermStart=365;

 /* docs/kpi-fixtures.md section 8: funnel. Cohort period 2026-09-01 to 2026-11-30, as of 2026-11-30, windows 30 days (lead to application) and 60 days (application to lease).
    FX-S has prospects P1..P5 (P5 inquired before the period, so it is outside every prospect measure but its applications are inside the period); FX-A has no activity. */
 INSERT INTO dw.FactProspect(ProspectCode,PropertyKey,LeadSourceKey,FirstInquiryDateKey,ProspectStatusCode,SyntheticCohortCode)
 SELECT v.Code,p.PropertyKey,@lsrc,d.DateKey,N'ACTIVE',N'FX'
 FROM(VALUES(N'FX-P1','2026-09-10'),(N'FX-P2','2026-09-12'),(N'FX-P3','2026-10-20'),(N'FX-P4','2026-11-10'),(N'FX-P5','2026-08-15'))v(Code,Inquiry)
 CROSS JOIN dw.DimProperty p JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Inquiry) WHERE p.PropertyCode=N'FX-S';

 INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode,ResponseMinutes,CampaignCode)
 SELECT pr.ProspectKey,pr.PropertyKey,d.DateKey,v.EventType,30,NULL
 FROM(VALUES(N'FX-P1','2026-09-10',N'WEB_INQUIRY'),(N'FX-P1','2026-09-11',N'WEB_INQUIRY'),(N'FX-P1','2026-09-11',N'FOLLOW_UP'),
            (N'FX-P2','2026-09-12',N'PHONE_INQUIRY'),(N'FX-P2','2026-09-15',N'PHONE_INQUIRY'),(N'FX-P3','2026-10-20',N'WEB_INQUIRY'),
            (N'FX-P4','2026-11-10',N'TOUR_BOOKED'),(N'FX-P5','2026-08-15',N'WEB_INQUIRY'))v(ProspectCode,EventDate,EventType)
 JOIN dw.FactProspect pr ON pr.ProspectCode=v.ProspectCode JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.EventDate);

 INSERT INTO dw.FactApplication(ApplicationCode,ProspectKey,PropertyKey,CreatedDateKey,CurrentStageCode,ApplicationStatusCode,DecisionDateKey,IsSynthetic)
 SELECT v.AppCode,pr.ProspectKey,pr.PropertyKey,d.DateKey,N'APPLICATION_STARTED',N'IN_PROGRESS',NULL,1
 FROM(VALUES(N'FX-A1',N'FX-P1','2026-09-20'),(N'FX-A2',N'FX-P2','2026-11-05'),(N'FX-A4',N'FX-P4','2026-11-12'),(N'FX-A5',N'FX-P5','2026-09-05'),(N'FX-A6',N'FX-P5','2026-09-15'))
      v(AppCode,ProspectCode,Created)
 JOIN dw.FactProspect pr ON pr.ProspectCode=v.ProspectCode JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Created);

 /* Stage events. Only the EXECUTED events with outcome EXECUTED count as a lease: A5's is 76 days after creation (outside the window) and A6's has no outcome. */
 INSERT INTO dw.FactApplicationStageEvent(ApplicationKey,ProspectKey,PropertyKey,LeaseStageKey,EventDateKey,EventAtUtc,OutcomeCode)
 SELECT a.ApplicationKey,a.ProspectKey,a.PropertyKey,s.LeaseStageKey,d.DateKey,CONVERT(datetime2(3),v.EventAt),v.Outcome
 FROM(VALUES
   (N'FX-A1',N'APPLICATION_STARTED','2026-09-20 08:00',NULL),(N'FX-A1',N'APPLICATION_SUBMITTED','2026-09-22 08:00',NULL),(N'FX-A1',N'APPROVED','2026-09-25 20:00',NULL),(N'FX-A1',N'EXECUTED','2026-10-05 20:00',N'EXECUTED'),
   (N'FX-A5',N'APPLICATION_STARTED','2026-09-05 08:00',NULL),(N'FX-A5',N'APPLICATION_SUBMITTED','2026-09-06 08:00',NULL),(N'FX-A5',N'EXECUTED','2026-11-20 08:00',N'EXECUTED'),
   (N'FX-A6',N'APPLICATION_STARTED','2026-09-15 08:00',NULL),(N'FX-A6',N'APPLICATION_SUBMITTED','2026-09-19 08:00',NULL),(N'FX-A6',N'EXECUTED','2026-09-25 08:00',NULL),
   (N'FX-A2',N'APPLICATION_STARTED','2026-11-05 08:00',NULL),(N'FX-A2',N'APPLICATION_SUBMITTED','2026-12-05 08:00',NULL),
   (N'FX-A4',N'APPLICATION_STARTED','2026-11-12 08:00',NULL))v(AppCode,StageCode,EventAt,Outcome)
 JOIN dw.FactApplication a ON a.ApplicationCode=v.AppCode JOIN dw.DimLeaseStage s ON s.StageCode=v.StageCode JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.EventAt);

 INSERT INTO @Fun SELECT p.PropertyCode,f.UniqueProspects,f.InquiryEvents,f.EligibleProspects,f.ProspectsWithApplication,f.EligibleApplications,f.ApplicationsWithLease
 FROM dw.DimProperty p JOIN sem.fnLeasingFunnel('2026-09-01','2026-11-30',@AsOf,30,60) f ON f.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-001 FX-S unique prospects in the period (P1..P4; P5 inquired earlier)',4,Uniq,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-002 FX-S inquiry events (5: repeat inquiries count again; follow-up and tour are not inquiries)',5,Ev,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-004 FX-S eligible prospects (P4 is still inside its 30-day window)',3,ElProsp,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-004 FX-S prospects with an application inside the window (P1 only; P2 applied 54 days later)',1,ProspApp,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-005 FX-S eligible applications (A1, A5, A6; A2 and A4 are inside their 60-day window)',3,ElApp,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-005 FX-S applications with an EXECUTED outcome inside the window (A1 only)',1,AppLease,N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-004 FX-S conversion (1/3)',0.333333,CAST(1.0*ProspApp/NULLIF(ElProsp,0) AS DECIMAL(19,6)),N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-005 FX-S conversion (1/3)',0.333333,CAST(1.0*AppLease/NULLIF(ElApp,0) AS DECIMAL(19,6)),N'' FROM @Fun WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Funnel: FX-A has a row of true zeros and no conversion value',1,
   CASE WHEN COUNT(*)=1 AND MAX(Uniq+Ev+ElProsp+ProspApp+ElApp+AppLease)=0 AND MAX(CAST(1.0*ProspApp/NULLIF(ElProsp,0) AS DECIMAL(19,6))) IS NULL THEN 1 ELSE 0 END,N'' FROM @Fun WHERE Code=N'FX-A';

 /* docs/kpi-fixtures.md section 9: completed stage transitions, as of 2026-11-30. A2's submit (2026-12-05) is after the as-of date and A4 has no second event. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-013 completed transitions in total (7)',7,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnApplicationStageTransitions('2026-09-01','2026-11-30',@AsOf) t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-013 stage '+e.Stage+N': completed transitions',e.N,COUNT(t.PropertyKey),N''
 FROM(VALUES(N'APPLICATION_STARTED',3),(N'APPLICATION_SUBMITTED',3),(N'APPROVED',1),(N'EXECUTED',0))e(Stage,N)
 LEFT JOIN(SELECT t.PropertyKey,t.StageCode FROM dw.DimProperty p JOIN sem.fnApplicationStageTransitions('2026-09-01','2026-11-30',@AsOf) t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%')t ON t.StageCode=e.Stage
 GROUP BY e.Stage,e.N;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-013 stage '+e.Stage+N': summed days',e.Days,COALESCE(SUM(t.Days),0),N''
 FROM(VALUES(N'APPLICATION_STARTED',7.0),(N'APPLICATION_SUBMITTED',84.5),(N'APPROVED',10.0))e(Stage,Days)
 LEFT JOIN(SELECT t.StageCode,t.Days FROM dw.DimProperty p JOIN sem.fnApplicationStageTransitions('2026-09-01','2026-11-30',@AsOf) t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%')t ON t.StageCode=e.Stage
 GROUP BY e.Stage,e.Days;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-013 APPLICATION_STARTED average days (7.0 / 3)',2.333333,CAST(SUM(t.Days)/COUNT(*) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnApplicationStageTransitions('2026-09-01','2026-11-30',@AsOf) t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND t.StageCode=N'APPLICATION_STARTED';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-013 a later as-of date (2026-12-31) completes A2''s submit: one more transition',8,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnApplicationStageTransitions('2026-09-01','2026-11-30','2026-12-31') t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* docs/kpi-fixtures.md section 10: lease cohort for the term, as of 2026-11-30, window 30 days (mature = executed on or before 2026-10-31). */
 INSERT INTO dw.FactLeaseAgreement(LeaseBusinessCode,PropertyKey,AcademicTermKey,LeaseTypeKey,ExecutedDateKey,LeaseStartDateKey,LeaseEndDateKey,LeaseStatusCode,ContractualMonthlyRent,TotalConcessionAmount,LeaseMonths,IsRenewal,AllocatedBedCount,SourceSystemId)
 SELECT v.Code,p.PropertyKey,CASE WHEN v.Prior=1 THEN @termPrior ELSE @term END,@ltype,ex.DateKey,sd.DateKey,ed.DateKey,v.Status,900,0,10,0,v.Beds,@src
 FROM(VALUES
   (N'FX-L1',N'FX-S',0,'2026-08-01',1,N'EXECUTED'),(N'FX-L2',N'FX-S',0,'2026-08-10',4,N'CANCELLED'),(N'FX-L3',N'FX-S',0,'2026-09-01',1,N'CANCELLED'),
   (N'FX-L4',N'FX-S',0,'2026-10-31',2,N'EXECUTED'),(N'FX-L5',N'FX-S',0,'2026-11-10',3,N'EXECUTED'),(N'FX-L6',N'FX-S',0,'2026-11-15',1,N'CANCELLED'),
   (N'FX-L7',N'FX-S',0,'2026-12-05',1,N'EXECUTED'),(N'FX-L8',N'FX-S',1,'2026-08-02',1,N'EXECUTED'),
   (N'FX-L9',N'FX-A',0,'2026-08-05',1,N'EXECUTED'),(N'FX-L10',N'FX-A',0,'2026-08-06',1,N'EXECUTED'))v(Code,Prop,Prior,Executed,Beds,Status)
 JOIN dw.DimProperty p ON p.PropertyCode=v.Prop JOIN dw.DimDate ex ON ex.DateValue=CONVERT(date,v.Executed)
 JOIN dw.DimDate sd ON sd.DateValue=CASE WHEN v.Prior=1 THEN CONVERT(date,'2026-08-20') ELSE CONVERT(date,'2027-08-20') END
 JOIN dw.DimDate ed ON ed.DateValue=CASE WHEN v.Prior=1 THEN CONVERT(date,'2027-06-30') ELSE CONVERT(date,'2028-06-30') END;
 /* Cancellations: L2 after 15 days (inside the window), L3 after 44 days (outside), L6 after 5 days but its lease is not yet mature. */
 INSERT INTO dw.FactLeaseEvent(LeaseKey,EventDateKey,EventTypeCode,EventAtUtc,EventReasonCode)
 SELECT l.LeaseKey,d.DateKey,N'LEASE_CANCELLED',DATEADD(HOUR,12,CAST(d.DateValue AS DATETIME2(3))),N'FIXTURE'
 FROM(VALUES(N'FX-L2','2026-08-25'),(N'FX-L3','2026-10-15'),(N'FX-L6','2026-11-20'))v(Code,Cancelled)
 JOIN dw.FactLeaseAgreement l ON l.LeaseBusinessCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Cancelled);

 INSERT INTO @Can SELECT p.PropertyCode,c.MatureExecuted,c.MatureCancelled,c.ImmatureExecuted,c.MatureExecutedBeds,c.MatureCancelledBeds
 FROM dw.DimProperty p JOIN sem.fnLeaseCancellationCohort(@AsOf,@yr,N'FALL','1900-01-01',@AsOf,30) c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result)
 SELECT N'LEA-015 '+e.Code+N': mature executed / mature cancelled / immature / beds / cancelled beds match',1,
        CASE WHEN c.Code IS NOT NULL AND c.MatExec=e.MatExec AND c.MatCanc=e.MatCanc AND c.Immature=e.Immature AND c.MatBeds=e.MatBeds AND c.CancBeds=e.CancBeds THEN 1 ELSE 0 END,N''
 FROM(VALUES(N'FX-S',4,1,2,8,4),(N'FX-A',2,0,0,2,0),(N'FX-W',0,0,0,0,0))e(Code,MatExec,MatCanc,Immature,MatBeds,CancBeds) LEFT JOIN @Can c ON c.Code=e.Code;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 FX-S rate (1/4)',0.25,CAST(1.0*MatCanc/NULLIF(MatExec,0) AS DECIMAL(19,6)),N'' FROM @Can WHERE Code=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 FX-A rate is a real 0 (0/2)',0,CAST(1.0*MatCanc/NULLIF(MatExec,0) AS DECIMAL(19,6)),N'' FROM @Can WHERE Code=N'FX-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 FX-W has no executed lease: no value, not 0',NULL,CAST(1.0*MatCanc/NULLIF(MatExec,0) AS DECIMAL(19,6)),N'' FROM @Can WHERE Code=N'FX-W';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 portfolio rate (1/6, not the average of 25% and 0%)',0.166667,CAST(1.0*SUM(MatCanc)/NULLIF(SUM(MatExec),0) AS DECIMAL(19,6)),N'' FROM @Can;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 execution range 2026-08-05..2026-09-30 for FX-S: L2 and L3 only (2 mature, 1 cancelled)',1,
   CASE WHEN c.MatureExecuted=2 AND c.MatureCancelled=1 THEN 1 ELSE 0 END,N''
 FROM dw.DimProperty p JOIN sem.fnLeaseCancellationCohort(@AsOf,@yr,N'FALL','2026-08-05','2026-09-30',30) c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode=N'FX-S';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEA-015 the prior-year term has its own cohort (FX-L8 only)',1,
   CASE WHEN c.MatureExecuted=1 AND c.MatureCancelled=0 THEN 1 ELSE 0 END,N''
 FROM dw.DimProperty p JOIN sem.fnLeaseCancellationCohort(@AsOf,@yrPrior,N'FALL','1900-01-01',@AsOf,30) c ON c.PropertyKey=p.PropertyKey WHERE p.PropertyCode=N'FX-S';

 /* docs/kpi-fixtures.md section 11: occupancy trend. Operating snapshots only (the term-specific row is ignored) inside the range. */
 INSERT INTO dw.FactPropertyOperatingSnapshot(PropertyKey,SnapshotDateKey,AcademicTermKey,TotalBedCapacity,RentableBeds,OfflineBeds,PhysicalOccupiedBeds,LeasedBeds,AvailableBeds,ReadyVacantBeds)
 SELECT p.PropertyKey,d.DateKey,CASE WHEN v.TermSpecific=1 THEN @term ELSE NULL END,v.Total,v.Rentable,v.Offline,v.Phys,v.Leased,v.Avail,0
 FROM(VALUES(N'FX-S','2026-09-30',0,500,500,0,470,480,20),(N'FX-A','2026-09-30',0,800,800,0,700,720,80),(N'FX-S','2026-10-31',0,500,500,0,485,490,10),
            (N'FX-S','2026-11-30',0,500,500,0,400,410,90),(N'FX-S','2026-10-31',1,500,500,0,1,1,1))v(Code,SnapDate,TermSpecific,Total,Rentable,Offline,Phys,Leased,Avail)
 JOIN dw.DimProperty p ON p.PropertyCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.SnapDate);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Trend: snapshot rows in 2026-09-01..2026-10-31 (3; the term-specific and the November rows are left out)',3,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnOccupancyTrend('2026-09-01','2026-10-31') t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Trend 2026-09-30 leased occupancy over both properties (1200/1300)',0.923077,CAST(1.0*SUM(t.LeasedBeds)/NULLIF(SUM(t.RentableBeds),0) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnOccupancyTrend('2026-09-01','2026-10-31') t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND t.SnapshotDate='2026-09-30';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Trend 2026-09-30 physical occupancy (1170/1300)',0.9,CAST(1.0*SUM(t.PhysicalOccupiedBeds)/NULLIF(SUM(t.RentableBeds),0) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnOccupancyTrend('2026-09-01','2026-10-31') t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND t.SnapshotDate='2026-09-30';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Trend 2026-10-31 covers only FX-S (FX-A has no snapshot that date): leased occupancy 490/500',0.98,CAST(1.0*SUM(t.LeasedBeds)/NULLIF(SUM(t.RentableBeds),0) AS DECIMAL(19,6)),N''
 FROM dw.DimProperty p JOIN sem.fnOccupancyTrend('2026-09-01','2026-10-31') t ON t.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND t.SnapshotDate='2026-10-31';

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
