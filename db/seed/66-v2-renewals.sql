/*
Campus Insights - renewal desk (industry expansion V2b, E26) (db/seed/66-v2-renewals.sql)
Run after db/01-schema.sql and the earlier seeds. Renewal offers for this year and last, one to a fall lease. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseAgreement) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactRenewalOffer)
 BEGIN
  /* Offers go out from October of the year the lease started, over about seven months, so some leases still have none at the demonstration date. E-004 accepts less, and its new
     competitor shows in counter-requests. Answers come within five weeks; some never do. */
  INSERT INTO dw.FactRenewalOffer(LeaseKey,PropertyKey,OfferDate,DeadlineDate,OfferedMonthlyRent,ResponseCode,ResponseDate,CounterMonthlyRent)
  SELECT l.LeaseKey,l.PropertyKey,o.OfferDate,DATEADD(DAY,30,o.OfferDate),ROUND(l.ContractualMonthlyRent*(1.0+u.Uplift),0),
         a.Code,CASE WHEN a.Code IS NULL THEN NULL ELSE DATEADD(DAY,2+CONVERT(int,(l.LeaseKey*13)%34),o.OfferDate) END,
         CASE WHEN (l.LeaseKey*29)%100<CASE WHEN p.PropertyCode=N'E-004' THEN 18 ELSE 5 END THEN ROUND(l.ContractualMonthlyRent*(CASE WHEN p.PropertyCode=N'E-004' THEN 0.97 ELSE 1.00 END),0) END
  FROM dw.FactLeaseAgreement l
  JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode IN(N'2025-26-FALL',N'2026-27-FALL')
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode=N'E-004' THEN 0.045 ELSE 0.02+(p.PropertyKey%4)*0.008 END Uplift)u
  CROSS APPLY(SELECT DATEADD(DAY,CONVERT(int,(l.LeaseKey*37)%200),DATEFROMPARTS(YEAR(t.StartDate),10,1)) OfferDate)o
  CROSS APPLY(SELECT CASE WHEN (l.LeaseKey*41)%100<CASE WHEN p.PropertyCode=N'E-004' THEN 30 ELSE 48+CONVERT(int,p.PropertyKey%4)*4 END THEN N'ACCEPTED'
                          WHEN (l.LeaseKey*41)%100<84 THEN N'DECLINED' END Code)a
  WHERE l.LeaseStatusCode<>N'CANCELLED';
 END
 COMMIT TRANSACTION;
 PRINT N'renewal desk (industry expansion V2b, E26) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
