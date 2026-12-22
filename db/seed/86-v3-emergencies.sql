/*
Campus Insights - emergencies and continuity (industry expansion V3e, E13) (db/seed/86-v3-emergencies.sql)
Run after db/01-schema.sql and the earlier seeds. Hazard levels, two years of events with beds out of use day by day, and plan and drill dates. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimBuilding) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactContinuityPlan)
 BEGIN
  INSERT INTO dw.FactHazardExposure(PropertyKey,HazardCode,LevelNumber)
  SELECT p.PropertyKey,h.Code,CONVERT(tinyint,CASE
     WHEN h.Code=N'STORM' AND p.PropertyCode LIKE N'S-%' THEN 3 WHEN h.Code=N'FLOOD' AND p.PropertyCode IN(N'S-003',N'E-002') THEN 3
     WHEN h.Code=N'WINTER' AND p.PropertyCode LIKE N'C-%' THEN 2 WHEN h.Code=N'FIRE' AND p.PropertyCode LIKE N'W-%' THEN 2
     WHEN h.Code=N'HEAT' AND p.PropertyCode LIKE N'[SW]-%' THEN 2 ELSE (p.PropertyKey+LEN(h.Code))%2 END)
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'STORM'),(N'FLOOD'),(N'FIRE'),(N'HEAT'),(N'WINTER'),(N'POWER'))h(Code);

  /* S-004 has not held a drill since spring and S-003's plan has lapsed, a week after its storm. */
  INSERT INTO dw.FactContinuityPlan(PropertyKey,PlanReviewedDate,LastDrillDate,InsuredValue,Deductible)
  SELECT p.PropertyKey,CASE WHEN p.PropertyCode=N'S-003' THEN CONVERT(date,'20251105') ELSE DATEADD(DAY,CONVERT(int,(p.PropertyKey*31)%200),CONVERT(date,'20260301')) END,
         CASE WHEN p.PropertyCode=N'S-004' THEN CONVERT(date,'20260410') ELSE DATEADD(DAY,CONVERT(int,(p.PropertyKey*17)%90),CONVERT(date,'20260815')) END,
         CONVERT(decimal(19,4),p.TotalBedCapacity*105000),CONVERT(decimal(19,4),CASE WHEN p.PropertyCode LIKE N'S-%' THEN 100000 ELSE 50000 END)
  FROM dw.DimProperty p;

  INSERT INTO dw.FactEmergencyEvent(EventCode,PropertyKey,HazardCode,StartDate,EndDate,DamageEstimate,AffectedBuildings)
  SELECT v.Code,p.PropertyKey,v.Hazard,v.Starts,v.Ends,v.Damage,
         COALESCE((SELECT TOP 1 b.BuildingCode FROM dw.DimBuilding b WHERE b.PropertyKey=p.PropertyKey ORDER BY b.BuildingCode),N'')
  FROM dw.DimProperty p JOIN(VALUES
    (N'EV-001',N'S-003',N'STORM',CONVERT(date,'20261208'),CONVERT(date,NULL),CONVERT(decimal(19,4),385000)),
    (N'EV-002',N'C-002',N'WINTER',CONVERT(date,'20260119'),CONVERT(date,'20260124'),CONVERT(decimal(19,4),42000)),
    (N'EV-003',N'W-001',N'FIRE',CONVERT(date,'20260703'),CONVERT(date,'20260721'),CONVERT(decimal(19,4),96000)),
    (N'EV-004',N'E-002',N'FLOOD',CONVERT(date,'20260412'),CONVERT(date,'20260420'),CONVERT(decimal(19,4),61000)),
    (N'EV-005',N'S-001',N'POWER',CONVERT(date,'20260915'),CONVERT(date,'20260916'),CONVERT(decimal(19,4),4500)))v(Code,Property,Hazard,Starts,Ends,Damage) ON v.Property=p.PropertyCode;

  /* Beds out fall away as rooms are dried and handed back; the open storm event still has some out. */
  ;WITH N AS(SELECT TOP(21) CONVERT(int,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1) n FROM sys.all_objects)
  INSERT INTO dw.FactEventDay(EmergencyEventKey,PropertyKey,DayDate,BedsOut)
  SELECT e.EmergencyEventKey,e.PropertyKey,DATEADD(DAY,N.n,e.StartDate),
         CASE e.EventCode WHEN N'EV-001' THEN 64-N.n*2 WHEN N'EV-002' THEN 24-N.n*4 WHEN N'EV-003' THEN 38-N.n*2 WHEN N'EV-004' THEN 30-N.n*3 ELSE 0 END
  FROM dw.FactEmergencyEvent e CROSS JOIN N AS N
  WHERE e.EventCode<>N'EV-005' AND (e.EndDate IS NULL OR DATEADD(DAY,N.n,e.StartDate)<=e.EndDate)
    AND CASE e.EventCode WHEN N'EV-001' THEN 64-N.n*2 WHEN N'EV-002' THEN 24-N.n*4 WHEN N'EV-003' THEN 38-N.n*2 ELSE 30-N.n*3 END>0;
 END
 COMMIT TRANSACTION;
 PRINT N'emergencies and continuity (industry expansion V3e, E13) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
