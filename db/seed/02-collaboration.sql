/*
Campus Insights - shared actions seed (expansion plan R1) (db/seed/02-collaboration.sql)
Run after db/01-schema.sql and db/seed/01-synthetic-seed.sql. All records are fictional. Adds the batch permissions, so run it before 03 and 04.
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
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'TURNS.WORK')
 BEGIN
  /* Permissions for the whole batch. They are employee-domain permissions. */
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'PRICING.PROPOSE',N'Propose rates and concessions',N'Propose a rate change and run concession programmes for permitted properties.'),
   (N'PRICING.APPROVE',N'Approve rates',N'Approve or reject a rate change proposed by someone else.'),
   (N'COLLECTIONS.WORK',N'Work resident collections',N'See pseudonymous resident balances and record collection steps for permitted properties.'),
   (N'COLLECTIONS.APPROVE',N'Approve write-offs',N'Approve or reject a write-off requested by someone else.'),
   (N'TURNS.WORK',N'Run turns and maintenance',N'Move turn stages, triage work orders and record preventive work for permitted properties.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'PRICING.PROPOSE',N'PRICING.APPROVE',N'COLLECTIONS.WORK',N'COLLECTIONS.APPROVE',N'TURNS.WORK');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'LEASING_MANAGER',N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'ASSET_MANAGER') AND p.PermissionCode=N'PRICING.PROPOSE')
     OR (r.RoleCode IN(N'EXECUTIVE',N'REGIONAL_MANAGER',N'ASSET_MANAGER') AND p.PermissionCode=N'PRICING.APPROVE')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'FINANCE') AND p.PermissionCode=N'COLLECTIONS.WORK')
     OR (r.RoleCode IN(N'REGIONAL_MANAGER',N'FINANCE') AND p.PermissionCode=N'COLLECTIONS.APPROVE')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'FACILITIES',N'COO') AND p.PermissionCode=N'TURNS.WORK');

  /* The seeded actions get a kind, a checklist and a helper. */
  INSERT INTO app.ActionDetail(ActionItemKey,ActionKindCode)
  SELECT a.ActionItemKey,v.KindCode FROM(VALUES(N'ACT-EXC-001',N'PRICING'),(N'ACT-EXC-002',N'VENDOR'),(N'ACT-EXC-003',N'GENERAL'),(N'ACT-EXC-004',N'TURN'))v(ActionCode,KindCode)
  JOIN app.ActionItem a ON a.ActionCode=v.ActionCode;
  INSERT INTO app.ActionChecklistItem(ActionItemKey,ItemText)
  SELECT a.ActionItemKey,v.ItemText FROM(VALUES
   (N'ACT-EXC-004',N'Walk the late units with the facilities lead'),(N'ACT-EXC-004',N'Confirm painter and cleaner capacity before move-in'),(N'ACT-EXC-004',N'Move residents at risk to ready units'),
   (N'ACT-EXC-001',N'Compare rates with the nearest surveyed properties'),(N'ACT-EXC-001',N'Review tour follow-up times'))v(ActionCode,ItemText)
  JOIN app.ActionItem a ON a.ActionCode=v.ActionCode;
  INSERT INTO app.ActionParticipant(ActionItemKey,AppUserKey,ParticipantRoleCode)
  SELECT a.ActionItemKey,u.AppUserKey,v.RoleCode FROM(VALUES(N'ACT-EXC-004',N'demo.facilities',N'HELPER'),(N'ACT-EXC-004',N'demo.coo',N'WATCHER'),(N'ACT-EXC-001',N'demo.leasing',N'HELPER'))v(ActionCode,Subject,RoleCode)
  JOIN app.ActionItem a ON a.ActionCode=v.ActionCode JOIN app.AppUser u ON u.ExternalSubject=v.Subject;
  PRINT 'Campus Insights collaboration seed done.';
 END
 ELSE PRINT 'Campus Insights collaboration seed done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 02-collaboration.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
