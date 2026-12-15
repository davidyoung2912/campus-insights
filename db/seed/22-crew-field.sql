/*
Campus Insights - Campus Crew field execution seed (CRW3) (db/seed/22-crew-field.sql)
Run after db/01-schema.sql and seed 21 (it needs the demonstration company's jobs). Adds three more accepted jobs assigned to the demonstration technician, each at a different point of the work on site:
one on site with part of the checklist, a labour line and a before picture; one blocked (no access); one done and waiting for the property to review. The job accepted in seed 21 stays not started, so the
technician can walk the whole flow. Work orders are read, never changed. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.CrewJob) RAISERROR(N'Load the Campus Crew work queue seed first (seed 21).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.CrewJobVisit)
 BEGIN
  DECLARE @Bw BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
  DECLARE @Tech BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode=N'TECHNICIAN' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);

  /* Three open work orders at the first three properties by key that are not yet offered to anyone. */
  CREATE TABLE #F(g INT NOT NULL, WorkOrderKey BIGINT NOT NULL);
  ;WITH P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) AS n FROM dw.DimProperty)
  INSERT INTO #F(g,WorkOrderKey)
  SELECT TOP(3) ROW_NUMBER() OVER(ORDER BY p.n,w.WorkOrderKey DESC),w.WorkOrderKey
  FROM dw.FactWorkOrder w JOIN P p ON p.PropertyKey=w.PropertyKey
  WHERE p.PropertyKey IN(SELECT PropertyKey FROM app.VendorCoverage WHERE OrganizationKey=@Bw AND (ApprovedUntil IS NULL OR ApprovedUntil>='2026-12-14')) AND w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND w.WorkOrderKey NOT IN(SELECT WorkOrderKey FROM app.CrewJob)
  ORDER BY p.n,w.WorkOrderKey DESC;

  IF (SELECT COUNT(*) FROM #F)<3
  BEGIN
   DECLARE @Free INT=(SELECT COUNT(*) FROM dw.FactWorkOrder w WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND w.WorkOrderKey NOT IN(SELECT WorkOrderKey FROM app.CrewJob));
   DECLARE @Cov INT=(SELECT COUNT(*) FROM app.VendorCoverage WHERE OrganizationKey=@Bw);
   RAISERROR(N'Fewer than three unused open work orders at the properties the demonstration company covers (unused open work orders anywhere: %d; coverage rows: %d).',16,1,@Free,@Cov);
  END
  INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,AssignedWorkerKey,StatusCode,WindowDate,WindowCode,OfferedUntil,DecidedByWorkerKey,DecidedAtUtc)
  SELECT @Bw,WorkOrderKey,@Tech,N'ACCEPTED','2026-12-14',CASE g WHEN 1 THEN N'MORNING' WHEN 2 THEN N'AFTERNOON' ELSE N'ANYTIME' END,'2026-12-18',@Tech,'2026-12-12T15:00:00' FROM #F;

  DECLARE @J1 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #F f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=1);
  DECLARE @J2 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #F f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=2);
  DECLARE @J3 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #F f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=3);

  IF @J1 IS NOT NULL
  BEGIN
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,UpdatedAtUtc) VALUES(@J1,N'ARRIVED','2026-12-14T08:10:00',@Tech,'2026-12-14T09:00:00');
   INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc) VALUES(@J1,N'SAFE','2026-12-14T08:15:00'),(@J1,N'SCOPE','2026-12-14T08:20:00');
   INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc) VALUES(@J1,N'LABOUR',NULL,1.5,'2026-12-14T09:00:00'),(@J1,N'MATERIAL',N'FASTENERS',4,'2026-12-14T09:00:00');
   INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc) VALUES(@J1,N'BEFORE_WIDE','2026-12-14T08:18:00');
  END
  IF @J2 IS NOT NULL
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,ExceptionCode,ExceptionAtUtc,UpdatedAtUtc)
   VALUES(@J2,N'BLOCKED','2026-12-14T13:05:00',@Tech,N'NO_ACCESS','2026-12-14T13:20:00','2026-12-14T13:20:00');
  IF @J3 IS NOT NULL
  BEGIN
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,CompletedAtUtc,UpdatedAtUtc) VALUES(@J3,N'COMPLETED','2026-12-14T10:00:00',@Tech,'2026-12-14T11:30:00','2026-12-14T11:30:00');
   INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc) VALUES(@J3,N'SAFE','2026-12-14T10:05:00'),(@J3,N'SCOPE','2026-12-14T10:10:00'),(@J3,N'DONE','2026-12-14T11:00:00'),(@J3,N'TESTED','2026-12-14T11:10:00'),(@J3,N'CLEAN','2026-12-14T11:25:00');
   INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc) VALUES(@J3,N'LABOUR',NULL,1.25,'2026-12-14T11:30:00'),(@J3,N'MATERIAL',N'FILTER',1,'2026-12-14T11:30:00');
   INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc) VALUES(@J3,N'BEFORE_WIDE','2026-12-14T10:08:00'),(@J3,N'AFTER_WIDE','2026-12-14T11:20:00'),(@J3,N'AFTER_CLOSE','2026-12-14T11:21:00');
  END
  DROP TABLE #F;
  PRINT 'Campus Insights Campus Crew field execution seed (CRW3) done.';
 END
 ELSE PRINT 'Campus Insights Campus Crew field execution seed (CRW3) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 22-crew-field.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
