/*
Campus Insights - Mycroft simulated capture fixture (Phase M1, db/fixtures/mycroft-capture-fixture.sql). docs/mycroft-plan.md section 4 and docs/kpi-fixtures.md section 45.
Run it inside the CampusInsights database after db/mycroft-capture-sim.sql (the reset does that), with a login that may create tables and triggers (the one reset-db.ps1 uses):
  sqlcmd -S <server> -d <database> -E -C -b -I -i db/fixtures/mycroft-capture-fixture.sql
It makes two throwaway tables (dbo.zzMycroftFixtureA and B), enables the simulated capture on them through the same procedure the nine real sources use, and checks with real commits:
  - insert, update (before and after rows, the update mask, an update of an uncaptured column captured as nothing), delete, in LSN order; the row-filter option drops the before rows
  - nothing is visible until the capture agent has run; an uncommitted transaction is not visible even after the agent runs; a two-table transaction becomes visible together
  - a paused agent freezes the maximum LSN while writes continue, the backlog and its age grow, and resuming catches up
  - the LSN to time map, the cleanup job moving the minimum valid LSN above a checkpoint (a gap), a free-text column refused, and Mycroft's own tables refused
  - the nine registered sources are enabled with exactly their registered columns, checkpoints and triggers exist, and no captured column is wider than 100 characters
Then it removes both tables and instances and puts the agent back as it found it. It changes no Campus Insights data; the change rows of the nine real instances are not touched (the cleanup it tests is limited to
the throwaway instance). Every Result must say PASS. Safe to re-run; if it stops half way, run it again and the first step cleans up.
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
IF SCHEMA_ID(N'cdcsim') IS NULL OR OBJECT_ID(N'cdcsim.usp_EnableTable',N'P') IS NULL
BEGIN
 RAISERROR(N'The simulated capture is not installed: run db/mycroft-capture-sim.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
/* A helper that reads one instance's changes between two LSNs: how many, their operations in LSN order, their Code values, and the update masks of the after rows. */
IF OBJECT_ID(N'tempdb..#rd') IS NOT NULL DROP PROCEDURE #rd;
GO
CREATE PROCEDURE #rd @inst NVARCHAR(100), @from BINARY(10), @to BINARY(10), @opt NVARCHAR(30), @n INT OUTPUT, @ops NVARCHAR(200) OUTPUT, @codes NVARCHAR(400) OUTPUT, @masks4 NVARCHAR(200) OUTPUT AS
BEGIN
 DECLARE @sql NVARCHAR(MAX) = N'SELECT @n = COUNT(*), @ops = STRING_AGG(CONVERT(NVARCHAR(2),[__$operation]),N'','') WITHIN GROUP (ORDER BY [__$start_lsn]),
  @codes = STRING_AGG(Code,N'','') WITHIN GROUP (ORDER BY [__$start_lsn]),
  @masks4 = STRING_AGG(CASE WHEN [__$operation]=4 THEN CONVERT(NVARCHAR(10),[__$update_mask]) END,N'','') WITHIN GROUP (ORDER BY [__$start_lsn])
  FROM cdcsim.' + QUOTENAME(N'fn_cdc_get_all_changes_' + @inst) + N'(@f,@t,@o)';
 EXEC sp_executesql @sql, N'@f BINARY(10), @t BINARY(10), @o NVARCHAR(30), @n INT OUTPUT, @ops NVARCHAR(200) OUTPUT, @codes NVARCHAR(400) OUTPUT, @masks4 NVARCHAR(200) OUTPUT',
  @f=@from, @t=@to, @o=@opt, @n=@n OUTPUT, @ops=@ops OUTPUT, @codes=@codes OUTPUT, @masks4=@masks4 OUTPUT;
END;
GO
IF OBJECT_ID(N'tempdb..#r') IS NOT NULL DROP TABLE #r;
CREATE TABLE #r(Seq INT IDENTITY(1,1) PRIMARY KEY, Check_ NVARCHAR(100) NOT NULL, Result NVARCHAR(8) NOT NULL, Detail NVARCHAR(400) NULL);
DECLARE @pausedBefore BIT = (SELECT IsPaused FROM cdcsim.CaptureState WHERE CaptureStateId=1);

