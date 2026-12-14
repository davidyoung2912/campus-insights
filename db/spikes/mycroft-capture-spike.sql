/*
Campus Insights - Mycroft M0 spike (a): can a trigger-fed change table stand in for SQL Server CDC on this host? (db/spikes/mycroft-capture-spike.sql)

Run it inside the CampusInsights database (or the hosted test database) with the login the API will use for DDL (the one reset-db.ps1 uses), in SSMS or with
  sqlcmd -S <server> -d <database> -U <user> -P <password> -C -N -I -b -i db/spikes/mycroft-capture-spike.sql
-I (QUOTED_IDENTIFIER ON) is needed for sqlcmd.

What it does: checks the rights the capture design needs, then creates two throwaway tables (dbo.zzMycroftSpikeSource and dbo.zzMycroftSpikeChange), an AFTER INSERT, UPDATE,
DELETE trigger, a narrow EXECUTE AS OWNER procedure and a throwaway schema (zzmycroftspike), exercises them, reads the changes with a rowversion high-water mark that stops
below MIN_ACTIVE_ROWVERSION(), prints one PASS / FAIL / INFO row per check, and then DROPS everything it created. It changes no Campus Insights object and no demo data.
Safe to re-run: it drops leftovers of an earlier run first. If it stops half way, run it again; the first step cleans up.

Expect: every Result column says PASS or INFO. Copy the whole last result set (and the timings) into docs/mycroft-plan.md section 12 (D1, D3, D5, D8 notes).
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (or a hosted database marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID(N'tempdb..#r') IS NOT NULL DROP TABLE #r;
CREATE TABLE #r(Seq INT IDENTITY(1,1) PRIMARY KEY, Check_ NVARCHAR(80) NOT NULL, Result NVARCHAR(8) NOT NULL, Detail NVARCHAR(400) NULL);
DECLARE @t0 DATETIME2(7) = SYSUTCDATETIME();

/* 0. Clean up an earlier run (order matters). */
IF OBJECT_ID(N'dbo.zzMycroftSpikeProc') IS NOT NULL DROP PROCEDURE dbo.zzMycroftSpikeProc;
IF OBJECT_ID(N'dbo.zzMycroftSpikeTrg') IS NOT NULL DROP TRIGGER dbo.zzMycroftSpikeTrg;
IF OBJECT_ID(N'dbo.zzMycroftSpikeChange') IS NOT NULL DROP TABLE dbo.zzMycroftSpikeChange;
IF OBJECT_ID(N'dbo.zzMycroftSpikeSource') IS NOT NULL DROP TABLE dbo.zzMycroftSpikeSource;
IF EXISTS(SELECT 1 FROM sys.schemas WHERE name=N'zzmycroftspike') DROP SCHEMA zzmycroftspike;

