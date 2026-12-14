/*
Campus Insights - Mycroft simulated change capture (Phase M1, db/mycroft-capture-sim.sql). docs/mycroft-plan.md section 4.
Run it inside the CampusInsights database AFTER db/01-schema.sql, the seeds (including seed/13-mycroft.sql, which holds the capture allow-list) and 02-verify.sql, so the seed does not fill the change tables.
db/reset-db.ps1 and db/run-all.sql run it in that place. Re-runnable: it first removes what an earlier run created (its triggers on the source tables and everything in the schema cdcsim), then builds it again.
This script destroys any captured-but-unread changes. It never touches a Campus Insights table except to add and remove its own AFTER triggers on the registered source tables.

What it builds: a simulation of SQL Server change data capture that sees a write from anywhere (the API, a seed script, a query typed in SSMS) because it is made of AFTER triggers, and that keeps the
parts of CDC the capture engine depends on (an LSN that orders changes, a watermark that moves only when the capture agent runs, a retention window, a minimum valid LSN, an update mask, before and
after rows). It is not log based and its LSNs are rowversion based (section 4.3). In production this script is never run: the real CDC enable script takes its place.
  cdcsim.CaptureInstance, CaptureColumn, CaptureState      metadata, like cdc.change_tables and cdc.captured_columns, and the agent's state
  cdcsim.<instance>_CT                                      one change table per capture instance: RowVer (rowversion), SourceRowKey, Operation (1 delete, 2 insert, 3 update before, 4 update after),
                                                            UpdateMask (bit n = the captured column with ordinal n changed), CapturedUtc, then the captured columns only
  cdcsim.fn_cdc_get_all_changes_<instance>(from, to, option) the generated per-instance reader; returns only what is at or below the agent's watermark
  cdcsim.fn_get_min_lsn, fn_get_max_lsn, fn_increment_lsn, fn_map_lsn_to_time, fn_is_bit_set, fn_rv_to_lsn, fn_lsn_to_rv, fn_health
  cdcsim.usp_EnableTable (the shape of sys.sp_cdc_enable_table), usp_DisableTable, usp_AdvanceCapture (the agent's tick), usp_SetAgentPaused, usp_Cleanup (the cleanup job)
The reader never goes past MIN_ACTIVE_ROWVERSION(), so a transaction that has not committed is not visible and a multi-table transaction becomes visible all at once.
*/
SET NOCOUNT ON;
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
IF OBJECT_ID(N'mycroft.Source',N'U') IS NULL OR NOT EXISTS(SELECT 1 FROM mycroft.Source)
BEGIN
 RAISERROR(N'The capture allow-list is empty: run db/01-schema.sql and db/seed/13-mycroft.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
/* 0. Remove an earlier install: the capture triggers first, then every object in cdcsim. */
DECLARE @drop NVARCHAR(MAX) = N'';
SELECT @drop += N'DROP TRIGGER ' + QUOTENAME(OBJECT_SCHEMA_NAME(t.object_id)) + N'.' + QUOTENAME(t.name) + N';' + CHAR(10)
FROM sys.triggers t WHERE t.name LIKE N'trgMycroftCapture[_]%' AND t.parent_class = 1;
IF LEN(@drop) > 0 EXEC(@drop);
IF SCHEMA_ID(N'cdcsim') IS NOT NULL
BEGIN
 SET @drop = N'';
 SELECT @drop += N'DROP VIEW ' + QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) + N';' + CHAR(10) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'cdcsim' AND o.type=N'V';
 SELECT @drop += N'DROP FUNCTION ' + QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) + N';' + CHAR(10) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'cdcsim' AND o.type IN(N'FN',N'IF',N'TF');
 SELECT @drop += N'DROP PROCEDURE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) + N';' + CHAR(10) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'cdcsim' AND o.type=N'P';
 /* Foreign keys first: a table another one references cannot be dropped, and the drop order below is arbitrary. */
 SELECT @drop += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';' + CHAR(10) FROM sys.foreign_keys fk JOIN sys.objects o ON o.object_id=fk.parent_object_id JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'cdcsim';
 SELECT @drop += N'DROP TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) + N';' + CHAR(10) FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'cdcsim' AND o.type=N'U';
 IF LEN(@drop) > 0 EXEC(@drop);
 DROP SCHEMA cdcsim;
