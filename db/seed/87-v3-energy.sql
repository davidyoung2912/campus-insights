/*
Campus Insights - energy performance (industry expansion V3f, E14) (db/seed/87-v3-energy.sql)
Run after db/01-schema.sql and the earlier seeds. Four years of energy and floor area, fictional local limits, waste by stream and reduction projects. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactEnergyYear)
 BEGIN
  /* The western and central properties have a limit from 2028; C-002 and W-001 are over it. 2025 filings were due in May 2026, and two were not made. */
  INSERT INTO dw.FactEnergyYear(PropertyKey,CalendarYear,FloorAreaSqFt,EnergyKbtu,LimitIntensity,LimitFromYear,FilingDueDate,FiledDate)
  SELECT p.PropertyKey,y.Yr,a.Area,
         CONVERT(decimal(19,4),ROUND(a.Area*(46+(p.PropertyKey*3)%9-y.Step*0.8+CASE WHEN p.PropertyCode IN(N'C-002',N'W-001') THEN 11 ELSE 0 END),0)),
         CASE WHEN p.PropertyCode LIKE N'[CW]-%' THEN 53 END,CASE WHEN p.PropertyCode LIKE N'[CW]-%' THEN 2028 END,
         CASE WHEN p.PropertyCode LIKE N'[CW]-%' THEN DATEFROMPARTS(y.Yr+1,5,1) END,
         CASE WHEN p.PropertyCode LIKE N'[CW]-%' AND NOT(y.Yr=2025 AND p.PropertyCode IN(N'W-001',N'C-004')) THEN DATEFROMPARTS(y.Yr+1,4,10) END
  FROM dw.DimProperty p CROSS APPLY(SELECT CONVERT(decimal(19,4),p.TotalBedCapacity*330)Area)a
  CROSS JOIN(VALUES(2022,0),(2023,1),(2024,2),(2025,3))y(Yr,Step);

  INSERT INTO dw.FactWaste(PropertyKey,CalendarYear,StreamCode,Tonnes)
  SELECT p.PropertyKey,y.Yr,s.Code,CONVERT(decimal(19,4),ROUND(p.TotalBedCapacity*s.PerBed*(1+(p.PropertyKey%4)*0.05),1))
  FROM dw.DimProperty p CROSS JOIN(VALUES(2024),(2025))y(Yr) CROSS JOIN(VALUES(N'LANDFILL',0.31),(N'RECYCLING',0.12),(N'COMPOST',0.04),(N'DONATION',0.02))s(Code,PerBed);

  INSERT INTO dw.FactEnergyProject(ProjectCode,PropertyKey,Title,SavingShare,Cost,ProposedDate)
  SELECT v.Code,p.PropertyKey,v.Title,v.Saving,v.Cost,v.Proposed FROM dw.DimProperty p JOIN(VALUES
    (N'EN-001',N'C-002',N'Boiler controls',0.09,85000,CONVERT(date,'20260915')),
    (N'EN-002',N'C-002',N'Corridor lighting',0.04,28000,CONVERT(date,'20260915')),
    (N'EN-003',N'W-001',N'Heat pump water heaters',0.14,340000,CONVERT(date,'20261020')),
    (N'EN-004',N'W-001',N'Roof insulation at next replacement',0.07,190000,CONVERT(date,'20261020')),
    (N'EN-005',N'W-003',N'Smart thermostats',0.06,62000,CONVERT(date,'20261105')),
    (N'EN-006',N'E-002',N'Window film',0.02,19000,CONVERT(date,'20261105')))v(Code,Property,Title,Saving,Cost,Proposed) ON v.Property=p.PropertyCode;
 END
 COMMIT TRANSACTION;
 PRINT N'energy performance (industry expansion V3f, E14) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
