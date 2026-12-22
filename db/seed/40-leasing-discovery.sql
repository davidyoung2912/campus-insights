/*
Campus Insights - Campus Leasing discovery seed (LSG9) (db/seed/40-leasing-discovery.sql)
Run after db/01-schema.sql, the main seed and seeds 25 and 26. Adds, for every listed property: published fees, deposit, utilities, parking, transit, pet, accessibility, policy and contact facts with a
last-reviewed date; the room type and lease lengths of each floor plan; nearby places with estimated times; and a host name for each tour window. Every figure, place and name is fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing) RAISERROR(N'Load seed 25 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingPropertyFact)
 BEGIN
  DECLARE @Reviewed DATE='2026-11-20';
  UPDATE app.LeasingListing SET ReviewedOn=@Reviewed;

  /* What differs by property: whether pets are allowed, whether there is a lift, adapted units or parking, and the fee level. Codes not listed here follow the defaults below. */
  CREATE TABLE #LeasingP(PropertyKey BIGINT PRIMARY KEY, Pets TINYINT, Lift TINYINT, Adapted TINYINT, Parking TINYINT, StepFree TINYINT, AppFee DECIMAL(10,2), Deposit DECIMAL(10,2), WaterIn BIT);
  INSERT INTO #LeasingP(PropertyKey,Pets,Lift,Adapted,Parking,StepFree,AppFee,Deposit,WaterIn)
  SELECT p.PropertyKey,
    CASE WHEN EXISTS(SELECT 1 FROM app.LeasingAmenity a WHERE a.PropertyKey=p.PropertyKey AND a.AmenityCode=N'PET_FRIENDLY') THEN 1 ELSE 0 END,
    CASE WHEN p.PropertyCode IN(N'E-001',N'E-004',N'C-001',N'C-002',N'C-004',N'S-001',N'S-003',N'S-004') THEN 1 ELSE 0 END,
    CASE WHEN p.PropertyCode IN(N'E-001',N'E-004',N'C-001',N'S-001',N'S-003',N'W-003') THEN 1 ELSE 0 END,
    CASE WHEN EXISTS(SELECT 1 FROM app.LeasingAmenity a WHERE a.PropertyKey=p.PropertyKey AND a.AmenityCode=N'PARKING') THEN 1 ELSE 0 END,
    CASE WHEN p.PropertyCode=N'S-004' THEN 0 ELSE 1 END,
    CASE WHEN p.PropertyCode IN(N'E-004',N'S-001',N'W-003') THEN 50 ELSE 35 END,
    CASE WHEN p.PropertyCode IN(N'E-004',N'W-003') THEN 300 ELSE 200 END,
    CASE WHEN p.PropertyCode LIKE N'[EC]-%' THEN 1 ELSE 0 END
  FROM dw.DimProperty p JOIN app.LeasingListing l ON l.PropertyKey=p.PropertyKey;

  INSERT INTO app.LeasingPropertyFact(PropertyKey,TopicCode,FactCode,LabelText,DetailText,Amount,PeriodCode,ReviewedOn)
  SELECT p.PropertyKey,f.Topic,f.Code,f.Label,f.Detail,f.Amount,f.Period,@Reviewed
  FROM #LeasingP p CROSS APPLY(VALUES
    (N'FEE',N'APPLICATION_FEE',N'Application fee',N'Paid once with an application. Not charged for asking or touring.',p.AppFee,N'ONCE',1),
    (N'FEE',N'AMENITY_FEE',N'Amenity fee',N'Charged once a lease is signed, for shared spaces.',CAST(75 AS DECIMAL(10,2)),N'ONCE',1),
    (N'DEPOSIT',N'SECURITY_DEPOSIT',N'Security deposit',N'Held for the lease and returned less any agreed deductions.',p.Deposit,N'ONCE',1),
    (N'UTILITY',N'INTERNET',N'Internet',N'Included in the rent.',NULL,NULL,1),
    (N'UTILITY',N'WATER',N'Water and sewer',CASE WHEN p.WaterIn=1 THEN N'Included in the rent.' ELSE N'Billed separately by use.' END,NULL,NULL,1),
    (N'UTILITY',N'ELECTRICITY',N'Electricity',N'Billed separately by use and shared across the unit.',NULL,NULL,1),
    (N'PARKING',N'PARKING_PERMIT',N'Parking permit',N'A permit for one car, while spaces last.',CAST(45 AS DECIMAL(10,2)),N'MONTHLY',p.Parking),
    (N'PARKING',N'NO_PARKING',N'Parking',N'No resident parking on site.',NULL,NULL,1-p.Parking),
    (N'TRANSIT',N'TRANSIT',N'Getting to campus',N'See the walking or riding note and the nearby places below. Times are estimates.',NULL,NULL,1),
    (N'PETS',N'PETS_ALLOWED',N'Pets',N'Pets are allowed with approval, a limit of one per resident and a monthly pet charge.',CAST(25 AS DECIMAL(10,2)),N'MONTHLY',p.Pets),
    (N'PETS',N'NO_PETS',N'Pets',N'Pets are not allowed. Assistance animals are handled separately: ask a person.',NULL,NULL,1-p.Pets),
    (N'ACCESSIBILITY',N'STEP_FREE_ENTRY',N'Step-free entry',N'The main entrance can be used without steps.',NULL,NULL,p.StepFree),
    (N'ACCESSIBILITY',N'STEPS_AT_ENTRY',N'Entrance steps',N'The main entrance has steps while work is under way. Ask a person about another way in.',NULL,NULL,1-p.StepFree),
    (N'ACCESSIBILITY',N'LIFT',N'Lift',N'A lift serves the residential floors.',NULL,NULL,p.Lift),
    (N'ACCESSIBILITY',N'ADAPTED_UNITS',N'Adapted apartments',N'A few apartments are adapted. Availability varies, so ask a person.',NULL,NULL,p.Adapted),
    (N'POLICY',N'QUIET_HOURS',N'Quiet hours',N'10 pm to 8 am on weeknights, midnight to 9 am at weekends.',NULL,NULL,1),
    (N'POLICY',N'GUESTS',N'Overnight guests',N'Up to three nights in a row for each guest.',NULL,NULL,1),
    (N'POLICY',N'SMOKING',N'Smoking',N'No smoking or vaping inside any building.',NULL,NULL,1),
    (N'CONTACT',N'LEASING_TEAM',N'Leasing team',N'Ask a question or ask for a person from the Ask tab. No reply time is promised.',NULL,NULL,1)
  ) f(Topic,Code,Label,Detail,Amount,Period,Applies)
  WHERE f.Applies=1;
  DROP TABLE #LeasingP;

  /* A bedroom each is a private room; a plan with more beds than bedrooms shares. Every plan offers 12 months, studios and private rooms also 10, shared rooms also a 5-month spring lease. */
  INSERT INTO app.LeasingPlanOffer(FloorPlanKey,RoomTypeCode,Lease5,Lease10,Lease12)
  SELECT fp.FloorPlanKey,x.Room,CASE WHEN x.Room=N'SHARED' THEN 1 ELSE 0 END,CASE WHEN x.Room=N'PRIVATE' THEN 1 ELSE 0 END,1
  FROM dw.DimFloorPlan fp
  JOIN app.LeasingListing l ON l.PropertyKey=fp.PropertyKey
  CROSS APPLY(SELECT CASE WHEN fp.BedCapacity>CASE WHEN fp.BedroomCount=0 THEN 1 ELSE fp.BedroomCount END THEN N'SHARED' ELSE N'PRIVATE' END AS Room) x;

  INSERT INTO app.LeasingNearbyPlace(PropertyKey,KindCode,PlaceName,WalkMinutes,TransitMinutes,SourceText,ReviewedOn)
  SELECT p.PropertyKey,n.Kind,n.Name,n.Walk,n.Transit,N'Estimate by the property team (fictional)',@Reviewed
  FROM dw.DimProperty p
  JOIN app.LeasingListing l ON l.PropertyKey=p.PropertyKey
  JOIN dw.DimCampus ca ON ca.CampusKey=p.PrimaryCampusKey
  CROSS APPLY(VALUES
    (N'CAMPUS',ca.CampusName,CAST(4+p.PropertyKey%9 AS SMALLINT),CAST(NULL AS SMALLINT)),
    (N'TRANSIT',N'Nearest bus stop',CAST(2+p.PropertyKey%4 AS SMALLINT),NULL),
    (N'GROCERY',N'Corner Market Grocery',CAST(6+p.PropertyKey%11 AS SMALLINT),CAST(4+p.PropertyKey%5 AS SMALLINT)),
    (N'HEALTH',N'Campus Health Clinic',CAST(NULL AS SMALLINT),CAST(9+p.PropertyKey%8 AS SMALLINT)),
    (N'FOOD',N'The Lantern Cafe',CAST(3+p.PropertyKey%6 AS SMALLINT),NULL),
    (N'STUDY',N'Public library branch',CAST(8+p.PropertyKey%10 AS SMALLINT),CAST(5+p.PropertyKey%4 AS SMALLINT))
  ) n(Kind,Name,Walk,Transit);

  UPDATE w SET HostName=CASE WHEN w.StartTime<'12:00' THEN N'Jordan (leasing team)' ELSE N'Sam (leasing team)' END FROM app.LeasingTourWindow w WHERE w.HostName IS NULL;
  PRINT 'Campus Insights Campus Leasing discovery seed (LSG9) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing discovery seed (LSG9) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 40-leasing-discovery.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
