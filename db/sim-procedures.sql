/*
Campus Insights - the living simulation's procedures (db/sim-procedures.sql), industry expansion V7a.
Run after db/01-schema.sql and the seeds. These are the only writers of facts during a season: each records what a row held before it changes it, in the same transaction, so that
app.usp_SimReset puts the data back exactly. The API role has EXECUTE on them and no write of its own on dw. Re-runnable.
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
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
/* The term a season works on: the first fall term at the property's campus that starts after the season does. */
CREATE OR ALTER FUNCTION app.fnSimTerm(@RunKey BIGINT, @PropertyKey BIGINT) RETURNS BIGINT AS
BEGIN
 RETURN (SELECT TOP(1) t.AcademicTermKey FROM dw.DimProperty p JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey JOIN app.SimRun r ON r.SimRunKey=@RunKey
         WHERE p.PropertyKey=@PropertyKey AND t.TermTypeCode=N'FALL' AND t.StartDate>r.StartDate ORDER BY t.StartDate);
END
GO
/* Row counts and totals of every table a season touches, for the season's properties: captured at the start and compared after a reset. */
CREATE OR ALTER FUNCTION app.fnSimTotals(@RunKey BIGINT) RETURNS TABLE AS RETURN
 SELECT CAST(N'FactLeasingPaceSnapshot' AS NVARCHAR(60)) AS TableName, COUNT_BIG(*) AS RowTotal,
        CAST(ISNULL(SUM(CAST(s.GrossLeasedBeds AS BIGINT)+s.NetLeasedBeds+s.CancelledBeds+s.LeadCount+s.ApplicationCount+s.ExecutedLeaseCount),0) AS DECIMAL(28,4)) AS ValueTotal
 FROM dw.FactLeasingPaceSnapshot s JOIN app.SimRunProperty p ON p.PropertyKey=s.PropertyKey AND p.SimRunKey=@RunKey
 UNION ALL
 SELECT CAST(N'FactFinancialTransaction' AS NVARCHAR(60)), COUNT_BIG(*), CAST(ISNULL(SUM(t.Amount),0) AS DECIMAL(28,4))
 FROM dw.FactFinancialTransaction t JOIN app.SimRunProperty p ON p.PropertyKey=t.PropertyKey AND p.SimRunKey=@RunKey
 UNION ALL
 SELECT CAST(N'FactWorkOrder' AS NVARCHAR(60)), COUNT_BIG(*), CAST(ISNULL(SUM(w.EstimatedCost+ISNULL(w.ActualCost,0)),0) AS DECIMAL(28,4))
 FROM dw.FactWorkOrder w JOIN app.SimRunProperty p ON p.PropertyKey=w.PropertyKey AND p.SimRunKey=@RunKey
 UNION ALL
 SELECT CAST(N'FactUnitTurn' AS NVARCHAR(60)), COUNT_BIG(*), CAST(ISNULL(SUM(u.TurnCost),0) AS DECIMAL(28,4))
 FROM dw.FactUnitTurn u JOIN app.SimRunProperty p ON p.PropertyKey=u.PropertyKey AND p.SimRunKey=@RunKey;
