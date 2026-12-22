/*
Campus Insights - lease changes (industry expansion V2e, E2) (db/seed/69-v2-changes.sql)
Run after db/01-schema.sql and the earlier seeds. Cancellations, no-shows, transfers, early ends and arrival confirmations for this fall and next. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseChange)
 BEGIN
  /* E-004 loses signed leases to the new supply beside it. Leases the warehouse already marks cancelled are cancellations here too. */
  DROP TABLE IF EXISTS #L;
  SELECT l.LeaseKey,l.PropertyKey,p.PropertyCode,t.AcademicTermCode Term,l.LeaseStatusCode Status,l.ContractualMonthlyRent Rent,x.DateValue Signed,s.DateValue Starts,
         (l.LeaseKey*67)%1000 H
  INTO #L
  FROM dw.FactLeaseAgreement l
  JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL')
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  JOIN dw.DimDate x ON x.DateKey=l.ExecutedDateKey JOIN dw.DimDate s ON s.DateKey=l.LeaseStartDateKey;

  ;WITH C AS(
   SELECT L.*,
     CASE WHEN L.Status=N'CANCELLED' OR L.H<CASE WHEN L.PropertyCode=N'E-004' THEN 110 ELSE 25 END THEN N'CANCELLATION'
          WHEN L.Term=N'2026-27-FALL' AND L.H BETWEEN 200 AND 209 THEN N'NO_SHOW'
          WHEN L.Term=N'2026-27-FALL' AND L.H BETWEEN 300 AND 319 THEN N'TRANSFER'
          WHEN L.Term=N'2026-27-FALL' AND L.H BETWEEN 400 AND 409 THEN N'EARLY_END' END Kind
   FROM #L L),
  D AS(SELECT C.*,
     CASE C.Kind WHEN N'CANCELLATION' THEN LEAST(DATEADD(DAY,CASE WHEN C.Status=N'CANCELLED' THEN 20 ELSE 5+CONVERT(int,(C.LeaseKey*11)%110) END,C.Signed),DATEADD(DAY,-1,C.Starts))
                 WHEN N'NO_SHOW' THEN DATEADD(DAY,3,C.Starts)
                 ELSE DATEADD(DAY,14+CONVERT(int,(C.LeaseKey*13)%90),C.Starts) END ChangeDate
   FROM C WHERE C.Kind IS NOT NULL)
  INSERT INTO dw.FactLeaseChange(LeaseKey,PropertyKey,ChangeTypeCode,ReasonCode,ChangeDate,ReletDate,RecoveredAmount)
  SELECT D.LeaseKey,D.PropertyKey,D.Kind,
         CASE WHEN D.PropertyCode=N'E-004' AND D.Kind=N'CANCELLATION' AND D.LeaseKey%3<>0 THEN N'FOUND_ELSEWHERE'
              ELSE CHOOSE(1+CONVERT(int,(D.LeaseKey*17)%10),N'SCHOOL_PLANS',N'SCHOOL_PLANS',N'FINANCES',N'FINANCES',N'PRICE',N'ROOMMATES',N'NOT_ADMITTED',N'FOUND_ELSEWHERE',N'UNIT_ISSUE',N'OTHER') END,
         D.ChangeDate,
         CASE WHEN D.Kind<>N'TRANSFER' AND D.LeaseKey%5<3 THEN DATEADD(DAY,25,D.ChangeDate) END,
         CASE WHEN D.Kind<>N'TRANSFER' AND D.LeaseKey%5<3 THEN D.Rent*CASE WHEN D.Kind=N'EARLY_END' THEN 3 ELSE 9 END END
   FROM D;

  /* Most people confirm in the two months before move-in. */
  INSERT INTO dw.FactArrivalConfirmation(LeaseKey,PropertyKey,ConfirmedDate)
  SELECT L.LeaseKey,L.PropertyKey,DATEADD(DAY,-1-CONVERT(int,(L.LeaseKey*23)%55),L.Starts)
  FROM #L L
  WHERE (L.LeaseKey*71)%100<CASE WHEN L.PropertyCode=N'E-004' THEN 74 ELSE 92 END
    AND NOT EXISTS(SELECT 1 FROM dw.FactLeaseChange c WHERE c.LeaseKey=L.LeaseKey AND c.ChangeTypeCode IN(N'CANCELLATION',N'NO_SHOW'));
  DROP TABLE #L;
 END
 COMMIT TRANSACTION;
 PRINT N'lease changes (industry expansion V2e, E2) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
