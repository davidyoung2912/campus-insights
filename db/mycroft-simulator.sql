/*
Campus Insights - Mycroft simulator procedures (Phase M4, db/mycroft-simulator.sql). docs/mycroft-plan.md section 9.
Run it inside the CampusInsights database AFTER db/mycroft-capture-sim.sql (db/reset-db.ps1 and db/run-all.sql run it in that place). DEMONSTRATION DATABASES ONLY: these procedures change rows in dw.FactApplication,
dw.FactApplicationStageEvent, dw.FactWorkOrder and dw.FactWorkOrderEvent so that an effect can be watched end to end; never run it against a database that holds anything but synthetic data.
Re-runnable (CREATE OR ALTER). The reset (00-drop-all.sql) drops these procedures by name before the schema.

Why procedures: the API's login reads dw and never writes it (db/03-roles.sql). These eight procedures run WITH EXECUTE AS OWNER, take a property code and a count from a list (never free text), write inside
one transaction and record what they touched in mycroft.SimRunItem, and they are the only way the API can change those tables. The API checks the permission MYCROFT.SIMULATE and writes an audit event for
each run. Because capture is made of triggers, a change made here is seen exactly as one typed in SSMS would be.
  mycroft.usp_Sim_StallApplications   scenario 1: open applications at a property are put in a stage and dated beyond its service level (LEAS-001)
  mycroft.usp_Sim_RecoverApplications recovery for 1: the same applications move to the next stage, entered now
  mycroft.usp_Sim_CriticalWorkOrder   scenario 2: a new CRITICAL work order, open for several days (OPS-001)
  mycroft.usp_Sim_RecoverWorkOrder    recovery for 2: the work order is completed
  mycroft.usp_Sim_SlipPace            scenario 3: the newest three pace snapshots of a property fall a fixed number of beds behind last year's pace (LEAS-004)
  mycroft.usp_Sim_RecoverPace         recovery for 3: the snapshots return to the values they had
  mycroft.usp_Sim_ExpenseOverrun      scenario 4: one utilities line pushes the month's operating expense a fixed percent over budget (FIN-001)
  mycroft.usp_Sim_RecoverExpense      recovery for 4: an equal and opposite line is posted
  Scenarios 5 and 6 (a stale dataset, a paused capture agent) change no fact table: they use the existing data operations and capture controls.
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
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_SlipPace @SimRunKey BIGINT, @PropertyCode NVARCHAR(30), @AsOfDate DATE, @GapBeds INT
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @GapBeds < 1 OR @GapBeds > 200 THROW 51001, N'The gap must be between 1 and 200 beds.', 1;
 DECLARE @PropertyKey BIGINT = (SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode = @PropertyCode AND IsActive = 1);
 IF @PropertyKey IS NULL THROW 51002, N'That property is not known.', 1;

 /* The three newest pace snapshots of the property's current term, each set so that net leased beds sit exactly @GapBeds below what the previous year's pace at the same point, scaled to this
    year's target, would give (LEAS-004; the same expectation as Mycroft/Rules/PaceShortfall.cs). The beds taken off net leased are added to cancelled, so net stays gross less cancelled. A snapshot
    already at or below that level, one with no previous-year match, a small target (under 20 beds) or one already changed by a run that is not recovered makes the property unusable. */
 DECLARE @Picked TABLE(SnapKey BIGINT PRIMARY KEY, TermCode NVARCHAR(30) NOT NULL, SnapDate DATE NOT NULL, Net INT NOT NULL, Cancelled INT NOT NULL, NewNet INT NOT NULL);
 INSERT @Picked(SnapKey, TermCode, SnapDate, Net, Cancelled, NewNet)
 SELECT r.LeasingPaceSnapshotKey, r.TermCode, r.SnapshotDate, r.NetLeasedBeds, r.CancelledBeds, x.Expected - @GapBeds
 FROM sem.fnPaceRecent(@AsOfDate) r
 CROSS APPLY(SELECT CAST(ROUND(r.PriorNetLeasedBeds * 1.0 * r.TargetBeds / NULLIF(r.PriorTargetBeds, 0), 0) AS INT) AS Expected) x
 WHERE r.PropertyKey = @PropertyKey AND r.SnapshotRank <= 3 AND r.PriorTargetBeds > 0 AND r.TargetBeds >= 20
   AND x.Expected - @GapBeds >= 0 AND x.Expected - @GapBeds < r.NetLeasedBeds
   AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem i WHERE i.EntityType = N'PACE_SNAPSHOT' AND i.EntityKey = r.LeasingPaceSnapshotKey AND i.RecoveredAtUtc IS NULL);
 IF (SELECT COUNT(*) FROM @Picked) <> 3 THROW 51005, N'The latest three pace snapshots at that property cannot be used for this scenario.', 1;

 BEGIN TRANSACTION;
  INSERT mycroft.SimRunItem(SimRunKey, EntityType, EntityKey, EntityCode, BeforeNumberA, BeforeNumberB)
  SELECT @SimRunKey, N'PACE_SNAPSHOT', p.SnapKey, LEFT(@PropertyCode + N' ' + p.TermCode + N' ' + CONVERT(NVARCHAR(10), p.SnapDate, 23), 80), p.Net, p.Cancelled FROM @Picked p;
  UPDATE s SET NetLeasedBeds = p.NewNet, CancelledBeds = s.CancelledBeds + (p.Net - p.NewNet)
  FROM dw.FactLeasingPaceSnapshot s JOIN @Picked p ON p.SnapKey = s.LeasingPaceSnapshotKey;
 COMMIT TRANSACTION;
 SELECT i.EntityCode FROM mycroft.SimRunItem i WHERE i.SimRunKey = @SimRunKey AND i.EntityType = N'PACE_SNAPSHOT' ORDER BY i.EntityCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_RecoverPace @SimRunKey BIGINT
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Items TABLE(SimRunItemKey BIGINT PRIMARY KEY, EntityKey BIGINT NOT NULL, EntityCode NVARCHAR(80) NOT NULL, Net INT NOT NULL, Cancelled INT NOT NULL);
 INSERT @Items(SimRunItemKey, EntityKey, EntityCode, Net, Cancelled)
 SELECT SimRunItemKey, EntityKey, EntityCode, CAST(BeforeNumberA AS INT), CAST(BeforeNumberB AS INT) FROM mycroft.SimRunItem WHERE SimRunKey = @SimRunKey AND EntityType = N'PACE_SNAPSHOT' AND RecoveredAtUtc IS NULL;
 IF NOT EXISTS(SELECT 1 FROM @Items) THROW 51006, N'Nothing is left to recover for this run.', 1;
 BEGIN TRANSACTION;
  UPDATE s SET NetLeasedBeds = i.Net, CancelledBeds = i.Cancelled FROM dw.FactLeasingPaceSnapshot s JOIN @Items i ON i.EntityKey = s.LeasingPaceSnapshotKey;
  UPDATE s SET RecoveredAtUtc = SYSUTCDATETIME() FROM mycroft.SimRunItem s JOIN @Items i ON i.SimRunItemKey = s.SimRunItemKey;
 COMMIT TRANSACTION;
 SELECT i.EntityCode FROM @Items i ORDER BY i.EntityCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_ExpenseOverrun @SimRunKey BIGINT, @PropertyCode NVARCHAR(30), @MonthStart DATE, @AsOfDate DATE, @OverPercent INT, @MinVariance DECIMAL(19,4)
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @OverPercent < 1 OR @OverPercent > 100 THROW 51001, N'The overrun must be between 1 and 100 percent.', 1;
 DECLARE @PropertyKey BIGINT = (SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode = @PropertyCode AND IsActive = 1);
 IF @PropertyKey IS NULL THROW 51002, N'That property is not known.', 1;
 IF @MonthStart <> DATEFROMPARTS(YEAR(@AsOfDate), MONTH(@AsOfDate), 1) THROW 51001, N'The month must be the month of the as-of date.', 1;

 DECLARE @Budget DECIMAL(19,4), @Actual DECIMAL(19,4), @CurrencyCode NVARCHAR(10);
 SELECT @Budget = BudgetAmount, @Actual = ActualToDate, @CurrencyCode = CurrencyCode FROM sem.fnExpenseMonthToDate(@MonthStart, @AsOfDate) WHERE PropertyKey = @PropertyKey;
 IF @Budget IS NULL THROW 51005, N'That property has no operating expense budget for the month.', 1;
 /* One utilities line sized so that expense to date ends exactly @OverPercent over the month's budget, whatever has been posted so far (FIN-001; Mycroft/Rules/BudgetVariance.cs). */
 DECLARE @Amount DECIMAL(19,4) = ROUND(@Budget * (1 + @OverPercent / 100.0) - @Actual, 0);
 IF @Amount <= 0 OR @Budget * @OverPercent / 100.0 < @MinVariance THROW 51005, N'That property cannot take this scenario: it is already over its budget or its budget is too small for the change to be material.', 1;
 IF EXISTS(SELECT 1 FROM mycroft.SimRunItem i JOIN dw.FactFinancialTransaction t ON t.FinancialTransactionKey = i.EntityKey
           WHERE i.EntityType = N'LEDGER_LINE' AND i.RecoveredAtUtc IS NULL AND t.PropertyKey = @PropertyKey) THROW 51005, N'An earlier run at that property has not been recovered.', 1;

 DECLARE @AccountKey BIGINT = (SELECT TOP (1) AccountKey FROM dw.DimAccount WHERE AccountCategoryCode = N'UTILITIES' AND IsOperatingExpense = 1 ORDER BY AccountCode);
 IF @AccountKey IS NULL THROW 51003, N'The account list holds no utilities account.', 1;
 DECLARE @DateKey BIGINT = (SELECT DateKey FROM dw.DimDate WHERE DateValue = @AsOfDate);
 IF @DateKey IS NULL THROW 51004, N'The date dimension does not cover that day.', 1;
 DECLARE @CurrencyId BIGINT = (SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode = @CurrencyCode);
 DECLARE @EntityKey BIGINT = (SELECT TOP (1) LegalEntityKey FROM dw.BridgePropertyOwnership WHERE PropertyKey = @PropertyKey AND EffectiveEndDate IS NULL ORDER BY OwnershipPercent DESC, PropertyOwnershipKey);
 IF @EntityKey IS NULL THROW 51003, N'The property has no current legal entity.', 1;
 DECLARE @SourceId BIGINT = (SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode = N'SYN-GL');
 DECLARE @Code NVARCHAR(70) = N'SIM-' + RIGHT(N'000000' + CAST(@SimRunKey AS NVARCHAR(20)), 6) + N'-' + @PropertyCode;
 DECLARE @Key BIGINT;
 BEGIN TRANSACTION;
  INSERT dw.FactFinancialTransaction(TransactionCode, PropertyKey, LegalEntityKey, AccountKey, PostingDateKey, AccountingDateKey, CurrencyId, Amount, Description, SourceSystemId, SourceRecordCode)
  VALUES(@Code, @PropertyKey, @EntityKey, @AccountKey, @DateKey, @DateKey, @CurrencyId, @Amount, N'Demonstration: utility invoices posted by the simulator', @SourceId, @Code);
  SET @Key = SCOPE_IDENTITY();
  INSERT mycroft.SimRunItem(SimRunKey, EntityType, EntityKey, EntityCode, BeforeNumberA) VALUES(@SimRunKey, N'LEDGER_LINE', @Key, @Code, @Amount);
 COMMIT TRANSACTION;
 SELECT @Code AS EntityCode;
