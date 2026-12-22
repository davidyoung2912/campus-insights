/*
Campus Insights - Campus Family personas seed (FAM5) (db/seed/54-family-personas.sql)
Run after db/01-schema.sql and seeds 09 and 15. Adds the two Campus Family accounts of docs/campus-family-personas-plan.md: a family supporter and a move-in delegate of the pre-arrival
demonstration resident, each recorded as given by that resident. All fictional: given names only. They hold the existing FAMILY_MEMBER role; what each may reach comes from the
relationship (Domain/ConstituentCatalog.cs). No shared data is seeded here: sharing arrives with FAM6.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'FAMILY_MEMBER') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.family.supporter')
 BEGIN
  DECLARE @Resident BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.prearrival');
  DECLARE @Profile BIGINT=(SELECT ResidentProfileKey FROM app.ResidentProfile WHERE AppUserKey=@Resident);
  IF @Profile IS NULL RAISERROR(N'The pre-arrival demonstration resident (seed 09) was not found.',16,1);

  /* The domain is set on insert, before the role is assigned, because the trigger refuses a mismatch. */
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT v.Subject,v.GivenName,v.Subject+N'@campusinsights.local',1,N'FAMILY',
         N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ=='
  FROM(VALUES(N'demo.family.supporter',N'Jordan'),(N'demo.family.delegate',N'Sasha'))v(Subject,GivenName);
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM app.AppUser u CROSS JOIN app.Role r
  WHERE u.ExternalSubject IN(N'demo.family.supporter',N'demo.family.delegate') AND r.RoleCode=N'FAMILY_MEMBER';
  INSERT INTO app.Relationship(AppUserKey,ProductCode,RelationshipCode,ResidentProfileKey,StartUtc,SourceCode,GrantedByUserKey)
  SELECT u.AppUserKey,N'family',v.Code,@Profile,'2026-01-01',v.Source,@Resident
  FROM(VALUES(N'demo.family.supporter',N'SUPPORTER',N'RESIDENT_INVITATION'),
             (N'demo.family.delegate',N'DELEGATE',N'RESIDENT_DELEGATION'))v(Subject,Code,Source)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject;

  IF (SELECT COUNT(*) FROM app.Relationship WHERE ProductCode=N'family' AND RelationshipCode IN(N'SUPPORTER',N'DELEGATE'))<>2
   RAISERROR(N'The two Campus Family relationships were not both created.',16,1);
  PRINT 'Campus Insights Campus Family personas seed (FAM5) done.';
 END
 ELSE PRINT 'Campus Insights Campus Family personas seed (FAM5) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 54-family-personas.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