/* 0. Clean up an earlier run. */
IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_a') EXEC cdcsim.usp_DisableTable N'zz_fixture_a';
IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_b') EXEC cdcsim.usp_DisableTable N'zz_fixture_b';
IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_c') EXEC cdcsim.usp_DisableTable N'zz_fixture_c';
IF OBJECT_ID(N'dbo.zzMycroftFixtureA',N'U') IS NOT NULL DROP TABLE dbo.zzMycroftFixtureA;
IF OBJECT_ID(N'dbo.zzMycroftFixtureB',N'U') IS NOT NULL DROP TABLE dbo.zzMycroftFixtureB;
EXEC cdcsim.usp_SetAgentPaused 0;

BEGIN TRY
 CREATE TABLE dbo.zzMycroftFixtureA(FixtureKey BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, Code NVARCHAR(20) NOT NULL, Amount DECIMAL(18,2) NOT NULL, Note NVARCHAR(400) NULL);
 CREATE TABLE dbo.zzMycroftFixtureB(FixtureKey BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, Code NVARCHAR(20) NOT NULL, Amount DECIMAL(18,2) NOT NULL);
 EXEC cdcsim.usp_EnableTable N'dbo', N'zzMycroftFixtureA', N'zz_fixture_a', N'Code,Amount';
 EXEC cdcsim.usp_EnableTable N'dbo', N'zzMycroftFixtureB', N'zz_fixture_b', N'Code,Amount';
 INSERT #r(Check_,Result,Detail) VALUES (N'Enable two instances', CASE WHEN (SELECT COUNT(*) FROM cdcsim.CaptureInstance WHERE InstanceName IN(N'zz_fixture_a',N'zz_fixture_b'))=2
   AND EXISTS(SELECT 1 FROM sys.triggers WHERE name=N'trgMycroftCapture_zz_fixture_a') AND OBJECT_ID(N'cdcsim.zz_fixture_a_CT',N'U') IS NOT NULL THEN N'PASS' ELSE N'FAIL' END, N'change table, trigger and reader function created');
 INSERT #r(Check_,Result,Detail) VALUES (N'An uncaptured column has no column in the change table', CASE WHEN COL_LENGTH(N'cdcsim.zz_fixture_a_CT', N'Note') IS NULL AND COL_LENGTH(N'cdcsim.zz_fixture_a_CT', N'Amount') IS NOT NULL THEN N'PASS' ELSE N'FAIL' END, NULL);

 /* Refusals. */
 DECLARE @e INT = 0;
 BEGIN TRY EXEC cdcsim.usp_EnableTable N'dbo', N'zzMycroftFixtureA', N'zz_fixture_c', N'Code,Note'; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'A column that can hold free text is refused', CASE WHEN @e = 52006 AND NOT EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_c') THEN N'PASS' ELSE N'FAIL' END, N'error ' + CONVERT(NVARCHAR(10),@e) + N' (expected 52006)');
 SET @e = 0;
 BEGIN TRY EXEC cdcsim.usp_EnableTable N'mycroft', N'Source', N'zz_fixture_c', N'SourceCode'; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'Mycroft''s own tables are refused', CASE WHEN @e = 52002 THEN N'PASS' ELSE N'FAIL' END, N'error ' + CONVERT(NVARCHAR(10),@e) + N' (expected 52002)');

 /* 1. Insert, update, delete in LSN order; the update mask; before and after values. */
 EXEC cdcsim.usp_AdvanceCapture;
 DECLARE @start BINARY(10) = cdcsim.fn_get_max_lsn();
 DECLARE @from BINARY(10) = cdcsim.fn_increment_lsn(@start);
 DECLARE @n INT, @ops NVARCHAR(200), @codes NVARCHAR(400), @masks NVARCHAR(200), @max BINARY(10);
 INSERT dbo.zzMycroftFixtureA(Code,Amount,Note) VALUES(N'A1',10.00,N'x'),(N'A2',20.00,N'y');
 UPDATE dbo.zzMycroftFixtureA SET Amount=11.00 WHERE Code=N'A1';
 UPDATE dbo.zzMycroftFixtureA SET Note=N'changed' WHERE Code=N'A1';
 UPDATE dbo.zzMycroftFixtureA SET Code=N'A1b' WHERE Code=N'A1';
 DELETE dbo.zzMycroftFixtureA WHERE Code=N'A2';
 SET @max = cdcsim.fn_get_max_lsn();
 EXEC #rd N'zz_fixture_a', @from, @max, N'all update old', @n OUTPUT, @ops OUTPUT, @codes OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'Nothing is visible before the capture agent has run', CASE WHEN @n = 0 THEN N'PASS' ELSE N'FAIL' END, N'rows: ' + CONVERT(NVARCHAR(10),@n) + N' (expected 0)');
 EXEC cdcsim.usp_AdvanceCapture;
 SET @max = cdcsim.fn_get_max_lsn();
 EXEC #rd N'zz_fixture_a', @from, @max, N'all update old', @n OUTPUT, @ops OUTPUT, @codes OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'Insert, two updates and a delete in LSN order; a change to an uncaptured column is captured as nothing', CASE WHEN @n = 7 AND @ops = N'2,2,3,4,3,4,1' THEN N'PASS' ELSE N'FAIL' END, N'operations ' + COALESCE(@ops,N'(none)') + N' (expected 2,2,3,4,3,4,1)');
 INSERT #r(Check_,Result,Detail) VALUES (N'Update mask marks the captured column that changed', CASE WHEN @masks = N'2,1' AND cdcsim.fn_is_bit_set(2, 2) = 1 AND cdcsim.fn_is_bit_set(1, 2) = 0 THEN N'PASS' ELSE N'FAIL' END, N'masks of the after rows ' + COALESCE(@masks,N'(none)') + N' (expected 2,1: Amount is column 2, Code column 1)');
 INSERT #r(Check_,Result,Detail) VALUES (N'Before and after rows carry the old and new value', CASE WHEN (SELECT Amount FROM cdcsim.zz_fixture_a_CT WHERE Operation=3 AND UpdateMask=2) = 10.00 AND (SELECT Amount FROM cdcsim.zz_fixture_a_CT WHERE Operation=4 AND UpdateMask=2) = 11.00 THEN N'PASS' ELSE N'FAIL' END, NULL);
 EXEC #rd N'zz_fixture_a', @from, @max, N'all', @n OUTPUT, @ops OUTPUT, @codes OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'The row filter option "all" leaves out the before rows', CASE WHEN @ops = N'2,2,4,4,1' THEN N'PASS' ELSE N'FAIL' END, N'operations ' + COALESCE(@ops,N'(none)'));
 INSERT #r(Check_,Result,Detail) VALUES (N'The LSN maps to a capture time near now', CASE WHEN DATEDIFF(SECOND, cdcsim.fn_map_lsn_to_time(@max), SYSUTCDATETIME()) BETWEEN 0 AND 300 THEN N'PASS' ELSE N'FAIL' END, CONVERT(NVARCHAR(40), cdcsim.fn_map_lsn_to_time(@max), 126));

 /* 2. An uncommitted transaction is not visible, even after the agent runs; once committed it is. */
 DECLARE @before2 BINARY(10) = cdcsim.fn_get_max_lsn();
 DECLARE @openRv BINARY(8), @wm BINARY(8);
 BEGIN TRANSACTION;
  INSERT dbo.zzMycroftFixtureA(Code,Amount) VALUES(N'OPEN',1.00);
  EXEC cdcsim.usp_AdvanceCapture;
  SELECT @openRv = CONVERT(BINARY(8), RowVer) FROM cdcsim.zz_fixture_a_CT WHERE Code=N'OPEN';
  SELECT @wm = CapturedThroughRv FROM cdcsim.CaptureState WHERE CaptureStateId=1;
  SET @max = cdcsim.fn_get_max_lsn();
  EXEC #rd N'zz_fixture_a', @from, @max, N'all', @n OUTPUT, @ops OUTPUT, @codes OUTPUT, @masks OUTPUT;
  INSERT #r(Check_,Result,Detail) VALUES (N'An open transaction stays below the watermark', CASE WHEN @wm < @openRv AND (@codes IS NULL OR @codes NOT LIKE N'%OPEN%') THEN N'PASS' ELSE N'FAIL' END, N'watermark below the uncommitted row: ' + CASE WHEN @wm < @openRv THEN N'yes' ELSE N'no' END);
 COMMIT TRANSACTION;
 EXEC cdcsim.usp_AdvanceCapture;
 SET @max = cdcsim.fn_get_max_lsn();
 EXEC #rd N'zz_fixture_a', @from, @max, N'all', @n OUTPUT, @ops OUTPUT, @codes OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'After the commit and the next agent run it is visible', CASE WHEN @codes LIKE N'%OPEN%' THEN N'PASS' ELSE N'FAIL' END, NULL);

 /* 3. A transaction over two tables becomes visible together. */
 DECLARE @m0 BINARY(10) = cdcsim.fn_get_max_lsn();
 DECLARE @f0 BINARY(10) = cdcsim.fn_increment_lsn(@m0);
 DECLARE @na INT, @nb INT, @c1 NVARCHAR(400), @c2 NVARCHAR(400);
 BEGIN TRANSACTION;
  INSERT dbo.zzMycroftFixtureA(Code,Amount) VALUES(N'T1',1.00);
  INSERT dbo.zzMycroftFixtureB(Code,Amount) VALUES(N'T2',2.00);
  EXEC cdcsim.usp_AdvanceCapture;
  SET @max = cdcsim.fn_get_max_lsn();
  EXEC #rd N'zz_fixture_a', @f0, @max, N'all', @na OUTPUT, @ops OUTPUT, @c1 OUTPUT, @masks OUTPUT;
  EXEC #rd N'zz_fixture_b', @f0, @max, N'all', @nb OUTPUT, @ops OUTPUT, @c2 OUTPUT, @masks OUTPUT;
  INSERT #r(Check_,Result,Detail) VALUES (N'A two-table transaction is invisible while open', CASE WHEN @na = 0 AND @nb = 0 THEN N'PASS' ELSE N'FAIL' END, N'rows seen: ' + CONVERT(NVARCHAR(10),@na) + N' and ' + CONVERT(NVARCHAR(10),@nb));
 COMMIT TRANSACTION;
 EXEC cdcsim.usp_AdvanceCapture;
 SET @max = cdcsim.fn_get_max_lsn();
 EXEC #rd N'zz_fixture_a', @f0, @max, N'all', @na OUTPUT, @ops OUTPUT, @c1 OUTPUT, @masks OUTPUT;
 EXEC #rd N'zz_fixture_b', @f0, @max, N'all', @nb OUTPUT, @ops OUTPUT, @c2 OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'...and visible together after the commit', CASE WHEN @na = 1 AND @nb = 1 AND @c1 = N'T1' AND @c2 = N'T2' THEN N'PASS' ELSE N'FAIL' END, N'rows seen: ' + CONVERT(NVARCHAR(10),@na) + N' and ' + CONVERT(NVARCHAR(10),@nb));

 /* 4. A paused agent freezes the maximum LSN while writes continue; the backlog and its age grow; resuming catches up. */
 EXEC cdcsim.usp_SetAgentPaused 1;
 DECLARE @frozen BINARY(10) = cdcsim.fn_get_max_lsn();
 INSERT dbo.zzMycroftFixtureB(Code,Amount) VALUES(N'P1',3.00);
 EXEC cdcsim.usp_AdvanceCapture;
 WAITFOR DELAY '00:00:01';
 INSERT #r(Check_,Result,Detail) VALUES (N'A paused agent does not move the maximum LSN', CASE WHEN cdcsim.fn_get_max_lsn() = @frozen THEN N'PASS' ELSE N'FAIL' END, NULL);
 INSERT #r(Check_,Result,Detail) VALUES (N'The backlog and its age are measurable while paused', CASE WHEN (SELECT PendingChanges FROM cdcsim.fn_health()) >= 1 AND (SELECT DATEDIFF(SECOND, OldestPendingUtc, SYSUTCDATETIME()) FROM cdcsim.fn_health()) >= 1 AND (SELECT IsPaused FROM cdcsim.fn_health()) = 1 THEN N'PASS' ELSE N'FAIL' END,
   N'pending ' + CONVERT(NVARCHAR(20),(SELECT PendingChanges FROM cdcsim.fn_health())) + N', oldest ' + COALESCE(CONVERT(NVARCHAR(40),(SELECT OldestPendingUtc FROM cdcsim.fn_health()),126),N'none'));
 EXEC cdcsim.usp_SetAgentPaused 0;
 EXEC cdcsim.usp_AdvanceCapture;
 SET @max = cdcsim.fn_get_max_lsn();
 DECLARE @ff BINARY(10) = cdcsim.fn_increment_lsn(@frozen);
 EXEC #rd N'zz_fixture_b', @ff, @max, N'all', @nb OUTPUT, @ops OUTPUT, @c2 OUTPUT, @masks OUTPUT;
 INSERT #r(Check_,Result,Detail) VALUES (N'Resuming catches up', CASE WHEN @max > @frozen AND @c2 = N'P1' THEN N'PASS' ELSE N'FAIL' END, NULL);

 /* 5. Retention: the cleanup job moves the minimum valid LSN above a checkpoint taken earlier, which is a gap. */
 WAITFOR DELAY '00:00:00.100';
 DECLARE @minBefore BINARY(10) = cdcsim.fn_get_min_lsn(N'zz_fixture_a');
 CREATE TABLE #cl(InstanceName NVARCHAR(100), RowsRemoved BIGINT);
 INSERT #cl EXEC cdcsim.usp_Cleanup @retention_minutes = 0, @capture_instance = N'zz_fixture_a';
 INSERT #r(Check_,Result,Detail) VALUES (N'Cleanup removes captured rows older than the window', CASE WHEN (SELECT RowsRemoved FROM #cl WHERE InstanceName=N'zz_fixture_a') >= 9 AND (SELECT COUNT(*) FROM cdcsim.zz_fixture_a_CT) = 0 THEN N'PASS' ELSE N'FAIL' END, N'removed ' + CONVERT(NVARCHAR(20),(SELECT RowsRemoved FROM #cl WHERE InstanceName=N'zz_fixture_a')));
 INSERT #r(Check_,Result,Detail) VALUES (N'The minimum valid LSN moves above an older checkpoint (a gap)', CASE WHEN cdcsim.fn_get_min_lsn(N'zz_fixture_a') > @minBefore AND cdcsim.fn_get_min_lsn(N'zz_fixture_a') > @start THEN N'PASS' ELSE N'FAIL' END, NULL);
 INSERT #r(Check_,Result,Detail) VALUES (N'The other instance keeps its rows', CASE WHEN (SELECT COUNT(*) FROM cdcsim.zz_fixture_b_CT) >= 2 THEN N'PASS' ELSE N'FAIL' END, NULL);
 DROP TABLE #cl;

 /* 6. The registered sources are the instances that exist, with exactly their registered columns, triggers and checkpoints. */
 DECLARE @sources INT = (SELECT COUNT(*) FROM mycroft.Source WHERE StateCode=N'ACTIVE' AND ProviderCode=N'SIMULATED');
 INSERT #r(Check_,Result,Detail) VALUES (N'Every registered source has a capture instance', CASE WHEN @sources > 0 AND @sources = (SELECT COUNT(*) FROM mycroft.Source s JOIN cdcsim.CaptureInstance i ON i.InstanceName=s.CaptureInstance AND i.SourceSchema=s.SchemaName AND i.SourceName=s.TableName WHERE s.StateCode=N'ACTIVE' AND s.ProviderCode=N'SIMULATED') THEN N'PASS' ELSE N'FAIL' END, CONVERT(NVARCHAR(10),@sources) + N' registered');
 INSERT #r(Check_,Result,Detail) VALUES (N'The captured columns are exactly the registered columns', CASE WHEN
   (SELECT COUNT(*) FROM mycroft.SourceColumn sc JOIN mycroft.Source s ON s.SourceKey=sc.SourceKey) = (SELECT COUNT(*) FROM cdcsim.CaptureColumn cc JOIN cdcsim.CaptureInstance i ON i.CaptureInstanceId=cc.CaptureInstanceId JOIN mycroft.Source s ON s.CaptureInstance=i.InstanceName)
   AND NOT EXISTS(SELECT 1 FROM mycroft.SourceColumn sc JOIN mycroft.Source s ON s.SourceKey=sc.SourceKey WHERE NOT EXISTS(SELECT 1 FROM cdcsim.CaptureColumn cc JOIN cdcsim.CaptureInstance i ON i.CaptureInstanceId=cc.CaptureInstanceId WHERE i.InstanceName=s.CaptureInstance AND cc.ColumnName=sc.ColumnName AND cc.OrdinalPosition=sc.OrdinalPosition))
   THEN N'PASS' ELSE N'FAIL' END, NULL);
 INSERT #r(Check_,Result,Detail) VALUES (N'Each registered source has a trigger and a checkpoint', CASE WHEN
   (SELECT COUNT(*) FROM mycroft.Source s WHERE EXISTS(SELECT 1 FROM sys.triggers t WHERE t.name=N'trgMycroftCapture_' + s.CaptureInstance)) = @sources
   AND (SELECT COUNT(*) FROM mycroft.CaptureCheckpoint) = @sources THEN N'PASS' ELSE N'FAIL' END, NULL);
 INSERT #r(Check_,Result,Detail) VALUES (N'No captured column can hold free text', CASE WHEN NOT EXISTS(SELECT 1 FROM cdcsim.CaptureColumn cc JOIN cdcsim.CaptureInstance i ON i.CaptureInstanceId=cc.CaptureInstanceId JOIN mycroft.Source s ON s.CaptureInstance=i.InstanceName WHERE cc.TypeText LIKE N'%(MAX)%' OR cc.TypeText IN(N'text',N'ntext',N'xml')
   OR (cc.TypeText LIKE N'%varchar(%' AND TRY_CONVERT(INT, SUBSTRING(cc.TypeText, CHARINDEX(N'(', cc.TypeText) + 1, CHARINDEX(N')', cc.TypeText) - CHARINDEX(N'(', cc.TypeText) - 1)) > 100)) THEN N'PASS' ELSE N'FAIL' END, NULL);
