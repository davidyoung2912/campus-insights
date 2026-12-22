/*
Campus Insights - exception rules for the V4 reviews (industry expansion V4m) (db/seed/106-v4-rules.sql)
Run after db/01-schema.sql and the earlier seeds. Nine count rules, three switched on. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'PROPERTY_MANAGER') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue,IsEnabled)
 SELECT v.RuleCode,v.RuleName,v.KindCode,N'OTHER',NULL,NULL,v.SeverityCode,v.Threshold,v.IsOn FROM(VALUES
  (N'RULE-V4-001',N'Listings leaving out a mandatory fee',N'LISTINGS_MISSING_FEES_ABOVE',N'MEDIUM',0,0),
  (N'RULE-V4-002',N'Resident requests with no reply',N'REQUESTS_UNREPLIED_ABOVE',N'MEDIUM',5,0),
  (N'RULE-V4-003',N'Events few attended',N'PROGRAMME_THIN_ABOVE',N'LOW',5,0),
  (N'RULE-V4-004',N'Low public reviews unanswered',N'LOW_REVIEWS_UNANSWERED_ABOVE',N'MEDIUM',3,0),
  (N'RULE-V4-005',N'Internet service below the contract',N'NETWORK_BREACH_DAYS_ABOVE',N'MEDIUM',5,1),
  (N'RULE-V4-006',N'Fobs live after move-out',N'LIVE_FOBS_ABOVE',N'HIGH',10,1),
  (N'RULE-V4-007',N'Head office work past target',N'SERVICE_WORK_LATE_ABOVE',N'LOW',0,0),
  (N'RULE-V4-008',N'Urgent work waiting on a part',N'URGENT_PART_WAITS_ABOVE',N'HIGH',0,1),
  (N'RULE-V4-009',N'Large campus events ahead',N'LARGE_EVENTS_AHEAD_ABOVE',N'LOW',0,0))v(RuleCode,RuleName,KindCode,SeverityCode,Threshold,IsOn)
 WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);
 COMMIT TRANSACTION;
 PRINT N'exception rules for the V4 reviews (industry expansion V4m) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
