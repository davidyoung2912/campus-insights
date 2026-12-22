/*
Campus Insights - Campus Living personas seed (LVP1) (db/seed/48-living-personas.sql)
Run after db/01-schema.sql, the main seed and seeds 15 and 35. Adds the four Campus Living accounts of docs/campus-living-personas-plan.md. All fictional: given names only.
  A roommate (access domain HOUSEHOLD, permission HOUSEHOLD.USE): the household member Ines in Maya's home, who holds no lease.
  Campus Living staff (access domain LIVING_STAFF, permission LIVINGTEAM.USE, held by no other domain): a community assistant, a community manager and a front desk coordinator,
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
 IF NOT EXISTS(SELECT 1 FROM app.HouseholdMember WHERE FirstName=N'Ines') RAISERROR(N'Load the Campus Living household seed first (seed 35).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LIVINGTEAM.USE')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'HOUSEHOLD.USE',N'Share a household',N'Sign in to Campus Living as a roommate and see what the household chooses to share. Held only by roommate accounts.'),
        (N'LIVINGTEAM.USE',N'Work in Campus Living',N'Sign in to Campus Living as its staff and see your assigned properties. Held only by Campus Living staff accounts.');
  INSERT INTO app.Role(RoleCode,RoleName,PersonaCode,IsSystemRole,AccessDomainCode)
  VALUES(N'LVG_ROOMMATE',N'Campus Living roommate',NULL,1,N'HOUSEHOLD'),(N'LVG_ASSISTANT',N'Campus Living community assistant',NULL,1,N'LIVING_STAFF'),
        (N'LVG_MANAGER',N'Campus Living community manager',NULL,1,N'LIVING_STAFF'),(N'LVG_DESK',N'Campus Living front desk coordinator',NULL,1,N'LIVING_STAFF');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT v.DomainCode,p.PermissionKey FROM(VALUES(N'HOUSEHOLD',N'HOUSEHOLD.USE'),(N'LIVING_STAFF',N'LIVINGTEAM.USE'))v(DomainCode,Code) JOIN app.Permission p ON p.PermissionCode=v.Code;
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,d.PermissionKey FROM app.Role r JOIN app.AccessDomainPermission d ON d.AccessDomainCode=r.AccessDomainCode WHERE r.AccessDomainCode IN(N'HOUSEHOLD',N'LIVING_STAFF');

  /* The domain is set on insert, before the role is assigned, because the trigger refuses a mismatch. */
  CREATE TABLE #Lvg(Subject NVARCHAR(100) NOT NULL, GivenName NVARCHAR(80) NOT NULL, DomainCode NVARCHAR(30) NOT NULL, RoleCode NVARCHAR(40) NOT NULL, RelationshipCode NVARCHAR(40) NOT NULL, SourceCode NVARCHAR(40) NOT NULL);
  INSERT INTO #Lvg VALUES
   (N'demo.living.roommate',N'Ines',N'HOUSEHOLD',N'LVG_ROOMMATE',N'ROOMMATE',N'HOUSEHOLD_OCCUPANCY'),
   (N'demo.living.assistant',N'Devon',N'LIVING_STAFF',N'LVG_ASSISTANT',N'COMMUNITY_ASSISTANT',N'STAFF_ASSIGNMENT'),
   (N'demo.living.manager',N'Rowan',N'LIVING_STAFF',N'LVG_MANAGER',N'COMMUNITY_MANAGER',N'STAFF_ASSIGNMENT'),
   (N'demo.living.desk',N'Avery',N'LIVING_STAFF',N'LVG_DESK',N'FRONT_DESK',N'STAFF_ASSIGNMENT');
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT Subject,GivenName,Subject+N'@campusinsights.local',1,DomainCode,
         N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ=='
  FROM #Lvg;
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM #Lvg l JOIN app.AppUser u ON u.ExternalSubject=l.Subject JOIN app.Role r ON r.RoleCode=l.RoleCode;
  INSERT INTO app.Relationship(AppUserKey,ProductCode,RelationshipCode,StartUtc,SourceCode)
  SELECT u.AppUserKey,N'living',l.RelationshipCode,'2026-01-01',l.SourceCode FROM #Lvg l JOIN app.AppUser u ON u.ExternalSubject=l.Subject;

  /* The roommate is the Ines already in Maya's home, so the household's size and chore rota do not change. */
  UPDATE m SET m.AppUserKey=u.AppUserKey
  FROM app.HouseholdMember m JOIN app.ResidentHousehold h ON h.ResidentHouseholdKey=m.ResidentHouseholdKey CROSS JOIN app.AppUser u
  WHERE h.HouseholdLabel=N'Maya''s home' AND m.FirstName=N'Ines' AND m.ResidentProfileKey IS NULL AND u.ExternalSubject=N'demo.living.roommate';

  /* Staff scope: all three work at E-001, where the demonstration residents live; the community manager also has E-002 to E-004. */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'PROPERTY',p.PropertyKey,N'ALLOW','2026-01-01',N'demo.seed'
  FROM(VALUES(N'demo.living.assistant',N'E-001'),(N'demo.living.desk',N'E-001'),
             (N'demo.living.manager',N'E-001'),(N'demo.living.manager',N'E-002'),(N'demo.living.manager',N'E-003'),(N'demo.living.manager',N'E-004'))v(Subject,PropertyCode)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;

  IF (SELECT COUNT(*) FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey JOIN #Lvg l ON l.Subject=u.ExternalSubject)<>4
     OR (SELECT COUNT(*) FROM app.UserScopeGrant g JOIN app.AppUser u ON u.AppUserKey=g.AppUserKey WHERE u.AccessDomainCode=N'LIVING_STAFF')<>6
     OR (SELECT COUNT(*) FROM app.HouseholdMember WHERE AppUserKey IS NOT NULL)<>1
   RAISERROR(N'The Campus Living accounts, property grants or household link were not all created.',16,1);
  DROP TABLE #Lvg;
  PRINT 'Campus Insights Campus Living personas seed (LVP1) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living personas seed (LVP1) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 48-living-personas.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
