/*
Campus Insights - conduct and community standards (industry expansion V4e, E21) (db/seed/98-v4-conduct.sql)
Run after db/01-schema.sql and the earlier seeds. Eighteen months of coded conduct cases by building, with the conduct permissions. All records are fictional.
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'CONDUCT.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'CONDUCT.READ',N'Read conduct',N'View coded conduct cases and counts.'),
   (N'CONDUCT.WORK',N'Work conduct',N'Log a concern code, record a notice and a follow-up and close with an outcome.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'CONDUCT.READ',N'CONDUCT.WORK');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'LEGAL_RISK') AND p.PermissionCode=N'CONDUCT.READ')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'LEGAL_RISK') AND p.PermissionCode=N'CONDUCT.WORK');
 END

 IF NOT EXISTS(SELECT 1 FROM dw.FactConductCase)
 BEGIN
  /* A few cases a building a month; one building at E-002 has a quiet-hours cluster in the autumn of 2026. */
  ;WITH B AS(SELECT b.BuildingKey,b.PropertyKey,p.PropertyCode,ROW_NUMBER() OVER(PARTITION BY b.PropertyKey ORDER BY b.BuildingKey) n FROM dw.DimBuilding b JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey),
  N AS(SELECT TOP(90) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  C AS(SELECT B.BuildingKey,B.PropertyKey,B.PropertyCode,N.n,(B.BuildingKey*61+N.n*97) h,N'G' Src FROM B AS B CROSS JOIN N AS N WHERE N.n<=25
       UNION ALL SELECT B.BuildingKey,B.PropertyKey,B.PropertyCode,100+N.n,N.n*37,N'X' FROM B AS B CROSS JOIN N AS N WHERE B.PropertyCode=N'E-002' AND B.n=1 AND N.n<=40),
  D AS(SELECT C.BuildingKey,C.PropertyKey,C.PropertyCode,C.n,C.h,
         CASE WHEN C.Src=N'X' THEN N'QUIET_HOURS' ELSE CHOOSE(1+CONVERT(int,C.h%9),N'QUIET_HOURS',N'QUIET_HOURS',N'QUIET_HOURS',N'GUESTS',N'PETS',N'SMOKING',N'PARKING',N'TRASH',N'COMMON_AREA') END Type,
         DATEADD(HOUR,CONVERT(int,CASE WHEN C.h%3=0 THEN 23 ELSE 18+C.h%8 END),CONVERT(datetime2(0),CASE WHEN C.Src=N'X' THEN DATEADD(DAY,CONVERT(int,C.h%75),CONVERT(date,'20260915')) ELSE DATEADD(DAY,CONVERT(int,(C.h*7)%600),CONVERT(date,'20250601')) END)) Happened FROM C AS C)
  INSERT INTO dw.FactConductCase(CaseCode,PropertyKey,BuildingKey,TypeCode,OccurredAtUtc,NoticeDate,FollowUpDueDate,ClosedDate,OutcomeCode,IsRepeat)
  SELECT N'CD-'+D.PropertyCode+N'-'+CONVERT(nvarchar(12),ROW_NUMBER() OVER(PARTITION BY D.PropertyKey ORDER BY D.Happened,D.BuildingKey,D.n)),D.PropertyKey,D.BuildingKey,D.Type,D.Happened,
         CASE WHEN D.h%4=0 THEN NULL ELSE DATEADD(DAY,1,CONVERT(date,D.Happened)) END,DATEADD(DAY,14,CONVERT(date,D.Happened)),
         CASE WHEN D.h%11=0 THEN NULL ELSE DATEADD(DAY,3+CONVERT(int,D.h%12),CONVERT(date,D.Happened)) END,
         CASE WHEN D.h%11=0 THEN NULL ELSE CHOOSE(1+CONVERT(int,D.h%5),N'REMINDER',N'REMINDER',N'WARNING',N'FEE',N'NO_ACTION') END,CASE WHEN D.h%6=0 THEN 1 ELSE 0 END
  FROM D AS D;
 END
 COMMIT TRANSACTION;
 PRINT N'conduct and community standards (industry expansion V4e, E21) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