GO
CREATE OR ALTER PROCEDURE app.usp_SimStartSeason
 @SeasonCode NVARCHAR(16), @Seed INT, @StartDate DATE, @Weeks INT, @ShockPercent DECIMAL(9,4), @UserKey BIGINT, @NowUtc DATETIME2(3), @PropertyCodes NVARCHAR(MAX)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF EXISTS(SELECT 1 FROM app.SimRun WHERE ActiveSlot=1) THROW 51101, N'A season is already held. Reset it before starting another.', 1;
 IF OBJECT_ID(N'mycroft.SimRunItem',N'U') IS NOT NULL AND EXISTS(SELECT 1 FROM mycroft.SimRunItem WHERE RecoveredAtUtc IS NULL) THROW 51102, N'A simulator scenario has not been recovered. Recover it first.', 1;
 BEGIN TRANSACTION;
  INSERT app.SimRun(SeasonCode,RandomSeed,StartDate,SeasonDate,TotalWeeks,ShockPercent,StateCode,ActiveSlot,StartedByUserKey,StartedAtUtc)
  VALUES(@SeasonCode,@Seed,@StartDate,@StartDate,@Weeks,@ShockPercent,N'RUNNING',1,@UserKey,@NowUtc);
  DECLARE @RunKey BIGINT=SCOPE_IDENTITY();
  INSERT app.SimRunProperty(SimRunKey,PropertyKey)
  SELECT @RunKey,p.PropertyKey FROM dw.DimProperty p WHERE p.IsActive=1 AND p.PropertyCode IN(SELECT [value] FROM OPENJSON(@PropertyCodes));
  IF @@ROWCOUNT=0 THROW 51103, N'Choose at least one property.', 1;
  INSERT app.SimBaseline(SimRunKey,TableName,RowTotal,ValueTotal)
  SELECT @RunKey,t.TableName,t.RowTotal,t.ValueTotal FROM app.fnSimTotals(@RunKey) t;
  INSERT app.SimWatermark(SimRunKey,TableName,LastKey)
  SELECT @RunKey,N'ActionItem',ISNULL(MAX(ActionItemKey),0) FROM app.ActionItem UNION ALL
  SELECT @RunKey,N'ReviewRecord',ISNULL(MAX(ReviewRecordKey),0) FROM app.ReviewRecord UNION ALL
  SELECT @RunKey,N'DecisionRequest',ISNULL(MAX(DecisionRequestKey),0) FROM app.DecisionRequest UNION ALL
  SELECT @RunKey,N'Decision',ISNULL(MAX(DecisionKey),0) FROM app.Decision UNION ALL
  SELECT @RunKey,N'Thread',ISNULL(MAX(ThreadKey),0) FROM comm.Thread UNION ALL
  SELECT @RunKey,N'Message',ISNULL(MAX(MessageKey),0) FROM comm.Message UNION ALL
  SELECT @RunKey,N'Event',ISNULL(MAX(EventKey),0) FROM comm.Event UNION ALL
  SELECT @RunKey,N'AppNotification',ISNULL(MAX(AppNotificationKey),0) FROM app.AppNotification UNION ALL
  SELECT @RunKey,N'AutomationDraft',ISNULL(MAX(AutomationDraftKey),0) FROM app.AutomationDraft;
 COMMIT;
END
GO
/* One week. @DeltasJson: [{"p":property code,"leases":n,"leads":n,"apps":n,"concession":amount,"leasing":amount,"seeded":n,"simulated":n,
   "work":n,"workCapacity":n,"turns":n,"turnCapacity":n,"utilities":amount,"insurance":amount,"crew":amount}]. Work orders and turns are added, then the oldest ones the season added
   are cleared up to the capacity; no seeded row of either is changed. A change to the pace applies to every later
   snapshot of the coming fall term, so it shows from the next snapshot on. */
