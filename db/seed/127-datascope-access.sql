/*
Campus Insights - DataScope permissions and role grants (db/seed/127-datascope-access.sql), DataScope phase DS0 (docs/datascope-plan.md).
Run after db/01-schema.sql and the other seeds. DATASCOPE.USE opens DataScope (each dataset still needs its own permission); DATASCOPE.PUBLISH will publish a
starter analysis (DS8). Decision 4 of the plan also grants the Analyst role FINANCE.READ. Re-running changes nothing that is already there.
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
   (N'DATASCOPE.USE',N'Explore data in DataScope',N'Rearrange and dig into the datasets your other permissions allow.'),
   (N'DATASCOPE.PUBLISH',N'Publish DataScope analyses',N'Publish a saved analysis as a starter for others.'))v(Code,Name,Text)
  WHERE NOT EXISTS(SELECT 1 FROM app.Permission p WHERE p.PermissionCode=v.Code);
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p
  WHERE p.PermissionCode IN(N'DATASCOPE.USE',N'DATASCOPE.PUBLISH')
    AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission d WHERE d.AccessDomainCode=N'EMPLOYEE' AND d.PermissionKey=p.PermissionKey);
  /* Every Insights staff role except Investor Reporting and University Partnership (decision 5). Data Administrator is a platform domain with no analytics
     permission, so it has no dataset to open and is not granted. Who may publish is a starting choice, untuned. */
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE ((p.PermissionCode=N'DATASCOPE.USE' AND r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'ASSET_MANAGER',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ANALYST',N'MARKETING',N'FACILITIES',N'PROCUREMENT',N'DEVELOPMENT',N'LEGAL_RISK'))
      OR (p.PermissionCode=N'DATASCOPE.PUBLISH' AND r.RoleCode IN(N'COO',N'ANALYST'))
      OR (p.PermissionCode=N'FINANCE.READ' AND r.RoleCode=N'ANALYST'))
    AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
GO
SET NOEXEC OFF;
GO
