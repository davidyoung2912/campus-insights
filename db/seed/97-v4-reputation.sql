/*
Campus Insights - reputation and public reviews (industry expansion V4d, E20) (db/seed/97-v4-reputation.sql)
Run after db/01-schema.sql and the earlier seeds. Two years of invented star ratings by channel and monthly theme counts. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactPublicReview)
 BEGIN
  /* Four reviews a month a property. S-002 slides over the autumn of 2026, mostly on maintenance, and leaves low reviews unanswered. */
  ;WITH M AS(SELECT TOP(33) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20250101')) MonthStart FROM sys.all_columns),
  R AS(SELECT p.PropertyKey,p.PropertyCode,M.MonthStart,v.n,(p.PropertyKey*41+MONTH(M.MonthStart)*13+YEAR(M.MonthStart)*3+v.n*29) h
       FROM dw.DimProperty p CROSS JOIN M AS M CROSS JOIN(VALUES(1),(2),(3),(4))v(n)),
  S AS(SELECT R.PropertyKey,R.PropertyCode,R.MonthStart,R.n,R.h,DATEADD(DAY,CONVERT(int,(R.h*7)%27),R.MonthStart) Posted,
         CASE WHEN R.PropertyCode=N'S-002' AND R.MonthStart>=CONVERT(date,'20260801') THEN CASE WHEN R.MonthStart>=CONVERT(date,'20261001') THEN 1+R.h%2 ELSE 2+R.h%2 END ELSE CHOOSE(1+CONVERT(int,R.h%8),5,4,4,5,3,4,2,5) END Stars FROM R AS R)
  INSERT INTO dw.FactPublicReview(ReviewCode,PropertyKey,ChannelCode,PostedDate,Stars,ThemeCode,RespondedDate)
  SELECT N'PR-'+S.PropertyCode+N'-'+CONVERT(nvarchar(6),S.MonthStart,112)+N'-'+CONVERT(nvarchar(2),S.n),S.PropertyKey,CHOOSE(1+CONVERT(int,S.h%3),N'SEARCH',N'LISTING',N'SOCIAL'),S.Posted,CONVERT(tinyint,S.Stars),
         CASE WHEN S.PropertyCode=N'S-002' AND S.Stars<=3 THEN N'MAINTENANCE' ELSE CHOOSE(1+CONVERT(int,(S.h*5)%6),N'MAINTENANCE',N'STAFF',N'NOISE',N'INTERNET',N'VALUE',N'CLEANLINESS') END,
         CASE WHEN S.PropertyCode=N'S-002' AND S.Stars<=2 AND S.MonthStart>=CONVERT(date,'20261001') THEN NULL WHEN S.h%9=0 THEN NULL ELSE DATEADD(DAY,1+CONVERT(int,S.h%8),S.Posted) END
  FROM S AS S;

  INSERT INTO dw.FactReviewTheme(PropertyKey,MonthStartDate,ThemeCode,PraiseCount,CriticiseCount)
  SELECT r.PropertyKey,DATEFROMPARTS(YEAR(r.PostedDate),MONTH(r.PostedDate),1),r.ThemeCode,SUM(CASE WHEN r.Stars>=4 THEN 1 ELSE 0 END),SUM(CASE WHEN r.Stars<=3 THEN 1 ELSE 0 END)
  FROM dw.FactPublicReview r GROUP BY r.PropertyKey,DATEFROMPARTS(YEAR(r.PostedDate),MONTH(r.PostedDate),1),r.ThemeCode;
 END
 COMMIT TRANSACTION;
 PRINT N'reputation and public reviews (industry expansion V4d, E20) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
