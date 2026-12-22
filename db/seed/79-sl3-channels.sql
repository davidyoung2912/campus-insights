/*
Campus Insights - events from every app, direct messages and sharing in simulated Slack (collaboration SL3) (db/seed/79-sl3-channels.sql)
Run after db/01-schema.sql and the earlier seeds (62 makes the channels). All records are fictional.
One atomic transaction. It changes only what is not already there, so it can be run again.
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
 /* The duty channels also take work from the other apps. */
 UPDATE comm.SlackChannelBinding SET CategoriesText=CategoriesText+N',WORK'
 WHERE PurposeCode=N'DUTY' AND CategoriesText NOT LIKE N'%WORK%';
 /* Direct messages need one more simulated scope. */
 UPDATE comm.SlackInstallation SET ScopesText=ScopesText+N',im:write' WHERE ScopesText NOT LIKE N'%im:write%';
 COMMIT TRANSACTION;
 PRINT N'SL3 Slack channels seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
