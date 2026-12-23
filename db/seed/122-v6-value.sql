/*
Campus Insights - demonstration value record history (industry expansion V6e) (db/seed/122-v6-value.sql)
Run after db/01-schema.sql and the other seeds. Invented findings from earlier in the year at every property, already closed, so the quarterly summary has something to show.
Re-running changes nothing that is already there. Everything is fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.ValueFinding)
 BEGIN
  DECLARE @kinds TABLE(KindNo INT PRIMARY KEY, KindCode NVARCHAR(24) NOT NULL, ReviewCode NVARCHAR(16) NOT NULL, Title NVARCHAR(80) NOT NULL, Amount DECIMAL(19,4) NOT NULL);
  INSERT INTO @kinds VALUES
   (0,N'BILLING_DIFFERENCE',N'assurance',N'Charges not billed',420),(1,N'WARRANTY_CLAIM',N'supplychain',N'Repair paid under warranty',780),
   (2,N'UNBILLED_ADDON',N'addons',N'Parking in use and not billed',75),(3,N'TAX_APPEAL_SAVING',N'tax',N'Assessment appeal window',5200),
   (4,N'DEPOSIT_DEADLINE',N'deposits',N'Deposit statement near its deadline',650),(5,N'UTILITY_OVERAGE',N'utilities',N'Use above the resident cap',310);

  ;WITH F AS(
   SELECT k.KindCode, k.ReviewCode, k.Title, p.PropertyKey, p.PropertyCode, k.KindNo, CAST(p.PropertyKey AS INT)+k.KindNo*3+m.MonthNo AS Mix,
          CAST(k.Amount*(1+((p.PropertyKey+m.MonthNo)%5)*0.1) AS DECIMAL(19,4)) AS Amount, DATEADD(MONTH,m.MonthNo,CAST('2026-07-06' AS DATE)) AS FoundDate, m.MonthNo
   FROM dw.DimProperty p CROSS JOIN @kinds k CROSS JOIN (VALUES(0),(1),(2),(3),(4)) m(MonthNo)
   WHERE (p.PropertyKey+k.KindNo+m.MonthNo)%3=0)
  INSERT INTO app.ValueFinding(KindCode,SubjectCode,PropertyKey,ReviewCode,Title,FoundAmount,FoundDate,ActedDate,ClosedDate,BasisCode,ValueAmount,BasisText)
  SELECT KindCode, N'HIST-'+PropertyCode+N'-'+CONVERT(nvarchar(2),KindNo)+N'-'+CONVERT(nvarchar(2),MonthNo), PropertyKey, ReviewCode, Title, Amount, FoundDate,
    CASE WHEN Mix%4<>0 THEN DATEADD(DAY,3+Mix%9,FoundDate) END, DATEADD(DAY,20+Mix%12,FoundDate),
    CASE WHEN Mix%4=0 THEN N'UNKNOWN' WHEN KindNo IN(3,4) THEN N'ESTIMATED' ELSE N'MEASURED' END,
    CASE WHEN Mix%4<>0 THEN Amount END,
    CASE WHEN Mix%4=0 THEN N'Gone without recorded action, so nothing is claimed' WHEN KindNo=3 THEN N'An appeal saving as estimated when found'
         WHEN KindNo=4 THEN N'An amount that was at risk and is no longer, as found' ELSE N'No longer shown by the source after action' END
  FROM F;
 END
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
