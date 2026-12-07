/*
Campus Insights - exception and action SQL fixture check (db/fixtures/enterprise-fixture.sql)

Phase 12.5 part C. Proves that sem.fnExceptionActivity returns the hand-calculated figures in docs/kpi-fixtures.md section 21. Run it AFTER db/01-schema.sql and
db/seed/01-synthetic-seed.sql (it needs the USD currency), inside the CampusInsights database.

What it does: inserts one fictional property (FX-X), one fictional user, exceptions, audit events and actions; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is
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
IF OBJECT_ID(N'sem.fnExceptionActivity',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnExceptionActivity does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-X') RAISERROR(N'FX-X fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXX-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXX-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXX-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXX-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-X',N'FX-X fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();
 INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES(N'fx.enterprise.user',N'Fixture Enterprise User',N'fx.enterprise@campusinsights.local',1);
 DECLARE @u BIGINT=SCOPE_IDENTITY();

 /* Exceptions. Open at the as-of date: E1 and E2 (with estimates 10,000 and 5,000) and E3 (none); E4 is detected after it. E5 is resolved in the period (60 hours), E6 after the as-of date, E7 is dismissed. */
 INSERT INTO app.Exception(ExceptionCode,ExceptionTypeCode,SeverityCode,StatusCode,PropertyKey,Title,EstimatedExposure,CurrencyId,DetectedAtUtc,ResolvedAtUtc)
 SELECT v.Code,N'OTHER',N'MEDIUM',v.Status,@p,N'Fixture exception',v.Exposure,CASE WHEN v.Exposure IS NULL THEN NULL ELSE @cur END,CONVERT(datetime2(3),v.Detected),CONVERT(datetime2(3),v.Resolved)
 FROM(VALUES(N'FXX-E1',N'OPEN',10000,'2026-11-01T00:00:00',NULL),(N'FXX-E2',N'IN_PROGRESS',5000,'2026-11-05T00:00:00',NULL),(N'FXX-E3',N'OPEN',NULL,'2026-11-10T00:00:00',NULL),
            (N'FXX-E4',N'OPEN',99999,'2026-12-10T00:00:00',NULL),(N'FXX-E5',N'RESOLVED',7000,'2026-10-01T00:00:00','2026-10-03T12:00:00'),
            (N'FXX-E6',N'RESOLVED',1,'2026-11-01T00:00:00','2026-12-20T00:00:00'),(N'FXX-E7',N'DISMISSED',1,'2026-11-01T00:00:00',NULL))v(Code,Status,Exposure,Detected,Resolved);
 /* First responses: E1 after 360 minutes, E2 after 180, E5 after 720; E3 has none. */
 INSERT INTO audit.AuditEvent(ActorSubject,EventTypeCode,ResourceTypeCode,ResourcePublicId,OutcomeCode,OccurredAtUtc,CorrelationId,MetadataJson)
 SELECT N'fx.enterprise.user',N'EXCEPTION_STATUS_CHANGED',N'EXCEPTION',e.PublicId,N'SUCCESS',CONVERT(datetime2(3),v.At),NEWID(),N'{"toStatus":"IN_PROGRESS"}'
 FROM(VALUES(N'FXX-E1','2026-11-01T06:00:00'),(N'FXX-E2','2026-11-05T03:00:00'),(N'FXX-E5','2026-10-01T12:00:00'))v(Code,At) JOIN app.Exception e ON e.ExceptionCode=v.Code;

 /* Actions. Open with a due date: A1 (overdue), A2 (not yet due), A3 (overdue). A4 has no due date, A5 is complete, A6 was created after the as-of date. */
 INSERT INTO app.ActionItem(ActionCode,PropertyKey,CreatedByUserKey,Title,PriorityCode,StatusCode,DueDate,CreatedAtUtc)
 SELECT v.Code,@p,@u,N'Fixture action',N'MEDIUM',v.Status,CONVERT(date,v.Due),CONVERT(datetime2(3),v.Created)
 FROM(VALUES(N'FXX-A1',N'OPEN','2026-12-01','2026-11-01T00:00:00'),(N'FXX-A2',N'IN_PROGRESS','2026-12-20','2026-11-01T00:00:00'),(N'FXX-A3',N'BLOCKED','2026-11-30','2026-11-01T00:00:00'),
            (N'FXX-A4',N'OPEN',NULL,'2026-11-01T00:00:00'),(N'FXX-A5',N'COMPLETED','2026-11-01','2026-10-01T00:00:00'),(N'FXX-A6',N'OPEN','2026-12-01','2026-12-10T00:00:00'))v(Code,Status,Due,Created);

 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-001 open exceptions 3 (E1, E2, E3)',3,OpenExceptions,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-001 open exceptions with an estimate 2',2,OpenWithExposure,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-001 open exposure 15,000 (resolved, dismissed and later exceptions excluded)',15000,OpenExposure,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-003 acknowledged exceptions 3 (E1, E2, E5)',3,AcknowledgedCount,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-003 acknowledge minutes 1,260 (360 + 180 + 720)',1260,AcknowledgeMinutes,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-004 resolved in the period 1 (E5; E6 is after the as-of date)',1,ResolvedCount,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-004 resolve minutes 3,600 (60 hours)',3600,ResolveMinutes,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-002 open actions with a due date 3 (A1, A2, A3)',3,OpenActionsWithDue,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'ENT-002 overdue actions 2 (A1, A3)',2,OverdueActions,N'' FROM sem.fnExceptionActivity(@From,@AsOf,@AsOf) WHERE PropertyKey=@p;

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-X') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
