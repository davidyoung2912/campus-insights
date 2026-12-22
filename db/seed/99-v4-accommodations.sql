/*
Campus Insights - accommodation requests (industry expansion V4f, E22) (db/seed/99-v4-accommodations.sql)
Run after db/01-schema.sql and the earlier seeds. A year of accommodation requests as type, stage and dates, with the accommodation permissions. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'ACCOMMODATION.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'ACCOMMODATION.READ',N'Read accommodation requests',N'View the stage and dates of accommodation requests.'),
   (N'ACCOMMODATION.WORK',N'Work accommodation requests',N'Acknowledge, ask for information, record a decision for approval and schedule.'),
   (N'ACCOMMODATION.DECIDE',N'Decide accommodation requests',N'Approve or reject a decision recorded by someone else.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'ACCOMMODATION.READ',N'ACCOMMODATION.WORK',N'ACCOMMODATION.DECIDE');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'LEGAL_RISK') AND p.PermissionCode=N'ACCOMMODATION.READ')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER') AND p.PermissionCode=N'ACCOMMODATION.WORK')
     OR (r.RoleCode IN(N'LEGAL_RISK') AND p.PermissionCode=N'ACCOMMODATION.DECIDE');
 END

 IF NOT EXISTS(SELECT 1 FROM dw.FactAccommodation)
 BEGIN
  ;WITH N AS(SELECT TOP(30) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  R AS(SELECT p.PropertyKey,p.PropertyCode,N.n,(p.PropertyKey*83+N.n*47) h FROM dw.DimProperty p CROSS JOIN N AS N),
  D AS(SELECT R.PropertyKey,R.PropertyCode,R.n,R.h,DATEADD(DAY,CONVERT(int,(R.h*13)%420),CONVERT(date,'20251101')) Received FROM R AS R)
  INSERT INTO dw.FactAccommodation(RequestCode,PropertyKey,TypeCode,ReceivedDate,AcknowledgedDate,DecidedDate,OutcomeCode,DoneDate,MoveInDate)
  SELECT N'AC-'+D.PropertyCode+N'-'+CONVERT(nvarchar(6),D.n),D.PropertyKey,CHOOSE(1+CONVERT(int,D.h%7),N'ANIMAL',N'ANIMAL',N'ANIMAL',N'ACCESSIBLE_UNIT',N'ADAPTATION',N'PARKING',N'COMMUNICATION'),D.Received,
         CASE WHEN D.Received>=CONVERT(date,'20261122') AND D.h%3=0 THEN NULL ELSE DATEADD(DAY,1+CONVERT(int,D.h%5),D.Received) END,
         x.Decided,CASE WHEN x.Decided IS NULL THEN NULL ELSE CHOOSE(1+CONVERT(int,D.h%8),N'APPROVED',N'APPROVED',N'APPROVED',N'APPROVED',N'APPROVED',N'ALTERNATIVE',N'DECLINED',N'WITHDRAWN') END,
         CASE WHEN x.Decided IS NULL OR D.h%8>5 OR (D.Received>=CONVERT(date,'20261001') AND D.h%2=0) THEN NULL ELSE DATEADD(DAY,5+CONVERT(int,D.h%20),x.Decided) END,
         CASE WHEN D.h%4=0 THEN CONVERT(date,'20270815') ELSE NULL END
  FROM D AS D CROSS APPLY(SELECT CASE WHEN D.Received>=CONVERT(date,'20261110') THEN NULL ELSE DATEADD(DAY,6+CONVERT(int,D.h%18),D.Received) END Decided)x;
 END
 COMMIT TRANSACTION;
 PRINT N'accommodation requests (industry expansion V4f, E22) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
