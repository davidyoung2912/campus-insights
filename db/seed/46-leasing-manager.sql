/*
Campus Insights - Campus Leasing manager seed (LSG15) (db/seed/46-leasing-manager.sql)
Run after db/01-schema.sql and seeds 26, 39 and 40. Adds the permission LEASINGTEAM.MANAGE to the leasing manager role, the fictional approved offer policy for E-001 to E-004, one concession programme at E-001
that is above it, one recovery plan with two milestones, and a few leads waiting at E-001 and E-002. All fictional. One atomic transaction. It skips itself when already loaded.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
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
BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.manager') RAISERROR(N'Load seed 39 first.',16,1);
 /* Outside the guard below, so running this file again gives the grant to a database that was loaded without it. */
 IF EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.MANAGE')
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE r.RoleCode=N'LSG_MANAGER' AND p.PermissionCode=N'LEASINGTEAM.MANAGE' AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.MANAGE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASINGTEAM.MANAGE',N'Manage Campus Leasing results',N'Read the funnel, team and offer measures of your assigned properties and keep recovery plans and briefs. Held by the Campus Leasing manager role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LEASING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.MANAGE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LSG_MANAGER' AND p.PermissionCode=N'LEASINGTEAM.MANAGE';
  DECLARE @Now DATETIME2(3)=SYSUTCDATETIME();
  DECLARE @Today DATE=CAST(@Now AS DATE);
  DECLARE @Manager BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.manager');
  DECLARE @E1 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');

  INSERT INTO app.LeasingOfferPolicy(PropertyKey,MaxAmountPerBed,MaxBedCap,EffectiveDate,ApprovedByText)
  SELECT PropertyKey,200.0,100,CONVERT(date,'20260801'),N'Pricing committee (fictional)'
  FROM dw.DimProperty WHERE PropertyCode IN(N'E-001',N'E-002',N'E-003',N'E-004');

  INSERT INTO app.ConcessionProgram(PropertyKey,FloorPlanKey,ProgramName,AmountPerBed,BedCap,BedsUsed,StartDate,EndDate,StatusCode,CreatedByUserKey)
  SELECT @E1,NULL,N'Sign-this-week credit',300.0,60,22,CONVERT(date,'20261101'),NULL,N'ACTIVE',AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing';

  INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,CreatedAtUtc,LastSeenAtUtc)
  SELECT p.PropertyKey,v.Name,v.Mail,N'EMAIL',N'LSG-CONSENT-1',DATEADD(DAY,-v.Days,@Now),DATEADD(DAY,-v.Days,@Now),DATEADD(DAY,-v.Days,@Now)
  FROM(VALUES(N'E-001',N'Visitor Flo',N'manage.flo@campusinsights.local',4),(N'E-001',N'Visitor Gus',N'manage.gus@campusinsights.local',2),(N'E-002',N'Visitor Hal',N'manage.hal@campusinsights.local',6))v(Code,Name,Mail,Days)
  JOIN dw.DimProperty p ON p.PropertyCode=v.Code;

  INSERT INTO app.LeasingRecoveryPlan(PropertyKey,MeasureCode,BaselineValue,BaselineDate,TargetValue,OwnerUserKey,ReviewOn,TacticCodes,CreatedByUserKey,CreatedAtUtc)
  VALUES(@E1,N'LEAD_RESPONSE',NULL,DATEADD(DAY,-7,@Today),80.0,@Manager,DATEADD(DAY,14,@Today),N'DAILY_QUEUE_REVIEW,WEEKEND_COVER',@Manager,DATEADD(DAY,-7,@Now));
  DECLARE @Plan BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.LeasingRecoveryMilestone(LeasingRecoveryPlanKey,TitleText,DueDate,DoneAtUtc)
  VALUES(@Plan,N'Agree who watches the queue each day',DATEADD(DAY,-3,@Today),DATEADD(DAY,-3,@Now)),(@Plan,N'Review response times together',DATEADD(DAY,7,@Today),NULL);
  PRINT 'Campus Insights Campus Leasing manager seed (LSG15) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing manager seed (LSG15) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 46-leasing-manager.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
