/*
Campus Insights - a temporary turn-season channel in simulated Slack (collaboration SL4) (db/seed/93-turn-channel.sql)
Run after db/01-schema.sql and seed 92. One channel for the turn season at C-003, which expires. Re-running changes nothing that is already there. Everything is fictional.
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
 IF NOT EXISTS(SELECT 1 FROM comm.SlackInstallation) RAISERROR(N'Load the simulated Slack seed (62) first.',16,1);
 INSERT INTO comm.SlackChannelBinding(SlackInstallationKey,ChannelRef,ChannelName,PurposeCode,PropertyKey,CategoriesText,OwnerUserKey,ExpiresAtUtc,CreatedAtUtc,UpdatedAtUtc)
 SELECT TOP(1) i.SlackInstallationKey,N'C'+LEFT(UPPER(CONVERT(NVARCHAR(64),HASHBYTES('SHA2_256',N'turn-c-003-2027'),2)),10),N'turn-c-003-2027',N'TURN',p.PropertyKey,N'WORK',i.InstalledByUserKey,
   '2027-09-01T00:00:00','2026-12-01T16:00:00','2026-12-01T16:00:00'
 FROM comm.SlackInstallation i JOIN dw.DimProperty p ON p.PropertyCode=N'C-003'
 WHERE NOT EXISTS(SELECT 1 FROM comm.SlackChannelBinding x WHERE x.ChannelName=N'turn-c-003-2027')
 ORDER BY i.SlackInstallationKey;
 COMMIT;
 PRINT N'SL4 turn channel seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
