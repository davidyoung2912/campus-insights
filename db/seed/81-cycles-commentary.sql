/*
Campus Insights - operating cycles and commentary (collaboration C7) (db/seed/81-cycles-commentary.sql)
Run after db/01-schema.sql and seed 80. The October month close (finished), the November month close (under way, started on 1 December) and a few commentary blocks.
The step rows mirror the MONTH_CLOSE template in Domain/CycleRules.cs (src/gates/cycles.test.ts). Re-running changes nothing already there. Everyone is fictional. One atomic transaction.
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
 DECLARE @cfo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.cfo');
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @e001 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @cfo IS NULL OR @pm IS NULL OR @e001 IS NULL RAISERROR(N'Load seeds 01 and 60 first.',16,1);

 /* November close tasks ticked off for two properties, so their later steps can move. */
 INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,SubjectCode,Title,StatusCode,RequestedByUserKey,RequestedDate)
 SELECT N'close',N'CLOSE_TASK',k.PropertyKey,k.TaskCode,k.TaskName,N'DONE',@cfo,'20261209'
 FROM dw.FactCloseTask k JOIN dw.DimProperty p ON p.PropertyKey=k.PropertyKey
 WHERE k.MonthStartDate='20261101' AND k.CompletedDate IS NULL AND p.PropertyCode IN(N'E-001',N'S-001')
   AND NOT EXISTS(SELECT 1 FROM app.ReviewRecord r WHERE r.KindCode=N'CLOSE_TASK' AND r.SubjectCode=k.TaskCode);

 CREATE TABLE #Steps(Position INT, StepCode NVARCHAR(30), Title NVARCHAR(100), DutyCode NVARCHAR(20), RoleCode NVARCHAR(40), DueDay INT, PerProperty BIT, EvidenceCode NVARCHAR(30), AfterCodes NVARCHAR(300));
 INSERT INTO #Steps VALUES
  (1,N'DATA',N'Data feeds are current',N'DATA',NULL,2,0,N'DATA_CURRENT',N''),
  (2,N'CLOSE_TASKS',N'Close tasks are done',N'GENERAL',NULL,9,1,N'CLOSE_TASKS',N'DATA'),
  (3,N'COMMENTARY',N'Write the property commentary',N'GENERAL',NULL,11,1,N'PROPERTY_COMMENTARY',N'CLOSE_TASKS'),
  (4,N'VARIANCES',N'Explain the material variances',NULL,N'ASSET_MANAGER',12,1,N'VARIANCE_COMMENTARY',N'CLOSE_TASKS'),
  (5,N'REGIONAL_REVIEW',N'Review the commentary',NULL,N'REGIONAL_MANAGER',15,1,N'COMMENTARY_REVIEWED',N'COMMENTARY,VARIANCES'),
  (6,N'FINANCE_LOCK',N'Lock the commentary',NULL,N'FINANCE',17,0,N'COMMENTARY_LOCKED',N'REGIONAL_REVIEW'),
  (7,N'ASSET_VIEW',N'Give the asset view',NULL,N'ASSET_MANAGER',19,0,NULL,N'FINANCE_LOCK'),
  (8,N'MEETING',N'Hold the monthly review',NULL,N'COO',21,0,N'MEETING_HELD',N'ASSET_VIEW');

 INSERT INTO app.Cycle(TemplateCode,PeriodStartDate,StartedByUserKey,StartedAtUtc,CompletedAtUtc)
 SELECT N'MONTH_CLOSE',v.Period,@cfo,v.Started,v.Finished
 FROM(VALUES(CONVERT(DATE,'2026-10-01'),CONVERT(DATETIME2(3),'2026-11-01T09:00:00'),CONVERT(DATETIME2(3),'2026-11-23T16:00:00')),
            (CONVERT(DATE,'2026-11-01'),CONVERT(DATETIME2(3),'2026-12-01T09:00:00'),NULL))v(Period,Started,Finished)
 WHERE NOT EXISTS(SELECT 1 FROM app.Cycle c WHERE c.TemplateCode=N'MONTH_CLOSE' AND c.PeriodStartDate=v.Period);

 /* Owners as CycleStore finds them: the responsibility map for a duty, otherwise the first holder of the role who can see the property. */
 INSERT INTO app.CycleStep(CycleKey,StepCode,Title,PropertyKey,DutyCode,RoleCode,OwnerUserKey,DueDate,EvidenceCode,AfterCodes,Position,StateCode,OpenedAtUtc,CompletedAtUtc)
 SELECT c.CycleKey,s.StepCode,s.Title,p.PropertyKey,s.DutyCode,s.RoleCode,o.OwnerKey,DATEADD(DAY,s.DueDay,EOMONTH(c.PeriodStartDate)),s.EvidenceCode,s.AfterCodes,s.Position,
   CASE WHEN c.CompletedAtUtc IS NOT NULL OR s.StepCode=N'DATA' THEN N'DONE' ELSE N'WAITING' END,
   CASE WHEN c.CompletedAtUtc IS NOT NULL THEN DATEADD(DAY,s.DueDay-2,CAST(EOMONTH(c.PeriodStartDate) AS DATETIME2(3))) WHEN s.StepCode=N'DATA' THEN c.StartedAtUtc END,
   CASE WHEN c.CompletedAtUtc IS NOT NULL THEN DATEADD(HOUR,(s.DueDay-2)*24+20+ABS(CHECKSUM(s.StepCode,p.PropertyKey))%30,CAST(EOMONTH(c.PeriodStartDate) AS DATETIME2(3))) WHEN s.StepCode=N'DATA' THEN DATEADD(DAY,1,c.StartedAtUtc) END
 FROM app.Cycle c CROSS JOIN #Steps s
 LEFT JOIN dw.DimProperty p ON s.PerProperty=1
 OUTER APPLY(SELECT CASE
     WHEN s.DutyCode IS NOT NULL AND p.PropertyKey IS NOT NULL THEN (SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(p.PropertyKey,s.DutyCode,c.StartedAtUtc) ORDER BY CandidateRank)
     WHEN s.DutyCode IS NOT NULL THEN (SELECT TOP(1) PrimaryUserKey FROM app.Responsibility WHERE DutyCode=s.DutyCode AND ScopeTypeCode=N'ORGANIZATION' ORDER BY ResponsibilityKey)
     ELSE (SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey=u.AppUserKey JOIN app.Role r ON r.RoleKey=ur.RoleKey
           WHERE r.RoleCode=s.RoleCode AND u.UserStatusCode=N'ACTIVE' AND (p.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,c.StartedAtUtc) WHERE PropertyKey=p.PropertyKey))
           ORDER BY u.AppUserKey) END AS OwnerKey)o
 WHERE c.TemplateCode=N'MONTH_CLOSE' AND c.PeriodStartDate IN('20261001','20261101')
   AND NOT EXISTS(SELECT 1 FROM app.CycleStep x WHERE x.CycleKey=c.CycleKey);

 /* Commentary. October at E-001 is locked; November is submitted and waits for review. */
 DECLARE @regional BIGINT=(SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey=u.AppUserKey JOIN app.Role r ON r.RoleKey=ur.RoleKey
   WHERE r.RoleCode=N'REGIONAL_MANAGER' AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,'2026-12-01') WHERE PropertyKey=@e001) ORDER BY u.AppUserKey);
 IF @regional IS NULL RAISERROR(N'No regional manager covers E-001.',16,1);
 INSERT INTO app.Commentary(LevelCode,PropertyKey,PeriodStartDate,SubjectCode,WhatText,WhyText,DoingText,HelpText,StatusCode,AuthorUserKey,UpdatedAtUtc,SubmittedAtUtc,ReviewedByUserKey,ReviewedAtUtc,LockedByUserKey,LockedAtUtc)
 SELECT N'PROPERTY',@e001,v.Period,N'OVERALL',v.What,v.Why,v.Doing,v.Help,v.Status,@pm,v.At,v.At,
   CASE WHEN v.Status=N'LOCKED' THEN @regional END,CASE WHEN v.Status=N'LOCKED' THEN DATEADD(DAY,2,v.At) END,CASE WHEN v.Status=N'LOCKED' THEN @cfo END,CASE WHEN v.Status=N'LOCKED' THEN DATEADD(DAY,4,v.At) END
 FROM(VALUES(CONVERT(DATE,'2026-10-01'),N'Occupancy held and two repairs on the east stack were closed.',N'The riser was replaced in the second week.',N'Watch the riser through the first freeze.',CAST(NULL AS NVARCHAR(600)),N'LOCKED',CONVERT(DATETIME2(3),'2026-11-10T15:00:00')),
            (CONVERT(DATE,'2026-11-01'),N'Spring leasing is slightly behind and the close tasks are done.',N'Fewer tours booked in the holiday week.',N'Two extra tour evenings in January.',N'A decision on the concession by 8 January.',N'SUBMITTED',CONVERT(DATETIME2(3),'2026-12-11T16:30:00')))v(Period,What,Why,Doing,Help,Status,At)
 WHERE NOT EXISTS(SELECT 1 FROM app.Commentary x WHERE x.PropertyKey=@e001 AND x.PeriodStartDate=v.Period AND x.SubjectCode=N'OVERALL');

 /* One reviewed variance block whose figure has moved since review (COM-05). The largest material variance of November, if there is one. */
 ;WITH x AS(SELECT PropertyKey,CategoryCode,SUM(Actual) Actual,SUM(Budget) Budget FROM(
     SELECT PropertyKey,CategoryCode,Amount Actual,CAST(0 AS DECIMAL(19,4)) Budget FROM sem.fnFinanceActuals('20261101','20261101') WHERE NoiClassCode IN(N'REVENUE',N'CONTRA_REVENUE',N'OPERATING_EXPENSE')
     UNION ALL SELECT PropertyKey,CategoryCode,0,Amount FROM sem.fnFinanceBudget('20261101','20261101') WHERE NoiClassCode IN(N'REVENUE',N'CONTRA_REVENUE',N'OPERATING_EXPENSE'))z GROUP BY PropertyKey,CategoryCode),
 top1 AS(SELECT TOP(1) * FROM x WHERE Budget<>0 AND ABS(Actual-Budget)>=5000 AND ABS(Actual-Budget)/ABS(Budget)*100>=5 ORDER BY ABS(Actual-Budget) DESC)
 INSERT INTO app.Commentary(LevelCode,PropertyKey,PeriodStartDate,SubjectCode,WhatText,WhyText,DoingText,StatusCode,AuthorUserKey,UpdatedAtUtc,SubmittedAtUtc,ReviewedByUserKey,ReviewedAtUtc,ReviewedActual,ReviewedBudget)
 SELECT N'PROPERTY',t.PropertyKey,'20261101',t.CategoryCode,N'This line is well away from budget for the month.',N'Invoices are still being checked.',N'The property and finance are reviewing the invoices.',N'REVIEWED',
   a.AppUserKey,'2026-12-12T10:00:00','2026-12-12T10:00:00',r.AppUserKey,'2026-12-14T10:00:00',t.Actual-1500,t.Budget
 FROM top1 t
 CROSS APPLY(SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey=u.AppUserKey JOIN app.Role o ON o.RoleKey=ur.RoleKey
   WHERE o.RoleCode=N'ASSET_MANAGER' AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,'2026-12-01') WHERE PropertyKey=t.PropertyKey) ORDER BY u.AppUserKey) a
 CROSS APPLY(SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey=u.AppUserKey JOIN app.Role o ON o.RoleKey=ur.RoleKey
   WHERE o.RoleCode=N'REGIONAL_MANAGER' AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,'2026-12-01') WHERE PropertyKey=t.PropertyKey) ORDER BY u.AppUserKey) r
 WHERE NOT EXISTS(SELECT 1 FROM app.Commentary y WHERE y.PropertyKey=t.PropertyKey AND y.PeriodStartDate='20261101' AND y.SubjectCode=t.CategoryCode);
 DROP TABLE #Steps;
 COMMIT TRANSACTION;
 PRINT N'Cycle and commentary rows loaded (seed 81).';
END TRY
BEGIN CATCH
 IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
GO
SET NOEXEC OFF;
GO
