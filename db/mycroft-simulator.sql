/*
Campus Insights - Mycroft simulator procedures (Phase M4, db/mycroft-simulator.sql). docs/mycroft-plan.md section 9.
Run it inside the CampusInsights database AFTER db/mycroft-capture-sim.sql (db/reset-db.ps1 and db/run-all.sql run it in that place). DEMONSTRATION DATABASES ONLY: these procedures change rows in dw.FactApplication,
dw.FactApplicationStageEvent, dw.FactWorkOrder and dw.FactWorkOrderEvent so that an effect can be watched end to end; never run it against a database that holds anything but synthetic data.
Re-runnable (CREATE OR ALTER). The reset (00-drop-all.sql) drops these procedures by name before the schema.

Why procedures: the API's login reads dw and never writes it (db/03-roles.sql). These four procedures run WITH EXECUTE AS OWNER, take a property code and a count from a list (never free text), write inside
one transaction and record what they touched in mycroft.SimRunItem, and they are the only way the API can change those tables. The API checks the permission MYCROFT.SIMULATE and writes an audit event for
each run. Because capture is made of triggers, a change made here is seen exactly as one typed in SSMS would be.
  mycroft.usp_Sim_StallApplications   scenario 1: open applications at a property are put in a stage and dated beyond its service level (LEAS-001)
  mycroft.usp_Sim_RecoverApplications recovery for 1: the same applications move to the next stage, entered now
  mycroft.usp_Sim_CriticalWorkOrder   scenario 2: a new CRITICAL work order, open for several days (OPS-001)
  mycroft.usp_Sim_RecoverWorkOrder    recovery for 2: the work order is completed
*/
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS; a hosted database is marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID(N'mycroft.SimRunItem',N'U') IS NULL
BEGIN
 RAISERROR(N'mycroft.SimRunItem is missing: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_StallApplications @SimRunKey BIGINT, @PropertyCode NVARCHAR(30), @Count INT, @NowUtc DATETIME2(3), @AgeHours INT
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @Count < 1 OR @Count > 10 THROW 51001, N'The count must be between 1 and 10.', 1;
 IF @AgeHours < 1 OR @AgeHours > 720 THROW 51001, N'The age must be between 1 and 720 hours.', 1;
 DECLARE @PropertyKey BIGINT = (SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode = @PropertyCode AND IsActive = 1);
 IF @PropertyKey IS NULL THROW 51002, N'That property is not known.', 1;
 DECLARE @StageKey BIGINT = (SELECT LeaseStageKey FROM dw.DimLeaseStage WHERE StageCode = N'APPLICATION_SUBMITTED');
 IF @StageKey IS NULL THROW 51003, N'The application stage list does not hold APPLICATION_SUBMITTED.', 1;
 DECLARE @EventAt DATETIME2(3) = DATEADD(HOUR, -@AgeHours, @NowUtc);
 DECLARE @DateKey BIGINT = YEAR(@EventAt) * 10000 + MONTH(@EventAt) * 100 + DAY(@EventAt);
 IF NOT EXISTS(SELECT 1 FROM dw.DimDate WHERE DateKey = @DateKey) THROW 51004, N'The date dimension does not cover that day.', 1;

 /* The same rule as the API's list of what can be used: open, in a stage the rule watches, not already changed by a run that is not recovered, and with no later entry to the stage than the one added here. */
 DECLARE @Picked TABLE(ApplicationKey BIGINT PRIMARY KEY, ApplicationCode NVARCHAR(50) NOT NULL, ProspectKey BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, BeforeStage NVARCHAR(30) NOT NULL, BeforeStatus NVARCHAR(30) NOT NULL);
 INSERT @Picked(ApplicationKey, ApplicationCode, ProspectKey, PropertyKey, BeforeStage, BeforeStatus)
 SELECT TOP (@Count) a.ApplicationKey, a.ApplicationCode, a.ProspectKey, a.PropertyKey, a.CurrentStageCode, a.ApplicationStatusCode
 FROM dw.FactApplication a
 WHERE a.PropertyKey = @PropertyKey
   AND a.ApplicationStatusCode NOT IN (N'WITHDRAWN', N'DECLINED', N'DENIED', N'CANCELLED', N'EXECUTED')
   AND a.CurrentStageCode IN (N'APPLICATION_STARTED', N'APPLICATION_SUBMITTED', N'APPROVED', N'LEASE_OFFERED')
   AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem i WHERE i.EntityType = N'APPLICATION' AND i.EntityKey = a.ApplicationKey AND i.RecoveredAtUtc IS NULL)
   AND NOT EXISTS(SELECT 1 FROM dw.FactApplicationStageEvent e WHERE e.ApplicationKey = a.ApplicationKey AND e.LeaseStageKey = @StageKey AND e.EventAtUtc > @EventAt)
 ORDER BY a.ApplicationKey DESC;
 IF NOT EXISTS(SELECT 1 FROM @Picked) THROW 51005, N'No open application at that property can be used for this scenario.', 1;

 DECLARE @Added TABLE(ApplicationKey BIGINT NOT NULL, EventKey BIGINT NOT NULL);
 BEGIN TRANSACTION;
  INSERT dw.FactApplicationStageEvent(ApplicationKey, ProspectKey, PropertyKey, LeaseStageKey, EventDateKey, EventAtUtc, OutcomeCode)
  OUTPUT inserted.ApplicationKey, inserted.ApplicationStageEventKey INTO @Added(ApplicationKey, EventKey)
  SELECT p.ApplicationKey, p.ProspectKey, p.PropertyKey, @StageKey, @DateKey, @EventAt, NULL FROM @Picked p;
  INSERT mycroft.SimRunItem(SimRunKey, EntityType, EntityKey, EntityCode, AddedEventKey, BeforeStageCode, BeforeStatusCode)
  SELECT @SimRunKey, N'APPLICATION', p.ApplicationKey, p.ApplicationCode, d.EventKey, p.BeforeStage, p.BeforeStatus FROM @Picked p JOIN @Added d ON d.ApplicationKey = p.ApplicationKey;
  UPDATE a SET CurrentStageCode = N'APPLICATION_SUBMITTED' FROM dw.FactApplication a JOIN @Picked p ON p.ApplicationKey = a.ApplicationKey;
 COMMIT TRANSACTION;
 SELECT p.ApplicationCode AS EntityCode FROM @Picked p ORDER BY p.ApplicationCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_RecoverApplications @SimRunKey BIGINT, @NowUtc DATETIME2(3)
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @StageKey BIGINT = (SELECT LeaseStageKey FROM dw.DimLeaseStage WHERE StageCode = N'APPROVED');
 IF @StageKey IS NULL THROW 51003, N'The application stage list does not hold APPROVED.', 1;
 DECLARE @DateKey BIGINT = YEAR(@NowUtc) * 10000 + MONTH(@NowUtc) * 100 + DAY(@NowUtc);
 IF NOT EXISTS(SELECT 1 FROM dw.DimDate WHERE DateKey = @DateKey) THROW 51004, N'The date dimension does not cover today.', 1;
 DECLARE @Items TABLE(SimRunItemKey BIGINT PRIMARY KEY, EntityKey BIGINT NOT NULL, EntityCode NVARCHAR(80) NOT NULL);
 INSERT @Items(SimRunItemKey, EntityKey, EntityCode) SELECT SimRunItemKey, EntityKey, EntityCode FROM mycroft.SimRunItem WHERE SimRunKey = @SimRunKey AND EntityType = N'APPLICATION' AND RecoveredAtUtc IS NULL;
 IF NOT EXISTS(SELECT 1 FROM @Items) THROW 51006, N'Nothing is left to recover for this run.', 1;
 BEGIN TRANSACTION;
  INSERT dw.FactApplicationStageEvent(ApplicationKey, ProspectKey, PropertyKey, LeaseStageKey, EventDateKey, EventAtUtc, OutcomeCode)
  SELECT a.ApplicationKey, a.ProspectKey, a.PropertyKey, @StageKey, @DateKey, @NowUtc, NULL FROM dw.FactApplication a JOIN @Items i ON i.EntityKey = a.ApplicationKey;
  UPDATE a SET CurrentStageCode = N'APPROVED' FROM dw.FactApplication a JOIN @Items i ON i.EntityKey = a.ApplicationKey;
  UPDATE s SET RecoveredAtUtc = @NowUtc FROM mycroft.SimRunItem s JOIN @Items i ON i.SimRunItemKey = s.SimRunItemKey;
 COMMIT TRANSACTION;
 SELECT i.EntityCode FROM @Items i ORDER BY i.EntityCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_CriticalWorkOrder @SimRunKey BIGINT, @PropertyCode NVARCHAR(30), @OpenedDate DATE, @NowUtc DATETIME2(3)
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @PropertyKey BIGINT = (SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode = @PropertyCode AND IsActive = 1);
 IF @PropertyKey IS NULL THROW 51002, N'That property is not known.', 1;
 DECLARE @OpenedKey BIGINT = (SELECT DateKey FROM dw.DimDate WHERE DateValue = @OpenedDate);
 IF @OpenedKey IS NULL THROW 51004, N'The date dimension does not cover that day.', 1;
 DECLARE @Code NVARCHAR(50) = N'SIM-WO-' + RIGHT(N'000000' + CAST(@SimRunKey AS NVARCHAR(20)), 6);
 DECLARE @Key BIGINT;
 BEGIN TRANSACTION;
  INSERT dw.FactWorkOrder(WorkOrderCode, PropertyKey, UnitKey, BedKey, VendorKey, OpenedDateKey, CompletedDateKey, CategoryCode, PriorityCode, StatusCode, EstimatedCost, ActualCost, Summary)
  VALUES(@Code, @PropertyKey, NULL, NULL, NULL, @OpenedKey, NULL, N'PLUMBING', N'CRITICAL', N'OPEN', 1800, NULL, N'Demonstration: main water supply fault reported');
  SET @Key = SCOPE_IDENTITY();
  INSERT dw.FactWorkOrderEvent(WorkOrderKey, EventDateKey, EventAtUtc, EventTypeCode, Notes)
  VALUES(@Key, @OpenedKey, DATEADD(HOUR, 9, CAST(@OpenedDate AS DATETIME2(3))), N'OPENED', N'Demonstration work order created by the simulator.');
  INSERT mycroft.SimRunItem(SimRunKey, EntityType, EntityKey, EntityCode) VALUES(@SimRunKey, N'WORK_ORDER', @Key, @Code);
 COMMIT TRANSACTION;
 SELECT @Code AS EntityCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_RecoverWorkOrder @SimRunKey BIGINT, @CompletedDate DATE, @NowUtc DATETIME2(3)
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @DateKey BIGINT = (SELECT DateKey FROM dw.DimDate WHERE DateValue = @CompletedDate);
 IF @DateKey IS NULL THROW 51004, N'The date dimension does not cover that day.', 1;
 DECLARE @Items TABLE(SimRunItemKey BIGINT PRIMARY KEY, EntityKey BIGINT NOT NULL, EntityCode NVARCHAR(80) NOT NULL);
 INSERT @Items(SimRunItemKey, EntityKey, EntityCode) SELECT SimRunItemKey, EntityKey, EntityCode FROM mycroft.SimRunItem WHERE SimRunKey = @SimRunKey AND EntityType = N'WORK_ORDER' AND RecoveredAtUtc IS NULL;
 IF NOT EXISTS(SELECT 1 FROM @Items) THROW 51006, N'Nothing is left to recover for this run.', 1;
 BEGIN TRANSACTION;
  UPDATE w SET StatusCode = N'COMPLETED', CompletedDateKey = @DateKey, ActualCost = w.EstimatedCost FROM dw.FactWorkOrder w JOIN @Items i ON i.EntityKey = w.WorkOrderKey;
  INSERT dw.FactWorkOrderEvent(WorkOrderKey, EventDateKey, EventAtUtc, EventTypeCode, Notes)
  SELECT i.EntityKey, @DateKey, @NowUtc, N'COMPLETED', N'Demonstration work order completed by the simulator.' FROM @Items i;
  UPDATE s SET RecoveredAtUtc = @NowUtc FROM mycroft.SimRunItem s JOIN @Items i ON i.SimRunItemKey = s.SimRunItemKey;
 COMMIT TRANSACTION;
 SELECT i.EntityCode FROM @Items i;
END
GO
SET NOEXEC OFF;
GO
PRINT 'Mycroft simulator procedures installed (demonstration database only).';
GO
