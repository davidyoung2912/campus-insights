/*
Campus Insights - Campus Living community assistant seed (LVP5) (db/seed/52-living-assistant.sql)
Run after db/01-schema.sql and seeds 36, 48 and 51. Gives the assistant role its permission (LIVINGASSIST.USE) and adds an appointment, shifts, duties, training records, an event today and two
announcements at E-001. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'LVG_ASSISTANT') RAISERROR(N'Load the Campus Living personas seed first (seed 48).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LIVINGASSIST.USE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LIVINGASSIST.USE',N'Work as a Campus Living community assistant',N'Use the community assistant pages for the appointed property. Held only by the community assistant role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LIVING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LIVINGASSIST.USE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LVG_ASSISTANT' AND p.PermissionCode=N'LIVINGASSIST.USE';

  DECLARE @Me BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.assistant');
  DECLARE @Property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
  IF @Me IS NULL OR @Property IS NULL RAISERROR(N'The assistant account or property E-001 is missing.',16,1);

  INSERT INTO app.StaffAppointment(AppUserKey,PropertyKey,StartDate,EndOffsetDays) VALUES(@Me,@Property,'2026-08-01',150);
  INSERT INTO app.StaffShift(PropertyKey,AppUserKey,StaffName,OffsetDays,StartMinute,EndMinute,RoleText)
  VALUES(@Property,@Me,N'Devon',0,960,1320,N'Evening community shift'),(@Property,@Me,N'Devon',2,1020,1260,N'Event support'),(@Property,@Me,N'Devon',5,600,900,N'Common-area rounds'),
        (@Property,NULL,N'Priya',0,480,960,N'Day community shift'),(@Property,NULL,N'Marcus',1,960,1320,N'Evening community shift');

  INSERT INTO app.StaffDuty(PropertyKey,AssigneeUserKey,Title,PurposeText,PlaceText,OffsetDays,DueMinute,SafetyText,EscalationText,EvidenceRequired,CourseCode,StateCode)
  VALUES(@Property,@Me,N'Evening common-area round',N'Check the shared rooms are open, clean and safe.',N'Ground floor',0,1260,N'Do not move heavy furniture alone.',N'Call the on-call line for leaks or broken locks.',0,N'ORIENTATION',N'OPEN'),
        (@Property,@Me,N'Post the quiet-hours signs',N'Remind residents about finals quiet hours.',N'Lobby and floors',0,1080,N'Use the step stool, not a chair.',N'Tell the community manager if signs are missing.',1,N'ORIENTATION',N'OPEN'),
        (@Property,@Me,N'Check the event first-aid kit',N'Make sure the kit is stocked before the weekend.',N'Community room',1,720,N'Do not give medicine to anyone.',N'Tell the on-call staff if supplies are missing.',0,N'FIRST_AID',N'OPEN');
  INSERT INTO app.StaffDutyStep(StaffDutyKey,StepNo,StepText)
  SELECT d.StaffDutyKey,v.StepNo,v.StepText FROM app.StaffDuty d
  JOIN(VALUES(N'Evening common-area round',1,N'Walk the lobby and lounge'),(N'Evening common-area round',2,N'Check the laundry room'),(N'Evening common-area round',3,N'Note anything broken'),
             (N'Post the quiet-hours signs',1,N'Collect the printed signs from the desk'),(N'Post the quiet-hours signs',2,N'Put one sign by each lift'),
             (N'Check the event first-aid kit',1,N'Count the dressings'),(N'Check the event first-aid kit',2,N'Check the expiry dates'))v(Title,StepNo,StepText) ON v.Title=d.Title
  WHERE d.AssigneeUserKey=@Me;

  INSERT INTO app.StaffTraining(AppUserKey,CourseCode,CourseVersion,CompletedOffsetDays,ExpiresOffsetDays,ValidatedByText)
  VALUES(@Me,N'ORIENTATION',N'2026.1',-120,245,N'Community manager'),(@Me,N'PRIVACY',N'2026.1',-118,247,N'Community manager'),
        (@Me,N'EVENT_SAFETY',N'2026.1',-90,275,N'Community manager'),(@Me,N'FIRST_AID',N'2024.2',-760,-30,N'Training provider');

  /* One event dated today, so check-in can be shown. */
  INSERT INTO app.CommunityEvent(PropertyKey,KindCode,Title,DetailText,PlaceText,OffsetDays,StartMinute,DurationMinutes,Capacity,SeedGoing)
  VALUES(@Property,N'SOCIAL',N'Board games evening',N'Drop in for games and snacks. All welcome.',N'Community room',0,1140,120,30,12);

  INSERT INTO app.StaffAnnouncement(PropertyKey,ByUserKey,TemplateCode,AudienceCode,Title,BodyText,StateCode,CreatedAtUtc)
  VALUES(@Property,@Me,N'QUIET_HOURS',N'BUILDING',N'Quiet hours reminder',N'Finals are under way. Please keep noise low from 10 PM to 8 AM. Ask the front desk if you need a quiet study space.',N'APPROVED',DATEADD(DAY,-6,SYSUTCDATETIME())),
        (@Property,@Me,N'ROOM_CLOSED',N'FLOOR_1',N'Common room closed',N'A common room is closed while it is set up or repaired. The building notice board shows which one.',N'RETURNED',DATEADD(DAY,-3,SYSUTCDATETIME()));
  PRINT 'Campus Insights Campus Living community assistant seed (LVP5) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living community assistant seed (LVP5) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 52-living-assistant.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
