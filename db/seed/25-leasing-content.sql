/*
Campus Insights - Campus Leasing public content seed (LSG1) (db/seed/25-leasing-content.sql)
Run after db/01-schema.sql and the main seed (it needs the sixteen properties). Adds a public listing (headline, summary, a walking or riding note) and a list of amenity codes for each property.
Every property, university and word is synthetic. No rent, no availability and no revenue assumption is held here: those are LSG2 and are never shown without their "as of". No lead is seeded, so a
fresh database starts with none. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main seed first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing)
 BEGIN
  INSERT INTO app.LeasingListing(PropertyKey,Headline,Summary,WalkNote,IsPublished)
  SELECT p.PropertyKey,c.Headline,c.Summary,c.WalkNote,1 FROM(VALUES
   (N'E-001',N'Mixed-use living in the middle of Eastbridge',N'Harborstone Flats sits above street-level shops and cafes a short walk from the Eastbridge University gates. Furnished apartments, a rooftop lounge and quiet floors for study.',N'Short walk to the Eastbridge University gates'),
   (N'E-002',N'Garden apartments with room to breathe',N'Maple Row is a low-rise garden community with bed-by-bed leases, a pool and shuttle service to Eastbridge University.',N'Shuttle to the Eastbridge University campus'),
   (N'E-003',N'Next door to River City Institute',N'Cedar Commons is steps from lecture halls, with study rooms, a game room and flexible lease options.',N'Across the road from River City Institute'),
   (N'E-004',N'A new high-rise in the heart of River City',N'Foundry Lofts is a newly opened high-rise with views, a fitness centre and study lounges. Now leasing its first residents.',N'Close to River City transit and the Institute'),
   (N'C-001',N'On campus at North Valley University',N'Juniper Hall is a university-partnered community on campus, a few minutes from classes, dining and the library.',N'On the North Valley University campus'),
   (N'C-002',N'Mid-rise comfort by Northgate',N'Northgate Residences mixes garden and mid-rise buildings with shops on the ground floor and shuttle service to campus.',N'Shuttle to North Valley University'),
   (N'C-003',N'A village of its own near Cedar Ridge',N'Riverbend Student Village is a large multi-building community with a pool, game room and plenty of green space.',N'Short ride to Redwood College'),
   (N'C-004',N'Growing by the lake at Lakeview',N'Summit Commons is a mid-rise community still adding buildings, with study rooms and a fitness centre.',N'Near Lakeview Polytechnic'),
   (N'S-001',N'Urban living near Metro State',N'Parkline at Central is an urban mid-rise a short walk from Metro State University, with a rooftop lounge and bike storage.',N'Walk to Metro State University'),
   (N'S-002',N'Garden community on bed-by-bed leases',N'Pioneer Court offers garden apartments with a pool, parking and a shuttle to Metro State University.',N'Shuttle to Metro State University'),
   (N'S-003',N'Shops, cafes and the water at Bayport',N'Lakeside Exchange is a mixed-use community by the water, with a fitness centre, study lounge and furnished options.',N'Near Coastal Polytechnic'),
   (N'S-004',N'A renovated mid-rise at Bayport',N'Copperfield House is being renovated floor by floor, with refreshed apartments and shared study rooms.',N'Near Coastal Polytechnic'),
   (N'W-001',N'Garden apartments at Grand Mesa',N'Oak Terrace is a single community of garden apartments with parking, a pool and a short ride to Grand Mesa University.',N'Short ride to Western Plains University'),
   (N'W-002',N'Union Yard in Westbridge',N'Union Yard is a large mixed-use community with a game room, a fitness centre and a rooftop lounge.',N'Close to Grand Mesa University'),
   (N'W-003',N'Newly built at Southbank',N'Southbank Landing is newly built and now leasing, with study rooms, a fitness centre and furnished options.',N'Coordinated with Grand Mesa University'),
   (N'W-004',N'Mid-rise comfort at Westfield',N'Westfield Commons mixes garden and mid-rise buildings with a pool, parking and a quiet floor for study.',N'Short ride to Western Plains University')
  )c(Code,Headline,Summary,WalkNote) JOIN dw.DimProperty p ON p.PropertyCode=c.Code;
  INSERT INTO app.LeasingAmenity(PropertyKey,AmenityCode)
  SELECT p.PropertyKey,c.AmenityCode FROM(VALUES
   (N'E-001',N'FURNISHED'),
   (N'E-001',N'ROOFTOP_LOUNGE'),
   (N'E-001',N'QUIET_FLOORS'),
   (N'E-001',N'FITNESS'),
   (N'E-001',N'LAUNDRY'),
   (N'E-001',N'PACKAGE_LOCKERS'),
   (N'E-001',N'BIKE_STORAGE'),
   (N'E-002',N'POOL'),
   (N'E-002',N'SHUTTLE'),
   (N'E-002',N'LAUNDRY'),
   (N'E-002',N'PARKING'),
   (N'E-002',N'PET_FRIENDLY'),
   (N'E-002',N'FITNESS'),
   (N'E-003',N'STUDY_ROOMS'),
   (N'E-003',N'GAME_ROOM'),
   (N'E-003',N'LAUNDRY'),
   (N'E-003',N'BIKE_STORAGE'),
   (N'E-003',N'PACKAGE_LOCKERS'),
   (N'E-003',N'QUIET_FLOORS'),
   (N'E-004',N'FITNESS'),
   (N'E-004',N'STUDY_ROOMS'),
   (N'E-004',N'ROOFTOP_LOUNGE'),
   (N'E-004',N'FURNISHED'),
   (N'E-004',N'PACKAGE_LOCKERS'),
   (N'E-004',N'LAUNDRY'),
   (N'C-001',N'STUDY_ROOMS'),
   (N'C-001',N'LAUNDRY'),
   (N'C-001',N'QUIET_FLOORS'),
   (N'C-001',N'BIKE_STORAGE'),
   (N'C-001',N'PACKAGE_LOCKERS'),
   (N'C-002',N'SHUTTLE'),
   (N'C-002',N'FITNESS'),
   (N'C-002',N'POOL'),
   (N'C-002',N'LAUNDRY'),
   (N'C-002',N'PARKING'),
   (N'C-002',N'PET_FRIENDLY'),
   (N'C-003',N'POOL'),
   (N'C-003',N'GAME_ROOM'),
   (N'C-003',N'PARKING'),
   (N'C-003',N'PET_FRIENDLY'),
   (N'C-003',N'LAUNDRY'),
   (N'C-003',N'BIKE_STORAGE'),
   (N'C-003',N'SHUTTLE'),
   (N'C-004',N'STUDY_ROOMS'),
   (N'C-004',N'FITNESS'),
   (N'C-004',N'LAUNDRY'),
   (N'C-004',N'PACKAGE_LOCKERS'),
   (N'C-004',N'BIKE_STORAGE'),
   (N'S-001',N'ROOFTOP_LOUNGE'),
   (N'S-001',N'BIKE_STORAGE'),
   (N'S-001',N'FITNESS'),
   (N'S-001',N'STUDY_ROOMS'),
   (N'S-001',N'LAUNDRY'),
   (N'S-001',N'PACKAGE_LOCKERS'),
   (N'S-002',N'POOL'),
   (N'S-002',N'SHUTTLE'),
   (N'S-002',N'PARKING'),
   (N'S-002',N'LAUNDRY'),
   (N'S-002',N'PET_FRIENDLY'),
   (N'S-003',N'FITNESS'),
   (N'S-003',N'STUDY_ROOMS'),
   (N'S-003',N'FURNISHED'),
   (N'S-003',N'LAUNDRY'),
   (N'S-003',N'PACKAGE_LOCKERS'),
   (N'S-003',N'BIKE_STORAGE'),
   (N'S-004',N'STUDY_ROOMS'),
   (N'S-004',N'LAUNDRY'),
   (N'S-004',N'PACKAGE_LOCKERS'),
   (N'S-004',N'QUIET_FLOORS'),
   (N'W-001',N'POOL'),
   (N'W-001',N'PARKING'),
   (N'W-001',N'LAUNDRY'),
   (N'W-001',N'PET_FRIENDLY'),
   (N'W-001',N'BIKE_STORAGE'),
   (N'W-002',N'GAME_ROOM'),
   (N'W-002',N'FITNESS'),
   (N'W-002',N'ROOFTOP_LOUNGE'),
   (N'W-002',N'LAUNDRY'),
   (N'W-002',N'PACKAGE_LOCKERS'),
   (N'W-002',N'STUDY_ROOMS'),
   (N'W-003',N'FURNISHED'),
   (N'W-003',N'FITNESS'),
   (N'W-003',N'STUDY_ROOMS'),
   (N'W-003',N'PACKAGE_LOCKERS'),
   (N'W-003',N'BIKE_STORAGE'),
   (N'W-003',N'LAUNDRY'),
   (N'W-004',N'POOL'),
   (N'W-004',N'PARKING'),
   (N'W-004',N'QUIET_FLOORS'),
   (N'W-004',N'LAUNDRY'),
   (N'W-004',N'PET_FRIENDLY'),
   (N'W-004',N'SHUTTLE')
  )c(Code,AmenityCode) JOIN dw.DimProperty p ON p.PropertyCode=c.Code;
  PRINT 'Campus Insights Campus Leasing public content seed (LSG1) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing public content seed (LSG1) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 25-leasing-content.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
