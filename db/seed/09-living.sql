/*
Campus Insights - Campus Living residents seed (Campus Living CL2) (db/seed/09-living.sql)
Run after db/01-schema.sql and the earlier seeds (it needs the resident accounts of seed 03). All people are fictional: given names only, no surnames, contacts or photographs.
Adds the RESIDENT access domain's permission (LIVING.USE), the RESIDENT role and six demonstration residents, one in each lease phase. Their lease dates and milestones are
day offsets from today, so each stays in its phase however long the database sits (the stage rules are in Domain/LivingStageRules.cs). Same public demo password as every
other demonstration account (docs/demo-accounts.md).
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset (but a database made before CL2 needs the new
db/01-schema.sql first, which a reset gives you).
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimResidentAccount) RAISERROR(N'Load the resident accounts first (seed 03).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'RESIDENT')
 BEGIN
  /* The RESIDENT domain holds one permission, and no other domain holds it: seed 01 gave the EMPLOYEE domain every permission that existed then, and this one did not exist. */
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LIVING.USE',N'Use Campus Living',N'Read and act on your own Campus Living record: your lease phase, requests and notices. Held only by residents.');
  INSERT INTO app.Role(RoleCode,RoleName,PersonaCode,IsSystemRole,AccessDomainCode) VALUES(N'RESIDENT',N'Campus Living resident',NULL,1,N'RESIDENT');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'RESIDENT' AND p.PermissionCode=N'LIVING.USE';
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'RESIDENT',PermissionKey FROM app.Permission WHERE PermissionCode=N'LIVING.USE';

  /* Six demonstration residents (the domain is set on insert, before the role is assigned, because the trigger refuses a mismatch). */
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT v.Subject,v.GivenName,v.Subject+N'@campusinsights.local',1,N'RESIDENT',
         N'pbkdf2$600000$z9cHRL9RRVeznAdMRzGWXg==$8ALj/C7JViJuYq68oAJoUFlOmTrsQPuKKS0FZQmrZmQkje8gfcXMZKNxkYYMFgmHpCWYF03gNDfikT3xI9nuTQ=='
  FROM(VALUES(N'demo.living.prearrival',N'Maya'),(N'demo.living.movein',N'Jordan'),(N'demo.living.daily',N'Priya'),
             (N'demo.living.community',N'Mateo'),(N'demo.living.renewal',N'Chloe'),(N'demo.living.moveout',N'Sam'))v(Subject,GivenName);
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
  SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM app.AppUser u CROSS JOIN app.Role r WHERE u.AccessDomainCode=N'RESIDENT' AND r.RoleCode=N'RESIDENT';

  /* The story each tells (offsets are days from today; negative is the past). Each is linked to a Harborstone (E-001) resident account, so the unit and lease are real.
     Maya: move-in in 12 days. Jordan: day 2. Priya: day 20. Mateo: day 120. Chloe: renewal offered 5 days ago, lease ends in 90 days. Sam: lease ends in 18 days. */
  INSERT INTO app.ResidentProfile(AppUserKey,ResidentAccountKey,IsDemo,LeaseStartOffsetDays,LeaseEndOffsetDays,MoveInOffsetDays,LastSeenStageCode)
  SELECT u.AppUserKey,a.ResidentAccountKey,1,v.StartDays,v.EndDays,v.MoveInDays,v.Stage
  FROM(VALUES(N'demo.living.prearrival',N'RA-E-001-00001', 12,342, 12,N'PRE_ARRIVAL'),
             (N'demo.living.movein',     N'RA-E-001-00002', -2,328, -2,N'MOVE_IN'),
             (N'demo.living.daily',      N'RA-E-001-00003',-20,310,-20,N'DAILY'),
             (N'demo.living.community',  N'RA-E-001-00004',-120,210,-120,N'COMMUNITY'),
             (N'demo.living.renewal',    N'RA-E-001-00005',-240, 90,-240,N'RENEWAL'),
             (N'demo.living.moveout',    N'RA-E-001-00006',-312, 18,-312,N'MOVE_OUT'))v(Subject,AccountCode,StartDays,EndDays,MoveInDays,Stage)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject JOIN dw.DimResidentAccount a ON a.AccountCode=v.AccountCode;
  IF (SELECT COUNT(*) FROM app.ResidentProfile)<>6 RAISERROR(N'The six Harborstone resident accounts RA-E-001-00001 to 00006 were not found; run seed 03 first.',16,1);

  INSERT INTO app.ResidentMilestone(ResidentProfileKey,MilestoneCode,OffsetDays)
  SELECT rp.ResidentProfileKey,m.Code,m.OffsetVal
  FROM(VALUES(N'demo.living.prearrival',N'SIGNED',-21),
             (N'demo.living.movein',N'SIGNED',-35),(N'demo.living.movein',N'READINESS_COMPLETE',-6),(N'demo.living.movein',N'KEYS_ISSUED',-2),
             (N'demo.living.daily',N'SIGNED',-60),(N'demo.living.daily',N'READINESS_COMPLETE',-24),(N'demo.living.daily',N'KEYS_ISSUED',-20),(N'demo.living.daily',N'INSPECTION_SUBMITTED',-19),
             (N'demo.living.community',N'SIGNED',-160),(N'demo.living.community',N'KEYS_ISSUED',-120),(N'demo.living.community',N'INSPECTION_SUBMITTED',-118),
             (N'demo.living.renewal',N'SIGNED',-280),(N'demo.living.renewal',N'KEYS_ISSUED',-240),(N'demo.living.renewal',N'INSPECTION_SUBMITTED',-238),(N'demo.living.renewal',N'RENEWAL_OFFERED',-5),
             (N'demo.living.moveout',N'SIGNED',-350),(N'demo.living.moveout',N'KEYS_ISSUED',-312),(N'demo.living.moveout',N'INSPECTION_SUBMITTED',-310),
             (N'demo.living.moveout',N'RENEWAL_OFFERED',-90),(N'demo.living.moveout',N'RENEWAL_DECIDED',-70))m(Subject,Code,OffsetVal)
  JOIN app.AppUser u ON u.ExternalSubject=m.Subject JOIN app.ResidentProfile rp ON rp.AppUserKey=u.AppUserKey;

  PRINT 'Campus Insights Campus Living residents seed (CL2) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living residents seed (CL2) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 09-living.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
