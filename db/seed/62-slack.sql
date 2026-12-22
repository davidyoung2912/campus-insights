/*
Campus Insights - simulated Slack seed (collaboration SL1) (db/seed/62-slack.sql)
Run after seed 61. One simulated workspace installation and the channel bindings: announcements, critical findings, triage, data alerts, two duties, one per region and three story properties.
Re-running changes nothing that is already there. No token exists; only the name of where one would be kept. One atomic transaction.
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
 DECLARE @owner BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.dataadmin');
 IF @owner IS NULL RAISERROR(N'Load the earlier seeds first.',16,1);
 DECLARE @at DATETIME2(3)='2026-12-01T16:00:00';

 INSERT INTO comm.SlackInstallation(WorkspaceRef,WorkspaceName,AppRef,ScopesText,TokenSecretRef,StatusCode,InstalledByUserKey,InstalledAtUtc)
 SELECT N'T0CAMPUSDEMO',N'Campus One demonstration',N'A0CAMPUSDEMO',N'chat:write',N'secret://slack/demo/bot-token',N'INSTALLED',@owner,@at
 WHERE NOT EXISTS(SELECT 1 FROM comm.SlackInstallation WHERE WorkspaceRef=N'T0CAMPUSDEMO');
 /* SL4 adds commands, shortcuts, previews and channel management. */
 UPDATE comm.SlackInstallation SET ScopesText=N'chat:write im:write commands links:read links:write channels:manage' WHERE WorkspaceRef=N'T0CAMPUSDEMO';
 DECLARE @install BIGINT=(SELECT SlackInstallationKey FROM comm.SlackInstallation WHERE WorkspaceRef=N'T0CAMPUSDEMO');

 DROP TABLE IF EXISTS #Chan;
 CREATE TABLE #Chan(Name NVARCHAR(128) NOT NULL,Purpose NVARCHAR(10) NOT NULL,RegionKey BIGINT NULL,PropertyKey BIGINT NULL,Duty NVARCHAR(20) NULL,Categories NVARCHAR(100) NOT NULL);
 INSERT INTO #Chan(Name,Purpose,Categories) VALUES
  (N'campusone-announcements',N'ANNOUNCE',N'ANNOUNCEMENT'),(N'mycroft-critical',N'CRITICAL',N'FINDING'),(N'ops-triage',N'TRIAGE',N'EXCEPTION,FINDING'),(N'integrations-alerts',N'DATA',N'DATA');
 INSERT INTO #Chan(Name,Purpose,Duty,Categories) VALUES(N'maintenance-ops',N'DUTY',N'MAINTENANCE',N'EXCEPTION'),(N'leasing-ops',N'DUTY',N'LEASING',N'EXCEPTION');
 INSERT INTO #Chan(Name,Purpose,RegionKey,Categories) SELECT N'ops-region-'+LOWER(RegionCode),N'REGION',RegionKey,N'EXCEPTION,FINDING' FROM dw.DimRegion;
 INSERT INTO #Chan(Name,Purpose,PropertyKey,Categories) SELECT N'property-'+LOWER(PropertyCode)+N'-ops',N'PROPERTY',PropertyKey,N'EXCEPTION,FINDING' FROM dw.DimProperty WHERE PropertyCode IN(N'E-001',N'C-003',N'S-003');

 /* The simulated channel id is made from the name, so a reset gives the same ids. */
 INSERT INTO comm.SlackChannelBinding(SlackInstallationKey,ChannelRef,ChannelName,PurposeCode,RegionKey,PropertyKey,DutyCode,CategoriesText,AllowActions,OwnerUserKey,CreatedAtUtc,UpdatedAtUtc)
 SELECT @install,N'C'+LEFT(UPPER(CONVERT(NVARCHAR(64),HASHBYTES('SHA2_256',h.Name),2)),10),h.Name,h.Purpose,h.RegionKey,h.PropertyKey,h.Duty,h.Categories,
   CASE WHEN h.Purpose IN(N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY') THEN 1 ELSE 0 END,@owner,@at,@at
 FROM #Chan h WHERE NOT EXISTS(SELECT 1 FROM comm.SlackChannelBinding x WHERE x.SlackInstallationKey=@install AND x.ChannelName=h.Name);
 /* SL2: buttons on the channels that carry records, also where an earlier run made the bindings. */
 UPDATE comm.SlackChannelBinding SET AllowActions=1 WHERE SlackInstallationKey=@install AND PurposeCode IN(N'CRITICAL',N'TRIAGE',N'REGION',N'PROPERTY') AND AllowActions=0 AND UpdatedAtUtc=CreatedAtUtc;

 /* Pressing a button in the pretend workspace as another member (SIM-06): the data administrator only. */
 INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
 SELECT N'COMMS.SIMULATE',N'Act as another member in the simulated Slack',N'Demonstration only. Each press is audited as simulated.'
 WHERE NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'COMMS.SIMULATE');
 INSERT INTO app.RolePermission(RoleKey,PermissionKey)
 SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
 WHERE r.RoleCode=N'DATA_ADMIN' AND p.PermissionCode=N'COMMS.SIMULATE' AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
 SELECT N'PLATFORM_ADMIN',p.PermissionKey FROM app.Permission p
 WHERE p.PermissionCode=N'COMMS.SIMULATE' AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission x WHERE x.AccessDomainCode=N'PLATFORM_ADMIN' AND x.PermissionKey=p.PermissionKey);
 COMMIT TRANSACTION;
 PRINT 'Campus Insights simulated Slack seed (SL1) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 62-slack.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
