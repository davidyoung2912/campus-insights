/*
Campus Insights - Campus Crew completion review seed (CRW4) (db/seed/23-crew-review.sql)
Run after db/01-schema.sql and seed 22 (it needs the demonstration company's field jobs). Adds three more finished jobs for the demonstration technician at different points of the property's review:
one handed over four days ago and still waiting (so it shows as late), one handed over and accepted by the demonstration facilities leader, and one sent back for rework because the pictures did not show
the work (the visit is back on site). The job finished in seed 22 stays waiting. Work orders are read, never changed. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.CrewJobVisit) RAISERROR(N'Load the Campus Crew field execution seed first (seed 22).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.CrewJobReview)
 BEGIN
  DECLARE @Bw BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
  DECLARE @Tech BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@Bw AND RoleCode=N'TECHNICIAN' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
  DECLARE @Rev BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.facilities');
  IF @Rev IS NULL RAISERROR(N'The demonstration facilities leader is missing.',16,1);

  /* Three more open work orders at the first three properties by key that are not yet offered to anyone. */
  CREATE TABLE #R(g INT NOT NULL, WorkOrderKey BIGINT NOT NULL);
  ;WITH P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) AS n FROM dw.DimProperty)
  INSERT INTO #R(g,WorkOrderKey)
  SELECT TOP(3) ROW_NUMBER() OVER(ORDER BY p.n,w.WorkOrderKey),w.WorkOrderKey
  FROM dw.FactWorkOrder w JOIN P p ON p.PropertyKey=w.PropertyKey
  WHERE p.PropertyKey IN(SELECT PropertyKey FROM app.VendorCoverage WHERE OrganizationKey=@Bw AND (ApprovedUntil IS NULL OR ApprovedUntil>='2026-12-14')) AND w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND w.WorkOrderKey NOT IN(SELECT WorkOrderKey FROM app.CrewJob)
  ORDER BY p.n,w.WorkOrderKey;

  IF (SELECT COUNT(*) FROM #R)<3
  BEGIN
   DECLARE @Free INT=(SELECT COUNT(*) FROM dw.FactWorkOrder w WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND w.WorkOrderKey NOT IN(SELECT WorkOrderKey FROM app.CrewJob));
   DECLARE @Cov INT=(SELECT COUNT(*) FROM app.VendorCoverage WHERE OrganizationKey=@Bw);
   RAISERROR(N'Fewer than three unused open work orders at the properties the demonstration company covers (unused open work orders anywhere: %d; coverage rows: %d).',16,1,@Free,@Cov);
  END
  INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,AssignedWorkerKey,StatusCode,WindowDate,WindowCode,OfferedUntil,DecidedByWorkerKey,DecidedAtUtc)
  SELECT @Bw,WorkOrderKey,@Tech,N'ACCEPTED','2026-12-10',N'ANYTIME','2026-12-18',@Tech,'2026-12-08T15:00:00' FROM #R;

  DECLARE @J1 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #R f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=1);
  DECLARE @J2 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #R f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=2);
  DECLARE @J3 BIGINT=(SELECT j.CrewJobKey FROM app.CrewJob j JOIN #R f ON f.WorkOrderKey=j.WorkOrderKey WHERE f.g=3);

  /* Handed over and still waiting (four days). */
  IF @J1 IS NOT NULL
  BEGIN
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,CompletedAtUtc,UpdatedAtUtc) VALUES(@J1,N'COMPLETED','2026-12-10T09:00:00',@Tech,'2026-12-10T11:00:00','2026-12-10T11:00:00');
   INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc) VALUES(@J1,N'SAFE','2026-12-10T09:05:00'),(@J1,N'SCOPE','2026-12-10T09:10:00'),(@J1,N'DONE','2026-12-10T10:30:00'),(@J1,N'TESTED','2026-12-10T10:40:00'),(@J1,N'CLEAN','2026-12-10T10:55:00');
   INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc) VALUES(@J1,N'LABOUR',NULL,2,'2026-12-10T11:00:00'),(@J1,N'MATERIAL',N'SEALANT',2,'2026-12-10T11:00:00');
   INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc) VALUES(@J1,N'BEFORE_CLOSE','2026-12-10T09:12:00'),(@J1,N'AFTER_WIDE','2026-12-10T10:50:00');
  END

  /* Handed over and accepted. */
  IF @J2 IS NOT NULL
  BEGIN
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,CompletedAtUtc,UpdatedAtUtc) VALUES(@J2,N'COMPLETED','2026-12-12T13:00:00',@Tech,'2026-12-12T14:30:00','2026-12-12T14:30:00');
   INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc) VALUES(@J2,N'SAFE','2026-12-12T13:05:00'),(@J2,N'SCOPE','2026-12-12T13:10:00'),(@J2,N'DONE','2026-12-12T14:00:00'),(@J2,N'TESTED','2026-12-12T14:10:00'),(@J2,N'CLEAN','2026-12-12T14:25:00');
   INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc) VALUES(@J2,N'LABOUR',NULL,1.5,'2026-12-12T14:30:00');
   INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc) VALUES(@J2,N'BEFORE_WIDE','2026-12-12T13:08:00'),(@J2,N'AFTER_WIDE','2026-12-12T14:20:00');
   INSERT INTO app.CrewJobReview(CrewJobKey,DecisionCode,ReasonCode,ReviewedByUserKey,ReviewedAtUtc) VALUES(@J2,N'ACCEPTED',NULL,@Rev,'2026-12-13T09:30:00');
  END

  /* Sent back for rework: the visit is back on site. */
  IF @J3 IS NOT NULL
  BEGIN
   INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,UpdatedAtUtc) VALUES(@J3,N'ARRIVED','2026-12-11T10:00:00',@Tech,'2026-12-13T10:15:00');
   INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc) VALUES(@J3,N'SAFE','2026-12-11T10:05:00'),(@J3,N'SCOPE','2026-12-11T10:10:00'),(@J3,N'DONE','2026-12-11T11:00:00'),(@J3,N'TESTED','2026-12-11T11:10:00'),(@J3,N'CLEAN','2026-12-11T11:25:00');
   INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc) VALUES(@J3,N'LABOUR',NULL,1,'2026-12-11T11:30:00');
   INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc) VALUES(@J3,N'BEFORE_WIDE','2026-12-11T10:08:00'),(@J3,N'AFTER_WIDE','2026-12-11T11:20:00');
   INSERT INTO app.CrewJobReview(CrewJobKey,DecisionCode,ReasonCode,ReviewedByUserKey,ReviewedAtUtc) VALUES(@J3,N'REWORK',N'EVIDENCE',@Rev,'2026-12-13T10:15:00');
  END
  DROP TABLE #R;
  PRINT 'Campus Insights Campus Crew completion review seed (CRW4) done.';
 END
 ELSE PRINT 'Campus Insights Campus Crew completion review seed (CRW4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 23-crew-review.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
