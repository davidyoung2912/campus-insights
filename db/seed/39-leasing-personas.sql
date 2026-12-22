/*
Campus Insights - Campus Leasing personas seed (LSG8) (db/seed/39-leasing-personas.sql)
Run after db/01-schema.sql, the main seed and seed 15. Adds the seven Campus Leasing accounts of docs/campus-leasing-personas-plan.md. All fictional: given names only.
  Outside people (access domain PROSPECT, the existing LEASING.USE permission): an applicant, a co-applicant and a family supporter.
  Campus Leasing staff (access domain LEASING_STAFF, permission LEASINGTEAM.USE, held by no other domain): a consultant, a tour coordinator, a leasing manager and a marketing manager,
  each limited to the properties granted here (app.fnAllowedProperty).
Same public demo password as every other demonstration account (docs/demo-accounts.md). One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'PROSPECT') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.USE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASINGTEAM.USE',N'Work in Campus Leasing',N'Sign in to Campus Leasing as its staff and see your assigned properties. Held only by Campus Leasing staff accounts.');
  INSERT INTO app.Role(RoleCode,RoleName,PersonaCode,IsSystemRole,AccessDomainCode)
  VALUES(N'LSG_CONSULTANT',N'Campus Leasing consultant',NULL,1,N'LEASING_STAFF'),(N'LSG_TOUR_COORDINATOR',N'Campus Leasing tour coordinator',NULL,1,N'LEASING_STAFF'),
        (N'LSG_MANAGER',N'Campus Leasing manager',NULL,1,N'LEASING_STAFF'),(N'LSG_MARKETING',N'Campus Leasing marketing manager',NULL,1,N'LEASING_STAFF');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LEASING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.USE';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.AccessDomainCode=N'LEASING_STAFF' AND p.PermissionCode=N'LEASINGTEAM.USE';

  /* The domain is set on insert, before the role is assigned, because the trigger refuses a mismatch. */
  CREATE TABLE #Lsg(Subject NVARCHAR(100) NOT NULL, GivenName NVARCHAR(80) NOT NULL, DomainCode NVARCHAR(30) NOT NULL, RoleCode NVARCHAR(40) NOT NULL, RelationshipCode NVARCHAR(40) NOT NULL, SourceCode NVARCHAR(40) NOT NULL);
  INSERT INTO #Lsg VALUES
   (N'demo.leasing.applicant',N'Noor',N'PROSPECT',N'PROSPECT',N'APPLICANT',N'APPLICATION_HANDOFF'),
   (N'demo.leasing.coapplicant',N'Eli',N'PROSPECT',N'PROSPECT',N'CO_APPLICANT',N'APPLICATION_INVITATION'),
   (N'demo.leasing.supporter',N'Sam',N'PROSPECT',N'PROSPECT',N'SUPPORTER',N'PROSPECT_SHARE'),
   (N'demo.leasing.consultant',N'Alex',N'LEASING_STAFF',N'LSG_CONSULTANT',N'CONSULTANT',N'STAFF_ASSIGNMENT'),
   (N'demo.leasing.tours',N'Jules',N'LEASING_STAFF',N'LSG_TOUR_COORDINATOR',N'TOUR_COORDINATOR',N'STAFF_ASSIGNMENT'),
   (N'demo.leasing.manager',N'Harper',N'LEASING_STAFF',N'LSG_MANAGER',N'LEASING_MANAGER',N'STAFF_ASSIGNMENT'),
   (N'demo.leasing.marketing',N'Quinn',N'LEASING_STAFF',N'LSG_MARKETING',N'MARKETING_MANAGER',N'STAFF_ASSIGNMENT');
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT Subject,GivenName,Subject+N'@campusinsights.local',1,DomainCode,
         N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ=='
  FROM #Lsg;
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM #Lsg l JOIN app.AppUser u ON u.ExternalSubject=l.Subject JOIN app.Role r ON r.RoleCode=l.RoleCode;
  INSERT INTO app.Relationship(AppUserKey,ProductCode,RelationshipCode,StartUtc,SourceCode)
  SELECT u.AppUserKey,N'leasing',l.RelationshipCode,'2026-01-01',l.SourceCode FROM #Lsg l JOIN app.AppUser u ON u.ExternalSubject=l.Subject;

  /* Staff scope: the consultant has two properties, the tour coordinator one, the manager four, the marketing manager the East region. */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROPERTY',p.PropertyKey,N'ALLOW','2026-01-01',N'demo.seed'
  FROM(VALUES(N'demo.leasing.consultant',N'E-001'),(N'demo.leasing.consultant',N'E-002'),(N'demo.leasing.tours',N'E-001'),
             (N'demo.leasing.manager',N'E-001'),(N'demo.leasing.manager',N'E-002'),(N'demo.leasing.manager',N'E-003'),(N'demo.leasing.manager',N'E-004'))v(Subject,PropertyCode)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'REGION',r.RegionKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimRegion r
  WHERE u.ExternalSubject=N'demo.leasing.marketing' AND r.RegionCode=N'EAST';

  IF (SELECT COUNT(*) FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey JOIN #Lsg l ON l.Subject=u.ExternalSubject)<>7
     OR (SELECT COUNT(*) FROM app.UserScopeGrant g JOIN app.AppUser u ON u.AppUserKey=g.AppUserKey WHERE u.AccessDomainCode=N'LEASING_STAFF')<>8
   RAISERROR(N'The Campus Leasing accounts or their property grants were not all created.',16,1);
  DROP TABLE #Lsg;
  PRINT 'Campus Insights Campus Leasing personas seed (LSG8) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing personas seed (LSG8) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 39-leasing-personas.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
