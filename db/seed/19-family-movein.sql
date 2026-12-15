/*
Campus Insights - Campus Family move-in seed (FAM4) (db/seed/19-family-movein.sql)
Run after db/01-schema.sql and seeds 09 and 15. Adds, for the pre-arrival resident's property, five notices written by the property team (arrival, parking, loading, a service notice and an
emergency notice) and, for the guarantor, a four-item move-in checklist with one item already done. Notification choices start empty (every category on). One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Relationship WHERE ProductCode=N'family') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.FamilyPropertyNotice)
 BEGIN
  DECLARE @Profile BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.prearrival');
  DECLARE @Property BIGINT=(SELECT ra.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey=rp.ResidentAccountKey WHERE rp.ResidentProfileKey=@Profile);
  DECLARE @Guarantor BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.family.guarantor');
  IF @Profile IS NULL OR @Property IS NULL OR @Guarantor IS NULL RAISERROR(N'The pre-arrival resident (seed 09) or the demonstration guarantor (seed 15) was not found.',16,1);
  INSERT INTO app.FamilyPropertyNotice(PropertyKey,KindCode,Title,Body,PostedUtc,EndsUtc)
  VALUES(@Property,N'ARRIVAL',N'Move-in day arrival',N'Check in at the leasing office in the main lobby between 9:00 and 17:00. Bring photo identification. The office will hand over keys once the move-in checklist is complete.','2026-12-01T09:00:00',NULL),
        (@Property,N'PARKING',N'Parking on move-in weekend',N'Visitor parking is in Lot B behind the main building. A parking permit is needed for any vehicle left overnight; day-of loading may use the short-stay bays for up to 30 minutes.','2026-12-01T09:00:00',NULL),
        (@Property,N'LOADING',N'Loading and unloading',N'Use the north entrance loading bay. Carts are available from the lobby. Please keep corridors and fire doors clear while moving boxes.','2026-12-01T09:00:00',NULL),
        (@Property,N'SERVICE',N'Water shut-off on Saturday',N'Water will be off in the east wing from 09:00 to 13:00 on Saturday for a scheduled valve replacement. The property team will post when it is back on.','2026-12-10T09:00:00','2026-12-20T00:00:00'),
        (@Property,N'EMERGENCY',N'Winter storm: use the north entrance',N'Because of ice, use the north entrance only until further notice. The main entrance steps are closed. Follow the property team''s instructions on site.','2026-12-12T08:00:00','2027-01-15T00:00:00');
  INSERT INTO app.FamilyChecklistItem(ResidentProfileKey,ItemCode,RelationshipCode,StatusCode,DoneAtUtc,DoneByUserKey)
  VALUES(@Profile,N'READ_ARRIVAL',N'GUARANTOR',N'OPEN',NULL,NULL),
        (@Profile,N'PLAN_PARKING',N'GUARANTOR',N'OPEN',NULL,NULL),
        (@Profile,N'SAVE_CONTACT',N'GUARANTOR',N'DONE','2026-12-09T18:30:00',@Guarantor),
        (@Profile,N'READ_NOTICES',N'GUARANTOR',N'OPEN',NULL,NULL);
  PRINT 'Campus Insights Campus Family move-in seed (FAM4) done.';
 END
 ELSE PRINT 'Campus Insights Campus Family move-in seed (FAM4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 19-family-movein.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
