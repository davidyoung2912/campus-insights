/*
Campus Insights - Campus Leasing co-applicant seed (LSG11) (db/seed/42-leasing-parties.sql)
Run after db/01-schema.sql, seed 39 (the accounts) and seed 41 (the applicant's application). Links the demonstration co-applicant to the demonstration applicant's application, with their own
identity check not yet started, and updates the three checklist lines whose steps now work. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingRequirement) RAISERROR(N'Load seed 41 first.',16,1);

 UPDATE app.LeasingRequirement SET ExplainText=N'The property publishes the amount. It is paid once, on a simulated payment page, before you send your application.' WHERE RequirementCode=N'FEE';
 UPDATE app.LeasingRequirement SET ExplainText=N'Each person signs in a signature service after the lease is prepared. Only the status is kept here.' WHERE RequirementCode=N'SIGNATURE';
 UPDATE app.LeasingRequirement SET ExplainText=N'A guarantor agrees to pay if the resident does not. Invite one; they use their own account and finish before the lease is signed.' WHERE RequirementCode=N'GUARANTOR';

 IF NOT EXISTS(SELECT 1 FROM app.LeasingParty)
 BEGIN
  DECLARE @Applicant BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.applicant');
  DECLARE @Co BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.coapplicant');
  DECLARE @App BIGINT=(SELECT TOP(1) LeasingApplicationKey FROM app.LeasingApplication WHERE AppUserKey=@Applicant ORDER BY CreatedAtUtc DESC);
  IF @App IS NULL OR @Co IS NULL RAISERROR(N'Load seeds 39 and 41 first.',16,1);
  INSERT INTO app.LeasingParty(LeasingApplicationKey,KindCode,InviteeEmail,TokenHash,ExpiresAtUtc,StatusCode,AppUserKey,CreatedAtUtc,AcceptedAtUtc)
  VALUES(@App,N'CO_APPLICANT',N'demo.leasing.coapplicant@campusinsights.local',HASHBYTES('SHA2_256',CONVERT(VARBINARY(36),NEWID())),'2026-12-05',N'ACCEPTED',@Co,'2026-11-22','2026-11-23');
 END
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Leasing co-applicant seed (LSG11) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 42-leasing-parties.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
