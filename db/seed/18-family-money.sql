/*
Campus Insights - Campus Family charges seed (FAM3) (db/seed/18-family-money.sql)
Run after db/01-schema.sql and seeds 09 and 15. Adds, for the pre-arrival resident's family, the charges a simulated authority has raised: for the guarantor a security deposit
(due) and a utility set-up fee (already paid); for the authorized payer the first month's rent (due soon) and a parking permit (overdue). The app reads them and records the authority's
confirmation when a payment is made through the simulated page; there are no card or bank fields. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.FamilyCharge)
 BEGIN
  DECLARE @Profile BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.prearrival');
  DECLARE @Guarantor BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.family.guarantor');
  IF @Profile IS NULL OR @Guarantor IS NULL RAISERROR(N'The pre-arrival resident (seed 09) or the demonstration guarantor (seed 15) was not found.',16,1);
  INSERT INTO app.FamilyCharge(ResidentProfileKey,ChargeCode,RelationshipCode,Amount,DueDate,StatusCode,PaidAtUtc,PaidByUserKey,ConfirmationReference)
  VALUES(@Profile,N'SECURITY_DEPOSIT',N'GUARANTOR',600.00,'2027-01-05',N'DUE',NULL,NULL,NULL),
        (@Profile,N'UTILITY_SETUP',N'GUARANTOR',35.00,'2026-12-05',N'PAID','2026-12-04T15:20:00',@Guarantor,N'PAY-SEED0001'),
        (@Profile,N'FIRST_MONTH_RENT',N'PAYER',1150.00,'2026-12-20',N'DUE',NULL,NULL,NULL),
        (@Profile,N'PARKING_PERMIT',N'PAYER',220.00,'2026-12-10',N'DUE',NULL,NULL,NULL);
  PRINT 'Campus Insights Campus Family charges seed (FAM3) done.';
 END
 ELSE PRINT 'Campus Insights Campus Family charges seed (FAM3) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 18-family-money.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
