/*
Campus Insights - exception rules for the V2 reviews (db/seed/76-v2-rules.sql)
Run after db/01-schema.sql and the earlier seeds. Ten rules; three are on. All records are fictional.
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
  (N'RULE-V2-001',N'A lead with no reply',N'LEADS_UNANSWERED_ABOVE',N'MEDIUM',5,1),
  (N'RULE-V2-002',N'Renewal offers passing their deadline',N'RENEWALS_LAPSED_ABOVE',N'MEDIUM',10,0),
  (N'RULE-V2-003',N'A rent charge with no bill',N'RENT_UNBILLED_ABOVE',N'HIGH',5,1),
  (N'RULE-V2-004',N'A screening check open for two weeks',N'CHECKS_STALE_ABOVE',N'MEDIUM',10,0),
  (N'RULE-V2-005',N'Arrivals not confirmed close to move-in',N'ARRIVALS_UNCONFIRMED_ABOVE',N'MEDIUM',20,0),
  (N'RULE-V2-006',N'A deposit past its return date',N'DEPOSITS_OVERDUE_ABOVE',N'HIGH',0,1),
  (N'RULE-V2-007',N'Returned rent payments',N'PAYMENTS_RETURNED_ABOVE',N'MEDIUM',5,0),
  (N'RULE-V2-008',N'An add-on in use and not billed',N'ADDONS_UNBILLED_ABOVE',N'LOW',10,0),
  (N'RULE-V2-009',N'A short stay held into the turn',N'STAY_CONFLICTS_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V2-010',N'A move-in slot over capacity',N'ARRIVAL_SLOTS_OVER_ABOVE',N'LOW',0,0))v(RuleCode,RuleName,KindCode,SeverityCode,Threshold,IsOn)
 WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);
 COMMIT TRANSACTION;
 PRINT N'exception rules for the V2 reviews seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
