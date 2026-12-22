/*
Campus Insights - property tax (industry expansion V3a, E9) (db/seed/82-v3-tax.sql)
Run after db/01-schema.sql and the earlier seeds. Three years of assessments, rates, notices and appeal dates for every property. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactTaxAssessment)
 BEGIN
  /* Notices go out in November, appeals close sixty days later and bills are due at the end of January. W-001 is reassessed sharply in 2026. */
  ;WITH P AS(SELECT p.PropertyKey,p.PropertyCode,CONVERT(decimal(19,4),p.TotalBedCapacity*(82000+(p.PropertyKey%5)*4000)) Base,CONVERT(decimal(9,6),0.0112+(p.PropertyKey%4)*0.0011) Rate FROM dw.DimProperty p),
  A AS(SELECT P.PropertyKey,P.PropertyCode,P.Rate,Y.Yr,Y.Step,
         CONVERT(decimal(19,4),ROUND(P.Base*(1+Y.Step*(0.03+(P.PropertyKey%3)*0.01))*CASE WHEN P.PropertyCode=N'W-001' AND Y.Yr=2026 THEN 1.21 ELSE 1 END,-3)) Assessed,
         CONVERT(decimal(19,4),ROUND(P.Base*(1+Y.Step*0.035)*P.Rate,0)) Budget,
         DATEFROMPARTS(Y.Yr,11,3+CONVERT(int,(P.PropertyKey*7)%20)) Notice
       FROM P CROSS JOIN (VALUES(2024,0),(2025,1),(2026,2))Y(Yr,Step))
  INSERT INTO dw.FactTaxAssessment(PropertyKey,TaxYear,AssessedValue,TaxRate,BudgetTax,NoticeDate,AppealDeadline,PaymentDueDate,FiledDate,DecidedDate,ResultCode,ReducedValue)
  SELECT A.PropertyKey,A.Yr,A.Assessed,A.Rate,A.Budget,A.Notice,DATEADD(DAY,CASE WHEN A.PropertyCode=N'W-001' THEN 45 ELSE 60 END,A.Notice),DATEFROMPARTS(A.Yr+1,1,31),
         CASE WHEN H.Appealed=1 THEN DATEADD(DAY,30,A.Notice) END,
         CASE WHEN H.Appealed=1 THEN DATEFROMPARTS(A.Yr+1,4,15) END,
         CASE WHEN H.Appealed=1 THEN CHOOSE(1+CONVERT(int,(A.PropertyKey+A.Step)%3),N'WON',N'SETTLED',N'LOST') END,
         CASE WHEN H.Appealed=1 AND (A.PropertyKey+A.Step)%3<>2 THEN CONVERT(decimal(19,4),ROUND(A.Assessed*CASE WHEN (A.PropertyKey+A.Step)%3=0 THEN 0.91 ELSE 0.95 END,-3)) END
  FROM A CROSS APPLY(SELECT CASE WHEN A.Yr<2026 AND (A.PropertyKey+A.Yr)%4=0 THEN 1 ELSE 0 END Appealed)H;
 END
 COMMIT TRANSACTION;
 PRINT N'property tax (industry expansion V3a, E9) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