END
GO
CREATE OR ALTER PROCEDURE mycroft.usp_Sim_RecoverExpense @SimRunKey BIGINT, @AsOfDate DATE
WITH EXECUTE AS OWNER AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @PostKey BIGINT = (SELECT DateKey FROM dw.DimDate WHERE DateValue = @AsOfDate);
 IF @PostKey IS NULL THROW 51004, N'The date dimension does not cover that day.', 1;
 DECLARE @Items TABLE(SimRunItemKey BIGINT PRIMARY KEY, EntityKey BIGINT NOT NULL, EntityCode NVARCHAR(80) NOT NULL);
 INSERT @Items(SimRunItemKey, EntityKey, EntityCode) SELECT SimRunItemKey, EntityKey, EntityCode FROM mycroft.SimRunItem WHERE SimRunKey = @SimRunKey AND EntityType = N'LEDGER_LINE' AND RecoveredAtUtc IS NULL;
 IF NOT EXISTS(SELECT 1 FROM @Items) THROW 51006, N'Nothing is left to recover for this run.', 1;
 BEGIN TRANSACTION;
  /* A reversal, not a delete: the original line stays and an equal and opposite line is posted to the same accounting day, so the month nets to what it was. */
  INSERT dw.FactFinancialTransaction(TransactionCode, PropertyKey, LegalEntityKey, AccountKey, PostingDateKey, AccountingDateKey, CurrencyId, Amount, Description, SourceSystemId, SourceRecordCode)
  SELECT LEFT(t.TransactionCode, 68) + N'-R', t.PropertyKey, t.LegalEntityKey, t.AccountKey, @PostKey, t.AccountingDateKey, t.CurrencyId, -t.Amount, N'Demonstration: reversal posted by the simulator', t.SourceSystemId, LEFT(t.SourceRecordCode, 68) + N'-R'
  FROM dw.FactFinancialTransaction t JOIN @Items i ON i.EntityKey = t.FinancialTransactionKey;
  UPDATE s SET RecoveredAtUtc = SYSUTCDATETIME() FROM mycroft.SimRunItem s JOIN @Items i ON i.SimRunItemKey = s.SimRunItemKey;
 COMMIT TRANSACTION;
 SELECT i.EntityCode FROM @Items i ORDER BY i.EntityCode;
END
GO
SET NOEXEC OFF;
GO
PRINT 'Mycroft simulator procedures installed (demonstration database only).';
GO
