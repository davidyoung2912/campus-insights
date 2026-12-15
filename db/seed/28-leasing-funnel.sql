/*
Campus Insights - Campus Leasing funnel seed (LSG6) (db/seed/28-leasing-funnel.sql)
Run after db/01-schema.sql (which adds app.LeasingLead.ContactedAtUtc), the main seed, seed 25 (the listings) and seed 26 (tours). Adds the staff permission LEASING.MANAGE (mark a new lead contacted, record
what happened at a tour; employee domain only, held by the property manager and the leasing manager) and a history for three properties so the funnel measures have something to show: eighteen leads
made over the last 55 days (some answered quickly, some late, some not yet, two with repeat submissions), and the staffed tours some of them booked (attended, no-show, booked and not yet recorded,
cancelled). Dates are relative to the database clock when this runs. No application hand-off is seeded: the application figures start at zero until the demonstration's own prospect hands one off.
Every person and address is fictional (lpf.N.M@campusinsights.local). One atomic transaction. It skips each part that is already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing) RAISERROR(N'Load seed 25 first.',16,1);
 IF COL_LENGTH(N'app.LeasingLead',N'ContactedAtUtc') IS NULL RAISERROR(N'Run db/01-schema.sql again first (it adds app.LeasingLead.ContactedAtUtc).',16,1);

 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASING.MANAGE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASING.MANAGE',N'Work the Campus Leasing funnel',N'Mark a new Campus Leasing lead contacted and record what happened at a staffed tour. Employee roles only; a prospect account never holds it.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode=N'LEASING.MANAGE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE r.RoleCode IN(N'PROPERTY_MANAGER',N'LEASING_MANAGER') AND p.PermissionCode=N'LEASING.MANAGE';
 END

 IF NOT EXISTS(SELECT 1 FROM app.LeasingLead WHERE Email LIKE N'lpf.%@campusinsights.local')
 BEGIN
  DECLARE @now DATETIME2(3)=SYSUTCDATETIME();
  /* The first three listed properties by code, numbered 1 to 3. */
  CREATE TABLE #LpfP(N INT PRIMARY KEY, PropertyKey BIGINT NOT NULL);
  INSERT INTO #LpfP(N,PropertyKey)
  SELECT ROW_NUMBER() OVER(ORDER BY d.PropertyCode),d.PropertyKey FROM(SELECT TOP (3) p.PropertyKey,p.PropertyCode FROM dw.DimProperty p JOIN app.LeasingListing li ON li.PropertyKey=p.PropertyKey AND li.IsPublished=1 WHERE p.IsActive=1 ORDER BY p.PropertyCode)d;
  IF (SELECT COUNT(*) FROM #LpfP)<3 RAISERROR(N'Fewer than three published properties.',16,1);

  /* N property, M lead, hrs hours until contact (NULL: not contacted), rep repeat submissions, T tour: A attended, X no-show, B booked and not recorded, C cancelled, - none. */
  CREATE TABLE #LpfL(N INT,M INT,Hrs DECIMAL(5,1) NULL,Rep INT,T CHAR(1));
  INSERT INTO #LpfL(N,M,Hrs,Rep,T) VALUES
   (1,1,2.0,0,'A'),(1,2,5.0,0,'A'),(1,3,30.0,1,'X'),(1,4,3.0,0,'A'),(1,5,NULL,0,'-'),(1,6,NULL,0,'-'),
   (2,1,26.0,0,'X'),(2,2,50.0,2,'-'),(2,3,4.0,0,'A'),(2,4,NULL,0,'B'),(2,5,6.0,0,'C'),(2,6,NULL,0,'-'),
   (3,1,1.0,0,'A'),(3,2,2.0,0,'A'),(3,3,3.0,0,'A'),(3,4,2.0,0,'X'),(3,5,8.0,0,'-'),(3,6,NULL,0,'-');

  INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,FollowUpCode,MoveInTermCode,ConsentVersion,ConsentAtUtc,SourceCode,StatusCode,CreatedAtUtc,LastSeenAtUtc,RepeatCount,ContactedAtUtc)
  SELECT p.PropertyKey,CONCAT(N'Prospect ',l.N,N'.',l.M),CONCAT(N'lpf.',l.N,N'.',l.M,N'@campusinsights.local'),N'EMAIL',NULL,N'LSG-CONSENT-1',x.Created,N'PUBLIC_SITE',
         CASE WHEN l.Hrs IS NULL THEN N'NEW' ELSE N'CONTACTED' END,x.Created,x.Created,l.Rep,CASE WHEN l.Hrs IS NULL THEN NULL ELSE DATEADD(MINUTE,CAST(l.Hrs*60 AS INT),x.Created) END
  FROM #LpfL l JOIN #LpfP p ON p.N=l.N CROSS APPLY(SELECT DATEADD(DAY,-(55-9*l.M),@now) AS Created)x;

  INSERT INTO app.LeasingTourBooking(PropertyKey,SlotDate,SlotTime,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,StatusCode,RescheduleCount,CreatedAtUtc,UpdatedAtUtc)
  SELECT p.PropertyKey,CAST(DATEADD(DAY,3,x.Created) AS DATE),'10:00',CONCAT(N'Prospect ',l.N,N'.',l.M),CONCAT(N'lpf.',l.N,N'.',l.M,N'@campusinsights.local'),N'EMAIL',N'LSG-CONSENT-1',DATEADD(HOUR,1,x.Created),
         CASE l.T WHEN 'A' THEN N'ATTENDED' WHEN 'X' THEN N'NO_SHOW' WHEN 'C' THEN N'CANCELLED' ELSE N'BOOKED' END,0,DATEADD(HOUR,1,x.Created),DATEADD(HOUR,1,x.Created)
  FROM #LpfL l JOIN #LpfP p ON p.N=l.N CROSS APPLY(SELECT DATEADD(DAY,-(55-9*l.M),@now) AS Created)x WHERE l.T<>'-';
  /* Questions (LSG7): N property, hrs hours until answered (NULL: not answered), age days since it was asked. */
  IF COL_LENGTH(N'app.LeasingQuestion',N'AnsweredAtUtc') IS NULL RAISERROR(N'Run db/01-schema.sql again first (it adds app.LeasingQuestion.AnsweredAtUtc).',16,1);
  CREATE TABLE #LpfQ(N INT,M INT,Hrs DECIMAL(5,1) NULL,AgeDays INT,Topic NVARCHAR(20));
  INSERT INTO #LpfQ(N,M,Hrs,AgeDays,Topic) VALUES
   (1,1,3.0,20,N'RENT'),(1,2,40.0,12,N'FLOOR_PLANS'),(1,3,NULL,5,N'TOURS'),
   (2,1,5.0,18,N'AMENITIES'),(2,2,NULL,9,N'APPLYING'),(2,3,NULL,0,N'AVAILABILITY'),
   (3,1,2.0,25,N'LEASE'),(3,2,4.0,10,N'ACCESSIBILITY'),(3,3,NULL,3,N'OTHER');
  INSERT INTO app.LeasingQuestion(PropertyKey,TopicCode,NoteText,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,StatusCode,CreatedAtUtc,AnsweredAtUtc)
  SELECT p.PropertyKey,q.Topic,NULL,CONCAT(N'Asker ',q.N,N'.',q.M),CONCAT(N'lpq.',q.N,N'.',q.M,N'@campusinsights.local'),N'EMAIL',N'LSG-CONSENT-1',x.Created,
         CASE WHEN q.Hrs IS NULL THEN N'NEW' ELSE N'ANSWERED' END,x.Created,CASE WHEN q.Hrs IS NULL THEN NULL ELSE DATEADD(MINUTE,CAST(q.Hrs*60 AS INT),x.Created) END
  FROM #LpfQ q JOIN #LpfP p ON p.N=q.N CROSS APPLY(SELECT DATEADD(DAY,-q.AgeDays,@now) AS Created)x;
  DROP TABLE #LpfQ;
  DROP TABLE #LpfL; DROP TABLE #LpfP;
  PRINT 'Campus Insights Campus Leasing funnel seed (LSG6) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing funnel seed (LSG6) done. Skipped the history: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 28-leasing-funnel.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
