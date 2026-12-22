/*
Campus Insights - add-on revenue (industry expansion V2i, E6) (db/seed/73-v2-addons.sql)
Run after db/01-schema.sql and the earlier seeds. What can be let besides beds, who holds it and who is waiting. All records are fictional.
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseAgreement) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactAddOnInventory)
 BEGIN
  INSERT INTO dw.FactAddOnInventory(PropertyKey,KindCode,Capacity,MonthlyPrice)
  SELECT p.PropertyKey,v.Kind,CONVERT(int,p.TotalBedCapacity*v.Share),v.Price+CONVERT(int,p.PropertyKey%4)*v.Step
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'PARKING',0.45,55,10),(N'PET',0.08,25,5),(N'FURNITURE',0.15,45,5),(N'STORAGE',0.10,15,5))v(Kind,Share,Price,Step);

  /* This fall's leases. E-001 has people waiting for parking while permits stand unused, and some permits it never bills. */
  INSERT INTO dw.FactAddOnUse(PropertyKey,LeaseKey,KindCode,StartDate,IsBilled,IsWaiting)
  SELECT l.PropertyKey,l.LeaseKey,v.Kind,s.DateValue,
         CONVERT(bit,CASE WHEN p.PropertyCode=N'E-001' AND v.Kind=N'PARKING' AND l.LeaseKey%7=0 THEN 0 WHEN (l.LeaseKey*v.Mult)%100=1 THEN 0 ELSE 1 END),
         CONVERT(bit,CASE WHEN p.PropertyCode=N'E-001' AND v.Kind=N'PARKING' AND (l.LeaseKey*v.Mult)%100 BETWEEN 30 AND 33 THEN 1 ELSE 0 END)
  FROM dw.FactLeaseAgreement l
  JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2026-27-FALL'
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey JOIN dw.DimDate s ON s.DateKey=l.LeaseStartDateKey
  CROSS JOIN(VALUES(N'PARKING',113,34),(N'PET',127,6),(N'FURNITURE',131,11),(N'STORAGE',137,7))v(Kind,Mult,Take)
  WHERE l.LeaseStatusCode<>N'CANCELLED' AND (l.LeaseKey*v.Mult)%100<v.Take;
 END
 COMMIT TRANSACTION;
 PRINT N'add-on revenue (industry expansion V2i, E6) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
