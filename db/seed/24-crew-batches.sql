/*
Campus Insights - Campus Crew turn crews seed (CRW5) (db/seed/24-crew-batches.sql)
Run after db/01-schema.sql and seed 23 (it needs the demonstration company, its approved properties and its technician). Adds three crew batches for the demonstration company from the turn board it
already has: one planned for 14 December 2026 (three units, one already done), one planned for the next day, and one from 12 December with a unit done and a unit sent back for quality. The turn
board is read, never changed. A batch is one floor of one building at one property in one phase, so each is built from a group of at least two turns at the same stage on the same floor; where the data
holds no such group the batch is skipped. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.CrewJobReview) RAISERROR(N'Load the Campus Crew completion review seed first (seed 23).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.CrewBatch)
 BEGIN
  DECLARE @Bw BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
  DECLARE @Tech BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode=N'TECHNICIAN' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
  DECLARE @Boss BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode IN(N'ADMIN',N'DISPATCHER',N'SUPERVISOR') AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
  IF @Bw IS NULL OR @Tech IS NULL RAISERROR(N'The demonstration company or its technician is missing.',16,1);

  /* Groups of at least two turns at one stage on one floor, at properties the company is approved for, in no open batch. */
  CREATE TABLE #G(g INT NOT NULL, PropertyKey BIGINT NOT NULL, BuildingKey BIGINT NOT NULL, FloorNumber INT NOT NULL, StageCode NVARCHAR(20) NOT NULL);
  CREATE TABLE #U(g INT NOT NULL, TurnKey BIGINT NOT NULL, rn INT NOT NULL);
  ;WITH C AS(
   SELECT t.TurnBoardItemKey,t.PropertyKey,un.BuildingKey,CAST(un.FloorNumber AS INT) AS FloorNumber,t.StageCode
   FROM app.TurnBoardItem t JOIN dw.DimUnit un ON un.UnitKey=t.UnitKey
   JOIN app.VendorCoverage vc ON vc.OrganizationKey=@Bw AND vc.PropertyKey=t.PropertyKey AND (vc.ApprovedUntil IS NULL OR vc.ApprovedUntil>='2026-12-14')
   WHERE t.StageCode IN(N'REPAIR',N'PAINT',N'CLEAN',N'FURNISH')
     AND NOT EXISTS(SELECT 1 FROM app.CrewBatchUnit o WHERE o.TurnBoardItemKey=t.TurnBoardItemKey AND o.StatusCode<>N'DONE')),
  K AS(SELECT PropertyKey,BuildingKey,FloorNumber,StageCode,COUNT(*) AS n FROM C GROUP BY PropertyKey,BuildingKey,FloorNumber,StageCode HAVING COUNT(*)>=2)
  INSERT INTO #G(g,PropertyKey,BuildingKey,FloorNumber,StageCode)
  SELECT TOP(3) ROW_NUMBER() OVER(ORDER BY n DESC,PropertyKey,BuildingKey,FloorNumber,StageCode),PropertyKey,BuildingKey,FloorNumber,StageCode FROM K ORDER BY n DESC,PropertyKey,BuildingKey,FloorNumber,StageCode;
  INSERT INTO #U(g,TurnKey,rn)
  SELECT x.g,x.TurnBoardItemKey,x.rn FROM(
   SELECT g.g,t.TurnBoardItemKey,ROW_NUMBER() OVER(PARTITION BY g.g ORDER BY un.UnitCode) AS rn
   FROM #G g JOIN app.TurnBoardItem t ON t.PropertyKey=g.PropertyKey AND t.StageCode=g.StageCode
   JOIN dw.DimUnit un ON un.UnitKey=t.UnitKey AND un.BuildingKey=g.BuildingKey AND CAST(un.FloorNumber AS INT)=g.FloorNumber) x WHERE x.rn<=3;

  /* g=1 today, g=2 tomorrow, g=3 two days ago. */
  INSERT INTO app.CrewBatch(PropertyKey,BuildingKey,FloorNumber,OrganizationKey,PhaseCode,WorkDate,LeadWorkerKey,PlannedByWorkerKey,PlannedAtUtc)
  SELECT g.PropertyKey,g.BuildingKey,g.FloorNumber,@Bw,g.StageCode,
         CASE g.g WHEN 1 THEN '2026-12-14' WHEN 2 THEN '2026-12-15' ELSE '2026-12-12' END,@Tech,COALESCE(@Boss,@Tech),'2026-12-10T09:00:00'
  FROM #G g ORDER BY g.g;

  INSERT INTO app.CrewBatchUnit(CrewBatchKey,TurnBoardItemKey,StatusCode,ReasonCode,UpdatedAtUtc,UpdatedByWorkerKey)
  SELECT b.CrewBatchKey,u.TurnKey,
         CASE WHEN g.g=1 AND u.rn=1 THEN N'DONE' WHEN g.g=3 AND u.rn=1 THEN N'DONE' WHEN g.g=3 AND u.rn=2 THEN N'REWORK' ELSE N'PENDING' END,
         CASE WHEN g.g=3 AND u.rn=2 THEN N'QUALITY' ELSE NULL END,
         CASE WHEN g.g=1 AND u.rn=1 THEN '2026-12-14T08:30:00' WHEN g.g=3 AND u.rn<=2 THEN '2026-12-12T15:00:00' ELSE '2026-12-10T09:00:00' END,
         CASE WHEN (g.g=1 AND u.rn=1) OR (g.g=3 AND u.rn<=2) THEN @Tech ELSE COALESCE(@Boss,@Tech) END
  FROM #G g JOIN #U u ON u.g=g.g
  JOIN app.CrewBatch b ON b.OrganizationKey=@Bw AND b.PropertyKey=g.PropertyKey AND b.BuildingKey=g.BuildingKey AND b.FloorNumber=g.FloorNumber AND b.PhaseCode=g.StageCode
       AND b.WorkDate=CASE g.g WHEN 1 THEN '2026-12-14' WHEN 2 THEN '2026-12-15' ELSE '2026-12-12' END;
  DROP TABLE #U;
  DROP TABLE #G;
  PRINT 'Campus Insights Campus Crew turn crews seed (CRW5) done.';
 END
 ELSE PRINT 'Campus Insights Campus Crew turn crews seed (CRW5) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 24-crew-batches.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
