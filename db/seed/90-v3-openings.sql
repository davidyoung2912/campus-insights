/*
Campus Insights - opening a new building (industry expansion V3i, E27) (db/seed/90-v3-openings.sql)
Run after db/01-schema.sql and the earlier seeds. The programme, forecasts, units and punch list for the C-004 second phase, which is slipping. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProject WHERE ProjectCode=N'PRJ-C004') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactOpening)
 BEGIN
  INSERT INTO dw.FactOpening(PropertyKey,ProjectKey,PlannedOpenDate)
  SELECT p.PropertyKey,p.ProjectKey,CONVERT(date,'20270801') FROM dw.DimProject p WHERE p.ProjectCode=N'PRJ-C004';

  /* The furniture delivery pushes the opening, and everything that waits for it moves with it. */
  INSERT INTO dw.FactOpeningItem(OpeningKey,ItemCode,WorkstreamCode,Title,DependsOn,StartDate,PlannedDate,CompletedDate)
  SELECT o.OpeningKey,v.Code,v.Stream,v.Title,v.Waits,v.Starts,v.Planned,v.Done FROM dw.FactOpening o CROSS JOIN(VALUES
    (N'SHELL',N'CONSTRUCTION',N'Shell and envelope',N'',CONVERT(date,'20251001'),CONVERT(date,'20261001'),CONVERT(date,'20261016')),
    (N'MEP',N'CONSTRUCTION',N'Power, water and air',N'SHELL',CONVERT(date,'20260601'),CONVERT(date,'20270301'),CONVERT(date,NULL)),
    (N'FITOUT',N'CONSTRUCTION',N'Unit fit-out',N'MEP',CONVERT(date,'20261101'),CONVERT(date,'20270501'),NULL),
    (N'ELEVATOR',N'PERMITS',N'Elevator certificate',N'MEP',CONVERT(date,'20270201'),CONVERT(date,'20270515'),NULL),
    (N'FIRE',N'PERMITS',N'Fire certificate',N'FITOUT,ELEVATOR',CONVERT(date,'20270501'),CONVERT(date,'20270615'),NULL),
    (N'OCCUPANCY',N'PERMITS',N'Certificate of occupancy',N'FIRE',CONVERT(date,'20270615'),CONVERT(date,'20270701'),NULL),
    (N'FURN-ORDER',N'FURNITURE',N'Furniture ordered',N'',CONVERT(date,'20261001'),CONVERT(date,'20261115'),CONVERT(date,'20261209')),
    (N'FURN-DELIV',N'FURNITURE',N'Furniture delivered and set',N'FURN-ORDER,FITOUT',CONVERT(date,'20270401'),CONVERT(date,'20270701'),NULL),
    (N'NETWORK',N'TECHNOLOGY',N'Internet and door access live',N'MEP',CONVERT(date,'20270301'),CONVERT(date,'20270615'),NULL),
    (N'HIRING',N'OPERATIONS',N'Site team hired and trained',N'',CONVERT(date,'20270201'),CONVERT(date,'20270615'),NULL),
    (N'PUNCH',N'CONSTRUCTION',N'Punch list cleared',N'FITOUT,FURN-DELIV',CONVERT(date,'20270515'),CONVERT(date,'20270720'),NULL),
    (N'MOVEIN',N'OPERATIONS',N'Residents move in',N'PUNCH,OCCUPANCY,NETWORK,HIRING',CONVERT(date,'20270720'),CONVERT(date,'20270801'),NULL))v(Code,Stream,Title,Waits,Starts,Planned,Done);

  /* What was forecast on 1 October, and again on 9 December when the furniture order slipped. */
  INSERT INTO dw.FactOpeningForecast(OpeningItemKey,ForecastOn,ForecastDate)
  SELECT i.OpeningItemKey,CONVERT(date,'20261001'),i.PlannedDate FROM dw.FactOpeningItem i;
  INSERT INTO dw.FactOpeningForecast(OpeningItemKey,ForecastOn,ForecastDate)
  SELECT i.OpeningItemKey,CONVERT(date,'20261209'),COALESCE(i.CompletedDate,DATEADD(DAY,v.Slip,i.PlannedDate))
  FROM dw.FactOpeningItem i JOIN(VALUES(N'SHELL',15),(N'MEP',12),(N'FITOUT',14),(N'FURN-ORDER',24),(N'FURN-DELIV',41),(N'PUNCH',32),(N'MOVEIN',24),(N'FIRE',8),(N'OCCUPANCY',8))v(Code,Slip) ON v.Code=i.ItemCode;

  /* Sixty units on five floors. The top two floors get furniture last; about two beds in three are signed. */
  ;WITH N AS(SELECT TOP(60) CONVERT(int,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))) n FROM sys.all_objects)
  INSERT INTO dw.FactOpeningUnit(OpeningKey,UnitLabel,FloorNumber,ForecastReadyDate,ReadyDate,SignedBeds)
  SELECT o.OpeningKey,N'P2-'+CONVERT(nvarchar(4),f.Floor*100+(N.n-1)%12+1),CONVERT(tinyint,f.Floor),
         DATEADD(DAY,CASE WHEN f.Floor>=4 THEN 8+(N.n%12) ELSE -20+(N.n%10) END,o.PlannedOpenDate),NULL,CASE WHEN N.n%3=0 THEN 0 ELSE 4 END
  FROM dw.FactOpening o CROSS JOIN N AS N CROSS APPLY(SELECT 1+(N.n-1)/12 Floor)f;

  INSERT INTO dw.FactPunchWeek(OpeningKey,WeekStart,OpenItems)
  SELECT o.OpeningKey,DATEADD(WEEK,v.n,CONVERT(date,'20261102')),v.Items FROM dw.FactOpening o
  CROSS JOIN(VALUES(0,212),(1,236),(2,251),(3,244),(4,263),(5,258),(6,249))v(n,Items);
 END
 COMMIT TRANSACTION;
 PRINT N'opening a new building (industry expansion V3i, E27) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
