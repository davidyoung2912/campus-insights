/*
Campus Insights - campus intelligence (industry expansion V4l, E32) (db/seed/105-v4-campus.sql)
Run after db/01-schema.sql and the earlier seeds. Invented calendars, housing rule changes, admissions signals, beds, shuttle service, access times, large events and area safety counts for every campus. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactCampusDate)
 BEGIN
  INSERT INTO dw.FactCampusDate(CampusKey,KindCode,FromDate,ToDate)
  SELECT c.CampusKey,v.Kind,DATEADD(YEAR,y.n,DATEADD(DAY,CONVERT(int,c.CampusKey%5),CONVERT(date,v.FromDate))),DATEADD(YEAR,y.n,DATEADD(DAY,CONVERT(int,c.CampusKey%5),CONVERT(date,v.ToDate)))
  FROM dw.DimCampus c CROSS JOIN(VALUES(0),(1))y(n) CROSS JOIN(VALUES
   (N'ORIENTATION',N'20260818',N'20260822'),(N'TERM',N'20260824',N'20261204'),(N'BREAK',N'20261125',N'20261129'),(N'EXAM',N'20261207',N'20261216'),(N'BREAK',N'20261217',N'20270111'),
   (N'TERM',N'20270112',N'20270430'),(N'AID',N'20270115',N'20270119'),(N'BREAK',N'20270308',N'20270314'),(N'EXAM',N'20270503',N'20270512'),(N'AID',N'20260825',N'20260829'))v(Kind,FromDate,ToDate);

  /* W-001's campus lengthens its live-on rule from first year to second year; it is not yet assessed. Another campus announced a smaller change. */
  INSERT INTO dw.FactHousingRule(RuleCode,CampusKey,AnnouncedDate,EffectiveFallYear,LiveOnThroughYear,StudentsAffected)
  SELECT N'HR-'+p.PropertyCode,p.PrimaryCampusKey,v.Announced,v.Fall,v.Years,v.Students FROM(VALUES(N'W-001',CONVERT(date,'20261110'),2028,2,2400),(N'E-001',CONVERT(date,'20260302'),2027,1,300))v(Code,Announced,Fall,Years,Students)
  JOIN dw.DimProperty p ON p.PropertyCode=v.Code;

  /* Monthly admissions signals for fall 2027 and the fall before; one campus's deposits run behind. */
  ;WITH M AS(SELECT TOP(12) ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 n FROM sys.all_columns),
  C AS(SELECT c.CampusKey,c.CampusCode,ROW_NUMBER() OVER(ORDER BY c.CampusCode) i FROM dw.DimCampus c)
  INSERT INTO dw.FactAdmissionSignal(CampusKey,FallYear,AsOfDate,Admitted,Deposited,Housed)
  SELECT C.CampusKey,y.Fall,DATEADD(MONTH,M.n,DATEFROMPARTS(y.Fall-1,10,1)),x.Admitted,x.Deposited,CONVERT(int,x.Deposited*(0.35+M.n*0.05))
  FROM C AS C CROSS JOIN(VALUES(2026),(2027))y(Fall) CROSS JOIN M AS M
  CROSS APPLY(SELECT CONVERT(int,(3000+C.i*350)*(0.3+M.n*0.06)) Admitted,CONVERT(int,(3000+C.i*350)*(0.3+M.n*0.06)*CASE WHEN C.i=3 AND y.Fall=2027 THEN 0.27 ELSE 0.36 END) Deposited)x;

  INSERT INTO dw.FactCampusBedYear(CampusKey,FallYear,OnCampusBeds,PrivateBeds)
  SELECT c.CampusKey,y.Fall,CONVERT(int,3500+(c.CampusKey%4)*600+(y.Fall-2023)*40),CONVERT(int,5200+(c.CampusKey%3)*900+(y.Fall-2023)*260)
  FROM dw.DimCampus c CROSS JOIN(VALUES(2023),(2024),(2025),(2026),(2027))y(Fall);

  ;WITH N AS(SELECT TOP(460) ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 n FROM sys.all_columns a CROSS JOIN sys.all_columns b)
  INSERT INTO dw.FactShuttleDay(CampusKey,RouteCode,ServiceDate,OnTimeShare,Riders,Capacity)
  SELECT c.CampusKey,r.Route,DATEADD(DAY,N.n,CONVERT(date,'20251001')),CONVERT(decimal(5,4),CASE WHEN c.CampusKey%4=0 AND r.Route=N'NORTH' AND N.n>=400 THEN 0.68 ELSE (88+(c.CampusKey*7+N.n*13)%11)/100.0 END),
         CONVERT(int,150+(c.CampusKey*11+N.n*17)%220),400
  FROM dw.DimCampus c CROSS JOIN(VALUES(N'NORTH'),(N'SOUTH'))r(Route) CROSS JOIN N AS N;
  INSERT INTO dw.FactShuttleHour(CampusKey,WeekdayNumber,HourNumber,Riders)
  SELECT c.CampusKey,d.n,h.n,CONVERT(int,CASE WHEN h.n IN(8,9,17) THEN 90 ELSE 30 END+(c.CampusKey+d.n*3+h.n)%25-CASE WHEN d.n>4 THEN 20 ELSE 0 END)
  FROM dw.DimCampus c CROSS JOIN(VALUES(0),(1),(2),(3),(4),(5),(6))d(n) CROSS JOIN(VALUES(7),(8),(9),(11),(13),(15),(17),(19),(21))h(n);

  INSERT INTO dw.FactPropertyAccess(PropertyKey,WalkMinutes,RideMinutes,MonthlyRent,PlanX,PlanY)
  SELECT p.PropertyKey,x.Walk,CONVERT(int,x.Walk/3)+4,CONVERT(decimal(19,4),1150-x.Walk*9+(p.PropertyKey%3)*30),CONVERT(int,10+(p.PropertyKey*37)%80),CONVERT(int,10+(p.PropertyKey*53)%80)
  FROM dw.DimProperty p CROSS APPLY(SELECT CONVERT(int,5+(p.PropertyKey*7)%28) Walk)x;

  ;WITH N AS(SELECT TOP(14) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns)
  INSERT INTO dw.FactCampusEvent(EventCode,CampusKey,EventName,EventDate,ExpectedCrowd,ParkingLevel,NoiseLevel)
  SELECT N'EV-'+c.CampusCode+N'-'+CONVERT(nvarchar(4),N.n),c.CampusKey,CHOOSE(1+CONVERT(int,N.n%4),N'Home football weekend',N'Commencement',N'Family weekend',N'Spring festival'),
         DATEADD(DAY,CONVERT(int,(c.CampusKey*13+N.n*47)%540),CONVERT(date,'20260301')),CONVERT(int,4000+(c.CampusKey*N.n*311)%26000),CONVERT(tinyint,1+(c.CampusKey+N.n)%3),CONVERT(tinyint,1+(c.CampusKey*2+N.n)%3)
  FROM dw.DimCampus c CROSS JOIN N AS N;

  ;WITH M AS(SELECT TOP(24) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20251001')) MonthStart FROM sys.all_columns)
  INSERT INTO dw.FactCampusSafetyMonth(CampusKey,MonthStartDate,ReportCount)
  SELECT c.CampusKey,M.MonthStart,CONVERT(int,6+(c.CampusKey*5+MONTH(M.MonthStart)*3)%14) FROM dw.DimCampus c CROSS JOIN M AS M;
 END
 COMMIT TRANSACTION;
 PRINT N'campus intelligence (industry expansion V4l, E32) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