END
EXEC(N'CREATE SCHEMA cdcsim AUTHORIZATION dbo');
GO
/* 1. Metadata and the agent's state. */
CREATE TABLE cdcsim.CaptureInstance(
 CaptureInstanceId BIGINT IDENTITY PRIMARY KEY, InstanceName NVARCHAR(100) NOT NULL, SourceSchema NVARCHAR(30) NOT NULL, SourceName NVARCHAR(80) NOT NULL, SourceKeyColumn NVARCHAR(128) NOT NULL,
 LowWaterRv BINARY(8) NOT NULL DEFAULT 0x0000000000000000, CreatedUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CONSTRAINT UQ_cdcsim_CaptureInstance UNIQUE(InstanceName));
CREATE TABLE cdcsim.CaptureColumn(
 CaptureColumnId BIGINT IDENTITY PRIMARY KEY, CaptureInstanceId BIGINT NOT NULL, ColumnName NVARCHAR(128) NOT NULL, OrdinalPosition INT NOT NULL, TypeText NVARCHAR(60) NOT NULL,
 CONSTRAINT UQ_cdcsim_CaptureColumn UNIQUE(CaptureInstanceId,ColumnName), CONSTRAINT FK_cdcsim_CaptureColumn_Instance FOREIGN KEY(CaptureInstanceId) REFERENCES cdcsim.CaptureInstance(CaptureInstanceId));
/* One row. CapturedThroughRv is the watermark the capture agent has reached: nothing above it is readable. While IsPaused is 1 the agent does not move it, as when the capture job is stopped. */
CREATE TABLE cdcsim.CaptureState(
 CaptureStateId BIGINT NOT NULL PRIMARY KEY, IsPaused BIT NOT NULL, CapturedThroughRv BINARY(8) NOT NULL, CapturedThroughUtc DATETIME2(3) NOT NULL, AgentLastTickUtc DATETIME2(3) NOT NULL,
 CONSTRAINT CK_cdcsim_CaptureState_One CHECK(CaptureStateId=1));
INSERT cdcsim.CaptureState(CaptureStateId,IsPaused,CapturedThroughRv,CapturedThroughUtc,AgentLastTickUtc)
VALUES(1,0,CONVERT(BINARY(8),CONVERT(BIGINT,MIN_ACTIVE_ROWVERSION())-1),SYSUTCDATETIME(),SYSUTCDATETIME());
GO
/* A view over every change table (instance, rowversion, capture time): the capture lag and the LSN to time map read it. It is rebuilt whenever an instance is enabled or disabled. */
CREATE VIEW cdcsim.vwChangeIndex AS
SELECT CONVERT(NVARCHAR(100),NULL) AS InstanceName, CONVERT(BINARY(8),NULL) AS RowVer, CONVERT(DATETIME2(3),NULL) AS CapturedUtc WHERE 1=0;
GO
/* 2. LSN helpers. An LSN is the 8-byte rowversion padded with two zero bytes on the left. */
CREATE FUNCTION cdcsim.fn_rv_to_lsn(@rv BINARY(8)) RETURNS BINARY(10) AS BEGIN RETURN CONVERT(BINARY(10), 0x0000 + @rv); END;
GO
CREATE FUNCTION cdcsim.fn_lsn_to_rv(@lsn BINARY(10)) RETURNS BINARY(8) AS BEGIN RETURN CONVERT(BINARY(8), SUBSTRING(@lsn,3,8)); END;
GO
CREATE FUNCTION cdcsim.fn_increment_lsn(@lsn BINARY(10)) RETURNS BINARY(10) AS
BEGIN RETURN CONVERT(BINARY(10), 0x0000 + CONVERT(BINARY(8), CONVERT(BIGINT, CONVERT(BINARY(8), SUBSTRING(@lsn,3,8))) + 1)); END;
GO
/* The highest LSN the capture agent has reached (the watermark). */
CREATE FUNCTION cdcsim.fn_get_max_lsn() RETURNS BINARY(10) AS
BEGIN RETURN (SELECT CONVERT(BINARY(10), 0x0000 + s.CapturedThroughRv) FROM cdcsim.CaptureState s WHERE s.CaptureStateId=1); END;
GO
/* The lowest LSN still held for an instance: just above what the cleanup job has removed. A checkpoint below it is a gap. NULL for an unknown instance. */
CREATE FUNCTION cdcsim.fn_get_min_lsn(@capture_instance NVARCHAR(100)) RETURNS BINARY(10) AS
BEGIN RETURN (SELECT CONVERT(BINARY(10), 0x0000 + CONVERT(BINARY(8), CONVERT(BIGINT, i.LowWaterRv) + 1)) FROM cdcsim.CaptureInstance i WHERE i.InstanceName=@capture_instance); END;
GO
/* The time a change was captured, for the newest change at or below the LSN; NULL when that change has been cleaned up. */
CREATE FUNCTION cdcsim.fn_map_lsn_to_time(@lsn BINARY(10)) RETURNS DATETIME2(3) AS
BEGIN
 RETURN (SELECT TOP (1) v.CapturedUtc FROM cdcsim.vwChangeIndex v WHERE v.RowVer <= CONVERT(BINARY(8), SUBSTRING(@lsn,3,8)) ORDER BY v.RowVer DESC);
