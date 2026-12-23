/*
Campus Insights - DataScope community activity (db/seed/129-datascope-community.sql), DataScope DS10.
Run after db/01-schema.sql and seeds 01 to 128. Events and amenity bookings by property for 2025 and 2026, counts only. Choices come from a hash of the property and
month. Fictional data; every share is an untuned starting value. Stories: study rooms fill in the evening; study events at E-003 draw few of their sign-ups; game room
bookings at E-002 often go unused. One atomic transaction; rows already there are left alone.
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
  WITH Months AS(SELECT CONVERT(date,'2025-01-01') M UNION ALL SELECT DATEADD(MONTH,1,M) FROM Months WHERE M<'2026-12-01')
  INSERT INTO dw.FactCommunityActivity(ActivityCode,PropertyKey,KindCode,EventDate,Capacity,Going,Attended)
  SELECT x.Code,p.PropertyKey,k.KindCode,DATEADD(DAY,h.H%27,m.M),k.Capacity,g.Going,
         g.Going*(CASE WHEN p.PropertyCode=N'E-003' AND k.KindCode=N'STUDY' THEN 30+h.H/100%15 ELSE 65+h.H/100%25 END)/100
  FROM Months m CROSS JOIN dw.DimProperty p
  CROSS JOIN(VALUES(N'SOCIAL',60,3),(N'STUDY',30,2),(N'WELLNESS',25,2),(N'CULTURE',40,1),(N'FOOD',50,2))k(KindCode,Capacity,PerMonth)
  CROSS JOIN(VALUES(1),(2),(3))n(N)
  CROSS APPLY(SELECT CONCAT(N'CA-',p.PropertyCode,N'-',CONVERT(char(6),m.M,112),N'-',LEFT(k.KindCode,3),n.N) Code)x
  CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',x.Code),1,3)) H)h
  CROSS APPLY(SELECT k.Capacity*(45+h.H/7%45+CASE WHEN k.KindCode=N'FOOD' THEN 10 ELSE 0 END)/100 Going)g
  WHERE p.IsActive=1 AND n.N<=k.PerMonth AND NOT EXISTS(SELECT 1 FROM dw.FactCommunityActivity e WHERE e.ActivityCode=x.Code);

  WITH Months AS(SELECT CONVERT(date,'2025-01-01') M UNION ALL SELECT DATEADD(MONTH,1,M) FROM Months WHERE M<'2026-12-01')
  INSERT INTO dw.FactAmenityUse(PropertyKey,MonthStartDate,AmenityCode,TimeBandCode,SlotsOpen,SlotsBooked,SlotsUsed)
  SELECT p.PropertyKey,m.M,a.AmenityCode,b.TimeBandCode,o.OpenSlots,k.Booked,
         k.Booked*(CASE WHEN p.PropertyCode=N'E-002' AND a.AmenityCode=N'game-room' THEN 55+h.H/100%10 ELSE 84+h.H/100%12 END)/100
  FROM Months m CROSS JOIN dw.DimProperty p
  CROSS JOIN(VALUES(N'study-room',1),(N'game-room',1),(N'gym',6),(N'laundry-lounge',4))a(AmenityCode,Places)
  CROSS JOIN(VALUES(N'MORNING'),(N'AFTERNOON'),(N'EVENING'))b(TimeBandCode)
  CROSS APPLY(SELECT DAY(EOMONTH(m.M))*4*a.Places OpenSlots)o
  CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(p.PropertyCode,CONVERT(char(6),m.M,112),a.AmenityCode,b.TimeBandCode)),1,3)) H)h
  CROSS APPLY(SELECT o.OpenSlots*(h.H%12+CASE WHEN a.AmenityCode=N'study-room' AND b.TimeBandCode=N'EVENING' THEN 82
                                           WHEN b.TimeBandCode=N'EVENING' THEN 55 WHEN b.TimeBandCode=N'AFTERNOON' THEN 35 ELSE 18 END)/100 Booked)k
  WHERE p.IsActive=1 AND NOT EXISTS(SELECT 1 FROM dw.FactAmenityUse e WHERE e.PropertyKey=p.PropertyKey AND e.MonthStartDate=m.M AND e.AmenityCode=a.AmenityCode AND e.TimeBandCode=b.TimeBandCode);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
GO
SET NOEXEC OFF;
GO
