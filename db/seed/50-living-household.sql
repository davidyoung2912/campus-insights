/*
Campus Insights - Campus Living household seed (LVP3) (db/seed/50-living-household.sql)
Run after db/01-schema.sql and seeds 34, 35 and 48. All people and words are fictional.
Adds, for Maya's home: three coordination tasks and one note; one repair request and one study-room booking of Maya's, both shared with the household (Ines named on the booking);
Maya's choice to share their arrival slot; and a move-in guide for the property if it has none. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.HouseholdMember WHERE AppUserKey IS NOT NULL) RAISERROR(N'Load the Campus Living personas seed first (seed 48).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.HouseholdTask)
 BEGIN
  DECLARE @Home BIGINT, @Property BIGINT, @Maya BIGINT, @Ines BIGINT, @Profile BIGINT, @Request BIGINT, @Booking BIGINT;
  SELECT @Home=ResidentHouseholdKey,@Property=PropertyKey FROM app.ResidentHousehold WHERE HouseholdLabel=N'Maya''s home';
  SELECT @Maya=HouseholdMemberKey,@Profile=ResidentProfileKey FROM app.HouseholdMember WHERE ResidentHouseholdKey=@Home AND FirstName=N'Maya';
  SELECT @Ines=HouseholdMemberKey FROM app.HouseholdMember WHERE ResidentHouseholdKey=@Home AND FirstName=N'Ines';

  INSERT INTO app.HouseholdTask(ResidentHouseholdKey,CreatorMemberKey,AssigneeMemberKey,TitleText,IsPrivate,OffsetDays)
  VALUES(@Home,@Maya,@Ines,N'Bring a kettle for the kitchen',0,5),(@Home,@Maya,@Maya,N'Buy bin bags and washing-up liquid',0,7),(@Home,@Ines,NULL,N'Agree who has which kitchen cupboard',0,10);
  INSERT INTO app.HouseholdTaskNote(HouseholdTaskKey,HouseholdMemberKey,NoteText)
  SELECT HouseholdTaskKey,@Maya,N'I already have a toaster, so only the kettle is missing.' FROM app.HouseholdTask WHERE ResidentHouseholdKey=@Home AND TitleText=N'Bring a kettle for the kitchen';

  INSERT INTO app.ResidentRequest(ResidentProfileKey,CategoryCode,DescriptionText,PermissionToEnter,HasPets,StatusCode,OffsetDays)
  VALUES(@Profile,N'PLUMBING',N'The kitchen tap keeps dripping after it is turned off.',1,0,N'SCHEDULED',-2);
  SET @Request=SCOPE_IDENTITY();
  INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute)
  SELECT TOP(1) @Profile,AmenityKey,6,OpenMinute FROM app.Amenity WHERE PropertyKey=@Property ORDER BY AmenityKey;
  IF @@ROWCOUNT<>1 RAISERROR(N'The household property has no amenity (seed 34).',16,1);
  SET @Booking=SCOPE_IDENTITY();

  INSERT INTO app.HouseholdShare(ResidentHouseholdKey,ByMemberKey,KindCode,ResidentRequestKey,AmenityBookingKey,ParticipantMemberKey)
  VALUES(@Home,@Maya,N'REQUEST',@Request,NULL,NULL),(@Home,@Maya,N'BOOKING',NULL,@Booking,@Ines),(@Home,@Maya,N'ARRIVAL',NULL,NULL,NULL);

  IF NOT EXISTS(SELECT 1 FROM app.LeasingMoveInGuide WHERE PropertyKey=@Property)
   INSERT INTO app.LeasingMoveInGuide(PropertyKey,ArrivalText,ParkingText,LoadingText,ServicesText,ReviewedOn)
   VALUES(@Property,N'Check in at the front desk with your arrival pass.',N'Short-stay parking is beside the main entrance on move-in days.',N'Trolleys are lent at the front desk; use the service lift.',N'Electricity and internet are included; report a fault from the resident app or at the desk.','2026-12-01');
  PRINT 'Campus Insights Campus Living household seed (LVP3) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living household seed (LVP3) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 50-living-household.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