END;
GO
/* Is the captured column with this 1-based ordinal marked in the update mask? */
CREATE FUNCTION cdcsim.fn_is_bit_set(@position INT, @mask INT) RETURNS BIT AS
BEGIN RETURN CASE WHEN (@mask & POWER(2, @position - 1)) <> 0 THEN 1 ELSE 0 END; END;
GO
/* The agent and the backlog in one row: the capture lag is how long the oldest change above the watermark has waited, and PendingChanges counts what the agent has not reached. */
CREATE FUNCTION cdcsim.fn_health() RETURNS TABLE AS RETURN
SELECT s.IsPaused, CONVERT(BINARY(10), 0x0000 + s.CapturedThroughRv) AS CapturedThroughLsn, s.CapturedThroughUtc, s.AgentLastTickUtc,
 (SELECT COUNT_BIG(*) FROM cdcsim.vwChangeIndex v WHERE v.RowVer > s.CapturedThroughRv) AS PendingChanges,
 (SELECT MIN(v.CapturedUtc) FROM cdcsim.vwChangeIndex v WHERE v.RowVer > s.CapturedThroughRv) AS OldestPendingUtc
FROM cdcsim.CaptureState s WHERE s.CaptureStateId=1;
GO
/* 3. The agent. Each tick moves the watermark to just below the oldest uncommitted rowversion, unless the agent is paused. */
CREATE PROCEDURE cdcsim.usp_AdvanceCapture AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @ceiling BINARY(8) = CONVERT(BINARY(8), CONVERT(BIGINT, MIN_ACTIVE_ROWVERSION()) - 1);
 UPDATE cdcsim.CaptureState SET
  CapturedThroughRv = CASE WHEN IsPaused=1 OR @ceiling < CapturedThroughRv THEN CapturedThroughRv ELSE @ceiling END,
  CapturedThroughUtc = CASE WHEN IsPaused=1 THEN CapturedThroughUtc ELSE SYSUTCDATETIME() END,
  AgentLastTickUtc = SYSUTCDATETIME()
 WHERE CaptureStateId=1;
END;
GO
CREATE PROCEDURE cdcsim.usp_SetAgentPaused @paused BIT AS
BEGIN
 SET NOCOUNT ON;
 UPDATE cdcsim.CaptureState SET IsPaused=@paused WHERE CaptureStateId=1;
