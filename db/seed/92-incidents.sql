/*
Campus Insights - incident command and resident notices (collaboration C6) (db/seed/92-incidents.sql)
Run after db/01-schema.sql and seed 91. The permission to declare an incident, one open leak and one reviewed storm at E-001, and one resident notice waiting for approval.
Re-running changes nothing that is already there. Everyone and everything is fictional. One atomic transaction.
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
 INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
 SELECT N'INCIDENT.MANAGE',N'Declare and run incidents',N'Declare a storm, leak or outage at a property and manage its severity, status line and close.'
 WHERE NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'INCIDENT.MANAGE');
 INSERT INTO app.RolePermission(RoleKey,PermissionKey)
 SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
 WHERE r.RoleCode IN(N'COO',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'FACILITIES') AND p.PermissionCode=N'INCIDENT.MANAGE'
   AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
 SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p
 WHERE p.PermissionCode=N'INCIDENT.MANAGE' AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission x WHERE x.AccessDomainCode=N'EMPLOYEE' AND x.PermissionKey=p.PermissionKey);

 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @coo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
 DECLARE @property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @pm IS NULL OR @coo IS NULL OR @property IS NULL RAISERROR(N'Load seed 60 first.',16,1);
 DECLARE @maintenance BIGINT=ISNULL((SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@property,N'MAINTENANCE','2026-12-21T12:00:00') ORDER BY CandidateRank),@pm);
 DECLARE @community BIGINT=ISNULL((SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@property,N'COMMUNITY','2026-12-21T12:00:00') ORDER BY CandidateRank),@coo);
 DECLARE @incident BIGINT;

 IF NOT EXISTS(SELECT 1 FROM app.Incident WHERE Title=N'Burst pipe on the second floor of building B')
 BEGIN
  INSERT INTO app.Incident(TypeCode,SeverityCode,Title,StateCode,DeclaredByUserKey,DeclaredAtUtc,ReportDueAtUtc,StatusText,StatusStateCode,StatusByUserKey,StatusApprovedByUserKey,StatusAtUtc)
  VALUES(N'LEAK',N'MINOR',N'Burst pipe on the second floor of building B',N'OPEN',@pm,'2026-12-22T08:00:00','2026-12-23T08:00:00',
    N'Water is off on the second floor of building B while a pipe is repaired. Staff will update you today.',N'APPROVED',@community,
    CASE WHEN @community<>@pm THEN @pm ELSE @coo END,'2026-12-22T08:40:00');
  SET @incident=SCOPE_IDENTITY();
  INSERT INTO app.IncidentProperty(IncidentKey,PropertyKey) VALUES(@incident,@property);
  INSERT INTO app.IncidentRole(IncidentKey,RoleCode,AppUserKey,SinceUtc)
  VALUES(@incident,N'LEAD',@pm,'2026-12-22T08:00:00'),(@incident,N'OPERATIONS',@maintenance,'2026-12-22T08:00:00'),(@incident,N'COMMUNICATIONS',@community,'2026-12-22T08:00:00'),(@incident,N'RECORDS',@pm,'2026-12-22T08:00:00');
  INSERT INTO app.IncidentTask(IncidentKey,PhaseCode,StepCode,RoleCode,Title,CreatedAtUtc,DoneByUserKey,DoneAtUtc)
  VALUES(@incident,N'DURING',N'ISOLATE',N'OPERATIONS',N'Isolate the water and dry affected units','2026-12-22T08:00:00',@maintenance,'2026-12-22T08:30:00'),
    (@incident,N'DURING',N'AFFECTED',N'OPERATIONS',N'List affected units','2026-12-22T08:00:00',NULL,NULL),
    (@incident,N'DURING',N'RECORD',N'RECORDS',N'Keep the log and note what was damaged','2026-12-22T08:00:00',NULL,NULL);
  INSERT INTO app.IncidentLogEntry(IncidentKey,KindCode,BodyText,ByUserKey,AtUtc)
  VALUES(@incident,N'DECLARED',N'Burst pipe on the second floor of building B',@pm,'2026-12-22T08:00:00'),
    (@incident,N'TASK',N'Done: Isolate the water and dry affected units',@maintenance,'2026-12-22T08:30:00'),
    (@incident,N'STATUS',N'The status line was approved',@pm,'2026-12-22T08:40:00');
  INSERT INTO app.SituationReport(IncidentKey,ReportNumber,HappeningText,DoingText,NextText,ByUserKey,AtUtc)
  VALUES(@incident,1,N'A supply pipe failed above two second-floor units.',N'Water isolated, dehumidifiers running.',N'Plumber expected this afternoon.',@pm,'2026-12-22T09:00:00');
  INSERT INTO app.IncidentCheck(IncidentKey,AppUserKey,AskedAtUtc,AnsweredAtUtc)
  SELECT @incident,v.UserKey,'2026-12-22T08:00:00',CASE WHEN v.UserKey=@pm THEN CONVERT(DATETIME2(3),'2026-12-22T08:05:00') END
  FROM (SELECT @pm AS UserKey UNION SELECT @maintenance UNION SELECT @community)v;

  INSERT INTO app.ResidentNotice(PropertyKey,IncidentKey,TemplateCode,AudienceKind,AudienceCode,TitleText,BodyText,StateCode,ByUserKey,CreatedAtUtc)
  VALUES(@property,@incident,N'INCIDENT',N'PROPERTY',NULL,N'An incident at your building',
    N'Something is affecting your building. In an emergency call the emergency services first. What is happening: A pipe is being repaired. What to do: Use the ground-floor taps. When you will hear more: This afternoon.',
    N'PENDING',@community,'2026-12-22T09:10:00');
 END;

 IF NOT EXISTS(SELECT 1 FROM app.Incident WHERE Title=N'Autumn storm and roof damage')
 BEGIN
  INSERT INTO app.Incident(TypeCode,SeverityCode,Title,StateCode,DeclaredByUserKey,DeclaredAtUtc,StoodDownAtUtc,ClosedAtUtc)
  VALUES(N'STORM',N'SERIOUS',N'Autumn storm and roof damage',N'CLOSED',@coo,'2026-11-09T18:00:00','2026-11-10T16:00:00','2026-11-13T11:00:00');
  SET @incident=SCOPE_IDENTITY();
  INSERT INTO app.IncidentProperty(IncidentKey,PropertyKey) VALUES(@incident,@property);
  INSERT INTO app.IncidentRole(IncidentKey,RoleCode,AppUserKey,SinceUtc)
  VALUES(@incident,N'LEAD',@coo,'2026-11-09T18:00:00'),(@incident,N'OPERATIONS',@maintenance,'2026-11-09T18:00:00'),(@incident,N'COMMUNICATIONS',@community,'2026-11-09T18:00:00'),(@incident,N'RECORDS',@pm,'2026-11-09T18:00:00');
  INSERT INTO app.IncidentLogEntry(IncidentKey,KindCode,BodyText,ByUserKey,AtUtc)
  VALUES(@incident,N'DECLARED',N'Autumn storm and roof damage',@coo,'2026-11-09T18:00:00'),(@incident,N'STOOD_DOWN',N'The incident was stood down',@coo,'2026-11-10T16:00:00'),
    (@incident,N'REVIEW',N'The review was recorded and the incident closed',@coo,'2026-11-13T11:00:00');
  INSERT INTO app.IncidentReview(IncidentKey,WentWellText,ToChangeText,PlaybookText,ByUserKey,AtUtc)
  VALUES(@incident,N'Ground floors were checked within the hour.',N'The roofing vendor contact was out of date.',N'Add a step to confirm vendor contacts when a storm is forecast.',@coo,'2026-11-13T11:00:00');
  INSERT INTO app.IncidentTask(IncidentKey,PhaseCode,RoleCode,Title,DueDate,CreatedAtUtc)
  VALUES(@incident,N'AFTER',N'RECORDS',N'Update the roofing vendor contact','2026-11-27','2026-11-13T11:00:00');
 END;
 COMMIT TRANSACTION;
 PRINT N'Incident rows loaded (seed 92).';
END TRY
BEGIN CATCH
 IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
