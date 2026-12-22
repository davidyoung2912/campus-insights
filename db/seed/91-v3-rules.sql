/*
Campus Insights - exception rules for the V3 reviews (industry expansion V3j) (db/seed/91-v3-rules.sql)
Run after db/01-schema.sql and the earlier seeds. Nine exception rule kinds, one for each V3 review; three are on. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'PROPERTY_MANAGER') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue,IsEnabled)
 SELECT v.RuleCode,v.RuleName,v.KindCode,N'OTHER',NULL,NULL,v.SeverityCode,v.Threshold,v.IsOn FROM(VALUES
  (N'RULE-V3-001',N'Appeal windows closing unfiled',N'TAX_APPEALS_CLOSING_ABOVE',N'HIGH',0,1),
  (N'RULE-V3-002',N'Reserves below requirement',N'RESERVES_SHORT_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V3-003',N'Deal diligence overdue',N'DILIGENCE_OVERDUE_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V3-004',N'Agreement service measures missed',N'SERVICE_MEASURES_MISSED_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V3-005',N'Continuity plan or drill out of date',N'CONTINUITY_LAPSED_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V3-006',N'Energy filing overdue',N'ENERGY_FILINGS_OVERDUE_ABOVE',N'LOW',0,0),
  (N'RULE-V3-007',N'A licence or certificate expired',N'LICENCES_EXPIRED_ABOVE',N'HIGH',0,1),
  (N'RULE-V3-008',N'Pest, leak or mould reports not cleared',N'UNIT_ISSUES_LATE_ABOVE',N'MEDIUM',5,0),
  (N'RULE-V3-009',N'An opening forecast late',N'OPENING_ITEMS_LATE_ABOVE',N'HIGH',0,1))v(RuleCode,RuleName,KindCode,SeverityCode,Threshold,IsOn)
 WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);
 COMMIT TRANSACTION;
 PRINT N'exception rules for the V3 reviews (industry expansion V3j) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
