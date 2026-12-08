/*
Campus Insights - turns and maintenance seed (expansion plan R3) (db/seed/04-turns-maintenance.sql)
Run after db/01-schema.sql and db/seed/01-synthetic-seed.sql. All records are fictional. 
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimEquipment)
 BEGIN
  /* A mid-year turn: units vacated in late November 2026 for move-ins from early December. Riverbend (C-003) is slow (SCN-004). */
  CREATE TABLE #Turn(UnitKey BIGINT NOT NULL PRIMARY KEY,PropertyKey BIGINT NOT NULL,H INT NOT NULL,Slow BIT NOT NULL);
  INSERT INTO #Turn(UnitKey,PropertyKey,H,Slow)
  SELECT u.UnitKey,u.PropertyKey,CONVERT(int,(u.UnitKey*7919)%100),CASE WHEN p.PropertyCode=N'C-003' THEN 1 ELSE 0 END
  FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey WHERE (u.UnitKey*13)%11=0;
  INSERT INTO app.TurnBoardItem(PropertyKey,UnitKey,SeasonCode,MoveOutDate,MoveInDate,StageCode,StageEnteredDate,VendorKey,FailedInspections)
  SELECT t.PropertyKey,t.UnitKey,N'WINTER-2026',d.MoveOut,DATEADD(DAY,t.H%36,CONVERT(date,'20261204')),s.StageCode,
         CASE WHEN DATEADD(DAY,1+t.H%6,d.MoveOut)>'20261201' THEN CONVERT(date,'20261201') ELSE DATEADD(DAY,1+t.H%6,d.MoveOut) END,
         v.VendorKey,CASE WHEN t.Slow=1 AND t.H%5=0 THEN 1 WHEN t.H%17=0 THEN 1 ELSE 0 END
  FROM #Turn t
  CROSS APPLY(SELECT DATEADD(DAY,t.H%17,CONVERT(date,'20261114')) MoveOut)d
  CROSS APPLY(SELECT CASE WHEN t.Slow=1 THEN CASE t.H%4 WHEN 0 THEN N'INSPECT' WHEN 1 THEN N'REPAIR' WHEN 2 THEN N'PAINT' ELSE N'CLEAN' END
                          WHEN t.H<45 THEN N'READY'
                          ELSE CASE t.H%6 WHEN 0 THEN N'INSPECT' WHEN 1 THEN N'REPAIR' WHEN 2 THEN N'PAINT' WHEN 3 THEN N'CLEAN' WHEN 4 THEN N'FURNISH' ELSE N'SIGN_OFF' END END StageCode)s
  LEFT JOIN dw.DimVendor v ON v.VendorCode=CASE s.StageCode WHEN N'REPAIR' THEN N'VEN-001' WHEN N'PAINT' THEN N'VEN-004' WHEN N'CLEAN' THEN N'VEN-004' WHEN N'FURNISH' THEN N'VEN-005' END;
  INSERT INTO app.TurnStageEvent(TurnBoardItemKey,StageCode,EventCode,EventDate)
  SELECT i.TurnBoardItemKey,i.StageCode,N'ENTERED',i.StageEnteredDate FROM app.TurnBoardItem i;
  INSERT INTO app.TurnStageEvent(TurnBoardItemKey,StageCode,EventCode,EventDate)
  SELECT i.TurnBoardItemKey,N'INSPECT',N'FAILED_INSPECTION',i.StageEnteredDate FROM app.TurnBoardItem i WHERE i.FailedInspections>0;

  /* EQUIPMENT: twelve items a building. Condition falls with age; Riverbend's plant is older. */
  INSERT INTO dw.DimEquipment(EquipmentCode,PropertyKey,BuildingKey,SystemCode,InstallYear,ExpectedLifeYears,WarrantyEndDate,ConditionScore,ReplacementCost)
  SELECT b.BuildingCode+N'-'+k.Suffix,b.PropertyKey,b.BuildingKey,k.SystemCode,y.InstallYear,k.Life,DATEFROMPARTS(y.InstallYear+5,6,30),
         CONVERT(tinyint,CASE WHEN a.Used>=0.9 THEN 1 WHEN a.Used>=0.7 THEN 2 WHEN a.Used>=0.5 THEN 3 WHEN a.Used>=0.3 THEN 4 ELSE 5 END),k.Cost
  FROM dw.DimBuilding b JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey
  CROSS JOIN(VALUES(1,N'HVAC-1',N'HVAC',18,42000.0),(2,N'HVAC-2',N'HVAC',18,42000.0),(3,N'HVAC-3',N'HVAC',18,38000.0),(4,N'HVAC-4',N'HVAC',18,38000.0),
                   (5,N'PLMB-1',N'PLUMBING',20,26000.0),(6,N'PLMB-2',N'PLUMBING',20,26000.0),(7,N'ELEV-1',N'ELEVATOR',25,145000.0),(8,N'ELEC-1',N'ELECTRICAL',30,54000.0),
                   (9,N'APPL-1',N'APPLIANCE',10,18000.0),(10,N'APPL-2',N'APPLIANCE',10,18000.0),(11,N'APPL-3',N'APPLIANCE',10,18000.0),(12,N'ROOF-1',N'ROOF',22,210000.0))k(Seq,Suffix,SystemCode,Life,Cost)
  CROSS APPLY(SELECT CONVERT(smallint,CASE WHEN p.PropertyCode=N'C-003' THEN 2006+(b.BuildingKey*3+k.Seq*5)%9 ELSE 2009+(b.BuildingKey*7+k.Seq*5)%16 END) InstallYear)y
  CROSS APPLY(SELECT (2026-y.InstallYear)*1.0/k.Life Used)a;
  ;WITH N AS(SELECT v.n FROM(VALUES(1),(2),(3),(4),(5),(6),(7))v(n))
  INSERT INTO dw.FactEquipmentRepair(EquipmentKey,RepairDate,Cost,ResolutionCode)
  SELECT e.EquipmentKey,DATEADD(DAY,-CONVERT(int,(e.EquipmentKey*31+N.n*97)%690),CONVERT(date,'20261130')),
         CONVERT(decimal(19,4),ROUND(e.ReplacementCost*(0.006+((e.EquipmentKey+N.n)%7)*0.002),2)),
         CASE (e.EquipmentKey+N.n)%4 WHEN 0 THEN N'PART_REPLACED' WHEN 1 THEN N'ADJUSTED' WHEN 2 THEN N'TEMPORARY_FIX' ELSE N'NO_FAULT' END
  FROM dw.DimEquipment e JOIN dw.DimProperty p ON p.PropertyKey=e.PropertyKey
  CROSS JOIN N WHERE N.n<=5-e.ConditionScore+CASE WHEN p.PropertyCode=N'C-003' THEN 2 ELSE 0 END;
  /* Preventive work: one completed visit, and the next one, which is overdue where it was missed. */
  INSERT INTO app.PreventiveTask(EquipmentKey,DueDate,CompletedDate,CompletedByUserKey)
  SELECT e.EquipmentKey,DATEADD(DAY,CONVERT(int,e.EquipmentKey%40),CONVERT(date,'20260601')),DATEADD(DAY,CONVERT(int,e.EquipmentKey%40)+3,CONVERT(date,'20260601')),u.AppUserKey
  FROM dw.DimEquipment e CROSS JOIN app.AppUser u WHERE u.ExternalSubject=N'demo.facilities';
  INSERT INTO app.PreventiveTask(EquipmentKey,DueDate)
  SELECT e.EquipmentKey,CASE WHEN e.EquipmentKey%CASE WHEN p.PropertyCode=N'C-003' THEN 2 ELSE 9 END=0 THEN DATEADD(DAY,CONVERT(int,e.EquipmentKey%50),CONVERT(date,'20261001'))
                            ELSE DATEADD(DAY,CONVERT(int,e.EquipmentKey%90),CONVERT(date,'20261210')) END
  FROM dw.DimEquipment e JOIN dw.DimProperty p ON p.PropertyKey=e.PropertyKey;
  INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue) VALUES
   (N'RULE-TURN-001',N'More than five turns at risk of missing move-in',N'TURNS_AT_RISK_ABOVE',N'UNIT_TURN',NULL,NULL,N'HIGH',5),
   (N'RULE-PM-001',N'More than five preventive visits overdue',N'PREVENTIVE_OVERDUE_ABOVE',N'UNIT_TURN',NULL,NULL,N'MEDIUM',5);
  DROP TABLE #Turn;
  PRINT 'Campus Insights turns and maintenance seed done.';
 END
 ELSE PRINT 'Campus Insights turns and maintenance seed done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 04-turns-maintenance.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
