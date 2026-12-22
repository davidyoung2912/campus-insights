/*
Campus Insights - place pages, announcements and the site team's day (collaboration C4) (db/seed/78-coordination.sql)
Run after seed 77. A conversation on the E-001 page and one on the maintenance duty, a staff announcement waiting to be confirmed at E-001, a company-wide one waiting for
approval, and two day book entries and two checks at E-001. Re-running changes nothing that is already there. Everyone is fictional. One atomic transaction.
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
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @coo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
 DECLARE @property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @pm IS NULL OR @coo IS NULL OR @property IS NULL RAISERROR(N'Load seed 60 first.',16,1);

 INSERT INTO app.Room(KindCode,PropertyKey) SELECT N'PROPERTY',@property WHERE NOT EXISTS(SELECT 1 FROM app.Room WHERE PropertyKey=@property);
 INSERT INTO app.Room(KindCode,DutyCode) SELECT N'DUTY',N'MAINTENANCE' WHERE NOT EXISTS(SELECT 1 FROM app.Room WHERE DutyCode=N'MAINTENANCE');
 INSERT INTO app.RoomThread(RoomKey,TypeCode,Title,StartedByUserKey,StartedAtUtc)
 SELECT r.RoomKey,s.TypeCode,s.Title,@pm,s.At
 FROM (VALUES(1,N'UPDATE',N'East stack: what the plumber needs from us',CONVERT(DATETIME2(3),'2026-12-21T16:00:00')),
             (0,N'QUESTION',N'Has anyone fixed a riser that leaks only at night?',CONVERT(DATETIME2(3),'2026-12-21T16:30:00')))s(OnProperty,TypeCode,Title,At)
 JOIN app.Room r ON (s.OnProperty=1 AND r.PropertyKey=@property) OR (s.OnProperty=0 AND r.DutyCode=N'MAINTENANCE')
 WHERE NOT EXISTS(SELECT 1 FROM app.RoomThread t WHERE t.RoomKey=r.RoomKey AND t.Title=s.Title);

 INSERT INTO app.Announcement(AudienceCode,ScopeTypeCode,PropertyKey,Title,BodyText,EffectiveDate,ExpiryDate,NeedsConfirm,StateCode,ByUserKey,CreatedAtUtc)
 SELECT N'STAFF',N'PROPERTY',@property,N'Winter break key handling',N'Spare keys stay in the locked cabinet and are signed out by unit code. Please confirm you have read this.',
   '2026-12-21','2027-01-15',1,N'PUBLISHED',@coo,'2026-12-21T15:00:00'
 WHERE NOT EXISTS(SELECT 1 FROM app.Announcement WHERE Title=N'Winter break key handling');
 INSERT INTO app.Announcement(AudienceCode,ScopeTypeCode,Title,BodyText,EffectiveDate,ExpiryDate,NeedsConfirm,StateCode,ByUserKey,CreatedAtUtc)
 SELECT N'STAFF',N'COMPANY',N'Guest fee changes in January',N'The guest parking fee changes on 4 January. Front desks have the new figure in the fee schedule.',
   '2026-12-22','2027-01-31',1,N'PENDING',@coo,'2026-12-22T09:00:00'
 WHERE NOT EXISTS(SELECT 1 FROM app.Announcement WHERE Title=N'Guest fee changes in January');

 /* Who the published one was sent to: every active staff account that sees the property. */
 INSERT INTO app.Acknowledgement(AnnouncementKey,AppUserKey,PropertyKey,AskedAtUtc)
 SELECT n.AnnouncementKey,u.AppUserKey,CASE WHEN x.Properties=1 THEN @property END,n.CreatedAtUtc
 FROM app.Announcement n
 JOIN app.AppUser u ON u.UserStatusCode=N'ACTIVE' AND u.AccessDomainCode IN(N'EMPLOYEE',N'LIVING_STAFF',N'LEASING_STAFF') AND u.AppUserKey<>n.ByUserKey
 CROSS APPLY(SELECT COUNT(*) AS Properties,MAX(CASE WHEN PropertyKey=@property THEN 1 ELSE 0 END) AS Here FROM app.fnAllowedProperty(u.AppUserKey,n.CreatedAtUtc))x
 WHERE n.Title=N'Winter break key handling' AND x.Here=1
   AND NOT EXISTS(SELECT 1 FROM app.Acknowledgement k WHERE k.AnnouncementKey=n.AnnouncementKey AND k.AppUserKey=u.AppUserKey);

 INSERT INTO app.DayEntry(PropertyKey,TypeCode,DutyCode,UnitCode,BodyText,DueDate,ByUserKey,CreatedAtUtc)
 SELECT @property,s.TypeCode,s.DutyCode,s.UnitCode,s.Body,s.Due,@pm,'2026-12-21T17:00:00'
 FROM (VALUES(N'PROMISE',N'MAINTENANCE',N'B-214',N'Told the unit the heater is looked at before the afternoon.',CONVERT(date,'20261222')),
             (N'HANDOVER',N'FRONT_DESK',CONVERT(NVARCHAR(20),NULL),N'Two parcels are waiting behind the desk and the loading door sticks.',CONVERT(date,'20261222')))s(TypeCode,DutyCode,UnitCode,Body,Due)
 WHERE NOT EXISTS(SELECT 1 FROM app.DayEntry e WHERE e.PropertyKey=@property AND e.BodyText=s.Body);

 INSERT INTO app.Checklist(PropertyKey,Title,CadenceCode,DutyCode,StartDate,AddedByUserKey)
 SELECT @property,s.Title,s.Cadence,s.DutyCode,'2026-12-14',@pm
 FROM (VALUES(N'Walk the entry doors and loading area',N'DAILY',N'FRONT_DESK'),(N'Test the laundry room drains',N'WEEKLY',N'MAINTENANCE'))s(Title,Cadence,DutyCode)
 WHERE NOT EXISTS(SELECT 1 FROM app.Checklist k WHERE k.PropertyKey=@property AND k.Title=s.Title);

 COMMIT TRANSACTION;
 PRINT 'Coordination rows loaded (seed 78).';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
