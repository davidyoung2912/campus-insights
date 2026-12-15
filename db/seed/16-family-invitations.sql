/*
Campus Insights - Campus Family invitations seed (FAM1) (db/seed/16-family-invitations.sql)
Run after db/01-schema.sql and seed 15 (it needs the Campus Family roles and the pre-arrival demonstration resident of seed 09). Adds three demonstration invitations to a resident's
family, offered by the platform administrator: one open (token demo-family-invite, for a new guarantor), one that has already expired (token demo-family-expired) and one revoked
(token demo-family-revoked). The tokens are public demonstration values; only their SHA-256 hash is stored, exactly as for a real invitation. Nothing is emailed or sent.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'FAMILY_MEMBER') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Invitation WHERE ProductCode=N'family')
 BEGIN
  DECLARE @Profile BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.prearrival');
  DECLARE @Admin BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.dataadmin');
  IF @Profile IS NULL OR @Admin IS NULL RAISERROR(N'The pre-arrival resident (seed 09) or the platform administrator was not found.',16,1);
  INSERT INTO app.Invitation(ProductCode,RelationshipCode,InviteeEmail,ResidentProfileKey,TokenHash,ExpiresAtUtc,StatusCode,CreatedByUserKey,CreatedAtUtc)
  VALUES(N'family',N'GUARANTOR',N'new.guarantor@campusinsights.local',@Profile,HASHBYTES('SHA2_256',CAST('demo-family-invite' AS VARCHAR(100))),'2035-01-01',N'PENDING',@Admin,SYSUTCDATETIME()),
        (N'family',N'PAYER',N'late.payer@campusinsights.local',@Profile,HASHBYTES('SHA2_256',CAST('demo-family-expired' AS VARCHAR(100))),'2026-01-15',N'PENDING',@Admin,'2026-01-01'),
        (N'family',N'EMERGENCY',N'withdrawn.contact@campusinsights.local',@Profile,HASHBYTES('SHA2_256',CAST('demo-family-revoked' AS VARCHAR(100))),'2035-01-01',N'REVOKED',@Admin,SYSUTCDATETIME());
  PRINT 'Campus Insights Campus Family invitations seed (FAM1) done.';
 END
 ELSE PRINT 'Campus Insights Campus Family invitations seed (FAM1) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 16-family-invitations.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