END;
GO
/* 4. The change tables, triggers and readers. */
CREATE PROCEDURE cdcsim.usp_RebuildIndexView AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @sql NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), N'SELECT N''' + i.InstanceName + N''' AS InstanceName, CONVERT(BINARY(8),RowVer) AS RowVer, CapturedUtc FROM cdcsim.' + QUOTENAME(i.InstanceName + N'_CT')), N' UNION ALL ') FROM cdcsim.CaptureInstance i);
 IF @sql IS NULL SET @sql = N'SELECT CONVERT(NVARCHAR(100),NULL) AS InstanceName, CONVERT(BINARY(8),NULL) AS RowVer, CONVERT(DATETIME2(3),NULL) AS CapturedUtc WHERE 1=0';
 SET @sql = N'CREATE OR ALTER VIEW cdcsim.vwChangeIndex AS ' + @sql;
 EXEC(@sql);
END;
GO
/* Enable capture for one table. Like sys.sp_cdc_enable_table: the source table, a capture instance name and the captured column list (an allow-list; a column that can hold free text is refused).
   The table's primary key (one column) is always kept as SourceRowKey. Mycroft and cdcsim tables are refused. */
CREATE PROCEDURE cdcsim.usp_EnableTable @source_schema NVARCHAR(30), @source_name NVARCHAR(80), @capture_instance NVARCHAR(100), @captured_column_list NVARCHAR(MAX) AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF @source_schema IN(N'mycroft',N'cdcsim') THROW 52002, N'Mycroft never captures its own tables.', 1;
 IF @capture_instance IS NULL OR @capture_instance LIKE N'%[^A-Za-z0-9_]%' THROW 52004, N'A capture instance name has letters, digits and underscores only.', 1;
 DECLARE @src NVARCHAR(300) = QUOTENAME(@source_schema) + N'.' + QUOTENAME(@source_name);
 DECLARE @oid INT = OBJECT_ID(@src, N'U');
 IF @oid IS NULL THROW 52001, N'The source table does not exist.', 1;
 IF EXISTS(SELECT 1 FROM cdcsim.CaptureInstance WHERE InstanceName=@capture_instance) THROW 52003, N'That capture instance already exists.', 1;
 IF (SELECT COUNT(*) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id WHERE i.object_id=@oid AND i.is_primary_key=1) <> 1
  THROW 52005, N'The source table needs a primary key of exactly one column.', 1;
 DECLARE @key NVARCHAR(128) = (SELECT c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=@oid AND i.is_primary_key=1);
 DECLARE @list NVARCHAR(MAX) = REPLACE(@captured_column_list, N' ', N'');
 DECLARE @wanted INT = LEN(@list) - LEN(REPLACE(@list, N',', N'')) + 1;
 CREATE TABLE #cols(Ordinal INT NOT NULL, ColumnName NVARCHAR(128) NOT NULL, TypeText NVARCHAR(60) NOT NULL, IsFreeText BIT NOT NULL);
 INSERT #cols(Ordinal,ColumnName,TypeText,IsFreeText)
 SELECT ROW_NUMBER() OVER(ORDER BY CHARINDEX(N',' + n.v + N',', N',' + @list + N',')), c.name,
  CASE WHEN ty.name IN(N'nvarchar',N'nchar') THEN ty.name + N'(' + CASE WHEN c.max_length=-1 THEN N'MAX' ELSE CONVERT(NVARCHAR(10), c.max_length/2) END + N')'
       WHEN ty.name IN(N'varchar',N'char',N'varbinary',N'binary') THEN ty.name + N'(' + CASE WHEN c.max_length=-1 THEN N'MAX' ELSE CONVERT(NVARCHAR(10), c.max_length) END + N')'
       WHEN ty.name IN(N'decimal',N'numeric') THEN ty.name + N'(' + CONVERT(NVARCHAR(10), c.precision) + N',' + CONVERT(NVARCHAR(10), c.scale) + N')'
       WHEN ty.name IN(N'datetime2',N'time',N'datetimeoffset') THEN ty.name + N'(' + CONVERT(NVARCHAR(10), c.scale) + N')'
       ELSE ty.name END,
  CASE WHEN ty.name IN(N'text',N'ntext',N'image',N'xml',N'timestamp',N'sql_variant',N'geography',N'geometry',N'hierarchyid') THEN 1
       WHEN ty.name IN(N'nvarchar',N'varchar',N'nchar',N'char',N'varbinary',N'binary') AND (c.max_length=-1 OR (CASE WHEN ty.name IN(N'nvarchar',N'nchar') THEN c.max_length/2 ELSE c.max_length END) > 100) THEN 1
       ELSE 0 END
 FROM (SELECT LTRIM(RTRIM(value)) AS v FROM STRING_SPLIT(@list, N',')) n
 JOIN sys.columns c ON c.object_id=@oid AND c.name=n.v JOIN sys.types ty ON ty.user_type_id=c.user_type_id;
 IF (SELECT COUNT(*) FROM #cols) <> @wanted THROW 52007, N'A column in the captured column list does not exist in the source table (or is listed twice).', 1;
 IF (SELECT COUNT(*) FROM #cols) > 30 THROW 52008, N'At most 30 columns can be captured by one instance.', 1;
 IF EXISTS(SELECT 1 FROM #cols WHERE IsFreeText=1) THROW 52006, N'A column that can hold free text (or is wider than 100 characters) cannot be captured.', 1;

 DECLARE @ct NVARCHAR(300) = N'cdcsim.' + QUOTENAME(@capture_instance + N'_CT');
 DECLARE @colDefs NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), QUOTENAME(ColumnName) + N' ' + TypeText + N' NULL'), N', ') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @cols NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), QUOTENAME(ColumnName)), N',') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @selD NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), N'd.' + QUOTENAME(ColumnName)), N',') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @selI NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), N'i.' + QUOTENAME(ColumnName)), N',') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @selC NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), N'c.' + QUOTENAME(ColumnName)), N',') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @mask NVARCHAR(MAX) = (SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), N'CASE WHEN d.' + QUOTENAME(ColumnName) + N'=i.' + QUOTENAME(ColumnName) + N' OR (d.' + QUOTENAME(ColumnName) + N' IS NULL AND i.' + QUOTENAME(ColumnName) + N' IS NULL) THEN 0 ELSE ' + CONVERT(NVARCHAR(12), POWER(2, Ordinal - 1)) + N' END'), N' + ') WITHIN GROUP (ORDER BY Ordinal) FROM #cols);
 DECLARE @k NVARCHAR(130) = QUOTENAME(@key);
 DECLARE @sql NVARCHAR(MAX);

 BEGIN TRANSACTION;
 SET @sql = N'CREATE TABLE ' + @ct + N'(RowVer ROWVERSION NOT NULL, SourceRowKey BIGINT NOT NULL, Operation TINYINT NOT NULL, UpdateMask INT NOT NULL, CapturedUtc DATETIME2(3) NOT NULL CONSTRAINT '
  + QUOTENAME(N'DF_' + @capture_instance + N'_CapturedUtc') + N' DEFAULT SYSUTCDATETIME(), ' + @colDefs + N')';
 EXEC(@sql);
 SET @sql = N'CREATE UNIQUE CLUSTERED INDEX ' + QUOTENAME(N'CX_' + @capture_instance + N'_CT') + N' ON ' + @ct + N'(RowVer)';
 EXEC(@sql);

 INSERT cdcsim.CaptureInstance(InstanceName,SourceSchema,SourceName,SourceKeyColumn) VALUES(@capture_instance,@source_schema,@source_name,@key);
 DECLARE @id BIGINT = SCOPE_IDENTITY();
 INSERT cdcsim.CaptureColumn(CaptureInstanceId,ColumnName,OrdinalPosition,TypeText) SELECT @id, ColumnName, Ordinal, TypeText FROM #cols;

 /* Delete, insert, and an update as a before row (3) and an after row (4), written in that order. A row whose captured columns did not change is not captured (its mask would be 0). */
 SET @sql = N'CREATE TRIGGER ' + QUOTENAME(@source_schema) + N'.' + QUOTENAME(N'trgMycroftCapture_' + @capture_instance) + N' ON ' + @src + N' AFTER INSERT, UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 INSERT ' + @ct + N'(SourceRowKey,Operation,UpdateMask,' + @cols + N') SELECT d.' + @k + N',1,0,' + @selD + N' FROM deleted d WHERE NOT EXISTS(SELECT 1 FROM inserted i WHERE i.' + @k + N'=d.' + @k + N');
 INSERT ' + @ct + N'(SourceRowKey,Operation,UpdateMask,' + @cols + N') SELECT i.' + @k + N',2,0,' + @selI + N' FROM inserted i WHERE NOT EXISTS(SELECT 1 FROM deleted d WHERE d.' + @k + N'=i.' + @k + N');
 INSERT ' + @ct + N'(SourceRowKey,Operation,UpdateMask,' + @cols + N') SELECT d.' + @k + N',3,m.Mask,' + @selD + N' FROM deleted d JOIN inserted i ON i.' + @k + N'=d.' + @k + N' CROSS APPLY(SELECT ' + @mask + N' AS Mask) m WHERE m.Mask<>0;
 INSERT ' + @ct + N'(SourceRowKey,Operation,UpdateMask,' + @cols + N') SELECT i.' + @k + N',4,m.Mask,' + @selI + N' FROM deleted d JOIN inserted i ON i.' + @k + N'=d.' + @k + N' CROSS APPLY(SELECT ' + @mask + N' AS Mask) m WHERE m.Mask<>0;
END';
 EXEC(@sql);

 SET @sql = N'CREATE FUNCTION cdcsim.' + QUOTENAME(N'fn_cdc_get_all_changes_' + @capture_instance) + N'(@from_lsn BINARY(10), @to_lsn BINARY(10), @row_filter_option NVARCHAR(30)) RETURNS TABLE AS RETURN
SELECT CONVERT(BINARY(10), 0x0000 + CONVERT(BINARY(8), c.RowVer)) AS [__$start_lsn], CONVERT(BINARY(10), 0x0000 + CONVERT(BINARY(8), c.RowVer)) AS [__$seqval], CONVERT(INT, c.Operation) AS [__$operation],
 c.UpdateMask AS [__$update_mask], c.CapturedUtc AS [__$captured_utc], c.SourceRowKey AS [__$source_key], ' + @selC + N'
FROM ' + @ct + N' c
WHERE c.RowVer >= CONVERT(BINARY(8), SUBSTRING(@from_lsn,3,8)) AND c.RowVer <= CONVERT(BINARY(8), SUBSTRING(@to_lsn,3,8))
 AND c.RowVer <= (SELECT s.CapturedThroughRv FROM cdcsim.CaptureState s WHERE s.CaptureStateId=1)
 AND (@row_filter_option = N''all update old'' OR c.Operation <> 3)';
 EXEC(@sql);

 EXEC cdcsim.usp_RebuildIndexView;
 COMMIT TRANSACTION;
END;
GO
CREATE PROCEDURE cdcsim.usp_DisableTable @capture_instance NVARCHAR(100) AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 DECLARE @id BIGINT, @schema NVARCHAR(30);
 SELECT @id = CaptureInstanceId, @schema = SourceSchema FROM cdcsim.CaptureInstance WHERE InstanceName=@capture_instance;
 IF @id IS NULL THROW 52010, N'No such capture instance.', 1;
 DECLARE @sql NVARCHAR(MAX);
 BEGIN TRANSACTION;
 SET @sql = N'DROP TRIGGER IF EXISTS ' + QUOTENAME(@schema) + N'.' + QUOTENAME(N'trgMycroftCapture_' + @capture_instance); EXEC(@sql);
 SET @sql = N'DROP FUNCTION IF EXISTS cdcsim.' + QUOTENAME(N'fn_cdc_get_all_changes_' + @capture_instance); EXEC(@sql);
 SET @sql = N'DROP TABLE IF EXISTS cdcsim.' + QUOTENAME(@capture_instance + N'_CT'); EXEC(@sql);
 DELETE cdcsim.CaptureColumn WHERE CaptureInstanceId=@id;
 DELETE cdcsim.CaptureInstance WHERE CaptureInstanceId=@id;
 EXEC cdcsim.usp_RebuildIndexView;
 COMMIT TRANSACTION;
END;
GO
/* The cleanup job: remove changes older than the retention window that the agent has already passed, and move the instance's minimum valid LSN up. @capture_instance NULL means every instance.
   Returns one row per instance with the number of rows removed. A reader whose checkpoint is below the new minimum has a gap. */
CREATE PROCEDURE cdcsim.usp_Cleanup @retention_minutes INT, @capture_instance NVARCHAR(100) = NULL AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @cut DATETIME2(3) = DATEADD(MINUTE, -@retention_minutes, SYSUTCDATETIME());
 DECLARE @wm BINARY(8) = (SELECT CapturedThroughRv FROM cdcsim.CaptureState WHERE CaptureStateId=1);
 CREATE TABLE #done(InstanceName NVARCHAR(100) NOT NULL, RowsRemoved BIGINT NOT NULL);
 DECLARE @name NVARCHAR(100), @sql NVARCHAR(MAX), @low BINARY(8), @n BIGINT;
 DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT InstanceName FROM cdcsim.CaptureInstance WHERE @capture_instance IS NULL OR InstanceName=@capture_instance;
 OPEN c; FETCH NEXT FROM c INTO @name;
 WHILE @@FETCH_STATUS = 0
 BEGIN
  SET @low = NULL;
  SET @sql = N'SELECT @low = MAX(CONVERT(BINARY(8),RowVer)) FROM cdcsim.' + QUOTENAME(@name + N'_CT') + N' WHERE CapturedUtc < @cut AND RowVer <= @wm';
  EXEC sp_executesql @sql, N'@cut DATETIME2(3), @wm BINARY(8), @low BINARY(8) OUTPUT', @cut=@cut, @wm=@wm, @low=@low OUTPUT;
  SET @n = 0;
  IF @low IS NOT NULL
  BEGIN
   SET @sql = N'DELETE FROM cdcsim.' + QUOTENAME(@name + N'_CT') + N' WHERE RowVer <= @low; SET @n = @@ROWCOUNT;';
   EXEC sp_executesql @sql, N'@low BINARY(8), @n BIGINT OUTPUT', @low=@low, @n=@n OUTPUT;
   UPDATE cdcsim.CaptureInstance SET LowWaterRv = @low WHERE InstanceName=@name AND LowWaterRv < @low;
  END
  INSERT #done(InstanceName,RowsRemoved) VALUES(@name,@n);
  FETCH NEXT FROM c INTO @name;
 END
 CLOSE c; DEALLOCATE c;
 SELECT InstanceName, RowsRemoved FROM #done ORDER BY InstanceName;
END;
GO
/* 5. Enable capture for every active source in the registry (the allow-list lives in mycroft.Source and mycroft.SourceColumn, seed/13-mycroft.sql). */
DECLARE @schema NVARCHAR(30), @name NVARCHAR(80), @inst NVARCHAR(100), @cols NVARCHAR(MAX), @n INT = 0;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
 SELECT s.SchemaName, s.TableName, s.CaptureInstance, STRING_AGG(CONVERT(NVARCHAR(MAX), sc.ColumnName), N',') WITHIN GROUP (ORDER BY sc.OrdinalPosition)
 FROM mycroft.Source s JOIN mycroft.SourceColumn sc ON sc.SourceKey=s.SourceKey
 WHERE s.StateCode=N'ACTIVE' AND s.ProviderCode=N'SIMULATED'
 GROUP BY s.SourceKey, s.SchemaName, s.TableName, s.CaptureInstance ORDER BY s.SourceKey;
OPEN c; FETCH NEXT FROM c INTO @schema, @name, @inst, @cols;
WHILE @@FETCH_STATUS = 0
BEGIN
 EXEC cdcsim.usp_EnableTable @source_schema=@schema, @source_name=@name, @capture_instance=@inst, @captured_column_list=@cols;
 SET @n += 1;
 FETCH NEXT FROM c INTO @schema, @name, @inst, @cols;
END
CLOSE c; DEALLOCATE c;
/* 6. Baseline: move the watermark to now, and start every source's checkpoint there. Nothing before this moment is replayed. */
EXEC cdcsim.usp_AdvanceCapture;
DELETE FROM mycroft.CaptureCheckpoint;
INSERT INTO mycroft.CaptureCheckpoint(SourceKey,LastLsn,LastLsnTimeUtc,StatusCode)
SELECT s.SourceKey, cdcsim.fn_get_max_lsn(), SYSUTCDATETIME(), N'OK' FROM mycroft.Source s WHERE s.StateCode=N'ACTIVE' AND s.ProviderCode=N'SIMULATED';
INSERT INTO mycroft.AdminAudit(AppUserKey,ActionCode,TargetType,TargetCode,DetailText)
VALUES(NULL,N'CAPTURE_INSTALLED',N'CAPTURE',N'SIMULATED',N'Simulated capture installed for ' + CONVERT(NVARCHAR(10), @n) + N' sources; every checkpoint starts at the baseline.');
PRINT N'Mycroft simulated capture installed: ' + CONVERT(NVARCHAR(10), @n) + N' capture instances, baseline set.';
SELECT i.InstanceName, i.SourceSchema + N'.' + i.SourceName AS SourceTable, COUNT(c.CaptureColumnId) AS CapturedColumns FROM cdcsim.CaptureInstance i LEFT JOIN cdcsim.CaptureColumn c ON c.CaptureInstanceId=i.CaptureInstanceId GROUP BY i.InstanceName, i.SourceSchema, i.SourceName ORDER BY i.InstanceName;
GO
SET NOEXEC OFF;
GO
