/*
Campus Insights - payments and cash timing (industry expansion V2h, E5) (db/seed/72-v2-payments.sql)
Run after db/01-schema.sql and the earlier seeds. Rent payments for this fall's leases and aid disbursement dates. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseChargeSchedule) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactAidDisbursement)
  INSERT INTO dw.FactAidDisbursement(CampusKey,DisbursementDate)
  SELECT c.CampusKey,DATEADD(DAY,CONVERT(int,c.CampusKey%3)*7,v.FirstDay) FROM dw.DimCampus c CROSS JOIN(VALUES(CONVERT(date,'2026-08-17')),(CONVERT(date,'2027-01-19')))v(FirstDay);
 IF NOT EXISTS(SELECT 1 FROM dw.FactRentPayment)
 BEGIN
  /* Autopay pays on the day. Others pay within two weeks, and bank or check payments sometimes come back, more often in the later months. E-004 and C-003 have fewer on autopay. */
  ;WITH S AS(
   SELECT l.LeaseKey,l.PropertyKey,d.DateValue Due,c.ChargeAmount Amount,
          CONVERT(bit,CASE WHEN (l.LeaseKey*101)%100<CASE WHEN p.PropertyCode IN(N'E-004',N'C-003') THEN 30 ELSE 40+CONVERT(int,p.PropertyKey%5)*5 END THEN 1 ELSE 0 END) Auto,
          CHOOSE(1+CONVERT(int,(l.LeaseKey*103)%20),N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'BANK',N'CARD',N'CARD',N'CARD',N'CARD',N'CARD',N'CARD',N'CHECK',N'CHECK',N'MONEY_ORDER') Method,
          (l.LeaseKey*107+MONTH(d.DateValue)*13)%1000 H
   FROM dw.FactLeaseAgreement l
   JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2026-27-FALL'
   JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
   JOIN dw.FactLeaseChargeSchedule c ON c.LeaseKey=l.LeaseKey AND c.ChargeTypeCode=N'BASE_RENT'
   JOIN dw.DimDate d ON d.DateKey=c.ChargeDateKey
   WHERE l.LeaseStatusCode<>N'CANCELLED' AND c.ChargeAmount>0),
  P AS(SELECT x.*,CASE WHEN x.H<CASE WHEN x.Auto=1 THEN 4 ELSE 25 END THEN NULL
                       WHEN x.Auto=1 THEN x.Due ELSE DATEADD(DAY,CONVERT(int,x.H%14),x.Due) END Paid FROM S x)
  INSERT INTO dw.FactRentPayment(LeaseKey,PropertyKey,DueDate,PaidDate,PaymentAmount,MethodCode,IsAutopay,ReturnedAtUtc,ProcessingCost)
  SELECT P.LeaseKey,P.PropertyKey,P.Due,P.Paid,P.Amount,P.Method,P.Auto,
         CASE WHEN P.Paid IS NOT NULL AND P.Method IN(N'BANK',N'CHECK') AND P.H%100<CASE WHEN MONTH(P.Due) IN(8,9) THEN 2 ELSE 3 END
              THEN DATEADD(HOUR,CHOOSE(1+CONVERT(int,P.LeaseKey%6),6,7,7,9,13,16),CONVERT(datetime2(3),DATEADD(DAY,3,P.Paid))) END,
         ROUND(CASE P.Method WHEN N'CARD' THEN P.Amount*0.025 WHEN N'BANK' THEN 0.50 WHEN N'CHECK' THEN 2.00 ELSE 1.00 END,2)
  FROM P;
 END
 COMMIT TRANSACTION;
 PRINT N'payments and cash timing (industry expansion V2h, E5) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
