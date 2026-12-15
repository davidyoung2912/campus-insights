/*
Campus Insights - Campus Connect obligations seed (CON4) (db/seed/31-connect-obligations.sql)
Run after db/01-schema.sql (which adds app.ConnectEvidence and app.ConnectRecord) and seeds 15 and 29. For P3-JUNIPER it records one evidence submission waiting for review (the quarterly report),
one sent back as incomplete (the capital milestone package), and three shared records: minutes and a decision (done) and a remediation step owned by the partner (open, due soon). The
warehouse obligations are not changed. Illustrative data only; no document or person is described. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ConnectEvidence) AND NOT EXISTS(SELECT 1 FROM app.ConnectRecord)
 BEGIN
  DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);
  DECLARE @Ag BIGINT=(SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey WHERE a.AgreementCode=N'P3-JUNIPER');
  DECLARE @Partner BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.connect.director');
  DECLARE @Staff BIGINT=(SELECT TOP 1 AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' ORDER BY AppUserKey);
  IF @Ag IS NULL OR @Partner IS NULL OR @Staff IS NULL RAISERROR(N'The agreement P3-JUNIPER, the demonstration Connect director or a demonstration staff account was not found.',16,1);
  INSERT INTO app.ConnectEvidence(ConnectAgreementKey,ObligationCode,Title,ReferenceCode,StatusCode,ReturnReasonCode,SubmittedByUserKey,SubmittedAtUtc,ReviewedByUserKey,ReviewedAtUtc)
  VALUES(@Ag,N'P3-JUNIPER-RPT',N'Quarterly operating report, draft for review',N'DOC-RPT-2026-Q4',N'SUBMITTED',NULL,@Partner,DATEADD(DAY,-2,SYSUTCDATETIME()),NULL,NULL),
        (@Ag,N'P3-JUNIPER-CAP',N'Capital milestone evidence package',N'DOC-CAP-2026-01',N'RETURNED',N'INCOMPLETE',@Partner,DATEADD(DAY,-9,SYSUTCDATETIME()),@Staff,DATEADD(DAY,-7,SYSUTCDATETIME()));
  INSERT INTO app.ConnectRecord(ConnectAgreementKey,KindCode,ObligationCode,Title,OwnerSideCode,DueDate,NoteText,StatusCode,CreatedByUserKey,CreatedAtUtc,DoneAtUtc)
  VALUES(@Ag,N'MINUTES',NULL,N'Quarterly partnership review meeting',N'CAMPUS',NULL,N'Held on site. Reference MIN-2026-Q4 holds the full minutes.',N'DONE',@Staff,DATEADD(DAY,-14,SYSUTCDATETIME()),DATEADD(DAY,-14,SYSUTCDATETIME())),
        (@Ag,N'DECISION',N'P3-JUNIPER-RPT',N'Agreed the report format for next quarter',N'CAMPUS',NULL,NULL,N'DONE',@Staff,DATEADD(DAY,-13,SYSUTCDATETIME()),DATEADD(DAY,-13,SYSUTCDATETIME())),
        (@Ag,N'REMEDIATION',N'P3-JUNIPER-CAP',N'Resubmit the capital milestone evidence with the missing sections',N'PARTNER',DATEADD(DAY,10,@Today),N'Sent back as incomplete.',N'OPEN',@Staff,DATEADD(DAY,-7,SYSUTCDATETIME()),NULL);
 END
 PRINT 'Campus Insights Campus Connect obligations seed (CON4) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 31-connect-obligations.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
