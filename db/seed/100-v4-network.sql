/*
Campus Insights - internet and building technology (industry expansion V4g, E23) (db/seed/100-v4-network.sql)
Run after db/01-schema.sql and the earlier seeds. An invented provider promise for each property, daily uptime and speed by building over fifteen months and provider tickets. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactNetworkService)
 BEGIN
  INSERT INTO dw.FactNetworkService(PropertyKey,ProviderName,UptimeTarget,PromisedMbps,CreditPerDay)
  SELECT p.PropertyKey,CHOOSE(1+CONVERT(int,p.PropertyKey%3),N'Northline Fiber (fictional)',N'Campus Wave (fictional)',N'Bluegate Networks (fictional)'),0.9950,CASE WHEN p.PropertyKey%2=0 THEN 500 ELSE 300 END,p.TotalBedCapacity*1.5
  FROM dw.DimProperty p;

  /* C-002 loses service often in November and December 2026 and is slow against its promise. Devices a bed rise over time. */
  ;WITH N AS(SELECT TOP(460) ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 n FROM sys.all_columns a CROSS JOIN sys.all_columns b),
  D AS(SELECT b.BuildingKey,b.PropertyKey,p.PropertyCode,p.TotalBedCapacity,s.PromisedMbps,N.n,DATEADD(DAY,N.n,CONVERT(date,'20251001')) Day,(b.BuildingKey*73+N.n*19) h,
         COUNT(*) OVER(PARTITION BY b.PropertyKey,N.n) Buildings
       FROM dw.DimBuilding b JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey JOIN dw.FactNetworkService s ON s.PropertyKey=b.PropertyKey CROSS JOIN N AS N)
  INSERT INTO dw.FactNetworkDay(BuildingKey,PropertyKey,ServiceDate,UptimeShare,SampleMbps,DeviceCount)
  SELECT D.BuildingKey,D.PropertyKey,D.Day,
         CONVERT(decimal(5,4),CASE WHEN D.PropertyCode=N'C-002' AND D.Day>=CONVERT(date,'20261101') AND D.h%6=0 THEN 0.80 WHEN D.h%97=0 THEN 0.90 WHEN D.h%31=0 THEN 0.99 ELSE 1.0 END),
         CONVERT(int,D.PromisedMbps*(CASE WHEN D.PropertyCode=N'C-002' THEN 45 ELSE 82 END+D.h%15)/100),
         CONVERT(int,D.TotalBedCapacity*(2.1+D.n*0.0015)/D.Buildings)
  FROM D AS D;

  ;WITH N AS(SELECT TOP(14) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  T AS(SELECT p.PropertyKey,p.PropertyCode,N.n,(p.PropertyKey*59+N.n*101) h FROM dw.DimProperty p CROSS JOIN N AS N)
  INSERT INTO dw.FactNetworkTicket(TicketCode,PropertyKey,CauseCode,OpenedDate,ClosedDate)
  SELECT N'NT-'+T.PropertyCode+N'-'+CONVERT(nvarchar(6),T.n),T.PropertyKey,CASE WHEN T.PropertyCode=N'C-002' AND T.n<=7 THEN N'OUTAGE' ELSE CHOOSE(1+CONVERT(int,T.h%5),N'OUTAGE',N'SLOW',N'WIFI',N'HARDWARE',N'ACCOUNT') END,
         o.Opened,CASE WHEN o.Opened>=CONVERT(date,'20261115') THEN NULL ELSE DATEADD(DAY,1+CONVERT(int,T.h%9),o.Opened) END
  FROM T AS T CROSS APPLY(SELECT CASE WHEN T.PropertyCode=N'C-002' AND T.n<=7 THEN DATEADD(DAY,T.n*5,CONVERT(date,'20261101')) ELSE DATEADD(DAY,CONVERT(int,(T.h*7)%430),CONVERT(date,'20251001')) END Opened)o;
 END
 COMMIT TRANSACTION;
 PRINT N'internet and building technology (industry expansion V4g, E23) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
