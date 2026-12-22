/*
Campus Insights - Campus Leasing consultant desk seed (LSG13) (db/seed/44-leasing-desk.sql)
Run after db/01-schema.sql and seeds 28 and 39. Adds the permission LEASINGTEAM.LEADS to the consultant role, one colleague who cannot sign in (so a lead can belong to someone else), a pair of leads
that might be the same person, and a little history. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.consultant') RAISERROR(N'Load seed 39 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingLead WHERE Email LIKE N'lpf.%@campusinsights.local') RAISERROR(N'Load seed 28 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.LEADS')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASINGTEAM.LEADS',N'Work Campus Leasing leads',N'Read and work the leads at your assigned properties, including contact details. Held by the Campus Leasing consultant role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LEASING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.LEADS';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LSG_CONSULTANT' AND p.PermissionCode=N'LEASINGTEAM.LEADS';

  /* A colleague with no password: named as an owner and offered for hand-over, but nobody signs in as them. */
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode)
  VALUES(N'demo.leasing.colleague',N'Rowan',N'demo.leasing.colleague@campusinsights.local',1,N'LEASING_STAFF');
  DECLARE @Colleague BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc) SELECT @Colleague,RoleKey,'2026-01-01' FROM app.Role WHERE RoleCode=N'LSG_CONSULTANT';
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT @Colleague,N'PROPERTY',PropertyKey,N'ALLOW','2026-01-01',N'demo.seed' FROM dw.DimProperty WHERE PropertyCode IN(N'E-001',N'E-002');

  DECLARE @Now DATETIME2(3)=SYSUTCDATETIME();
  DECLARE @E1 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
  DECLARE @Me BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.consultant');

  /* The same given name under a second address, for the possible-match review. */
  INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,FollowUpCode,MoveInTermCode,ConsentVersion,ConsentAtUtc,SourceCode,StatusCode,CreatedAtUtc,LastSeenAtUtc,RepeatCount)
  VALUES(@E1,N'Prospect 1.6',N'lpf.other@campusinsights.local',N'EMAIL',N'FALL_2027',N'LSG-CONSENT-1',DATEADD(HOUR,-3,@Now),N'PUBLIC_SITE',N'NEW',DATEADD(HOUR,-3,@Now),DATEADD(HOUR,-3,@Now),0);

  INSERT INTO app.LeasingLeadWork(PropertyKey,Email,OwnerUserKey,UpdatedAtUtc) VALUES(@E1,N'lpf.1.5@campusinsights.local',@Colleague,DATEADD(DAY,-4,@Now));
  INSERT INTO app.LeasingLeadWork(PropertyKey,Email,OwnerUserKey,NextCode,NextDueOn,Version,UpdatedAtUtc)
  VALUES(@E1,N'lpf.1.4@campusinsights.local',@Me,N'CALL_BACK',CAST(@Now AS DATE),1,DATEADD(DAY,-2,@Now));
  INSERT INTO app.LeasingLeadHistory(PropertyKey,Email,KindCode,DetailText,ActorUserKey,AtUtc,DueOn) VALUES
   (@E1,N'lpf.1.5@campusinsights.local',N'OWNER',N'Taken on: Taking it on',@Colleague,DATEADD(DAY,-4,@Now),NULL),
   (@E1,N'lpf.1.4@campusinsights.local',N'NEXT',N'Next step: Get back to them',@Me,DATEADD(DAY,-2,@Now),CAST(@Now AS DATE));
  INSERT INTO app.LeasingInteraction(PropertyKey,Email,ActorUserKey,RequestPublicId,ChannelCode,DirectionCode,CategoryCode,NoteText,DeliveryCode,AtUtc)
  VALUES(@E1,N'lpf.1.4@campusinsights.local',@Me,NEWID(),N'EMAIL',N'OUT',N'TOUR_FOLLOWUP',N'Asked how the visit went.',N'RECORDED_NOT_SENT',DATEADD(DAY,-2,@Now));
  PRINT 'Campus Insights Campus Leasing consultant desk seed (LSG13) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing consultant desk seed (LSG13) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 44-leasing-desk.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
