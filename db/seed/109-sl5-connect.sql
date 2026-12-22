/*
Campus Insights - channels shared with a vendor and a university partner in simulated Slack (collaboration SL5) (db/seed/109-sl5-connect.sql)
Run after db/01-schema.sql and seed 108. One approved share with the vendor of the seeded crew publication (a notice only) and one still waiting for approval with the university partner of the
seeded package publication. The approval permission goes to Legal and Risk. Re-running changes nothing that is already there. Everything is fictional.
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
 SELECT N'COMMS.EXTERNAL_APPROVE',N'Approve a Slack channel shared outside',N'A second person approves a simulated channel shared with a vendor or a university partner.'
 WHERE NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'COMMS.EXTERNAL_APPROVE');
 INSERT INTO app.RolePermission(RoleKey,PermissionKey)
 SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
 WHERE r.RoleCode=N'LEGAL_RISK' AND p.PermissionCode=N'COMMS.EXTERNAL_APPROVE' AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
 SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p
 WHERE p.PermissionCode=N'COMMS.EXTERNAL_APPROVE' AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission x WHERE x.AccessDomainCode=N'EMPLOYEE' AND x.PermissionKey=p.PermissionKey);

 DECLARE @admin BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.dataadmin');
 DECLARE @legal BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.legal');
 DECLARE @install BIGINT=(SELECT TOP(1) SlackInstallationKey FROM comm.SlackInstallation ORDER BY SlackInstallationKey);
 DECLARE @vendor BIGINT=(SELECT TOP(1) j.OrganizationKey FROM app.Publication p JOIN app.CrewJob j ON j.CrewJobKey=p.CrewJobKey ORDER BY p.PublicationKey);
 DECLARE @university BIGINT=(SELECT TOP(1) a.OrganizationKey FROM app.Publication p JOIN app.ConnectPackage k ON k.ConnectPackageKey=p.ConnectPackageKey
   JOIN app.ConnectAgreement a ON a.ConnectAgreementKey=k.ConnectAgreementKey ORDER BY p.PublicationKey);
 IF @admin IS NULL OR @legal IS NULL OR @install IS NULL OR @vendor IS NULL OR @university IS NULL RAISERROR(N'Load seeds 62 and 108 first.',16,1);
 DECLARE @at DATETIME2(3)='2026-12-15T15:00:00';
 DECLARE @ref NVARCHAR(64)=N'C'+LEFT(UPPER(CONVERT(NVARCHAR(64),HASHBYTES('SHA2_256',N'ext-crew-turns'),2)),10);

 IF NOT EXISTS(SELECT 1 FROM comm.SlackExternalShare)
 BEGIN
  INSERT INTO comm.SlackChannelBinding(SlackInstallationKey,ChannelRef,ChannelName,PurposeCode,CategoriesText,AllowActions,AllowExternal,OwnerUserKey,ExpiresAtUtc,CreatedAtUtc,UpdatedAtUtc)
  VALUES(@install,@ref,N'ext-crew-turns',N'CONNECT',N'CONNECT',0,1,@admin,'2027-09-01T00:00:00',@at,@at);
  INSERT INTO comm.SlackExternalShare(SlackInstallationKey,OrganizationKey,ChannelName,SlackChannelBindingKey,ScopeCode,StatusCode,ExpiresOn,RequestedByUserKey,RequestedAtUtc,DecidedByUserKey,DecidedAtUtc)
  VALUES(@install,@vendor,N'ext-crew-turns',SCOPE_IDENTITY(),N'NOTICE',N'APPROVED','2027-08-31',@admin,@at,@legal,@at);
  INSERT INTO comm.SlackExternalShare(SlackInstallationKey,OrganizationKey,ChannelName,ScopeCode,StatusCode,ExpiresOn,RequestedByUserKey,RequestedAtUtc)
  VALUES(@install,@university,N'ext-university-e-001',N'TEXT',N'PROPOSED','2027-06-30',@admin,'2026-12-21T17:00:00');
 END
 COMMIT TRANSACTION;
 PRINT N'simulated Slack Connect (collaboration SL5) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
