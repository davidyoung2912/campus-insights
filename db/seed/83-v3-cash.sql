/*
Campus Insights - cash, reserves and hedges (industry expansion V3b, E10) (db/seed/83-v3-cash.sql)
Run after db/01-schema.sql and the earlier seeds. Weekly cash for each property, reserve balances and requirements, and rate caps on floating loans. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLoan) RAISERROR(N'Load the capital seed (07) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactCashWeek)
 BEGIN
  /* Fifty-two weeks from 1 June 2026, so the demonstration date can move forward. Rent arrives in the first week of a month and debt service leaves in it.
     E-004 and C-004 spend more than they collect, so their cash crosses the floor. */
  ;WITH W AS(SELECT TOP(70) DATEADD(WEEK,CONVERT(int,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1),CONVERT(date,'20260601')) WeekStart FROM sys.all_objects),
  P AS(SELECT p.PropertyKey,p.PropertyCode,p.TotalBedCapacity Beds,o.LegalEntityKey,
         CASE WHEN p.PropertyCode IN(N'E-004',N'C-004') THEN -14 ELSE 3+p.PropertyKey%4 END Margin
       FROM dw.DimProperty p CROSS APPLY(SELECT TOP 1 b.LegalEntityKey FROM dw.BridgePropertyOwnership b WHERE b.PropertyKey=p.PropertyKey ORDER BY b.OwnershipPercent DESC,b.PropertyOwnershipKey)o),
  F AS(SELECT P.*,W.WeekStart,CONVERT(decimal(19,4),P.Beds*CASE WHEN DAY(W.WeekStart)<=7 THEN 610 ELSE 70 END) Receipts,
         CONVERT(decimal(19,4),P.Beds*(CASE WHEN DAY(W.WeekStart)<=7 THEN 610 ELSE 70 END-P.Margin+((DATEPART(WEEK,W.WeekStart)*7+P.PropertyKey*13)%21-10)*2)) Payments
       FROM P CROSS JOIN W AS W),
  B AS(SELECT F.*,F.Beds*240+SUM(F.Receipts-F.Payments) OVER(PARTITION BY F.PropertyKey ORDER BY F.WeekStart ROWS UNBOUNDED PRECEDING) Closing FROM F AS F)
  INSERT INTO dw.FactCashWeek(PropertyKey,LegalEntityKey,WeekStart,Receipts,Payments,ClosingBalance,PlannedNet,FloorBalance)
  SELECT B.PropertyKey,B.LegalEntityKey,B.WeekStart,B.Receipts,B.Payments,B.Closing,CONVERT(decimal(19,4),B.Beds*CASE WHEN B.Margin<0 THEN 2 ELSE B.Margin END),CONVERT(decimal(19,4),B.Beds*120)
  FROM B;

  INSERT INTO dw.FactReserve(PropertyKey,ReserveCode,AsOfDate,RequiredAmount,BalanceAmount)
  SELECT p.PropertyKey,c.Code,CONVERT(date,'20261130'),CONVERT(decimal(19,4),p.TotalBedCapacity*c.PerBed),
         CONVERT(decimal(19,4),p.TotalBedCapacity*c.PerBed*CASE WHEN p.PropertyCode=N'C-004' AND c.Code=N'REPLACEMENT' THEN 0.62 WHEN p.PropertyCode=N'W-001' AND c.Code=N'TAX' THEN 0.71 ELSE 1.02+(p.PropertyKey%5)*0.03 END)
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'REPLACEMENT',600),(N'TAX',480),(N'INSURANCE',210))c(Code,PerBed);

  /* A cap on each floating loan but one, which has none; one ends in February 2027. */
  ;WITH L AS(SELECT l.LoanKey,l.PropertyKey,l.RatePercent,ROW_NUMBER() OVER(ORDER BY l.LoanCode) n FROM dw.FactLoan l WHERE l.IsFixedRate=0)
  INSERT INTO dw.FactRateHedge(LoanKey,PropertyKey,StrikePercent,StartDate,ExpiryDate)
  SELECT L.LoanKey,L.PropertyKey,L.RatePercent+0.75,CONVERT(date,'20250301'),CASE WHEN L.n=1 THEN CONVERT(date,'20270228') ELSE DATEADD(MONTH,CONVERT(int,L.n)*5,CONVERT(date,'20270601')) END
  FROM L WHERE L.n<>2;
 END
 COMMIT TRANSACTION;
 PRINT N'cash, reserves and hedges (industry expansion V3b, E10) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
