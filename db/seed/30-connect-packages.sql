/*
Campus Insights - Campus Connect reporting packages seed (CON3) (db/seed/30-connect-packages.sql)
Run after db/01-schema.sql (which adds app.ConnectPackage and app.ConnectPackageMeasure) and seed 29 (the partner agreements). Gives P3-JUNIPER two packages: one approved a few weeks
ago (the partner sees it) and one waiting for approval (the partner does not). Two different demonstration staff accounts are the author and the approver. The figures are illustrative
and frozen, as a real package's would be. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ConnectAgreement) RAISERROR(N'Load the Campus Connect agreements seed first (seed 29).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ConnectPackage)
 BEGIN
  DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);
  DECLARE @Ag BIGINT=(SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey WHERE a.AgreementCode=N'P3-JUNIPER');
  DECLARE @Author BIGINT=(SELECT TOP 1 AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' ORDER BY AppUserKey);
  DECLARE @Approver BIGINT=(SELECT TOP 1 AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' AND AppUserKey<>@Author ORDER BY AppUserKey);
  IF @Ag IS NULL OR @Author IS NULL OR @Approver IS NULL RAISERROR(N'The agreement P3-JUNIPER or two demonstration staff accounts were not found.',16,1);
  DECLARE @A DATE=DATEADD(DAY,-35,@Today), @B DATE=DATEADD(DAY,-5,@Today);
  INSERT INTO app.ConnectPackage(ConnectAgreementKey,Title,AsOfDate,SnapshotDate,StatusCode,CreatedByUserKey,CreatedAtUtc,SubmittedAtUtc,DecidedByUserKey,DecidedAtUtc,DecisionNote)
  VALUES(@Ag,N'Fall quarter-start scorecard',@A,@A,N'APPROVED',@Author,DATEADD(DAY,-34,SYSUTCDATETIME()),DATEADD(DAY,-33,SYSUTCDATETIME()),@Approver,DATEADD(DAY,-31,SYSUTCDATETIME()),N'Figures match the operating snapshot.'),
        (@Ag,N'Month-end scorecard',@B,@B,N'PENDING_APPROVAL',@Author,DATEADD(DAY,-4,SYSUTCDATETIME()),DATEADD(DAY,-4,SYSUTCDATETIME()),NULL,NULL,NULL);
  INSERT INTO app.ConnectPackageMeasure(ConnectPackageKey,MeasureCode,ValueNumber,HiddenReasonCode)
  SELECT k.ConnectPackageKey,m.Code,m.Val,NULL
  FROM app.ConnectPackage k CROSS JOIN (VALUES(N'RENTABLE_BEDS',CAST(480 AS DECIMAL(18,4))),(N'LEASED_BEDS',CAST(441 AS DECIMAL(18,4))),(N'VACANT_BEDS',CAST(39 AS DECIMAL(18,4))),(N'LEASED_OCCUPANCY',CAST(0.9188 AS DECIMAL(18,4))))m(Code,Val);
 END
 PRINT 'Campus Insights Campus Connect reporting packages seed (CON3) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 30-connect-packages.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
