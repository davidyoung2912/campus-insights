/*
Campus Insights - pricing and collections seed (expansion plan R2) (db/seed/03-pricing-collections.sql)
Run after db/01-schema.sql and db/seed/01-synthetic-seed.sql. All records are fictional. Resident accounts are codes and units, never names.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactRateCard)
 BEGIN
  /* RATE CARD, derived from the leases so the two agree: the average contractual rent per bed by floor plan and academic year, rounded to 5. */
  ;WITH L AS(SELECT u.FloorPlanKey,u.PropertyKey,t.AcademicYearKey,SUM(l.ContractualMonthlyRent)/NULLIF(SUM(CONVERT(decimal(19,4),l.AllocatedBedCount)),0) PerBed
             FROM dw.FactLeaseAgreement l JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.TermTypeCode=N'FALL'
             JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey=l.LeaseKey JOIN dw.DimUnit u ON u.UnitKey=x.UnitKey
             WHERE l.LeaseStatusCode<>N'CANCELLED' GROUP BY u.FloorPlanKey,u.PropertyKey,t.AcademicYearKey)
  INSERT INTO dw.FactRateCard(PropertyKey,FloorPlanKey,AcademicYearKey,MonthlyRatePerBed,EffectiveFromDate)
  SELECT r.PropertyKey,r.FloorPlanKey,r.AcademicYearKey,CONVERT(decimal(19,4),ROUND(r.PerBed/5.0,0)*5),DATEADD(MONTH,-11,y.StartDate)
  FROM L r JOIN dw.DimAcademicYear y ON y.AcademicYearKey=r.AcademicYearKey;

  /* Surveyed comparable properties (all fictional), two surveys. E-004 sits well above its new competitors (SCN-005). */
  INSERT INTO dw.FactMarketComp(PropertyKey,CompCode,CompName,BedroomCount,MonthlyRatePerBed,SurveyedDate,DistanceMiles)
  SELECT p.PropertyKey,c.CompCode,c.CompName,fp.BedroomCount,
         CONVERT(decimal(19,4),ROUND(rc.MonthlyRatePerBed*c.Factor*s.Factor*CASE WHEN p.PropertyCode=N'E-004' THEN 0.89 ELSE 1.0 END,0)),s.SurveyedDate,c.Miles
  FROM dw.DimFloorPlan fp JOIN dw.DimProperty p ON p.PropertyKey=fp.PropertyKey
  JOIN dw.DimAcademicYear y ON y.AcademicYearCode=N'2027-28'
  JOIN dw.FactRateCard rc ON rc.FloorPlanKey=fp.FloorPlanKey AND rc.AcademicYearKey=y.AcademicYearKey
  CROSS JOIN(VALUES(N'CMP-A',N'Northgate Flats',0.965,0.40),(N'CMP-B',N'Ivy Terrace',1.035,0.70),(N'CMP-C',N'College Walk',0.995,1.10))c(CompCode,CompName,Factor,Miles)
  CROSS JOIN(VALUES(CONVERT(date,'20251115'),0.952),(CONVERT(date,'20260515'),0.975),(CONVERT(date,'20261115'),1.0))s(SurveyedDate,Factor);

  /* One rate change waiting for a decision, and two concession programmes (one over its cap). */
  INSERT INTO app.RateChange(PropertyKey,FloorPlanKey,AcademicYearKey,CurrentRate,ProposedRate,ReasonCode,StatusCode,RequestedByUserKey,RequestedAtUtc)
  SELECT p.PropertyKey,fp.FloorPlanKey,y.AcademicYearKey,rc.MonthlyRatePerBed,CONVERT(decimal(19,4),ROUND(rc.MonthlyRatePerBed*0.96/5.0,0)*5),N'ABOVE_MARKET',N'PENDING',u.AppUserKey,'2026-11-30T15:00:00'
  FROM dw.DimProperty p JOIN dw.DimFloorPlan fp ON fp.PropertyKey=p.PropertyKey AND fp.FloorPlanCode=N'FP-2'
  JOIN dw.DimAcademicYear y ON y.AcademicYearCode=N'2027-28' JOIN dw.FactRateCard rc ON rc.FloorPlanKey=fp.FloorPlanKey AND rc.AcademicYearKey=y.AcademicYearKey
  JOIN app.AppUser u ON u.ExternalSubject=N'demo.leasing' WHERE p.PropertyCode=N'E-004';
  INSERT INTO app.ConcessionProgram(PropertyKey,FloorPlanKey,ProgramName,AmountPerBed,BedCap,BedsUsed,StartDate,EndDate,StatusCode,CreatedByUserKey)
  SELECT p.PropertyKey,NULL,v.ProgramName,v.Amount,v.Cap,v.Used,v.StartDate,NULL,N'ACTIVE',u.AppUserKey
  FROM(VALUES(N'E-004',N'Early signer credit',250.0,100,112,CONVERT(date,'20261001')),(N'C-003',N'Renewal gift card',100.0,150,41,CONVERT(date,'20261015')))v(PropertyCode,ProgramName,Amount,Cap,Used,StartDate)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode JOIN app.AppUser u ON u.ExternalSubject=N'demo.leasing';

  /* RESIDENT ACCOUNTS: one per current Fall 2026-27 lease. A code and a unit, never a name. */
  INSERT INTO dw.DimResidentAccount(AccountCode,PropertyKey,UnitKey,LeaseKey,HasGuarantor)
  SELECT N'RA-'+p.PropertyCode+N'-'+RIGHT(N'00000'+CONVERT(nvarchar(10),ROW_NUMBER() OVER(PARTITION BY p.PropertyKey ORDER BY l.LeaseKey)),5),
         p.PropertyKey,x.UnitKey,l.LeaseKey,CASE WHEN l.LeaseKey%5=0 THEN 0 ELSE 1 END
  FROM dw.FactLeaseAgreement l JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2026-27-FALL'
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey=l.LeaseKey
  WHERE l.LeaseStatusCode<>N'CANCELLED' AND x.UnitKey IS NOT NULL;

  /* How likely each property's residents are to fall behind: the same ordering as the delinquency index of the first seed. */
  CREATE TABLE #Delinq(PropertyCode NVARCHAR(30) NOT NULL PRIMARY KEY,Idx DECIMAL(6,3) NOT NULL);
  INSERT INTO #Delinq(PropertyCode,Idx) VALUES(N'E-001',0.6),(N'E-002',1.1),(N'E-003',0.9),(N'E-004',1.0),(N'C-001',0.7),(N'C-002',1.6),(N'C-003',1.8),(N'C-004',1.1),
   (N'S-001',0.6),(N'S-002',2.0),(N'S-003',1.0),(N'S-004',1.2),(N'W-001',0.8),(N'W-002',0.5),(N'W-003',1.2),(N'W-004',1.3);
  /* Behaviour per account: Late = behind today; Pattern 0 stopped in October, 1 in November, 2 paid half of November. */
  CREATE TABLE #Payer(ResidentAccountKey BIGINT NOT NULL PRIMARY KEY,PropertyKey BIGINT NOT NULL,Rent DECIMAL(19,4) NOT NULL,Late BIT NOT NULL,Pattern INT NOT NULL,H INT NOT NULL);
  INSERT INTO #Payer(ResidentAccountKey,PropertyKey,Rent,Late,Pattern,H)
  SELECT a.ResidentAccountKey,a.PropertyKey,l.ContractualMonthlyRent,CASE WHEN h.H<60*d.Idx THEN 1 ELSE 0 END,(h.H/7)%3,h.H
  FROM dw.DimResidentAccount a JOIN dw.FactLeaseAgreement l ON l.LeaseKey=a.LeaseKey
  JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey JOIN #Delinq d ON d.PropertyCode=p.PropertyCode
  CROSS APPLY(SELECT CONVERT(int,(a.ResidentAccountKey*7919)%1000) H)h;

  /* CHARGES: rent August to December 2026, plus a utility overage for one account in four. Nothing is paid after 2026-12-01. */
  ;WITH M AS(SELECT v.DueDate FROM(VALUES(CONVERT(date,'20260801')),(CONVERT(date,'20260901')),(CONVERT(date,'20261001')),(CONVERT(date,'20261101')),(CONVERT(date,'20261201')))v(DueDate)),
  C AS(SELECT y.ResidentAccountKey,y.PropertyKey,N'RENT' ChargeTypeCode,M.DueDate,y.Rent Amount,y.Late,y.Pattern,y.H FROM #Payer y CROSS JOIN M
       UNION ALL
       SELECT y.ResidentAccountKey,y.PropertyKey,N'UTILITY',M.DueDate,CONVERT(decimal(19,4),35+y.H%26),y.Late,y.Pattern,y.H FROM #Payer y CROSS JOIN M
       WHERE y.H%4=0 AND M.DueDate IN('20261001','20261101'))
  INSERT INTO app.ResidentCharge(ResidentAccountKey,PropertyKey,ChargeTypeCode,DueDate,Amount,PaidAmount,PaidDate)
  SELECT C.ResidentAccountKey,C.PropertyKey,C.ChargeTypeCode,C.DueDate,C.Amount,
         CASE s.State WHEN N'PAID' THEN C.Amount WHEN N'HALF' THEN ROUND(C.Amount/2,2) ELSE 0 END,
         CASE WHEN s.State=N'OPEN' THEN NULL
              WHEN C.DueDate='20261201' THEN DATEADD(DAY,-(C.H%4),C.DueDate)
              WHEN C.H%7=0 AND C.DueDate<'20261101' THEN DATEADD(DAY,12+C.H%24,C.DueDate)
              ELSE DATEADD(DAY,C.H%5,C.DueDate) END
  FROM C CROSS APPLY(SELECT CASE
      WHEN C.Late=1 AND C.Pattern=0 AND C.DueDate>='20261001' THEN N'OPEN'
      WHEN C.Late=1 AND C.Pattern=1 AND C.DueDate>='20261101' THEN N'OPEN'
      WHEN C.Late=1 AND C.Pattern=2 AND C.DueDate='20261101' THEN N'HALF'
      WHEN C.Late=1 AND C.Pattern=2 AND C.DueDate='20261201' THEN N'OPEN'
      WHEN C.DueDate='20261201' AND C.H%10>=7 THEN N'OPEN'
      ELSE N'PAID' END State)s;

  /* The finance receivables snapshot from August 2026 is the resident ledger itself, totalled at each month start: what was due by then, less what had been paid by then and any write-off,
     aged by days since it fell due. Every property has all five buckets, zero where nothing is owed. */
  ;WITH D AS(SELECT v.SnapshotDate FROM(VALUES(CONVERT(date,'20260801')),(CONVERT(date,'20260901')),(CONVERT(date,'20261001')),(CONVERT(date,'20261101')),(CONVERT(date,'20261201')))v(SnapshotDate)),
  B AS(SELECT v.BucketCode,v.FromDays,v.ToDays FROM(VALUES(N'CURRENT',0,0),(N'1_30',1,30),(N'31_60',31,60),(N'61_90',61,90),(N'90_PLUS',91,100000))v(BucketCode,FromDays,ToDays)),
  O AS(SELECT r.PropertyKey,d.SnapshotDate,DATEDIFF(DAY,r.DueDate,d.SnapshotDate) DaysPast,
              r.Amount-CASE WHEN r.PaidDate<=d.SnapshotDate THEN r.PaidAmount ELSE 0 END-r.WrittenOffAmount Owed
       FROM app.ResidentCharge r JOIN D d ON r.DueDate<=d.SnapshotDate),
  A AS(SELECT O.PropertyKey,O.SnapshotDate,B.BucketCode,SUM(O.Owed) Owed FROM O JOIN B ON O.DaysPast BETWEEN B.FromDays AND B.ToDays GROUP BY O.PropertyKey,O.SnapshotDate,B.BucketCode)
  INSERT INTO dw.FactReceivableSnapshot(PropertyKey,LegalEntityKey,SnapshotDateKey,AgingBucketCode,OpenBalance,PastDueBalance,CurrencyId,IsSynthetic)
  SELECT p.PropertyKey,bo.LegalEntityKey,dd.DateKey,k.BucketCode,COALESCE(a.Owed,0),CASE WHEN k.BucketCode=N'CURRENT' THEN 0 ELSE COALESCE(a.Owed,0) END,p.CurrencyId,1
  FROM dw.DimProperty p JOIN dw.BridgePropertyOwnership bo ON bo.PropertyKey=p.PropertyKey AND bo.EffectiveEndDate IS NULL
  CROSS JOIN D AS m CROSS JOIN B AS k JOIN dw.DimDate dd ON dd.DateValue=m.SnapshotDate
  LEFT JOIN A AS a ON a.PropertyKey=p.PropertyKey AND a.SnapshotDate=m.SnapshotDate AND a.BucketCode=k.BucketCode;

  /* Collection cases for some of the accounts that are behind; a few promises are already broken. */
  INSERT INTO app.CollectionCase(ResidentAccountKey,StageCode,PromiseDate,PromiseAmount,UpdatedByUserKey,UpdatedAtUtc)
  SELECT y.ResidentAccountKey,
         CASE WHEN y.H%5=0 THEN N'PLAN' WHEN y.Pattern=0 AND a.HasGuarantor=1 THEN N'GUARANTOR' WHEN y.Pattern=0 THEN N'ESCALATED' ELSE N'REMINDER' END,
         CASE WHEN y.H%5=0 THEN CASE WHEN y.H%2=0 THEN CONVERT(date,'20261125') ELSE CONVERT(date,'20261218') END END,
         CASE WHEN y.H%5=0 THEN y.Rent END,u.AppUserKey,'2026-11-20T16:00:00'
  FROM #Payer y JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=y.ResidentAccountKey
  JOIN app.AppUser u ON u.ExternalSubject=N'demo.cfo' WHERE y.Late=1 AND y.H%3<>1;
  INSERT INTO app.WriteOffRequest(ResidentAccountKey,Amount,ReasonCode,StatusCode,RequestedByUserKey,RequestedAtUtc)
  SELECT TOP(1) y.ResidentAccountKey,y.Rent,N'UNCOLLECTABLE',N'PENDING',u.AppUserKey,'2026-11-30T17:00:00'
  FROM #Payer y JOIN dw.DimProperty p ON p.PropertyKey=y.PropertyKey AND p.PropertyCode=N'E-001'
  JOIN app.AppUser u ON u.ExternalSubject=N'demo.pm.e001' WHERE y.Late=1 AND y.Pattern=0 ORDER BY y.ResidentAccountKey;
  INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue)
  VALUES(N'RULE-COL-001',N'More than three broken payment promises',N'BROKEN_PROMISES_ABOVE',N'FINANCIAL_VARIANCE',NULL,NULL,N'MEDIUM',3);
  DROP TABLE #Delinq; DROP TABLE #Payer;
  PRINT 'Campus Insights pricing and collections seed done.';
 END
 ELSE PRINT 'Campus Insights pricing and collections seed done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 03-pricing-collections.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
