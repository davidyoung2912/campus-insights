/*
Campus Insights - management agreements (industry expansion V3d, E12) (db/seed/85-v3-agreements.sql)
Run after db/01-schema.sql and the earlier seeds. Agreements with fictional owners, a year of fees and service results, onboarding and owner requests. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactAgreement)
 BEGIN
  /* Six properties managed for owners. S-003 misses on work orders, W-003 is being onboarded and C-003's agreement needs notice soon. */
  INSERT INTO dw.FactAgreement(AgreementCode,PropertyKey,OwnerName,FeePercent,StartDate,EndDate,NoticeDays)
  SELECT N'MA-'+p.PropertyCode,p.PropertyKey,v.Owner,v.Fee,v.Starts,v.Ends,v.Notice
  FROM dw.DimProperty p JOIN(VALUES
    (N'C-001',N'Lakeshore Campus Partnership',3.25,CONVERT(date,'20210801'),CONVERT(date,'20310731'),180),
    (N'C-003',N'Prairie Joint Venture',3.75,CONVERT(date,'20220401'),CONVERT(date,'20270630'),120),
    (N'S-003',N'Bayport Joint Venture',3.75,CONVERT(date,'20220801'),CONVERT(date,'20280731'),120),
    (N'W-002',N'Meridian Student Fund',3.50,CONVERT(date,'20230101'),CONVERT(date,'20271231'),90),
    (N'W-003',N'Southbank Venture Holdings',4.00,CONVERT(date,'20260901'),CONVERT(date,'20310831'),180),
    (N'E-002',N'River City Housing Trust',3.50,CONVERT(date,'20240801'),CONVERT(date,'20290731'),90))v(Code,Owner,Fee,Starts,Ends,Notice) ON v.Code=p.PropertyCode;

  ;WITH M AS(SELECT v.MonthStart,v.n FROM(VALUES(CONVERT(date,'20251201'),1),('20260101',2),('20260201',3),('20260301',4),('20260401',5),('20260501',6),('20260601',7),('20260701',8),('20260801',9),('20260901',10),('20261001',11),('20261101',12))v(MonthStart,n)),
  K AS(SELECT v.Code,v.Threshold,v.Higher,v.Base,v.Cost FROM(VALUES(N'OCCUPANCY',0.90,1,0.945,6000),(N'ORDERS_ON_TIME',0.85,1,0.895,3500),(N'COLLECTIONS',0.96,1,0.978,4000),(N'RESIDENT_SCORE',0.72,1,0.775,2500))v(Code,Threshold,Higher,Base,Cost)),
  X AS(SELECT a.AgreementKey,a.AgreementCode,M.MonthStart,K.Code,K.Threshold,K.Higher,K.Cost,
         CONVERT(decimal(9,6),K.Base+((a.AgreementKey*7+M.n*3+LEN(K.Code))%9-4)*0.004
           -CASE WHEN a.AgreementCode=N'MA-S-003' AND K.Code=N'ORDERS_ON_TIME' AND M.n>=9 THEN 0.085 WHEN a.AgreementCode=N'MA-E-002' AND K.Code=N'COLLECTIONS' AND M.n>=11 THEN 0.028 ELSE 0 END) Actual
       FROM dw.FactAgreement a CROSS JOIN M AS M CROSS JOIN K AS K WHERE a.StartDate<=M.MonthStart)
  INSERT INTO dw.FactServiceResult(AgreementKey,MonthStart,MeasureCode,Actual,Threshold,HigherIsBetter,Deduction)
  SELECT X.AgreementKey,X.MonthStart,X.Code,X.Actual,X.Threshold,X.Higher,CASE WHEN X.Actual<X.Threshold THEN X.Cost ELSE 0 END FROM X AS X;

  /* The fee is a share of a month's rent roll; the incentive is paid in the months every measure was met. */
  INSERT INTO dw.FactAgreementFee(AgreementKey,MonthStart,BaseFee,IncentiveFee,Deduction)
  SELECT a.AgreementKey,r.MonthStart,CONVERT(decimal(19,4),ROUND(p.TotalBedCapacity*900*a.FeePercent/100,0)),
         CASE WHEN SUM(r.Deduction)=0 THEN CONVERT(decimal(19,4),p.TotalBedCapacity*4) ELSE 0 END,SUM(r.Deduction)
  FROM dw.FactServiceResult r JOIN dw.FactAgreement a ON a.AgreementKey=r.AgreementKey JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey
  GROUP BY a.AgreementKey,a.FeePercent,p.TotalBedCapacity,r.MonthStart;

  INSERT INTO dw.FactOnboardingTask(AgreementKey,TaskCode,Title,DueDate,CompletedDate)
  SELECT a.AgreementKey,v.Code,v.Title,v.Due,v.Done FROM dw.FactAgreement a CROSS JOIN(VALUES
    (N'ACCOUNTS',N'Set up the owner accounts',CONVERT(date,'20260930'),CONVERT(date,'20260924')),
    (N'CONTRACTS',N'Move the service contracts',CONVERT(date,'20261031'),CONVERT(date,'20261104')),
    (N'STAFF',N'Hire the site team',CONVERT(date,'20261115'),CONVERT(date,'20261110')),
    (N'INSURANCE',N'Confirm insurance naming',CONVERT(date,'20261215'),NULL),
    (N'REPORTING',N'Agree the monthly report',CONVERT(date,'20270115'),NULL))v(Code,Title,Due,Done)
  WHERE a.AgreementCode=N'MA-W-003';

  INSERT INTO dw.FactOwnerRequest(RequestCode,AgreementKey,TopicCode,RaisedDate,DueDate,AnsweredDate)
  SELECT v.Code,a.AgreementKey,v.Topic,v.Raised,v.Due,v.Answered FROM dw.FactAgreement a JOIN(VALUES
    (N'OR-001',N'MA-S-003',N'SERVICE_LEVELS',CONVERT(date,'20261202'),CONVERT(date,'20261216'),NULL),
    (N'OR-002',N'MA-C-001',N'BUDGET',CONVERT(date,'20261110'),CONVERT(date,'20261124'),CONVERT(date,'20261120')),
    (N'OR-003',N'MA-W-002',N'CAPITAL_PLAN',CONVERT(date,'20261214'),CONVERT(date,'20270108'),NULL),
    (N'OR-004',N'MA-C-003',N'RENEWAL_TERMS',CONVERT(date,'20261209'),CONVERT(date,'20261230'),NULL),
    (N'OR-005',N'MA-E-002',N'ARREARS',CONVERT(date,'20261218'),CONVERT(date,'20270105'),NULL))v(Code,Agreement,Topic,Raised,Due,Answered) ON v.Agreement=a.AgreementCode;
 END
 COMMIT TRANSACTION;
 PRINT N'management agreements (industry expansion V3d, E12) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
