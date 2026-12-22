/*
Campus Insights - revenue assurance (industry expansion V2c, E28) (db/seed/67-v2-assurance.sql)
Run after db/01-schema.sql and the earlier seeds. What was billed for this year's fall leases, and their liability cover. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseBilling)
 BEGIN
  /* Billing follows the schedule except where seeded otherwise: a month now and then is never billed, some leases are billed short, and a few concessions are applied twice. E-001
     bills more of its leases short. About half of the older short months have been put right. */
  ;WITH S AS(
   SELECT l.LeaseKey,l.PropertyKey,p.PropertyCode,d.DateValue ChargeDate,c.ChargeAmount,l.TotalConcessionAmount,
          ROW_NUMBER() OVER(PARTITION BY l.LeaseKey ORDER BY d.DateValue) MonthNo
   FROM dw.FactLeaseAgreement l
   JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2026-27-FALL'
   JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
   JOIN dw.FactLeaseChargeSchedule c ON c.LeaseKey=l.LeaseKey AND c.ChargeTypeCode=N'BASE_RENT'
   JOIN dw.DimDate d ON d.DateKey=c.ChargeDateKey
   WHERE l.LeaseStatusCode<>N'CANCELLED')
  INSERT INTO dw.FactLeaseBilling(LeaseKey,PropertyKey,ChargeDate,BilledRent,BilledConcession,CorrectedDate,CorrectedAmount)
  SELECT s.LeaseKey,s.PropertyKey,s.ChargeDate,s.ChargeAmount-x.Short,
         CASE WHEN s.MonthNo=1 THEN s.TotalConcessionAmount WHEN s.MonthNo=2 AND (s.LeaseKey*53)%100<6 THEN s.TotalConcessionAmount ELSE 0 END,
         CASE WHEN x.Short>0 AND s.MonthNo<=2 AND s.LeaseKey%2=0 THEN DATEADD(DAY,40,s.ChargeDate) END,
         CASE WHEN x.Short>0 AND s.MonthNo<=2 AND s.LeaseKey%2=0 THEN x.Short END
  FROM S s CROSS APPLY(SELECT CONVERT(decimal(19,4),CASE WHEN (s.LeaseKey*43)%100<CASE WHEN s.PropertyCode=N'E-001' THEN 8 ELSE 2 END AND s.ChargeAmount>50 THEN 50 ELSE 0 END) Short)x
  WHERE (s.LeaseKey*31+s.MonthNo*17)%200<>0;

  INSERT INTO dw.FactLeaseCover(LeaseKey,PropertyKey,ProvidedDate,ExpiryDate)
  SELECT l.LeaseKey,l.PropertyKey,d.DateValue,DATEADD(YEAR,1,d.DateValue)
  FROM dw.FactLeaseAgreement l
  JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2026-27-FALL'
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  JOIN dw.DimDate d ON d.DateKey=l.ExecutedDateKey
  WHERE l.LeaseStatusCode<>N'CANCELLED' AND (l.LeaseKey*59)%100>=CASE WHEN p.PropertyCode=N'E-004' THEN 10 ELSE 3 END;
 END
 COMMIT TRANSACTION;
 PRINT N'revenue assurance (industry expansion V2c, E28) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
