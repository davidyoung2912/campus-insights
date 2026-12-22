/*
Campus Insights - head office and shared services (industry expansion V4i, E29) (db/seed/102-v4-sharedservices.sql)
Run after db/01-schema.sql and the earlier seeds. A year of work volume, time, hand-backs and cost by type and place, the steps work took and weekly team queues. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactServiceWork)
 BEGIN
  /* Six kinds of work. Some properties send applications and billing to central teams; the central billing queue grows over the autumn of 2026. */
  ;WITH M AS(SELECT TOP(21) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20260101')) MonthStart FROM sys.all_columns),
  T AS(SELECT v.* FROM(VALUES(N'APPLICATION',N'ADMISSIONS',0.10,48),(N'BILLING',N'FINANCE',0.14,72),(N'MAINTENANCE',N'DISPATCH',0.20,24),(N'ENQUIRY',N'CONTACT',0.30,8),(N'MOVE_IN',N'LEASING',0.06,96),(N'RENEWAL',N'LEASING',0.05,120))v(Code,Team,Rate,Target))
  INSERT INTO dw.FactServiceWork(PropertyKey,MonthStartDate,WorkTypeCode,PlaceCode,TeamCode,Volume,ElapsedHours,HandBacks,Cost,TargetHours)
  SELECT p.PropertyKey,M.MonthStart,t.Code,x.Place,t.Team,v.Volume,v.Volume*CONVERT(int,t.Target*(CASE WHEN x.Place=N'CENTRAL' AND t.Code=N'BILLING' AND M.MonthStart>=CONVERT(date,'20260901') THEN 140 ELSE 70 END+(p.PropertyKey+MONTH(M.MonthStart))%20)/100),
         CONVERT(int,v.Volume*(CASE WHEN x.Place=N'CENTRAL' THEN 0.11 ELSE 0.05 END)),CONVERT(decimal(19,4),v.Volume*CASE WHEN x.Place=N'CENTRAL' THEN 14 ELSE 21 END),t.Target
  FROM dw.DimProperty p CROSS JOIN M AS M CROSS JOIN T AS t
  CROSS APPLY(SELECT CASE WHEN t.Code IN(N'APPLICATION',N'BILLING',N'ENQUIRY') AND p.PropertyKey%2=0 THEN N'CENTRAL' ELSE N'SITE' END Place)x
  CROSS APPLY(SELECT CONVERT(int,p.TotalBedCapacity*t.Rate)+1 Volume)v;

  /* The steps work took: received, checked, approved and closed, with some sent back from checking. */
  INSERT INTO dw.FactWorkStep(PropertyKey,MonthStartDate,StepCode,NextStepCode,Volume,TotalHours)
  SELECT w.PropertyKey,w.MonthStartDate,s.Step,s.NextStep,x.Volume,x.Volume*s.Hours
  FROM(SELECT PropertyKey,MonthStartDate,SUM(Volume) Volume,SUM(HandBacks) HandBacks FROM dw.FactServiceWork GROUP BY PropertyKey,MonthStartDate)w
  CROSS JOIN(VALUES(N'RECEIVED',N'CHECKED',4),(N'CHECKED',N'APPROVED',18),(N'CHECKED',N'RETURNED',9),(N'RETURNED',N'CHECKED',30),(N'APPROVED',N'CLOSED',6),(N'CLOSED',CONVERT(nvarchar(10),NULL),0))s(Step,NextStep,Hours)
  CROSS APPLY(SELECT CASE WHEN s.NextStep=N'RETURNED' OR s.Step=N'RETURNED' THEN w.HandBacks ELSE w.Volume END Volume)x;

  ;WITH W AS(SELECT TOP(100) DATEADD(WEEK,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20260105')) WeekStart FROM sys.all_columns)
  INSERT INTO dw.FactTeamQueue(PropertyKey,TeamCode,WeekStartDate,WaitingCount)
  SELECT p.PropertyKey,t.Team,W.WeekStart,CONVERT(int,2+(p.PropertyKey*3+DATEPART(WEEK,W.WeekStart)*t.n)%9+CASE WHEN t.Team=N'FINANCE' AND p.PropertyKey%2=0 AND W.WeekStart>=CONVERT(date,'20260901') THEN 12 ELSE 0 END)
  FROM dw.DimProperty p CROSS JOIN W AS W CROSS JOIN(VALUES(N'ADMISSIONS',1),(N'FINANCE',2),(N'DISPATCH',3),(N'CONTACT',5),(N'LEASING',7))t(Team,n);
 END
 COMMIT TRANSACTION;
 PRINT N'head office and shared services (industry expansion V4i, E29) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
