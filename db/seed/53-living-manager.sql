/*
Campus Insights - Campus Living community manager seed (LVP6) (db/seed/53-living-manager.sql)
Run after db/01-schema.sql and seeds 34, 48 and 52. Gives the manager role its permission (LIVINGMANAGE.USE) and adds, at E-001: service directory entries, two recovery cases, a finished staff task,
a waiting announcement, a shift request and a "You said, we did" draft. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LIVINGASSIST.USE') RAISERROR(N'Load the community assistant seed first (seed 52).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LIVINGMANAGE.USE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LIVINGMANAGE.USE',N'Work as a Campus Living community manager',N'Use the community manager pages for the assigned properties. Held only by the community manager role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LIVING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LIVINGMANAGE.USE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LVG_MANAGER' AND p.PermissionCode=N'LIVINGMANAGE.USE';

  DECLARE @Me BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.manager');
  DECLARE @Assistant BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.assistant');
  DECLARE @Property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
  IF @Me IS NULL OR @Assistant IS NULL OR @Property IS NULL RAISERROR(N'The manager or assistant account, or property E-001, is missing.',16,1);
  DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);

  INSERT INTO app.ServiceDirectoryEntry(PropertyKey,Title,DetailText,OwnerText,EffectiveDate,ReviewDate,StateCode,ApprovedByUserKey,ApprovedAtUtc)
  VALUES(@Property,N'Parcel pickup',N'Parcels are held at the front desk. Bring the pickup code shown in the app.',N'Front desk',DATEADD(DAY,-90,@Today),DATEADD(DAY,200,@Today),N'APPROVED',@Me,SYSUTCDATETIME()),
        (@Property,N'Study rooms',N'Book a study room in the app. Arrive within the window or the booking is released.',N'Community manager',DATEADD(DAY,-200,@Today),DATEADD(DAY,14,@Today),N'APPROVED',@Me,SYSUTCDATETIME()),
        (@Property,N'Bike storage',N'The bike room is on the ground floor. Register a bike at the front desk before leaving it.',N'Front desk',@Today,DATEADD(DAY,365,@Today),N'DRAFT',NULL,NULL);

  /* Two "still not fixed" cases on Maya's finished repairs: one waiting, one closed with a reply. */
  INSERT INTO app.ResidentRecoveryCase(ResidentRequestKey,ReasonText,StatusCode,ReplyText,OpenedDate,ClosedDate)
  SELECT q.ResidentRequestKey,v.Reason,v.StatusCode,v.ReplyText,DATEADD(DAY,v.Opened,@Today),CASE WHEN v.StatusCode=N'CLOSED' THEN DATEADD(DAY,-4,@Today) END
  FROM(VALUES(-12,N'The heater still only clicks on cold nights.',N'OPEN',CAST(NULL AS NVARCHAR(300)),-9),
             (-17,N'The sink was slow again two days later.',N'CLOSED',N'A technician cleared the drain again and checked the pipe.',-13))v(RequestOffset,Reason,StatusCode,ReplyText,Opened)
  JOIN app.ResidentRequest q ON q.OffsetDays=v.RequestOffset AND q.StatusCode=N'DONE'
  JOIN app.ResidentProfile rp ON rp.ResidentProfileKey=q.ResidentProfileKey JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey AND u.ExternalSubject=N'demo.living.daily'
  WHERE NOT EXISTS(SELECT 1 FROM app.ResidentRecoveryCase k WHERE k.ResidentRequestKey=q.ResidentRequestKey);

  INSERT INTO app.StaffDuty(PropertyKey,AssigneeUserKey,Title,PurposeText,PlaceText,OffsetDays,DueMinute,SafetyText,EscalationText,EvidenceRequired,StateCode,ClosedAtUtc)
  VALUES(@Property,@Assistant,N'Add lamps to the study lounge',N'Residents asked for more light in the evenings.',N'Study lounge',-3,1020,N'Do not overload an outlet.',N'Tell the community manager.',0,N'DONE',DATEADD(DAY,-3,SYSUTCDATETIME()));

  INSERT INTO app.StaffAnnouncement(PropertyKey,ByUserKey,TemplateCode,AudienceCode,Title,BodyText,StateCode,CreatedAtUtc)
  VALUES(@Property,@Assistant,N'EVENT_REMINDER',N'BUILDING',N'Event reminder',N'There is a community event this week. See the Events page for the time, place and accessibility details.',N'PENDING',DATEADD(HOUR,-3,SYSUTCDATETIME()));

  INSERT INTO app.StaffShiftRequest(StaffShiftKey,KindCode,NoteText,CreatedAtUtc)
  SELECT TOP(1) s.StaffShiftKey,N'SWAP',N'I have an exam that evening.',SYSUTCDATETIME() FROM app.StaffShift s
  WHERE s.AppUserKey=@Assistant AND s.OffsetDays=5 AND NOT EXISTS(SELECT 1 FROM app.StaffShiftRequest q WHERE q.StaffShiftKey=s.StaffShiftKey);

  INSERT INTO app.YouSaidUpdate(PropertyKey,YouSaidText,WeDidText,ActionKind,ActionPublicId,StateCode,ByUserKey,CreatedAtUtc)
  SELECT TOP(1) @Property,N'The study lounge is too dim in the evenings.',N'We added floor lamps by the back tables.',N'DUTY',d.PublicId,N'DRAFT',@Me,SYSUTCDATETIME()
  FROM app.StaffDuty d WHERE d.PropertyKey=@Property AND d.Title=N'Add lamps to the study lounge';
  PRINT 'Campus Insights Campus Living community manager seed (LVP6) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living community manager seed (LVP6) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 53-living-manager.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
