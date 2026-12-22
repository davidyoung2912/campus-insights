/*
Campus Insights - Campus Leasing tour day seed (LSG14) (db/seed/45-leasing-tour-day.sql)
Run after db/01-schema.sql and seeds 26, 39 and 40. Adds the permission LEASINGTEAM.TOURS to the tour coordinator role; a tour site, route, talking points and model units for E-001 and E-002; and a few
tours around the load date so the day is not empty, one of them with a simulated self-guided credential. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.tours') RAISERROR(N'Load seed 39 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingTourWindow) RAISERROR(N'Load seed 26 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.TOURS')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASINGTEAM.TOURS',N'Run Campus Leasing tour days',N'Read and run the tours at your assigned properties. Held by the Campus Leasing tour coordinator role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LEASING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.TOURS';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LSG_TOUR_COORDINATOR' AND p.PermissionCode=N'LEASINGTEAM.TOURS';

  DECLARE @Now DATETIME2(3)=SYSUTCDATETIME();
  DECLARE @Today DATE=CAST(@Now AS DATE);
  DECLARE @E1 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');

  INSERT INTO app.LeasingTourSite(PropertyKey,MeetingPointText,AccessText,EmergencyText,RouteVersion,ReviewedOn,SelfGuided)
  SELECT PropertyKey,N'The leasing desk in the main lobby',N'Step-free entry at the front door. The lift serves every floor.',N'For an emergency call the local emergency number first, then tell the property team. This app is not an emergency service.',2,'2026-11-30',
         CASE WHEN PropertyCode=N'E-001' THEN 1 ELSE 0 END
  FROM dw.DimProperty WHERE PropertyCode IN(N'E-001',N'E-002');

  INSERT INTO app.LeasingTourStop(PropertyKey,KindCode,SortNumber,StopName,PointsText,NeedsLiveCheck,ClosedText,AlternativeText)
  SELECT p.PropertyKey,v.K,v.N,v.S,v.T,v.L,v.C,v.A FROM dw.DimProperty p CROSS JOIN(VALUES
   (N'STOP',1,N'Lobby and mail room',N'Where parcels are held and how visitors are let in.',0,NULL,NULL),
   (N'STOP',2,N'Model unit',N'Room sizes, furniture included and storage. Say which plan the model shows.',0,NULL,NULL),
   (N'STOP',3,N'Study lounge',N'Open to residents at all hours. Group rooms are booked in the resident app.',0,NULL,NULL),
   (N'STOP',4,N'Rooftop deck',N'Seating and the view of campus.',0,N'Closed for winter resurfacing.',N'Show the second-floor courtyard instead.'),
   (N'STOP',5,N'Fitness room',N'Hours and the induction a resident completes once.',0,NULL,NULL),
   (N'TOPIC',1,N'Rent and fees',N'Quote the published rent and each published fee with its date. Never add them into one total or promise a discount.',1,NULL,NULL),
   (N'TOPIC',2,N'Availability',N'Say it is a dated estimate and check the current figure before answering.',1,NULL,NULL),
   (N'TOPIC',3,N'Included services',N'Name only the utilities listed on the property facts.',0,NULL,NULL),
   (N'TOPIC',4,N'Repairs and work in progress',N'Do not give a finish date. Check the current status with the property team.',1,NULL,NULL),
   (N'TOPIC',5,N'Guests and quiet hours',N'Point to the written policy and offer to send a copy.',0,NULL,NULL)) v(K,N,S,T,L,C,A)
  WHERE p.PropertyCode IN(N'E-001',N'E-002');

  INSERT INTO app.LeasingTourUnit(PropertyKey,UnitLabel)
  SELECT p.PropertyKey,v.U FROM dw.DimProperty p CROSS JOIN(VALUES(N'Model unit 214'),(N'Model unit 318')) v(U) WHERE p.PropertyCode IN(N'E-001',N'E-002');

  /* Around the load date: one passed and not yet recorded, three today, one tomorrow. */
  DECLARE @T TABLE(Who NVARCHAR(80),Mail NVARCHAR(254),Offset INT,At TIME(0),Party TINYINT,Need NVARCHAR(12),Host NVARCHAR(80),Follow NVARCHAR(10));
  INSERT INTO @T VALUES
   (N'Visitor Ada',N'tour.ada@campusinsights.local',-1,'10:00',2,NULL,N'Jordan (leasing team)',N'EMAIL'),
   (N'Visitor Ben',N'tour.ben@campusinsights.local',0,'10:00',1,NULL,N'Jordan (leasing team)',N'EMAIL'),
   (N'Visitor Cleo',N'tour.cleo@campusinsights.local',0,'14:00',3,N'STEP_FREE',N'Sam (leasing team)',N'EMAIL'),
   (N'Visitor Dev',N'tour.dev@campusinsights.local',0,'16:00',1,NULL,NULL,N'NONE'),
   (N'Demo applicant',N'demo.leasing.applicant@campusinsights.local',1,'10:00',1,NULL,N'Jordan (leasing team)',N'EMAIL');
  INSERT INTO app.LeasingTourBooking(PropertyKey,SlotDate,SlotTime,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,CreatedAtUtc,UpdatedAtUtc)
  SELECT @E1,DATEADD(DAY,Offset,@Today),At,Who,Mail,Follow,N'LSG-CONSENT-1',DATEADD(DAY,-3,@Now),DATEADD(DAY,-3,@Now),DATEADD(DAY,-3,@Now) FROM @T;
  UPDATE b SET PartySize=t.Party,AccessNeedCode=t.Need,HostName=t.Host
  FROM app.LeasingTourBooking b JOIN @T t ON t.Mail=b.Email;

  INSERT INTO app.LeasingTourCredential(LeasingTourBookingKey,LastFour,IssuedAtUtc)
  SELECT LeasingTourBookingKey,'4821',DATEADD(DAY,-1,@Now) FROM app.LeasingTourBooking WHERE Email=N'tour.ada@campusinsights.local';
  INSERT INTO app.LeasingTourAccessEvent(LeasingTourCredentialKey,KindCode,ResourceText,AtUtc)
  SELECT c.LeasingTourCredentialKey,v.K,N'Lobby door (simulated)',DATEADD(HOUR,v.H,@Now) FROM app.LeasingTourCredential c CROSS JOIN(VALUES(N'ISSUED',-24),(N'DENIED',-20)) v(K,H) WHERE c.LastFour='4821';
  PRINT 'Campus Insights Campus Leasing tour day seed (LSG14) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing tour day seed (LSG14) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 45-leasing-tour-day.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
