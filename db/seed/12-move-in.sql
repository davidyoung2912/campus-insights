/*
Campus Insights - Campus Living pre-arrival and move-in seed (Campus Living CL8) (db/seed/12-move-in.sql)
Run after db/01-schema.sql and seeds 09 to 11 (it needs the six demonstration residents of seed 09). All people, codes and figures are fictional.
Adds: the readiness checklist for the six residents (Maya, in pre-arrival, is part way: two of seven required items done; everyone else has finished it, with insurance and guarantor
verified by staff); move-in slots for Harborstone (E-001) from 9 to 15 days from today, four a day, so Maya can book hers (her move-in day is in 12 days); and the photo inspection answers
(Jordan has answered five of eight areas and found two defects, so he can finish and submit; the four residents who moved in earlier have submitted a clean inspection).
Slot days are offsets from today, like the residents' own dates, so the demonstration never runs out of future slots. Reference codes are fictional business codes, never documents.
One atomic transaction. It skips itself when already loaded.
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
 IF (SELECT COUNT(*) FROM app.ResidentProfile)<>6 RAISERROR(N'Load the six demonstration residents first (seed 09).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ResidentChecklist) AND NOT EXISTS(SELECT 1 FROM app.MoveInSlot)
 BEGIN
  /* Maya: two of the seven required items are done and the lease hand-off for the payment is open. */
  INSERT INTO app.ResidentChecklist(ResidentProfileKey,ItemCode,StatusCode,ReferenceCode)
  SELECT rp.ResidentProfileKey,v.ItemCode,v.StatusCode,v.ReferenceCode
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  CROSS JOIN(VALUES(N'confirm-details',N'SUBMITTED',CAST(NULL AS NVARCHAR(24))),(N'lease-signature',N'SUBMITTED',N'SIM-K7M2QX'),(N'payment-setup',N'STARTED',CAST(NULL AS NVARCHAR(24))))v(ItemCode,StatusCode,ReferenceCode)
  WHERE u.ExternalSubject=N'demo.living.prearrival';

  /* Everyone else has finished: tasks done, documents back from the portal, insurance and guarantor verified by staff. */
  INSERT INTO app.ResidentChecklist(ResidentProfileKey,ItemCode,StatusCode,ReferenceCode)
  SELECT rp.ResidentProfileKey,v.ItemCode,v.StatusCode,v.ReferenceCode
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  CROSS JOIN(VALUES(N'confirm-details',N'SUBMITTED',CAST(NULL AS NVARCHAR(24))),(N'emergency-contact',N'SUBMITTED',CAST(NULL AS NVARCHAR(24))),(N'read-handbook',N'SUBMITTED',CAST(NULL AS NVARCHAR(24))),
                   (N'lease-signature',N'SUBMITTED',N'SIM-8F4K2P'),(N'payment-setup',N'SUBMITTED',N'SIM-3D9RWN'),
                   (N'renters-insurance',N'VERIFIED',N'POL-48213'),(N'guarantor',N'VERIFIED',N'GR-77310'))v(ItemCode,StatusCode,ReferenceCode)
  WHERE u.ExternalSubject<>N'demo.living.prearrival';

  /* Move-in slots at Harborstone: nine to fifteen days from today, four a day. */
  INSERT INTO app.MoveInSlot(PropertyKey,OffsetDays,StartMinute,Capacity)
  SELECT p.PropertyKey,d.OffsetDays,t.StartMinute,t.Capacity
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p
  CROSS JOIN(VALUES(9),(10),(11),(12),(13),(14),(15))d(OffsetDays)
  CROSS JOIN(VALUES(540,4),(660,4),(780,3),(900,3))t(StartMinute,Capacity);

  /* Jordan (move-in day 2): five areas answered, two with defects, not yet submitted. */
  INSERT INTO app.ResidentInspection(ResidentProfileKey,AreaCode,ConditionCode,NoteText,PhotoCode)
  SELECT rp.ResidentProfileKey,v.AreaCode,v.ConditionCode,v.NoteText,v.PhotoCode
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  CROSS JOIN(VALUES(N'entry-door',N'OK',CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(30))),(N'walls-floor',N'OK',CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(30))),
                   (N'windows',N'OK',CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(30))),
                   (N'bedroom',N'DEFECT',N'The closet door is scuffed along the bottom edge.',N'SAMPLE-SCUFF'),
                   (N'bathroom',N'DEFECT',N'The shelf above the sink is loose.',N'SAMPLE-BROKEN'))v(AreaCode,ConditionCode,NoteText,PhotoCode)
  WHERE u.ExternalSubject=N'demo.living.movein';

  /* The four residents who moved in earlier submitted a clean inspection (their INSPECTION_SUBMITTED milestone is in seed 09). */
  INSERT INTO app.ResidentInspection(ResidentProfileKey,AreaCode,ConditionCode)
  SELECT rp.ResidentProfileKey,v.AreaCode,N'OK'
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  CROSS JOIN(VALUES(N'entry-door'),(N'walls-floor'),(N'windows'),(N'bedroom'),(N'bathroom'),(N'kitchen'),(N'appliances'),(N'lights-power'))v(AreaCode)
  WHERE u.ExternalSubject IN(N'demo.living.daily',N'demo.living.community',N'demo.living.renewal',N'demo.living.moveout');

  PRINT 'Campus Insights Campus Living move-in seed (CL8) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living move-in seed (CL8) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 12-move-in.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
