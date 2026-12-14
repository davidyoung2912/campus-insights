/*
Campus Insights - Mycroft simulator fixture check (Phase M4, db/fixtures/mycroft-simulator-check.sql). docs/kpi-fixtures.md section 48.
Run it inside the CampusInsights database AFTER db/mycroft-simulator.sql, on a DEMONSTRATION database. It calls the four simulator procedures inside one transaction that it ROLLS BACK, so no data stays changed, then
checks the two refusals the procedures raise outside a transaction (each of those writes nothing). Every Result should say PASS. If a Result says SKIPPED no property had a usable application: that is not a failure of the procedures.
The capture triggers fire for the changes made inside the transaction and are rolled back with it.
*/
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Id INT IDENTITY, [Check] NVARCHAR(90), Result NVARCHAR(8), Detail NVARCHAR(300));
DECLARE @Now DATETIME2(3) = SYSUTCDATETIME(), @Today DATE = CAST(SYSUTCDATETIME() AS DATE);
DECLARE @Property NVARCHAR(30) = (SELECT TOP (1) p.PropertyCode FROM dw.DimProperty p WHERE p.IsActive = 1 AND EXISTS(
  SELECT 1 FROM dw.FactApplication a WHERE a.PropertyKey = p.PropertyKey AND a.ApplicationStatusCode NOT IN (N'WITHDRAWN', N'DECLINED', N'DENIED', N'CANCELLED', N'EXECUTED')
    AND a.CurrentStageCode IN (N'APPLICATION_STARTED', N'APPLICATION_SUBMITTED', N'APPROVED', N'LEASE_OFFERED')) ORDER BY p.PropertyCode);
DECLARE @AnyProperty NVARCHAR(30) = (SELECT TOP (1) PropertyCode FROM dw.DimProperty WHERE IsActive = 1 ORDER BY PropertyCode);
DECLARE @User BIGINT = (SELECT TOP (1) AppUserKey FROM app.AppUser ORDER BY AppUserKey);
DECLARE @Run BIGINT, @Run2 BIGINT, @Got INT;
DECLARE @Changed TABLE(EntityCode NVARCHAR(80));
DECLARE @Codes TABLE(EntityCode NVARCHAR(80));

