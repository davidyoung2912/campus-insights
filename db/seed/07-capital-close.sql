/*
Campus Insights - capital, debt and close seed (expansion plan R6) (db/seed/07-capital-close.sql)
Run after db/01-schema.sql and the earlier seeds. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLoan)
 BEGIN
  /* LOANS and quarterly covenant tests. Summit Commons and Southbank are thin; two loans mature within eighteen months. */
  INSERT INTO dw.FactLoan(LoanCode,PropertyKey,LenderName,Balance,RatePercent,IsFixedRate,MaturityDate,MinimumDscr)
  SELECT N'LOAN-'+p.PropertyCode,p.PropertyKey,CHOOSE(1+CONVERT(int,p.PropertyKey%4),N'Harbor Mutual Bank',N'Prairie Capital Trust',N'Meridian Life Lending',N'Foothill Credit'),
         CONVERT(decimal(19,4),p.TotalBedCapacity*48000),4.25+(p.PropertyKey%5)*0.35,CASE WHEN p.PropertyKey%4=0 THEN 0 ELSE 1 END,
         CASE WHEN p.PropertyCode IN(N'C-004',N'E-004') THEN CONVERT(date,'20280215') ELSE DATEFROMPARTS(2029+CONVERT(int,p.PropertyKey%6),6,30) END,1.250
  FROM dw.DimProperty p;
  ;WITH Q AS(SELECT q.n,q.TestDate FROM(VALUES(0,CONVERT(date,'20250331')),(1,'20250630'),(2,'20250930'),(3,'20251231'),(4,'20260331'),(5,'20260630'),(6,'20260930'))q(n,TestDate))
  INSERT INTO dw.FactCovenantTest(LoanKey,TestDate,TrailingNoi,TrailingDebtService)
  SELECT l.LoanKey,Q.TestDate,CONVERT(decimal(19,4),ROUND(d.Service*c.Cover,0)),d.Service
  FROM dw.FactLoan l JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey CROSS JOIN Q
  CROSS APPLY(SELECT CONVERT(decimal(19,4),ROUND(l.Balance*(l.RatePercent+1.6)/100,0)) Service)d
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode=N'C-004' THEN 1.46-Q.n*0.032 WHEN p.PropertyCode=N'W-003' THEN 1.24+Q.n*0.012 ELSE 1.55+(p.PropertyKey%6)*0.06+(Q.n%3)*0.01 END Cover)c;

  INSERT INTO dw.FactProjectContingency(ProjectKey,ContingencyBudget,PercentComplete)
  SELECT pr.ProjectKey,CONVERT(decimal(19,4),ROUND(pr.ApprovedBudget*0.08,0)),
         CASE pr.ProjectCode WHEN N'PRJ-C004' THEN 48 WHEN N'PRJ-C001' THEN 44 WHEN N'PRJ-S004' THEN 30 WHEN N'PRJ-W003' THEN 38 WHEN N'PRJ-E004' THEN 70 ELSE 100 END
  FROM dw.DimProject pr;

  /* CHANGE ORDERS: Summit's explain its overrun (SCN-008): ground conditions and a design change, with more waiting. */
  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,ProjectKey,Title,Amount,SecondAmount,ChoiceCode,StatusCode,RequestedByUserKey,RequestedDate,DecidedByUserKey,DecidedDate)
  SELECT N'capital',N'CHANGE_ORDER',pr.ProjectKey,v.Title,v.Amount,v.Days,v.Reason,v.StatusCode,req.AppUserKey,v.Raised,
         CASE WHEN v.StatusCode=N'APPROVED' THEN dec.AppUserKey END,CASE WHEN v.StatusCode=N'APPROVED' THEN DATEADD(DAY,9,v.Raised) END
  FROM(VALUES(N'PRJ-C004',N'Unsuitable soil under the east wing',420000,35,N'SITE_CONDITION',N'APPROVED',CONVERT(date,'20260212')),
             (N'PRJ-C004',N'Fire code redesign of the stair cores',310000,21,N'DESIGN',N'APPROVED',CONVERT(date,'20260520')),
             (N'PRJ-C004',N'Steel price escalation',190000,0,N'MARKET_PRICE',N'APPROVED',CONVERT(date,'20260818')),
             (N'PRJ-C004',N'Added storm water retention',265000,18,N'SITE_CONDITION',N'PENDING',CONVERT(date,'20261110')),
             (N'PRJ-C001',N'Window replacement scope added',74000,7,N'OWNER_REQUEST',N'APPROVED',CONVERT(date,'20260715')),
             (N'PRJ-S004',N'Asbestos found in corridor ceilings',96000,14,N'SITE_CONDITION',N'PENDING',CONVERT(date,'20261119')))v(ProjectCode,Title,Amount,Days,Reason,StatusCode,Raised)
  JOIN dw.DimProject pr ON pr.ProjectCode=v.ProjectCode
  JOIN app.AppUser req ON req.ExternalSubject=N'demo.development' JOIN app.AppUser dec ON dec.ExternalSubject=N'demo.ceo';

  /* CAPITAL REQUESTS waiting for a decision. Amount is the cost, SecondAmount the stated annual benefit. */
  /* DRAW REQUESTS: money asked for against each project's approved budget, with two waiting. */
  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,ProjectKey,Title,Amount,StatusCode,RequestedByUserKey,RequestedDate,DecidedByUserKey,DecidedDate)
  SELECT N'capital',N'DRAW_REQUEST',pr.ProjectKey,N'Draw '+CONVERT(nvarchar(2),v.n)+N' for '+pr.ProjectName,CONVERT(decimal(19,4),ROUND(pr.ApprovedBudget*v.Share,0)),v.StatusCode,req.AppUserKey,v.Raised,
         CASE WHEN v.StatusCode=N'APPROVED' THEN dec.AppUserKey END,CASE WHEN v.StatusCode=N'APPROVED' THEN DATEADD(DAY,7,v.Raised) END
  FROM(VALUES(N'PRJ-C004',1,0.22,N'APPROVED',CONVERT(date,'20260130')),(N'PRJ-C004',2,0.19,N'APPROVED',CONVERT(date,'20260529')),(N'PRJ-C004',3,0.16,N'PENDING',CONVERT(date,'20261120')),
             (N'PRJ-C001',1,0.25,N'APPROVED',CONVERT(date,'20260410')),(N'PRJ-C001',2,0.18,N'PENDING',CONVERT(date,'20261124')),(N'PRJ-S004',1,0.15,N'APPROVED',CONVERT(date,'20260901')))v(ProjectCode,n,Share,StatusCode,Raised)
  JOIN dw.DimProject pr ON pr.ProjectCode=v.ProjectCode
  JOIN app.AppUser req ON req.ExternalSubject=N'demo.development' JOIN app.AppUser dec ON dec.ExternalSubject=N'demo.ceo';

  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,Title,Amount,SecondAmount,TargetDate,ChoiceCode,StatusCode,RequestedByUserKey,RequestedDate)
  SELECT N'capital',N'CAPITAL_REQUEST',p.PropertyKey,v.Title,v.Cost,v.Benefit,v.TargetDate,v.Category,N'PENDING',u.AppUserKey,'20261020'
  FROM(VALUES(N'E-001',N'Replace two elevator cars',410000,38000,CONVERT(date,'20270601'),N'LIFE_SAFETY',N'demo.pm.e001'),
             (N'C-003',N'Chiller plant replacement',880000,142000,'20270501',N'SYSTEM_RENEWAL',N'demo.asset.east'),
             (N'E-002',N'Second round of unit refresh',520000,96000,'20270701',N'REVENUE',N'demo.asset.east'),
             (N'S-003',N'Submetering and controls',145000,61000,'20270301',N'EFFICIENCY',N'demo.development'),
             (N'W-001',N'Amenity upgrade ahead of new supply',640000,88000,'20270801',N'REVENUE',N'demo.development'))v(PropertyCode,Title,Cost,Benefit,TargetDate,Category,Subject)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode JOIN app.AppUser u ON u.ExternalSubject=v.Subject;

  /* MONTH CLOSE: five tasks a property. October is closed; November is under way, with Riverbend behind. */
  INSERT INTO dw.FactCloseTask(TaskCode,PropertyKey,MonthStartDate,TaskName,DueDate,CompletedDate)
  SELECT N'CLOSE-'+p.PropertyCode+N'-'+CONVERT(nvarchar(6),m.MonthStart,112)+N'-'+CONVERT(nvarchar(2),t.Seq),p.PropertyKey,m.MonthStart,t.TaskName,
         DATEADD(DAY,t.DueDay,EOMONTH(m.MonthStart)),
         CASE WHEN m.MonthStart='20261001' THEN DATEADD(DAY,t.DueDay-1,EOMONTH(m.MonthStart))
              WHEN t.Seq=1 AND p.PropertyCode<>N'C-003' THEN CONVERT(date,'20261201') END
  FROM dw.DimProperty p CROSS JOIN(VALUES(CONVERT(date,'20261001')),('20261101'))m(MonthStart)
  CROSS JOIN(VALUES(1,N'Post rent roll and receipts',1),(2,N'Record accruals',3),(3,N'Reconcile deposits',4),(4,N'Review variances',7),(5,N'Property manager sign-off',9))t(Seq,TaskName,DueDay);

  /* BUDGET SUBMISSIONS for 2027: percent rent growth, occupancy target percent and percent expense growth. */
  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,SubjectCode,Title,Amount,SecondAmount,ThirdAmount,FourthAmount,FifthAmount,StatusCode,RequestedByUserKey,RequestedDate)
  SELECT N'close',N'BUDGET',p.PropertyKey,N'BUD-2027-'+p.PropertyCode,N'2027 budget for '+p.PropertyName,3.5,95.0,3.0,3.5,4.0,N'PENDING',u.AppUserKey,'20261112'
  FROM dw.DimProperty p JOIN app.AppUser u ON u.ExternalSubject=N'demo.pm.e001' WHERE p.PropertyCode=N'E-001';
  PRINT 'Campus Insights capital, debt and close seed (expansion plan R6) done.';
 END
 ELSE PRINT 'Campus Insights capital, debt and close seed (expansion plan R6) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 07-capital-close.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
