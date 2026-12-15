/*
Campus Insights - Campus Leasing prospect seed (LSG5) (db/seed/27-leasing-prospect.sql)
Run after db/01-schema.sql, the main seed, seed 15 (the demonstration prospect account) and seed 25 (the listings). Adds one earlier lead made with the demonstration prospect's own email address
(demo.leasing.verified@campusinsights.local) at the first listed property, with the follow-up choice and consent wording it was made under, so the Me page can show a lead being linked once the address is
verified. The prospect starts unverified, with nothing saved and no application. Every person and address is fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing) RAISERROR(N'Load seed 25 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.verified') RAISERROR(N'Load seed 15 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingLead WHERE Email=N'demo.leasing.verified@campusinsights.local')
 BEGIN
  INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,PhoneText,FollowUpCode,MoveInTermCode,ConsentVersion,ConsentAtUtc,SourceCode,StatusCode,CreatedAtUtc,LastSeenAtUtc,RepeatCount)
  SELECT TOP (1) l.PropertyKey,N'Taylor',N'demo.leasing.verified@campusinsights.local',NULL,N'EMAIL',N'FALL_2027',N'LSG-CONSENT-1','2026-11-20','2026-11-20',N'PUBLIC_SITE',N'NEW','2026-11-20','2026-11-20',0
  FROM app.LeasingListing l ORDER BY l.PropertyKey;
  PRINT 'Campus Insights Campus Leasing prospect seed (LSG5) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing prospect seed (LSG5) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 27-leasing-prospect.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