BEGIN TRANSACTION;
 INSERT mycroft.SimRun(ScenarioCode, StatusCode, StartedByUserKey) VALUES(N'STALL_APPLICATIONS', N'RUNNING', @User);
 SET @Run = SCOPE_IDENTITY();
 IF @Property IS NULL INSERT @R([Check], Result, Detail) VALUES(N'Scenario 1: stall applications', N'SKIPPED', N'No property has an open application in a watched stage.');
 ELSE
 BEGIN
  INSERT @Changed EXEC mycroft.usp_Sim_StallApplications @SimRunKey = @Run, @PropertyCode = @Property, @Count = 2, @NowUtc = @Now, @AgeHours = 120;
  SELECT @Got = COUNT(*) FROM @Changed;
  INSERT @R([Check], Result, Detail) VALUES(N'1a. one or two applications were changed', CASE WHEN @Got BETWEEN 1 AND 2 THEN N'PASS' ELSE N'FAIL' END, CONCAT(@Got, N' changed at ', @Property));
  INSERT @R([Check], Result, Detail)
  SELECT N'1b. each is in the submitted stage with an entry about 120 hours old', CASE WHEN COUNT(*) = @Got AND @Got > 0 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' of ', @Got)
  FROM dw.FactApplication a JOIN mycroft.SimRunItem i ON i.EntityKey = a.ApplicationKey AND i.EntityType = N'APPLICATION' AND i.SimRunKey = @Run
  WHERE a.CurrentStageCode = N'APPLICATION_SUBMITTED'
    AND (SELECT MAX(e.EventAtUtc) FROM dw.FactApplicationStageEvent e JOIN dw.DimLeaseStage s ON s.LeaseStageKey = e.LeaseStageKey WHERE e.ApplicationKey = a.ApplicationKey AND s.StageCode = N'APPLICATION_SUBMITTED') BETWEEN DATEADD(HOUR, -121, @Now) AND DATEADD(HOUR, -119, @Now);
  INSERT @R([Check], Result, Detail) SELECT N'1c. the run recorded what it touched, none recovered yet', CASE WHEN COUNT(*) = @Got AND SUM(CASE WHEN RecoveredAtUtc IS NULL THEN 0 ELSE 1 END) = 0 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' items') FROM mycroft.SimRunItem WHERE SimRunKey = @Run;
  EXEC mycroft.usp_Sim_RecoverApplications @SimRunKey = @Run, @NowUtc = @Now;
  INSERT @R([Check], Result, Detail)
  SELECT N'1d. after Recover each is in the approved stage, entered now', CASE WHEN COUNT(*) = @Got THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' of ', @Got)
  FROM dw.FactApplication a JOIN mycroft.SimRunItem i ON i.EntityKey = a.ApplicationKey AND i.EntityType = N'APPLICATION' AND i.SimRunKey = @Run AND i.RecoveredAtUtc IS NOT NULL
  WHERE a.CurrentStageCode = N'APPROVED';
 END

 INSERT mycroft.SimRun(ScenarioCode, StatusCode, StartedByUserKey) VALUES(N'CRITICAL_WORK_ORDER', N'RUNNING', @User);
 SET @Run2 = SCOPE_IDENTITY();
 INSERT @Codes EXEC mycroft.usp_Sim_CriticalWorkOrder @SimRunKey = @Run2, @PropertyCode = @AnyProperty, @OpenedDate = DATEADD(DAY, -4, @Today), @NowUtc = @Now;
 INSERT @R([Check], Result, Detail)
 SELECT N'2a. one critical work order, open, dated four days back', CASE WHEN COUNT(*) = 1 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' found')
 FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey JOIN @Codes c ON c.EntityCode = w.WorkOrderCode
 WHERE w.PriorityCode = N'CRITICAL' AND w.StatusCode = N'OPEN' AND d.DateValue = DATEADD(DAY, -4, @Today);
 EXEC mycroft.usp_Sim_RecoverWorkOrder @SimRunKey = @Run2, @CompletedDate = @Today, @NowUtc = @Now;
 INSERT @R([Check], Result, Detail)
 SELECT N'2b. after Recover it is completed', CASE WHEN COUNT(*) = 1 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' found')
 FROM dw.FactWorkOrder w JOIN @Codes c ON c.EntityCode = w.WorkOrderCode WHERE w.StatusCode = N'COMPLETED' AND w.CompletedDateKey IS NOT NULL;
ROLLBACK TRANSACTION;

INSERT @R([Check], Result, Detail) SELECT N'3a. nothing the scenarios made is left (rolled back)', CASE WHEN NOT EXISTS(SELECT 1 FROM dw.FactWorkOrder WHERE WorkOrderCode LIKE N'SIM-WO-%') AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem WHERE SimRunKey IN (@Run, @Run2)) THEN N'PASS' ELSE N'FAIL' END, N'';

/* The two refusals, outside a transaction. Neither writes anything. */
BEGIN TRY
 EXEC mycroft.usp_Sim_StallApplications @SimRunKey = 0, @PropertyCode = N'NOT-A-PROPERTY', @Count = 1, @NowUtc = @Now, @AgeHours = 120;
 INSERT @R([Check], Result, Detail) VALUES(N'3b. an unknown property is refused', N'FAIL', N'No error was raised.');
END TRY
BEGIN CATCH
 INSERT @R([Check], Result, Detail) VALUES(N'3b. an unknown property is refused', CASE WHEN ERROR_NUMBER() = 51002 THEN N'PASS' ELSE N'FAIL' END, CONCAT(ERROR_NUMBER(), N' ', ERROR_MESSAGE()));
END CATCH
BEGIN TRY
 EXEC mycroft.usp_Sim_StallApplications @SimRunKey = 0, @PropertyCode = @AnyProperty, @Count = 11, @NowUtc = @Now, @AgeHours = 120;
 INSERT @R([Check], Result, Detail) VALUES(N'3c. a count over ten is refused', N'FAIL', N'No error was raised.');
END TRY
BEGIN CATCH
 INSERT @R([Check], Result, Detail) VALUES(N'3c. a count over ten is refused', CASE WHEN ERROR_NUMBER() = 51001 THEN N'PASS' ELSE N'FAIL' END, CONCAT(ERROR_NUMBER(), N' ', ERROR_MESSAGE()));
END CATCH
SELECT Id, [Check], Result, Detail FROM @R ORDER BY Id;
GO
SET NOEXEC OFF;
GO