CREATE OR ALTER PROCEDURE app.usp_SimAdvanceWeek @RunKey BIGINT, @WeekNo INT, @ToDate DATE, @DeltasJson NVARCHAR(MAX)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRANSACTION;
  DECLARE @From DATE, @Seed INT;
  SELECT @From=SeasonDate FROM app.SimRun WITH (UPDLOCK,HOLDLOCK) WHERE SimRunKey=@RunKey AND StateCode=N'RUNNING' AND WeekNo=@WeekNo-1 AND @WeekNo<=TotalWeeks;
  IF @From IS NULL THROW 51104, N'That week has already been played, or the season is not running.', 1;

  DECLARE @d TABLE(PropertyKey BIGINT PRIMARY KEY, PropertyCode NVARCHAR(30), Leases INT, Leads INT, Apps INT, Concession DECIMAL(19,4), Leasing DECIMAL(19,4), Seeded INT, Simulated INT,
    Work INT, WorkCapacity INT, Turns INT, TurnCapacity INT, Utilities DECIMAL(19,4), Insurance DECIMAL(19,4), Crew DECIMAL(19,4));
  INSERT @d
  SELECT p.PropertyKey,p.PropertyCode,j.leases,j.leads,j.apps,j.concession,j.leasing,j.seeded,j.simulated,j.work,j.workCapacity,j.turns,j.turnCapacity,j.utilities,j.insurance,j.crew
  FROM OPENJSON(@DeltasJson) WITH(p NVARCHAR(30), leases INT, leads INT, apps INT, concession DECIMAL(19,4), leasing DECIMAL(19,4), seeded INT, simulated INT,
    work INT, workCapacity INT, turns INT, turnCapacity INT, utilities DECIMAL(19,4), insurance DECIMAL(19,4), crew DECIMAL(19,4)) j
  JOIN dw.DimProperty p ON p.PropertyCode=j.p JOIN app.SimRunProperty rp ON rp.PropertyKey=p.PropertyKey AND rp.SimRunKey=@RunKey;

  DECLARE @rows TABLE(RowKey BIGINT PRIMARY KEY, PropertyKey BIGINT);
  INSERT @rows
  SELECT s.LeasingPaceSnapshotKey,s.PropertyKey FROM dw.FactLeasingPaceSnapshot s JOIN @d d ON d.PropertyKey=s.PropertyKey
  JOIN dw.DimDate sd ON sd.DateKey=s.SnapshotDateKey AND sd.DateValue>@From
  WHERE s.AcademicTermKey=app.fnSimTerm(@RunKey,s.PropertyKey) AND (d.Leases<>0 OR d.Leads<>0 OR d.Apps<>0);

  INSERT app.SimChange(SimRunKey,TableName,RowKey,ChangeCode,BeforeJson,WeekNo)
  SELECT @RunKey,N'FactLeasingPaceSnapshot',r.RowKey,N'U',
   (SELECT s.GrossLeasedBeds,s.NetLeasedBeds,s.LeadCount,s.ApplicationCount,s.ExecutedLeaseCount FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),@WeekNo
  FROM @rows r JOIN dw.FactLeasingPaceSnapshot s ON s.LeasingPaceSnapshotKey=r.RowKey
  WHERE NOT EXISTS(SELECT 1 FROM app.SimChange c WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactLeasingPaceSnapshot' AND c.RowKey=r.RowKey);

  /* Net can rise to the rentable beds (or stay where it already is above them) and fall to nothing; gross stays net plus cancellations. */
  UPDATE s SET NetLeasedBeds=n.Net, GrossLeasedBeds=n.Net+s.CancelledBeds,
    LeadCount=CASE WHEN s.LeadCount+d.Leads<0 THEN 0 ELSE s.LeadCount+d.Leads END,
    ApplicationCount=CASE WHEN s.ApplicationCount+d.Apps<0 THEN 0 ELSE s.ApplicationCount+d.Apps END,
    ExecutedLeaseCount=CASE WHEN s.ExecutedLeaseCount+d.Leases<0 THEN 0 ELSE s.ExecutedLeaseCount+d.Leases END
  FROM @rows r JOIN dw.FactLeasingPaceSnapshot s ON s.LeasingPaceSnapshotKey=r.RowKey JOIN @d d ON d.PropertyKey=r.PropertyKey
  JOIN dw.DimProperty p ON p.PropertyKey=r.PropertyKey
  CROSS APPLY(SELECT CASE WHEN d.Leases<=0 THEN CASE WHEN s.NetLeasedBeds+d.Leases<0 THEN 0 ELSE s.NetLeasedBeds+d.Leases END
    ELSE CASE WHEN s.NetLeasedBeds+d.Leases<=p.TargetRentableBeds THEN s.NetLeasedBeds+d.Leases WHEN s.NetLeasedBeds>p.TargetRentableBeds THEN s.NetLeasedBeds ELSE p.TargetRentableBeds END END AS Net) n;

  DECLARE @DateKey BIGINT=(SELECT DateKey FROM dw.DimDate WHERE DateValue=@ToDate);
  IF @DateKey IS NULL THROW 51105, N'The date dimension does not cover that day.', 1;

  /* Work that arrives this week. */
  DECLARE @newWork TABLE(RowKey BIGINT);
  DECLARE @newTurns TABLE(RowKey BIGINT);
  INSERT dw.FactWorkOrder(WorkOrderCode,PropertyKey,OpenedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,Summary)
  OUTPUT inserted.WorkOrderKey INTO @newWork
  SELECT CONCAT(N'SIM-',@RunKey,N'-',@WeekNo,N'-',d.PropertyCode,N'-W',n.n),d.PropertyKey,@DateKey,CHOOSE(n.n%3+1,N'GENERAL',N'PLUMBING',N'ELECTRICAL'),
    CASE WHEN n.n%4=0 THEN N'CRITICAL' ELSE N'HIGH' END,N'OPEN',150+(n.n%5)*90,N'Simulated: storm damage'
  FROM @d d CROSS APPLY(SELECT TOP(ISNULL(d.Work,0)) CAST(ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) AS INT) AS n FROM sys.all_objects) n;
  INSERT app.SimChange(SimRunKey,TableName,RowKey,ChangeCode,BeforeJson,WeekNo)
  SELECT @RunKey,N'FactWorkOrder',RowKey,N'I',NULL,@WeekNo FROM @newWork;

  INSERT dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
  OUTPUT inserted.UnitTurnKey INTO @newTurns
  SELECT CONCAT(N'SIM-',@RunKey,N'-',@WeekNo,N'-',d.PropertyCode,N'-T',u.UnitKey),d.PropertyKey,u.UnitKey,@DateKey,@DateKey,N'IN_PROGRESS',450,DATEADD(DAY,7,@ToDate)
  FROM @d d CROSS APPLY(SELECT TOP(ISNULL(d.Turns,0)) x.UnitKey FROM dw.DimUnit x WHERE x.PropertyKey=d.PropertyKey AND x.IsRentable=1 ORDER BY (x.UnitKey*7919+@WeekNo*104729)%100003, x.UnitKey) u;
  INSERT app.SimChange(SimRunKey,TableName,RowKey,ChangeCode,BeforeJson,WeekNo)
  SELECT @RunKey,N'FactUnitTurn',RowKey,N'I',NULL,@WeekNo FROM @newTurns;

  /* The oldest of the season's own work is cleared first, up to what the hours and crews can do. */
  DECLARE @cleared TABLE(PropertyKey BIGINT, Cost DECIMAL(19,4));
  DECLARE @ready TABLE(PropertyKey BIGINT, Cost DECIMAL(19,4));
  WITH q AS(SELECT w.WorkOrderKey,ROW_NUMBER() OVER(PARTITION BY w.PropertyKey ORDER BY w.WorkOrderKey) AS n,d.WorkCapacity AS cap
    FROM app.SimChange c JOIN dw.FactWorkOrder w ON w.WorkOrderKey=c.RowKey JOIN @d d ON d.PropertyKey=w.PropertyKey
    WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactWorkOrder' AND w.StatusCode=N'OPEN')
  UPDATE w SET StatusCode=N'COMPLETED',CompletedDateKey=@DateKey,ActualCost=w.EstimatedCost
  OUTPUT inserted.PropertyKey,inserted.ActualCost INTO @cleared
  FROM dw.FactWorkOrder w JOIN q ON q.WorkOrderKey=w.WorkOrderKey WHERE q.n<=q.cap;
  WITH q AS(SELECT u.UnitTurnKey,ROW_NUMBER() OVER(PARTITION BY u.PropertyKey ORDER BY u.UnitTurnKey) AS n,d.TurnCapacity AS cap
    FROM app.SimChange c JOIN dw.FactUnitTurn u ON u.UnitTurnKey=c.RowKey JOIN @d d ON d.PropertyKey=u.PropertyKey
    WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactUnitTurn' AND u.TurnStatusCode=N'IN_PROGRESS')
  UPDATE u SET TurnStatusCode=N'READY',ReadyDateKey=@DateKey
  OUTPUT inserted.PropertyKey,inserted.TurnCost INTO @ready
  FROM dw.FactUnitTurn u JOIN q ON q.UnitTurnKey=u.UnitTurnKey WHERE q.n<=q.cap;
  DECLARE @repairs TABLE(PropertyKey BIGINT PRIMARY KEY, Amount DECIMAL(19,4));
  INSERT @repairs SELECT PropertyKey,SUM(Cost) FROM(SELECT PropertyKey,Cost FROM @cleared UNION ALL SELECT PropertyKey,Cost FROM @ready) x GROUP BY PropertyKey;

  DECLARE @added TABLE(RowKey BIGINT);
  INSERT dw.FactFinancialTransaction(TransactionCode,PropertyKey,LegalEntityKey,AccountKey,PostingDateKey,AccountingDateKey,CurrencyId,Amount,Description,SourceSystemId,SourceRecordCode)
  OUTPUT inserted.FinancialTransactionKey INTO @added
  SELECT c.Code,d.PropertyKey,e.LegalEntityKey,a.AccountKey,@DateKey,@DateKey,cur.CurrencyId,v.Amount,v.Text,src.SourceSystemId,c.Code
  FROM @d d
  CROSS APPLY(VALUES(N'4090',d.Concession,N'Simulated: concessions on new leases'),(N'5000',d.Leasing+ISNULL(d.Crew,0),N'Simulated: extra staff hours and outside crews'),
    (N'5100',d.Utilities,N'Simulated: higher utility costs'),(N'5400',d.Insurance,N'Simulated: higher insurance costs'),
    (N'5200',(SELECT r.Amount FROM @repairs r WHERE r.PropertyKey=d.PropertyKey),N'Simulated: repairs and turns completed')) v(AccountCode,Amount,Text)
  JOIN dw.DimAccount a ON a.AccountCode=v.AccountCode
  CROSS APPLY(SELECT TOP(1) o.LegalEntityKey FROM dw.BridgePropertyOwnership o WHERE o.PropertyKey=d.PropertyKey AND o.EffectiveEndDate IS NULL ORDER BY o.OwnershipPercent DESC) e
  CROSS JOIN (SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD') cur
  CROSS JOIN (SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode=N'SYN-GL') src
  CROSS APPLY(SELECT CONCAT(N'SIM-',@RunKey,N'-',@WeekNo,N'-',d.PropertyCode,N'-',v.AccountCode) AS Code) c
  WHERE v.Amount>0;
  INSERT app.SimChange(SimRunKey,TableName,RowKey,ChangeCode,BeforeJson,WeekNo)
  SELECT @RunKey,N'FactFinancialTransaction',RowKey,N'I',NULL,@WeekNo FROM @added;

  INSERT app.SimWeek(SimRunKey,WeekNo,WeekEnding,PropertyKey,SeededLeases,SimulatedLeases,ConcessionCost,LeasingCost,WorkOpened,WorkDone,TurnsOpened,TurnsReady,OtherCost)
  SELECT @RunKey,@WeekNo,@ToDate,d.PropertyKey,d.Seeded,d.Simulated,d.Concession,d.Leasing,
    ISNULL(d.Work,0),(SELECT COUNT(*) FROM @cleared x WHERE x.PropertyKey=d.PropertyKey),
    (SELECT COUNT(*) FROM @newTurns t JOIN dw.FactUnitTurn u ON u.UnitTurnKey=t.RowKey WHERE u.PropertyKey=d.PropertyKey),(SELECT COUNT(*) FROM @ready x WHERE x.PropertyKey=d.PropertyKey),
    ISNULL(d.Utilities,0)+ISNULL(d.Insurance,0)+ISNULL(d.Crew,0)+ISNULL((SELECT r.Amount FROM @repairs r WHERE r.PropertyKey=d.PropertyKey),0)
  FROM @d d;
  UPDATE app.SimRun SET WeekNo=@WeekNo, SeasonDate=@ToDate WHERE SimRunKey=@RunKey;
 COMMIT;
END
GO
/* Puts every changed fact back, removes every added one, and compares each touched table with what it held at the start. The journal is kept. */
CREATE OR ALTER PROCEDURE app.usp_SimReset @NowUtc DATETIME2(3)=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @RunKey BIGINT=(SELECT SimRunKey FROM app.SimRun WHERE ActiveSlot=1);
 IF @RunKey IS NULL THROW 51106, N'No season is held, so there is nothing to reset.', 1;
 DECLARE @Began DATETIME2(3)=SYSUTCDATETIME();
 BEGIN TRANSACTION;
  UPDATE s SET GrossLeasedBeds=b.GrossLeasedBeds, NetLeasedBeds=b.NetLeasedBeds, LeadCount=b.LeadCount, ApplicationCount=b.ApplicationCount, ExecutedLeaseCount=b.ExecutedLeaseCount
  FROM app.SimChange c JOIN dw.FactLeasingPaceSnapshot s ON s.LeasingPaceSnapshotKey=c.RowKey
  CROSS APPLY OPENJSON(c.BeforeJson) WITH(GrossLeasedBeds INT,NetLeasedBeds INT,LeadCount INT,ApplicationCount INT,ExecutedLeaseCount INT) b
  WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactLeasingPaceSnapshot' AND c.ChangeCode=N'U';
  DELETE t FROM dw.FactFinancialTransaction t JOIN app.SimChange c ON c.RowKey=t.FinancialTransactionKey
  WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactFinancialTransaction' AND c.ChangeCode=N'I';

  /* The work people did in the season about its properties refers to events that no longer happened, so it goes. The audit trail stays. */
  DECLARE @Sp TABLE(PropertyKey BIGINT PRIMARY KEY);
  INSERT @Sp SELECT PropertyKey FROM app.SimRunProperty WHERE SimRunKey=@RunKey;
  DECLARE @Wm TABLE(TableName NVARCHAR(60) PRIMARY KEY, LastKey BIGINT NOT NULL);
  INSERT @Wm SELECT TableName,LastKey FROM app.SimWatermark WHERE SimRunKey=@RunKey;
  DECLARE @A TABLE(K BIGINT PRIMARY KEY, Id UNIQUEIDENTIFIER);
  DECLARE @R TABLE(K BIGINT PRIMARY KEY, Id UNIQUEIDENTIFIER);
  DECLARE @Q TABLE(K BIGINT PRIMARY KEY, Id UNIQUEIDENTIFIER);
  DECLARE @D TABLE(K BIGINT PRIMARY KEY);
  DECLARE @T TABLE(K BIGINT PRIMARY KEY);
  DECLARE @M TABLE(K BIGINT PRIMARY KEY);
  DECLARE @E TABLE(K BIGINT PRIMARY KEY);
  DECLARE @N TABLE(K BIGINT PRIMARY KEY);
  INSERT @A SELECT a.ActionItemKey,a.PublicId FROM app.ActionItem a JOIN @Sp s ON s.PropertyKey=a.PropertyKey JOIN @Wm w ON w.TableName=N'ActionItem' AND a.ActionItemKey>w.LastKey;
  INSERT @R SELECT r.ReviewRecordKey,r.PublicId FROM app.ReviewRecord r JOIN @Sp s ON s.PropertyKey=r.PropertyKey JOIN @Wm w ON w.TableName=N'ReviewRecord' AND r.ReviewRecordKey>w.LastKey;
  INSERT @Q SELECT q.DecisionRequestKey,q.PublicId FROM app.DecisionRequest q JOIN @Sp s ON s.PropertyKey=q.PropertyKey JOIN @Wm w ON w.TableName=N'DecisionRequest' AND q.DecisionRequestKey>w.LastKey;
  INSERT @T SELECT t.ThreadKey FROM comm.Thread t JOIN @Sp s ON s.PropertyKey=t.PropertyKey JOIN @Wm w ON w.TableName=N'Thread' AND t.ThreadKey>w.LastKey;
  INSERT @M SELECT m.MessageKey FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey=m.ThreadKey JOIN @Sp s ON s.PropertyKey=t.PropertyKey JOIN @Wm w ON w.TableName=N'Message' AND m.MessageKey>w.LastKey;
  INSERT @E SELECT e.EventKey FROM comm.Event e JOIN @Sp s ON s.PropertyKey=e.PropertyKey JOIN @Wm w ON w.TableName=N'Event' AND e.EventKey>w.LastKey;
  INSERT @N SELECT n.AppNotificationKey FROM app.AppNotification n JOIN @Wm w ON w.TableName=N'AppNotification' AND n.AppNotificationKey>w.LastKey
   WHERE (EXISTS(SELECT 1 FROM comm.Delivery d JOIN @E e ON e.K=d.EventKey WHERE d.AppNotificationKey=n.AppNotificationKey)
       OR n.RelatedEntityPublicId IN(SELECT Id FROM @A UNION ALL SELECT Id FROM @R UNION ALL SELECT Id FROM @Q))
     AND NOT EXISTS(SELECT 1 FROM mycroft.NotificationDelivery x WHERE x.AppNotificationKey=n.AppNotificationKey);

  DELETE x FROM comm.SlackOutbox x JOIN @E e ON e.K=x.EventKey;
  DELETE x FROM comm.Delivery x JOIN @E e ON e.K=x.EventKey;
  UPDATE x SET AppNotificationKey=NULL FROM comm.Delivery x JOIN @N n ON n.K=x.AppNotificationKey;
  DELETE x FROM comm.Event x JOIN @E e ON e.K=x.EventKey;
  DELETE x FROM app.AppNotification x JOIN @N n ON n.K=x.AppNotificationKey;

  DELETE x FROM comm.ThreadRead x WHERE x.LastReadMessageKey IN(SELECT K FROM @M) OR x.ThreadKey IN(SELECT K FROM @T);
  DELETE x FROM comm.Reaction x JOIN @M m ON m.K=x.MessageKey;
  DELETE x FROM comm.Mention x JOIN @M m ON m.K=x.MessageKey;
  DELETE x FROM comm.MessageRevision x JOIN @M m ON m.K=x.MessageKey;
  DELETE x FROM comm.Message x JOIN @M m ON m.K=x.MessageKey;
  DELETE x FROM comm.Thread x JOIN @T t ON t.K=x.ThreadKey WHERE NOT EXISTS(SELECT 1 FROM comm.Message m WHERE m.ThreadKey=x.ThreadKey);

  DELETE x FROM app.DecisionFigure x JOIN @Q q ON q.K=x.DecisionRequestKey;
  DELETE x FROM app.DecisionView x JOIN @Q q ON q.K=x.DecisionRequestKey;
  DELETE x FROM app.DecisionEvent x JOIN @Q q ON q.K=x.DecisionRequestKey;
  DELETE x FROM app.DecisionRequest x JOIN @Q q ON q.K=x.DecisionRequestKey;
  /* A decision that an earlier request still points to stays. */
  INSERT @D SELECT d.DecisionKey FROM app.Decision d JOIN @Sp s ON s.PropertyKey=d.PropertyKey JOIN @Wm w ON w.TableName=N'Decision' AND d.DecisionKey>w.LastKey
   WHERE NOT EXISTS(SELECT 1 FROM app.DecisionRequest q WHERE q.DecisionKey=d.DecisionKey);
  DELETE x FROM app.Decision x JOIN @D d ON d.K=x.DecisionKey;
  UPDATE x SET ActionItemKey=NULL FROM app.Decision x JOIN @A a ON a.K=x.ActionItemKey;

  DELETE x FROM app.ActionComment x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionReportLink x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionDetail x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionParticipant x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionChecklistItem x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionActivity x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionMeasure x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionTeam x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionHandoff x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionRequest x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionTarget x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.Follow x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ActionItem x JOIN @A a ON a.K=x.ActionItemKey;
  DELETE x FROM app.ReviewRecordLine x JOIN @R r ON r.K=x.ReviewRecordKey;
  DELETE x FROM app.ReviewRecordEvent x JOIN @R r ON r.K=x.ReviewRecordKey;
  DELETE x FROM app.ReviewRecordEvidence x JOIN @R r ON r.K=x.ReviewRecordKey;
  DELETE x FROM app.ReviewRecord x JOIN @R r ON r.K=x.ReviewRecordKey;
  DELETE x FROM app.AutomationDraft x JOIN @Sp s ON s.PropertyKey=x.PropertyKey JOIN @Wm w ON w.TableName=N'AutomationDraft' AND x.AutomationDraftKey>w.LastKey;

  /* The season's own work orders and turns go, with anything people attached to those work orders. */
  DECLARE @Wo TABLE(K BIGINT PRIMARY KEY);
  DECLARE @Job TABLE(K BIGINT PRIMARY KEY);
  INSERT @Wo SELECT RowKey FROM app.SimChange WHERE SimRunKey=@RunKey AND TableName=N'FactWorkOrder' AND ChangeCode=N'I';
  INSERT @Job SELECT j.CrewJobKey FROM app.CrewJob j JOIN @Wo w ON w.K=j.WorkOrderKey;
  DELETE x FROM app.PublicationNote x JOIN app.Publication p ON p.PublicationKey=x.PublicationKey JOIN @Job j ON j.K=p.CrewJobKey;
  DELETE x FROM app.Publication x JOIN @Job j ON j.K=x.CrewJobKey;
  UPDATE x SET CrewJobKey=NULL FROM app.FieldCheck x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobMessage x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobVisit x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobCheck x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobLine x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobEvidence x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJobReview x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.CrewJob x JOIN @Job j ON j.K=x.CrewJobKey;
  DELETE x FROM app.WorkOrderTriage x JOIN @Wo w ON w.K=x.WorkOrderKey;
  DELETE x FROM app.VendorQuote x JOIN @Wo w ON w.K=x.WorkOrderKey;
  DELETE x FROM dw.FactWorkOrderEvent x JOIN @Wo w ON w.K=x.WorkOrderKey;
  DELETE x FROM dw.FactWorkOrder x JOIN @Wo w ON w.K=x.WorkOrderKey;
  DELETE x FROM dw.FactUnitTurn x JOIN app.SimChange c ON c.RowKey=x.UnitTurnKey WHERE c.SimRunKey=@RunKey AND c.TableName=N'FactUnitTurn' AND c.ChangeCode=N'I';

  DECLARE @Result NVARCHAR(4)=CASE WHEN EXISTS(SELECT 1 FROM app.SimBaseline b LEFT JOIN app.fnSimTotals(@RunKey) t ON t.TableName=b.TableName
      WHERE b.SimRunKey=@RunKey AND (t.RowTotal IS NULL OR t.RowTotal<>b.RowTotal OR t.ValueTotal<>b.ValueTotal)) THEN N'FAIL' ELSE N'PASS' END;
  UPDATE app.SimRun SET StateCode=N'RESET', ActiveSlot=NULL, ResetAtUtc=COALESCE(@NowUtc,SYSUTCDATETIME()), EndedAtUtc=COALESCE(EndedAtUtc,@NowUtc,SYSUTCDATETIME()), CheckResult=@Result,
    JournalRows=(SELECT COUNT(*) FROM app.SimChange WHERE SimRunKey=@RunKey), ResetMilliseconds=DATEDIFF(MILLISECOND,@Began,SYSUTCDATETIME())
  WHERE SimRunKey=@RunKey;
 COMMIT;
 SELECT CheckResult, JournalRows, ResetMilliseconds FROM app.SimRun WHERE SimRunKey=@RunKey;
END
GO
SET NOEXEC OFF;
GO
