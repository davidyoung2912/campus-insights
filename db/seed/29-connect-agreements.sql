/*
Campus Insights - Campus Connect agreements seed (CON1) (db/seed/29-connect-agreements.sql)
Run after db/01-schema.sql (which adds app.ConnectAgreement, app.ConnectEntitlement and app.ConnectAgreementProject), the main seed (the partnership agreements and projects) and seed 15
(the demonstration university organization and its two Connect accounts). Gives the demonstration housing office three agreements: P3-JUNIPER, in force, permitting every data product at the
property level with a review a long way off; P3-SUMMIT, whose access review date has passed (so nothing from it is shown until the platform administrator records a review) and which
carries the capital project PRJ-C004; and P3-CEDAR, in force with a current review but a narrow set of entitlements (property summary, obligations to view and emergency relay: no scorecard, reports,
evidence room or evidence submission), so a limited agreement shows without any administrator step. Every name is fictional. The partnership agreements themselves are not changed. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Organization WHERE OrganizationName=N'Valley University Housing Office') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactPartnershipAgreement WHERE AgreementCode IN(N'P3-JUNIPER',N'P3-SUMMIT',N'P3-CEDAR')) RAISERROR(N'Load the main seed first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ConnectAgreement)
 BEGIN
  DECLARE @Org BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Valley University Housing Office');
  DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);
  INSERT INTO app.ConnectAgreement(OrganizationKey,PartnershipAgreementKey,StatusCode,AggregationLevelCode,EntitlementEndDate,NextReviewDate)
  SELECT @Org,a.PartnershipAgreementKey,N'ACTIVE',N'PROPERTY',NULL,
         CASE a.AgreementCode WHEN N'P3-JUNIPER' THEN DATEADD(DAY,150,@Today) WHEN N'P3-CEDAR' THEN DATEADD(DAY,90,@Today) ELSE DATEADD(DAY,-20,@Today) END
  FROM dw.FactPartnershipAgreement a WHERE a.AgreementCode IN(N'P3-JUNIPER',N'P3-SUMMIT',N'P3-CEDAR');

  INSERT INTO app.ConnectEntitlement(ConnectAgreementKey,DataProductCode,ActionCode)
  SELECT ca.ConnectAgreementKey,v.Product,v.Action
  FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey
  JOIN(VALUES
    (N'P3-JUNIPER',N'PROPERTY_SUMMARY',N'VIEW'),(N'P3-JUNIPER',N'SCORECARD',N'VIEW'),(N'P3-JUNIPER',N'SCORECARD',N'COMMENT'),
    (N'P3-JUNIPER',N'REPORT_PACKAGE',N'VIEW'),(N'P3-JUNIPER',N'OBLIGATIONS',N'VIEW'),(N'P3-JUNIPER',N'OBLIGATIONS',N'COMMENT'),(N'P3-JUNIPER',N'OBLIGATIONS',N'SUBMIT_EVIDENCE'),
    (N'P3-JUNIPER',N'MILESTONES',N'VIEW'),(N'P3-JUNIPER',N'EVIDENCE_ROOM',N'VIEW'),(N'P3-JUNIPER',N'EVIDENCE_ROOM',N'COMMENT'),(N'P3-JUNIPER',N'RESOURCE_LINKS',N'VIEW'),(N'P3-JUNIPER',N'EMERGENCY_RELAY',N'VIEW'),
    (N'P3-SUMMIT',N'PROPERTY_SUMMARY',N'VIEW'),(N'P3-SUMMIT',N'MILESTONES',N'VIEW'),(N'P3-SUMMIT',N'MILESTONES',N'SUBMIT_EVIDENCE'),(N'P3-SUMMIT',N'EVIDENCE_ROOM',N'VIEW'),(N'P3-SUMMIT',N'EMERGENCY_RELAY',N'VIEW'),
    (N'P3-CEDAR',N'PROPERTY_SUMMARY',N'VIEW'),(N'P3-CEDAR',N'OBLIGATIONS',N'VIEW'),(N'P3-CEDAR',N'EMERGENCY_RELAY',N'VIEW')
  )v(Code,Product,Action) ON v.Code=a.AgreementCode;

  INSERT INTO app.ConnectAgreementProject(ConnectAgreementKey,ProjectKey)
  SELECT ca.ConnectAgreementKey,pr.ProjectKey
  FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey AND a.AgreementCode=N'P3-SUMMIT'
  JOIN dw.DimProject pr ON pr.ProjectCode=N'PRJ-C004';
 END
 PRINT 'Campus Insights Campus Connect agreements seed (CON1) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 29-connect-agreements.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
