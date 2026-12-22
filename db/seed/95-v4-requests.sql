/*
Campus Insights - resident requests and response (industry expansion V4b, E18) (db/seed/95-v4-requests.sql)
Run after db/01-schema.sql and the earlier seeds. Fourteen months of coded resident requests with reply and close times. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactServiceRequest)
 BEGIN
  /* About one request for every twenty beds a month. S-004 answers slowly, and internet requests spike at C-002 in November 2026. */
  ;WITH N AS(SELECT TOP(400) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  R AS(SELECT p.PropertyKey,p.PropertyCode,N.n,(p.PropertyKey*97+N.n*131) h,(p.PropertyKey*7+N.n*53) k FROM dw.DimProperty p CROSS JOIN N AS N WHERE N.n<=p.TotalBedCapacity/3),
  S AS(SELECT R.PropertyKey,R.PropertyCode,R.n,R.h,R.k,CHOOSE(1+CONVERT(int,R.h%9),N'MAINTENANCE',N'MAINTENANCE',N'MAINTENANCE',N'BILLING',N'ACCESS',N'NOISE',N'PACKAGE',N'INTERNET',N'OTHER') Topic,
         DATEADD(MINUTE,CONVERT(int,(8+(R.k%13))*60+(R.h%60)),CONVERT(datetime2(0),DATEADD(DAY,CONVERT(int,(R.h*11)%425),CONVERT(date,'20251101')))) Opened FROM R AS R
        UNION ALL SELECT R.PropertyKey,R.PropertyCode,1000+R.n,R.h,R.k,N'INTERNET',DATEADD(MINUTE,CONVERT(int,1080+(R.h%240)),CONVERT(datetime2(0),DATEADD(DAY,CONVERT(int,R.n%20),CONVERT(date,'20261110')))) FROM R AS R WHERE R.PropertyCode=N'C-002' AND R.n<=60),
  T AS(SELECT S.PropertyKey,S.PropertyCode,S.n,S.Topic,S.Opened,S.h,CONVERT(int,(15+(S.h*29)%600)*CASE WHEN S.PropertyCode=N'S-004' THEN 4 ELSE 1 END) Reply FROM S AS S)
  INSERT INTO dw.FactServiceRequest(RequestCode,PropertyKey,TopicCode,ChannelCode,OpenedAtUtc,FirstReplyAtUtc,ClosedAtUtc,OutcomeCode)
  SELECT N'SR-'+T.PropertyCode+N'-'+CONVERT(nvarchar(12),T.n),T.PropertyKey,T.Topic,CHOOSE(1+CONVERT(int,T.h%4),N'APP',N'APP',N'DESK',N'PHONE'),T.Opened,
         CASE WHEN T.h%23=0 THEN NULL ELSE DATEADD(MINUTE,T.Reply,T.Opened) END,
         CASE WHEN T.h%23=0 THEN NULL ELSE DATEADD(MINUTE,T.Reply+60+CONVERT(int,(T.h*13)%4000),T.Opened) END,
         CASE WHEN T.h%23=0 THEN NULL WHEN T.Topic=N'MAINTENANCE' THEN N'WORK_ORDER' WHEN T.h%17=0 THEN N'ESCALATED' ELSE N'ANSWERED' END
  FROM T AS T;
 END
 COMMIT TRANSACTION;
 PRINT N'resident requests and response (industry expansion V4b, E18) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
