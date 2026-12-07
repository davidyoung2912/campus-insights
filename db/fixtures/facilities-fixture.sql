/*
Campus Insights - MNT-001..004, 006..008, OCC-012 and MKT-001..005 SQL fixture check (db/fixtures/facilities-fixture.sql)

Phase 10. Proves that sem.fnWorkOrderBacklog, sem.fnWorkOrderCompletions, sem.fnUnitTurns, sem.fnTurnCycleDays and sem.fnMarketingChannels return the hand-calculated
counts in docs/kpi-fixtures.md section 14 on a real SQL Server. Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows, the USD
currency, the lead sources and the EXECUTED lease stage), inside the CampusInsights database.

What it does: inserts one fictional property (code FX-F) with its own region, market, university, campus, three units, eight work orders, five unit turns, marketing
spend, prospects, lead events and applications; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so
nothing it inserts is kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06; period 2026-09-07 to 2026-12-06; SLA targets 1, 3, 7, 14 days (critical, high, medium, low); exposure horizon 14 days.
Expect: every Result column says PASS (the last result set is the list; a final summary row says how many FAIL).
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_NAME() <> N'CampusInsights'
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
IF OBJECT_ID(N'sem.fnMarketingChannels',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnMarketingChannels does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07',@To DATE='2026-12-06';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-F') RAISERROR(N'FX-F fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FX-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FX-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FX-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FX-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-F',N'FX-F fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimBuilding(PropertyKey,BuildingCode,BuildingName) VALUES(@p,N'B1',N'Building 1');
 DECLARE @b BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimFloorPlan(PropertyKey,FloorPlanCode,FloorPlanName,BedroomCount,BathroomCount,BedCapacity) VALUES(@p,N'F3',N'Three bed',3,2.0,3);
 DECLARE @fp BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUnit(PropertyKey,BuildingKey,FloorPlanKey,UnitCode,BedCapacity) VALUES(@p,@b,@fp,N'U1',3),(@p,@b,@fp,N'U2',3),(@p,@b,@fp,N'U3',3);

 /* Work orders (docs/kpi-fixtures.md section 14). WO7 is cancelled; WO8 is recorded completed on 2026-12-08, after the as-of date, so it is still open on it. */
 INSERT INTO dw.FactWorkOrder(WorkOrderCode,PropertyKey,OpenedDateKey,CompletedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,ActualCost,Summary)
 SELECT v.Code,@p,o.DateKey,c.DateKey,N'GENERAL',v.Priority,v.Status,100,NULL,N'Fixture work order'
 FROM(VALUES(N'FXW-1','HIGH','OPEN','2026-12-01',NULL),(N'FXW-2','MEDIUM','OPEN','2026-11-20',NULL),(N'FXW-3','LOW','ON_HOLD','2026-12-05',NULL),
            (N'FXW-4','CRITICAL','COMPLETED','2026-11-10','2026-11-11'),(N'FXW-5','MEDIUM','COMPLETED','2026-11-01','2026-11-10'),(N'FXW-6','HIGH','COMPLETED','2026-10-01','2026-10-03'),
            (N'FXW-7','LOW','CANCELLED','2026-11-25',NULL),(N'FXW-8','MEDIUM','COMPLETED','2026-12-03','2026-12-08'))v(Code,Priority,Status,Opened,Completed)
 JOIN dw.DimDate o ON o.DateValue=CONVERT(date,v.Opened) LEFT JOIN dw.DimDate c ON c.DateValue=CONVERT(date,v.Completed);

 /* Unit turns. T1, T2 are ready; T3 is open and late; T4 is open and due within 14 days; T5 is open and not due soon. */
 INSERT INTO dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,ReadyDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
 SELECT v.Code,@p,u.UnitKey,m.DateKey,s.DateKey,r.DateKey,CASE WHEN v.Ready IS NULL THEN N'IN_PROGRESS' ELSE N'READY' END,v.Cost,CONVERT(date,v.Required)
 FROM(VALUES(N'FXT-1','U1','2026-11-01','2026-11-02','2026-11-10',400,'2026-11-14'),(N'FXT-2','U2','2026-11-04','2026-11-05','2026-11-25',600,'2026-11-17'),
            (N'FXT-3','U3','2026-11-19','2026-11-20',NULL,0,'2026-12-01'),(N'FXT-4','U1','2026-11-30','2026-12-01',NULL,0,'2026-12-10'),
            (N'FXT-5','U2','2026-12-04','2026-12-05',NULL,0,'2027-01-15'))v(Code,Unit,MoveOut,Start,Ready,Cost,Required)
 JOIN dw.DimUnit u ON u.PropertyKey=@p AND u.UnitCode=v.Unit
 JOIN dw.DimDate m ON m.DateValue=CONVERT(date,v.MoveOut) JOIN dw.DimDate s ON s.DateValue=CONVERT(date,v.Start) LEFT JOIN dw.DimDate r ON r.DateValue=CONVERT(date,v.Ready);

 /* Marketing: two lead sources, spend inside and outside the period, prospects, inquiry events and applications. */
 DECLARE @s1 BIGINT=(SELECT LeadSourceKey FROM(SELECT LeadSourceKey,ROW_NUMBER() OVER(ORDER BY LeadSourceCode) rn FROM dw.DimLeadSource)x WHERE rn=1);
 DECLARE @s2 BIGINT=(SELECT LeadSourceKey FROM(SELECT LeadSourceKey,ROW_NUMBER() OVER(ORDER BY LeadSourceCode) rn FROM dw.DimLeadSource)x WHERE rn=2);
 DECLARE @code1 NVARCHAR(30)=(SELECT LeadSourceCode FROM dw.DimLeadSource WHERE LeadSourceKey=@s1);
 DECLARE @code2 NVARCHAR(30)=(SELECT LeadSourceCode FROM dw.DimLeadSource WHERE LeadSourceKey=@s2);
 INSERT INTO dw.FactMarketingSpend(PropertyKey,LeadSourceKey,SpendDateKey,CampaignCode,SpendAmount,CurrencyId)
 SELECT @p,v.Src,d.DateKey,N'FX-CAMP',v.Amount,@cur
 FROM(VALUES(@s1,'2026-10-31',600),(@s1,'2026-11-30',400),(@s1,'2026-08-31',999),(@s2,'2026-11-30',200))v(Src,SpendDate,Amount) JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.SpendDate);
 INSERT INTO dw.FactProspect(ProspectCode,PropertyKey,LeadSourceKey,FirstInquiryDateKey,ProspectStatusCode,SyntheticCohortCode)
 SELECT v.Code,@p,v.Src,d.DateKey,N'ACTIVE',N'FX'
 FROM(VALUES(N'FXP-1',@s1,'2026-10-05'),(N'FXP-2',@s1,'2026-10-06'),(N'FXP-3',@s1,'2026-10-07'),(N'FXP-4',@s1,'2026-10-08'),(N'FXP-5',@s2,'2026-11-02'),(N'FXP-6',@s2,'2026-11-03'),
            (N'FXP-7',@s1,'2026-08-01'))v(Code,Src,Inquiry) JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Inquiry);
 INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode)
 SELECT pr.ProspectKey,@p,d.DateKey,v.EventType
 FROM(VALUES(N'FXP-1','WEB_INQUIRY','2026-10-05'),(N'FXP-1','PHONE_INQUIRY','2026-10-06'),(N'FXP-1','FOLLOW_UP','2026-10-07'),(N'FXP-2','WEB_INQUIRY','2026-10-06'),
            (N'FXP-3','WEB_INQUIRY','2026-10-07'),(N'FXP-4','PHONE_INQUIRY','2026-10-08'),(N'FXP-5','WEB_INQUIRY','2026-11-02'),(N'FXP-6','WEB_INQUIRY','2026-11-03'))v(Code,EventType,EventDate)
 JOIN dw.FactProspect pr ON pr.ProspectCode=v.Code JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.EventDate);
 INSERT INTO dw.FactApplication(ApplicationCode,ProspectKey,PropertyKey,CreatedDateKey,CurrentStageCode,ApplicationStatusCode)
 SELECT v.Code,pr.ProspectKey,@p,d.DateKey,N'SUBMITTED',N'ACTIVE'
 FROM(VALUES(N'FXA-1',N'FXP-1','2026-10-10'),(N'FXA-2',N'FXP-2','2026-10-11'),(N'FXA-3',N'FXP-3','2026-10-12'),(N'FXA-4',N'FXP-5','2026-11-10'))v(Code,Prospect,Created)
 JOIN dw.FactProspect pr ON pr.ProspectCode=v.Prospect JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.Created);
 INSERT INTO dw.FactApplicationStageEvent(ApplicationKey,ProspectKey,PropertyKey,LeaseStageKey,EventDateKey,EventAtUtc,OutcomeCode)
 SELECT a.ApplicationKey,a.ProspectKey,@p,st.LeaseStageKey,d.DateKey,CAST(CONVERT(date,v.EventDate) AS DATETIME2(3)),N'EXECUTED'
 FROM(VALUES(N'FXA-1','2026-10-25'),(N'FXA-2','2026-10-26'),(N'FXA-4','2026-11-20'))v(App,EventDate)
 JOIN dw.FactApplication a ON a.ApplicationCode=v.App JOIN dw.DimLeaseStage st ON st.StageCode=N'EXECUTED' JOIN dw.DimDate d ON d.DateValue=CONVERT(date,v.EventDate);

 /* MNT-001..003 backlog and age. */
 DECLARE @bl TABLE(Pri NVARCHAR(20),Open_ INT,Age INT,Overdue INT,A1 INT,A2 INT,A3 INT,A4 INT,Hold INT);
 INSERT INTO @bl SELECT PriorityCode,OpenCount,TotalAgeDays,OverdueCount,Age0To7,Age8To14,Age15To30,Age31Plus,OnHoldCount FROM sem.fnWorkOrderBacklog(@AsOf,1,3,7,14) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-001 open work orders (WO1, 2, 3 and 8; WO7 cancelled)',4,SUM(Open_),N'' FROM @bl;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-002 backlog age sum (5+16+1+3)',25,SUM(Age),N'' FROM @bl;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-002 average age (25/4)',6.25,CAST(1.0*SUM(Age)/NULLIF(SUM(Open_),0) AS DECIMAL(19,6)),N'' FROM @bl;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Open work orders past target (WO1 age 5 > 3, WO2 age 16 > 7)',2,SUM(Overdue),N'' FROM @bl;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Age buckets 0-7 / 8-14 / 15-30 / 31+ = 3 / 0 / 1 / 0',3010,SUM(A1)*1000+SUM(A2)*100+SUM(A3)*10+SUM(A4),N'' FROM @bl;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'On hold',1,SUM(Hold),N'' FROM @bl;

 /* MNT-003, 004 completions. */
 DECLARE @cp TABLE(Pri NVARCHAR(20),Done INT,OnTime INT,Days INT);
 INSERT INTO @cp SELECT PriorityCode,CompletedCount,OnTimeCount,TotalResolutionDays FROM sem.fnWorkOrderCompletions(@From,@To,@AsOf,1,3,7,14) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Completed in period (WO4, 5, 6; WO8 completes after the as-of date)',3,SUM(Done),N'' FROM @cp;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-003 SLA compliance (2 of 3)',0.666667,CAST(1.0*SUM(OnTime)/NULLIF(SUM(Done),0) AS DECIMAL(19,6)),N'' FROM @cp;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-004 average resolution days (12/3)',4,CAST(1.0*SUM(Days)/NULLIF(SUM(Done),0) AS DECIMAL(19,6)),N'' FROM @cp;

 /* MNT-006..008 and OCC-012 turns. */
 DECLARE @t TABLE(Ready INT,Cycle INT,OnTime INT,Cost DECIMAL(19,4),Open_ INT,OpenBeds INT,Late INT,LateBeds INT,Soon INT,SoonBeds INT);
 INSERT INTO @t SELECT ReadyTurns,TotalCycleDays,ReadyOnTime,TotalTurnCost,OpenTurns,OpenTurnBeds,OverdueOpenTurns,OverdueOpenBeds,DueSoonTurns,DueSoonBeds FROM sem.fnUnitTurns(@From,@To,@AsOf,14) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-006 turn cycle time (28/2 days)',14,CAST(1.0*Cycle/NULLIF(Ready,0) AS DECIMAL(19,6)),N'' FROM @t;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-007 turn cost per unit (1000/2)',500,CAST(Cost/NULLIF(Ready,0) AS DECIMAL(19,6)),N'' FROM @t;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MNT-008 ready-by-date rate (1 of 2)',0.5,CAST(1.0*OnTime/NULLIF(Ready,0) AS DECIMAL(19,6)),N'' FROM @t;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Open turns and beds (T3, T4, T5: 3 units, 9 beds)',309,Open_*100+OpenBeds,N'' FROM @t;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OCC-012 exposure: late 1 unit 3 beds, due soon 1 unit 3 beds',1313,Late*1000+LateBeds*100+Soon*10+SoonBeds,N'' FROM @t;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Turn cycle rows (one per ready turn: 8 and 20 days)',28,SUM(Days),N'' FROM sem.fnTurnCycleDays(@From,@To,@AsOf) WHERE PropertyKey=@p;

 /* MKT-001..005 channels. */
 DECLARE @m TABLE(Src NVARCHAR(30),Spend DECIMAL(19,4),Prospects INT,Events INT,Apps INT,Leases INT);
 INSERT INTO @m SELECT LeadSourceCode,Spend,Prospects,InquiryEvents,Applications,Leases FROM sem.fnMarketingChannels(@From,@To,@AsOf) WHERE PropertyKey=@p;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MKT-001 spend, source 1 (600+400; 999 is outside the period)',1000,Spend,N'' FROM @m WHERE Src=@code1;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MKT-001 spend, source 2',200,Spend,N'' FROM @m WHERE Src=@code2;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Source 1 prospects / events / applications / leases = 4 / 5 / 3 / 2',4532,Prospects*1000+Events*100+Apps*10+Leases,N'' FROM @m WHERE Src=@code1;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Source 2 prospects / events / applications / leases = 2 / 2 / 1 / 1',2211,Prospects*1000+Events*100+Apps*10+Leases,N'' FROM @m WHERE Src=@code2;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MKT-002 cost per lead, overall (1200/6)',200,CAST(SUM(Spend)/NULLIF(SUM(Prospects),0) AS DECIMAL(19,6)),N'' FROM @m;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'MKT-004 cost per executed lease, overall (1200/3)',400,CAST(SUM(Spend)/NULLIF(SUM(Leases),0) AS DECIMAL(19,6)),N'' FROM @m;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'A source with no spend and no outcomes still returns a row with zeros (a third source)',0,COALESCE(MAX(Spend),0),N'' FROM @m WHERE Src NOT IN(@code1,@code2);

 ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 INSERT INTO @R(CheckName,Expected,Actual,Result) VALUES(N'SCRIPT ERROR: '+ERROR_MESSAGE(),0,1,N'FAIL');
END CATCH;

UPDATE @R SET Result=CASE WHEN Result=N'FAIL' THEN N'FAIL' WHEN (Expected IS NULL AND Actual IS NULL) OR Expected=Actual THEN N'PASS' ELSE N'FAIL' END;
SELECT Seq,CheckName,Expected,Actual,Result FROM @R ORDER BY Seq;
SELECT N'SUMMARY' CheckName,COUNT(*) Checks,SUM(CASE WHEN Result=N'PASS' THEN 1 ELSE 0 END) Passed,SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END) Failed,
 CASE WHEN SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM @R;
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-F') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
