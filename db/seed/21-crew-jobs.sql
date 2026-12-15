/*
Campus Insights - Campus Crew work queue seed (CRW2) (db/seed/21-crew-jobs.sql)
Run after db/01-schema.sql and seed 20 (it needs the vendor companies and their roster). Offers work orders already in the data to the demonstration company (Brightwork Field Services) and
to Harbor Turn Crew as jobs: some offered, some accepted, one offer already past its date, one assigned to a suspended worker, one at the property whose approval ended, one declined, and a short
clarification between the vendor and the property team. Work orders are read, never changed. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.VendorWorker) RAISERROR(N'Load the Campus Crew vendor seed first (seed 20).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.CrewJob)
 BEGIN
  DECLARE @Bw BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
  DECLARE @Hb BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Harbor Turn Crew');
  DECLARE @Tech BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode=N'TECHNICIAN' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
  DECLARE @Jordan BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND GivenName=N'Jordan');

  /* Open work orders at the first four properties by key (the ones Brightwork covers; the fourth approval ended on 30 Nov 2026), up to three each at the first three and one at the fourth. */
  CREATE TABLE #C(g INT NOT NULL, n INT NOT NULL, WorkOrderKey BIGINT NOT NULL);
  ;WITH P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) AS n FROM dw.DimProperty),
  W AS(SELECT w.WorkOrderKey,p.n,ROW_NUMBER() OVER(PARTITION BY w.PropertyKey ORDER BY w.WorkOrderKey) AS pr
       FROM dw.FactWorkOrder w JOIN P p ON p.PropertyKey=w.PropertyKey WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND p.n<=4),
  S AS(SELECT WorkOrderKey,n FROM W WHERE (n<=3 AND pr<=3) OR (n=4 AND pr=1))
  INSERT INTO #C(g,n,WorkOrderKey) SELECT ROW_NUMBER() OVER(ORDER BY n,WorkOrderKey),n,WorkOrderKey FROM S;

  INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,AssignedWorkerKey,StatusCode,WindowDate,WindowCode,OfferedUntil,DeclineReasonCode,DecidedByWorkerKey,DecidedAtUtc)
  SELECT @Bw,WorkOrderKey,
   CASE WHEN n=4 THEN NULL WHEN g=2 OR g=3 THEN @Tech WHEN g=6 THEN @Jordan ELSE NULL END,
   CASE WHEN n=4 THEN N'OFFERED' WHEN g IN(3,4) THEN N'ACCEPTED' WHEN g=7 THEN N'DECLINED' ELSE N'OFFERED' END,
   CASE g WHEN 1 THEN '2026-12-16' WHEN 2 THEN '2026-12-16' WHEN 3 THEN '2026-12-15' WHEN 4 THEN '2026-12-17' WHEN 5 THEN '2026-12-12' WHEN 6 THEN '2026-12-17' ELSE '2026-12-18' END,
   CASE WHEN g IN(1,5,7) THEN N'MORNING' WHEN g IN(2,6) THEN N'AFTERNOON' ELSE N'ANYTIME' END,
   CASE g WHEN 5 THEN '2026-12-10' ELSE '2026-12-18' END,
   CASE WHEN n<>4 AND g=7 THEN N'NO_CAPACITY' ELSE NULL END,
   CASE WHEN n<>4 AND g IN(3,4,7) THEN COALESCE(CASE WHEN g=3 THEN @Tech END,(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode=N'DISPATCHER' AND RelationshipKey IS NOT NULL)) END,
   CASE WHEN n<>4 AND g IN(3,4,7) THEN '2026-12-13T16:00:00' END
  FROM #C;

  /* Two jobs for the suspended company, so the directory has work that is not offered to anyone who can act. */
  INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,StatusCode,WindowDate,WindowCode,OfferedUntil)
  SELECT TOP(2) @Hb,w.WorkOrderKey,N'OFFERED','2026-12-17',N'ANYTIME','2026-12-20'
  FROM dw.FactWorkOrder w WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND w.WorkOrderKey NOT IN(SELECT WorkOrderKey FROM #C) ORDER BY w.WorkOrderKey DESC;

  /* A clarification on the second job: the technician asks, the property team answers. */
  DECLARE @J2 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #C c ON c.WorkOrderKey=j.WorkOrderKey WHERE j.OrganizationKey=@Bw AND c.g=2);
  IF @J2 IS NOT NULL INSERT INTO app.CrewJobMessage(CrewJobKey,SideCode,SenderGivenName,QuestionCode,Note,CreatedAtUtc)
  VALUES(@J2,N'VENDOR',N'Casey',N'ACCESS',N'Will the unit be empty when we arrive?','2026-12-13T17:10:00'),
        (@J2,N'PROPERTY',N'Property team',N'REPLY',N'Yes, the unit is vacant. Collect the key from the office before 4 pm.','2026-12-14T09:05:00');
  DROP TABLE #C;
  PRINT 'Campus Insights Campus Crew work queue seed (CRW2) done.';
 END
 ELSE PRINT 'Campus Insights Campus Crew work queue seed (CRW2) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 21-crew-jobs.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
