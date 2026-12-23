/*
Campus Insights - permissions for the living simulation (db/seed/123-v7-season.sql), industry expansion V7a.
Run after db/01-schema.sql and the other seeds. SEASON.RUN starts, moves and resets a season (platform administrators); SEASON.PLAY records decisions in one.
Re-running changes nothing that is already there.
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
  SELECT v.Code,v.Name,v.Text FROM(VALUES
   (N'SEASON.RUN',N'Run a simulated season',N'Start, move and reset a season that changes the demonstration data.'),
   (N'SEASON.PLAY',N'Make decisions in a simulated season',N'View a season and record decisions in it.'),
   (N'AUTOMATION.MANAGE',N'Build automations',N'Compose an automation from the allowed parts and switch another person''s on or off.'))v(Code,Name,Text)
  WHERE NOT EXISTS(SELECT 1 FROM app.Permission p WHERE p.PermissionCode=v.Code);
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT v.DomainCode,p.PermissionKey FROM(VALUES(N'PLATFORM_ADMIN',N'SEASON.RUN'),(N'PLATFORM_ADMIN',N'SEASON.PLAY'),(N'EMPLOYEE',N'SEASON.PLAY'),(N'EMPLOYEE',N'SEASON.RUN'),(N'EMPLOYEE',N'AUTOMATION.MANAGE'),(N'PLATFORM_ADMIN',N'AUTOMATION.MANAGE'))v(DomainCode,PermissionCode)
  JOIN app.Permission p ON p.PermissionCode=v.PermissionCode
  WHERE NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission d WHERE d.AccessDomainCode=v.DomainCode AND d.PermissionKey=p.PermissionKey);
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE ((r.RoleCode IN(N'EXECUTIVE',N'COO',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ASSET_MANAGER') AND p.PermissionCode=N'SEASON.PLAY')
     OR (r.RoleCode IN(N'COO',N'DATA_ADMIN') AND p.PermissionCode IN(N'SEASON.RUN',N'SEASON.PLAY'))
     OR (r.RoleCode IN(N'COO',N'REGIONAL_MANAGER',N'DATA_ADMIN') AND p.PermissionCode=N'AUTOMATION.MANAGE'))
    AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