/* 1. Environment and rights (information only: these decide whether M1 can install its own schemas and triggers). */
INSERT #r(Check_,Result,Detail) VALUES
 (N'Server version', N'INFO', CONVERT(NVARCHAR(400), REPLACE(@@VERSION, CHAR(10), N' '))),
 (N'Edition', N'INFO', CONVERT(NVARCHAR(128), SERVERPROPERTY('Edition'))),
 (N'Compatibility level', N'INFO', CONVERT(NVARCHAR(20), (SELECT compatibility_level FROM sys.databases WHERE database_id=DB_ID()))),
 (N'Login / user', N'INFO', SUSER_SNAME() + N' / ' + USER_NAME()),
 (N'db_owner member', CASE WHEN IS_MEMBER('db_owner')=1 THEN N'PASS' ELSE N'INFO' END, CASE WHEN IS_MEMBER('db_owner')=1 THEN N'yes' ELSE N'no: see the permission rows below' END),
 (N'sysadmin member', N'INFO', CASE WHEN IS_SRVROLEMEMBER('sysadmin')=1 THEN N'yes (real CDC could be enabled)' ELSE N'no (real CDC cannot be enabled by this login; the simulator is the demo path)' END),
 (N'CDC enabled on database', N'INFO', CASE WHEN (SELECT is_cdc_enabled FROM sys.databases WHERE database_id=DB_ID())=1 THEN N'yes' ELSE N'no' END),
 (N'CREATE TABLE', CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE')=1 THEN N'PASS' ELSE N'FAIL' END, NULL),
 (N'CREATE SCHEMA', CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE SCHEMA')=1 THEN N'PASS' ELSE N'FAIL' END, NULL),
 (N'CREATE PROCEDURE', CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE PROCEDURE')=1 THEN N'PASS' ELSE N'FAIL' END, NULL),
 (N'ALTER ANY SCHEMA (triggers on dbo tables)', CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY SCHEMA')=1 THEN N'PASS' ELSE N'INFO' END, NULL),
 (N'DROP / CREATE database (reset design D5)', CASE WHEN HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE')=1 THEN N'INFO' ELSE N'INFO' END, CASE WHEN HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE')=1 THEN N'login may create databases (the reset never needs to)' ELSE N'login may not create or drop databases; the reset only drops objects, which is what the design needs' END);

/* 2. Create the throwaway objects. */
BEGIN TRY
 EXEC(N'CREATE SCHEMA zzmycroftspike AUTHORIZATION dbo');
 INSERT #r(Check_,Result) VALUES (N'Create schema', N'PASS');
 EXEC(N'CREATE TABLE dbo.zzMycroftSpikeSource(
   SourceId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
   Code NVARCHAR(20) NOT NULL,
   Amount DECIMAL(18,2) NOT NULL)');
 EXEC(N'CREATE TABLE dbo.zzMycroftSpikeChange(
   ChangeId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
   RowVer ROWVERSION NOT NULL,
   Operation TINYINT NOT NULL,          -- 1 delete, 2 insert, 3 update before, 4 update after (the CDC convention)
   SourceId BIGINT NOT NULL,
   Code NVARCHAR(20) NULL,
   Amount DECIMAL(18,2) NULL,
   CapturedUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME())');
 EXEC(N'CREATE INDEX IX_zzMycroftSpikeChange_RowVer ON dbo.zzMycroftSpikeChange(RowVer)');
 INSERT #r(Check_,Result) VALUES (N'Create tables and index', N'PASS');
 EXEC(N'CREATE TRIGGER dbo.zzMycroftSpikeTrg ON dbo.zzMycroftSpikeSource AFTER INSERT, UPDATE, DELETE AS
  BEGIN
   SET NOCOUNT ON;
   INSERT dbo.zzMycroftSpikeChange(Operation,SourceId,Code,Amount)
   SELECT 1, d.SourceId, d.Code, d.Amount FROM deleted d WHERE NOT EXISTS(SELECT 1 FROM inserted i WHERE i.SourceId=d.SourceId)
   UNION ALL SELECT 2, i.SourceId, i.Code, i.Amount FROM inserted i WHERE NOT EXISTS(SELECT 1 FROM deleted d WHERE d.SourceId=i.SourceId)
   UNION ALL SELECT 3, d.SourceId, d.Code, d.Amount FROM deleted d WHERE EXISTS(SELECT 1 FROM inserted i WHERE i.SourceId=d.SourceId)
   UNION ALL SELECT 4, i.SourceId, i.Code, i.Amount FROM inserted i WHERE EXISTS(SELECT 1 FROM deleted d WHERE d.SourceId=i.SourceId);
  END');
 INSERT #r(Check_,Result) VALUES (N'Create AFTER trigger', N'PASS');
 EXEC(N'CREATE PROCEDURE dbo.zzMycroftSpikeProc @Code NVARCHAR(20), @Amount DECIMAL(18,2) WITH EXECUTE AS OWNER AS
  BEGIN SET NOCOUNT ON; INSERT dbo.zzMycroftSpikeSource(Code,Amount) VALUES(@Code,@Amount); END');
 INSERT #r(Check_,Result) VALUES (N'Create EXECUTE AS OWNER procedure', N'PASS');
END TRY
BEGIN CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'Create objects', N'FAIL', LEFT(ERROR_MESSAGE(),400));
END CATCH

/* 3. Exercise: insert, update, delete, a bulk insert, and the procedure; then read with a high-water mark. */
IF OBJECT_ID(N'dbo.zzMycroftSpikeChange') IS NOT NULL AND OBJECT_ID(N'dbo.zzMycroftSpikeTrg') IS NOT NULL
BEGIN TRY
 DECLARE @mark BINARY(8) = 0x0000000000000000;
 INSERT dbo.zzMycroftSpikeSource(Code,Amount) VALUES(N'A',10.00),(N'B',20.00);
 UPDATE dbo.zzMycroftSpikeSource SET Amount = 11.00 WHERE Code = N'A';
 DELETE dbo.zzMycroftSpikeSource WHERE Code = N'B';
 DECLARE @n INT = (SELECT COUNT(*) FROM dbo.zzMycroftSpikeChange);
 INSERT #r(Check_,Result,Detail) VALUES (N'Trigger captured 2 inserts, an update pair and a delete', CASE WHEN @n = 5 THEN N'PASS' ELSE N'FAIL' END, N'change rows: ' + CONVERT(NVARCHAR(20),@n) + N' (expected 5)');

 DECLARE @ops NVARCHAR(40) = (SELECT STRING_AGG(CONVERT(NVARCHAR(2),Operation), N',') WITHIN GROUP (ORDER BY ChangeId) FROM dbo.zzMycroftSpikeChange);
 INSERT #r(Check_,Result,Detail) VALUES (N'Operation codes follow the CDC convention', CASE WHEN @ops = N'2,2,3,4,1' THEN N'PASS' ELSE N'FAIL' END, N'got ' + @ops + N' (expected 2,2,3,4,1)');

 DECLARE @ceiling BINARY(8) = MIN_ACTIVE_ROWVERSION();
 DECLARE @visible INT = (SELECT COUNT(*) FROM dbo.zzMycroftSpikeChange WHERE RowVer > @mark AND RowVer < @ceiling);
 INSERT #r(Check_,Result,Detail) VALUES (N'Read window below MIN_ACTIVE_ROWVERSION()', CASE WHEN @visible = 5 THEN N'PASS' ELSE N'FAIL' END, N'rows in the window: ' + CONVERT(NVARCHAR(20),@visible) + N' (expected 5, nothing in flight)');

 EXEC dbo.zzMycroftSpikeProc N'C', 30.00;
 DECLARE @viaProc INT = (SELECT COUNT(*) FROM dbo.zzMycroftSpikeChange WHERE Code = N'C' AND Operation = 2);
 INSERT #r(Check_,Result,Detail) VALUES (N'Write through EXECUTE AS OWNER procedure is captured', CASE WHEN @viaProc = 1 THEN N'PASS' ELSE N'FAIL' END, NULL);

 /* Timing: 5,000 rows in one statement with the trigger on (the cost the Simulator and real writes would pay). */
 DECLARE @a DATETIME2(7) = SYSUTCDATETIME();
 INSERT dbo.zzMycroftSpikeSource(Code,Amount) SELECT TOP (5000) N'BULK', 1.00 FROM sys.all_objects a CROSS JOIN sys.all_columns b;
 DECLARE @ms INT = DATEDIFF(MILLISECOND, @a, SYSUTCDATETIME());
 DECLARE @bulk INT = (SELECT COUNT(*) FROM dbo.zzMycroftSpikeChange WHERE Code = N'BULK');
 INSERT #r(Check_,Result,Detail) VALUES (N'Bulk insert of 5,000 rows with the trigger', CASE WHEN @bulk = 5000 THEN N'PASS' ELSE N'FAIL' END, CONVERT(NVARCHAR(20),@ms) + N' ms; change rows ' + CONVERT(NVARCHAR(20),@bulk));

 /* Rows rolled back leave no change row (the trigger is part of the transaction). */
 BEGIN TRANSACTION;
  INSERT dbo.zzMycroftSpikeSource(Code,Amount) VALUES(N'ROLLED',1.00);
 ROLLBACK TRANSACTION;
 INSERT #r(Check_,Result) VALUES (N'A rolled-back write leaves no change row', CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.zzMycroftSpikeChange WHERE Code = N'ROLLED') THEN N'PASS' ELSE N'FAIL' END);

 /* The window is a number the reader remembers: a second read from the new mark is empty until something else is written. */
 DECLARE @newMark BINARY(8) = (SELECT MAX(RowVer) FROM dbo.zzMycroftSpikeChange WHERE RowVer < MIN_ACTIVE_ROWVERSION());
 INSERT #r(Check_,Result,Detail) VALUES (N'Second read from the saved mark is empty', CASE WHEN (SELECT COUNT(*) FROM dbo.zzMycroftSpikeChange WHERE RowVer > @newMark AND RowVer < MIN_ACTIVE_ROWVERSION()) = 0 THEN N'PASS' ELSE N'FAIL' END, NULL);
 INSERT #r(Check_,Result,Detail) VALUES (N'Open-transaction gap (not testable in one session)', N'INFO', N'RowVer is assigned when the change row is written, not at commit, so the reader must stop below MIN_ACTIVE_ROWVERSION(); the design does (BP 4.4). To see it: open a second window, BEGIN TRAN and INSERT into dbo.zzMycroftSpikeSource without committing, then compare MIN_ACTIVE_ROWVERSION() with MAX(RowVer) while this script has stopped before cleanup (comment the cleanup out first).');
END TRY
BEGIN CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'Exercise the capture', N'FAIL', LEFT(ERROR_MESSAGE(),400));
END CATCH

/* 4. Clean up. */
BEGIN TRY
 IF OBJECT_ID(N'dbo.zzMycroftSpikeProc') IS NOT NULL DROP PROCEDURE dbo.zzMycroftSpikeProc;
 IF OBJECT_ID(N'dbo.zzMycroftSpikeTrg') IS NOT NULL DROP TRIGGER dbo.zzMycroftSpikeTrg;
 IF OBJECT_ID(N'dbo.zzMycroftSpikeChange') IS NOT NULL DROP TABLE dbo.zzMycroftSpikeChange;
 IF OBJECT_ID(N'dbo.zzMycroftSpikeSource') IS NOT NULL DROP TABLE dbo.zzMycroftSpikeSource;
 IF EXISTS(SELECT 1 FROM sys.schemas WHERE name=N'zzmycroftspike') DROP SCHEMA zzmycroftspike;
 INSERT #r(Check_,Result,Detail) VALUES (N'Clean up', CASE WHEN OBJECT_ID(N'dbo.zzMycroftSpikeSource') IS NULL AND OBJECT_ID(N'dbo.zzMycroftSpikeChange') IS NULL AND NOT EXISTS(SELECT 1 FROM sys.schemas WHERE name=N'zzmycroftspike') THEN N'PASS' ELSE N'FAIL' END, N'all throwaway objects dropped');
END TRY
BEGIN CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'Clean up', N'FAIL', LEFT(ERROR_MESSAGE(),400) + N' - drop dbo.zzMycroftSpike* and schema zzmycroftspike by hand');
END CATCH

INSERT #r(Check_,Result,Detail) VALUES (N'Total run time', N'INFO', CONVERT(NVARCHAR(20), DATEDIFF(MILLISECOND,@t0,SYSUTCDATETIME())) + N' ms');
SELECT Seq, Check_ AS [Check], Result, Detail FROM #r ORDER BY Seq;
SELECT SUM(CASE WHEN Result='FAIL' THEN 1 ELSE 0 END) AS Failures, SUM(CASE WHEN Result='PASS' THEN 1 ELSE 0 END) AS Passes FROM #r;
DROP TABLE #r;
GO
SET NOEXEC OFF;
GO
