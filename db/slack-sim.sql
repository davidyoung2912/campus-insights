/*
Campus Insights - the pretend Slack workspace (collaboration SL1, db/slack-sim.sql). docs/collaboration-sl1-plan.md.
Run it inside the CampusInsights database AFTER the seed (db/reset-db.ps1 and db/run-all.sql run it in that place). DEMONSTRATION DATABASES ONLY: it stands in for Slack's own servers, so
nothing here is product data and nothing is ever sent anywhere. It creates the slacksim schema, one channel for each channel binding, and clears the simulated messages and faults.
Re-runnable: it resets the simulated workspace. The reset (00-drop-all.sql) drops these tables and the schema.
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
SET QUOTED_IDENTIFIER ON;
GO
IF SCHEMA_ID(N'slacksim') IS NULL EXEC(N'CREATE SCHEMA slacksim AUTHORIZATION dbo');
GO
IF OBJECT_ID(N'slacksim.Channel',N'U') IS NULL CREATE TABLE slacksim.Channel(
 ChannelKey BIGINT IDENTITY PRIMARY KEY, ChannelRef NVARCHAR(64) NOT NULL, ChannelName NVARCHAR(128) NOT NULL, IsArchived BIT NOT NULL DEFAULT(0), HasApp BIT NOT NULL DEFAULT(1),
 CONSTRAINT UQ_SlackSimChannel_Id UNIQUE(ChannelRef));
IF OBJECT_ID(N'slacksim.Message',N'U') IS NULL CREATE TABLE slacksim.Message(
 MessageKey BIGINT IDENTITY PRIMARY KEY, PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ChannelRef NVARCHAR(64) NOT NULL, MessageTs NVARCHAR(32) NOT NULL, ClientMessageId NVARCHAR(64) NOT NULL,
 FallbackText NVARCHAR(300) NOT NULL, BlocksJson NVARCHAR(MAX) NOT NULL, PostedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackSimMessage_PublicId UNIQUE(PublicId),
 CONSTRAINT UQ_SlackSimMessage_Ts UNIQUE(ChannelRef,MessageTs),
 CONSTRAINT FK_SlackSimMessage_Channel FOREIGN KEY(ChannelRef) REFERENCES slacksim.Channel(ChannelRef));
/* Faults to inject (SIM-05). Remaining counts the calls still to fail; NULL means until cleared. */
IF OBJECT_ID(N'slacksim.Fault',N'U') IS NULL CREATE TABLE slacksim.Fault(
 FaultKey BIGINT IDENTITY PRIMARY KEY, FaultCode NVARCHAR(20) NOT NULL, Remaining INT NULL, SetAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackSimFault UNIQUE(FaultCode));
/* SL2: threads, rewritten and only-you messages, the pretend members and the consent codes. */
IF COL_LENGTH(N'slacksim.Message',N'ThreadTs') IS NULL ALTER TABLE slacksim.Message ADD ThreadTs NVARCHAR(32) NULL;
IF COL_LENGTH(N'slacksim.Message',N'UpdatedAtUtc') IS NULL ALTER TABLE slacksim.Message ADD UpdatedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N'slacksim.Message',N'OnlyForUserRef') IS NULL ALTER TABLE slacksim.Message ADD OnlyForUserRef NVARCHAR(64) NULL;
/* AppUserPublicId stands for "who is signed in to Slack"; only the pretend Slack reads it. */
IF OBJECT_ID(N'slacksim.Member',N'U') IS NULL CREATE TABLE slacksim.Member(
 MemberKey BIGINT IDENTITY PRIMARY KEY, SlackUserRef NVARCHAR(64) NOT NULL, DisplayName NVARCHAR(200) NOT NULL, AppUserPublicId UNIQUEIDENTIFIER NOT NULL,
 CONSTRAINT UQ_SlackSimMember_Ref UNIQUE(SlackUserRef), CONSTRAINT UQ_SlackSimMember_User UNIQUE(AppUserPublicId));
IF OBJECT_ID(N'slacksim.AuthCode',N'U') IS NULL CREATE TABLE slacksim.AuthCode(
 AuthCodeKey BIGINT IDENTITY PRIMARY KEY, CodeHash BINARY(32) NOT NULL, SlackUserRef NVARCHAR(64) NOT NULL, ExpiresAtUtc DATETIME2(3) NOT NULL, UsedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackSimAuthCode UNIQUE(CodeHash));
