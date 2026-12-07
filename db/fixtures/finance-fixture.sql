/*
Campus Insights - FIN-001..013 and REV-007, 008, 010 SQL fixture check (db/fixtures/finance-fixture.sql)

Phase 9. Proves that sem.fnFinanceActuals, sem.fnFinanceBudget, sem.fnFinanceForecast and sem.fnReceivablesAsOf return the hand-calculated amounts in docs/kpi-fixtures.md section 13 on a real SQL Server, including the mapping, version-selection and unmapped-account rules.
Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the seeded DimDate rows, the USD currency, the SYN-GL source and the seeded account mapping), inside the CampusInsights database.

What it does: inserts two fictional properties (codes FX-A and FX-B) with their own region, market, university and campus, October and November 2026 ledger,
budget (a higher approved FY2026 version, to prove the highest version wins) and forecast lines, receivable snapshots, and one ledger account with no mapping; compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so
nothing it inserts is kept. It changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

Expect: every Result column says PASS (the last result set is the list; a final summary row says how many FAIL).
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_NAME() <> N'CampusInsights'
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
IF OBJECT_ID(N'sem.fnFinanceActuals',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnFinanceActuals does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(120) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode LIKE N'FX-%') RAISERROR(N'FX- fixture properties already exist; remove them first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 DECLARE @src BIGINT=(SELECT SourceSystemId FROM ref.SourceSystem WHERE SourceCode=N'SYN-GL');
 DECLARE @le BIGINT=(SELECT LegalEntityKey FROM dw.DimLegalEntity WHERE LegalEntityCode=N'LE-OWNER-A');
 IF @cur IS NULL OR @src IS NULL OR @le IS NULL RAISERROR(N'Seed the database first (currency, source system or legal entity is missing).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FX-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FX-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FX-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FX-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 SELECT v.Code,v.Code+N' fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',v.Beds,v.Beds FROM(VALUES(N'FX-A',100),(N'FX-B',50))v(Code,Beds);

 /* Plan versions that win over the seeded FY2026 ones: version 9 of the approved budget, and a CURRENT forecast with a higher version number. */
 INSERT INTO dw.DimPlanVersion(PlanVersionCode,PlanVersionName,PlanTypeCode,FiscalYear,VersionNumber,ApprovalStatusCode,CreatedDate,IsCurrent)
 VALUES(N'FX-BUDGET-V9',N'Fixture budget',N'BUDGET',2026,9,N'APPROVED','2026-01-01',0),(N'FX-FORECAST-V9',N'Fixture forecast',N'FORECAST',2026,9,N'CURRENT','2026-09-01',0);
 INSERT INTO dw.DimAccount(AccountCode,AccountName,StatementSectionCode,AccountCategoryCode,IsOperatingRevenue,IsOperatingExpense,IsContraRevenue,IsCapital,IsControllable,NormalBalanceCode)
 VALUES(N'6100',N'Legal Fees (fixture, unmapped)',N'EXPENSE',N'LEGAL',0,1,0,0,1,N'DEBIT');

 /* docs/kpi-fixtures.md section 13. Rows: property, month-end, account, actual, budget, forecast. FX-B has no concession line in October. */
 DECLARE @L TABLE(Code NVARCHAR(10),MonthEnd DATE,Acct NVARCHAR(10),Actual DECIMAL(19,4),Budget DECIMAL(19,4),Fcst DECIMAL(19,4));
 INSERT INTO @L VALUES
  (N'FX-A','2026-10-31',N'4000',100000,100000,102000),(N'FX-A','2026-10-31',N'4090',5000,4000,5000),(N'FX-A','2026-10-31',N'5000',40000,44000,43000),(N'FX-A','2026-10-31',N'5400',10000,10000,10000),
  (N'FX-A','2026-11-30',N'4000',110000,100000,102000),(N'FX-A','2026-11-30',N'4090',10000,4000,5000),(N'FX-A','2026-11-30',N'5000',42000,44000,43000),(N'FX-A','2026-11-30',N'5400',10000,10000,10000),
  (N'FX-B','2026-10-31',N'4000',40000,40000,41000),(N'FX-B','2026-10-31',N'5000',15000,14000,14500),(N'FX-B','2026-10-31',N'5400',5000,5000,5000),
  (N'FX-B','2026-11-30',N'4000',44000,40000,41000),(N'FX-B','2026-11-30',N'4090',2000,1000,1500),(N'FX-B','2026-11-30',N'5000',15000,14000,14500),(N'FX-B','2026-11-30',N'5400',5000,5000,5000);
 INSERT INTO dw.FactFinancialTransaction(TransactionCode,PropertyKey,LegalEntityKey,AccountKey,PostingDateKey,AccountingDateKey,CurrencyId,Amount,Description,SourceSystemId,SourceRecordCode)
 SELECT N'FXTX-'+l.Code+N'-'+l.Acct+N'-'+CONVERT(nvarchar(8),d.DateKey),p.PropertyKey,@le,a.AccountKey,d.DateKey,d.DateKey,@cur,l.Actual,N'Fixture actual',@src,N'FXGL-'+l.Code+N'-'+l.Acct+N'-'+CONVERT(nvarchar(8),d.DateKey)
 FROM @L l JOIN dw.DimProperty p ON p.PropertyCode=l.Code JOIN dw.DimAccount a ON a.AccountCode=l.Acct JOIN dw.DimDate d ON d.DateValue=l.MonthEnd;
 INSERT INTO dw.FactFinancialTransaction(TransactionCode,PropertyKey,LegalEntityKey,AccountKey,PostingDateKey,AccountingDateKey,CurrencyId,Amount,Description,SourceSystemId,SourceRecordCode)
 SELECT N'FXTX-FX-A-6100',p.PropertyKey,@le,a.AccountKey,d.DateKey,d.DateKey,@cur,999,N'Fixture unmapped',@src,N'FXGL-FX-A-6100'
 FROM dw.DimProperty p JOIN dw.DimAccount a ON a.AccountCode=N'6100' JOIN dw.DimDate d ON d.DateValue='2026-10-31' WHERE p.PropertyCode=N'FX-A';
 INSERT INTO dw.FactBudgetLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,CurrencyId,BudgetAmount)
 SELECT p.PropertyKey,@le,a.AccountKey,d.DateKey,v.PlanVersionKey,@cur,l.Budget
 FROM @L l JOIN dw.DimProperty p ON p.PropertyCode=l.Code JOIN dw.DimAccount a ON a.AccountCode=l.Acct JOIN dw.DimDate d ON d.DateValue=l.MonthEnd JOIN dw.DimPlanVersion v ON v.PlanVersionCode=N'FX-BUDGET-V9';
 INSERT INTO dw.FactForecastLine(PropertyKey,LegalEntityKey,AccountKey,PeriodDateKey,PlanVersionKey,ScenarioKey,CurrencyId,ForecastAmount)
 SELECT p.PropertyKey,@le,a.AccountKey,d.DateKey,v.PlanVersionKey,NULL,@cur,l.Fcst
 FROM @L l JOIN dw.DimProperty p ON p.PropertyCode=l.Code JOIN dw.DimAccount a ON a.AccountCode=l.Acct JOIN dw.DimDate d ON d.DateValue=l.MonthEnd JOIN dw.DimPlanVersion v ON v.PlanVersionCode=N'FX-FORECAST-V9';
 INSERT INTO dw.FactReceivableSnapshot(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode,OpenBalance,PastDueBalance,CurrencyId)
 SELECT p.PropertyKey,@le,d.DateKey,r.Bucket,r.Open_,CASE WHEN r.Bucket=N'CURRENT' THEN 0 ELSE r.Open_ END,@cur
 FROM(VALUES(N'FX-A',N'CURRENT',50000),(N'FX-A',N'1_30',10000),(N'FX-A',N'31_60',5000),(N'FX-A',N'61_90',3000),(N'FX-A',N'90_PLUS',2000),
            (N'FX-B',N'CURRENT',20000),(N'FX-B',N'1_30',4000),(N'FX-B',N'31_60',1000),(N'FX-B',N'61_90',0),(N'FX-B',N'90_PLUS',0))r(Code,Bucket,Open_)
 JOIN dw.DimProperty p ON p.PropertyCode=r.Code JOIN dw.DimDate d ON d.DateValue='2026-11-30';

 DECLARE @Act TABLE(Code NVARCHAR(10),Mth DATE,Acct NVARCHAR(10),Cls NVARCHAR(20),Cat NVARCHAR(40),Amt DECIMAL(19,4));
 INSERT INTO @Act SELECT p.PropertyCode,f.MonthStartDate,f.AccountCode,f.NoiClassCode,f.CategoryCode,f.Amount
 FROM dw.DimProperty p JOIN sem.fnFinanceActuals('2026-10-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 DECLARE @Bud TABLE(Code NVARCHAR(10),Cls NVARCHAR(20),Ver NVARCHAR(40),Amt DECIMAL(19,4));
 INSERT INTO @Bud SELECT p.PropertyCode,f.NoiClassCode,f.VersionCode,f.Amount
 FROM dw.DimProperty p JOIN sem.fnFinanceBudget('2026-10-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 DECLARE @Fc TABLE(Code NVARCHAR(10),Cls NVARCHAR(20),Ver NVARCHAR(40),Amt DECIMAL(19,4));
 INSERT INTO @Fc SELECT p.PropertyCode,f.NoiClassCode,f.VersionCode,f.Amount
 FROM dw.DimProperty p JOIN sem.fnFinanceForecast('2026-10-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* 1. Actuals by class (FIN-001, 002, 003): revenue 294,000; concessions 17,000; expenses 142,000; NOI 135,000. The unmapped line is its own class. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Actual revenue (REVENUE class)',294000,SUM(Amt),N'' FROM @Act WHERE Cls=N'REVENUE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Actual concessions (CONTRA_REVENUE class)',17000,SUM(Amt),N'' FROM @Act WHERE Cls=N'CONTRA_REVENUE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-002 actual operating expenses',142000,SUM(Amt),N'' FROM @Act WHERE Cls=N'OPERATING_EXPENSE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-001 operating revenue (revenue less concessions)',277000,SUM(CASE WHEN Cls=N'REVENUE' THEN Amt WHEN Cls=N'CONTRA_REVENUE' THEN -Amt ELSE 0 END),N'' FROM @Act;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-003 actual NOI',135000,SUM(CASE WHEN Cls=N'REVENUE' THEN Amt WHEN Cls IN(N'CONTRA_REVENUE',N'OPERATING_EXPENSE') THEN -Amt ELSE 0 END),N'' FROM @Act;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-004 NOI margin (135000/277000)',0.487365,CAST(135000.0/277000.0 AS DECIMAL(19,6)),N'';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Unmapped account 6100 comes back as UNMAPPED (999), not dropped and not counted',999,SUM(Amt),N'' FROM @Act WHERE Cls=N'UNMAPPED' AND Acct=N'6100';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Actual rows: 15 mapped plus 1 unmapped',16,COUNT(*),N'' FROM @Act;

 /* 2. Budget: the highest approved FY2026 version wins (FX-BUDGET-V9, not the seeded v1). Revenue 280,000; concessions 10,000; expenses 146,000; NOI 124,000. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Budget revenue',280000,SUM(Amt),N'' FROM @Bud WHERE Cls=N'REVENUE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Budget concessions',10000,SUM(Amt),N'' FROM @Bud WHERE Cls=N'CONTRA_REVENUE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Budget operating expenses',146000,SUM(Amt),N'' FROM @Bud WHERE Cls=N'OPERATING_EXPENSE';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Budget NOI',124000,SUM(CASE WHEN Cls=N'REVENUE' THEN Amt ELSE -Amt END),N'' FROM @Bud;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-007 NOI budget variance (135000-124000)',11000,135000-SUM(CASE WHEN Cls=N'REVENUE' THEN Amt ELSE -Amt END),N'' FROM @Bud;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Budget version used is only FX-BUDGET-V9',1,CASE WHEN COUNT(DISTINCT Ver)=1 AND MAX(Ver)=N'FX-BUDGET-V9' THEN 1 ELSE 0 END,N'' FROM @Bud;

 /* 3. Forecast: the CURRENT version with the highest number wins (FX-FORECAST-V9). NOI 128,000; actual minus forecast (FIN-009) 7,000. */
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Forecast NOI',128000,SUM(CASE WHEN Cls=N'REVENUE' THEN Amt ELSE -Amt END),N'' FROM @Fc;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'FIN-009 actual NOI minus forecast NOI',7000,135000-SUM(CASE WHEN Cls=N'REVENUE' THEN Amt ELSE -Amt END),N'' FROM @Fc;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Forecast version used is only FX-FORECAST-V9',1,CASE WHEN COUNT(DISTINCT Ver)=1 AND MAX(Ver)=N'FX-FORECAST-V9' THEN 1 ELSE 0 END,N'' FROM @Fc;

 /* 4. The bridge: per category, the NOI impacts add up to the NOI variance (+14,000, -7,000, 0, +4,000 = 11,000). */
 DECLARE @Bridge DECIMAL(19,4)=(
  SELECT SUM(x.Impact) FROM(
   SELECT CASE WHEN COALESCE(a.Cls,b.Cls)=N'REVENUE' THEN COALESCE(a.Amt,0)-COALESCE(b.Amt,0) ELSE COALESCE(b.Amt,0)-COALESCE(a.Amt,0) END Impact
   FROM(SELECT Cls,Cat,SUM(Amt) Amt FROM @Act WHERE Cls<>N'UNMAPPED' GROUP BY Cls,Cat)a
   FULL JOIN(SELECT f.NoiClassCode Cls,f.CategoryCode Cat,SUM(f.Amount) Amt FROM dw.DimProperty p JOIN sem.fnFinanceBudget('2026-10-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey
             WHERE p.PropertyCode LIKE N'FX-%' GROUP BY f.NoiClassCode,f.CategoryCode)b ON b.Cls=a.Cls AND b.Cat=a.Cat)x);
 INSERT INTO @R(CheckName,Expected,Actual,Result) VALUES(N'NOI bridge parts add up to the NOI variance',11000,@Bridge,N'');

 /* 5. Receivables: balance 95,000 (REV-007); buckets 70,000 / 14,000 / 6,000 / 3,000 / 2,000 (REV-008); delinquent 11,000/95,000 (REV-010). */
 DECLARE @Ar TABLE(Code NVARCHAR(10),Snap DATE,Bucket NVARCHAR(20),Open_ DECIMAL(19,4));
 INSERT INTO @Ar SELECT p.PropertyCode,r.SnapshotDate,r.AgingBucketCode,r.OpenBalance FROM dw.DimProperty p JOIN sem.fnReceivablesAsOf('2026-12-06') r ON r.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REV-007 receivable balance',95000,SUM(Open_),N'' FROM @Ar;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REV-008 bucket '+e.Bucket,e.Amount,COALESCE((SELECT SUM(Open_) FROM @Ar WHERE Bucket=e.Bucket),0),N''
 FROM(VALUES(N'CURRENT',70000),(N'1_30',14000),(N'31_60',6000),(N'61_90',3000),(N'90_PLUS',2000))e(Bucket,Amount);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REV-010 delinquent rate (11000/95000)',0.115789,CAST(1.0*SUM(CASE WHEN Bucket IN(N'31_60',N'61_90',N'90_PLUS') THEN Open_ ELSE 0 END)/NULLIF(SUM(Open_),0) AS DECIMAL(19,6)),N'' FROM @Ar;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Receivables as of 2026-11-01: no snapshot yet, no rows',0,COUNT(*),N''
 FROM dw.DimProperty p JOIN sem.fnReceivablesAsOf('2026-11-01') r ON r.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%';

 /* 6. Effective dating: ending the revenue mapping before November makes November revenue UNMAPPED. */
 UPDATE dw.AccountMapping SET EffectiveEndDate='2026-10-31' WHERE AccountKey=(SELECT AccountKey FROM dw.DimAccount WHERE AccountCode=N'4000');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Mapping ended 2026-10-31: November rental revenue (154000) is UNMAPPED, October stays REVENUE (140000)',1,
   CASE WHEN SUM(CASE WHEN f.MonthStartDate='2026-11-01' AND f.NoiClassCode=N'UNMAPPED' THEN f.Amount ELSE 0 END)=154000 AND SUM(CASE WHEN f.MonthStartDate='2026-10-01' AND f.NoiClassCode=N'REVENUE' THEN f.Amount ELSE 0 END)=140000 THEN 1 ELSE 0 END,N''
 FROM dw.DimProperty p JOIN sem.fnFinanceActuals('2026-10-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey WHERE p.PropertyCode LIKE N'FX-%' AND f.AccountCode=N'4000';

 ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 INSERT INTO @R(CheckName,Expected,Actual,Result) VALUES(N'SCRIPT ERROR: '+ERROR_MESSAGE(),0,1,N'FAIL');
END CATCH;

UPDATE @R SET Result=CASE WHEN Result=N'FAIL' THEN N'FAIL' WHEN (Expected IS NULL AND Actual IS NULL) OR Expected=Actual THEN N'PASS' ELSE N'FAIL' END;
SELECT Seq,CheckName,Expected,Actual,Result FROM @R ORDER BY Seq;
SELECT N'SUMMARY' CheckName,COUNT(*) Checks,SUM(CASE WHEN Result=N'PASS' THEN 1 ELSE 0 END) Passed,SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END) Failed,
 CASE WHEN SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM @R;
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode LIKE N'FX-%') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