END TRY
BEGIN CATCH
 IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
 INSERT #r(Check_,Result,Detail) VALUES (N'Run the checks', N'FAIL', LEFT(ERROR_PROCEDURE() + N' line ' + CONVERT(NVARCHAR(10),ERROR_LINE()) + N': ' + ERROR_MESSAGE(), 400));
END CATCH

/* 7. Clean up and restore the agent. */
BEGIN TRY
 IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
 IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_a') EXEC cdcsim.usp_DisableTable N'zz_fixture_a';
 IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_b') EXEC cdcsim.usp_DisableTable N'zz_fixture_b';
 IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=N'zz_fixture_c') EXEC cdcsim.usp_DisableTable N'zz_fixture_c';
 IF OBJECT_ID(N'dbo.zzMycroftFixtureA',N'U') IS NOT NULL DROP TABLE dbo.zzMycroftFixtureA;
 IF OBJECT_ID(N'dbo.zzMycroftFixtureB',N'U') IS NOT NULL DROP TABLE dbo.zzMycroftFixtureB;
 EXEC cdcsim.usp_SetAgentPaused @pausedBefore;
 EXEC cdcsim.usp_AdvanceCapture;
 INSERT #r(Check_,Result,Detail) VALUES (N'Clean up', CASE WHEN OBJECT_ID(N'dbo.zzMycroftFixtureA',N'U') IS NULL AND OBJECT_ID(N'dbo.zzMycroftFixtureB',N'U') IS NULL AND NOT EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName LIKE N'zz[_]fixture[_]%')
   AND NOT EXISTS(SELECT 1 FROM sys.triggers WHERE name LIKE N'trgMycroftCapture[_]zz[_]fixture%') THEN N'PASS' ELSE N'FAIL' END, N'throwaway tables, instances and triggers removed; the agent is back to its earlier state');
END TRY
BEGIN CATCH
 INSERT #r(Check_,Result,Detail) VALUES (N'Clean up', N'FAIL', LEFT(ERROR_MESSAGE(),300) + N' - drop dbo.zzMycroftFixture* and run cdcsim.usp_DisableTable for zz_fixture_a and zz_fixture_b by hand');
END CATCH
SELECT Seq, Check_ AS [Check], Result, Detail FROM #r ORDER BY Seq;
SELECT SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END) AS Failures, SUM(CASE WHEN Result=N'PASS' THEN 1 ELSE 0 END) AS Passes FROM #r;
DROP TABLE #r;
GO
IF OBJECT_ID(N'tempdb..#rd') IS NOT NULL DROP PROCEDURE #rd;
GO
SET NOEXEC OFF;
GO
