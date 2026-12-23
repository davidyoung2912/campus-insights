/*
Campus Insights - DataScope variety, planted stories and history (db/seed/126-datascope-stories.sql), DataScope DS0D.
Run after db/01-schema.sql and seeds 01 to 125. First re-deals attributes of existing base rows (within property and month) and plants the stories of
docs/datascope-plan.md section 3.10, then adds history for the later datasets. Fictional data; all shares and volumes are untuned starting values.
One atomic transaction. Each part skips itself when already loaded.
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
/* DS0D: variety and planted stories (docs/datascope-plan.md 3.10). Only attributes of existing base rows move, and only on rows no open-work, loss or
   contact record depends on: completed work orders, inquiries before June 2026 (status, reply time), lead source at garden properties, and unit of ready turns.
   Property and month totals do not change. Deterministic: choices come from a hash of the row's business code. All shares are untuned starting values. */
IF NOT EXISTS(SELECT 1 FROM dw.DimVendor WHERE VendorCode=N'VEN-041')
BEGIN
 INSERT INTO dw.DimVendor(VendorCode,VendorName,VendorCategoryCode) VALUES(N'VEN-041',N'Cedarline Plumbing Partners',N'MAINTENANCE');

 /* Completed base work orders that nothing else points at. */
 CREATE TABLE #dsv_wo(WorkOrderKey BIGINT NOT NULL PRIMARY KEY,Code NVARCHAR(50) NOT NULL,PropertyCode NVARCHAR(30) NOT NULL,PropertyTypeCode NVARCHAR(40) NOT NULL,
  OpenMonthNo INT NOT NULL,Days INT NOT NULL,Cat NVARCHAR(40) NOT NULL,HC INT NOT NULL,HV INT NOT NULL,HP INT NOT NULL);
 INSERT INTO #dsv_wo(WorkOrderKey,Code,PropertyCode,PropertyTypeCode,OpenMonthNo,Days,Cat,HC,HV,HP)
 SELECT w.WorkOrderKey,w.WorkOrderCode,p.PropertyCode,p.PropertyTypeCode,od.MonthNumber,DATEDIFF(DAY,od.DateValue,cd.DateValue),w.CategoryCode,
  CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(w.WorkOrderCode,N'c')),1,3))%100,CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(w.WorkOrderCode,N'v')),1,3))%100,CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(w.WorkOrderCode,N'p')),1,3))%100
 FROM dw.FactWorkOrder w JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey
 JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
 WHERE w.StatusCode=N'COMPLETED' AND w.WorkOrderCode BETWEEN N'WO-000001' AND N'WO-009000'
  AND NOT EXISTS(SELECT 1 FROM app.CrewJob x WHERE x.WorkOrderKey=w.WorkOrderKey)
  AND NOT EXISTS(SELECT 1 FROM app.WorkOrderTriage x WHERE x.WorkOrderKey=w.WorkOrderKey)
  AND NOT EXISTS(SELECT 1 FROM app.VendorQuote x WHERE x.WorkOrderKey=w.WorkOrderKey);

 /* Trade mix by kind of property and season. */
 UPDATE #dsv_wo SET Cat=CASE
   WHEN PropertyCode=N'C-003' AND Cat<>N'HVAC' AND HC<15 THEN N'PLUMBING'
   WHEN OpenMonthNo BETWEEN 5 AND 8 AND Cat IN(N'APPLIANCE',N'ELECTRICAL') AND HC<20 THEN N'PAINTING'
   WHEN PropertyTypeCode LIKE N'GARDEN%' AND Cat IN(N'ELECTRICAL',N'APPLIANCE') AND HC BETWEEN 20 AND 39 THEN N'PLUMBING'
   WHEN PropertyTypeCode IN(N'HIGH_RISE',N'URBAN_MID_RISE',N'MID_RISE') AND Cat IN(N'GENERAL',N'PAINTING') AND HC BETWEEN 20 AND 44 THEN CASE WHEN HC<32 THEN N'ELECTRICAL' ELSE N'APPLIANCE' END
   ELSE Cat END;

 /* Priority by trade and season (Riverbend leans urgent), and more than one vendor per trade. */
 UPDATE w SET CategoryCode=t.Cat,
   Summary=CASE t.Cat WHEN N'PLUMBING' THEN N'Plumbing service request' WHEN N'HVAC' THEN N'HVAC inspection / repair' WHEN N'ELECTRICAL' THEN N'Electrical service request'
     WHEN N'APPLIANCE' THEN N'Appliance repair' WHEN N'GENERAL' THEN N'General maintenance' ELSE N'Interior touch-up' END,
   PriorityCode=CASE WHEN x.H<k.Crit THEN N'CRITICAL' WHEN x.H<k.High THEN N'HIGH' WHEN x.H<k.Med THEN N'MEDIUM' ELSE N'LOW' END,
   VendorKey=v.VendorKey
 FROM dw.FactWorkOrder w JOIN #dsv_wo t ON t.WorkOrderKey=w.WorkOrderKey
 CROSS APPLY(SELECT CASE WHEN t.PropertyCode=N'C-003' THEN t.HP*7/10 ELSE t.HP END H)x
 CROSS APPLY(SELECT CASE WHEN t.Cat=N'HVAC' AND t.OpenMonthNo IN(6,7,8,12,1) THEN 8 WHEN t.Cat=N'HVAC' THEN 2 WHEN t.Cat=N'PLUMBING' THEN 10 WHEN t.Cat=N'ELECTRICAL' THEN 5 ELSE 0 END Crit,
   CASE WHEN t.Cat=N'HVAC' AND t.OpenMonthNo IN(6,7,8,12,1) THEN 45 WHEN t.Cat=N'HVAC' THEN 25 WHEN t.Cat=N'PLUMBING' THEN 45 WHEN t.Cat=N'ELECTRICAL' THEN 35 WHEN t.Cat=N'APPLIANCE' THEN 15 WHEN t.Cat=N'GENERAL' THEN 10 ELSE 3 END High,
   CASE WHEN t.Cat IN(N'PLUMBING') THEN 80 WHEN t.Cat=N'HVAC' AND t.OpenMonthNo IN(6,7,8,12,1) THEN 80 WHEN t.Cat=N'HVAC' THEN 60 WHEN t.Cat=N'ELECTRICAL' THEN 75 WHEN t.Cat=N'APPLIANCE' THEN 70 WHEN t.Cat=N'GENERAL' THEN 40 ELSE 20 END Med)k
 JOIN dw.DimVendor v ON v.VendorCode=CASE t.Cat
   WHEN N'HVAC' THEN CASE WHEN t.HV<60 THEN N'VEN-002' WHEN t.HV<85 THEN N'VEN-007' ELSE N'VEN-013' END
   WHEN N'PLUMBING' THEN CASE WHEN t.HV<50 THEN N'VEN-001' WHEN t.HV<70 THEN N'VEN-006' WHEN t.HV<80 THEN N'VEN-012' ELSE N'VEN-041' END
   WHEN N'ELECTRICAL' THEN CASE WHEN t.HV<45 THEN N'VEN-001' WHEN t.HV<80 THEN N'VEN-005' ELSE N'VEN-012' END
   WHEN N'APPLIANCE' THEN CASE WHEN t.HV<60 THEN N'VEN-001' WHEN t.HV<80 THEN N'VEN-006' ELSE N'VEN-041' END
   WHEN N'PAINTING' THEN CASE WHEN t.HV<75 THEN N'VEN-004' ELSE N'VEN-009' END
   ELSE CASE WHEN t.HV<45 THEN N'VEN-004' WHEN t.HV<75 THEN N'VEN-005' WHEN t.HV<90 THEN N'VEN-003' ELSE N'VEN-009' END END;

 /* Story: Cedarline is slow only on plumbing at Northgate (C-002) and Copperfield (S-004). No date moves: it is given the longest plumbing jobs there. */
 ;WITH R AS(SELECT WorkOrderKey,PERCENT_RANK() OVER(PARTITION BY PropertyCode ORDER BY Days DESC,Code) Pos FROM #dsv_wo WHERE Cat=N'PLUMBING' AND PropertyCode IN(N'C-002',N'S-004'))
 UPDATE w SET VendorKey=v.VendorKey FROM dw.FactWorkOrder w JOIN R ON R.WorkOrderKey=w.WorkOrderKey
 JOIN dw.DimVendor v ON v.VendorCode=CASE WHEN R.Pos<0.35 THEN N'VEN-041' ELSE N'VEN-001' END;
 DROP TABLE #dsv_wo;

 /* Story: at garden properties the listing marketplace brings many inquiries and few leases. Source labels move within a property and month. */
 ;WITH P AS(SELECT fp.ProspectKey,ls.LeadSourceCode,CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(fp.ProspectCode,N's')),1,3))%100 H,
   CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement l WHERE l.ProspectKey=fp.ProspectKey) OR EXISTS(SELECT 1 FROM dw.FactApplication a WHERE a.ProspectKey=fp.ProspectKey AND a.ApplicationStatusCode=N'APPROVED') THEN 1 ELSE 0 END Won,
   CASE WHEN EXISTS(SELECT 1 FROM dw.FactApplication a WHERE a.ProspectKey=fp.ProspectKey) THEN 1 ELSE 0 END Applied
  FROM dw.FactProspect fp JOIN dw.DimProperty p ON p.PropertyKey=fp.PropertyKey JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=fp.LeadSourceKey
  WHERE p.PropertyTypeCode=N'GARDEN' AND fp.ProspectCode BETWEEN N'PR-000001' AND N'PR-030000'),
 C AS(SELECT ProspectKey,CASE WHEN LeadSourceCode=N'LISTING' AND Won=1 AND H<70 THEN N'ORGANIC'
   WHEN Won=0 AND Applied=0 AND LeadSourceCode IN(N'ORGANIC',N'PAID_SEARCH',N'WALK_IN') AND H<60 THEN N'LISTING'
   WHEN Won=0 AND Applied=0 AND LeadSourceCode=N'UNIVERSITY' AND H<30 THEN N'LISTING' END NewCode FROM P)
 UPDATE fp SET LeadSourceKey=ls.LeadSourceKey FROM dw.FactProspect fp JOIN C ON C.ProspectKey=fp.ProspectKey JOIN dw.DimLeadSource ls ON ls.LeadSourceCode=C.NewCode;

 /* Prospect status follows what happened and where the lead came from. Inquiries from June 2026 keep theirs: lead losses and contacts were built from it. */
 UPDATE fp SET ProspectStatusCode=CASE
   WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement l WHERE l.ProspectKey=fp.ProspectKey) THEN N'APPLICATION'
   WHEN EXISTS(SELECT 1 FROM dw.FactApplication a WHERE a.ProspectKey=fp.ProspectKey) THEN CASE WHEN x.H<20 THEN N'LOST' ELSE N'APPLICATION' END
   WHEN x.H<k.Lost THEN N'LOST' WHEN x.H<k.Lost+k.Qual THEN N'QUALIFIED' ELSE N'ACTIVE' END
 FROM dw.FactProspect fp JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=fp.LeadSourceKey JOIN dw.DimDate d ON d.DateKey=fp.FirstInquiryDateKey
 CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(fp.ProspectCode,N't')),1,3))%100 H)x
 CROSS APPLY(SELECT CASE ls.LeadSourceCode WHEN N'LISTING' THEN 45 WHEN N'PAID_SEARCH' THEN 35 WHEN N'ORGANIC' THEN 22 WHEN N'WALK_IN' THEN 18 WHEN N'UNIVERSITY' THEN 10 ELSE 6 END Lost,
   CASE ls.LeadSourceCode WHEN N'REFERRAL' THEN 40 WHEN N'UNIVERSITY' THEN 32 ELSE 15 END Qual)k
 WHERE d.DateValue<'20260601' AND fp.ProspectCode BETWEEN N'PR-000001' AND N'PR-030000';

 /* Reply time by source: the same minutes within each property and month, handed out so referrals are answered first and listings last. */
 ;WITH E AS(SELECT e.LeadEventKey,e.PropertyKey,d.MonthStartDate,e.ResponseMinutes,
   CASE ls.LeadSourceCode WHEN N'REFERRAL' THEN 0 WHEN N'UNIVERSITY' THEN 20 WHEN N'WALK_IN' THEN 30 WHEN N'ORGANIC' THEN 45 WHEN N'PAID_SEARCH' THEN 60 ELSE 90 END
     +CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(e.LeadEventKey,N'r')),1,3))%80 Score
  FROM dw.FactLeadEvent e JOIN dw.FactProspect fp ON fp.ProspectKey=e.ProspectKey JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=fp.LeadSourceKey JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
  WHERE e.ResponseMinutes IS NOT NULL AND d.DateValue<'20260601'),
 V AS(SELECT PropertyKey,MonthStartDate,ResponseMinutes,ROW_NUMBER() OVER(PARTITION BY PropertyKey,MonthStartDate ORDER BY ResponseMinutes,LeadEventKey) rn FROM E),
 S AS(SELECT LeadEventKey,PropertyKey,MonthStartDate,ROW_NUMBER() OVER(PARTITION BY PropertyKey,MonthStartDate ORDER BY Score,LeadEventKey) rn FROM E)
 SELECT S.LeadEventKey,V.ResponseMinutes INTO #dsv_reply FROM S JOIN V ON V.PropertyKey=S.PropertyKey AND V.MonthStartDate=S.MonthStartDate AND V.rn=S.rn;
 UPDATE e SET ResponseMinutes=r.ResponseMinutes FROM dw.FactLeadEvent e JOIN #dsv_reply r ON r.LeadEventKey=e.LeadEventKey;
 DROP TABLE #dsv_reply;

 /* Story: late turns sit mainly on four-bedroom units (FP-4). Within a property and move-out month the same units are re-dealt, longest turns to FP-4 first. */
 SELECT t.UnitTurnKey,t.PropertyKey,d.MonthStartDate,t.UnitKey,
   ROW_NUMBER() OVER(PARTITION BY t.PropertyKey,d.MonthStartDate ORDER BY DATEDIFF(DAY,d.DateValue,r.DateValue)*3+CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(t.TurnCode,N'd')),1,3))%4 DESC,t.TurnCode) TurnNo,
   ROW_NUMBER() OVER(PARTITION BY t.PropertyKey,d.MonthStartDate ORDER BY CASE WHEN f.FloorPlanCode=N'FP-4' THEN 0 ELSE 1 END,u.UnitCode,t.TurnCode) UnitNo
 INTO #dsv_turn
 FROM dw.FactUnitTurn t JOIN dw.DimDate d ON d.DateKey=t.MoveOutDateKey JOIN dw.DimDate r ON r.DateKey=t.ReadyDateKey
 JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimFloorPlan f ON f.FloorPlanKey=u.FloorPlanKey
 WHERE t.TurnStatusCode=N'READY' AND t.TurnCode BETWEEN N'TURN-000001' AND N'TURN-003000';
 UPDATE t SET UnitKey=u.UnitKey FROM dw.FactUnitTurn t JOIN #dsv_turn a ON a.UnitTurnKey=t.UnitTurnKey
 JOIN #dsv_turn u ON u.PropertyKey=a.PropertyKey AND u.MonthStartDate=a.MonthStartDate AND u.UnitNo=a.TurnNo;
 DROP TABLE #dsv_turn;
