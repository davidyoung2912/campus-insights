/*
Campus Insights - DEV-001 and DEV-002 SQL fixture check (db/fixtures/development-fixture.sql)

Phase 12. Proves that sem.fnCapitalProjects and sem.fnProjectMilestones return the hand-calculated amounts in docs/kpi-fixtures.md section 16, and that app.fnAllowedProject only
reaches a project through a grant of its OWN scope type (a region or property grant, which does reach the property, does not reach the project). Run it AFTER db/01-schema.sql and
db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows and the USD currency), inside the CampusInsights database.

What it does: inserts one fictional property (code FX-D) and three projects (Alpha, Bravo, Charlie) with cost lines and milestones, two fictional users (one with a PROJECT grant on
Alpha only, one with a REGION grant on the fixture region); compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing
it inserts is kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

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
IF OBJECT_ID(N'app.fnAllowedProject',N'IF') IS NULL
BEGIN
 RAISERROR(N'app.fnAllowedProject does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@Now DATETIME2(3)='2026-12-06T12:00:00';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-D') RAISERROR(N'FX-D fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXD-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXD-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXD-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXD-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-D',N'FX-D fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();

 INSERT INTO dw.DimProject(ProjectCode,ProjectName,PropertyKey,ProjectTypeCode,ProjectStatusCode,BaselineStartDate,BaselineEndDate,ApprovedBudget,CurrencyId) VALUES
  (N'FXD-A',N'Alpha',@p,N'RENOVATION',N'IN_PROGRESS','2026-01-01','2027-06-01',1000000,@cur),
  (N'FXD-B',N'Bravo',@p,N'DEVELOPMENT',N'IN_PROGRESS','2025-01-01','2027-09-01',2000000,@cur),
  (N'FXD-C',N'Charlie',@p,N'STABILIZATION',N'AT_RISK',NULL,NULL,500000,@cur);
 DECLARE @pa BIGINT=(SELECT ProjectKey FROM dw.DimProject WHERE ProjectCode=N'FXD-A'),@pb BIGINT=(SELECT ProjectKey FROM dw.DimProject WHERE ProjectCode=N'FXD-B'),@pc BIGINT=(SELECT ProjectKey FROM dw.DimProject WHERE ProjectCode=N'FXD-C');

 /* Cost lines. The last Alpha line is dated after the as-of date and must not count. */
 INSERT INTO dw.FactCapitalProjectCost(ProjectKey,PropertyKey,CostDateKey,CostTypeCode,CostStatusCode,CostAmount,CurrencyId)
 SELECT v.Project,@p,d.DateKey,v.Type,v.Status,v.Amount,@cur
 FROM(VALUES(@pa,N'ACTUAL',N'APPROVED','2026-06-01',200000),(@pa,N'ACTUAL',N'APPROVED','2026-11-01',100000),(@pa,N'COMMITMENT',N'APPROVED','2026-07-01',500000),
            (@pa,N'PENDING_CHANGE',N'PENDING','2026-11-15',50000),(@pa,N'ACTUAL',N'APPROVED','2026-12-20',77777),
            (@pb,N'ACTUAL',N'APPROVED','2026-05-01',900000),(@pb,N'COMMITMENT',N'APPROVED','2026-05-02',1300000),
            (@pc,N'ACTUAL',N'APPROVED','2026-10-01',100000))v(Project,Type,Status,Dt,Amount)
 JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Dt);

 /* Milestones. Alpha design is complete on baseline; Alpha permits are open and forecast 12 days late; Alpha stabilization is not critical; Bravo substantial completion is open and 30 days late. */
 INSERT INTO dw.FactProjectMilestone(ProjectKey,MilestoneCode,MilestoneName,BaselineDate,ForecastDate,ActualDate,MilestoneStatusCode,IsCritical) VALUES
  (@pa,N'DESIGN',N'Design complete','2026-03-01','2026-03-01','2026-03-01',N'COMPLETE',1),
  (@pa,N'PERMIT',N'Permits approved','2026-06-01','2026-06-13',NULL,N'IN_PROGRESS',1),
  (@pa,N'LEASEUP',N'Stabilization','2027-01-01','2027-03-01',NULL,N'IN_PROGRESS',0),
  (@pb,N'SUBSTANTIAL',N'Substantial completion','2026-09-01','2026-10-01',NULL,N'AT_RISK',1),
  (@pb,N'LATEACT',N'Recorded after the as-of date','2026-11-01','2026-11-01','2026-12-20',N'COMPLETE',0);

 DECLARE @c TABLE(ProjectCode NVARCHAR(40),Budget DECIMAL(19,4),Spent DECIMAL(19,4),Committed DECIMAL(19,4),Pending DECIMAL(19,4));
 INSERT INTO @c SELECT pr.ProjectCode,x.ApprovedBudget,x.SpentCost,x.CommittedCost,x.PendingChange FROM sem.fnCapitalProjects(@AsOf) x JOIN dw.DimProject pr ON pr.ProjectKey=x.ProjectKey WHERE pr.ProjectCode LIKE N'FXD-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Alpha spent (200,000 + 100,000; the line dated 20 December is after the as-of date)',300000,Spent,N'' FROM @c WHERE ProjectCode=N'FXD-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Alpha committed',500000,Committed,N'' FROM @c WHERE ProjectCode=N'FXD-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Alpha pending change (never counted as approved)',50000,Pending,N'' FROM @c WHERE ProjectCode=N'FXD-A';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Bravo forecast at completion (900,000 + 1,300,000)',2200000,Spent+Committed,N'' FROM @c WHERE ProjectCode=N'FXD-B';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Charlie has no commitments: 0 is a value',0,Committed,N'' FROM @c WHERE ProjectCode=N'FXD-C';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'DEV-001 cost variance, all three (3,100,000 - 3,500,000)',-400000,SUM(Spent+Committed)-SUM(Budget),N'' FROM @c;

 DECLARE @m TABLE(ProjectCode NVARCHAR(40),Code NVARCHAR(50),Actual DATE);
 INSERT INTO @m SELECT pr.ProjectCode,x.MilestoneCode,x.ActualDate FROM sem.fnProjectMilestones(@AsOf) x JOIN dw.DimProject pr ON pr.ProjectKey=x.ProjectKey WHERE pr.ProjectCode LIKE N'FXD-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Five milestones are returned',5,COUNT(*),N'' FROM @m;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'An actual date after the as-of date is hidden (the milestone was still open)',1,CASE WHEN Actual IS NULL THEN 1 ELSE 0 END,N'' FROM @m WHERE Code=N'LATEACT';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'DEV-002 Bravo critical slip (forecast 1 October less baseline 1 September)',30,DATEDIFF(DAY,x.BaselineDate,x.ForecastDate),N'' FROM sem.fnProjectMilestones(@AsOf) x WHERE x.ProjectKey=@pb AND x.MilestoneCode=N'SUBSTANTIAL';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'DEV-002 Alpha worst critical slip (12; the 59-day milestone is not critical)',12,MAX(DATEDIFF(DAY,x.BaselineDate,COALESCE(x.ActualDate,x.ForecastDate))),N'' FROM sem.fnProjectMilestones(@AsOf) x WHERE x.ProjectKey=@pa AND x.IsCritical=1;

 /* Restricted scope: a PROJECT grant reaches only that project; a REGION grant on the fixture region reaches none. */
 INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES(N'fx.project.user',N'Fixture Project User',N'fx.project@campusinsights.local',1),(N'fx.region.user',N'Fixture Region User',N'fx.region@campusinsights.local',1);
 DECLARE @up BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.project.user'),@ur BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.region.user');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,ProjectKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@up,N'PROJECT',@pa,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@ur,N'REGION',@reg,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'PROJECT grant reaches exactly one project',1,COUNT(*),N'' FROM app.fnAllowedProject(@up,@Now);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'PROJECT grant reaches Alpha',1,COUNT(*),N'' FROM app.fnAllowedProject(@up,@Now) WHERE ProjectKey=@pa;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REGION grant reaches none of the projects',0,COUNT(*),N'' FROM app.fnAllowedProject(@ur,@Now);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'... although it does reach the property (ordinary analytics)',1,COUNT(*),N'' FROM app.fnAllowedProperty(@ur,@Now) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'PROJECT grant also reaches the property (ADR-005), but only the one project',1,COUNT(*),N'' FROM app.fnAllowedProperty(@up,@Now) WHERE PropertyKey=@p;
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@up,N'PROPERTY',@p,N'DENY','2026-01-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'A DENY on the project''s property removes the project',0,COUNT(*),N'' FROM app.fnAllowedProject(@up,@Now);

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
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-D') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