/* SL3: a direct message is a channel only its member sees. */
IF COL_LENGTH(N'slacksim.Channel',N'DirectUserRef') IS NULL ALTER TABLE slacksim.Channel ADD DirectUserRef NVARCHAR(64) NULL;
/* SL4: messages a person types, their link previews, modals and App Home, and the 3-second trigger a modal opens with. */
IF COL_LENGTH(N'slacksim.Message',N'AuthorUserRef') IS NULL ALTER TABLE slacksim.Message ADD AuthorUserRef NVARCHAR(64) NULL;
IF COL_LENGTH(N'slacksim.Message',N'UnfurlJson') IS NULL ALTER TABLE slacksim.Message ADD UnfurlJson NVARCHAR(MAX) NULL;
IF OBJECT_ID(N'slacksim.Screen',N'U') IS NULL CREATE TABLE slacksim.Screen(
 ViewKey BIGINT IDENTITY PRIMARY KEY, ViewRef NVARCHAR(64) NOT NULL, SlackUserRef NVARCHAR(64) NOT NULL, KindCode NVARCHAR(6) NOT NULL, ViewJson NVARCHAR(MAX) NOT NULL, UpdatedAtUtc DATETIME2(3) NOT NULL,
 CONSTRAINT UQ_SlackSimScreen_Ref UNIQUE(ViewRef), CONSTRAINT UQ_SlackSimScreen_User UNIQUE(SlackUserRef,KindCode), CONSTRAINT CK_SlackSimScreen_Kind CHECK(KindCode IN(N'MODAL',N'HOME')));
IF OBJECT_ID(N'slacksim.OpenTrigger',N'U') IS NULL CREATE TABLE slacksim.OpenTrigger(
 TriggerKey BIGINT IDENTITY PRIMARY KEY, TriggerRef NVARCHAR(64) NOT NULL, SlackUserRef NVARCHAR(64) NOT NULL, IssuedAtUtc DATETIME2(3) NOT NULL, UsedAtUtc DATETIME2(3) NULL,
 CONSTRAINT UQ_SlackSimOpenTrigger_Ref UNIQUE(TriggerRef));
/* SL2 adds the faults on the way in. */
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackSimFault_Code' AND definition NOT LIKE N'%BAD_SIGNATURE%') ALTER TABLE slacksim.Fault DROP CONSTRAINT CK_SlackSimFault_Code;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_SlackSimFault_Code')
 ALTER TABLE slacksim.Fault ADD CONSTRAINT CK_SlackSimFault_Code CHECK(FaultCode IN(N'RATE_LIMIT',N'OUTAGE',N'TIMEOUT',N'REVOKED_TOKEN',N'BAD_SIGNATURE',N'OLD_TIMESTAMP',N'DUPLICATE_DELIVERY'));
GO
DELETE FROM slacksim.OpenTrigger;
DELETE FROM slacksim.Screen;
DELETE FROM slacksim.AuthCode;
DELETE FROM slacksim.Member;
DELETE FROM slacksim.Message;
DELETE FROM slacksim.Fault;
DELETE FROM slacksim.Channel;
INSERT INTO slacksim.Channel(ChannelRef,ChannelName) SELECT ChannelRef,ChannelName FROM comm.SlackChannelBinding;
/* Every staff account is a member. All but the COO start linked, so that linking can be shown. */
INSERT INTO slacksim.Member(SlackUserRef,DisplayName,AppUserPublicId)
SELECT N'U'+LEFT(UPPER(CONVERT(NVARCHAR(64),HASHBYTES('SHA2_256',u.ExternalSubject),2)),10),u.DisplayName,u.PublicId
FROM app.AppUser u WHERE u.UserStatusCode=N'ACTIVE' AND u.AccessDomainCode IN(N'EMPLOYEE',N'PLATFORM_ADMIN');
DELETE FROM comm.SlackInteractionReceipt;
DELETE FROM comm.SlackInbox;
DELETE FROM comm.SlackLinkState;
DELETE FROM comm.SlackUserLink;
INSERT INTO comm.SlackUserLink(SlackInstallationKey,SlackUserRef,AppUserKey,LinkMethodCode,LinkedAtUtc)
SELECT i.SlackInstallationKey,m.SlackUserRef,u.AppUserKey,N'DEMO_SEED','2026-12-01T16:00:00'
FROM slacksim.Member m JOIN app.AppUser u ON u.PublicId=m.AppUserPublicId CROSS JOIN comm.SlackInstallation i
WHERE u.ExternalSubject<>N'demo.coo';
PRINT 'Simulated Slack workspace ready.';
GO
SET NOEXEC OFF;
GO
