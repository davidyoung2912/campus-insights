/*
Campus Insights - the Campus apps seed (CE4) (db/seed/15-constituents.sql)
Run after db/01-schema.sql and the earlier seeds (it needs the demonstration residents of seed 09). All people and organizations are fictional: given names only, no surnames,
contacts or photographs. Adds the four outside-audience access domains' permissions (FAMILY.USE, CREW.USE, LEASING.USE, CONNECT.USE, one each, held by no other domain), a role for
each, two organizations (a field-services company and a university housing office), nine demonstration accounts and their relationships:
  Campus Family: a guarantor, an authorized payer and an emergency contact, each tied to Maya (the pre-arrival demonstration resident of seed 09).
  Campus Crew: a vendor administrator, a dispatcher and a field technician of one company.
  Campus Leasing: one verified prospect (a visitor has no account and needs none).
  Campus Connect: a housing director and a facilities representative of one university.
Same public demo password as every other demonstration account (docs/demo-accounts.md).
One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ResidentProfile) RAISERROR(N'Load the Campus Living residents first (seed 09).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'FAMILY_MEMBER')
 BEGIN
  /* One permission and one role per audience. Each permission belongs to exactly one access domain, so no other domain can hold it (the trigger and the domain table agree). */
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'FAMILY.USE',N'Use Campus Family',N'See the tasks and information your own relationship to a resident allows. Held only by family accounts.'),
        (N'CREW.USE',N'Use Campus Crew',N'See the work assigned to you or your company. Held only by vendor accounts.'),
        (N'LEASING.USE',N'Use Campus Leasing',N'Save choices, book tours and hand off to an application as a verified prospect. Held only by prospect accounts.'),
        (N'CONNECT.USE',N'Use Campus Connect',N'See the partnership information your agreement allows. Held only by partner portal accounts.');
  INSERT INTO app.Role(RoleCode,RoleName,PersonaCode,IsSystemRole,AccessDomainCode)
  VALUES(N'FAMILY_MEMBER',N'Campus Family member',NULL,1,N'FAMILY'),(N'CREW_MEMBER',N'Campus Crew member',NULL,1,N'VENDOR'),
        (N'PROSPECT',N'Campus Leasing prospect',NULL,1,N'PROSPECT'),(N'CONNECT_PARTNER',N'Campus Connect partner',NULL,1,N'CONNECT');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM(VALUES(N'FAMILY_MEMBER',N'FAMILY.USE'),(N'CREW_MEMBER',N'CREW.USE'),(N'PROSPECT',N'LEASING.USE'),(N'CONNECT_PARTNER',N'CONNECT.USE'))v(RoleCode,PermissionCode)
  JOIN app.Role r ON r.RoleCode=v.RoleCode JOIN app.Permission p ON p.PermissionCode=v.PermissionCode;
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT v.DomainCode,p.PermissionKey FROM(VALUES(N'FAMILY',N'FAMILY.USE'),(N'VENDOR',N'CREW.USE'),(N'PROSPECT',N'LEASING.USE'),(N'CONNECT',N'CONNECT.USE'))v(DomainCode,PermissionCode)
  JOIN app.Permission p ON p.PermissionCode=v.PermissionCode;

  INSERT INTO app.Organization(OrganizationTypeCode,OrganizationName) VALUES(N'VENDOR',N'Brightwork Field Services'),(N'UNIVERSITY',N'Valley University Housing Office');

  /* Nine demonstration accounts (the domain is set on insert, before the role is assigned, because the trigger refuses a mismatch). */
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT v.Subject,v.GivenName,v.Subject+N'@campusinsights.local',1,v.DomainCode,
         N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ=='
  FROM(VALUES(N'demo.family.guarantor',N'Dana',N'FAMILY'),(N'demo.family.payer',N'Robin',N'FAMILY'),(N'demo.family.emergency',N'Lee',N'FAMILY'),
             (N'demo.crew.admin',N'Avery',N'VENDOR'),(N'demo.crew.dispatcher',N'Morgan',N'VENDOR'),(N'demo.crew.technician',N'Casey',N'VENDOR'),
             (N'demo.leasing.verified',N'Taylor',N'PROSPECT'),
             (N'demo.connect.director',N'Jamie',N'CONNECT'),(N'demo.connect.facilities',N'Riley',N'CONNECT'))v(Subject,GivenName,DomainCode);
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM app.AppUser u JOIN app.Role r ON r.AccessDomainCode=u.AccessDomainCode
  WHERE r.RoleCode IN(N'FAMILY_MEMBER',N'CREW_MEMBER',N'PROSPECT',N'CONNECT_PARTNER');

  /* The relationships. RelationshipCode is what the server's catalogue (Domain/ConstituentCatalog.cs) turns into tabs; the source says where the relationship came from
     (a lease record, a vendor onboarding, a verified lead, an agreement). Family relationships are about the pre-arrival resident of seed 09 and name no one. */
  INSERT INTO app.Relationship(AppUserKey,ProductCode,RelationshipCode,OrganizationKey,ResidentProfileKey,StartUtc,SourceCode)
  SELECT u.AppUserKey,v.Product,v.Code,o.OrganizationKey,rp.ResidentProfileKey,'2026-01-01',v.Source
  FROM(VALUES(N'demo.family.guarantor',N'family',N'GUARANTOR',NULL,N'demo.living.prearrival',N'LEASE_GUARANTY_RECORD'),
             (N'demo.family.payer',N'family',N'PAYER',NULL,N'demo.living.prearrival',N'LEASE_PAYER_AUTHORIZATION'),
             (N'demo.family.emergency',N'family',N'EMERGENCY',NULL,N'demo.living.prearrival',N'RESIDENT_EMERGENCY_CONTACT'),
             (N'demo.crew.admin',N'crew',N'ADMIN',N'Brightwork Field Services',NULL,N'VENDOR_ONBOARDING'),
             (N'demo.crew.dispatcher',N'crew',N'DISPATCHER',N'Brightwork Field Services',NULL,N'VENDOR_ONBOARDING'),
             (N'demo.crew.technician',N'crew',N'TECHNICIAN',N'Brightwork Field Services',NULL,N'VENDOR_ONBOARDING'),
             (N'demo.leasing.verified',N'leasing',N'VERIFIED',NULL,NULL,N'VERIFIED_LEAD'),
             (N'demo.connect.director',N'connect',N'DIRECTOR',N'Valley University Housing Office',NULL,N'PARTNER_AGREEMENT'),
             (N'demo.connect.facilities',N'connect',N'FACILITIES',N'Valley University Housing Office',NULL,N'PARTNER_AGREEMENT'))v(Subject,Product,Code,OrgName,ResidentSubject,Source)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject
  LEFT JOIN app.Organization o ON o.OrganizationName=v.OrgName
  LEFT JOIN app.AppUser ru ON ru.ExternalSubject=v.ResidentSubject
  LEFT JOIN app.ResidentProfile rp ON rp.AppUserKey=ru.AppUserKey;
  IF (SELECT COUNT(*) FROM app.Relationship)<>9 OR EXISTS(SELECT 1 FROM app.Relationship WHERE ProductCode=N'family' AND ResidentProfileKey IS NULL)
   RAISERROR(N'The nine Campus apps relationships were not all created; check that seed 09 loaded the pre-arrival resident.',16,1);

  PRINT 'Campus Insights Campus apps seed (CE4) done.';
 END
 ELSE PRINT 'Campus Insights Campus apps seed (CE4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 15-constituents.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
