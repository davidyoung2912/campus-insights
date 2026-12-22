/*
Campus Insights - security deposits (industry expansion V2g, E4) (db/seed/71-v2-deposits.sql)
Run after db/01-schema.sql and the earlier seeds. Deposits at move-out for last year's leases and this year's early ends. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseChange) RAISERROR(N'Load seed 69 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactDeposit)
 BEGIN
  /* Last year's residents moved out in the early summer; this year's early ends are the recent ones, some still open. C-003's slow turns push returns past the deadline. */
  ;WITH M AS(
   SELECT l.LeaseKey,l.PropertyKey,p.PropertyCode,DATEADD(DAY,CONVERT(int,(l.LeaseKey*7)%20),DATEADD(MONTH,10,s.DateValue)) MoveOut
   FROM dw.FactLeaseAgreement l
   JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode=N'2025-26-FALL'
   JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey JOIN dw.DimDate s ON s.DateKey=l.LeaseStartDateKey
   WHERE l.LeaseStatusCode<>N'CANCELLED'
   UNION ALL
   SELECT c.LeaseKey,c.PropertyKey,p.PropertyCode,c.ChangeDate FROM dw.FactLeaseChange c JOIN dw.DimProperty p ON p.PropertyKey=c.PropertyKey WHERE c.ChangeTypeCode=N'EARLY_END')
  INSERT INTO dw.FactDeposit(LeaseKey,PropertyKey,HeldAmount,MoveOutDate,DeadlineDate,ReturnedDate,DisputedDate)
  SELECT M.LeaseKey,M.PropertyKey,300+CONVERT(int,M.LeaseKey%4)*100,M.MoveOut,DATEADD(DAY,30,M.MoveOut),
         CASE WHEN (M.LeaseKey*91)%100<1 THEN NULL ELSE DATEADD(DAY,CASE WHEN M.PropertyCode=N'C-003' THEN 18 ELSE 8 END+CONVERT(int,(M.LeaseKey*13)%27),M.MoveOut) END,
         CASE WHEN (M.LeaseKey*29)%100<35 AND (M.LeaseKey*97)%100<CASE WHEN M.PropertyCode=N'C-003' THEN 14 ELSE 5 END THEN DATEADD(DAY,45,M.MoveOut) END
  FROM M;

  INSERT INTO dw.FactDepositDeduction(DepositKey,DeductionTypeCode,DeductionAmount)
  SELECT d.DepositKey,CHOOSE(1+CONVERT(int,(d.LeaseKey*3)%10),N'CLEANING',N'CLEANING',N'CLEANING',N'DAMAGE',N'DAMAGE',N'PAINT',N'PAINT',N'KEYS',N'UNPAID_RENT',N'CLEANING'),
         40+CONVERT(int,(d.LeaseKey*17)%160)
  FROM dw.FactDeposit d WHERE (d.LeaseKey*29)%100<35;
 END
 COMMIT TRANSACTION;
 PRINT N'security deposits (industry expansion V2g, E4) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
