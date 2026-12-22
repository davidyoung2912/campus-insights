/*
Campus Insights - the simulated Slack channels also take review hand-offs (db/seed/77-v2-handoff-slack.sql)
Run after db/01-schema.sql and the earlier seeds (62 makes the channels). All records are fictional.
One atomic transaction. It changes only channels that do not take them yet, so it can be run again.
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
 IF NOT EXISTS(SELECT 1 FROM comm.SlackChannelBinding) RAISERROR(N'Load the simulated Slack seed (62) first.',16,1);
 UPDATE comm.SlackChannelBinding SET CategoriesText=CategoriesText+N',WORK'
 WHERE PurposeCode IN(N'TRIAGE',N'REGION',N'PROPERTY') AND CategoriesText NOT LIKE N'%WORK%';
 COMMIT TRANSACTION;
 PRINT N'review hand-off Slack channels seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
