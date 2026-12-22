/*
Campus Insights - access, keys and site security (industry expansion V4h, E24) (db/seed/101-v4-access.sql)
Run after db/01-schema.sql and the earlier seeds. Doors, cameras and lights on a schematic site with their faults, a year of lockout times, keys due back at move-out and weekly patrol hours. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactSiteSpot)
 BEGIN
  INSERT INTO dw.FactSiteSpot(SpotCode,PropertyKey,KindCode,SpotName,PlanX,PlanY)
  SELECT p.PropertyCode+N'-'+v.Code,p.PropertyKey,v.Kind,v.Name,v.X,v.Y FROM dw.DimProperty p CROSS JOIN(VALUES
   (N'D1',N'DOOR',N'Front entry',20,30),(N'D2',N'DOOR',N'Garage door',75,75),(N'D3',N'DOOR',N'Clubhouse door',35,70),
   (N'C1',N'CAMERA',N'Lobby camera',24,26),(N'C2',N'CAMERA',N'Garage camera',80,70),(N'L1',N'LIGHT',N'Courtyard light',50,50),(N'L2',N'LIGHT',N'Path light',62,18))v(Code,Kind,Name,X,Y);

  /* Faults over a year. The front entry at S-004 is open now, and its garage camera has failed repeatedly. */
  ;WITH N AS(SELECT TOP(4) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  F AS(SELECT s.SiteSpotKey,s.SpotCode,N.n,DATEADD(DAY,CONVERT(int,(s.SiteSpotKey*67+N.n*89)%420),CONVERT(date,'20251101')) Opened,CONVERT(int,1+(s.SiteSpotKey+N.n)%5) Span
       FROM dw.FactSiteSpot s CROSS JOIN N AS N WHERE (s.SiteSpotKey+N.n)%2=0)
  INSERT INTO dw.FactSiteFault(FaultCode,SiteSpotKey,OpenedDate,ClosedDate)
  SELECT N'SF-'+F.SpotCode+N'-'+CONVERT(nvarchar(4),F.n),F.SiteSpotKey,F.Opened,CASE WHEN F.Opened>=CONVERT(date,'20261122') THEN NULL ELSE DATEADD(DAY,F.Span,F.Opened) END FROM F AS F;
  INSERT INTO dw.FactSiteFault(FaultCode,SiteSpotKey,OpenedDate,ClosedDate)
  SELECT N'SF-'+s.SpotCode+N'-X'+CONVERT(nvarchar(4),v.n),s.SiteSpotKey,CONVERT(date,v.Opened),CONVERT(date,v.Closed) FROM dw.FactSiteSpot s
  JOIN(VALUES(N'S-004-D1',1,N'20261119',NULL),(N'S-004-C2',1,N'20261012',N'20261019'),(N'S-004-C2',2,N'20261103',N'20261111'),(N'S-004-C2',3,N'20261126',NULL))v(Spot,n,Opened,Closed) ON v.Spot=s.SpotCode;

  ;WITH N AS(SELECT TOP(220) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns)
  INSERT INTO dw.FactLockout(PropertyKey,OccurredAtUtc)
  SELECT p.PropertyKey,DATEADD(HOUR,CONVERT(int,CASE WHEN (p.PropertyKey+N.n)%3=0 THEN 1+(N.n%3) ELSE 8+(p.PropertyKey*7+N.n*11)%16 END),CONVERT(datetime2(0),DATEADD(DAY,CONVERT(int,(p.PropertyKey*29+N.n*43)%430),CONVERT(date,'20251001'))))
  FROM dw.DimProperty p CROSS JOIN N AS N WHERE N.n<=p.TotalBedCapacity/5;

  /* Keys and fobs due back at the August 2026 move-out. At E-004 and S-004 many fobs were never deactivated. */
  ;WITH N AS(SELECT TOP(120) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  K AS(SELECT p.PropertyKey,p.PropertyCode,N.n,(p.PropertyKey*37+N.n*17) h,DATEADD(DAY,CONVERT(int,N.n%10),CONVERT(date,'20260801')) MovedOut FROM dw.DimProperty p CROSS JOIN N AS N)
  INSERT INTO dw.FactAccessKey(KeyCode,PropertyKey,KindCode,MoveOutDate,ReturnedDate,DeactivatedDate)
  SELECT N'AK-'+K.PropertyCode+N'-'+CONVERT(nvarchar(6),K.n),K.PropertyKey,CASE WHEN K.n%2=0 THEN N'FOB' ELSE N'KEY' END,K.MovedOut,
         CASE WHEN K.h%11=0 THEN NULL ELSE DATEADD(DAY,CONVERT(int,K.h%20),K.MovedOut) END,
         CASE WHEN K.n%2=0 AND K.PropertyCode IN(N'E-004',N'S-004') AND K.h%3=0 THEN NULL WHEN K.n%2=0 THEN DATEADD(DAY,1+CONVERT(int,K.h%4),K.MovedOut) ELSE NULL END
  FROM K AS K;

  ;WITH W AS(SELECT TOP(60) DATEADD(WEEK,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20251006')) WeekStart FROM sys.all_columns)
  INSERT INTO dw.FactPatrolWeek(PropertyKey,WeekStartDate,PlannedHours,DoneHours)
  SELECT p.PropertyKey,W.WeekStart,40,CASE WHEN p.PropertyCode=N'S-004' AND W.WeekStart>=CONVERT(date,'20261005') THEN 24 ELSE CONVERT(int,37+(p.PropertyKey+DATEPART(WEEK,W.WeekStart))%5) END
  FROM dw.DimProperty p CROSS JOIN W AS W;
 END
 COMMIT TRANSACTION;
 PRINT N'access, keys and site security (industry expansion V4h, E24) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
