/*
Campus Insights - Campus Leasing staffed tour windows seed (LSG4) (db/seed/26-leasing-tours.sql)
Run after db/01-schema.sql, the main seed and seed 25 (it needs the sixteen properties and their listings). Adds weekly staffed tour windows: every listed property except S-004 (which is being renovated and so
offers none, to show the staffed fallback) has tours at 10:00 and 14:00 on weekdays and 11:00 on Saturday, and the two newest properties (E-004, W-003) add 16:00 on weekdays with two places. Times are property-local wall times.
No booking is seeded, so a fresh database starts with none; the times a prospect can book are worked out from these windows and the clock's date. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingTourWindow)
 BEGIN
  INSERT INTO app.LeasingTourWindow(PropertyKey,WeekdayNumber,StartTime,Capacity)
  SELECT l.PropertyKey,d.Weekday,t.StartTime,t.Capacity
  FROM app.LeasingListing l
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey AND p.PropertyCode<>N'S-004'
  CROSS JOIN(VALUES(1),(2),(3),(4),(5)) d(Weekday)
  CROSS JOIN(VALUES(CAST('10:00' AS TIME(0)),1),(CAST('14:00' AS TIME(0)),1)) t(StartTime,Capacity);
  INSERT INTO app.LeasingTourWindow(PropertyKey,WeekdayNumber,StartTime,Capacity)
  SELECT l.PropertyKey,6,CAST('11:00' AS TIME(0)),2
  FROM app.LeasingListing l JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey AND p.PropertyCode<>N'S-004';
  INSERT INTO app.LeasingTourWindow(PropertyKey,WeekdayNumber,StartTime,Capacity)
  SELECT p.PropertyKey,d.Weekday,CAST('16:00' AS TIME(0)),2
  FROM dw.DimProperty p CROSS JOIN(VALUES(1),(2),(3),(4),(5)) d(Weekday) WHERE p.PropertyCode IN(N'E-004',N'W-003');
  PRINT 'Campus Insights Campus Leasing tour windows seed (LSG4) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing tour windows seed (LSG4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 26-leasing-tours.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
