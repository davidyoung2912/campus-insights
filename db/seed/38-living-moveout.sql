/*
Campus Insights - Campus Living move-out seed (Campus Living CL12) (db/seed/38-living-moveout.sql)
Run after db/01-schema.sql and seeds 09, 10 and 12. All people, codes and figures are fictional.
Records a 600.00 deposit for each of the six demonstration residents (so anyone walked into the move-out phase has one). Sam has an inspection booked (no key return yet), six of ten
self-audit items done, one final bill done, and two deductions tied to the charge acknowledgements of seed 10 (kitchen clean 85.00, open; carpet 60.00, disputed), with what Sam
recorded at move-in for the kitchen and floors. One atomic transaction. It skips each part that is already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ResidentDeposit)
 BEGIN
  INSERT INTO app.ResidentDeposit(ResidentProfileKey,HeldAmount) SELECT ResidentProfileKey,600.00 FROM app.ResidentProfile;

  DECLARE @sam BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.moveout');

  INSERT INTO app.ResidentMoveOutBooking(ResidentProfileKey,KindCode,DaysBeforeEnd,StartMinute) VALUES(@sam,N'INSPECTION',2,660);

  INSERT INTO app.ResidentMoveOutCheck(ResidentProfileKey,ItemCode)
  SELECT @sam,v.Code FROM(VALUES(N'audit-walls'),(N'audit-windows'),(N'audit-lights'),(N'audit-appliances'),(N'audit-furniture'),(N'audit-trash'),(N'bill-subscriptions'))v(Code);

  /* Seed 12 records every area as fine. Sam's dispute rests on a stain noted at move-in, so that one area says so. */
  UPDATE app.ResidentInspection SET ConditionCode=N'DEFECT',NoteText=N'Old stain on the carpet by the window.',PhotoCode=N'SAMPLE-STAIN'
  WHERE ResidentProfileKey=@sam AND AreaCode=N'walls-floor';

  INSERT INTO app.ResidentDepositLine(ResidentProfileKey,ResidentTouchpointKey,AreaCode,LabelText,Amount,ExplanationText,EvidenceCode)
  SELECT @sam,t.ResidentTouchpointKey,v.Area,v.Label,v.Amount,v.Explanation,v.Evidence
  FROM(VALUES(N'Cleaning charge: kitchen',N'kitchen',N'Kitchen clean',85.00,N'The standard charge for a kitchen that needs a full clean.',N'EV-KITCHEN-01'),
             (N'Carpet cleaning charge',N'walls-floor',N'Carpet cleaning',60.00,N'The standard charge for cleaning a stained carpet.',N'EV-CARPET-01'))v(Title,Area,Label,Amount,Explanation,Evidence)
  JOIN app.ResidentTouchpoint t ON t.ResidentProfileKey=@sam AND t.TemplateCode=N'ACK_MOVE_OUT_CHARGE' AND t.TitleText=v.Title;
 END
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
