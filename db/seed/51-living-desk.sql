/*
Campus Insights - Campus Living front desk seed (LVP4) (db/seed/51-living-desk.sql)
Run after db/01-schema.sql and seeds 34, 36, 48 and 50. Gives the front desk role its permission (LIVINGDESK.USE) and adds a day's work at E-001: bookings and a guest dated today, callbacks,
questions, handoffs and one parcel problem. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'LVG_DESK') RAISERROR(N'Load the Campus Living personas seed first (seed 48).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LIVINGDESK.USE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LIVINGDESK.USE',N'Work the Campus Living front desk',N'Use the front desk pages for the assigned property. Held only by the front desk role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LIVING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LIVINGDESK.USE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LVG_DESK' AND p.PermissionCode=N'LIVINGDESK.USE';

  DECLARE @Desk BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.desk');
  DECLARE @Assistant BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.assistant');
  DECLARE @Property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
  IF @Desk IS NULL OR @Assistant IS NULL OR @Property IS NULL RAISERROR(N'The desk or assistant account, or property E-001, is missing.',16,1);

  CREATE TABLE #Res(Subject NVARCHAR(100) NOT NULL, ProfileKey BIGINT NOT NULL);
  INSERT INTO #Res SELECT u.ExternalSubject,rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey;

  INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute,CheckedIn)
  SELECT r.ProfileKey,a.AmenityKey,0,v.StartMinute,0
  FROM(VALUES(N'demo.living.daily',N'gym',1020),(N'demo.living.renewal',N'study-room',660))v(Subject,AmenityCode,StartMinute)
  JOIN #Res r ON r.Subject=v.Subject JOIN app.Amenity a ON a.PropertyKey=@Property AND a.AmenityCode=v.AmenityCode;
  INSERT INTO app.GuestPass(ResidentProfileKey,GuestName,OffsetDays,Nights,PassCode)
  SELECT ProfileKey,N'Sam',0,1,N'GP-7DSK2M' FROM #Res WHERE Subject=N'demo.living.community';
  INSERT INTO app.ResidentPackageIssue(ResidentPackageKey,IssueCode,NoteText,StatusCode,ReportedDate)
  SELECT TOP 1 k.ResidentPackageKey,N'DAMAGED',N'One corner of the box is crushed.',N'OPEN',CAST(SYSUTCDATETIME() AS DATE)
  FROM app.ResidentPackage k JOIN #Res r ON r.ProfileKey=k.ResidentProfileKey AND r.Subject=N'demo.living.daily'
  WHERE k.PickupCode=N'PK-3WN9TC' AND NOT EXISTS(SELECT 1 FROM app.ResidentPackageIssue i WHERE i.ResidentPackageKey=k.ResidentPackageKey AND i.StatusCode=N'OPEN');

  INSERT INTO app.DeskCallback(PropertyKey,ResidentProfileKey,TopicCode,MethodCode,UrgencyCode,WindowCode,StateCode,OwnerUserKey,CreatedAtUtc)
  SELECT @Property,r.ProfileKey,v.TopicCode,v.MethodCode,v.UrgencyCode,v.WindowCode,N'OPEN',@Desk,DATEADD(HOUR,-v.HoursAgo,SYSUTCDATETIME())
  FROM(VALUES(N'demo.living.daily',N'MAINTENANCE',N'PHONE',N'URGENT',N'MORNING',3),(N'demo.living.community',N'AMENITIES',N'APP',N'ROUTINE',N'ANY',20))v(Subject,TopicCode,MethodCode,UrgencyCode,WindowCode,HoursAgo)
  JOIN #Res r ON r.Subject=v.Subject;
  INSERT INTO app.DeskQuestion(PropertyKey,CategoryCode,SummaryText,ByUserKey,CreatedAtUtc,ClosedAtUtc)
  VALUES(@Property,N'PACKAGES',N'Asked how long parcels are held.',@Desk,DATEADD(HOUR,-26,SYSUTCDATETIME()),DATEADD(HOUR,-25,SYSUTCDATETIME())),
        (@Property,N'UNIVERSITY',N'Asked where the campus shuttle stops.',@Desk,DATEADD(HOUR,-2,SYSUTCDATETIME()),NULL);
  INSERT INTO app.DeskHandoff(PropertyKey,PriorityCode,BodyText,FromUserKey,CreatedAtUtc)
  VALUES(@Property,N'HIGH',N'The north elevator was reported slow. Check the notice board and tell the manager if it stops.',@Assistant,DATEADD(HOUR,-5,SYSUTCDATETIME())),
        (@Property,N'NORMAL',N'A parcel cart is parked in the back room for the afternoon delivery.',@Assistant,DATEADD(HOUR,-6,SYSUTCDATETIME()));
  DROP TABLE #Res;
  PRINT 'Campus Insights Campus Living front desk seed (LVP4) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living front desk seed (LVP4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 51-living-desk.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
