/*
Campus Insights - Campus Living daily routine seed (Campus Living CL9) (db/seed/34-living-daily.sql)
Run after db/01-schema.sql and seeds 09 and 12 (it needs the six demonstration residents and their property). All people, codes and figures are fictional.
Adds: three repair requests for Priya (one done and not yet rated, one in progress, one done and rated 5) and one rated 2 for Mateo so the private follow-up path shows; parcels (two waiting for
Priya, one of them past the seven-day hold, one collected, one waiting for Mateo); guest passes for Priya (one active, one expired); four amenities at the residents' property and a few
bookings, one slot already full. Dates are offsets from today, like the residents' own dates, so the demonstration never goes stale. Pickup and pass codes are fictional business codes.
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
 IF NOT EXISTS(SELECT 1 FROM app.ResidentRequest) AND NOT EXISTS(SELECT 1 FROM app.Amenity)
 BEGIN
  INSERT INTO app.ResidentRequest(ResidentProfileKey,CategoryCode,DescriptionText,PermissionToEnter,HasPets,PhotoCode,StatusCode,OffsetDays,Rating,FollowUpWanted)
  SELECT rp.ResidentProfileKey,v.CategoryCode,v.DescriptionText,v.PermissionToEnter,v.HasPets,v.PhotoCode,v.StatusCode,v.OffsetDays,v.Rating,v.FollowUp
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  JOIN(VALUES
   (N'demo.living.daily',N'HEATING_COOLING',N'The bedroom heater clicks but does not warm the room.',CAST(1 AS BIT),CAST(0 AS BIT),CAST(NULL AS NVARCHAR(30)),N'DONE',-12,CAST(NULL AS TINYINT),CAST(0 AS BIT)),
   (N'demo.living.daily',N'APPLIANCE',N'The dishwasher stops partway through the cycle and shows a flashing light.',CAST(1 AS BIT),CAST(0 AS BIT),N'SAMPLE-BROKEN',N'IN_PROGRESS',-2,CAST(NULL AS TINYINT),CAST(0 AS BIT)),
   (N'demo.living.daily',N'PLUMBING',N'The bathroom sink drains slowly and gurgles.',CAST(1 AS BIT),CAST(0 AS BIT),CAST(NULL AS NVARCHAR(30)),N'DONE',-17,CAST(5 AS TINYINT),CAST(0 AS BIT)),
   (N'demo.living.community',N'LOCK_KEY',N'The front door lock sticks when the key is turned.',CAST(0 AS BIT),CAST(1 AS BIT),CAST(NULL AS NVARCHAR(30)),N'DONE',-30,CAST(2 AS TINYINT),CAST(1 AS BIT))
  )v(Subject,CategoryCode,DescriptionText,PermissionToEnter,HasPets,PhotoCode,StatusCode,OffsetDays,Rating,FollowUp) ON v.Subject=u.ExternalSubject;

  INSERT INTO app.ResidentPackage(ResidentProfileKey,CarrierLabel,OffsetDays,PickedUpOffsetDays,PickupCode,ShelfCode)
  SELECT rp.ResidentProfileKey,v.CarrierLabel,v.OffsetDays,v.PickedUpOffsetDays,v.PickupCode,v.ShelfCode
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  JOIN(VALUES
   (N'demo.living.daily',N'Parcel service',-1,CAST(NULL AS INT),N'PK-7QX4MD',N'B-12'),
   (N'demo.living.daily',N'Large box',-8,CAST(NULL AS INT),N'PK-3WN9TC',N'C-03'),
   (N'demo.living.daily',N'Envelope',-15,-14,N'PK-5HB2LA',N'A-07'),
   (N'demo.living.community',N'Parcel service',-2,CAST(NULL AS INT),N'PK-8KD6RV',N'B-04')
  )v(Subject,CarrierLabel,OffsetDays,PickedUpOffsetDays,PickupCode,ShelfCode) ON v.Subject=u.ExternalSubject;

  INSERT INTO app.GuestPass(ResidentProfileKey,GuestName,OffsetDays,Nights,PassCode)
  SELECT rp.ResidentProfileKey,v.GuestName,v.OffsetDays,v.Nights,v.PassCode
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  JOIN(VALUES(N'demo.living.daily',N'Dana',3,2,N'GP-4TK8WZ'),(N'demo.living.daily',N'Leo',-10,1,N'GP-9PC3XE'))v(Subject,GuestName,OffsetDays,Nights,PassCode) ON v.Subject=u.ExternalSubject;

  INSERT INTO app.Amenity(PropertyKey,AmenityCode,Label,Capacity,SlotMinutes,OpenMinute,CloseMinute)
  SELECT p.PropertyKey,v.AmenityCode,v.Label,v.Capacity,v.SlotMinutes,v.OpenMinute,v.CloseMinute
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p
  CROSS JOIN(VALUES(N'study-room',N'Study room',1,60,480,1320),(N'game-room',N'Game room',1,60,600,1260),(N'gym',N'Fitness room',6,60,360,1380),(N'laundry-lounge',N'Laundry lounge',4,60,480,1200))v(AmenityCode,Label,Capacity,SlotMinutes,OpenMinute,CloseMinute);

  INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute,CheckedIn)
  SELECT rp.ResidentProfileKey,am.AmenityKey,v.OffsetDays,v.StartMinute,v.CheckedIn
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  JOIN(VALUES
   (N'demo.living.daily',N'study-room',1,600,CAST(0 AS BIT)),
   (N'demo.living.daily',N'gym',-3,1080,CAST(1 AS BIT)),
   (N'demo.living.community',N'study-room',1,780,CAST(0 AS BIT)),
   (N'demo.living.community',N'game-room',2,1140,CAST(0 AS BIT)),
   (N'demo.living.renewal',N'gym',1,1080,CAST(0 AS BIT))
  )v(Subject,AmenityCode,OffsetDays,StartMinute,CheckedIn) ON v.Subject=u.ExternalSubject
  JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey
  JOIN app.Amenity am ON am.PropertyKey=a.PropertyKey AND am.AmenityCode=v.AmenityCode;

  PRINT 'Campus Insights Campus Living daily routine seed (CL9) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living daily routine seed (CL9) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 34-living-daily.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
