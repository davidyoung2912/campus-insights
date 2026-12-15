/*
Campus Insights - Campus Family tasks seed (FAM2) (db/seed/17-family-tasks.sql)
Run after db/01-schema.sql and seeds 09 and 15 (it needs the pre-arrival demonstration resident and the demonstration guarantor). Adds, for that resident's family: the guaranty
(sent for signature, the guarantor is the designated signer), the proof of insurance (not started) and three tasks with their deadlines (sign the guaranty, provide proof of
insurance, and a contact confirmation already done). Documents are a status and a reference code only; nothing is sent to any signing or insurance provider.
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
 IF NOT EXISTS(SELECT 1 FROM app.Relationship WHERE ProductCode=N'family') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.FamilyDocument)
 BEGIN
  DECLARE @Profile BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.prearrival');
  DECLARE @Guarantor BIGINT=(SELECT r.RelationshipKey FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
                             WHERE u.ExternalSubject=N'demo.family.guarantor' AND r.ProductCode=N'family' AND r.RelationshipCode=N'GUARANTOR');
  IF @Profile IS NULL OR @Guarantor IS NULL RAISERROR(N'The pre-arrival resident (seed 09) or the demonstration guarantor (seed 15) was not found.',16,1);
  INSERT INTO app.FamilyDocument(ResidentProfileKey,DocumentCode,StatusCode,SignerRelationshipKey)
  VALUES(@Profile,N'GUARANTY',N'SENT_FOR_SIGNATURE',@Guarantor),(@Profile,N'INSURANCE_PROOF',N'NOT_STARTED',NULL);
  INSERT INTO app.FamilyTask(ResidentProfileKey,TaskCode,RelationshipCode,DocumentCode,DueDate,StatusCode,CompletedAtUtc)
  VALUES(@Profile,N'GUARANTY_SIGN',N'GUARANTOR',N'GUARANTY','2026-12-28',N'OPEN',NULL),
        (@Profile,N'INSURANCE_PROOF',N'GUARANTOR',N'INSURANCE_PROOF','2027-01-05',N'OPEN',NULL),
        (@Profile,N'CONTACT_CONFIRM',N'GUARANTOR',NULL,'2026-12-10',N'DONE','2026-12-08');
  PRINT 'Campus Insights Campus Family tasks seed (FAM2) done.';
 END
 ELSE PRINT 'Campus Insights Campus Family tasks seed (FAM2) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 17-family-tasks.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