END;
;
/* DataScope volume (DS4, DS6, DS10-DS12): history and depth for the later datasets. Everything is fictional and dated on or before 30 September 2026, and most of it
   before 1 December 2025, so trailing twelve-month figures at the demonstration date keep their values. Counts and amounts are untuned starting values. */
IF NOT EXISTS(SELECT 1 FROM dw.FactSafetyInspection WHERE InspectionCode LIKE N'INSP-DSA-%')
BEGIN
 /* Each property with its first month of ledger activity: no history is written before a property was trading. */
 SELECT p.PropertyKey,p.PropertyCode,p.TotalBedCapacity Beds,p.CurrencyId,MIN(d.MonthStartDate) OpenMonth,
        CONVERT(int,ROW_NUMBER() OVER(ORDER BY p.PropertyKey)) Seq
 INTO #dsa_prop
 FROM dw.DimProperty p JOIN dw.FactFinancialTransaction t ON t.PropertyKey=p.PropertyKey JOIN dw.DimDate d ON d.DateKey=t.AccountingDateKey
 GROUP BY p.PropertyKey,p.PropertyCode,p.TotalBedCapacity,p.CurrencyId;
 SELECT TOP(600) CONVERT(int,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))) n INTO #dsa_n FROM sys.all_columns a CROSS JOIN sys.all_columns b;
 SELECT CONVERT(date,DATEADD(MONTH,n.n-1,CONVERT(date,'20240101'))) MonthStart INTO #dsa_month FROM #dsa_n n WHERE n.n<=35; /* 2024-01 to 2026-11 */

 /* RECEIVABLE ageing history, January 2024 to November 2025: each property's March 2026 buckets, moved by season, a slow trend and a small fixed variation. */
 INSERT INTO dw.FactReceivableSnapshot(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode,OpenBalance,PastDueBalance,CurrencyId,IsSynthetic)
 SELECT b.PropertyKey,b.LegalEntityKey,d.DateKey,b.AgingBucketCode,x.Amount,CASE WHEN b.AgingBucketCode=N'CURRENT' THEN 0 ELSE x.Amount END,b.CurrencyId,1
 FROM dw.FactReceivableSnapshot b JOIN dw.DimDate bd ON bd.DateKey=b.SnapshotDateKey AND bd.DateValue='20260301'
 JOIN #dsa_prop p ON p.PropertyKey=b.PropertyKey
 JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20251201'
 JOIN dw.DimDate d ON d.DateValue=m.MonthStart
 CROSS APPLY(SELECT CONVERT(decimal(19,4),b.OpenBalance*(0.90+DATEDIFF(MONTH,'20240101',m.MonthStart)*0.004)
     *CASE WHEN b.AgingBucketCode=N'CURRENT' THEN 1.0 WHEN MONTH(m.MonthStart) IN(9,10,11) THEN 1.3 WHEN MONTH(m.MonthStart) IN(1,2) THEN 1.15 ELSE 1.0 END
     *(1.0+((p.Seq*7+MONTH(m.MonthStart)*5+YEAR(m.MonthStart)+LEN(b.AgingBucketCode))%9-4)*0.02)) Amount)x;

 /* RESIDENT SURVEY history, January 2024 to November 2025. */
 INSERT INTO dw.FactResidentSurvey(PropertyKey,MonthStartDate,ResponseCount,ScoreSum,ServiceRatingCount,ServiceRatingSum)
 SELECT p.PropertyKey,m.MonthStart,r.Responses,r.Responses*s.Score,r.Responses/2,r.Responses/2*s.Rating10/10
 FROM #dsa_prop p JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20251201'
 CROSS APPLY(SELECT CONVERT(int,p.Beds/14) Responses)r
 CROSS APPLY(SELECT 71+(p.Seq*7+MONTH(m.MonthStart)+YEAR(m.MonthStart))%11 Score,38+(p.Seq+MONTH(m.MonthStart))%6 Rating10)s;

 /* RESIDENT SERVICE REQUESTS, January 2024 to October 2025, at the same rate as the later months (about one for every 42 beds a month). Copperfield House is slow from 2025. */
 ;WITH R AS(SELECT p.PropertyKey,p.PropertyCode,m.MonthStart,n.n,CONVERT(bigint,p.Seq*997+DATEDIFF(MONTH,'20240101',m.MonthStart)*389+n.n*131) h
            FROM #dsa_prop p JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20251101'
            JOIN #dsa_n n ON n.n<=p.Beds/42+(MONTH(m.MonthStart)%3)),
 S AS(SELECT R.PropertyKey,R.PropertyCode,R.MonthStart,R.n,R.h,CHOOSE(1+CONVERT(int,R.h%9),N'MAINTENANCE',N'MAINTENANCE',N'MAINTENANCE',N'BILLING',N'ACCESS',N'NOISE',N'PACKAGE',N'INTERNET',N'OTHER') Topic,
             DATEADD(MINUTE,CONVERT(int,(8+(R.h%13))*60+((R.h*7)%60)),CONVERT(datetime2(0),DATEADD(DAY,CONVERT(int,(R.h*11)%28),R.MonthStart))) Opened,
             CONVERT(int,(15+(R.h*29)%600)*CASE WHEN R.PropertyCode=N'S-004' AND R.MonthStart>='20250101' THEN 4 ELSE 1 END) Reply FROM R AS R)
 INSERT INTO dw.FactServiceRequest(RequestCode,PropertyKey,TopicCode,ChannelCode,OpenedAtUtc,FirstReplyAtUtc,ClosedAtUtc,OutcomeCode)
 SELECT N'SRH-'+S.PropertyCode+N'-'+CONVERT(nvarchar(6),S.MonthStart,112)+N'-'+CONVERT(nvarchar(4),S.n),S.PropertyKey,S.Topic,CHOOSE(1+CONVERT(int,(S.h*3)%4),N'APP',N'APP',N'DESK',N'PHONE'),S.Opened,
        CASE WHEN S.h%23=0 THEN NULL ELSE DATEADD(MINUTE,S.Reply,S.Opened) END,
        DATEADD(MINUTE,S.Reply+60+CONVERT(int,(S.h*13)%4000),S.Opened),
        CASE WHEN S.h%23=0 THEN N'NO_REPLY' WHEN S.Topic=N'MAINTENANCE' THEN N'WORK_ORDER' WHEN S.h%17=0 THEN N'ESCALATED' ELSE N'ANSWERED' END
 FROM S;

 /* STAFFING WEEKS by role, 66 Mondays from 2 June 2025 to 31 August 2026, ahead of the 12 weeks already loaded. Riverbend's maintenance vacancies start in April 2026. */
 INSERT INTO dw.FactStaffWeek(PropertyKey,RoleCode,WeekStartDate,ScheduledHours,OvertimeHours,WorkItems)
 SELECT s.PropertyKey,s.RoleCode,w.WeekStart,v.Fte*40,
        CONVERT(decimal(9,2),v.Fte*(1+(p.Seq+n.n)%3)+CASE WHEN v.Fte<s.BudgetedFte THEN 14 ELSE 0 END+CASE WHEN MONTH(w.WeekStart)=8 THEN v.Fte*2 ELSE 0 END),
        CONVERT(int,s.BudgetedFte*(9+(p.Seq*3+n.n)%6)+CASE WHEN MONTH(w.WeekStart) IN(8,9) THEN s.BudgetedFte*4 ELSE 0 END)
 FROM dw.FactStaffPosition s JOIN #dsa_prop p ON p.PropertyKey=s.PropertyKey
 JOIN #dsa_n n ON n.n<=66
 CROSS APPLY(SELECT DATEADD(WEEK,n.n-1,CONVERT(date,'20250602')) WeekStart)w
 CROSS APPLY(SELECT CASE WHEN w.WeekStart<'20260401' THEN s.BudgetedFte ELSE s.FilledFte END Fte)v
 WHERE w.WeekStart>=p.OpenMonth;

 /* SAFETY history, coded only: incidents January 2024 to November 2025 and quarterly inspections of 2024 and early 2025 to October 2025, all completed. */
 INSERT INTO dw.FactSafetyIncident(IncidentCode,PropertyKey,IncidentDate,CategoryCode,SeverityCode)
 SELECT N'INC-DSA-'+p.PropertyCode+N'-'+CONVERT(nvarchar(6),m.MonthStart,112)+N'-'+CONVERT(nvarchar(2),n.n),p.PropertyKey,DATEADD(DAY,(p.Seq*11+n.n*9+MONTH(m.MonthStart)*5)%28,m.MonthStart),
        CHOOSE(1+(p.Seq+n.n+MONTH(m.MonthStart))%5,N'SLIP_TRIP',N'WATER_LEAK',N'ACCESS',N'FIRE_ALARM',N'PROPERTY_DAMAGE'),
        CASE WHEN (p.Seq*7+n.n+MONTH(m.MonthStart))%19=0 THEN N'HIGH' WHEN (p.Seq+n.n+MONTH(m.MonthStart))%4=0 THEN N'MEDIUM' ELSE N'LOW' END
 FROM #dsa_prop p JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20251201'
 JOIN #dsa_n n ON n.n<=(p.Seq+MONTH(m.MonthStart))%2+CASE WHEN p.PropertyCode=N'C-003' THEN 1 ELSE 0 END+CASE WHEN p.Beds>=700 THEN 1 ELSE 0 END;
 INSERT INTO dw.FactSafetyInspection(InspectionCode,PropertyKey,InspectionTypeCode,DueDate,CompletedDate,ResultCode)
 SELECT N'INSP-DSA-'+p.PropertyCode+N'-'+t.TypeCode+N'-'+CONVERT(nvarchar(6),x.DueDate,112),p.PropertyKey,t.TypeCode,x.DueDate,
        DATEADD(DAY,-((p.Seq+t.Seq+MONTH(x.DueDate))%6),x.DueDate),CASE WHEN (p.Seq*3+t.Seq+n.n)%13=0 THEN N'FAIL' ELSE N'PASS' END
 FROM #dsa_prop p CROSS JOIN(VALUES(1,N'FIRE_SYSTEM'),(2,N'ELEVATOR'),(3,N'LIFE_SAFETY_WALK'))t(Seq,TypeCode)
 JOIN #dsa_n n ON n.n<=8
 CROSS APPLY(SELECT DATEADD(MONTH,(n.n-1)*3,CONVERT(date,'20240115')) DueDate)x
 WHERE x.DueDate>=p.OpenMonth;

 /* WORK ORDERS, 1 January to 14 June 2024 (before the first order already loaded), all completed, at each property's 2025 monthly rate and by the same trade and vendor rules. */
 SELECT w.PropertyKey,CONVERT(int,ROUND(COUNT(*)/12.0,0)) PerMonth INTO #dsa_rate
 FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.OpenedDateKey WHERE d.DateValue BETWEEN '20250101' AND '20251231' GROUP BY w.PropertyKey;
 SELECT PropertyKey,UnitKey,CONVERT(int,ROW_NUMBER() OVER(PARTITION BY PropertyKey ORDER BY UnitKey)) Rn,CONVERT(int,COUNT(*) OVER(PARTITION BY PropertyKey)) Units INTO #dsa_unit FROM dw.DimUnit;
 ;WITH R AS(SELECT p.PropertyKey,m.MonthStart,n.n,CONVERT(int,p.Seq*1009+MONTH(m.MonthStart)*211+n.n*37) h
            FROM #dsa_prop p JOIN #dsa_rate r ON r.PropertyKey=p.PropertyKey
            JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20240701'
            JOIN #dsa_n n ON n.n<=CASE WHEN m.MonthStart='20240601' THEN r.PerMonth/2 ELSE r.PerMonth END),
 C AS(SELECT R.PropertyKey,R.MonthStart,R.n,R.h,o.Opened,CONVERT(int,ROW_NUMBER() OVER(ORDER BY R.PropertyKey,R.MonthStart,R.n)) Seq,
             CASE WHEN MONTH(R.MonthStart) IN(1,6) AND R.h%3=0 THEN N'HVAC' ELSE CHOOSE(1+R.h%6,N'PLUMBING',N'HVAC',N'ELECTRICAL',N'APPLIANCE',N'GENERAL',N'PAINTING') END Cat
      FROM R AS R CROSS APPLY(SELECT DATEADD(DAY,R.h%CASE WHEN R.MonthStart='20240601' THEN 14 ELSE 28 END,R.MonthStart) Opened)o)
 INSERT INTO dw.FactWorkOrder(WorkOrderCode,PropertyKey,UnitKey,BedKey,VendorKey,OpenedDateKey,CompletedDateKey,CategoryCode,PriorityCode,StatusCode,EstimatedCost,ActualCost,Summary)
 SELECT N'WO-DSA-'+RIGHT(N'000000'+CONVERT(nvarchar(6),C.Seq),6),C.PropertyKey,u.UnitKey,NULL,v.VendorKey,od.DateKey,cd.DateKey,C.Cat,
        CASE C.h%4 WHEN 0 THEN N'HIGH' WHEN 1 THEN N'MEDIUM' ELSE N'LOW' END,N'COMPLETED',CAST(e.Est AS DECIMAL(19,4)),CAST(e.Est*(0.85+(C.h%31)*0.012)*v.Overrun AS DECIMAL(19,4)),
        CASE C.Cat WHEN N'PLUMBING' THEN N'Plumbing service request' WHEN N'HVAC' THEN N'HVAC inspection / repair' WHEN N'ELECTRICAL' THEN N'Electrical service request'
             WHEN N'APPLIANCE' THEN N'Appliance repair' WHEN N'GENERAL' THEN N'General maintenance' ELSE N'Interior touch-up' END
 FROM C AS C
 CROSS APPLY(SELECT CASE C.Cat WHEN N'HVAC' THEN N'VEN-002' WHEN N'PLUMBING' THEN N'VEN-001' WHEN N'APPLIANCE' THEN N'VEN-001'
              WHEN N'ELECTRICAL' THEN CASE WHEN C.h%2=0 THEN N'VEN-001' ELSE N'VEN-005' END WHEN N'PAINTING' THEN N'VEN-004'
              ELSE CASE WHEN C.h%11=0 THEN N'VEN-003' WHEN C.h%3=0 THEN N'VEN-005' ELSE N'VEN-004' END END Code)vc
 CROSS APPLY(SELECT x.VendorKey,CASE x.VendorCode WHEN N'VEN-002' THEN 1.12 WHEN N'VEN-005' THEN 1.20 WHEN N'VEN-001' THEN 0.98 WHEN N'VEN-003' THEN 0.95 ELSE 1.0 END Overrun,
                     CASE x.VendorCode WHEN N'VEN-002' THEN 3 WHEN N'VEN-005' THEN 6 WHEN N'VEN-003' THEN 2 WHEN N'VEN-004' THEN 1 ELSE 0 END Lag FROM dw.DimVendor x WHERE x.VendorCode=vc.Code)v
 CROSS APPLY(SELECT (75+(C.h%17)*42)*CASE C.Cat WHEN N'HVAC' THEN 2.2 WHEN N'PLUMBING' THEN 1.4 WHEN N'ELECTRICAL' THEN 1.3 WHEN N'APPLIANCE' THEN 1.1 WHEN N'GENERAL' THEN 0.8 ELSE 0.7 END Est)e
 JOIN #dsa_unit u ON u.PropertyKey=C.PropertyKey AND u.Rn=(C.h*7)%u.Units+1
 JOIN dw.DimDate od ON od.DateValue=C.Opened
 JOIN dw.DimDate cd ON cd.DateValue=DATEADD(DAY,1+C.h%21+v.Lag,C.Opened);
 INSERT INTO dw.FactWorkOrderEvent(WorkOrderKey,EventDateKey,EventAtUtc,EventTypeCode,Notes)
 SELECT w.WorkOrderKey,d.DateKey,DATEADD(HOUR,e.Hr,CAST(d.DateValue AS DATETIME2(3))),e.TypeCode,e.Note
 FROM dw.FactWorkOrder w CROSS APPLY(VALUES(w.OpenedDateKey,9,N'OPENED',N'Synthetic work order created.'),(w.CompletedDateKey,16,N'COMPLETED',N'Synthetic work order completed.'))e(DateKey,Hr,TypeCode,Note)
 JOIN dw.DimDate d ON d.DateKey=e.DateKey WHERE w.WorkOrderCode LIKE N'WO-DSA-%';

 /* UNIT TURNS of 2024 (none are loaded before 2025): every month filled, May to August heaviest; days to ready stay around each property's own average. */
 SELECT t.PropertyKey,CONVERT(int,ROUND(AVG(1.0*DATEDIFF(DAY,mo.DateValue,rd.DateValue)),0)) AvgDays INTO #dsa_lag
 FROM dw.FactUnitTurn t JOIN dw.DimDate mo ON mo.DateKey=t.MoveOutDateKey JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey GROUP BY t.PropertyKey;
 ;WITH R AS(SELECT p.PropertyKey,p.PropertyCode,m.MonthStart,n.n,CONVERT(int,p.Seq*613+MONTH(m.MonthStart)*97+n.n*29) h,l.AvgDays
            FROM #dsa_prop p JOIN #dsa_lag l ON l.PropertyKey=p.PropertyKey
            JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart<'20250101'
            JOIN #dsa_n n ON n.n<=CASE WHEN MONTH(m.MonthStart) IN(5,6,7,8) THEN 12 ELSE 6 END)
 INSERT INTO dw.FactUnitTurn(TurnCode,PropertyKey,UnitKey,MoveOutDateKey,TurnStartDateKey,ReadyDateKey,TurnStatusCode,TurnCost,RequiredReadyDate)
 SELECT N'TURN-DSA-'+R.PropertyCode+N'-'+CONVERT(nvarchar(6),R.MonthStart,112)+N'-'+CONVERT(nvarchar(3),R.n),R.PropertyKey,u.UnitKey,mo.DateKey,ts.DateKey,rd.DateKey,N'READY',
        CAST(300+(R.h%13)*125 AS DECIMAL(19,4)),DATEADD(DAY,12,mo.DateValue)
 FROM R AS R
 JOIN #dsa_unit u ON u.PropertyKey=R.PropertyKey AND u.Rn=(R.h*13)%u.Units+1
 JOIN dw.DimDate mo ON mo.DateValue=DATEADD(DAY,(R.h*3)%28,R.MonthStart)
 JOIN dw.DimDate ts ON ts.DateValue=DATEADD(DAY,1,mo.DateValue)
 JOIN dw.DimDate rd ON rd.DateValue=DATEADD(DAY,CASE WHEN R.AvgDays+R.h%7-3<1 THEN 1 ELSE R.AvgDays+R.h%7-3 END,mo.DateValue);

 /* COMMUNITY EVENTS already held, two a month at every property, January 2025 to September 2026 (dated, so older than any resident screen's look-back). */
 INSERT INTO app.CommunityEvent(PropertyKey,KindCode,Title,DetailText,PlaceText,EventDate,StartMinute,DurationMinutes,Capacity,SeedGoing)
 SELECT p.PropertyKey,k.Kind,k.Title,N'A past community event.',k.Place,DATEADD(DAY,(p.Seq*5+n.n*13+MONTH(m.MonthStart))%27,m.MonthStart),k.StartMin,90,k.Cap,
        CONVERT(int,k.Cap*(30+(p.Seq*17+n.n*7+MONTH(m.MonthStart)*11)%66)/100*CASE WHEN p.PropertyCode=N'C-003' THEN 0.4 ELSE 1.0 END)
 FROM #dsa_prop p JOIN #dsa_month m ON m.MonthStart>=p.OpenMonth AND m.MonthStart>='20250101' AND m.MonthStart<'20261001'
 JOIN #dsa_n n ON n.n<=2
 JOIN(VALUES(0,N'SOCIAL',N'Neighbours social',N'Courtyard',1080,60),(1,N'STUDY',N'Quiet study evening',N'Library lounge',1140,30),(2,N'WELLNESS',N'Stretch and breathe',N'Roof terrace',450,20),
             (3,N'CULTURE',N'Film and culture night',N'Community room',1170,45),(4,N'FOOD',N'Shared supper',N'Community kitchen',1110,40))k(Slot,Kind,Title,Place,StartMin,Cap)
   ON k.Slot=(p.Seq+MONTH(m.MonthStart)*2+n.n)%5;

 /* CREW: three more fictional vendor companies with approvals, documents, people and completed, reviewed jobs from 2025 and the first half of 2026. No sign-ins. */
 INSERT INTO app.Organization(OrganizationTypeCode,OrganizationName,StatusCode)
 VALUES(N'VENDOR',N'Cedar Peak Mechanical',N'ACTIVE'),(N'VENDOR',N'Northline Painting Co',N'ACTIVE'),(N'VENDOR',N'Gridway Electrical',N'ACTIVE');
 SELECT o.OrganizationKey,v.Code,v.FirstSeq INTO #dsa_org
 FROM(VALUES(N'Cedar Peak Mechanical',N'CPM',7),(N'Northline Painting Co',N'NLP',9),(N'Gridway Electrical',N'GWE',11))v(Name,Code,FirstSeq) JOIN app.Organization o ON o.OrganizationName=v.Name;
 INSERT INTO app.VendorCategory(OrganizationKey,CategoryCode)
 SELECT o.OrganizationKey,v.CategoryCode FROM #dsa_org o JOIN(VALUES(N'CPM',N'PLUMBING'),(N'CPM',N'HVAC'),(N'NLP',N'PAINTING'),(N'NLP',N'TURN_CLEANING'),(N'GWE',N'ELECTRICAL'),(N'GWE',N'GENERAL_REPAIR'))v(Code,CategoryCode) ON v.Code=o.Code;
 INSERT INTO app.VendorCoverage(OrganizationKey,PropertyKey,ApprovedUntil)
 SELECT o.OrganizationKey,p.PropertyKey,NULL FROM #dsa_org o JOIN #dsa_prop p ON p.Seq BETWEEN o.FirstSeq AND o.FirstSeq+3;
 INSERT INTO app.VendorDocument(OrganizationKey,DocumentCode,ReferenceCode,ExpiryDate)
 SELECT o.OrganizationKey,d.DocumentCode,d.Prefix+N'-'+o.Code+N'-27','20271130' FROM #dsa_org o CROSS JOIN(VALUES(N'INSURANCE',N'INS'),(N'LICENSE',N'LIC'),(N'SAFETY_TRAINING',N'SAF'))d(DocumentCode,Prefix);
 INSERT INTO app.VendorWorker(OrganizationKey,RelationshipKey,GivenName,RoleCode,StatusCode,ClearedUntil)
 SELECT o.OrganizationKey,NULL,v.GivenName,v.RoleCode,N'ACTIVE',NULL FROM #dsa_org o JOIN(VALUES(N'CPM',N'Alex',N'ADMIN'),(N'CPM',N'Robin',N'TECHNICIAN'),(N'NLP',N'Jamie',N'ADMIN'),(N'NLP',N'Lee',N'TECHNICIAN'),
   (N'GWE',N'Morgan',N'ADMIN'),(N'GWE',N'Ari',N'TECHNICIAN'))v(Code,GivenName,RoleCode) ON v.Code=o.Code;
 ;WITH C AS(SELECT o.OrganizationKey,w.WorkOrderKey,od.DateValue Opened,cd.DateValue Done,
                   ROW_NUMBER() OVER(PARTITION BY o.OrganizationKey,w.PropertyKey ORDER BY (w.WorkOrderKey*37)%1009,w.WorkOrderKey) Rn
            FROM #dsa_org o JOIN app.VendorCoverage cv ON cv.OrganizationKey=o.OrganizationKey
            JOIN dw.FactWorkOrder w ON w.PropertyKey=cv.PropertyKey AND w.StatusCode=N'COMPLETED' AND w.UnitKey IS NOT NULL
            JOIN app.VendorCategory c ON c.OrganizationKey=o.OrganizationKey AND c.CategoryCode=CASE w.CategoryCode WHEN N'GENERAL' THEN N'GENERAL_REPAIR' ELSE w.CategoryCode END
            JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
            WHERE od.DateValue>='20250101' AND cd.DateValue<'20260601' AND NOT EXISTS(SELECT 1 FROM app.CrewJob j WHERE j.WorkOrderKey=w.WorkOrderKey))
 INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,AssignedWorkerKey,StatusCode,WindowDate,WindowCode,OfferedUntil,DeclineReasonCode,DecidedByWorkerKey,DecidedAtUtc,OfferedAtUtc)
 SELECT C.OrganizationKey,C.WorkOrderKey,t.VendorWorkerKey,N'ACCEPTED',C.Done,CHOOSE(1+CONVERT(int,C.WorkOrderKey%3),N'MORNING',N'AFTERNOON',N'ANYTIME'),C.Done,NULL,a.VendorWorkerKey,
        DATEADD(HOUR,13,CAST(C.Opened AS DATETIME2(3))),DATEADD(HOUR,10,CAST(C.Opened AS DATETIME2(3)))
 FROM C AS C JOIN app.VendorWorker a ON a.OrganizationKey=C.OrganizationKey AND a.RoleCode=N'ADMIN'
 JOIN app.VendorWorker t ON t.OrganizationKey=C.OrganizationKey AND t.RoleCode=N'TECHNICIAN'
 WHERE C.Rn<=12;
 INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,CompletedAtUtc,UpdatedAtUtc)
 SELECT j.CrewJobKey,N'COMPLETED',DATEADD(HOUR,14,CAST(j.WindowDate AS DATETIME2(3))),j.AssignedWorkerKey,DATEADD(HOUR,16,CAST(j.WindowDate AS DATETIME2(3))),DATEADD(HOUR,16,CAST(j.WindowDate AS DATETIME2(3)))
 FROM app.CrewJob j JOIN #dsa_org o ON o.OrganizationKey=j.OrganizationKey;
 /* Every finished job has a decision, so none of this history waits in the review queue. About one in eight went back once. */
 INSERT INTO app.CrewJobReview(CrewJobKey,DecisionCode,ReasonCode,ReviewedByUserKey,ReviewedAtUtc)
 SELECT j.CrewJobKey,r.DecisionCode,r.ReasonCode,u.AppUserKey,DATEADD(HOUR,r.Hr,CAST(j.WindowDate AS DATETIME2(3)))
 FROM app.CrewJob j JOIN #dsa_org o ON o.OrganizationKey=j.OrganizationKey JOIN app.AppUser u ON u.ExternalSubject=N'demo.facilities'
 CROSS APPLY(VALUES(N'REWORK',CASE WHEN j.WorkOrderKey%2=0 THEN N'QUALITY' ELSE N'INCOMPLETE' END,18),(N'ACCEPTED',CAST(NULL AS NVARCHAR(20)),42))r(DecisionCode,ReasonCode,Hr)
 WHERE r.DecisionCode=N'ACCEPTED' OR j.WorkOrderKey%8=0;

 /* CAPITAL PROJECTS finished in 2025 and 2026 at the ten properties with none, with milestones and monthly spend a little under or over budget. */
 SELECT v.Code PropertyCode,v.ProjectName,v.Budget,CONVERT(date,v.StartDate) StartDate,CONVERT(date,v.EndDate) EndDate,v.Months,v.SpendPct INTO #dsa_prj
 FROM(VALUES(N'E-001',N'Lobby and study lounge refresh',320000,'20240301','20250228',12,0.96),(N'E-003',N'Roof membrane replacement',540000,'20240501','20250430',12,1.03),
   (N'C-002',N'Network and Wi-Fi upgrade',280000,'20240701','20250331',9,0.94),(N'C-003',N'Boiler and hot water replacement',610000,'20240401','20250930',18,1.08),
   (N'S-001',N'Fitness room fit-out',220000,'20250101','20250630',6,0.97),(N'S-002',N'Corridor and door hardware renewal',390000,'20250201','20260131',12,0.99),
   (N'S-003',N'Metering and lighting upgrade',260000,'20250401','20260331',12,0.92),(N'W-001',N'Parking and site lighting',210000,'20250301','20251130',9,0.98),
   (N'W-002',N'Courtyard and access control',350000,'20250601','20260531',12,1.02),(N'W-004',N'Exterior paint and stair repairs',300000,'20250501','20260430',12,0.95)
 )v(Code,ProjectName,Budget,StartDate,EndDate,Months,SpendPct);
 INSERT INTO dw.DimProject(ProjectCode,ProjectName,PropertyKey,ProjectTypeCode,ProjectStatusCode,BaselineStartDate,BaselineEndDate,ApprovedBudget,CurrencyId)
 SELECT N'PRJ-DSA-'+x.PropertyCode,x.ProjectName,p.PropertyKey,N'RENOVATION',N'COMPLETE',x.StartDate,x.EndDate,x.Budget,p.CurrencyId FROM #dsa_prj x JOIN #dsa_prop p ON p.PropertyCode=x.PropertyCode;
 INSERT INTO dw.FactProjectMilestone(ProjectKey,MilestoneCode,MilestoneName,BaselineDate,ForecastDate,ActualDate,MilestoneStatusCode,IsCritical)
 SELECT pr.ProjectKey,v.Code,v.Name,v.Baseline,a.Actual,a.Actual,N'COMPLETE',v.IsCritical
 FROM dw.DimProject pr
 CROSS APPLY(VALUES(N'DESIGN',N'Design complete',DATEADD(DAY,45,pr.BaselineStartDate),3,1),(N'PERMIT',N'Permits approved',DATEADD(DAY,90,pr.BaselineStartDate),11,1),
                   (N'SUBSTANTIAL',N'Substantial completion',DATEADD(DAY,-20,pr.BaselineEndDate),17,1),(N'CLOSEOUT',N'Close-out accepted',pr.BaselineEndDate,9,0))v(Code,Name,Baseline,Slip,IsCritical)
 CROSS APPLY(SELECT DATEADD(DAY,CONVERT(int,(pr.ProjectKey*7+v.Slip)%24),v.Baseline) Actual)a
 WHERE pr.ProjectCode LIKE N'PRJ-DSA-%';
 INSERT INTO dw.FactCapitalProjectCost(ProjectKey,PropertyKey,CostDateKey,CostTypeCode,CostStatusCode,CostAmount,CurrencyId)
 SELECT pr.ProjectKey,pr.PropertyKey,d.DateKey,N'ACTUAL',N'APPROVED',CAST(pr.ApprovedBudget*x.SpendPct/x.Months AS DECIMAL(19,4)),pr.CurrencyId
 FROM #dsa_prj x JOIN dw.DimProject pr ON pr.ProjectCode=N'PRJ-DSA-'+x.PropertyCode
 JOIN #dsa_n n ON n.n<=x.Months JOIN dw.DimDate d ON d.DateValue=DATEADD(DAY,14,DATEADD(MONTH,n.n-1,x.StartDate));
 /* A project is reached only through its own grant: the developer sees all of them, the East asset manager the East ones. */
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,ProjectKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
 SELECT u.AppUserKey,N'PROJECT',pr.ProjectKey,N'ALLOW','2026-01-01',N'demo.seed'
 FROM app.AppUser u CROSS JOIN dw.DimProject pr JOIN dw.DimProperty p ON p.PropertyKey=pr.PropertyKey JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
 WHERE pr.ProjectCode LIKE N'PRJ-DSA-%' AND (u.ExternalSubject=N'demo.development' OR (u.ExternalSubject=N'demo.asset.east' AND r.RegionCode=N'EAST'));

 /* PARTNER COMMITMENTS of 2022 to 2025 on the four agreements, delivered in full except a short Summit capital year and a short Cedar community year. */
 INSERT INTO dw.FactPartnershipCommitment(PartnershipAgreementKey,CommitmentCode,Description,CommittedAmount,DeliveredAmount,CurrencyId,DueDate)
 SELECT a.PartnershipAgreementKey,a.AgreementCode+v.Suffix+N'-'+CONVERT(nvarchar(4),y.Yr),v.Descr+N', '+CONVERT(nvarchar(4),y.Yr),c.Committed,
        CAST(c.Committed*CASE WHEN a.AgreementCode=N'P3-SUMMIT' AND v.Suffix=N'-CIF' AND y.Yr=2025 THEN 0.70 WHEN a.AgreementCode=N'P3-CEDAR' AND v.Suffix=N'-COM' AND y.Yr=2024 THEN 0.80 ELSE 1.0 END AS DECIMAL(19,4)),
        p.CurrencyId,DATEFROMPARTS(y.Yr,12,31)
 FROM dw.FactPartnershipAgreement a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey
 CROSS JOIN(VALUES(2022),(2023),(2024),(2025))y(Yr)
 CROSS JOIN(VALUES(N'-ANN',N'Annual partner contribution',1000000),(N'-CIF',N'Capital improvement fund',1600000),(N'-COM',N'Community and scholarship programme',150000))v(Suffix,Descr,Base)
 CROSS APPLY(SELECT CAST(v.Base*(1.0+(y.Yr-2022)*0.05) AS DECIMAL(19,4)) Committed)c;

 DROP TABLE #dsa_prop; DROP TABLE #dsa_n; DROP TABLE #dsa_month; DROP TABLE #dsa_rate; DROP TABLE #dsa_unit; DROP TABLE #dsa_lag; DROP TABLE #dsa_org; DROP TABLE #dsa_prj;
END
;
 PRINT 'Campus Insights DataScope seed (DS0D) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 126-datascope-stories.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
